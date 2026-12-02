using SportZoneWeb.DAL;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;
using SportZoneWeb.Utils;

namespace SportZoneWeb.BLL
{
    public class SanPhamBLL
    {
        private readonly SanPhamDAL dal = new();

        private const decimal GiaToiDa = 999_999_999_999_999_999m;

        public static SanPhamFilter ChuanHoa(SanPhamFilter f)
        {
            f ??= new SanPhamFilter();
            if (f.GiaTu < 0) f.GiaTu = null;
            else if (f.GiaTu > GiaToiDa) f.GiaTu = GiaToiDa;
            if (f.GiaDen < 0) f.GiaDen = null;
            else if (f.GiaDen > GiaToiDa) f.GiaDen = GiaToiDa;
            if (f.GiaTu.HasValue && f.GiaDen.HasValue && f.GiaTu > f.GiaDen) (f.GiaTu, f.GiaDen) = (f.GiaDen, f.GiaTu);
            if (string.IsNullOrWhiteSpace(f.SapXep) || !SanPhamFilter.CacKieuSapXep.Any(s => s.Value == f.SapXep)) f.SapXep = "moi";
            if (f.Page < 1) f.Page = 1;
            return f;
        }

        public KetQuaTrang<SanPhamDTO> TheoDanhMuc(int maDM, SanPhamFilter f)
        {
            f = ChuanHoa(f);
            f.MaDM = null;
            return LayTrang("", maDM, f);
        }

        public KetQuaTrang<SanPhamDTO> TimKiem(string tuKhoa, SanPhamFilter f)
        {
            tuKhoa = (tuKhoa ?? "").Trim();
            if (tuKhoa.Length == 0) throw new BusinessException("Vui lòng nhập từ khóa tìm kiếm");
            if (tuKhoa.Length > 100) tuKhoa = tuKhoa[..100];
            return LayTrang(tuKhoa, null, ChuanHoa(f));
        }

        private KetQuaTrang<SanPhamDTO> LayTrang(string tuKhoa, int? maDM, SanPhamFilter f)
        {
            var kq = new KetQuaTrang<SanPhamDTO> { PageSize = SanPhamFilter.PageSize };
            if (f.LocThuocTinh)
            {
                List<SanPhamDTO> tatCa = dal.Search(tuKhoa, maDM, f).Where(sp => ThuocTinhSanPham.Khop(sp, f)).ToList();
                kq.TotalItems = tatCa.Count;
                kq.Page = f.Page = Math.Clamp(f.Page, 1, kq.TotalPages);
                kq.Items = tatCa.Skip((kq.Page - 1) * kq.PageSize).Take(kq.PageSize).ToList();
                return kq;
            }
            kq.TotalItems = dal.CountSearch(tuKhoa, maDM, f);
            kq.Page = f.Page = Math.Clamp(f.Page, 1, kq.TotalPages);
            if (kq.TotalItems > 0) kq.Items = dal.SearchPage(tuKhoa, maDM, f, kq.Page, kq.PageSize);
            return kq;
        }

        public List<SanPhamDTO> GoiY(string tuKhoa)
        {
            tuKhoa = (tuKhoa ?? "").Trim();
            return tuKhoa.Length is >= 1 and <= 100 ? dal.Suggest(tuKhoa, 8) : new List<SanPhamDTO>();
        }

        public SanPhamDTO GetById(int maSP) => dal.GetById(maSP);
        public List<SanPhamDTO> MoiNhat(int top) => dal.GetMoiNhat(top);
        public List<SanPhamDTO> BanChay(int top) => dal.GetBanChay(top);

        public List<SanPhamDTO> LienQuan(SanPhamDTO sp, int top)
        {
            List<SanPhamDTO> ds = dal.GetCungDanhMuc(sp.MaDM, sp.MaSP, top);
            if (ds.Count < top)
                foreach (SanPhamDTO x in dal.GetBanChay(top * 2))
                {
                    if (ds.Count >= top) break;
                    if (x.MaSP != sp.MaSP && ds.All(d => d.MaSP != x.MaSP)) ds.Add(x);
                }
            return ds;
        }

        public List<SanPhamDTO> TheoDanhSachMa(IEnumerable<int> dsMa) =>
            dsMa.Select(dal.GetById).Where(sp => sp != null).ToList();
    }
}
