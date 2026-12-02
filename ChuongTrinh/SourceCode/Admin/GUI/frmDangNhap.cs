using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SportZoneAdmin.BLL;
using SportZoneAdmin.DAL;
using SportZoneAdmin.Utils;

namespace SportZoneAdmin.GUI
{
    /// <summary>UC 1.2.1.1 - Đăng nhập (Quản trị viên - Desktop).</summary>
    public class frmDangNhap : Form
    {
        private readonly TaiKhoanBLL taiKhoanBLL = new TaiKhoanBLL();
        private string serverName = ".";
        private readonly TextBox txtUser, txtPass;
        private readonly Button btnLogin, btnExit;
        private readonly Label lblStatus;

        public frmDangNhap()
        {
            Text = "Đăng nhập - SportZone Admin";
            Icon = UiHelper.AppIcon;
            Font = UiHelper.BaseFont;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(880, 500);
            BackColor = Color.White;

            var brand = new Panel { Dock = DockStyle.Left, Width = 380 };
            brand.Paint += PaintBrand;

            var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            const int x = 64, w = 372;
            var lblFont = new Font("Segoe UI Semibold", 9.75F);

            var lblTitle = new Label { Text = "Đăng nhập", Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = UiHelper.TextColor, AutoSize = true, Location = new Point(x - 3, 66) };
            var lblSub = new Label { Text = "Chào mừng trở lại! Đăng nhập để quản lý cửa hàng.", ForeColor = UiHelper.Muted, AutoSize = true, Location = new Point(x, 114) };
            var lblUser = new Label { Text = "Tên đăng nhập", Font = lblFont, ForeColor = UiHelper.TextColor, AutoSize = true, Location = new Point(x, 160) };
            txtUser = new TextBox { Text = "admin" };
            var boxUser = new InputBox(Glyph.User, txtUser) { Location = new Point(x, 184), Width = w };

            var lblPass = new Label { Text = "Mật khẩu", Font = lblFont, ForeColor = UiHelper.TextColor, AutoSize = true, Location = new Point(x, 244) };
            txtPass = new TextBox { UseSystemPasswordChar = true };
            var boxPass = new InputBox(Glyph.Lock, txtPass, true) { Location = new Point(x, 268), Width = w };

            btnLogin = UiHelper.MakeButton("Đăng nhập", UiHelper.Primary, w);
            btnLogin.Height = 46; btnLogin.Font = new Font("Segoe UI Semibold", 11F); btnLogin.Location = new Point(x, 338);
            btnExit = UiHelper.MakeButton("Thoát", UiHelper.Gray, w);
            btnExit.Height = 40; btnExit.Location = new Point(x, 396);

            lblStatus = new Label { Text = "", ForeColor = UiHelper.Muted, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(x, 448), Size = new Size(w, 24) };

            right.Controls.AddRange(new Control[] { lblTitle, lblSub, lblUser, boxUser, lblPass, boxPass, btnLogin, btnExit, lblStatus });
            Controls.AddRange(new Control[] { right, brand });

            AcceptButton = btnLogin;
            CancelButton = btnExit;
            btnLogin.Click += BtnLogin_Click;
            btnExit.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            try { serverName = DBConnect.GetServerName(); }
            catch (Exception ex) { serverName = "."; UiHelper.Warn(this, ex.Message); }
            Shown += (s, e) => txtPass.Focus();
        }

