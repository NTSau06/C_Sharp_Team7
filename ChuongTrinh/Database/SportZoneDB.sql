/* =====================================================================
   HỆ THỐNG QUẢN LÝ VÀ BÁN DỤNG CỤ THỂ THAO - NHÓM 7
   Script tạo CSDL SportZoneDB (Microsoft SQL Server 2012 trở lên)
   - Bảng cốt lõi (1..11) + các bảng mở rộng cho Web (12..16: sổ địa chỉ, yêu thích,
     đánh giá, lịch sử trạng thái đơn, thông báo) + trigger tự động + dữ liệu mẫu.
   - Tài khoản mẫu:
       Quản trị viên : admin / admin123      ,  quanly / admin123
       Khách hàng    : nguyenvana / 123456   (tương tự cho các khách khác)
     Mật khẩu lưu dạng SALT$SHA256(SALT + MatKhau) (HEX in hoa) - khớp PasswordHasher (C#)
   ===================================================================== */
USE master;
GO
IF DB_ID(N'SportZoneDB') IS NOT NULL
BEGIN
    ALTER DATABASE SportZoneDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SportZoneDB;
END
GO
CREATE DATABASE SportZoneDB;
GO
USE SportZoneDB;
GO

/* ============================ 1. PhuongThucThanhToan ============================ */
CREATE TABLE PhuongThucThanhToan (
    MaPTTT   INT IDENTITY(1,1) CONSTRAINT PK_PhuongThucThanhToan PRIMARY KEY,
    TenPTTT  NVARCHAR(50) NOT NULL
);
GO

/* ============================ 2. QuanTriVien ============================ */
CREATE TABLE QuanTriVien (
    MaQTV        INT IDENTITY(1,1) CONSTRAINT PK_QuanTriVien PRIMARY KEY,
    HoTen        NVARCHAR(100) NOT NULL,
    TenDangNhap  VARCHAR(50)   NOT NULL CONSTRAINT UQ_QTV_TenDangNhap UNIQUE,
    MatKhau      VARCHAR(256)  NOT NULL
);
GO

/* ============================ 3. KhachHang ============================ */
CREATE TABLE KhachHang (
    MaKH         INT IDENTITY(1,1) CONSTRAINT PK_KhachHang PRIMARY KEY,
    HoTen        NVARCHAR(100) NOT NULL,
    TenDangNhap  VARCHAR(50)   NOT NULL CONSTRAINT UQ_KH_TenDangNhap UNIQUE,
    MatKhau      VARCHAR(256)  NOT NULL,
    SDT          VARCHAR(15)   NOT NULL,
    Email        VARCHAR(100)  NOT NULL CONSTRAINT UQ_KH_Email UNIQUE,
    DiaChi       NVARCHAR(255) NULL,
    TrangThai    BIT NOT NULL CONSTRAINT DF_KH_TrangThai DEFAULT 1
);
GO

/* ============================ 4. DanhMuc ============================ */
CREATE TABLE DanhMuc (
    MaDM   INT IDENTITY(1,1) CONSTRAINT PK_DanhMuc PRIMARY KEY,
    TenDM  NVARCHAR(100) NOT NULL,
    MoTa   NVARCHAR(500) NULL
);
GO

/* ============================ 5. SanPham ============================ */
CREATE TABLE SanPham (
    MaSP            INT IDENTITY(1,1) CONSTRAINT PK_SanPham PRIMARY KEY,
    TenSP           NVARCHAR(200) NOT NULL,
    GiaBan          DECIMAL(18,0) NOT NULL CONSTRAINT CK_SP_GiaBan CHECK (GiaBan > 0),
    SoLuongTon      INT NOT NULL CONSTRAINT DF_SP_SoLuongTon DEFAULT 0 CONSTRAINT CK_SP_SoLuongTon CHECK (SoLuongTon >= 0),
    MucTonToiThieu  INT NOT NULL CONSTRAINT DF_SP_MucTon DEFAULT 0 CONSTRAINT CK_SP_MucTon CHECK (MucTonToiThieu >= 0),
    HinhAnh         VARCHAR(255) NULL,
    MoTa            NVARCHAR(MAX) NULL,
    MaDM            INT NOT NULL CONSTRAINT FK_SanPham_DanhMuc REFERENCES DanhMuc(MaDM)
);
CREATE INDEX IX_SanPham_MaDM ON SanPham(MaDM);
GO

