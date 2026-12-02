using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportZoneWeb.BLL;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;
using SportZoneWeb.Utils;

namespace SportZoneWeb.Controllers
{
    /// <summary>UC 1.2.10 Đặt hàng, UC 1.2.11 Thanh toán (yêu cầu đăng nhập trước khi vào trang thanh toán)</summary>
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly DonHangBLL _donHangBLL = new();
        private readonly ThanhToanBLL _thanhToanBLL = new();
        private readonly GioHangBLL _gioHangBLL = new();
        private readonly MaGiamGiaBLL _maGiamGiaBLL = new();
        private readonly TaiKhoanBLL _taiKhoanBLL = new();
        private readonly SanPhamBLL _sanPhamBLL = new();
        private readonly DiaChiBLL _diaChiBLL = new();

        private static string KhoaDiaChi(string hoTen, string sdt, string diaChi) =>
            $"{(hoTen ?? "").Trim()}|{(sdt ?? "").Trim()}|{(diaChi ?? "").Trim()}";

        private void NapDuLieu(int maKH, CheckoutVM vm)
        {
            vm.Items = vm.LaMuaNgay ? _gioHangBLL.LayMuaNgay(vm.MuaNgayMaSP.Value, vm.MuaNgaySoLuong) : _gioHangBLL.LayGioHang(maKH);
            vm.PhuongThucs = _thanhToanBLL.LayPhuongThuc();
            vm.TamTinh = _gioHangBLL.TinhTamTinh(vm.Items);
            vm.TienGiam = 0;
            vm.ThongBaoMa = null;
            vm.MaGiamGia = MaGiamGiaBLL.ChuanHoaCode(vm.MaGiamGia);
            if (vm.MaGiamGia != "")
            {
                ApDungMaResult kq = _maGiamGiaBLL.KiemTraMa(vm.MaGiamGia, vm.TamTinh);
                vm.ThongBaoMa = kq.ThongBao;
                if (kq.HopLe) vm.TienGiam = kq.TienGiam;
            }

            KhachHangDTO kh = _taiKhoanBLL.GetById(maKH);
            List<DiaChiGiaoHangDTO> soDiaChi = _diaChiBLL.LayDanhSach(maKH);
            DiaChiGiaoHangDTO macDinh = soDiaChi.FirstOrDefault(d => d.MacDinh);
            vm.TaiKhoanMacDinh = macDinh != null
                ? new DiaChiGiaoItem { HoTen = macDinh.HoTenNhan, SDT = macDinh.SDT, DiaChi = macDinh.DiaChi }
                : kh == null ? new DiaChiGiaoItem() : new DiaChiGiaoItem { HoTen = kh.HoTen, SDT = kh.SDT, DiaChi = kh.DiaChi };

            var daDung = new List<DiaChiGiaoItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (vm.TaiKhoanMacDinh.CoDiaChi)
                seen.Add(KhoaDiaChi(vm.TaiKhoanMacDinh.HoTen, vm.TaiKhoanMacDinh.SDT, vm.TaiKhoanMacDinh.DiaChi));

            foreach (DiaChiGiaoHangDTO dc in soDiaChi)
                if (!string.IsNullOrWhiteSpace(dc.DiaChi) && seen.Add(KhoaDiaChi(dc.HoTenNhan, dc.SDT, dc.DiaChi)))
                    daDung.Add(new DiaChiGiaoItem { HoTen = dc.HoTenNhan, SDT = dc.SDT, DiaChi = dc.DiaChi });
            foreach (DiaChiGiaoItem item in _donHangBLL.DiaChiDaDung(maKH, kh))
                if (!string.IsNullOrWhiteSpace(item.DiaChi) && seen.Add(KhoaDiaChi(item.HoTen, item.SDT, item.DiaChi)))
                    daDung.Add(item);

            vm.DiaChiDaDung = daDung;
            if (string.IsNullOrWhiteSpace(vm.ChonDiaChi)) vm.ChonDiaChi = "account";
        }

        private static void DienThongTinGiaoHang(CheckoutVM vm)
        {
            (vm.ChonDiaChi, vm.HoTenNhan, vm.SDT, vm.DiaChiGiao, vm.LuuDiaChiMacDinh, vm.MaPTTT) =
                ("account", vm.TaiKhoanMacDinh.HoTen, vm.TaiKhoanMacDinh.SDT, vm.TaiKhoanMacDinh.DiaChi, !vm.TaiKhoanMacDinh.CoDiaChi, null);
        }

        public IActionResult Index(int? maSP = null, int soLuong = 1)
        {
            int maKH = User.MaKH().Value;
            if (maSP.HasValue) return MuaNgay(maKH, maSP.Value, soLuong);

            var vm = new CheckoutVM { MaGiamGia = HttpContext.Session.GetString(CartController.SessionMaGiamGia) };
            NapDuLieu(maKH, vm);
            if (vm.Items.Count == 0) { TempData["Warn"] = "Giỏ hàng của bạn đang trống"; return RedirectToAction("Index", "Cart"); }

            List<string> thayDoi = _gioHangBLL.DieuChinhTheoTonKho(maKH);
            if (thayDoi.Count > 0)
            {
                TempData["Warn"] = string.Join(" ", thayDoi) + " Vui lòng xem lại giỏ hàng.";
                return RedirectToAction("Index", "Cart");
            }
            DienThongTinGiaoHang(vm);
            return View(vm);
        }

