using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace SportZoneAdmin.DAL
{
    /// <summary>Tự động dò máy chủ SQL Server và khởi tạo CSDL SportZoneDB từ script nhúng khi chạy Admin.</summary>
    public static class DatabaseInitializer
    {
        public const string DatabaseName = "SportZoneDB";
        private const string ScriptResourceName = "SportZoneAdmin.SportZoneDB.sql";

        public static readonly string[] CandidateServers =
        {
            ".", @".\SQLEXPRESS", @".\SQLEXPRESS01", @".\SQLEXPRESS02",
            @"(localdb)\MSSQLLocalDB", "localhost", @"localhost\SQLEXPRESS"
        };

        private static string MasterConnectionString(string server) =>
            new SqlConnectionStringBuilder(DBConnect.ConnectionString)
            {
                DataSource = server, InitialCatalog = "master", Pooling = false,
                ConnectTimeout = server.IndexOf("localdb", StringComparison.OrdinalIgnoreCase) >= 0 ? 40 : 5
            }.ConnectionString;

        public static bool CanConnectServer(string server, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(server)) { error = "Chưa nhập tên máy chủ."; return false; }
            try
            {
                using (var conn = new SqlConnection(MasterConnectionString(server))) conn.Open();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static string FindServer(string preferred)
        {
            var list = new List<string>();
            if (!string.IsNullOrWhiteSpace(preferred)) list.Add(preferred.Trim());
            list.AddRange(CandidateServers);
            var tried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return list.FirstOrDefault(s => tried.Add(s) && CanConnectServer(s, out _));
        }

        public static bool DatabaseReady(string server)
        {
            using (var conn = new SqlConnection(MasterConnectionString(server)))
            {
                conn.Open();
                const string sql =
                    "SELECT CASE WHEN DB_ID(@db) IS NULL THEN 0 " +
                    "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.ChiTietPhieuNhap') IS NULL THEN 0 " +
                    "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.QuanTriVien') IS NULL THEN 0 " +
                    "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.ThongBao') IS NULL THEN 0 " +
                    "WHEN COL_LENGTH(QUOTENAME(@db) + '.dbo.DonHang', 'MaXacThucDemo') IS NULL THEN 0 ELSE 1 END";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@db", DatabaseName);
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
        }

        public static bool EnsureDatabase(string server)
        {
            if (DatabaseReady(server)) return false;
            CreateDatabase(server);
            return true;
        }

        public static void CreateDatabase(string server)
        {
            string script = LoadScript();
            SqlConnection.ClearAllPools();
            using (var conn = new SqlConnection(MasterConnectionString(server)))
            {
                conn.Open();
                foreach (string batch in SplitBatches(script))
                    using (var cmd = new SqlCommand(batch, conn) { CommandTimeout = 180 })
                        cmd.ExecuteNonQuery();
            }
            SqlConnection.ClearAllPools();
        }

        public static string LoadScript()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptResourceName))
                if (s != null) using (var r = new StreamReader(s, Encoding.UTF8, true)) return r.ReadToEnd();

            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && dir != null; i++)
            {
                string path = Path.Combine(dir, "Database", "SportZoneDB.sql");
                if (File.Exists(path)) return File.ReadAllText(path, Encoding.UTF8);
                dir = Directory.GetParent(dir.TrimEnd('\\', '/'))?.FullName;
            }
            throw new FileNotFoundException("Không tìm thấy script Database\\SportZoneDB.sql để tạo CSDL.");
        }

        public static List<string> SplitBatches(string script) =>
            Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Select(p => p.Trim().TrimStart('\uFEFF'))
                .Where(b => b.Length > 0).ToList();
    }
}