/* ============================ 6. MaGiamGia ============================ */
CREATE TABLE MaGiamGia (
    MaMGG            INT IDENTITY(1,1) CONSTRAINT PK_MaGiamGia PRIMARY KEY,
    Code             VARCHAR(30) NOT NULL CONSTRAINT UQ_MGG_Code UNIQUE,
    PhanTramGiam     INT NOT NULL CONSTRAINT CK_MGG_PhanTram CHECK (PhanTramGiam BETWEEN 1 AND 100),
    SoTienGiamToiDa  DECIMAL(18,0) NOT NULL CONSTRAINT CK_MGG_GiamToiDa CHECK (SoTienGiamToiDa >= 0),
    DonToiThieu      DECIMAL(18,0) NOT NULL CONSTRAINT DF_MGG_DonToiThieu DEFAULT 0 CONSTRAINT CK_MGG_DonToiThieu CHECK (DonToiThieu >= 0),
    NgayBatDau       DATETIME NOT NULL,
    NgayKetThuc      DATETIME NOT NULL,
    SoLuotToiDa      INT NOT NULL CONSTRAINT CK_MGG_SoLuotToiDa CHECK (SoLuotToiDa > 0),
    SoLuotDaDung     INT NOT NULL CONSTRAINT DF_MGG_SoLuotDaDung DEFAULT 0,
    TrangThai        BIT NOT NULL CONSTRAINT DF_MGG_TrangThai DEFAULT 1,
    CONSTRAINT CK_MGG_Ngay   CHECK (NgayKetThuc >= NgayBatDau),
    CONSTRAINT CK_MGG_SoLuot CHECK (SoLuotDaDung BETWEEN 0 AND SoLuotToiDa)
);
GO

/* ============================ 7. DonHang ============================ */
CREATE TABLE DonHang (
    MaDH                INT IDENTITY(1,1) CONSTRAINT PK_DonHang PRIMARY KEY,
    NgayDat             DATETIME NOT NULL CONSTRAINT DF_DH_NgayDat DEFAULT GETDATE(),
    TrangThai           NVARCHAR(30) NOT NULL CONSTRAINT DF_DH_TrangThai DEFAULT N'Chờ xác nhận'
                        CONSTRAINT CK_DH_TrangThai CHECK (TrangThai IN (N'Chờ xác nhận', N'Đã xác nhận', N'Đang giao',
                                                                        N'Đã giao hàng', N'Giao thất bại', N'Đã hủy')),
    DiaChiGiao          NVARCHAR(255) NOT NULL,
    TienGiam            DECIMAL(18,0) NOT NULL CONSTRAINT DF_DH_TienGiam DEFAULT 0 CONSTRAINT CK_DH_TienGiam CHECK (TienGiam >= 0),
    TongTien            DECIMAL(18,0) NOT NULL CONSTRAINT CK_DH_TongTien CHECK (TongTien >= 0),
    GhiChu              NVARCHAR(255) NULL,
    MaKH                INT NOT NULL CONSTRAINT FK_DonHang_KhachHang REFERENCES KhachHang(MaKH),
    MaPTTT              INT NOT NULL CONSTRAINT FK_DonHang_PTTT REFERENCES PhuongThucThanhToan(MaPTTT),
    MaQTV               INT NULL     CONSTRAINT FK_DonHang_QuanTriVien REFERENCES QuanTriVien(MaQTV),
    MaMGG               INT NULL     CONSTRAINT FK_DonHang_MaGiamGia REFERENCES MaGiamGia(MaMGG),
    TrangThaiThanhToan  NVARCHAR(30) NOT NULL CONSTRAINT DF_DH_TTThanhToan DEFAULT N'Chưa thanh toán'
                        CONSTRAINT CK_DH_TTThanhToan CHECK (TrangThaiThanhToan IN (N'Chưa thanh toán', N'Đã thanh toán', N'Thanh toán thất bại')),
    MaGiaoDich          NVARCHAR(100) NULL,
    MaXacThucDemo       NVARCHAR(64) NULL
);
CREATE INDEX IX_DonHang_NgayDat   ON DonHang(NgayDat);
CREATE INDEX IX_DonHang_TrangThai ON DonHang(TrangThai);
CREATE INDEX IX_DonHang_MaKH      ON DonHang(MaKH);
GO

/* ============================ 8. ChiTietDonHang ============================ */
CREATE TABLE ChiTietDonHang (
    MaDH     INT NOT NULL CONSTRAINT FK_CTDH_DonHang REFERENCES DonHang(MaDH),
    MaSP     INT NOT NULL CONSTRAINT FK_CTDH_SanPham REFERENCES SanPham(MaSP),
    SoLuong  INT NOT NULL CONSTRAINT CK_CTDH_SoLuong CHECK (SoLuong > 0),
    DonGia   DECIMAL(18,0) NOT NULL CONSTRAINT CK_CTDH_DonGia CHECK (DonGia > 0),
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaDH, MaSP)
);
GO

