using System.Net;
using System.Net.Mail;
using System.Text;
using SportZoneWeb.DTO;

namespace SportZoneWeb.Utils
{
    /// <summary>Gửi email (xác nhận đơn hàng, liên hệ). Chưa cấu hình Host => bỏ qua, không chặn thao tác chính.</summary>
    public static class EmailService
    {
        public static string Host { get; set; }
        public static int Port { get; set; } = 587;
        public static string User { get; set; }
        public static string Password { get; set; }
        public static string From { get; set; }
        public static string FromName { get; set; } = "SportZone";
        public static bool EnableSsl { get; set; } = true;
        public static string ShopEmail { get; set; }
        public static ILogger Logger { get; set; }

        public static bool DaCauHinh => !string.IsNullOrWhiteSpace(Host);

        public static void Nap(IConfiguration cfg)
        {
            IConfigurationSection s = cfg.GetSection("Email");
            (Host, Port, User, Password, From, FromName, EnableSsl, ShopEmail) =
                (s["Host"], s.GetValue("Port", 587), s["User"], s["Password"], s["From"], s["FromName"] ?? "SportZone", s.GetValue("EnableSsl", true), s["ShopEmail"]);
        }

        public static bool GuiNen(string to, string subject, string htmlBody, string replyTo = null)
        {
            if (string.IsNullOrWhiteSpace(to)) return false;
            if (!DaCauHinh)
            {
                Logger?.LogWarning("Chưa cấu hình Email:Host trong appsettings.json - bỏ qua email \"{Subject}\" gửi tới {To}", subject, to);
                return false;
            }
            _ = Task.Run(() =>
            {
                try { Gui(to, subject, htmlBody, replyTo); }
                catch (Exception ex) { Logger?.LogError(ex, "Gửi email \"{Subject}\" tới {To} thất bại", subject, to); }
            });
            return true;
        }

        private static void Gui(string to, string subject, string htmlBody, string replyTo)
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(string.IsNullOrWhiteSpace(From) ? User : From, FromName, Encoding.UTF8),
                Subject = subject, SubjectEncoding = Encoding.UTF8,
                Body = htmlBody, BodyEncoding = Encoding.UTF8, IsBodyHtml = true
            };
            msg.To.Add(to);
            if (!string.IsNullOrWhiteSpace(replyTo)) msg.ReplyToList.Add(replyTo);
            using var client = new SmtpClient(Host, Port) { EnableSsl = EnableSsl };
            if (!string.IsNullOrEmpty(User)) client.Credentials = new NetworkCredential(User, Password);
            client.Send(msg);
        }

        public static string NoiDungXacNhanDon(DonHangDTO dh, string hoTen)
        {
            static string E(string s) => WebUtility.HtmlEncode(s ?? "");
            var sb = new StringBuilder();
            sb.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:620px;margin:auto;color:#1f2933\">")
              .Append("<h2 style=\"color:#2C4A6B\">Cảm ơn bạn đã đặt hàng tại SportZone!</h2>")
              .Append($"<p>Xin chào <b>{E(hoTen)}</b>,</p>")
              .Append($"<p>Chúng tôi đã nhận được đơn hàng <b>#DH{dh.MaDH}</b> đặt lúc {dh.NgayDat:HH:mm dd/MM/yyyy}. Đơn đang ở trạng thái <b>{E(dh.TrangThai)}</b>.</p>")
              .Append("<table style=\"width:100%;border-collapse:collapse\"><tr style=\"background:#f1f4f8\">")
              .Append("<th align=left style=\"padding:8px\">Sản phẩm</th><th style=\"padding:8px\">SL</th><th align=right style=\"padding:8px\">Thành tiền</th></tr>");
            foreach (ChiTietDonHangDTO ct in dh.ChiTiet)
                sb.Append($"<tr><td style=\"padding:8px;border-bottom:1px solid #e5e9ef\">{E(ct.TenSP)}</td>")
                  .Append($"<td align=center style=\"padding:8px;border-bottom:1px solid #e5e9ef\">{ct.SoLuong}</td>")
                  .Append($"<td align=right style=\"padding:8px;border-bottom:1px solid #e5e9ef\">{WebHelper.Tien(ct.ThanhTien)}</td></tr>");
            if (dh.TienGiam > 0)
                sb.Append($"<tr><td colspan=2 style=\"padding:8px\">Giảm giá</td><td align=right style=\"padding:8px\">- {WebHelper.Tien(dh.TienGiam)}</td></tr>");
            sb.Append($"<tr><td colspan=2 style=\"padding:8px\"><b>Tổng thanh toán</b></td><td align=right style=\"padding:8px\"><b>{WebHelper.Tien(dh.TongTien)}</b></td></tr></table>")
              .Append($"<p><b>Giao tới:</b> {E(dh.DiaChiGiao)}<br/><b>Thanh toán:</b> {E(dh.TenPTTT)} ({E(dh.TrangThaiThanhToan)})</p>")
              .Append("<p style=\"color:#6b7785;font-size:13px\">Bạn sẽ nhận được thông báo khi đơn hàng thay đổi trạng thái. Trân trọng, SportZone.</p></div>");
            return sb.ToString();
        }
    }
}