        private static void PaintBrand(object sender, PaintEventArgs e)
        {
            var p = (Panel)sender;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new LinearGradientBrush(p.ClientRectangle, UiHelper.PrimaryDark, UiHelper.Primary, 60F))
                g.FillRectangle(bg, p.ClientRectangle);
            using (var b = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
            {
                g.FillEllipse(b, p.Width - 170, -90, 280, 280);
                g.FillEllipse(b, -120, p.Height - 170, 260, 260);
            }

            UiHelper.DrawShopLogo(g, new Rectangle(42, 48, 66, 68));
            using (var f = new Font("Segoe UI", 23F, FontStyle.Bold))
            {
                const TextFormatFlags tf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                Size sportSize = TextRenderer.MeasureText(g, "SPORT", f, Size.Empty, tf);
                TextRenderer.DrawText(g, "SPORT", f, new Point(42, 130), Color.White, tf);
                TextRenderer.DrawText(g, "ZONE", f, new Point(42 + sportSize.Width, 130), UiHelper.Accent, tf);
            }
            using (var f = new Font("Segoe UI", 11F))
                TextRenderer.DrawText(g, "Phân hệ quản trị cửa hàng\ndụng cụ thể thao chính hãng", f, new Rectangle(44, 178, p.Width - 80, 50), Color.FromArgb(203, 215, 230), TextFormatFlags.WordBreak);

            string[] features = { "Quản lý sản phẩm, tồn kho và nhập kho", "Xử lý đơn hàng đặt từ website", "Mã giảm giá và thống kê doanh thu" };
            int y = 268;
            foreach (string ft in features)
            {
                var circle = new Rectangle(44, y, 26, 26);
                using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillEllipse(b, circle);
                TextRenderer.DrawText(g, Glyph.Check, UiHelper.IconFont(9F), circle, UiHelper.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, ft, UiHelper.BaseFont, new Rectangle(82, y, p.Width - 110, 26), Color.White, TextFormatFlags.VerticalCenter);
                y += 42;
            }
            TextRenderer.DrawText(g, "Nhóm 07 · Trường Đại học Sài Gòn", UiHelper.SmallFont, new Point(44, p.Height - 46), Color.FromArgb(160, 178, 200));
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string server = string.IsNullOrWhiteSpace(serverName) ? "." : serverName.Trim();
            if (ChuanBiCSDL(server) == null) return;

            if (UiHelper.Try(this, () => Session.CurrentAdmin = taiKhoanBLL.DangNhapQuanTri(txtUser.Text, txtPass.Text)))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else { txtPass.SelectAll(); txtPass.Focus(); }
        }

        private void BaoTrangThai(string text) { lblStatus.Text = text; lblStatus.Refresh(); }

        private string ChuanBiCSDL(string server)
        {
            Cursor = Cursors.WaitCursor;
            btnLogin.Enabled = false;
            try
            {
                BaoTrangThai($"Đang kết nối máy chủ SQL \"{server}\"...");
                if (!DatabaseInitializer.CanConnectServer(server, out string loi))
                {
                    BaoTrangThai("Đang tự dò máy chủ SQL Server trên máy...");
                    string found = DatabaseInitializer.FindServer(null);
                    if (found == null)
                    {
                        UiHelper.Warn(this, "Không tìm thấy SQL Server nào trên máy.\n\n" +
                            "• Mở Visual Studio Installer → Modify → Individual components → tick\n" +
                            "  \"SQL Server Express LocalDB\" rồi cài đặt, sau đó chạy lại chương trình.\n" +
                            "• Hoặc cài SQL Server Express / Developer và cấu hình Data Source trong App.config.\n\n" +
                            $"Chi tiết ({server}): {loi}");
                        return null;
                    }
                    if (!UiHelper.Confirm(this, $"Không kết nối được máy chủ \"{server}\".\nĐã tìm thấy máy chủ SQL \"{found}\". Dùng máy chủ này?"))
                        return null;
                    server = serverName = found;
                }

                if (!string.Equals(server, DBConnect.GetServerName(), StringComparison.OrdinalIgnoreCase))
                    DBConnect.SaveServerName(server);

                BaoTrangThai("Đang kiểm tra CSDL SportZoneDB...");
                if (DatabaseInitializer.EnsureDatabase(server))
                    UiHelper.Info(this, $"Chưa có CSDL SportZoneDB nên chương trình đã tự khởi tạo trên máy chủ \"{server}\".");

                DBConnect.TestConnection();
                return server;
            }
            catch (SqlException ex)
            {
                UiHelper.Warn(this, $"Lỗi khi kết nối / tạo CSDL SportZoneDB trên máy chủ \"{server}\".\n\nCó thể chạy tay file Database\\SportZoneDB.sql trong SSMS.\n\nChi tiết: {ex.Message}");
                return null;
            }
            catch (Exception ex) { UiHelper.Warn(this, "Lỗi cấu hình kết nối: " + ex.Message); return null; }
            finally { BaoTrangThai(""); btnLogin.Enabled = true; Cursor = Cursors.Default; }
        }
    }
}