/* ============================ 9. GioHang ============================ */
CREATE TABLE GioHang (
    MaKH     INT NOT NULL CONSTRAINT FK_GioHang_KhachHang REFERENCES KhachHang(MaKH),
    MaSP     INT NOT NULL CONSTRAINT FK_GioHang_SanPham REFERENCES SanPham(MaSP),
    SoLuong  INT NOT NULL CONSTRAINT CK_GioHang_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT PK_GioHang PRIMARY KEY (MaKH, MaSP)
);
GO

/* ============================ 10. PhieuNhapKho ============================ */
CREATE TABLE PhieuNhapKho (
    MaPN          INT IDENTITY(1,1) CONSTRAINT PK_PhieuNhapKho PRIMARY KEY,
    NgayNhap      DATETIME NOT NULL CONSTRAINT DF_PN_NgayNhap DEFAULT GETDATE(),
    TongTienNhap  DECIMAL(18,0) NOT NULL CONSTRAINT DF_PN_TongTien DEFAULT 0 CONSTRAINT CK_PN_TongTien CHECK (TongTienNhap >= 0),
    GhiChu        NVARCHAR(255) NULL,
    MaQTV         INT NOT NULL CONSTRAINT FK_PhieuNhap_QuanTriVien REFERENCES QuanTriVien(MaQTV)
);
CREATE INDEX IX_PhieuNhapKho_NgayNhap ON PhieuNhapKho(NgayNhap);
GO

/* ============================ 11. ChiTietPhieuNhap ============================ */
CREATE TABLE ChiTietPhieuNhap (
    MaPN         INT NOT NULL CONSTRAINT FK_CTPN_PhieuNhap REFERENCES PhieuNhapKho(MaPN),
    MaSP         INT NOT NULL CONSTRAINT FK_CTPN_SanPham REFERENCES SanPham(MaSP),
    SoLuongNhap  INT NOT NULL CONSTRAINT CK_CTPN_SoLuong CHECK (SoLuongNhap > 0),
    GiaNhap      DECIMAL(18,0) NOT NULL CONSTRAINT CK_CTPN_GiaNhap CHECK (GiaNhap > 0),
    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY (MaPN, MaSP)
);
GO

/* ============================ 12. DiaChiGiaoHang ============================ */
CREATE TABLE DiaChiGiaoHang (
    MaDC       INT IDENTITY(1,1) CONSTRAINT PK_DiaChiGiaoHang PRIMARY KEY,
    MaKH       INT NOT NULL CONSTRAINT FK_DiaChi_KhachHang REFERENCES KhachHang(MaKH) ON DELETE CASCADE,
    HoTenNhan  NVARCHAR(100) NOT NULL,
    SDT        VARCHAR(15)   NOT NULL,
    DiaChi     NVARCHAR(255) NOT NULL,
    MacDinh    BIT NOT NULL CONSTRAINT DF_DiaChi_MacDinh DEFAULT 0
);
CREATE INDEX IX_DiaChiGiaoHang_MaKH ON DiaChiGiaoHang(MaKH);
GO

/* ============================ 13. YeuThich ============================ */
CREATE TABLE YeuThich (
    MaKH      INT NOT NULL CONSTRAINT FK_YeuThich_KhachHang REFERENCES KhachHang(MaKH) ON DELETE CASCADE,
    MaSP      INT NOT NULL CONSTRAINT FK_YeuThich_SanPham REFERENCES SanPham(MaSP) ON DELETE CASCADE,
    NgayThem  DATETIME NOT NULL CONSTRAINT DF_YeuThich_NgayThem DEFAULT GETDATE(),
    CONSTRAINT PK_YeuThich PRIMARY KEY (MaKH, MaSP)
);
GO

/* ============================ 14. DanhGia ============================ */
CREATE TABLE DanhGia (
    MaDG         INT IDENTITY(1,1) CONSTRAINT PK_DanhGia PRIMARY KEY,
    MaSP         INT NOT NULL CONSTRAINT FK_DanhGia_SanPham REFERENCES SanPham(MaSP) ON DELETE CASCADE,
    MaKH         INT NOT NULL CONSTRAINT FK_DanhGia_KhachHang REFERENCES KhachHang(MaKH) ON DELETE CASCADE,
    SoSao        TINYINT NOT NULL CONSTRAINT CK_DanhGia_SoSao CHECK (SoSao BETWEEN 1 AND 5),
    NoiDung      NVARCHAR(500) NOT NULL,
    NgayDanhGia  DATETIME NOT NULL CONSTRAINT DF_DanhGia_Ngay DEFAULT GETDATE(),
    CONSTRAINT UQ_DanhGia_SP_KH UNIQUE (MaSP, MaKH)
);
GO

