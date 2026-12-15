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
    internal class NguoidungDAL
    {
        // ten rỗng = tất cả, chucvu rỗng = tất cả
        public static DataTable LayDanhSach(string ten, string chucvu)
        {
            string sql = "SELECT manv, tennv, chucvu, tendangnhap, " +
                         "CAST(lanDNdau AS int) AS landndau, ngaytao, ngaycapnhat, trangthai " +
                         "FROM nhan_vien " +
                         "WHERE (@ten = '' OR tennv LIKE @like) " +
                         "AND (@cv = '' OR chucvu = @cv) " +
                         "ORDER BY manv DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ten", ten ?? ""),
                new SqlParameter("@like", "%" + (ten ?? "") + "%"),
                new SqlParameter("@cv", chucvu ?? ""));
        }
        public static DataTable LayChucVu()
        {
            return Functions.GetDataToTableParam(
                "SELECT DISTINCT chucvu FROM nhan_vien WHERE chucvu IS NOT NULL ORDER BY chucvu");
        }
        public static DataTable LayMotNhanVien(string manv)
        {
            return Functions.GetDataToTableParam(
                "SELECT manv, tendangnhap, trangthai FROM nhan_vien WHERE manv = @manv",
                new SqlParameter("@manv", manv));
        }
        public static void DoiTrangThai(string manv, string trangthai)
        {
            Functions.ExecuteNonQueryParam(
                "UPDATE nhan_vien SET trangthai = @tt, ngaycapnhat = GETDATE() WHERE manv = @manv",
                new SqlParameter("@tt", trangthai),
                new SqlParameter("@manv", manv));
        }
        public static DataTable LayTheoTenDangNhap(string tendn)
        {
            return Functions.GetDataToTableParam(
                "SELECT manv, tennv, tendangnhap, matkhau, chucvu, trangthai, " +
                "CAST(lanDNdau AS int) AS landndau FROM nhan_vien WHERE tendangnhap = @u",
                new SqlParameter("@u", tendn));
        }
        public static void CapNhatMatKhau(string tendn, string hash, bool laLanDau)
        {
            Functions.CapNhatMatKhau(tendn, hash, laLanDau);
        }
        public static string SinhMaMoi()
        {
            return Functions.SinhMa("nhan_vien", "manv", "NV");
        }

        public static DataTable LayTheoMa(string ma)
        {
            return Functions.GetDataToTableParam(
                "SELECT manv, tennv, tendangnhap, chucvu, sdt, diachi, email, ngaytao, trangthai " +
                "FROM nhan_vien WHERE manv = @ma",
                new SqlParameter("@ma", ma));
        }

        public static int DemTenDangNhap(string tendn)
        {
            return Convert.ToInt32(Functions.ExecuteScalarParam(
                "SELECT COUNT(*) FROM nhan_vien WHERE tendangnhap = @u",
                new SqlParameter("@u", tendn)));
        }

        public static void ThemNhanVien(string manv, string tennv, string chucvu, string sdt,
                                        string diachi, string email, string tendn, string hash)
        {
            string sql = "INSERT INTO nhan_vien " +
                         "(manv, tennv, tendangnhap, matkhau, chucvu, sdt, diachi, email, " +
                         "lanDNdau, trangthai, ngaycapnhat, ngaytao) " +
                         "VALUES (@manv, @tennv, @tendn, @matkhau, @chucvu, @sdt, @diachi, @email, " +
                         "1, N'Hoạt động', GETDATE(), GETDATE())";
            Functions.ExecuteNonQueryParam(sql,
                new SqlParameter("@manv", manv),
                new SqlParameter("@tennv", tennv),
                new SqlParameter("@tendn", tendn),
                new SqlParameter("@matkhau", hash),
                new SqlParameter("@chucvu", chucvu),
                new SqlParameter("@sdt", sdt),
                new SqlParameter("@diachi", diachi),
                new SqlParameter("@email", email));
        }

        public static void CapNhatThongTin(string manv, string tennv, string chucvu,
                                           string sdt, string diachi, string email)
        {
            string sql = "UPDATE nhan_vien SET tennv = @tennv, chucvu = @chucvu, sdt = @sdt, " +
                         "diachi = @diachi, email = @email, ngaycapnhat = GETDATE() WHERE manv = @manv";
            Functions.ExecuteNonQueryParam(sql,
                new SqlParameter("@tennv", tennv),
                new SqlParameter("@chucvu", chucvu),
                new SqlParameter("@sdt", sdt),
                new SqlParameter("@diachi", diachi),
                new SqlParameter("@email", email),
                new SqlParameter("@manv", manv));
        }
    }
}
