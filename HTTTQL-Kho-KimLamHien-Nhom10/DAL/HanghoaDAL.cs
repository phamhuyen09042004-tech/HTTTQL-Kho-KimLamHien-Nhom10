using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HTTTQL_Kho_KimLamHien_Nhom10.DAL
{
    internal class HanghoaDAL
    {
        public static DataTable LayLoaiHang()
        {
            return Functions.GetDataToTableParam("SELECT maloai, tenloai FROM loai_hang ORDER BY tenloai");
        }

        // maloai rỗng = tất cả. Mỗi sản phẩm đúng một dòng.
        public static DataTable LayDanhSach(string maloai)
        {
            string sql = "SELECT h.mahang, h.tenhang, l.tenloai, h.dvt, " +
                         "ISNULL(h.soluongton, 0) AS soluongton, ISNULL(h.dongiavonbq, 0) AS dongiavonbq, " +
                         "CAST(h.trangthai AS varchar(10)) AS trangthai, h.makho, " +
                         "ISNULL(h.muctontoithieu, 0) AS muctontoithieu, " +
                         "CASE WHEN EXISTS (SELECT 1 FROM gia g WHERE g.maloai = h.maloai) THEN 0 ELSE 1 END AS chuanhapgia " +
                         "FROM hang_hoa h " +
                         "LEFT JOIN loai_hang l ON h.maloai = l.maloai " +
                         "WHERE (@maloai = '' OR h.maloai = @maloai) " +
                         "ORDER BY h.mahang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@maloai", maloai ?? ""));
        }

        // Một dòng: tong, tonthap, dangban, ngungban
        public static DataTable LayThongKe(string ttDangBan, string ttNgungBan)
        {
            string sql = "SELECT COUNT(*) AS tong, " +
                         "ISNULL(SUM(CASE WHEN ISNULL(soluongton, 0) < ISNULL(muctontoithieu, 0) THEN 1 ELSE 0 END), 0) AS tonthap, " +
                         "ISNULL(SUM(CASE WHEN CAST(trangthai AS varchar(10)) = @ban THEN 1 ELSE 0 END), 0) AS dangban, " +
                         "ISNULL(SUM(CASE WHEN CAST(trangthai AS varchar(10)) = @ngung THEN 1 ELSE 0 END), 0) AS ngungban " +
                         "FROM hang_hoa";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ban", ttDangBan),
                new SqlParameter("@ngung", ttNgungBan));
        }

        public static DataTable LayChiTiet(string mahang)
        {
            string sql = "SELECT h.mahang, h.tenhang, h.dvt, l.tenloai, h.maloai, " +
                         "CAST(h.trangthai AS varchar(10)) AS trangthai, " +
                         "ISNULL(h.soluongton, 0) AS soluongton, ISNULL(h.dongiavonbq, 0) AS giavon, " +
                         "ISNULL(h.muctontoithieu, 0) AS nguongton, h.anhbia, h.mota, " +
                         "(SELECT TOP 1 g.giaban FROM gia g WHERE g.maloai = h.maloai " +
                         "   ORDER BY g.ngaythaydoi DESC) AS giabanloai, " +
                         "(SELECT TOP 1 c.tl_sp FROM ct_phieu_nhap c " +
                         "   JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "   WHERE c.mahang = h.mahang ORDER BY p.ngaynhap DESC) AS tlsp, " +
                         "(SELECT TOP 1 c.tiencong FROM ct_phieu_nhap c " +
                         "   JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "   WHERE c.mahang = h.mahang ORDER BY p.ngaynhap DESC) AS tiencong " +
                         "FROM hang_hoa h " +
                         "LEFT JOIN loai_hang l ON h.maloai = l.maloai " +
                         "WHERE h.mahang = @ma";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", mahang));
        }

        // anhbia = null thì giữ nguyên ảnh cũ
        public static void CapNhatChiTiet(string mahang, int muctontoithieu, string anhbia)
        {
            string sql = "UPDATE hang_hoa SET muctontoithieu = @muc, anhbia = ISNULL(@anh, anhbia) " +
                         "WHERE mahang = @ma";
            Functions.ExecuteNonQueryParam(sql,
                new SqlParameter("@muc", muctontoithieu),
                new SqlParameter("@anh", (object)anhbia ?? DBNull.Value),
                new SqlParameter("@ma", mahang));
        }

        public static void DoiTrangThai(string mahang, string trangthai)
        {
            Functions.ExecuteNonQueryParam(
                "UPDATE hang_hoa SET trangthai = @tt WHERE mahang = @ma",
                new SqlParameter("@tt", trangthai),
                new SqlParameter("@ma", mahang));
        }

        // Số hóa đơn chưa hoàn tất có chứa sản phẩm này
        public static int DemHoaDonChua(string mahang, string tt1, string tt2)
        {
            string sql = "SELECT COUNT(DISTINCT d.mahd) FROM hoa_don d " +
                         "JOIN ct_hoa_don c ON c.mahd = d.mahd " +
                         "WHERE c.mahang = @ma AND d.trangthai IN (@t1, @t2)";
            return Convert.ToInt32(Functions.ExecuteScalarParam(sql,
                new SqlParameter("@ma", mahang),
                new SqlParameter("@t1", tt1),
                new SqlParameter("@t2", tt2)));
        }
    }
}