/* ============================ 15. LichSuDonHang ============================ */
CREATE TABLE LichSuDonHang (
    MaLS       INT IDENTITY(1,1) CONSTRAINT PK_LichSuDonHang PRIMARY KEY,
    MaDH       INT NOT NULL CONSTRAINT FK_LichSu_DonHang REFERENCES DonHang(MaDH),
    TrangThai  NVARCHAR(30) NOT NULL,
    ThoiGian   DATETIME NOT NULL CONSTRAINT DF_LichSu_ThoiGian DEFAULT GETDATE(),
    GhiChu     NVARCHAR(255) NULL
);
CREATE INDEX IX_LichSuDonHang_MaDH ON LichSuDonHang(MaDH);
GO

/* ============================ 16. ThongBao ============================ */
CREATE TABLE ThongBao (
    MaTB     INT IDENTITY(1,1) CONSTRAINT PK_ThongBao PRIMARY KEY,
    MaKH     INT NOT NULL CONSTRAINT FK_ThongBao_KhachHang REFERENCES KhachHang(MaKH) ON DELETE CASCADE,
    MaDH     INT NULL CONSTRAINT FK_ThongBao_DonHang REFERENCES DonHang(MaDH),
    TieuDe   NVARCHAR(150) NOT NULL,
    NoiDung  NVARCHAR(500) NOT NULL,
    NgayTao  DATETIME NOT NULL CONSTRAINT DF_ThongBao_NgayTao DEFAULT GETDATE(),
    DaDoc    BIT NOT NULL CONSTRAINT DF_ThongBao_DaDoc DEFAULT 0
);
CREATE INDEX IX_ThongBao_MaKH ON ThongBao(MaKH, DaDoc);
GO

/* =====================================================================
                              DỮ LIỆU MẪU
   ===================================================================== */
INSERT INTO PhuongThucThanhToan(TenPTTT) VALUES
 (N'Thanh toán khi nhận hàng (COD)'),
 (N'Thanh toán online qua VNPay'),
 (N'Thanh toán online qua ví MoMo');

INSERT INTO QuanTriVien(HoTen, TenDangNhap, MatKhau) VALUES
 (N'Nguyễn Tam Sáu', 'admin',
   'A1B2C3D4E5F60718$' + CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST('A1B2C3D4E5F60718' + 'admin123' AS VARCHAR(200))), 2)),
 (N'Mai Tấn Thiện Nhân', 'quanly',
   '0F1E2D3C4B5A6978$' + CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST('0F1E2D3C4B5A6978' + 'admin123' AS VARCHAR(200))), 2));

INSERT INTO KhachHang(HoTen, TenDangNhap, MatKhau, SDT, Email, DiaChi, TrangThai)
SELECT v.HoTen, v.TDN,
       v.Salt + '$' + CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST(v.Salt + '123456' AS VARCHAR(200))), 2),
       v.SDT, v.Email, v.DiaChi, 1
FROM (VALUES
 (N'Nguyễn Văn An',   'nguyenvana',   '1A2B3C4D5E6F7081', '0901234567', 'an.nguyen@gmail.com',  N'12 Nguyễn Trãi, Q.5, TP.HCM'),
 (N'Trần Thị Bình',   'tranthibinh',  '2B3C4D5E6F708192', '0912345678', 'binh.tran@gmail.com',  N'45 Lê Lợi, Q.1, TP.HCM'),
 (N'Lê Hoàng Cường',  'lehoangcuong', '3C4D5E6F708192A3', '0923456789', 'cuong.le@gmail.com',   N'78 Cách Mạng Tháng 8, Q.3, TP.HCM'),
 (N'Phạm Minh Dũng',  'phamminhdung', '4D5E6F708192A3B4', '0934567890', 'dung.pham@gmail.com',  N'9 Võ Văn Ngân, TP. Thủ Đức'),
 (N'Hoàng Thu Hà',    'hoangthuha',   '5E6F708192A3B4C5', '0945678901', 'ha.hoang@gmail.com',   N'210 Phan Xích Long, Q. Phú Nhuận'),
 (N'Vũ Quốc Khánh',   'vuquockhanh',  '6F708192A3B4C5D6', '0956789012', 'khanh.vu@gmail.com',   N'33 Trường Chinh, Q. Tân Bình')
) v(HoTen, TDN, Salt, SDT, Email, DiaChi);

