using System;
using System.Data;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    internal class HanghoaBLL
    {
        // Sửa cho khớp dữ liệu thật trong DB
        public const string TT_DANGBAN = "1";
        public const string TT_NGUNGBAN = "0";
        private const string TT_HD_CHOXACNHAN = "Chờ xác nhận";
        private const string TT_HD_DANGXULY = "Đang xử lý";

        public static bool ChoPhepXem()
        {
            return session.DaDangnhap();
        }

        public static bool ChoPhepSua()
        {
            return session.LaGiamDoc();
        }

        public static string TenTrangThai(string tt)
        {
            return (tt ?? "").Trim() == TT_NGUNGBAN ? "Ngừng bán" : "Đang bán";
        }

        // Combo loại hàng, dòng đầu "-- Tất cả --" (giá trị rỗng)
        public static DataTable LayLoaiHangCombo()
        {
            DataTable dt = HanghoaDAL.LayLoaiHang();
            DataRow r = dt.NewRow();
            r["maloai"] = "";
            r["tenloai"] = "-- Tất cả --";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }

        public static DataTable LayDanhSach(string maloai)
        {
            return HanghoaDAL.LayDanhSach(maloai);
        }

        public static DataTable LayThongKe()
        {
            return HanghoaDAL.LayThongKe(TT_DANGBAN, TT_NGUNGBAN);
        }

        // Thêm cột giaban (giá bán loại hàng x trọng lượng + tiền công)
        public static DataTable LayChiTiet(string mahang)
        {
            if (string.IsNullOrWhiteSpace(mahang))
                throw new Exception("Vui lòng chọn một sản phẩm.");

            DataTable dt = HanghoaDAL.LayChiTiet(mahang);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy sản phẩm " + mahang + ".");

            DataRow r = dt.Rows[0];
            decimal giaLoai = So(r["giabanloai"]);
            decimal tl = So(r["tlsp"]);
            decimal tienCong = So(r["tiencong"]);

            if (tl <= 0)
            {
                tl = Functions.ParseValueFromMota(Convert.ToString(r["mota"]), "Tổng:");
                tienCong = 0m;
            }
            if (tl <= 0) tl = 1m;

            dt.Columns.Add("giaban", typeof(decimal));
            r["giaban"] = giaLoai * tl + tienCong;
            return dt;
        }

        private static decimal So(object v)
        {
            return (v == null || v == DBNull.Value) ? 0m : Convert.ToDecimal(v);
        }

        // Khác rỗng = không được khóa
        public static string KiemTraRangBuocKhoa(string mahang)
        {
            DataRow r = LayChiTiet(mahang).Rows[0];
            int ton = Convert.ToInt32(r["soluongton"]);
            if (ton > 0)
                return "Sản phẩm này còn " + ton + " trong kho.\nChỉ khóa được khi tồn kho bằng 0.";

            int hd = HanghoaDAL.DemHoaDonChua(mahang, TT_HD_CHOXACNHAN, TT_HD_DANGXULY);
            if (hd > 0)
                return "Sản phẩm này còn trong " + hd + " hóa đơn chưa hoàn tất.\nVui lòng xử lý xong trước khi khóa.";

            return "";
        }

        // Khóa nếu đang bán, mở khóa nếu đang ngừng bán. Trả về thông báo kết quả.
        public static string KhoaMo(string mahang)
        {
            if (!ChoPhepSua()) throw new Exception("Chỉ Giám đốc mới được khóa hoặc mở khóa sản phẩm.");

            DataRow r = LayChiTiet(mahang).Rows[0];
            if (Convert.ToString(r["trangthai"]).Trim() == TT_NGUNGBAN)
            {
                HanghoaDAL.DoiTrangThai(mahang, TT_DANGBAN);
                return "Đã mở khóa sản phẩm " + mahang + ".";
            }

            string loi = KiemTraRangBuocKhoa(mahang);
            if (loi != "") throw new Exception(loi);

            HanghoaDAL.DoiTrangThai(mahang, TT_NGUNGBAN);
            return "Đã khóa sản phẩm " + mahang + ".";
        }

        // duongAnhMoi rỗng = giữ ảnh cũ
        public static void CapNhatChiTiet(string mahang, decimal muctontoithieu, string duongAnhMoi)
        {
            if (!ChoPhepSua()) throw new Exception("Chỉ Giám đốc mới được sửa thông tin sản phẩm.");
            if (muctontoithieu < 0) throw new Exception("Mức tồn tối thiểu không được âm.");
            LayChiTiet(mahang);   // báo lỗi nếu sản phẩm không tồn tại

            string anhLuu = null;
            if (!string.IsNullOrEmpty(duongAnhMoi))
                anhLuu = LuuAnh(duongAnhMoi, mahang);

            HanghoaDAL.CapNhatChiTiet(mahang, Convert.ToInt32(muctontoithieu), anhLuu);
        }

        // ===== Ảnh =====
        private static string ThuMucGoc()
        {
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        // Copy ảnh vào Images\Sanpham với tên riêng, trả về đường dẫn tương đối để lưu DB
        private static string LuuAnh(string nguon, string mahang)
        {
            if (!File.Exists(nguon)) throw new Exception("Không tìm thấy file ảnh đã chọn.");

            string thuMuc = Path.Combine(ThuMucGoc(), "Images", "Sanpham");
            Directory.CreateDirectory(thuMuc);

            string ten = mahang + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(nguon);
            File.Copy(nguon, Path.Combine(thuMuc, ten), true);
            return "Images\\Sanpham\\" + ten;
        }

        // Tìm file ảnh thật từ đường dẫn lưu trong DB. Không thấy thì trả về rỗng.
        public static string TimFileAnh(string duongDan)
        {
            if (string.IsNullOrWhiteSpace(duongDan)) return "";

            string ten = Path.GetFileName(duongDan);
            string[] ungVien =
            {
                Path.Combine(ThuMucGoc(), duongDan),
                Path.Combine(ThuMucGoc(), "Images", "Sanpham", ten),
                Path.Combine(ThuMucGoc(), "Image", "Sanpham", ten)
            };
            foreach (string p in ungVien)
                if (File.Exists(p)) return p;
            return "";
        }

        // ===== Xuất Excel (OpenXML) =====
        public static void XuatExcel(DataTable dt, string duongDan, string tieuDe)
        {
            if (dt == null || dt.Rows.Count == 0)
                throw new Exception("Không có dữ liệu để xuất.");

            string[] tieuDeCot = { "Mã hàng", "Tên hàng", "Loại hàng", "Đơn vị tính",
                                   "Số lượng tồn", "Đơn giá vốn BQ", "Trạng thái" };
            string[] tenCot = { "mahang", "tenhang", "tenloai", "dvt",
                                "soluongton", "dongiavonbq", "trangthai" };

            using (SpreadsheetDocument doc = SpreadsheetDocument.Create(duongDan, SpreadsheetDocumentType.Workbook))
            {
                WorkbookPart wb = doc.AddWorkbookPart();
                wb.Workbook = new Workbook();
                WorksheetPart ws = wb.AddNewPart<WorksheetPart>();
                SheetData sheetData = new SheetData();
                ws.Worksheet = new Worksheet(sheetData);

                Sheets sheets = wb.Workbook.AppendChild(new Sheets());
                sheets.Append(new Sheet { Id = wb.GetIdOfPart(ws), SheetId = 1, Name = "San pham" });

                Row r1 = new Row();
                r1.Append(TaoChu(tieuDe));
                sheetData.Append(r1);
                sheetData.Append(new Row());

                Row hdr = new Row();
                for (int c = 0; c < tieuDeCot.Length; c++) hdr.Append(TaoChu(tieuDeCot[c]));
                sheetData.Append(hdr);

                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    Row r = new Row();
                    for (int c = 0; c < tenCot.Length; c++)
                    {
                        object v = dt.Rows[i][tenCot[c]];
                        if (tenCot[c] == "trangthai")
                            r.Append(TaoChu(TenTrangThai(Convert.ToString(v))));
                        else if (v is decimal || v is int || v is long || v is double)
                            r.Append(TaoSo(Convert.ToDecimal(v)));
                        else
                            r.Append(TaoChu(v == null || v == DBNull.Value ? "" : v.ToString()));
                    }
                    sheetData.Append(r);
                }
                wb.Workbook.Save();
            }
        }

        private static Cell TaoChu(string s)
        {
            return new Cell
            {
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(s))
            };
        }

        private static Cell TaoSo(decimal v)
        {
            return new Cell
            {
                DataType = CellValues.Number,
                CellValue = new CellValue(v.ToString(CultureInfo.InvariantCulture))
            };
        }
    }
}
