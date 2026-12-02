using System.Text.RegularExpressions;
using SportZoneWeb.DAL;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;
using SportZoneWeb.Utils;

namespace SportZoneWeb.BLL
{
    /// <summary>UC 1.2.10 Đặt hàng + UC 1.2.11 Thanh toán + UC 1.2.14 Áp dụng mã giảm giá.</summary>
    public class DonHangBLL
    {
        private readonly DonHangDAL donHangDAL = new();
        private readonly SanPhamDAL sanPhamDAL = new();
        private readonly GioHangDAL gioHangDAL = new();
        private readonly GioHangBLL gioHangBLL = new();
        private readonly MaGiamGiaBLL maGiamGiaBLL = new();
        private readonly ThanhToanBLL thanhToanBLL = new();
        private readonly LichSuDonHangDAL lichSuDAL = new();

        public int DatHang(int maKH, CheckoutVM vm)
        {
            string hoTen = (vm.HoTenNhan ?? "").Trim(), sdt = (vm.SDT ?? "").Trim(), diaChi = (vm.DiaChiGiao ?? "").Trim();
            if (hoTen == "" || sdt == "" || diaChi == "")
                throw new BusinessException("Vui lòng nhập đầy đủ thông tin giao hàng.");
            if (!thanhToanBLL.KiemTraPhuongThuc(vm.MaPTTT))
                throw new BusinessException("Vui lòng chọn một phương thức thanh toán", "MaPTTT");

            List<GioHangItemVM> items;
            if (vm.LaMuaNgay)
            {
                if (vm.MuaNgaySoLuong < 1 || vm.MuaNgaySoLuong > GioHangBLL.SoLuongToiDaMoiSanPham)
                    throw new BusinessException("Số lượng không hợp lệ.");
                items = gioHangBLL.LayMuaNgay(vm.MuaNgayMaSP.Value, vm.MuaNgaySoLuong);
                if (items.Count == 0) throw new GioHangThayDoiException("Sản phẩm không còn tồn tại.");
            }
            else
            {
                if (gioHangBLL.LayGioHang(maKH).Count == 0) throw new GioHangThayDoiException("Giỏ hàng của bạn đang trống");
                List<string> thayDoi = gioHangBLL.DieuChinhTheoTonKho(maKH);
                if (thayDoi.Count > 0) throw new GioHangThayDoiException(string.Join(" ", thayDoi) + " Vui lòng xem lại giỏ hàng.");
                items = gioHangBLL.LayGioHang(maKH);
                if (items.Count == 0) throw new GioHangThayDoiException("Giỏ hàng của bạn đang trống");
            }

            string code = MaGiamGiaBLL.ChuanHoaCode(vm.MaGiamGia);
            string diaChiGiao = $"{hoTen} - {sdt} - {diaChi}";
            if (diaChiGiao.Length > 255) diaChiGiao = diaChiGiao[..255];

            return DBConnect.RunInTransaction(t =>
            {
                List<(int MaSP, string TenSP, int SoLuong)> danhSachDat = vm.LaMuaNgay
                    ? items.Select(i => (i.MaSP, i.TenSP, i.SoLuong)).ToList()
                    : gioHangDAL.GetForCheckout(t, maKH).Rows.Cast<System.Data.DataRow>()
                        .Select(r => (r.Int("MaSP"), r.Str("TenSP"), r.Int("SoLuong"))).ToList();
                if (danhSachDat.Count == 0)
                    throw new GioHangThayDoiException("Giỏ hàng của bạn đang trống hoặc đơn hàng đã được xử lý.");

                decimal tamTinh = 0;
                var dong = new List<(int MaSP, int SoLuong, decimal DonGia)>();
                foreach (var i in danhSachDat)
                {
                    SanPhamDTO sp = sanPhamDAL.GetForUpdate(t, i.MaSP)
                        ?? throw new GioHangThayDoiException($"Sản phẩm \"{i.TenSP}\" không còn tồn tại. Vui lòng xem lại giỏ hàng.");
                    if (sp.SoLuongTon < i.SoLuong) throw new OutOfStockException(sp.MaSP, sp.TenSP, sp.SoLuongTon);
                    dong.Add((sp.MaSP, i.SoLuong, sp.GiaBan));
                    tamTinh += sp.GiaBan * i.SoLuong;
                }

                int? maMGG = null;
                decimal tienGiam = 0;
                if (code != "")
                {
                    ApDungMaResult kq = maGiamGiaBLL.ApDungKhiDatHang(t, code, tamTinh);
                    maMGG = kq.Ma.MaMGG;
                    tienGiam = kq.TienGiam;
                }

                int maDH = donHangDAL.Insert(t, new DonHangDTO
                {
                    TrangThai = TrangThaiDonHang.ChoXacNhan, DiaChiGiao = diaChiGiao,
                    TienGiam = tienGiam, TongTien = Math.Max(0, tamTinh - tienGiam),
                    MaKH = maKH, MaPTTT = vm.MaPTTT.Value, MaMGG = maMGG
                });
                foreach (var d in dong) donHangDAL.InsertChiTiet(t, maDH, d.MaSP, d.SoLuong, d.DonGia);
                if (!vm.LaMuaNgay && !gioHangDAL.Clear(maKH, t))
                    throw new GioHangThayDoiException("Giỏ hàng đã được xử lý. Vui lòng kiểm tra lại đơn hàng của bạn.");
                return maDH;
            });
        }

