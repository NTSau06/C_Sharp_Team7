using System.Data;
using Microsoft.Data.SqlClient;
using SportZoneWeb.DTO;
using SportZoneWeb.Models;

namespace SportZoneWeb.DAL
{
    public class SanPhamDAL
    {
        private const string SelectSql =
            "SELECT sp.MaSP, sp.TenSP, sp.GiaBan, sp.SoLuongTon, sp.MucTonToiThieu, sp.HinhAnh, sp.MoTa, sp.MaDM, dm.TenDM, " +
            "ISNULL((SELECT SUM(ct.SoLuong) FROM ChiTietDonHang ct JOIN DonHang dh ON dh.MaDH = ct.MaDH " +
            "        WHERE ct.MaSP = sp.MaSP AND dh.TrangThai = N'Đã giao hàng'), 0) AS DaBan " +
            "FROM SanPham sp JOIN DanhMuc dm ON dm.MaDM = sp.MaDM ";

        private const string WhereSql =
            "WHERE (@kw = N'' OR sp.TenSP COLLATE Latin1_General_CI_AI LIKE @like COLLATE Latin1_General_CI_AI " +
            "       OR dm.TenDM COLLATE Latin1_General_CI_AI LIKE @like COLLATE Latin1_General_CI_AI " +
            "       OR CAST(sp.MaSP AS NVARCHAR(20)) = @kw) " +
            "  AND (@dm IS NULL OR sp.MaDM = @dm) " +
            "  AND (@giaTu IS NULL OR sp.GiaBan >= @giaTu) " +
            "  AND (@giaDen IS NULL OR sp.GiaBan <= @giaDen) " +
            "  AND (@conHang = 0 OR sp.SoLuongTon > 0) ";

        private static SanPhamDTO Map(DataRow r) => new()
        {
            MaSP = r.Int("MaSP"), TenSP = r.Str("TenSP"), GiaBan = r.Dec("GiaBan"),
            SoLuongTon = r.Int("SoLuongTon"), MucTonToiThieu = r.Int("MucTonToiThieu"),
            HinhAnh = r.Str("HinhAnh"), MoTa = r.Str("MoTa"), MaDM = r.Int("MaDM"),
            TenDM = r.Str("TenDM"), DaBan = r.Int("DaBan")
        };

        private static List<SanPhamDTO> MapAll(DataTable dt) => dt.Rows.Cast<DataRow>().Select(Map).ToList();

        private static string OrderBy(string sapXep) => sapXep switch
        {
            "gia-tang" => " ORDER BY sp.GiaBan ASC, sp.MaSP DESC",
            "gia-giam" => " ORDER BY sp.GiaBan DESC, sp.MaSP DESC",
            "ten" => " ORDER BY sp.TenSP ASC",
            "pho-bien" => " ORDER BY DaBan DESC, sp.MaSP DESC",
            _ => " ORDER BY sp.MaSP DESC"
        };

        private static List<SqlParameter> FilterParams(string keyword, int? dm, SanPhamFilter f) => new()
        {
            DBConnect.PText("@kw", keyword, 200), DBConnect.PText("@like", "%" + keyword + "%", 210),
            DBConnect.PInt("@dm", dm), DBConnect.PDec("@giaTu", f.GiaTu), DBConnect.PDec("@giaDen", f.GiaDen),
            DBConnect.P("@conHang", f.ConHang ? 1 : 0)
        };

        public List<SanPhamDTO> Search(string keyword, int? maDM, SanPhamFilter f)
        {
            keyword = (keyword ?? "").Trim(); f ??= new SanPhamFilter();
            return MapAll(DBConnect.ExecuteQuery(SelectSql + WhereSql + OrderBy(f.SapXep), FilterParams(keyword, maDM ?? f.MaDM, f).ToArray()));
        }

        public int CountSearch(string keyword, int? maDM, SanPhamFilter f)
        {
            keyword = (keyword ?? "").Trim(); f ??= new SanPhamFilter();
            return Convert.ToInt32(DBConnect.ExecuteScalar(
                "SELECT COUNT(*) FROM SanPham sp JOIN DanhMuc dm ON dm.MaDM = sp.MaDM " + WhereSql,
                FilterParams(keyword, maDM ?? f.MaDM, f).ToArray()));
        }

        public List<SanPhamDTO> SearchPage(string keyword, int? maDM, SanPhamFilter f, int page, int pageSize)
        {
            keyword = (keyword ?? "").Trim(); f ??= new SanPhamFilter();
            List<SqlParameter> ps = FilterParams(keyword, maDM ?? f.MaDM, f);
            ps.Add(DBConnect.P("@skip", Math.Max(0, (page - 1) * pageSize)));
            ps.Add(DBConnect.P("@take", pageSize));
            return MapAll(DBConnect.ExecuteQuery(SelectSql + WhereSql + OrderBy(f.SapXep) + " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY", ps.ToArray()));
        }

        public SanPhamDTO GetById(int maSP)
        {
            DataTable dt = DBConnect.ExecuteQuery(SelectSql + "WHERE sp.MaSP = @id", DBConnect.P("@id", maSP));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public List<SanPhamDTO> Suggest(string keyword, int top) =>
            MapAll(DBConnect.ExecuteQuery(
                "SELECT TOP (@top) * FROM (" + SelectSql + "WHERE sp.TenSP COLLATE Latin1_General_CI_AI LIKE @like COLLATE Latin1_General_CI_AI) sp " +
                "ORDER BY CASE WHEN sp.TenSP COLLATE Latin1_General_CI_AI LIKE @start COLLATE Latin1_General_CI_AI THEN 0 ELSE 1 END, sp.DaBan DESC",
                DBConnect.P("@top", top), DBConnect.PText("@like", "%" + keyword + "%", 210), DBConnect.PText("@start", keyword + "%", 210)));

        public List<SanPhamDTO> GetMoiNhat(int top) =>
            MapAll(DBConnect.ExecuteQuery("SELECT TOP (@top) * FROM (" + SelectSql + ") sp ORDER BY sp.MaSP DESC", DBConnect.P("@top", top)));

        public List<SanPhamDTO> GetBanChay(int top) =>
            MapAll(DBConnect.ExecuteQuery("SELECT TOP (@top) * FROM (" + SelectSql + ") sp WHERE sp.DaBan > 0 ORDER BY sp.DaBan DESC, sp.MaSP DESC", DBConnect.P("@top", top)));

        public List<SanPhamDTO> GetCungDanhMuc(int maDM, int boQuaMaSP, int top) =>
            MapAll(DBConnect.ExecuteQuery("SELECT TOP (@top) * FROM (" + SelectSql + "WHERE sp.MaDM = @dm AND sp.MaSP <> @id) sp ORDER BY sp.DaBan DESC",
                DBConnect.P("@top", top), DBConnect.P("@dm", maDM), DBConnect.P("@id", boQuaMaSP)));

        public SanPhamDTO GetForUpdate(SqlTransaction t, int maSP)
        {
            DataTable dt = DBConnect.ExecuteQuery(t,
                "SELECT MaSP, TenSP, GiaBan, SoLuongTon FROM SanPham WITH (UPDLOCK, ROWLOCK) WHERE MaSP = @id", DBConnect.P("@id", maSP));
            if (dt.Rows.Count == 0) return null;
            DataRow r = dt.Rows[0];
            return new SanPhamDTO { MaSP = r.Int("MaSP"), TenSP = r.Str("TenSP"), GiaBan = r.Dec("GiaBan"), SoLuongTon = r.Int("SoLuongTon") };
        }
    }
}
