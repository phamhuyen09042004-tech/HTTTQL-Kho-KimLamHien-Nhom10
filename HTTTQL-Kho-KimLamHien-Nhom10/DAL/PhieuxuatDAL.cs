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
    internal class PhieuxuatDAL
    {
        // ===================== COMBO =====================
        public static DataTable LayKho()
        {
            return Functions.GetDataToTableParam("SELECT makho, tenkho FROM kho ORDER BY tenkho");
        }
        public static DataTable LayNhanVien()
        {
            return Functions.GetDataToTableParam("SELECT manv, tennv FROM nhan_vien ORDER BY tennv");
        }
        // ===================== PHIẾU XUẤT =====================
        // phieu_xuat_kho không lưu kho và nhân viên: kho lấy theo mặt hàng trong phiếu (mỗi phiếu chỉ một kho),
        // nhân viên là người lập hóa đơn của phiếu. makho / manv rỗng = tất cả.
        // Ngày xuất của phiếu xuất cũ nhất (NULL nếu chưa có phiếu nào)
        public static object LayNgayXuatDauTien()
        {
            return Functions.ExecuteScalarParam("SELECT MIN(ngayxuat) FROM phieu_xuat_kho");
        }
        public static DataTable LayDanhSachPhieuXuat(string makho, string manv, DateTime tu, DateTime den)
        {
            string sql = "SELECT p.maphieuxuat, p.ngayxuat, p.mahd, k.tenkho, kh.tenkh, n.tennv, " +
                         "p.tongmathang, p.thanhtienvon, p.trangthai " +
                         "FROM phieu_xuat_kho p " +
                         "LEFT JOIN hoa_don h ON p.mahd = h.mahd " +
                         "LEFT JOIN nhan_vien n ON h.manv = n.manv " +
                         "LEFT JOIN khach_hang kh ON h.makh = kh.makh " +
                         "OUTER APPLY (SELECT TOP 1 hh.makho FROM ct_phieu_xuat c " +
                         "             JOIN hang_hoa hh ON c.mahang = hh.mahang " +
                         "             WHERE c.maphieuxuat = p.maphieuxuat) x " +
                         "LEFT JOIN kho k ON x.makho = k.makho " +
                         "WHERE (@makho = '' OR x.makho = @makho) " +
                         "AND (@manv = '' OR h.manv = @manv) " +
                         "AND CAST(p.ngayxuat AS date) BETWEEN @tu AND @den " +
                         "ORDER BY p.ngayxuat DESC, p.maphieuxuat DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@makho", makho ?? ""),
                new SqlParameter("@manv", manv ?? ""),
                new SqlParameter("@tu", SqlDbType.Date) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.Date) { Value = den.Date });
        }
        public static DataTable LayPhieuXuat(string maphieuxuat)
        {
            string sql = "SELECT p.maphieuxuat, p.ngayxuat, p.trangthai, p.thanhtienvon, p.mahd, " +
                         "h.tongtien, n.tennv, kh.tenkh, kh.sdt, kh.diachi, k.tenkho " +
                         "FROM phieu_xuat_kho p " +
                         "LEFT JOIN hoa_don h ON p.mahd = h.mahd " +
                         "LEFT JOIN nhan_vien n ON h.manv = n.manv " +
                         "LEFT JOIN khach_hang kh ON h.makh = kh.makh " +
                         "OUTER APPLY (SELECT TOP 1 hh.makho FROM ct_phieu_xuat c " +
                         "             JOIN hang_hoa hh ON c.mahang = hh.mahang " +
                         "             WHERE c.maphieuxuat = p.maphieuxuat) x " +
                         "LEFT JOIN kho k ON x.makho = k.makho " +
                         "WHERE p.maphieuxuat = @ma";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieuxuat));
        }
        public static DataTable LayChiTietPhieuXuat(string maphieuxuat)
        {
            string sql = "SELECT c.mahang, hh.tenhang, c.soluong, c.tl_vang_bac, c.tl_da, c.tl_sp, " +
                         "c.dongiavon, c.dongiavon * c.soluong AS thanhtienvon " +
                         "FROM ct_phieu_xuat c " +
                         "JOIN hang_hoa hh ON c.mahang = hh.mahang " +
                         "WHERE c.maphieuxuat = @ma " +
                         "ORDER BY c.mahang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieuxuat));
        }
    }
}