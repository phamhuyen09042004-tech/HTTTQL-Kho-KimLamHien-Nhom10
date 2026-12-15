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
    internal class PhieudexuatBLL
    {
        // "Chờ xác nhận" = phiếu nháp (khớp với dashboard Quản lý kho)
        public const string TT_DX_NHAP = "Chờ xác nhận";
        public const string TT_DX_CHODUYET = "Chờ duyệt";
        public const string TT_DX_DADUYET = "Đã duyệt";
        public const string TT_DX_TUCHOI = "Từ chối";
        private const string TT_HOATDONG = "Hoạt động";
        private const string TT_HH_KINHDOANH = "Đang kinh doanh";
        private const string TT_NHAP_HOANTHANH = "Hoàn thành";
        // ===================== NGUỒN NHẬP =====================
        // laNCC = true: nhà cung cấp, false: xưởng chế tác. Cột: ma, ten
        public static DataTable LayNguonNhap(bool laNCC, string maDangChon)
        {
            return laNCC ? PhieudexuatDAL.LayNhaCungCap(TT_HOATDONG, maDangChon)
                         : PhieudexuatDAL.LayXuong(TT_HOATDONG, maDangChon);
        }
        // ===================== HÀNG HÓA =====================
        // Từ khóa rỗng = danh sách hàng dưới mức tồn tối thiểu
        public static DataTable LayHangHoa(string tukhoa)
        {
            return PhieudexuatDAL.LayHangHoa((tukhoa ?? "").Trim(), TT_HH_KINHDOANH, TT_NHAP_HOANTHANH);
        }
        // ===================== DANH SÁCH SẢN PHẨM CỦA PHIẾU =====================
        public static DataTable TaoBangChiTiet()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("mahang", typeof(string));
            dt.Columns.Add("tenhang", typeof(string));
            dt.Columns.Add("soluongton", typeof(int));
            dt.Columns.Add("soluongdk", typeof(int));
            dt.Columns.Add("dongiadk", typeof(decimal));
            dt.Columns.Add("thanhtien", typeof(decimal));
            return dt;
        }
        // hang: một dòng của LayHangHoa. Đã có thì tăng số lượng thêm 1.
        // Thêm mới: số lượng gợi ý = phần thiếu so với mức tồn tối thiểu (ít nhất 1).
        public static void ThemSanPham(DataTable ct, DataRow hang)
        {
            string mahang = Convert.ToString(hang["mahang"]);
            foreach (DataRow r in ct.Rows)
            {
                if (r.RowState != DataRowState.Deleted && Convert.ToString(r["mahang"]) == mahang)
                {
                    r["soluongdk"] = SoNguyen(r["soluongdk"]) + 1;
                    TinhDong(r);
                    return;
                }
            }

            int ton = SoNguyen(hang["soluongton"]);
            int thieu = SoNguyen(hang["muctontoithieu"]) - ton;

            DataRow moi = ct.NewRow();
            moi["mahang"] = mahang;
            moi["tenhang"] = hang["tenhang"];
            moi["soluongton"] = ton;
            moi["soluongdk"] = thieu > 0 ? thieu : 1;
            moi["dongiadk"] = SoThuc(hang["dongiadk"]);
            TinhDong(moi);
            ct.Rows.Add(moi);
        }
        public static void TinhDong(DataRow r)
        {
            r["thanhtien"] = SoThuc(r["dongiadk"]) * SoNguyen(r["soluongdk"]);
        }
        public static decimal TinhTongTien(DataTable ct)
        {
            decimal tong = 0;
            foreach (DataRow r in ct.Rows)
            {
                if (r.RowState != DataRowState.Deleted)
                    tong += SoThuc(r["thanhtien"]);
            }
            return tong;
        }
        // ===================== PHIẾU ĐỀ XUẤT =====================
        public static string SinhMaDeXuat()
        {
            return Functions.SinhMa("phieu_de_xuat_nhap", "madexuat", "DX");
        }
        // guiDuyet = true: "Gửi đề xuất" (Chờ duyệt). false: "Lưu nháp".
        // maSua rỗng = tạo mới. Trả về mã phiếu đã lưu.
        public static string LuuPhieu(string maSua, bool guiDuyet, bool laNCC, string maNguon, DataTable ct)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được lập đơn đề xuất nhập hàng.");
            if (string.IsNullOrEmpty(maNguon))
                throw new Exception(laNCC ? "Vui lòng chọn nhà cung cấp." : "Vui lòng chọn xưởng chế tác.");

            int soDong = 0;
            foreach (DataRow r in ct.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                soDong++;
                string ten = "\"" + Convert.ToString(r["tenhang"]) + "\"";
                if (SoNguyen(r["soluongdk"]) <= 0)
                    throw new Exception("Số lượng đề xuất của " + ten + " phải là số dương.");
                if (SoThuc(r["dongiadk"]) <= 0)
                    throw new Exception("Đơn giá dự kiến của " + ten + " phải lớn hơn 0.");
                TinhDong(r);
            }
            if (soDong == 0)
                throw new Exception("Đơn đề xuất phải có ít nhất một mặt hàng.");

            bool laMoi = string.IsNullOrEmpty(maSua);
            string ma = laMoi ? SinhMaDeXuat() : maSua;
            PhieudexuatDAL.LuuPhieuDeXuat(laMoi, ma, guiDuyet ? TT_DX_CHODUYET : TT_DX_NHAP, TinhTongTien(ct),
                                          session.MaNhanVien, laNCC ? maNguon : null, laNCC ? null : maNguon,
                                          TT_DX_NHAP, TT_DX_TUCHOI, ct);
            return ma;
        }
        // Mở lại phiếu nháp hoặc phiếu bị từ chối để sửa
        public static void LayPhieuDeSua(string madexuat, out DataRow phieu, out DataTable ct)
        {
            DataTable dt = PhieudexuatDAL.LayPhieuDeXuat(madexuat);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy phiếu đề xuất " + madexuat + ".");

            phieu = dt.Rows[0];
            string tt = Convert.ToString(phieu["trangthai"]);
            if (tt != TT_DX_NHAP && tt != TT_DX_TUCHOI)
                throw new Exception("Chỉ sửa được phiếu nháp hoặc phiếu bị từ chối.");

            ct = TaoBangChiTiet();
            foreach (DataRow c in PhieudexuatDAL.LayChiTietDeXuat(madexuat).Rows)
            {
                DataRow r = ct.NewRow();
                r["mahang"] = c["mahang"];
                r["tenhang"] = c["tenhang"];
                r["soluongton"] = SoNguyen(c["soluongton"]);
                r["soluongdk"] = SoNguyen(c["soluongdk"]);
                r["dongiadk"] = SoThuc(c["dongiadk"]);
                TinhDong(r);
                ct.Rows.Add(r);
            }
            ct.AcceptChanges();
        }
        // ===================== TIỆN ÍCH =====================
        private static decimal SoThuc(object o)
        {
            return (o == null || o == DBNull.Value) ? 0 : Convert.ToDecimal(o);
        }
        private static int SoNguyen(object o)
        {
            return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
        }
    }
}