        private IActionResult MuaNgay(int maKH, int maSP, int soLuong)
        {
            SanPhamDTO sp = maSP > 0 ? _sanPhamBLL.GetById(maSP) : null;
            if (sp == null) { TempData["Warn"] = "Sản phẩm không tồn tại."; return RedirectToAction("Index", "Home"); }
            if (sp.HetHang) { TempData["Warn"] = $"Sản phẩm \"{sp.TenSP}\" đã hết hàng."; return RedirectToAction("Detail", "Product", new { id = maSP }); }

            int toiDa = Math.Min(sp.SoLuongTon, GioHangBLL.SoLuongToiDaMoiSanPham);
            if (soLuong > toiDa) TempData["Warn"] = $"{GioHangBLL.ThongBaoVuotTonKho(sp.SoLuongTon)}. Đã chỉnh về {toiDa}.";

            var vm = new CheckoutVM { MuaNgayMaSP = maSP, MuaNgaySoLuong = Math.Clamp(soLuong, 1, toiDa) };
            NapDuLieu(maKH, vm);
            DienThongTinGiaoHang(vm);
            return View("Index", vm);
        }

        private IActionResult QuayLaiKhiLoi(CheckoutVM vm, string thongBao)
        {
            TempData["Warn"] = thongBao;
            return vm.LaMuaNgay ? RedirectToAction("Detail", "Product", new { id = vm.MuaNgayMaSP }) : RedirectToAction("Index", "Cart");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Confirm(CheckoutVM vm)
        {
            int maKH = User.MaKH().Value;
            PhuongThucThanhToanDTO phuongThuc = _thanhToanBLL.LayPhuongThuc().FirstOrDefault(p => p.MaPTTT == vm.MaPTTT);
            if (phuongThuc == null)
                ModelState.AddModelError(nameof(CheckoutVM.MaPTTT), "Vui lòng chọn một phương thức thanh toán");
            else
            {
                string cong = CongThanhToan.NhanDang(phuongThuc.TenPTTT);
                if (!CongThanhToan.DemoMode && cong == CongThanhToan.VNPAY && !CongThanhToan.VnPayDaCauHinh)
                    ModelState.AddModelError(nameof(CheckoutVM.MaPTTT), "VNPay chưa được cấu hình. Vui lòng liên hệ cửa hàng hoặc chọn phương thức khác.");
                else if (!CongThanhToan.DemoMode && cong == CongThanhToan.MOMO && !CongThanhToan.MoMoDaCauHinh)
                    ModelState.AddModelError(nameof(CheckoutVM.MaPTTT), "MoMo chưa được cấu hình. Vui lòng liên hệ cửa hàng hoặc chọn phương thức khác.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    int maDH = _donHangBLL.DatHang(maKH, vm);
                    if (vm.LuuDiaChiMacDinh && !string.IsNullOrWhiteSpace(vm.DiaChiGiao))
                    {
                        _taiKhoanBLL.CapNhatDiaChiMacDinh(maKH, vm.DiaChiGiao);
                        try { _diaChiBLL.DongBoMacDinh(maKH, vm.HoTenNhan, vm.SDT, vm.DiaChiGiao); }
                        catch { }
                    }
                    if (!vm.LaMuaNgay) HttpContext.Session.Remove(CartController.SessionMaGiamGia);
                    if (CongThanhToan.NhanDang(phuongThuc.TenPTTT) != null)
                        return RedirectToAction("Start", "Payment", new { maDH });
                    _donHangBLL.GuiEmailXacNhan(maKH, maDH);
                    return RedirectToAction(nameof(Success), new { maDH });
                }
                catch (Exception ex) when (ex is OutOfStockException or GioHangThayDoiException) { return QuayLaiKhiLoi(vm, ex.Message); }
                catch (VoucherExpiredException ex)
                {
                    if (!vm.LaMuaNgay) HttpContext.Session.Remove(CartController.SessionMaGiamGia);
                    ModelState.AddModelError(nameof(CheckoutVM.MaGiamGia), ex.Message);
                }
                catch (BusinessException ex) { ModelState.AddModelError(ex.TenTruong ?? "", ex.Message); }
            }

            NapDuLieu(maKH, vm);
            return vm.Items.Count == 0 ? QuayLaiKhiLoi(vm, "Không còn sản phẩm để đặt hàng.") : View("Index", vm);
        }

        public IActionResult Success(int maDH)
        {
            DonHangDTO dh = _donHangBLL.LayDonHang(User.MaKH().Value, maDH);
            if (dh == null) return RedirectToAction("Orders", "Account");
            if (CongThanhToan.NhanDang(dh.TenPTTT) != null && dh.TrangThaiThanhToan != TrangThaiThanhToanDH.Da)
                return dh.TrangThai == TrangThaiDonHang.DaHuy
                    ? RedirectToAction("OrderDetail", "Account", new { id = maDH })
                    : RedirectToAction("Start", "Payment", new { maDH });
            return View(dh);
        }
    }
}