INSERT INTO DiaChiGiaoHang(MaKH, HoTenNhan, SDT, DiaChi, MacDinh)
SELECT MaKH, HoTen, SDT, DiaChi, 1 FROM KhachHang WHERE DiaChi IS NOT NULL;

INSERT INTO DanhMuc(TenDM, MoTa) VALUES
 (N'Bóng đá',       N'Bóng, giày, găng tay thủ môn, áo đấu'),
 (N'Cầu lông',      N'Vợt, cầu, giày và phụ kiện cầu lông'),
 (N'Bóng rổ',       N'Bóng rổ và phụ kiện'),
 (N'Gym & Fitness', N'Tạ, thảm tập, dây kháng lực, phụ kiện phòng tập'),
 (N'Chạy bộ',       N'Giày chạy, đồng hồ, phụ kiện chạy bộ'),
 (N'Bơi lội',       N'Kính bơi, mũ bơi, đồ bơi'),
 (N'Bóng bàn',      N'Vợt, bóng và phụ kiện bóng bàn');

INSERT INTO SanPham(TenSP, GiaBan, SoLuongTon, MucTonToiThieu, HinhAnh, MoTa, MaDM) VALUES
 (N'Bóng đá Động Lực UCV 3.05 số 5',             450000, 40, 10, 'sp01-bong-da-ucv.jpg', N'Bóng thi đấu tiêu chuẩn FIFA Quality', 1),
 (N'Giày đá bóng Mizuno Morelia Neo',           2150000, 12,  5, 'sp02-giay-da-bong-morelia.jpg', N'Da kangaroo, đế TF cho sân cỏ nhân tạo', 1),
 (N'Găng tay thủ môn Adidas Predator',           650000,  2,  5, 'sp03-gang-tay-thu-mon.jpg', N'Mút bám dính cao, có xương bảo vệ ngón', 1),
 (N'Áo đấu câu lạc bộ mùa giải mới',             250000, 60, 15, 'sp04-ao-dau-clb.jpg', N'Vải thun lạnh thoáng khí', 1),
 (N'Vợt cầu lông Yonex Astrox 77',              3200000,  8,  3, 'sp05-vot-cau-long-astrox.jpg', N'Vợt thiên công, khung carbon', 2),
 (N'Hộp cầu lông Thành Công (12 quả)',           230000, 50, 10, 'sp06-hop-cau-long.jpg', N'Cầu lông vũ tập luyện', 2),
 (N'Giày cầu lông Lining AYTS',                 1350000, 15,  5, 'sp07-giay-cau-long.jpg', N'Đế cao su chống trượt', 2),
 (N'Bóng rổ Molten BG4500 số 7',                1450000, 10,  3, 'sp08-bong-ro-bg4500.jpg', N'Da PU thi đấu FIBA', 3),
 (N'Bóng rổ Spalding TF-500',                    890000, 14,  4, 'sp09-bong-ro-tf500.jpg', N'Dùng trong nhà và ngoài trời', 3),
 (N'Tạ tay cao su 5kg (cặp)',                    420000, 25,  6, 'sp10-ta-tay-5kg.jpg', N'Bọc cao su chống trầy sàn', 4),
 (N'Thảm tập Yoga TPE 6mm',                      280000, 30,  8, 'sp11-tham-yoga.jpg', N'Chống trượt hai mặt, kèm túi', 4),
 (N'Dây kháng lực (bộ 5 dây)',                   190000, 35, 10, 'sp12-day-khang-luc.jpg', N'5 mức kháng lực khác nhau', 4),
 (N'Găng tay tập Gym',                           150000, 22,  8, 'sp13-gang-tay-gym.jpg', N'Có quấn cổ tay', 4),
 (N'Giày chạy bộ Nike Pegasus 41',              3290000,  9,  3, 'sp14-giay-chay-bo.jpg', N'Đệm ReactX êm ái', 5),
 (N'Đồng hồ chạy bộ Garmin Forerunner 165',     6990000,  1,  3, 'sp15-dong-ho-chay-bo.jpg', N'GPS, đo nhịp tim, màn AMOLED', 5),
 (N'Đai chạy bộ đựng điện thoại',                120000, 40, 10, 'sp16-dai-chay-bo.jpg', N'Chống nước, co giãn', 5),
 (N'Kính bơi Speedo Futura',                     390000, 18,  5, 'sp17-kinh-boi.jpg', N'Chống mờ, chống tia UV', 6),
 (N'Mũ bơi silicon',                              90000,  4, 10, 'sp18-mu-boi.jpg', N'Silicon co giãn, bền', 6),
 (N'Vợt bóng bàn Butterfly',                    1150000,  7,  3, 'sp19-vot-bong-ban.jpg', N'Cốt gỗ 5 lớp, mặt Tenergy', 7),
 (N'Bóng bàn DHS 3 sao (hộp 6)',                  95000, 45, 10, 'sp20-bong-ban-dhs.jpg', N'Bóng thi đấu tiêu chuẩn ITTF', 7),
 (N'Balo đựng vợt cầu lông Yonex Pro',          1150000, 16,  4, 'sp21-tui-vot-cau-long.jpg', N'Balo thể thao chuyên dụng đựng vợt cầu lông, nhiều ngăn khóa kéo tiện lợi, có ngăn giày riêng và quai đeo êm vai', 2),
 (N'Giày bóng rổ Adidas Pro Bounce',            2450000, 11,  4, 'sp22-giay-bong-ro-adidas.jpg', N'Thân lưới thoáng khí kết hợp đệm Bounce đàn hồi tốt, cổ lửng ôm cổ chân hỗ trợ bật nhảy và chuyển hướng', 3),
 (N'Giày bóng rổ cổ cao Adidas Conductor High', 2690000,  9,  3, 'sp23-giay-bong-ro-co-cao.jpg', N'Thiết kế cổ cao da tổng hợp cao cấp, đế cao su bám sàn indoor và outdoor cực tốt, phong cách thể thao cổ điển', 3),
 (N'Bình nước thể thao giữ nhiệt 750ml',         350000, 28,  8, 'sp24-binh-nuoc-the-thao.jpg', N'Thép không gỉ an toàn thực phẩm không chứa BPA, giữ lạnh lên tới 12 giờ, nắp vặn kín chống rò rỉ khi chạy bộ', 5),
 (N'Phao tập bơi ván Kickboard Arena',           290000, 24,  6, 'sp25-phao-tap-boi.jpg', N'Xốp EVA mật độ cao nổi tốt, hai tay cầm công thái học hỗ trợ tập đạp chân và giữ thăng bằng chuẩn kỹ thuật', 6),
 (N'Quần bơi nam chuyên nghiệp Speedo Jammer',    520000, 18,  5, 'sp26-quan-boi-nam.jpg', N'Vải co giãn 4 chiều kháng clo hồ bơi, dáng ôm gọn giảm lực cản nước và nhanh khô sau khi tập luyện', 6),
 (N'Bộ vợt bóng bàn tập luyện Pongori',          480000, 22,  6, 'sp27-bo-vot-bong-ban-pongori.jpg', N'Mặt vợt cao su bám xoáy tốt kèm bóng tập chuẩn 40mm, cán gỗ chắc tay phù hợp người mới và chơi phong trào', 7),
 (N'Bộ lưới và 4 vợt bóng bàn gia đình DHS',     790000, 14,  4, 'sp28-bo-luoi-vot-bong-ban.jpg', N'Trọn bộ gồm 4 vợt gỗ nhiều lớp và lưới kẹp bàn tiêu chuẩn, tiện lợi chơi đôi tại nhà, văn phòng hoặc câu lạc bộ', 7);

