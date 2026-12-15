using System;
using System.Data;
using System.Data.SqlClient;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.DAL
{
    // Yêu cầu kiểm kê của giám đốc = phiếu kiểm kê trạng thái "Chờ kiểm kê", chưa có dòng hàng.
    // Quản lý kho kiểm kê theo yêu cầu thì điền vào chính phiếu đó.
    internal class YeucaukiemkeDAL
    {
        private const string SQL_PHIEU =
            "SELECT p.maphieukiemke, p.ngaykiemke, p.trangthai, p.makho, k.tenkho, p.manv, nv.tennv, p.ghichu " +
            "FROM phieu_kiem_ke_kho p " +
            "LEFT JOIN kho k ON p.makho = k.makho " +
            "LEFT JOIN nhan_vien nv ON p.manv = nv.manv ";

        public static DataTable LayKhoHoatDong()
        {
            return Functions.GetDataToTableParam(
                "SELECT makho, tenkho FROM kho WHERE trangthai = N'Hoạt động' ORDER BY tenkho");
        }

        // Người lập yêu cầu (người đang đăng nhập). Cột: manv, tennv
        public static DataTable LayNhanVien(string manv)
        {
            return Functions.GetDataToTableParam("SELECT manv, tennv FROM nhan_vien WHERE manv = @manv",
                new SqlParameter("@manv", manv));
        }

        // Các phiếu của kho chưa hoàn tất (kể cả yêu cầu đang chờ kiểm kê), cũ nhất trước
        public static DataTable LayPhieuChuaHoanTat(string makho, string ttHoanTat)
        {
            return Functions.GetDataToTableParam(
                SQL_PHIEU + "WHERE p.makho = @makho AND p.trangthai <> @ht ORDER BY p.ngaykiemke, p.maphieukiemke",
                new SqlParameter("@makho", makho),
                new SqlParameter("@ht", ttHoanTat));
        }

        // Tất cả yêu cầu đang chờ quản lý kho kiểm kê
        public static DataTable LayYeuCauDangCho(string ttChoKiem)
        {
            return Functions.GetDataToTableParam(
                SQL_PHIEU + "WHERE p.trangthai = @tt ORDER BY p.ngaykiemke, p.maphieukiemke",
                new SqlParameter("@tt", ttChoKiem));
        }

        // Tạo yêu cầu trong 1 giao dịch: khóa bảng để không có 2 người cùng tạo cho 1 kho
        // hay cùng lấy 1 mã. Trả về mã phiếu mới, hoặc "" nếu kho đang có phiếu chưa hoàn tất.
        public static string TaoYeuCau(string makho, string manv, DateTime ngay, string ghichu, string ttChoKiem, string ttHoanTat)
        {
            string sql =
                "SET XACT_ABORT ON; BEGIN TRAN; " +
                "IF EXISTS (SELECT 1 FROM phieu_kiem_ke_kho WITH (UPDLOCK, HOLDLOCK) " +
                "           WHERE makho = @makho AND trangthai <> @ht) " +
                "BEGIN COMMIT; SELECT ''; RETURN; END; " +
                "DECLARE @so INT = ISNULL((SELECT MAX(TRY_CAST(SUBSTRING(maphieukiemke, 4, 10) AS INT)) " +
                "                          FROM phieu_kiem_ke_kho WITH (UPDLOCK, HOLDLOCK) " +
                "                          WHERE maphieukiemke LIKE 'PKK%'), 0) + 1; " +
                "DECLARE @ma VARCHAR(20) = 'PKK' + CASE WHEN @so < 1000 " +
                "    THEN RIGHT('00' + CAST(@so AS VARCHAR(10)), 3) ELSE CAST(@so AS VARCHAR(10)) END; " +
                "INSERT INTO phieu_kiem_ke_kho (maphieukiemke, ngaykiemke, trangthai, makho, manv, ghichu) " +
                "VALUES (@ma, @ngay, @tt, @makho, @manv, @ghichu); " +
                "COMMIT; SELECT @ma;";
            object o = Functions.ExecuteScalarParam(sql,
                new SqlParameter("@makho", makho),
                new SqlParameter("@manv", manv),
                new SqlParameter("@ngay", SqlDbType.DateTime) { Value = ngay },
                new SqlParameter("@tt", ttChoKiem),
                new SqlParameter("@ht", ttHoanTat),
                new SqlParameter("@ghichu", SqlDbType.NVarChar, 500)
                { Value = string.IsNullOrEmpty(ghichu) ? (object)DBNull.Value : ghichu });
            return o == null || o == DBNull.Value ? "" : Convert.ToString(o);
        }
    }
}