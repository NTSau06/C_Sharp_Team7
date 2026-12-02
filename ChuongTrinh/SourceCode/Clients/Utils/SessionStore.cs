using System.Text.Json;
using SportZoneWeb.BLL;

namespace SportZoneWeb.Utils
{
    /// <summary>Dữ liệu tạm theo phiên (sản phẩm đã xem, OTP quên mật khẩu) và bộ nhớ đệm yêu thích mỗi request.</summary>
    public static class SessionStore
    {
        public const string KeyDaXem = "DaXem";
        public const string KeyOtp = "OtpQuenMatKhau";
        private const string KeyYeuThichCache = "__YeuThich";
        public const int SoDaXemToiDa = 8;

        public static T GetJson<T>(this ISession s, string key) where T : class
        {
            string json = s.GetString(key);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonSerializer.Deserialize<T>(json); } catch { return null; }
        }

        public static void SetJson<T>(this ISession s, string key, T value) => s.SetString(key, JsonSerializer.Serialize(value));

        public static List<int> DaXem(this ISession s) => s.GetJson<List<int>>(KeyDaXem) ?? new List<int>();

        public static void GhiDaXem(this ISession s, int maSP)
        {
            List<int> ds = s.DaXem();
            ds.Remove(maSP);
            ds.Insert(0, maSP);
            if (ds.Count > SoDaXemToiDa) ds = ds.Take(SoDaXemToiDa).ToList();
            s.SetJson(KeyDaXem, ds);
        }

        public static HashSet<int> YeuThich(this HttpContext ctx)
        {
            if (ctx.Items[KeyYeuThichCache] is HashSet<int> daCo) return daCo;
            var ds = new HashSet<int>();
            if (ctx.User.MaKH() is int maKH)
                try { ds = new HashSet<int>(new YeuThichBLL().LayMaSP(maKH)); } catch { }
            ctx.Items[KeyYeuThichCache] = ds;
            return ds;
        }
    }
}