INSERT INTO MaGiamGia(Code, PhanTramGiam, SoTienGiamToiDa, DonToiThieu, NgayBatDau, NgayKetThuc, SoLuotToiDa, SoLuotDaDung, TrangThai) VALUES
 ('SPORT10',    10, 100000,  500000, DATEADD(DAY, -30, CAST(GETDATE() AS DATE)), DATEADD(DAY, 60, CAST(GETDATE() AS DATE)), 100, 2, 1),
 ('CHAOHE20',   20, 200000, 1000000, DATEADD(DAY, -10, CAST(GETDATE() AS DATE)), DATEADD(DAY, 20, CAST(GETDATE() AS DATE)),  50, 1, 1),
 ('TET2026',    15, 300000, 2000000, '20260120', '2026-02-20T23:59:59', 30, 0, 1),
 ('FREESHIP50', 50,  50000,  300000, DATEADD(DAY, -5, CAST(GETDATE() AS DATE)), DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), 200, 0, 0);

INSERT INTO PhieuNhapKho(NgayNhap, TongTienNhap, GhiChu, MaQTV) VALUES
 (DATEADD(DAY, -200, GETDATE()), 0, N'Nhập hàng khai trương cửa hàng', 1),
 (DATEADD(DAY, -25,  GETDATE()), 0, N'Bổ sung hàng bán chạy', 2);

