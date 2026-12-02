using SportZoneWeb.DTO;
using SportZoneWeb.Models;

namespace SportZoneWeb.Utils
{
    /// <summary>Thương hiệu, kích cỡ, màu sắc và điểm nổi bật của sản phẩm theo danh mục.</summary>
    public static class ThuocTinhSanPham
    {
        public const string Khac = "Khác";

        public static readonly string[] ThuongHieus =
        {
            "Adidas", "Butterfly", "DHS", "Động Lực", "Garmin", "Lining", "Mizuno",
            "Molten", "Nike", "Spalding", "Speedo", "Thành Công", "Yonex", Khac
        };

        public static readonly string[] KichCos = { "S", "M", "L", "XL", "39", "40", "41", "42", "43", "Số 5", "Số 7", "Free size" };
        public static readonly string[] MauSacs = { "Đen", "Trắng", "Đỏ", "Xanh dương", "Xanh lá", "Vàng" };

        public static string MaMau(string mau) => mau switch
        {
            "Đen" => "#1F2933", "Trắng" => "#FFFFFF", "Đỏ" => "#D32F2F",
            "Xanh dương" => "#1565C0", "Xanh lá" => "#2E7D32", "Vàng" => "#F4B400",
            _ => "#94A3B8"
        };

        public static string ThuongHieu(SanPhamDTO sp)
        {
            string ten = sp?.TenSP ?? "";
            return ThuongHieus.FirstOrDefault(t => t != Khac && ten.Contains(t, StringComparison.OrdinalIgnoreCase)) ?? Khac;
        }

        public static string[] KichCo(SanPhamDTO sp) => (sp?.TenSP ?? "").ToLower(WebHelper.VN) switch
        {
            var t when t.Contains("giày") => new[] { "39", "40", "41", "42", "43" },
            var t when t.Contains("áo") => new[] { "S", "M", "L", "XL" },
            var t when t.Contains("găng tay") => new[] { "M", "L" },
            var t when t.Contains("số 5") => new[] { "Số 5" },
            var t when t.Contains("số 7") => new[] { "Số 7" },
            _ => new[] { "Free size" }
        };

        public static string[] MauSac(SanPhamDTO sp)
        {
            int id = Math.Abs(sp?.MaSP ?? 0);
            return new[] { MauSacs[id % MauSacs.Length], MauSacs[(id * 2 + 1) % MauSacs.Length] }.Distinct().ToArray();
        }

        public static bool Khop(SanPhamDTO sp, SanPhamFilter f) =>
            (string.IsNullOrEmpty(f.ThuongHieu) || ThuongHieu(sp) == f.ThuongHieu) &&
            (string.IsNullOrEmpty(f.KichCo) || KichCo(sp).Contains(f.KichCo)) &&
            (string.IsNullOrEmpty(f.MauSac) || MauSac(sp).Contains(f.MauSac));

        public static string[] DiemNoiBat(int maDM) => maDM switch
        {
            1 => new[] { "Thiết kế chuẩn thi đấu và tập luyện sân cỏ nhân tạo lẫn sân cỏ tự nhiên.", "Chất liệu bền bỉ, chống mài mòn tốt, giữ form ổn định sau nhiều trận đấu.", "Bảo quản nơi khô thoáng, lau sạch bụi bẩn bằng khăn ẩm sau khi sử dụng." },
            2 => new[] { "Tối ưu trọng lượng nhẹ và độ linh hoạt khi di chuyển, vung vợt trên sân cầu lông.", "Gia công tỉ mỉ, độ hoàn thiện cao, phù hợp cả người mới chơi lẫn bán chuyên.", "Tránh để nơi nhiệt độ quá cao hoặc ẩm ướt kéo dài để giữ độ bền tối đa." },
            3 => new[] { "Phù hợp cả thi đấu trong nhà (indoor) lẫn sân ngoài trời (outdoor).", "Thiết kế hỗ trợ độ bám, thoáng khí và giảm chấn khi bật nhảy tốc độ cao.", "Vệ sinh nhẹ sau buổi tập và bảo quản tránh ánh nắng trực tiếp." },
            4 => new[] { "Hỗ trợ tập luyện hiệu quả tại nhà và phòng Gym, tăng độ an toàn cho cổ tay và khớp.", "Bề mặt chống trượt, vật liệu an toàn không mùi khó chịu khi sử dụng lâu dài.", "Lau khô mồ hôi sau mỗi buổi tập để sản phẩm luôn sạch và bền màu." },
            5 => new[] { "Trọng lượng siêu nhẹ, tối ưu sự thoải mái cho các cự ly chạy bộ hằng ngày và marathon.", "Chất liệu thoáng khí, chống nước nhẹ, dễ vệ sinh sau khi chạy ngoài trời.", "Nên kiểm tra và vệ sinh định kỳ để duy trì hiệu năng hỗ trợ tốt nhất." },
            6 => new[] { "Chất liệu kháng clo hồ bơi, chống thấm nước và chịu lực tốt dưới môi trường nước.", "Thiết kế ôm gọn, giảm lực cản nước và hỗ trợ động tác bơi chuẩn kỹ thuật.", "Xả lại bằng nước sạch sau khi bơi và phơi râm mát, không phơi nắng gắt." },
            7 => new[] { "Đạt tiêu chuẩn tập luyện và thi đấu bóng bàn chuyên nghiệp tại câu lạc bộ hoặc tại nhà.", "Độ nảy, độ bám và kết cấu chắc chắn giúp kiểm soát bóng chính xác.", "Cất gọn trong hộp hoặc bao bảo vệ sau khi sử dụng để tránh ẩm mốc và va đập." },
            _ => new[] { "Sản phẩm dụng cụ thể thao chính hãng, kiểm tra kỹ lưỡng trước khi đóng gói.", "Phù hợp cho nhu cầu tập luyện hằng ngày và thi đấu phong trào.", "Hỗ trợ đổi trả trong 7 ngày nếu phát sinh lỗi từ nhà sản xuất." }
        };
    }
}
