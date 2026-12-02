using SportZoneWeb.DAL;
using SportZoneWeb.DTO;

namespace SportZoneWeb.BLL
{
    public class DiaChiBLL
    {
        public const int SoDiaChiToiDa = 5;
        private readonly DiaChiDAL dal = new();
        private readonly TaiKhoanDAL taiKhoanDAL = new();

        public List<DiaChiGiaoHangDTO> LayDanhSach(int maKH)
        {
            List<DiaChiGiaoHangDTO> ds = dal.GetByKhachHang(maKH);
            if (ds.Count == 0 && taiKhoanDAL.GetKHById(maKH) is { } kh && !string.IsNullOrWhiteSpace(kh.DiaChi))
            {
                DBConnect.RunInTransaction(t => dal.Insert(t, new DiaChiGiaoHangDTO
                {
                    MaKH = maKH, HoTenNhan = kh.HoTen, SDT = kh.SDT, DiaChi = kh.DiaChi.Trim(), MacDinh = true
                }));
                ds = dal.GetByKhachHang(maKH);
            }
            return ds;
        }

        public DiaChiGiaoHangDTO MacDinh(int maKH) => LayDanhSach(maKH).FirstOrDefault(d => d.MacDinh);

        public void Luu(DiaChiGiaoHangDTO dc, bool datMacDinh)
        {
            dc.HoTenNhan = (dc.HoTenNhan ?? "").Trim();
            dc.SDT = (dc.SDT ?? "").Trim();
            dc.DiaChi = (dc.DiaChi ?? "").Trim();
            int soHienCo = dal.Count(dc.MaKH);
            if (dc.MaDC == 0 && soHienCo >= SoDiaChiToiDa)
                throw new BusinessException($"Chỉ lưu tối đa {SoDiaChiToiDa} địa chỉ. Hãy xóa bớt địa chỉ không dùng.");

            DBConnect.RunInTransaction(t =>
            {
                int maDC = dc.MaDC == 0 ? dal.Insert(t, dc) : (dal.Update(t, dc) ? dc.MaDC : throw new BusinessException("Không tìm thấy địa chỉ cần sửa."));
                if (datMacDinh || soHienCo == 0) dal.SetMacDinh(t, dc.MaKH, maDC);
                return maDC;
            });
        }

        public bool DatMacDinh(int maKH, int maDC) => DBConnect.RunInTransaction(t => dal.SetMacDinh(t, maKH, maDC));
        public bool Xoa(int maKH, int maDC) => DBConnect.RunInTransaction(t => dal.Delete(t, maKH, maDC));

        /// <summary>Đồng bộ địa chỉ mặc định từ Hồ sơ hoặc Checkout (không chèn trùng và hoạt động cả khi đủ 5 địa chỉ).</summary>
        public void DongBoMacDinh(int maKH, string hoTen, string sdt, string diaChi)
        {
            hoTen = (hoTen ?? "").Trim();
            sdt = (sdt ?? "").Trim();
            diaChi = (diaChi ?? "").Trim();
            if (hoTen == "" || sdt == "" || diaChi.Length < 5) return;
            if (diaChi.Length > 200) diaChi = diaChi[..200];

            List<DiaChiGiaoHangDTO> ds = dal.GetByKhachHang(maKH);
            DiaChiGiaoHangDTO trung = ds.FirstOrDefault(d =>
                string.Equals(d.HoTenNhan.Trim(), hoTen, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(d.SDT.Trim(), sdt, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(d.DiaChi.Trim(), diaChi, StringComparison.OrdinalIgnoreCase));

            DBConnect.RunInTransaction(t =>
            {
                if (trung != null)
                {
                    dal.SetMacDinh(t, maKH, trung.MaDC);
                    return trung.MaDC;
                }
                if (ds.Count >= SoDiaChiToiDa && ds.FirstOrDefault(d => d.MacDinh) is { } macDinh)
                {
                    macDinh.HoTenNhan = hoTen; macDinh.SDT = sdt; macDinh.DiaChi = diaChi;
                    dal.Update(t, macDinh);
                    dal.SetMacDinh(t, maKH, macDinh.MaDC);
                    return macDinh.MaDC;
                }
                int id = dal.Insert(t, new DiaChiGiaoHangDTO { MaKH = maKH, HoTenNhan = hoTen, SDT = sdt, DiaChi = diaChi, MacDinh = true });
                dal.SetMacDinh(t, maKH, id);
                return id;
            });
        }
    }

    public class YeuThichBLL
    {
        private readonly YeuThichDAL dal = new();
        public List<int> LayMaSP(int maKH) => dal.GetMaSP(maKH);
        public bool LaYeuThich(int maKH, int maSP) => dal.Exists(maKH, maSP);

        public bool Doi(int maKH, int maSP)
        {
            if (dal.Exists(maKH, maSP)) { dal.Delete(maKH, maSP); return false; }
            dal.Insert(maKH, maSP);
            return true;
        }
    }

    public class DanhGiaBLL
    {
        private readonly DanhGiaDAL dal = new();
        public List<DanhGiaDTO> TheoSanPham(int maSP) => dal.GetBySanPham(maSP);
        public bool DuocDanhGia(int maKH, int maSP) => dal.DaMua(maKH, maSP);

        public void Gui(int maKH, int maSP, int soSao, string noiDung)
        {
            noiDung = (noiDung ?? "").Trim();
            if (!dal.DaMua(maKH, maSP)) throw new BusinessException("Chỉ khách hàng đã mua và nhận sản phẩm này mới được đánh giá.");
            if (soSao is < 1 or > 5) throw new BusinessException("Vui lòng chọn số sao từ 1 đến 5.");
            if (noiDung.Length is < 10 or > 500) throw new BusinessException("Nhận xét từ 10 đến 500 ký tự.");
            dal.Upsert(maSP, maKH, soSao, noiDung);
        }
    }

    public class ThongBaoBLL
    {
        private readonly ThongBaoDAL dal = new();
        public List<ThongBaoDTO> LayDanhSach(int maKH) => dal.GetByKhachHang(maKH);
        public int DemChuaDoc(int maKH) => dal.DemChuaDoc(maKH);
        public void DocTatCa(int maKH) => dal.DanhDauDaDoc(maKH, null);
        public void DocMot(int maKH, int maTB) => dal.DanhDauDaDoc(maKH, maTB);
        public void Them(int maKH, int? maDH, string tieuDe, string noiDung) => dal.Them(maKH, maDH, tieuDe, noiDung);
    }
}