INSERT INTO ChiTietPhieuNhap(MaPN, MaSP, SoLuongNhap, GiaNhap)
SELECT v.MaPN, v.MaSP, v.SL, ROUND(sp.GiaBan * 0.7, -3)
FROM (VALUES (1,1,33),(1,2,13),(1,3,3),(1,4,55),(1,5,9),(1,6,48),(1,7,16),(1,8,11),(1,9,15),(1,10,27),
             (1,11,31),(1,12,37),(1,13,18),(1,14,9),(1,15,2),(1,16,36),(1,17,20),(1,18,7),(1,19,8),(1,20,42),
             (2,1,10),(2,4,10),(2,6,5),(2,13,5),(2,14,2),(2,16,5),(2,20,5),
             (2,21,16),(2,22,11),(2,23,9),(2,24,28),(2,25,24),(2,26,18),(2,27,22),(2,28,14)) v(MaPN, MaSP, SL)
JOIN SanPham sp ON sp.MaSP = v.MaSP;

UPDATE pn SET TongTienNhap = x.Tong
FROM PhieuNhapKho pn
JOIN (SELECT MaPN, SUM(SoLuongNhap * GiaNhap) AS Tong FROM ChiTietPhieuNhap GROUP BY MaPN) x ON x.MaPN = pn.MaPN;

