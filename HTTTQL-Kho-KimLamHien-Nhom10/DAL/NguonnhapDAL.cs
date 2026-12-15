using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.DAL
{
    // Dùng chung cho nhà cung cấp (laNCC = true) và xưởng chế tác (laNCC = false)
    internal class NguonnhapDAL
    {
        // Tên bảng / cột là hằng số trong code, không lấy từ người dùng
        private static string Bang(bool laNCC) { return laNCC ? "nha_cung_cap" : "xuong_che_tac"; }
        private static string CotMa(bool laNCC) { return laNCC ? "mancc" : "maxuong"; }
        private static string CotTen(bool laNCC) { return laNCC ? "tenncc" : "tenxuong"; }

        // Ký tự đặc biệt của LIKE (%, _, [) được hiểu đúng là chữ, vd. mã "NCC_T01"
        private static string ChuoiLike(string s)
        {
            return "%" + (s ?? "").Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        }
        // tenTK: tìm theo tên, maTK: tìm theo mã (rỗng = bỏ qua). trangthai rỗng = tất cả.
        // Cột: ma, ten, sdt, diachi, trangthai, sophieunhap (số phiếu nhập chưa hủy từ đơn vị này)
        public static DataTable LayDanhSach(bool laNCC, string tenTK, string maTK, string trangthai, string ttNhapHuy)
        {
            string ma = CotMa(laNCC), ten = CotTen(laNCC);
            string sql = "SELECT d." + ma + " AS ma, d." + ten + " AS ten, d.sdt, d.diachi, d.trangthai, " +
                         "(SELECT COUNT(*) FROM phieu_nhap_kho p WHERE p." + ma + " = d." + ma +
                         " AND p.trangthai <> @huy) AS sophieunhap " +
                         "FROM " + Bang(laNCC) + " d " +
                         "WHERE (@ten = '' OR d." + ten + " LIKE @likeTen) " +
                         "AND (@ma = '' OR d." + ma + " LIKE @likeMa) " +
                         "AND (@tt = '' OR d.trangthai = @tt) " +
                         "ORDER BY d." + ten;
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@huy", ttNhapHuy),
                new SqlParameter("@ten", tenTK ?? ""),
                new SqlParameter("@likeTen", ChuoiLike(tenTK)),
                new SqlParameter("@ma", maTK ?? ""),
                new SqlParameter("@likeMa", ChuoiLike(maTK)),
                new SqlParameter("@tt", trangthai ?? ""));
        }
        // Số đơn đề xuất của đơn vị đang ở một trong 3 trạng thái chưa nhập kho
        public static int DemDeXuatDangXuLy(bool laNCC, string ma, string tt1, string tt2, string tt3)
        {
            object o = Functions.ExecuteScalarParam(
                "SELECT COUNT(*) FROM phieu_de_xuat_nhap WHERE " + CotMa(laNCC) + " = @ma " +
                "AND trangthai IN (@t1, @t2, @t3)",
                new SqlParameter("@ma", ma),
                new SqlParameter("@t1", tt1),
                new SqlParameter("@t2", tt2),
                new SqlParameter("@t3", tt3));
            return o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);
        }
        // Chỉ đổi khi trạng thái còn đúng ttCu. Trả về số dòng cập nhật.
        public static int DoiTrangThai(bool laNCC, string ma, string ttCu, string ttMoi)
        {
            object o = Functions.ExecuteScalarParam(
                "UPDATE " + Bang(laNCC) + " SET trangthai = @moi WHERE " + CotMa(laNCC) + " = @ma AND trangthai = @cu; " +
                "SELECT @@ROWCOUNT;",
                new SqlParameter("@moi", ttMoi),
                new SqlParameter("@ma", ma),
                new SqlParameter("@cu", ttCu));
            return Convert.ToInt32(o);
        }
    }
}