        public DonHangDTO LayDonHang(int maKH, int maDH) =>
            donHangDAL.GetById(maDH) is { } dh && dh.MaKH == maKH ? dh : null;

        public void GuiEmailXacNhan(int maKH, int maDH)
        {
            try
            {
                DonHangDTO dh = LayDonHang(maKH, maDH);
                KhachHangDTO kh = new TaiKhoanDAL().GetKHById(maKH);
                if (dh == null || kh == null || string.IsNullOrWhiteSpace(kh.Email)) return;
                EmailService.GuiNen(kh.Email, $"[SportZone] Xác nhận đơn hàng #DH{maDH}", EmailService.NoiDungXacNhanDon(dh, kh.HoTen));
            }
            catch (Exception ex) { EmailService.Logger?.LogError(ex, "Không gửi được email xác nhận đơn #DH{MaDH}", maDH); }
        }

        public List<DonHangDTO> LichSu(int maKH) => donHangDAL.GetByKhachHang(maKH);
        public List<LichSuDonHangDTO> LichSuTrangThai(int maDH) => lichSuDAL.GetByDonHang(maDH);

        public void HuyDon(int maKH, int maDH, string lyDo)
        {
            lyDo = (lyDo ?? "").Trim();
            if (lyDo == "") throw new BusinessException("Vui lòng chọn hoặc nhập lý do hủy đơn.");
            if (lyDo.Length > 200) lyDo = lyDo[..200];
            DonHangDTO dh = LayDonHang(maKH, maDH) ?? throw new BusinessException($"Không tìm thấy đơn hàng #DH{maDH}.");
            if (!DBConnect.RunInTransaction(t => donHangDAL.HuyDon(t, maKH, maDH, "Khách hàng hủy: " + lyDo)))
                throw new BusinessException($"Chỉ hủy được đơn đang ở trạng thái \"Chờ xác nhận\". Đơn #DH{maDH} hiện: {dh.TrangThai}.");
        }

        public OrdersVM LichSu(int maKH, string trangThai)
        {
            List<DonHangDTO> tatCa = donHangDAL.GetByKhachHang(maKH);
            string tt = TrangThaiDonHang.TatCa.Contains(trangThai) ? trangThai : null;
            return new OrdersVM
            {
                TrangThai = tt, TongSo = tatCa.Count,
                DonHangs = tt == null ? tatCa : tatCa.Where(d => d.TrangThai == tt).ToList(),
                SoLuongTheoTrangThai = tatCa.GroupBy(d => d.TrangThai).ToDictionary(g => g.Key, g => g.Count())
            };
        }

        public List<DiaChiGiaoItem> DiaChiDaDung(int maKH, KhachHangDTO kh)
        {
            var result = new List<DiaChiGiaoItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (kh != null && !string.IsNullOrWhiteSpace(kh.DiaChi)) seen.Add(KhoaDiaChi(kh.HoTen, kh.SDT, kh.DiaChi));

            foreach (string raw in donHangDAL.GetDiaChiDaDung(maKH, 8))
            {
                DiaChiGiaoItem item = TachDiaChi(raw, kh);
                if (!string.IsNullOrWhiteSpace(item.DiaChi) && seen.Add(KhoaDiaChi(item.HoTen, item.SDT, item.DiaChi)))
                {
                    result.Add(item);
                    if (result.Count >= 4) break;
                }
            }
            return result;
        }

        private static string KhoaDiaChi(string hoTen, string sdt, string diaChi) =>
            $"{(hoTen ?? "").Trim()}|{(sdt ?? "").Trim()}|{(diaChi ?? "").Trim()}";

        private static DiaChiGiaoItem TachDiaChi(string raw, KhachHangDTO kh)
        {
            raw = (raw ?? "").Trim();
            string[] p = raw.Split(" - ", 3, StringSplitOptions.None);
            return p.Length == 3 && Regex.IsMatch(p[1].Trim(), @"^0\d{9,10}$")
                ? new DiaChiGiaoItem { HoTen = p[0].Trim(), SDT = p[1].Trim(), DiaChi = p[2].Trim() }
                : new DiaChiGiaoItem { HoTen = (kh?.HoTen ?? "").Trim(), SDT = (kh?.SDT ?? "").Trim(), DiaChi = raw };
        }
    }
}
