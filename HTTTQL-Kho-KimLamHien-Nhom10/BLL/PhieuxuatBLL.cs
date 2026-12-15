using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using ClosedXML.Excel;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    internal class PhieuxuatBLL
    {
        // ===================== COMBO =====================
        // Dòng đầu là "Tất cả" (giá trị rỗng). Cột: makho, tenkho
        public static DataTable LayKhoCombo()
        {
            DataTable dt = PhieuxuatDAL.LayKho();
            DataRow r = dt.NewRow();
            r["makho"] = "";
            r["tenkho"] = "Tất cả";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // Dòng đầu là "Tất cả" (giá trị rỗng). Cột: manv, tennv
        public static DataTable LayNhanVienCombo()
        {
            DataTable dt = PhieuxuatDAL.LayNhanVien();
            DataRow r = dt.NewRow();
            r["manv"] = "";
            r["tennv"] = "Tất cả";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // ===================== PHIẾU XUẤT =====================
        // Mốc "từ ngày" mặc định để hiện tất cả phiếu xuất. Chưa có phiếu nào thì lấy hôm nay.
        public static DateTime LayNgayBatDauMacDinh()
        {
            object o = PhieuxuatDAL.LayNgayXuatDauTien();
            if (o == null || o == DBNull.Value) return DateTime.Today;
            return Convert.ToDateTime(o).Date;
        }
        public static DataTable LayDanhSachPhieuXuat(string makho, string manv, DateTime tu, DateTime den)
        {
            if (tu.Date > den.Date)
                throw new Exception("Từ ngày không được lớn hơn đến ngày.");
            return PhieuxuatDAL.LayDanhSachPhieuXuat(makho, manv, tu, den);
        }
        public static decimal TinhTongVon(DataTable dt)
        {
            decimal tong = 0;
            foreach (DataRow r in dt.Rows)
                tong += SoThuc(r["thanhtienvon"]);
            return tong;
        }
        public static DataRow LayPhieuXuat(string maphieuxuat)
        {
            if (string.IsNullOrWhiteSpace(maphieuxuat))
                throw new Exception("Vui lòng chọn một phiếu xuất.");
            DataTable dt = PhieuxuatDAL.LayPhieuXuat(maphieuxuat);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy phiếu xuất " + maphieuxuat + ".");
            return dt.Rows[0];
        }
        public static DataTable LayChiTietPhieuXuat(string maphieuxuat)
        {
            return PhieuxuatDAL.LayChiTietPhieuXuat(maphieuxuat);
        }
        // Xuất danh sách phiếu xuất đang hiển thị ra Excel (ClosedXML)
        public static void XuatExcelDanhSach(DataTable dt, string duongDan, string tieuDe)
        {
            if (dt == null || dt.Rows.Count == 0)
                throw new Exception("Không có dữ liệu để xuất.");

            string[] tieuDeCot = { "Mã phiếu xuất", "Ngày xuất", "Mã hóa đơn", "Kho", "Khách hàng",
                                   "Nhân viên lập HĐ", "Số mặt hàng", "Thành tiền vốn", "Trạng thái" };
            string[] tenCot = { "maphieuxuat", "ngayxuat", "mahd", "tenkho", "tenkh",
                                "tennv", "tongmathang", "thanhtienvon", "trangthai" };

            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("PhieuXuat");
                ws.Cell(1, 1).Value = tieuDe;
                ws.Range(1, 1, 1, tenCot.Length).Merge().Style.Font.SetBold().Font.SetFontSize(14);

                for (int c = 0; c < tieuDeCot.Length; c++)
                {
                    ws.Cell(3, c + 1).Value = tieuDeCot[c];
                    ws.Cell(3, c + 1).Style.Font.SetBold();
                }

                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    for (int c = 0; c < tenCot.Length; c++)
                    {
                        object v = dt.Rows[i][tenCot[c]];
                        IXLCell o = ws.Cell(i + 4, c + 1);
                        if (v == DBNull.Value) continue;
                        if (tenCot[c] == "ngayxuat")
                        {
                            o.Value = Convert.ToDateTime(v);
                            o.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        }
                        else if (tenCot[c] == "thanhtienvon")
                        {
                            o.Value = Convert.ToDouble(v);
                            o.Style.NumberFormat.Format = "#,##0";
                        }
                        else if (tenCot[c] == "tongmathang")
                            o.Value = Convert.ToInt32(v);
                        else
                            o.Value = Convert.ToString(v);
                    }
                }

                int dongTong = dt.Rows.Count + 4;
                ws.Cell(dongTong, 7).Value = "Tổng cộng";
                ws.Cell(dongTong, 7).Style.Font.SetBold();
                ws.Cell(dongTong, 8).Value = Convert.ToDouble(TinhTongVon(dt));
                ws.Cell(dongTong, 8).Style.NumberFormat.Format = "#,##0";
                ws.Cell(dongTong, 8).Style.Font.SetBold();

                ws.Columns().AdjustToContents();
                wb.SaveAs(duongDan);
            }
        }
        // ===================== TIỆN ÍCH =====================
        private static decimal SoThuc(object o)
        {
            return (o == null || o == DBNull.Value) ? 0 : Convert.ToDecimal(o);
        }
    }
}