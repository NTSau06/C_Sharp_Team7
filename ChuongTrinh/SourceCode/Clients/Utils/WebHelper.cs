using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace SportZoneWeb.Utils
{
    /// <summary>Hàm tiện ích dùng trong View / Controller</summary>
    public static class WebHelper
    {
        public static readonly CultureInfo VN = new("vi-VN");
        private static readonly string[] MauDM = { "#2C4A6B", "#2E7D32", "#1565C0", "#E65100", "#6A1B9A", "#C62828", "#00838F", "#AD1457" };

        public static string Tien(decimal v) => v.ToString("N0", VN) + " ₫";

        public const string ThuMucAnh = "/images/";
        public const string AnhMacDinh = "/images/placeholders/no-image.svg";
        public const string OnErrorAnh = "if(this.dataset.fb){this.remove();}else{this.dataset.fb='1';this.src='" + AnhMacDinh + "';}";

        public static string AnhSanPham(string hinhAnh)
        {
            if (string.IsNullOrWhiteSpace(hinhAnh)) return null;
            string ten = Path.GetFileName(hinhAnh.Trim().Replace('\\', '/'));
            if (ten == "") return null;
            if (ten.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) ten = Path.ChangeExtension(ten, ".jpg");
            return ThuMucAnh + Uri.EscapeDataString(ten);
        }

        public static string AnhHoacMacDinh(string hinhAnh) => AnhSanPham(hinhAnh) ?? AnhMacDinh;

        public static string VietTat(string ten)
        {
            if (string.IsNullOrWhiteSpace(ten)) return "SP";
            string[] p = ten.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return (p[0][..1] + (p.Length > 1 ? p[1][..1] : "")).ToUpper(VN);
        }

        public static string MauDanhMuc(int maDM) => MauDM[Math.Abs(maDM) % MauDM.Length];

        public static string IconDanhMuc(string tenDM) => (tenDM ?? "").ToLower(VN) switch
        {
            var t when t.Contains("bóng đá") => "⚽",
            var t when t.Contains("cầu lông") => "🏸",
            var t when t.Contains("bóng rổ") => "🏀",
            var t when t.Contains("gym") || t.Contains("fitness") => "🏋️",
            var t when t.Contains("chạy") => "🏃",
            var t when t.Contains("bơi") => "🏊",
            var t when t.Contains("bóng bàn") => "🏓",
            var t when t.Contains("tennis") || t.Contains("quần vợt") => "🎾",
            var t when t.Contains("bóng chuyền") => "🏐",
            _ => "🏅"
        };

        public static string AnhDanhMuc(string tenDM)
        {
            string file = (tenDM ?? "").ToLower(VN) switch
            {
                var t when t.Contains("bóng đá") => "bong-da",
                var t when t.Contains("cầu lông") => "cau-long",
                var t when t.Contains("bóng rổ") => "bong-ro",
                var t when t.Contains("gym") || t.Contains("fitness") => "gym-fitness",
                var t when t.Contains("chạy") => "chay-bo",
                var t when t.Contains("bơi") => "boi-loi",
                var t when t.Contains("bóng bàn") => "bong-ban",
                _ => "the-thao"
            };
            return $"/images/categories/{file}.svg";
        }

        public static IHtmlContent Anh(string hinhAnh, string tenSP, int maDM, string css = "")
        {
            var enc = HtmlEncoder.Default;
            string url = AnhHoacMacDinh(hinhAnh);
            string fb = url == AnhMacDinh ? " data-fb=\"1\"" : "";
            return new HtmlString(
                $"<div class=\"thumb {enc.Encode(css ?? "")}\" style=\"--c:{MauDanhMuc(maDM)}\">" +
                $"<span class=\"thumb-txt\">{enc.Encode(VietTat(tenSP))}</span>" +
                $"<img src=\"{enc.Encode(url)}\" alt=\"{enc.Encode(tenSP ?? "")}\" loading=\"lazy\"{fb} onerror=\"{OnErrorAnh}\" /></div>");
        }

        public const string ClaimMaKH = "MaKH";

        public static int? MaKH(this ClaimsPrincipal user) =>
            user?.Identity?.IsAuthenticated == true && int.TryParse(user.FindFirst(ClaimMaKH)?.Value, out int id) ? id : null;

        public static string HoTen(this ClaimsPrincipal user) =>
            user?.FindFirst(ClaimTypes.GivenName)?.Value ?? user?.Identity?.Name ?? "";
    }
}
