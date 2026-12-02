using System.Data;
using Microsoft.Data.SqlClient;

namespace SportZoneWeb.DAL
{
    /// <summary>Lớp dùng chung mở SqlConnection và thực thi câu lệnh có tham số (SqlParameter - chống SQL Injection).</summary>
    public static class DBConnect
    {
        public static string ConnectionString { get; set; }

        public static SqlConnection GetConnection() =>
            string.IsNullOrWhiteSpace(ConnectionString)
                ? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'SportZoneDB' trong appsettings.json.")
                : new SqlConnection(ConnectionString);

        public static SqlParameter P(string name, object value) => new(name, value ?? DBNull.Value);
        public static SqlParameter PInt(string name, int? value) => new(name, SqlDbType.Int) { Value = value.HasValue ? value.Value : DBNull.Value };
        public static SqlParameter PDec(string name, decimal? value) => new(name, SqlDbType.Decimal) { Precision = 18, Scale = 0, Value = value.HasValue ? value.Value : DBNull.Value };
        public static SqlParameter PText(string name, string value, int size = 500) => new(name, SqlDbType.NVarChar, size) { Value = value ?? "" };

        private static SqlCommand CreateCommand(SqlConnection conn, SqlTransaction t, string sql, SqlParameter[] ps)
        {
            var cmd = new SqlCommand(sql, conn, t);
            if (ps is { Length: > 0 }) cmd.Parameters.AddRange(ps);
            return cmd;
        }

        public static DataTable ExecuteQuery(string sql, params SqlParameter[] ps)
        {
            using SqlConnection conn = GetConnection();
            conn.Open();
            return ExecuteQuery(conn, null, sql, ps);
        }

        public static DataTable ExecuteQuery(SqlTransaction t, string sql, params SqlParameter[] ps) => ExecuteQuery(t.Connection, t, sql, ps);

        private static DataTable ExecuteQuery(SqlConnection conn, SqlTransaction t, string sql, SqlParameter[] ps)
        {
            using SqlCommand cmd = CreateCommand(conn, t, sql, ps);
            using var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);
            return dt;
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] ps)
        {
            using SqlConnection conn = GetConnection();
            conn.Open();
            using SqlCommand cmd = CreateCommand(conn, null, sql, ps);
            return cmd.ExecuteNonQuery();
        }

        public static int ExecuteNonQuery(SqlTransaction t, string sql, params SqlParameter[] ps)
        {
            using SqlCommand cmd = CreateCommand(t.Connection, t, sql, ps);
            return cmd.ExecuteNonQuery();
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] ps)
        {
            using SqlConnection conn = GetConnection();
            conn.Open();
            using SqlCommand cmd = CreateCommand(conn, null, sql, ps);
            return cmd.ExecuteScalar();
        }

        public static object ExecuteScalar(SqlTransaction t, string sql, params SqlParameter[] ps)
        {
            using SqlCommand cmd = CreateCommand(t.Connection, t, sql, ps);
            return cmd.ExecuteScalar();
        }

        public static T RunInTransaction<T>(Func<SqlTransaction, T> work)
        {
            using SqlConnection conn = GetConnection();
            conn.Open();
            using SqlTransaction t = conn.BeginTransaction();
            try
            {
                T result = work(t);
                t.Commit();
                return result;
            }
            catch
            {
                try { t.Rollback(); } catch { }
                throw;
            }
        }
    }

    public static class DataRowExt
    {
        public static int Int(this DataRow r, string col) => r[col] == DBNull.Value ? 0 : Convert.ToInt32(r[col]);
        public static int? IntN(this DataRow r, string col) => r[col] == DBNull.Value ? null : Convert.ToInt32(r[col]);
        public static decimal Dec(this DataRow r, string col) => r[col] == DBNull.Value ? 0m : Convert.ToDecimal(r[col]);
        public static string Str(this DataRow r, string col) => r[col] == DBNull.Value ? "" : Convert.ToString(r[col]);
        public static DateTime Date(this DataRow r, string col) => r[col] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r[col]);
        public static bool Bool(this DataRow r, string col) => r[col] != DBNull.Value && Convert.ToBoolean(r[col]);
    }
}
