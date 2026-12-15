using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Globalization;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    internal class GiaBLL
    {
        public static bool ChoPhepTruyCap()
        {
            return session.LaGiamDoc();
        }

        public static DataTable LayLoaiHang()
        {
            return GiaDAL.LayLoaiHang();
        }

        public static DataTable LayGiaHienTai(string maloai)
        {
            if (string.IsNullOrWhiteSpace(maloai)) return new DataTable();
            return GiaDAL.LayGiaHienTai(maloai);
        }

        public static bool DaCapNhatHomNay(string maloai)
        {
            return GiaDAL.DaCapNhatHomNay(maloai);
        }

        public static decimal TinhGiaBan(decimal giatt, decimal loinhuan)
        {
            return giatt * (1 + loinhuan);
        }

        // Nhận 10.700.000 / 10,700,000 / 10700000 / 0.02 / 0,02
        public static bool TryParseSo(string s, out decimal kq)
        {
            kq = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;

            string c = s.Trim();
            if (c.Contains(".") && c.Contains(","))
                c = c.Replace(".", "").Replace(",", ".");
            else if (c.Contains(","))
                c = c.Replace(",", ".");
            else if (c.Contains("."))
            {
                int soCham = c.Split('.').Length - 1;
                if (soCham > 1)
                    c = c.Replace(".", "");
                else
                {
                    int sauCham = c.Length - 1 - c.IndexOf('.');
                    if (sauCham == 3 && c.Length > 4) c = c.Replace(".", "");   // 10.700 là hàng nghìn
                }
            }
            return decimal.TryParse(c, NumberStyles.Number, CultureInfo.InvariantCulture, out kq);
        }

        // Trả về "" nếu hợp lệ, ngược lại là nội dung lỗi
        public static string KiemTraGiaTT(string s, out decimal giatt)
        {
            giatt = 0;
            if (string.IsNullOrWhiteSpace(s)) return "Giá thị trường bắt buộc phải nhập!";
            if (!TryParseSo(s, out giatt) || giatt <= 0) return "Giá thị trường phải là số dương!";
            return "";
        }

        // Nhập 2 hoặc 0.02 đều ra 0.02. Trả về "" nếu hợp lệ.
        public static string KiemTraLoiNhuan(string s, out decimal loinhuan)
        {
            loinhuan = 0;
            if (string.IsNullOrWhiteSpace(s)) return "Tỷ lệ lợi nhuận bắt buộc phải nhập!";
            if (!TryParseSo(s, out loinhuan) || loinhuan < 0) return "Tỷ lệ lợi nhuận không hợp lệ!";
            if (loinhuan >= 1) loinhuan = loinhuan / 100;
            return "";
        }

        // Sai thì ném Exception
        public static void LuuGiaMoi(string maloai, string giattStr, string loinhuanStr)
        {
            if (!ChoPhepTruyCap()) throw new Exception("Chỉ Giám đốc mới được cập nhật giá.");
            if (string.IsNullOrWhiteSpace(maloai)) throw new Exception("Vui lòng chọn loại hàng trước khi cập nhật giá!");

            decimal giatt, loinhuan;
            string loi = KiemTraGiaTT(giattStr, out giatt);
            if (loi != "") throw new Exception(loi);
            loi = KiemTraLoiNhuan(loinhuanStr, out loinhuan);
            if (loi != "") throw new Exception(loi);

            decimal giaban = TinhGiaBan(giatt, loinhuan);
            GiaDAL.ThemGiaMoi(GiaDAL.SinhMaGia(), giatt, giaban, loinhuan, maloai, session.MaNhanVien);
        }

        public static DataTable LayLichSu(string searchText, DateTime tu, DateTime den)
        {
            if (tu.Date > den.Date) throw new Exception("Từ ngày không được lớn hơn đến ngày.");
            return GiaDAL.LayLichSu((searchText ?? "").Trim(), tu, den);
        }
    }
}
