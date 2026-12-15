using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    // Dùng chung cho nhà cung cấp (laNCC = true) và xưởng chế tác (laNCC = false)
    internal class NguonnhapBLL
    {
        public const string TT_HOATDONG = "Hoạt động";
        public const string TT_NGUNG = "Ngưng hoạt động";
        public const string LOC_TATCA = "Tất cả";
        private const string TT_NHAP_DAHUY = "Đã hủy";

        // Quản lý nhà cung cấp / xưởng: chỉ Quản lý kho và Giám đốc
        public static bool DuocQuanLy()
        {
            return session.LaQuanLyKho() || session.LaGiamDoc();
        }
        public static string[] DanhSachLocTrangThai()
        {
            return new[] { LOC_TATCA, TT_HOATDONG, TT_NGUNG };
        }
        // trangthai = "Tất cả" hoặc rỗng: không lọc
        // ten: ô tìm theo tên, ma: ô tìm theo mã (để trống = không lọc)
        public static DataTable LayDanhSach(bool laNCC, string ten, string ma, string trangthai)
        {
            string tt = (trangthai == null || trangthai == LOC_TATCA) ? "" : trangthai;
            return NguonnhapDAL.LayDanhSach(laNCC, (ten ?? "").Trim(), (ma ?? "").Trim(), tt, TT_NHAP_DAHUY);
        }
        public static void DemTrangThai(DataTable dt, out int tong, out int hoatDong, out int ngung)
        {
            tong = 0; hoatDong = 0; ngung = 0;
            if (dt == null) return;
            foreach (DataRow r in dt.Rows)
            {
                tong++;
                if (Convert.ToString(r["trangthai"]) == TT_HOATDONG) hoatDong++;
                else ngung++;
            }
        }
        public static bool DangHoatDong(string trangthai)
        {
            return trangthai == TT_HOATDONG;
        }
        // Đơn đề xuất chưa nhập kho (nháp, chờ duyệt, đã duyệt) của đơn vị: cảnh báo trước khi khóa
        public static int DemDeXuatDangXuLy(bool laNCC, string ma)
        {
            return NguonnhapDAL.DemDeXuatDangXuLy(laNCC, ma, PhieudexuatBLL.TT_DX_NHAP,
                                                  PhieudexuatBLL.TT_DX_CHODUYET, PhieudexuatBLL.TT_DX_DADUYET);
        }
        // Đang hoạt động -> ngưng hoạt động, ngược lại thì mở lại. Trả về trạng thái mới.
        public static string DoiTrangThai(bool laNCC, string ma, string trangthaiHienTai)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!DuocQuanLy())
                throw new Exception("Chỉ Quản lý kho và Giám đốc được khóa / mở khóa.");
            if (string.IsNullOrWhiteSpace(ma))
                throw new Exception(laNCC ? "Vui lòng chọn một nhà cung cấp." : "Vui lòng chọn một xưởng chế tác.");

            string moi = DangHoatDong(trangthaiHienTai) ? TT_NGUNG : TT_HOATDONG;
            if (NguonnhapDAL.DoiTrangThai(laNCC, ma, trangthaiHienTai, moi) == 0)
                throw new Exception("Dữ liệu đã bị thay đổi bởi người khác, vui lòng tải lại danh sách.");
            return moi;
        }
    }
}