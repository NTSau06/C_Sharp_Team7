namespace SportZoneWeb.DTO
{
    public class DiaChiGiaoHangDTO
    {
        public int MaDC { get; set; }
        public int MaKH { get; set; }
        public string HoTenNhan { get; set; }
        public string SDT { get; set; }
        public string DiaChi { get; set; }
        public bool MacDinh { get; set; }
    }

    public class DanhGiaDTO
    {
        public int MaDG { get; set; }
        public int MaSP { get; set; }
        public int MaKH { get; set; }
        public string HoTen { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayDanhGia { get; set; }
    }

    public class LichSuDonHangDTO
    {
        public int MaDH { get; set; }
        public string TrangThai { get; set; }
        public DateTime ThoiGian { get; set; }
        public string GhiChu { get; set; }
    }

    public class ThongBaoDTO
    {
        public int MaTB { get; set; }
        public int MaKH { get; set; }
        public int? MaDH { get; set; }
        public string TieuDe { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayTao { get; set; }
        public bool DaDoc { get; set; }
    }
}
