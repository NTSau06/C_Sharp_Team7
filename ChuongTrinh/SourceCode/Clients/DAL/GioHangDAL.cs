using System.Data;
using Microsoft.Data.SqlClient;

namespace SportZoneWeb.DAL
{
    /// <summary>Giỏ hàng lưu trong bảng GioHang (theo khách hàng đã đăng nhập).</summary>
    public class GioHangDAL
    {
        public DataTable GetChiTiet(int maKH) =>
            DBConnect.ExecuteQuery(
                "SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.HinhAnh, sp.GiaBan, sp.SoLuongTon, sp.MaDM, dm.TenDM " +
                "FROM GioHang gh JOIN SanPham sp ON sp.MaSP = gh.MaSP JOIN DanhMuc dm ON dm.MaDM = sp.MaDM " +
                "WHERE gh.MaKH = @kh ORDER BY sp.TenSP", DBConnect.P("@kh", maKH));

        public DataTable GetForCheckout(SqlTransaction t, int maKH) =>
            DBConnect.ExecuteQuery(t,
                "SELECT gh.MaSP, gh.SoLuong, sp.TenSP FROM GioHang gh WITH (UPDLOCK, HOLDLOCK) " +
                "JOIN SanPham sp ON sp.MaSP = gh.MaSP WHERE gh.MaKH = @kh ORDER BY gh.MaSP",
                DBConnect.P("@kh", maKH));

        public int GetSoLuong(int maKH, int maSP)
        {
            object o = DBConnect.ExecuteScalar("SELECT SoLuong FROM GioHang WHERE MaKH = @kh AND MaSP = @sp", DBConnect.P("@kh", maKH), DBConnect.P("@sp", maSP));
            return o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);
        }

        public int Count(int maKH) =>
            Convert.ToInt32(DBConnect.ExecuteScalar("SELECT ISNULL(SUM(SoLuong), 0) FROM GioHang WHERE MaKH = @kh", DBConnect.P("@kh", maKH)));

        public bool Upsert(int maKH, int maSP, int sl) =>
            DBConnect.ExecuteNonQuery(
                "IF EXISTS (SELECT 1 FROM GioHang WHERE MaKH = @kh AND MaSP = @sp) UPDATE GioHang SET SoLuong = @sl WHERE MaKH = @kh AND MaSP = @sp " +
                "ELSE INSERT INTO GioHang(MaKH, MaSP, SoLuong) VALUES(@kh, @sp, @sl)",
                DBConnect.P("@kh", maKH), DBConnect.P("@sp", maSP), DBConnect.P("@sl", sl)) > 0;

        public bool Delete(int maKH, int maSP) =>
            DBConnect.ExecuteNonQuery("DELETE FROM GioHang WHERE MaKH = @kh AND MaSP = @sp", DBConnect.P("@kh", maKH), DBConnect.P("@sp", maSP)) > 0;

        public bool Clear(int maKH, SqlTransaction t) =>
            DBConnect.ExecuteNonQuery(t, "DELETE FROM GioHang WHERE MaKH = @kh", DBConnect.P("@kh", maKH)) > 0;
    }
}
