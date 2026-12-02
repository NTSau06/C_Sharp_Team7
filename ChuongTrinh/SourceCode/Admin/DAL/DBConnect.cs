using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace SportZoneAdmin.DAL
{
    /// <summary>Lớp dùng chung mở SqlConnection và thực thi câu lệnh có tham số (chống SQL Injection).</summary>
    public static class DBConnect
    {
        private const string ConnectionName = "SportZoneDB";

        public static string ConnectionString =>
            ConfigurationManager.ConnectionStrings[ConnectionName]?.ConnectionString
            ?? throw new ConfigurationErrorsException("Thiếu chuỗi kết nối 'SportZoneDB' trong App.config.");

        public static SqlConnection GetConnection() => new SqlConnection(ConnectionString);
        public static string GetServerName() => new SqlConnectionStringBuilder(ConnectionString).DataSource;

        public static void SaveServerName(string server)
        {
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            ConnectionStringSettings setting = config.ConnectionStrings.ConnectionStrings[ConnectionName];
            if (setting == null) return;
            setting.ConnectionString = new SqlConnectionStringBuilder(setting.ConnectionString) { DataSource = server }.ConnectionString;
            config.Save(ConfigurationSaveMode.Modified);
            ConfigurationManager.RefreshSection("connectionStrings");
        }

        public static void TestConnection() { using (SqlConnection conn = GetConnection()) conn.Open(); }

        public static SqlParameter P(string name, object value) => new SqlParameter(name, value ?? DBNull.Value);
        public static SqlParameter PInt(string name, int? value) => new SqlParameter(name, SqlDbType.Int) { Value = value.HasValue ? (object)value.Value : DBNull.Value };
        public static SqlParameter PDate(string name, DateTime? value) => new SqlParameter(name, SqlDbType.DateTime) { Value = value.HasValue ? (object)value.Value : DBNull.Value };
        public static SqlParameter PText(string name, string value) => new SqlParameter(name, SqlDbType.NVarChar, 500) { Value = value ?? "" };

        private static SqlCommand CreateCommand(SqlConnection conn, SqlTransaction t, string sql, SqlParameter[] ps)
        {
            var cmd = new SqlCommand(sql, conn, t);
            if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
            return cmd;
        }

        public static DataTable ExecuteQuery(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection conn = GetConnection()) { conn.Open(); return ExecuteQuery(conn, null, sql, ps); }
        }

        public static DataTable ExecuteQuery(SqlTransaction t, string sql, params SqlParameter[] ps) => ExecuteQuery(t.Connection, t, sql, ps);

        private static DataTable ExecuteQuery(SqlConnection conn, SqlTransaction t, string sql, SqlParameter[] ps)
        {
            using (SqlCommand cmd = CreateCommand(conn, t, sql, ps))
            using (var da = new SqlDataAdapter(cmd))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = CreateCommand(conn, null, sql, ps)) return cmd.ExecuteNonQuery();
            }
        }

        public static int ExecuteNonQuery(SqlTransaction t, string sql, params SqlParameter[] ps)
        {
            using (SqlCommand cmd = CreateCommand(t.Connection, t, sql, ps)) return cmd.ExecuteNonQuery();
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = CreateCommand(conn, null, sql, ps)) return cmd.ExecuteScalar();
            }
        }

        public static object ExecuteScalar(SqlTransaction t, string sql, params SqlParameter[] ps)
        {
            using (SqlCommand cmd = CreateCommand(t.Connection, t, sql, ps)) return cmd.ExecuteScalar();
        }

        public static void RunInTransaction(Action<SqlTransaction> work)
        {
            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlTransaction t = conn.BeginTransaction())
                {
                    try { work(t); t.Commit(); }
                    catch { try { t.Rollback(); } catch { } throw; }
                }
            }
        }

        public static T RunInTransaction<T>(Func<SqlTransaction, T> work)
        {
            T result = default(T);
            RunInTransaction(t => result = work(t));
            return result;
        }
    }

    public static class DataRowExt
    {
        public static int Int(this DataRow r, string col) => r[col] == DBNull.Value ? 0 : Convert.ToInt32(r[col]);
        public static int? IntN(this DataRow r, string col) => r[col] == DBNull.Value ? (int?)null : Convert.ToInt32(r[col]);
        public static decimal Dec(this DataRow r, string col) => r[col] == DBNull.Value ? 0m : Convert.ToDecimal(r[col]);
        public static string Str(this DataRow r, string col) => r[col] == DBNull.Value ? "" : Convert.ToString(r[col]);
        public static DateTime Date(this DataRow r, string col) => r[col] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r[col]);
        public static bool Bool(this DataRow r, string col) => r[col] != DBNull.Value && Convert.ToBoolean(r[col]);
    }
}
