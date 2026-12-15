using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Threading.Tasks;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.DAL
{
    internal class GiaDAL
    {
        public static DataTable LayLoaiHang()
        {
            return Functions.GetDataToTableParam("SELECT maloai, tenloai FROM loai_hang ORDER BY tenloai");
        }

        // Giá mới nhất của một loại hàng
        public static DataTable LayGiaHienTai(string maloai)
        {
            string sql = "SELECT TOP 1 magia, giatt, giaban, loinhuan, ngaythaydoi " +
                         "FROM gia WHERE maloai = @maloai ORDER BY ngaythaydoi DESC";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@maloai", maloai));
        }

        public static bool DaCapNhatHomNay(string maloai)
        {
            string sql = "SELECT COUNT(*) FROM gia WHERE maloai = @maloai " +
                         "AND CAST(ngaythaydoi AS date) = CAST(GETDATE() AS date)";
            return Convert.ToInt32(Functions.ExecuteScalarParam(sql,
                new SqlParameter("@maloai", maloai))) > 0;
        }

        public static string SinhMaGia()
        {
            return Functions.SinhMa("gia", "magia", "G");
        }

        public static void ThemGiaMoi(string magia, decimal giatt, decimal giaban,
                                      decimal loinhuan, string maloai, string manv)
        {
            string sql = "INSERT INTO gia (magia, giatt, ngaythaydoi, giaban, loinhuan, maloai, manv) " +
                         "VALUES (@magia, @giatt, GETDATE(), @giaban, @loinhuan, @maloai, @manv)";
            Functions.ExecuteNonQueryParam(sql,
                new SqlParameter("@magia", magia),
                new SqlParameter("@giatt", giatt),
                new SqlParameter("@giaban", giaban),
                new SqlParameter("@loinhuan", loinhuan),
                new SqlParameter("@maloai", maloai),
                new SqlParameter("@manv", string.IsNullOrEmpty(manv) ? (object)DBNull.Value : manv));
        }

        // Dùng cho form Lịch sử giá vốn. searchText rỗng = tất cả.
        public static DataTable LayLichSu(string searchText, DateTime tu, DateTime den)
        {
            string sql = "SELECT g.magia, l.tenloai, g.giatt, g.giaban, g.loinhuan, g.ngaythaydoi, n.tennv " +
                         "FROM gia g " +
                         "INNER JOIN loai_hang l ON g.maloai = l.maloai " +
                         "LEFT JOIN nhan_vien n ON g.manv = n.manv " +
                         "WHERE g.ngaythaydoi >= @tu AND g.ngaythaydoi <= @den " +
                         "AND (@s = '' OR l.tenloai LIKE @like OR g.magia LIKE @like) " +
                         "ORDER BY g.ngaythaydoi DESC";
            string s = searchText ?? "";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@tu", SqlDbType.DateTime) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.DateTime) { Value = den.Date.AddDays(1).AddMilliseconds(-3) },
                new SqlParameter("@s", s),
                new SqlParameter("@like", "%" + s + "%"));
        }
    }
}
