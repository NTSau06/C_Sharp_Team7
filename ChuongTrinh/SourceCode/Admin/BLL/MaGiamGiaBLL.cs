using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SportZoneAdmin.DAL;
using SportZoneAdmin.DTO;

namespace SportZoneAdmin.BLL
{
    public class MaGiamGiaBLL
    {
        private readonly MaGiamGiaDAL dal = new MaGiamGiaDAL();

        public List<MaGiamGiaDTO> GetAll(string keyword = "") => dal.GetAll(keyword);

        public int Save(MaGiamGiaDTO m)
        {
            m.Code = (m.Code ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(m.Code, @"^[A-Z0-9_-]{3,30}$"))
                throw new BusinessException("Code 3-30 ký tự, chỉ gồm chữ in hoa không dấu, số, '-' hoặc '_'.", "Code");
            if (m.PhanTramGiam < 1 || m.PhanTramGiam > 100) throw new BusinessException("Phần trăm giảm phải từ 1 đến 100.", "PhanTramGiam");
            if (m.SoTienGiamToiDa <= 0) throw new BusinessException("Số tiền giảm tối đa phải lớn hơn 0.", "SoTienGiamToiDa");
            if (m.DonToiThieu < 0) throw new BusinessException("Giá trị đơn tối thiểu không được âm.", "DonToiThieu");
            if (m.NgayKetThuc < m.NgayBatDau) throw new BusinessException("Ngày kết thúc phải sau ngày bắt đầu.", "NgayKetThuc");
            if (m.SoLuotToiDa < 1) throw new BusinessException("Số lượt sử dụng tối đa phải lớn hơn 0.", "SoLuotToiDa");
            if (dal.ExistsCode(m.Code, m.MaMGG)) throw new BusinessException($"Mã code \"{m.Code}\" đã tồn tại.", "Code");

            if (m.MaMGG == 0) return dal.Insert(m);

            MaGiamGiaDTO cu = dal.GetById(m.MaMGG) ?? throw new BusinessException("Mã giảm giá không còn tồn tại.");
            if (m.SoLuotToiDa < cu.SoLuotDaDung)
                throw new BusinessException($"Số lượt tối đa không được nhỏ hơn số lượt đã dùng ({cu.SoLuotDaDung}).", "SoLuotToiDa");
            dal.Update(m);
            return m.MaMGG;
        }

        public string Delete(int maMGG)
        {
            if (dal.CountDonHang(maMGG) > 0)
            {
                dal.SetTrangThai(maMGG, false);
                return "Mã đã được dùng trong đơn hàng nên không thể xóa vĩnh viễn. Đã chuyển sang trạng thái \"Vô hiệu hóa\".";
            }
            dal.Delete(maMGG);
            return "Đã xóa mã giảm giá.";
        }
    }
}
