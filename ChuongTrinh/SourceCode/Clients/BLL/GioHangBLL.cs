using System.Data;
using SportZoneWeb.DAL;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;

namespace SportZoneWeb.BLL
{
    /// <summary>UC 1.2.10 - Giỏ hàng (lưu trong bảng GioHang)</summary>
    public class GioHangBLL
    {
        public const int SoLuongToiDaMoiSanPham = 99;

        private readonly GioHangDAL gioHangDAL = new();
        private readonly SanPhamDAL sanPhamDAL = new();

        public List<GioHangItemVM> LayGioHang(int maKH) =>
            gioHangDAL.GetChiTiet(maKH).Rows.Cast<DataRow>().Select(r => new GioHangItemVM
            {
                MaSP = r.Int("MaSP"), TenSP = r.Str("TenSP"), HinhAnh = r.Str("HinhAnh"),
                MaDM = r.Int("MaDM"), TenDM = r.Str("TenDM"), DonGia = r.Dec("GiaBan"),
                SoLuong = r.Int("SoLuong"), SoLuongTon = r.Int("SoLuongTon")
            }).ToList();

        /// <summary>"Mua ngay": tạo danh sách 1 dòng hàng từ sản phẩm (không đọc / ghi bảng GioHang).</summary>
        public List<GioHangItemVM> LayMuaNgay(int maSP, int soLuong)
        {
            SanPhamDTO sp = sanPhamDAL.GetById(maSP);
            if (sp == null) return new List<GioHangItemVM>();
            return new List<GioHangItemVM>
            {
                new()
                {
                    MaSP = sp.MaSP, TenSP = sp.TenSP, HinhAnh = sp.HinhAnh,
                    MaDM = sp.MaDM, TenDM = sp.TenDM, DonGia = sp.GiaBan,
                    SoLuong = Math.Max(1, soLuong), SoLuongTon = sp.SoLuongTon
                }
            };
        }

        public static string ThongBaoVuotTonKho(int soLuongTon) =>
            $"Số lượng vượt quá tồn kho hiện tại (chỉ còn {soLuongTon} sản phẩm)";

        public int LaySoLuong(int maKH, int maSP) => gioHangDAL.GetSoLuong(maKH, maSP);

        public KetQua ThemVaoGio(int maKH, int maSP, int sl)
        {
            if (sl < 1) return KetQua.Loi("Số lượng phải lớn hơn 0.");
            SanPhamDTO sp = sanPhamDAL.GetById(maSP);
            if (sp == null) return KetQua.Loi("Sản phẩm không tồn tại.");
            if (sp.SoLuongTon <= 0) return KetQua.Loi($"Sản phẩm \"{sp.TenSP}\" đã hết hàng.");

            int dangCo = gioHangDAL.GetSoLuong(maKH, maSP), toiDa = Math.Min(sp.SoLuongTon, SoLuongToiDaMoiSanPham);
            long moi = (long)dangCo + sl;
            if (moi > toiDa)
            {
                if (dangCo != toiDa) gioHangDAL.Upsert(maKH, maSP, toiDa);
                string lyDo = moi > sp.SoLuongTon ? ThongBaoVuotTonKho(sp.SoLuongTon) : $"Mỗi sản phẩm chỉ đặt tối đa {SoLuongToiDaMoiSanPham}";
                return KetQua.Loi($"{lyDo}. Giỏ hàng hiện có {toiDa} \"{sp.TenSP}\".");
            }
            gioHangDAL.Upsert(maKH, maSP, (int)moi);
            return KetQua.Ok($"Đã thêm vào giỏ hàng: {sp.TenSP} (x{sl})");
        }

        public KetQua CapNhatSoLuong(int maKH, int maSP, int sl)
        {
            if (sl <= 0) { gioHangDAL.Delete(maKH, maSP); return KetQua.Ok("Đã xóa sản phẩm khỏi giỏ hàng."); }
            SanPhamDTO sp = sanPhamDAL.GetById(maSP);
            if (sp == null) { gioHangDAL.Delete(maKH, maSP); return KetQua.Loi("Sản phẩm không còn tồn tại nên đã được xóa khỏi giỏ."); }

            int toiDa = Math.Min(sp.SoLuongTon, SoLuongToiDaMoiSanPham);
            if (toiDa <= 0) { gioHangDAL.Delete(maKH, maSP); return KetQua.Loi($"\"{sp.TenSP}\" đã hết hàng nên đã được xóa khỏi giỏ."); }
            if (sl > toiDa)
            {
                gioHangDAL.Upsert(maKH, maSP, toiDa);
                string lyDo = sl > sp.SoLuongTon ? ThongBaoVuotTonKho(sp.SoLuongTon) : $"Mỗi sản phẩm chỉ đặt tối đa {SoLuongToiDaMoiSanPham}";
                return KetQua.Loi($"{lyDo}. Số lượng \"{sp.TenSP}\" đã được điều chỉnh về {toiDa}.");
            }
            gioHangDAL.Upsert(maKH, maSP, sl);
            return KetQua.Ok("Đã cập nhật số lượng.");
        }

        public bool XoaKhoiGio(int maKH, int maSP) => gioHangDAL.Delete(maKH, maSP);
        public decimal TinhTamTinh(List<GioHangItemVM> items) => items.Sum(i => i.ThanhTien);
        public decimal TinhTamTinh(int maKH) => TinhTamTinh(LayGioHang(maKH));
        public int DemSoLuong(int maKH) => gioHangDAL.Count(maKH);

        /// <summary>Kiểm tra tồn kho trước khi đặt hàng: hết hàng thì xóa, vượt tồn thì giảm về tối đa.</summary>
        public List<string> DieuChinhTheoTonKho(int maKH)
        {
            var thongBao = new List<string>();
            foreach (GioHangItemVM i in LayGioHang(maKH))
            {
                if (i.SoLuongTon <= 0)
                {
                    gioHangDAL.Delete(maKH, i.MaSP);
                    thongBao.Add($"\"{i.TenSP}\" đã hết hàng và được xóa khỏi giỏ.");
                }
                else if (i.SoLuong > i.SoLuongTon)
                {
                    gioHangDAL.Upsert(maKH, i.MaSP, i.SoLuongTon);
                    thongBao.Add($"\"{i.TenSP}\" chỉ còn {i.SoLuongTon} sản phẩm, số lượng đã được điều chỉnh.");
                }
            }
            return thongBao;
        }
    }
}
