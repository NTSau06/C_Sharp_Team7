using System.Text.RegularExpressions;
using SportZoneWeb.DAL;
using SportZoneWeb.DTO;
using SportZoneWeb.Utils;

namespace SportZoneWeb.BLL
{
    /// <summary>UC 1.2.1.1 Đăng nhập, UC 1.2.1.2 Đăng ký và quản lý tài khoản khách hàng (Web)</summary>
    public class TaiKhoanBLL
    {
        private const string RxEmail = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        private const string RxSdt = @"^0\d{9,10}$";
        private const string RxUser = @"^[a-zA-Z0-9_.]{4,50}$";

        private readonly TaiKhoanDAL taiKhoanDAL = new();

        public KhachHangDTO DangNhapKH(string tenDN, string matKhau)
        {
            tenDN = (tenDN ?? "").Trim();
            if (tenDN == "" || string.IsNullOrEmpty(matKhau))
                throw new BusinessException("Vui lòng nhập tên đăng nhập và mật khẩu.");

            KhachHangDTO kh = taiKhoanDAL.GetKHByUsername(tenDN);
            if (kh == null || !PasswordHasher.Verify(matKhau, kh.MatKhau))
                throw new BusinessException("Sai tên đăng nhập hoặc mật khẩu.");
            if (!kh.TrangThai)
                throw new BusinessException("Tài khoản đã bị vô hiệu hóa (đã xóa). Vui lòng liên hệ cửa hàng để được hỗ trợ.");
            return kh;
        }

        public KhachHangDTO GetById(int maKH) => taiKhoanDAL.GetKHById(maKH);
        public bool TaiKhoanConHoatDong(int maKH) => taiKhoanDAL.IsActive(maKH);

        public KhachHangDTO TimTaiKhoan(string tenDangNhapHoacEmail)
        {
            string s = (tenDangNhapHoacEmail ?? "").Trim();
            if (s == "") throw new BusinessException("Vui lòng nhập tên đăng nhập hoặc email.");
            KhachHangDTO kh = taiKhoanDAL.GetKHByUsername(s);
            if (kh == null || !kh.TrangThai) throw new BusinessException("Không tìm thấy tài khoản với thông tin này.");
            return kh;
        }

        public void KiemTraHoSo(KhachHangDTO hienTai, string email, string sdt)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            sdt = (sdt ?? "").Trim();
            if (!string.Equals(email, hienTai.Email, StringComparison.OrdinalIgnoreCase) && taiKhoanDAL.ExistsEmail(email))
                throw new BusinessException($"Email \"{email}\" đã được sử dụng.", "Email");
            if (sdt != hienTai.SDT && taiKhoanDAL.ExistsSDT(sdt))
                throw new BusinessException($"Số điện thoại \"{sdt}\" đã được sử dụng.", "SDT");
        }

        public void CapNhatHoSo(KhachHangDTO hienTai, string hoTen, string sdt, string email, string diaChi)
        {
            hoTen = (hoTen ?? "").Trim();
            email = (email ?? "").Trim().ToLowerInvariant();
            sdt = (sdt ?? "").Trim();
            diaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
            if (hoTen.Length is < 2 or > 100) throw new BusinessException("Họ tên từ 2 đến 100 ký tự.", "HoTen");
            if (email.Length > 100 || !Regex.IsMatch(email, RxEmail)) throw new BusinessException("Email không đúng định dạng hoặc quá 100 ký tự.", "Email");
            if (!Regex.IsMatch(sdt, RxSdt)) throw new BusinessException("Số điện thoại không hợp lệ.", "SDT");
            if (diaChi != null && diaChi.Length > 200) throw new BusinessException("Địa chỉ tối đa 200 ký tự.", "DiaChi");
            KiemTraHoSo(hienTai, email, sdt);
            taiKhoanDAL.UpdateHoSo(hienTai.MaKH, hoTen, sdt, email, diaChi);
        }

