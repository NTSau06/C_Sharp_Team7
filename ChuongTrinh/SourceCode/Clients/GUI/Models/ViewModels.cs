using System.ComponentModel.DataAnnotations;
using SportZoneWeb.DTO;

namespace SportZoneWeb.Models
{
    public class KetQua
    {
        public bool ThanhCong { get; set; }
        public string ThongBao { get; set; }
        public static KetQua Ok(string msg) => new() { ThanhCong = true, ThongBao = msg };
        public static KetQua Loi(string msg) => new() { ThanhCong = false, ThongBao = msg };
    }

    public class ProductListVM
    {
        public string TieuDe { get; set; }
        public string MoTa { get; set; }
        public SanPhamFilter BoLoc { get; set; } = new();
        public List<SanPhamDTO> SanPhams { get; set; } = new();
        public string ThongBao { get; set; }
        public string TuKhoa { get; set; }
        public DanhMucDTO DanhMuc { get; set; }
        public List<DanhMucDTO> DanhMucs { get; set; } = new();
        public bool LaTrangTimKiem => DanhMuc == null;

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = SanPhamFilter.PageSize;
        public int TotalItems { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalItems / (double)PageSize));
        public int TuSo => TotalItems == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int DenSo => Math.Min(TotalItems, Page * PageSize);
    }

    public class KetQuaTrang<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalItems / (double)PageSize));
    }

    public class HomeVM
    {
        public List<DanhMucDTO> DanhMucs { get; set; } = new();
        public List<SanPhamDTO> MoiNhat { get; set; } = new();
        public List<SanPhamDTO> BanChay { get; set; } = new();
        public List<MaGiamGiaDTO> KhuyenMai { get; set; } = new();
        public List<SanPhamDTO> DaXem { get; set; } = new();
        public string ThongBao { get; set; }
    }

    public class ProductDetailVM
    {
        public SanPhamDTO SanPham { get; set; }
        public List<SanPhamDTO> LienQuan { get; set; } = new();
        public List<MaGiamGiaDTO> MaGiamGia { get; set; } = new();
        public int TrongGio { get; set; }
        public bool YeuThich { get; set; }
        public List<SanPhamDTO> DaXem { get; set; } = new();
        public List<DanhGiaDTO> DanhGias { get; set; } = new();
        public double DiemTrungBinh => DanhGias.Count == 0 ? 0 : DanhGias.Average(d => d.SoSao);
        public int DemSao(int soSao) => DanhGias.Count(d => d.SoSao == soSao);
        public bool DuocDanhGia { get; set; }
        public DanhGiaDTO DanhGiaCuaToi { get; set; }
    }

    public class GioHangItemVM
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string HinhAnh { get; set; }
        public int MaDM { get; set; }
        public string TenDM { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public int SoLuongTon { get; set; }
        public decimal ThanhTien => DonGia * SoLuong;
        public bool VuotTonKho => SoLuong > SoLuongTon;
        public int ToiDa => Math.Min(SoLuongTon, BLL.GioHangBLL.SoLuongToiDaMoiSanPham);
    }

    public class CartVM
    {
        public List<GioHangItemVM> Items { get; set; } = new();
        public decimal TamTinh { get; set; }
        public string MaGiamGia { get; set; }
        public decimal TienGiam { get; set; }
        public string ThongBaoMa { get; set; }
        public decimal TongCong => Math.Max(0, TamTinh - TienGiam);
        public List<MaGiamGiaDTO> MaGoiY { get; set; } = new();
    }

    public class DiaChiGiaoItem
    {
        public string HoTen { get; set; }
        public string SDT { get; set; }
        public string DiaChi { get; set; }
        public bool CoDiaChi => !string.IsNullOrWhiteSpace(DiaChi);
    }

    public class CheckoutVM
    {
        public string ChonDiaChi { get; set; } = "account";
        public bool LuuDiaChiMacDinh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận"), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự"), Display(Name = "Họ tên người nhận")]
        public string HoTenNhan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại"), RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại gồm 10-11 chữ số, bắt đầu bằng 0"), Display(Name = "Số điện thoại")]
        public string SDT { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng"), StringLength(200, MinimumLength = 5, ErrorMessage = "Địa chỉ từ 5 đến 200 ký tự"), Display(Name = "Địa chỉ nhận hàng")]
        public string DiaChiGiao { get; set; }

        [Display(Name = "Phương thức thanh toán")]
        public int? MaPTTT { get; set; }

        [Display(Name = "Mã giảm giá")]
        public string MaGiamGia { get; set; }

        public int? MuaNgayMaSP { get; set; }
        public int MuaNgaySoLuong { get; set; } = 1;
        public bool LaMuaNgay => MuaNgayMaSP.HasValue;

        public DiaChiGiaoItem TaiKhoanMacDinh { get; set; } = new();
        public List<DiaChiGiaoItem> DiaChiDaDung { get; set; } = new();
        public List<GioHangItemVM> Items { get; set; } = new();
        public List<PhuongThucThanhToanDTO> PhuongThucs { get; set; } = new();
        public decimal TamTinh { get; set; }
        public decimal TienGiam { get; set; }
        public string ThongBaoMa { get; set; }
        public decimal TongTien => Math.Max(0, TamTinh - TienGiam);
    }

    public class LoginVM
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập hoặc email"), Display(Name = "Tên đăng nhập / Email")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), DataType(DataType.Password), Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        public string ReturnUrl { get; set; }
    }

    public class RegisterVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên"), StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự"), Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập"), RegularExpression(@"^[a-zA-Z0-9_.]{4,50}$", ErrorMessage = "Tên đăng nhập 4-50 ký tự, chỉ gồm chữ không dấu, số, '_' hoặc '.'"), Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email"), RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Email không đúng định dạng (ví dụ: ten@gmail.com)"), StringLength(100, ErrorMessage = "Email tối đa 100 ký tự"), Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại"), RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại gồm 10-11 chữ số, bắt đầu bằng 0"), Display(Name = "Số điện thoại")]
        public string SDT { get; set; }

        [StringLength(200, ErrorMessage = "Địa chỉ tối đa 200 ký tự"), Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự"), DataType(DataType.Password), Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu"), Compare("MatKhau", ErrorMessage = "Mật khẩu nhập lại không khớp"), DataType(DataType.Password), Display(Name = "Nhập lại mật khẩu")]
        public string XacNhanMatKhau { get; set; }
    }

    public class OrdersVM
    {
        public List<DonHangDTO> DonHangs { get; set; } = new();
        public string TrangThai { get; set; }
        public int TongSo { get; set; }
        public Dictionary<string, int> SoLuongTheoTrangThai { get; set; } = new();
        public int Dem(string tt) => SoLuongTheoTrangThai.TryGetValue(tt, out int n) ? n : 0;
    }

    public class ErrorVM
    {
        public string TieuDe { get; set; }
        public string ThongBao { get; set; }
    }

    public class DemoPaymentVM
    {
        public int MaDH { get; set; }
        public decimal TongTien { get; set; }
        public string TenCong { get; set; }
        public string QrDataUri { get; set; }
        public string ScanUrl { get; set; }
        public string StatusUrl { get; set; }
        public string SuccessUrl { get; set; }
    }

    public class DemoPaymentScanVM
    {
        public int MaDH { get; set; }
        public bool ThanhToanThanhCong { get; set; }
    }

    public class LienHeVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên"), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự"), Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không đúng định dạng (ví dụ: ten@gmail.com)"), Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề"), StringLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự"), Display(Name = "Tiêu đề")]
        public string TieuDe { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung"), StringLength(2000, MinimumLength = 10, ErrorMessage = "Nội dung từ 10 đến 2000 ký tự"), Display(Name = "Nội dung")]
        public string NoiDung { get; set; }
    }
}