INSERT INTO DonHang(NgayDat, TrangThai, DiaChiGiao, TienGiam, TongTien, GhiChu, MaKH, MaPTTT, MaQTV, MaMGG) VALUES
 (DATEADD(DAY,-170,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 1, 1, 1, NULL),
 (DATEADD(DAY,-160,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 2, 1, 1, NULL),
 (DATEADD(DAY,-150,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 3, 1, 1, NULL),
 (DATEADD(DAY,-135,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 4, 1, 2, NULL),
 (DATEADD(DAY,-120,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 1, 1, 1, NULL),
 (DATEADD(DAY,-105,GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 5, 1, 2, NULL),
 (DATEADD(DAY,-95, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 6, 1, 1, NULL),
 (DATEADD(DAY,-80, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 2, 1, 1, NULL),
 (DATEADD(DAY,-65, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 3, 1, 2, NULL),
 (DATEADD(DAY,-50, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 4, 1, 1, NULL),
 (DATEADD(DAY,-40, GETDATE()), N'Đã hủy',        N'', 0,      0, N'Khách hàng đổi ý, yêu cầu hủy đơn', 5, 1, 1, NULL),
 (DATEADD(DAY,-30, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 6, 1, 2, NULL),
 (DATEADD(DAY,-20, GETDATE()), N'Giao thất bại', N'', 0,      0, N'Không liên lạc được với khách hàng', 1, 1, 1, NULL),
 (DATEADD(DAY,-12, GETDATE()), N'Đã giao hàng',  N'', 0,      0, NULL, 2, 1, 1, NULL),
 (DATEADD(DAY,-6,  GETDATE()), N'Đang giao',     N'', 0,      0, NULL, 3, 1, 1, NULL),
 (DATEADD(DAY,-4,  GETDATE()), N'Đã xác nhận',   N'', 75000,  0, NULL, 4, 1, 2, 1),
 (DATEADD(DAY,-2,  GETDATE()), N'Chờ xác nhận',  N'', 98000,  0, NULL, 5, 1, NULL, 1),
 (DATEADD(DAY,-1,  GETDATE()), N'Chờ xác nhận',  N'', 200000, 0, NULL, 6, 1, NULL, 2),
 (GETDATE(),                   N'Chờ xác nhận',  N'', 0,      0, NULL, 1, 1, NULL, NULL);

UPDATE dh SET DiaChiGiao = kh.DiaChi
FROM DonHang dh JOIN KhachHang kh ON kh.MaKH = dh.MaKH;

INSERT INTO ChiTietDonHang(MaDH, MaSP, SoLuong, DonGia)
SELECT v.MaDH, v.MaSP, v.SL, sp.GiaBan
FROM (VALUES (1,1,2),(1,4,2),  (2,5,1),(2,6,2),  (3,14,1),  (4,10,2),(4,11,1),  (5,8,1),(5,9,1),
             (6,2,1),(6,3,1),  (7,17,2),(7,18,3), (8,15,1), (9,19,1),(9,20,2), (10,7,1),(10,6,1),
             (11,5,1), (12,12,2),(12,13,1), (13,16,2), (14,14,1),(14,16,1), (15,1,1), (16,4,3),
             (17,11,2),(17,10,1), (18,5,1), (19,3,3)) v(MaDH, MaSP, SL)
JOIN SanPham sp ON sp.MaSP = v.MaSP;

UPDATE dh SET TongTien = x.TamTinh - dh.TienGiam
FROM DonHang dh
JOIN (SELECT MaDH, SUM(SoLuong * DonGia) AS TamTinh FROM ChiTietDonHang GROUP BY MaDH) x ON x.MaDH = dh.MaDH;

UPDATE DonHang SET TrangThaiThanhToan = N'Đã thanh toán' WHERE TrangThai = N'Đã giao hàng';

INSERT INTO LichSuDonHang(MaDH, TrangThai, ThoiGian, GhiChu)
SELECT dh.MaDH, m.TrangThai,
       CASE WHEN DATEADD(MINUTE, m.SauPhut, dh.NgayDat) > GETDATE() THEN GETDATE() ELSE DATEADD(MINUTE, m.SauPhut, dh.NgayDat) END,
       CASE WHEN m.TrangThai = dh.TrangThai THEN dh.GhiChu END
FROM DonHang dh
CROSS APPLY (VALUES
    (1, N'Chờ xác nhận', 0),
    (2, N'Đã xác nhận', 240),
    (3, N'Đang giao', 1440),
    (4, N'Đã giao hàng', 4320),
    (4, N'Giao thất bại', 4320),
    (2, N'Đã hủy', 120)) m(Buoc, TrangThai, SauPhut)
WHERE m.TrangThai = dh.TrangThai
   OR m.Buoc = 1
   OR (m.Buoc IN (2, 3) AND m.TrangThai IN (N'Đã xác nhận', N'Đang giao')
       AND m.Buoc < CASE dh.TrangThai WHEN N'Đang giao' THEN 3 WHEN N'Đã giao hàng' THEN 4 WHEN N'Giao thất bại' THEN 4 ELSE 0 END);

INSERT INTO GioHang(MaKH, MaSP, SoLuong) VALUES (2, 11, 1), (2, 12, 2), (3, 6, 1);
GO

/* =====================================================================
   TRIGGER TỰ ĐỘNG GHI LỊCH SỬ & THÔNG BÁO KHI ĐƠN HÀNG ĐỔI TRẠNG THÁI
   ===================================================================== */
CREATE TRIGGER TR_DonHang_LichSu ON DonHang AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO LichSuDonHang(MaDH, TrangThai, ThoiGian, GhiChu)
    SELECT i.MaDH, i.TrangThai, GETDATE(),
           CASE WHEN i.TrangThai IN (N'Đã hủy', N'Giao thất bại') THEN i.GhiChu END
    FROM inserted i
    LEFT JOIN deleted d ON d.MaDH = i.MaDH
    WHERE d.MaDH IS NULL OR d.TrangThai <> i.TrangThai;
END
GO

CREATE TRIGGER TR_DonHang_ThongBao ON DonHang AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO ThongBao(MaKH, MaDH, TieuDe, NoiDung)
    SELECT i.MaKH, i.MaDH,
           N'Đơn hàng #DH' + CAST(i.MaDH AS NVARCHAR(10)) + N': ' + i.TrangThai,
           CASE i.TrangThai
                WHEN N'Đã xác nhận'   THEN N'Cửa hàng đã xác nhận đơn hàng của bạn và đang chuẩn bị hàng.'
                WHEN N'Đang giao'     THEN N'Đơn hàng đang trên đường giao tới bạn. Vui lòng chú ý điện thoại.'
                WHEN N'Đã giao hàng'  THEN N'Đơn hàng đã được giao thành công. Cảm ơn bạn đã mua sắm tại SportZone!'
                WHEN N'Giao thất bại' THEN N'Giao hàng không thành công.' + ISNULL(N' Lý do: ' + NULLIF(LTRIM(RTRIM(i.GhiChu)), N''), N'')
                WHEN N'Đã hủy'        THEN N'Đơn hàng đã được hủy.' + ISNULL(N' Lý do: ' + NULLIF(LTRIM(RTRIM(i.GhiChu)), N''), N'')
                ELSE N'Trạng thái đơn hàng đã được cập nhật.' END
    FROM inserted i
    JOIN deleted d ON d.MaDH = i.MaDH
    WHERE d.TrangThai <> i.TrangThai;
END
GO