        public void DoiMatKhau(int maKH, string matKhauCu, string matKhauMoi)
        {
            KiemTraDoiMatKhau(taiKhoanDAL.GetKHById(maKH), matKhauCu, matKhauMoi);
            taiKhoanDAL.UpdateMatKhau(maKH, PasswordHasher.Hash(matKhauMoi));
        }

        public void DatLaiMatKhau(int maKH, string matKhauMoi)
        {
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 6)
                throw new BusinessException("Mật khẩu mới tối thiểu 6 ký tự.", "MatKhauMoi");
            if (!taiKhoanDAL.UpdateMatKhau(maKH, PasswordHasher.Hash(matKhauMoi)))
                throw new BusinessException("Không tìm thấy tài khoản.");
        }

        public void KiemTraDoiMatKhau(KhachHangDTO kh, string matKhauCu, string matKhauMoi)
        {
            if (kh == null || !PasswordHasher.Verify(matKhauCu ?? "", kh.MatKhau))
                throw new BusinessException("Mật khẩu hiện tại không đúng.", "MatKhauCu");
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 6)
                throw new BusinessException("Mật khẩu mới tối thiểu 6 ký tự.", "MatKhauMoi");
            if (matKhauMoi == matKhauCu)
                throw new BusinessException("Mật khẩu mới phải khác mật khẩu hiện tại.", "MatKhauMoi");
        }

        public int DangKy(KhachHangDTO kh, string matKhau)
        {
            kh.HoTen = (kh.HoTen ?? "").Trim();
            kh.TenDangNhap = (kh.TenDangNhap ?? "").Trim();
            kh.Email = (kh.Email ?? "").Trim().ToLowerInvariant();
            kh.SDT = (kh.SDT ?? "").Trim();
            kh.DiaChi = string.IsNullOrWhiteSpace(kh.DiaChi) ? null : kh.DiaChi.Trim();

            if (kh.HoTen.Length is < 2 or > 100) throw new BusinessException("Họ tên từ 2 đến 100 ký tự.", "HoTen");
            if (!Regex.IsMatch(kh.TenDangNhap, RxUser))
                throw new BusinessException("Tên đăng nhập 4-50 ký tự, chỉ gồm chữ không dấu, số, '_' hoặc '.'.", "TenDangNhap");
            if (kh.Email.Length > 100 || !Regex.IsMatch(kh.Email, RxEmail))
                throw new BusinessException("Email không đúng định dạng hoặc quá 100 ký tự.", "Email");
            if (!Regex.IsMatch(kh.SDT, RxSdt)) throw new BusinessException("Số điện thoại không hợp lệ.", "SDT");
            if (kh.DiaChi != null && kh.DiaChi.Length > 200) throw new BusinessException("Địa chỉ tối đa 200 ký tự.", "DiaChi");
            if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 6) throw new BusinessException("Mật khẩu tối thiểu 6 ký tự.", "MatKhau");
            if (taiKhoanDAL.ExistsUsername(kh.TenDangNhap))
                throw new BusinessException($"Tên đăng nhập \"{kh.TenDangNhap}\" đã tồn tại.", "TenDangNhap");
            if (taiKhoanDAL.ExistsEmail(kh.Email))
                throw new BusinessException($"Email \"{kh.Email}\" đã được sử dụng.", "Email");
            if (taiKhoanDAL.ExistsSDT(kh.SDT))
                throw new BusinessException($"Số điện thoại \"{kh.SDT}\" đã được sử dụng.", "SDT");

            kh.MatKhau = PasswordHasher.Hash(matKhau);
            return taiKhoanDAL.InsertKhachHang(kh);
        }

        public void CapNhatDiaChiMacDinh(int maKH, string diaChi)
        {
            diaChi = (diaChi ?? "").Trim();
            if (diaChi.Length < 5) return;
            if (diaChi.Length > 255) diaChi = diaChi[..255];
            taiKhoanDAL.UpdateDiaChi(maKH, diaChi);
        }
    }
}
