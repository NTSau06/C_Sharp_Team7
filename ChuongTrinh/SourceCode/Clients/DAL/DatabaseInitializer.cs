using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SportZoneWeb.DAL
{
    /// <summary>Trạng thái chuẩn bị CSDL lúc khởi động (chạy nền để website mở ngay).</summary>
    public static class DbStatus
    {
        public static volatile bool Ready;
        public static volatile string Message = "Đang kết nối SQL Server...";
        public static volatile string Error;
    }

    /// <summary>Chuẩn bị CSDL khi Web khởi động: tự dò SQL Server và tạo SportZoneDB từ script nhúng nếu cần.</summary>
    public static class DatabaseInitializer
    {
        public const string DatabaseName = "SportZoneDB";
        private const string ScriptResourceName = "SportZoneWeb.SportZoneDB.sql";

        public static readonly string[] CandidateServers =
        {
            ".", @".\SQLEXPRESS", @"(localdb)\MSSQLLocalDB", "localhost", @"localhost\SQLEXPRESS"
        };

        private static string MasterConnectionString(string baseConnectionString, string server) =>
            new SqlConnectionStringBuilder(baseConnectionString)
            {
                DataSource = server, InitialCatalog = "master", Pooling = false,
                ConnectTimeout = server.Contains("localdb", StringComparison.OrdinalIgnoreCase) ? 40 : 5
            }.ConnectionString;

        public static bool CanConnectServer(string baseConnectionString, string server, out string error)
        {
            error = null;
            try
            {
                using var conn = new SqlConnection(MasterConnectionString(baseConnectionString, server));
                conn.Open();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static string Prepare(string connectionString, bool autoDetect, bool autoCreate, Action<string> log)
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            string configured = builder.DataSource;
            string server = CanConnectServer(connectionString, configured, out string firstError) ? configured : null;

            if (server == null && autoDetect)
            {
                log($"Không kết nối được \"{configured}\" ({firstError}). Đang tự dò máy chủ SQL Server...");
                server = CandidateServers.FirstOrDefault(s =>
                    !string.Equals(s, configured, StringComparison.OrdinalIgnoreCase) && CanConnectServer(connectionString, s, out _));
            }
            if (server == null)
                throw new InvalidOperationException(
                    "Không tìm thấy SQL Server. Cài \"SQL Server Express LocalDB\" bằng Visual Studio Installer " +
                    "(Modify > Individual components) hoặc sửa Data Source trong appsettings.json. Chi tiết: " + firstError);

            log("Dùng máy chủ SQL: " + server);
            builder.DataSource = server;
            string cs = builder.ConnectionString;

            if (autoCreate && !DatabaseReady(cs, server))
            {
                log("Chưa có CSDL SportZoneDB - đang tạo từ script Database/SportZoneDB.sql ...");
                CreateDatabase(cs, server);
                log("Đã tạo CSDL SportZoneDB thành công.");
            }
            return cs;
        }

        public static bool DatabaseReady(string baseConnectionString, string server)
        {
            using var conn = new SqlConnection(MasterConnectionString(baseConnectionString, server));
            conn.Open();
            const string sql =
                "SELECT CASE WHEN DB_ID(@db) IS NULL THEN 0 " +
                "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.ChiTietPhieuNhap') IS NULL THEN 0 " +
                "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.GioHang') IS NULL THEN 0 " +
                "WHEN OBJECT_ID(QUOTENAME(@db) + '.dbo.ThongBao') IS NULL THEN 0 " +
                "WHEN COL_LENGTH(QUOTENAME(@db) + '.dbo.DonHang', 'MaXacThucDemo') IS NULL THEN 0 ELSE 1 END";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@db", DatabaseName);
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        public static void CreateDatabase(string baseConnectionString, string server)
        {
            string script = LoadScript();
            SqlConnection.ClearAllPools();
            using (var conn = new SqlConnection(MasterConnectionString(baseConnectionString, server)))
            {
                conn.Open();
                foreach (string batch in SplitBatches(script))
                {
                    using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 180 };
                    cmd.ExecuteNonQuery();
                }
            }
            SqlConnection.ClearAllPools();
        }

        private static string LoadScript()
        {
            using Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptResourceName)
                ?? throw new FileNotFoundException($"Không tìm thấy script {ScriptResourceName} trong project.");
            using var r = new StreamReader(s, Encoding.UTF8, true);
            return r.ReadToEnd();
        }

        private static IEnumerable<string> SplitBatches(string script) =>
            Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Select(p => p.Trim().TrimStart('\uFEFF'))
                .Where(b => b.Length > 0);
    }
}
