using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportZoneWeb.BLL;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;
using SportZoneWeb.Utils;

namespace SportZoneWeb.Controllers
{
    /// <summary>Đăng nhập, đăng ký, hồ sơ, đổi/quên mật khẩu, sổ địa chỉ và quản lý đơn hàng khách hàng.</summary>
    public class AccountController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly TaiKhoanBLL _taiKhoanBLL = new();
        private readonly DonHangBLL _donHangBLL = new();
        private readonly GioHangBLL _gioHangBLL = new();
        private readonly DiaChiBLL _diaChiBLL = new();

        public AccountController(IWebHostEnvironment env) => _env = env;

        private Task DangNhapCookie(KhachHangDTO kh)
        {
            Claim[] claims =
            {
                new(ClaimTypes.Name, kh.TenDangNhap),
                new(ClaimTypes.GivenName, kh.HoTen ?? kh.TenDangNhap),
                new(ClaimTypes.Email, kh.Email ?? ""),
                new(WebHelper.ClaimMaKH, kh.MaKH.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });
        }

        private IActionResult QuayLai(string returnUrl) =>
            Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home");

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            if (Request.Query["blocked"] == "1")
                TempData["Warn"] = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ cửa hàng để được hỗ trợ.";
            return User.MaKH().HasValue ? QuayLai(returnUrl) : View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);
            try
            {
                KhachHangDTO kh = _taiKhoanBLL.DangNhapKH(model.TenDangNhap, model.MatKhau);
                await DangNhapCookie(kh);
                TempData["Success"] = $"Xin chào {kh.HoTen}!";
                return QuayLai(model.ReturnUrl);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError("", ex.Message);
                model.MatKhau = "";
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterVM());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM model, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);
            try
            {
                var kh = new KhachHangDTO
                {
                    HoTen = model.HoTen, TenDangNhap = model.TenDangNhap,
                    Email = model.Email, SDT = model.SDT, DiaChi = model.DiaChi
                };
                kh.MaKH = _taiKhoanBLL.DangKy(kh, model.MatKhau);
                await DangNhapCookie(kh);
                TempData["Success"] = $"Đăng ký tài khoản thành công. Chào mừng {kh.HoTen}!";
                return QuayLai(returnUrl);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(ex.TenTruong ?? "", ex.Message);
                return View(model);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            TempData["Success"] = "Bạn đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

        [Authorize, HttpGet]
        public IActionResult Profile()
        {
            KhachHangDTO kh = _taiKhoanBLL.GetById(User.MaKH().Value);
            return kh == null ? RedirectToAction("Login")
                : View(new HoSoVM { TenDangNhap = kh.TenDangNhap, HoTen = kh.HoTen, SDT = kh.SDT, Email = kh.Email, DiaChi = kh.DiaChi });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(HoSoVM model)
        {
            KhachHangDTO kh = _taiKhoanBLL.GetById(User.MaKH().Value);
            if (kh == null) return RedirectToAction("Login");
            model.TenDangNhap = kh.TenDangNhap;
            if (!ModelState.IsValid) return View(model);
            try
            {
                _taiKhoanBLL.CapNhatHoSo(kh, model.HoTen, model.SDT, model.Email, model.DiaChi);
                if (!string.IsNullOrWhiteSpace(model.DiaChi) && model.DiaChi.Trim().Length >= 5)
                    _diaChiBLL.DongBoMacDinh(kh.MaKH, model.HoTen, model.SDT, model.DiaChi);
            }
            catch (BusinessException ex) { ModelState.AddModelError(ex.TenTruong ?? "", ex.Message); return View(model); }

            await DangNhapCookie(_taiKhoanBLL.GetById(kh.MaKH));
            TempData["Success"] = "Cập nhật hồ sơ thành công.";
            return RedirectToAction("Profile");
        }

        [Authorize, HttpGet]
        public IActionResult ChangePassword() => View(new DoiMatKhauVM());

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult ChangePassword(DoiMatKhauVM model)
        {
            if (!ModelState.IsValid) return View(model);
            try { _taiKhoanBLL.DoiMatKhau(User.MaKH().Value, model.MatKhauCu, model.MatKhauMoi); }
            catch (BusinessException ex) { ModelState.AddModelError(ex.TenTruong ?? "", ex.Message); return View(new DoiMatKhauVM()); }

            TempData["Success"] = "Đổi mật khẩu thành công. Lần đăng nhập sau hãy dùng mật khẩu mới.";
            return RedirectToAction("Profile");
        }

        [HttpGet]
        public IActionResult ForgotPassword() => View(new QuenMatKhauVM());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(QuenMatKhauVM model)
        {
            if (!ModelState.IsValid) return View(model);
            KhachHangDTO kh;
            try { kh = _taiKhoanBLL.TimTaiKhoan(model.TenDangNhapHoacEmail); }
            catch (BusinessException ex) { ModelState.AddModelError(nameof(model.TenDangNhapHoacEmail), ex.Message); return View(model); }

            if (!EmailService.DaCauHinh && !_env.IsDevelopment())
            {
                ModelState.AddModelError("", "Hệ thống gửi email chưa được cấu hình. Vui lòng liên hệ cửa hàng để được hỗ trợ đặt lại mật khẩu.");
                return View(model);
            }

            var otp = new OtpInfo
            {
                MaKH = kh.MaKH,
                Ma = RandomNumberGenerator.GetInt32(0, 1000000).ToString("000000"),
                HetHan = DateTime.Now.AddMinutes(5),
                EmailAn = AnEmail(kh.Email)
            };
            HttpContext.Session.SetJson(SessionStore.KeyOtp, otp);
            if (EmailService.DaCauHinh)
            {
                EmailService.GuiNen(kh.Email, "[SportZone] Mã OTP đặt lại mật khẩu",
                    $"<p>Xin chào <b>{System.Net.WebUtility.HtmlEncode(kh.HoTen)}</b>,</p>" +
                    $"<p>Mã OTP đặt lại mật khẩu SportZone của bạn là: <b style=\"font-size:20px;letter-spacing:3px\">{otp.Ma}</b></p>" +
                    "<p>Mã có hiệu lực trong 5 phút. Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</p>");
                TempData["Success"] = $"Mã OTP đã được gửi tới email {otp.EmailAn}. Mã có hiệu lực trong 5 phút.";
            }
            else
            {
                TempData["Success"] = $"Mã OTP cho email {otp.EmailAn} có hiệu lực trong 5 phút.";
                TempData["OtpDemo"] = otp.Ma;
            }
            return RedirectToAction("ResetPassword");
        }

        [HttpGet]
        public IActionResult ResetPassword() =>
            HttpContext.Session.GetJson<OtpInfo>(SessionStore.KeyOtp) is { } otp
                ? View(new DatLaiMatKhauVM { EmailAn = otp.EmailAn })
                : RedirectToAction("ForgotPassword");

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult ResetPassword(DatLaiMatKhauVM model)
        {
            OtpInfo otp = HttpContext.Session.GetJson<OtpInfo>(SessionStore.KeyOtp);
            if (otp == null)
            {
                TempData["Warn"] = "Phiên đặt lại mật khẩu đã kết thúc. Vui lòng yêu cầu mã OTP mới.";
                return RedirectToAction("ForgotPassword");
            }
            model.EmailAn = otp.EmailAn;
            if (DateTime.Now > otp.HetHan)
            {
                HttpContext.Session.Remove(SessionStore.KeyOtp);
                TempData.Remove("OtpDemo");
                TempData["Warn"] = "Mã OTP đã hết hạn. Vui lòng yêu cầu mã mới.";
                return RedirectToAction("ForgotPassword");
            }
            bool showDemo = _env.IsDevelopment() && !EmailService.DaCauHinh;
            if (!ModelState.IsValid)
            {
                if (showDemo) TempData["OtpDemo"] = otp.Ma;
                return View(model);
            }

            if (model.MaOTP != otp.Ma)
            {
                if (++otp.SoLanSai >= 5)
                {
                    HttpContext.Session.Remove(SessionStore.KeyOtp);
                    TempData.Remove("OtpDemo");
                    TempData["Warn"] = "Nhập sai mã OTP quá 5 lần. Vui lòng yêu cầu mã mới.";
                    return RedirectToAction("ForgotPassword");
                }
                HttpContext.Session.SetJson(SessionStore.KeyOtp, otp);
                if (showDemo) TempData["OtpDemo"] = otp.Ma;
                ModelState.AddModelError(nameof(model.MaOTP), $"Mã OTP không đúng (còn {5 - otp.SoLanSai} lần thử).");
                return View(model);
            }

            try { _taiKhoanBLL.DatLaiMatKhau(otp.MaKH, model.MatKhauMoi); }
            catch (BusinessException ex)
            {
                if (showDemo) TempData["OtpDemo"] = otp.Ma;
                ModelState.AddModelError(ex.TenTruong ?? "", ex.Message);
                return View(model);
            }

            HttpContext.Session.Remove(SessionStore.KeyOtp);
            TempData.Remove("OtpDemo");
            TempData["Success"] = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập bằng mật khẩu mới.";
            return RedirectToAction("Login");
        }

        private static string AnEmail(string email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains('@')) return "đã đăng ký";
            int at = email.IndexOf('@');
            string ten = email[..at], giu = ten.Length <= 2 ? ten[..1] : ten[..2];
            return giu + new string('*', Math.Max(3, ten.Length - giu.Length)) + email[at..];
        }

        private static DiaChiVM ToVM(DiaChiGiaoHangDTO d) =>
            new() { Id = d.MaDC, HoTenNhan = d.HoTenNhan, SDT = d.SDT, DiaChi = d.DiaChi, MacDinh = d.MacDinh };

        private List<DiaChiVM> LayDiaChi() => _diaChiBLL.LayDanhSach(User.MaKH().Value).Select(ToVM).ToList();

        [Authorize, HttpGet]
        public IActionResult Addresses(int? sua = null)
        {
            var vm = new SoDiaChiVM { DanhSach = LayDiaChi() };
            if (sua.HasValue && vm.DanhSach.FirstOrDefault(d => d.Id == sua.Value) is { } dc)
                vm.Form = new DiaChiVM { Id = dc.Id, HoTenNhan = dc.HoTenNhan, SDT = dc.SDT, DiaChi = dc.DiaChi, MacDinh = dc.MacDinh };
            else
            {
                KhachHangDTO kh = _taiKhoanBLL.GetById(User.MaKH().Value);
                vm.Form = new DiaChiVM { HoTenNhan = kh?.HoTen, SDT = kh?.SDT, MacDinh = vm.DanhSach.Count == 0 };
            }
            return View(vm);
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult SaveAddress([Bind(Prefix = "Form")] DiaChiVM model)
        {
            if (!ModelState.IsValid) return View("Addresses", new SoDiaChiVM { DanhSach = LayDiaChi(), Form = model });
            try
            {
                _diaChiBLL.Luu(new DiaChiGiaoHangDTO
                {
                    MaDC = model.Id, MaKH = User.MaKH().Value,
                    HoTenNhan = model.HoTenNhan, SDT = model.SDT, DiaChi = model.DiaChi
                }, model.MacDinh);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("Addresses", new SoDiaChiVM { DanhSach = LayDiaChi(), Form = model });
            }
            TempData["Success"] = model.Id == 0 ? "Đã thêm địa chỉ mới." : "Đã cập nhật địa chỉ.";
            return RedirectToAction("Addresses");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult DeleteAddress(int id)
        {
            if (_diaChiBLL.Xoa(User.MaKH().Value, id)) TempData["Success"] = "Đã xóa địa chỉ.";
            return RedirectToAction("Addresses");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult SetDefaultAddress(int id)
        {
            if (_diaChiBLL.DatMacDinh(User.MaKH().Value, id)) TempData["Success"] = "Đã đặt làm địa chỉ mặc định.";
            else TempData["Warn"] = "Không tìm thấy địa chỉ cần đặt mặc định.";
            return RedirectToAction("Addresses");
        }

        [Authorize]
        public IActionResult Orders(string trangThai = null) => View(_donHangBLL.LichSu(User.MaKH().Value, trangThai));

        [Authorize]
        public IActionResult OrderDetail(int id)
        {
            DonHangDTO dh = _donHangBLL.LayDonHang(User.MaKH().Value, id);
            if (dh == null) { TempData["Warn"] = $"Không tìm thấy đơn hàng #DH{id}."; return RedirectToAction("Orders"); }
            return View(new ChiTietDonVM
            {
                DonHang = dh,
                Moc = ChiTietDonVM.TaoMoc(dh, _donHangBLL.LichSuTrangThai(dh.MaDH)),
                CoTheHuy = dh.TrangThai == TrangThaiDonHang.ChoXacNhan
            });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult CancelOrder(int id, string lyDo, string lyDoKhac)
        {
            try
            {
                DonHangDTO dh = _donHangBLL.LayDonHang(User.MaKH().Value, id);
                _donHangBLL.HuyDon(User.MaKH().Value, id, lyDo == "Lý do khác" ? lyDoKhac : lyDo);
                TempData["Success"] = $"Đã hủy đơn hàng #DH{id}." + (dh?.MaMGG != null ? $" Lượt dùng mã {dh.CodeMGG} đã được hoàn lại." : "");
            }
            catch (BusinessException ex) { TempData["Warn"] = ex.Message; }
            return RedirectToAction("OrderDetail", new { id });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public IActionResult Reorder(int id)
        {
            int maKH = User.MaKH().Value;
            DonHangDTO dh = _donHangBLL.LayDonHang(maKH, id);
            if (dh == null) return RedirectToAction("Orders");

            int thanhCong = 0;
            var loi = new List<string>();
            foreach (ChiTietDonHangDTO ct in dh.ChiTiet)
            {
                KetQua kq = _gioHangBLL.ThemVaoGio(maKH, ct.MaSP, ct.SoLuong);
                if (kq.ThanhCong) thanhCong++; else loi.Add(kq.ThongBao);
            }
            if (thanhCong > 0) TempData["Success"] = $"Đã thêm {thanhCong}/{dh.ChiTiet.Count} sản phẩm của đơn #DH{id} vào giỏ hàng.";
            if (loi.Count > 0) TempData["Warn"] = string.Join(" ", loi);
            return RedirectToAction("Index", "Cart");
        }
    }
}
