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
    internal class PhieunhapBLL
    {
        public const string TT_NHAP_HOANTHANH = "Hoàn thành";
        public const string TT_NHAP_DAHUY = "Đã hủy";
        private const string TT_XUAT_DAHUY = "Đã hủy";
        private const string TT_DX_DADUYET = "Đã duyệt";
        private const string TT_DX_DANHAP = "Đã xác nhận";   // phiếu đề xuất đã được nhập kho
        // ===================== PHIẾU ĐỀ XUẤT ĐÃ DUYỆT =====================
        // Cột thêm "hienthi" cho combobox: DX001 - Nhà cung cấp: ABC (15/12/2026)
        public static DataTable LayDeXuatCombo(string tukhoa)
        {
            DataTable dt = PhieunhapDAL.LayDeXuatDaDuyet(TT_DX_DADUYET, (tukhoa ?? "").Trim());
            dt.Columns.Add("hienthi", typeof(string));
            foreach (DataRow r in dt.Rows)
            {
                r["hienthi"] = Convert.ToString(r["madexuat"]) + " - " + Convert.ToString(r["loainguon"]) + ": " +
                               Convert.ToString(r["tennguon"]) + " (" +
                               Convert.ToDateTime(r["ngaydexuat"]).ToString("dd/MM/yyyy") + ")";
            }
            return dt;
        }
        // ===================== CHI TIẾT NHẬP =====================
        // Số lượng thực nhận và đơn giá nhập mặc định lấy từ phiếu đề xuất
        public static DataTable LayChiTietNhap(string madexuat)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("mahang", typeof(string));
            dt.Columns.Add("tenhang", typeof(string));
            dt.Columns.Add("tenkho", typeof(string));
            dt.Columns.Add("soluongdk", typeof(int));
            dt.Columns.Add("soluong", typeof(int));
            dt.Columns.Add("chenhlech", typeof(int));
            dt.Columns.Add("tl_vang_bac", typeof(decimal));
            dt.Columns.Add("tl_da", typeof(decimal));
            dt.Columns.Add("tl_sp", typeof(decimal));
            dt.Columns.Add("dongianhap", typeof(decimal));
            dt.Columns.Add("tiencong", typeof(decimal));
            dt.Columns.Add("thanhtien", typeof(decimal));
            dt.Columns.Add("lydo", typeof(string));   // lý do chênh lệch của từng dòng

            foreach (DataRow c in PhieunhapDAL.LayChiTietDeXuat(madexuat, TT_NHAP_HOANTHANH).Rows)
            {
                DataRow r = dt.NewRow();
                r["mahang"] = c["mahang"];
                r["tenhang"] = c["tenhang"];
                r["tenkho"] = c["tenkho"];
                r["soluongdk"] = SoNguyen(c["soluongdk"]);
                r["soluong"] = SoNguyen(c["soluongdk"]);
                r["tl_vang_bac"] = SoThuc(c["tl_vang_bac"]);
                r["tl_da"] = SoThuc(c["tl_da"]);
                r["dongianhap"] = SoThuc(c["dongiadk"]);
                r["tiencong"] = SoThuc(c["tiencong"]);
                r["lydo"] = "";
                TinhDong(r);
                dt.Rows.Add(r);
            }
            return dt;
        }
        // TL SP = TL vàng/bạc + TL đá. Chênh lệch = thực nhận - đề xuất.
        // Thành tiền = SL thực nhận * (đơn giá nhập + tiền công). Hết chênh lệch thì bỏ lý do.
        public static void TinhDong(DataRow r)
        {
            int sl = SoNguyen(r["soluong"]);
            r["tl_sp"] = SoThuc(r["tl_vang_bac"]) + SoThuc(r["tl_da"]);
            r["chenhlech"] = sl - SoNguyen(r["soluongdk"]);
            r["thanhtien"] = sl * (SoThuc(r["dongianhap"]) + SoThuc(r["tiencong"]));
            if (SoNguyen(r["chenhlech"]) == 0) r["lydo"] = "";
        }
        // Vị trí dòng chênh lệch đầu tiên chưa có lý do, -1 nếu đã đủ
        public static int LayDongThieuLyDo(DataTable ct)
        {
            for (int i = 0; i < ct.Rows.Count; i++)
            {
                DataRow r = ct.Rows[i];
                if (SoNguyen(r["chenhlech"]) != 0 && Convert.ToString(r["lydo"]).Trim() == "")
                    return i;
            }
            return -1;
        }
        public static decimal TinhTongTien(DataTable ct)
        {
            decimal tong = 0;
            if (ct == null) return tong;
            foreach (DataRow r in ct.Rows)
                tong += SoThuc(r["thanhtien"]);
            return tong;
        }
        public static int DemDongChenhLech(DataTable ct)
        {
            int dem = 0;
            foreach (DataRow r in ct.Rows)
                if (SoNguyen(r["chenhlech"]) != 0) dem++;
            return dem;
        }
        // Luồng phụ: thực nhận nhiều hơn đề xuất -> danh sách để cảnh báo và hỏi xác nhận
        public static List<string> LayDongVuotDeXuat(DataTable ct)
        {
            List<string> ds = new List<string>();
            foreach (DataRow r in ct.Rows)
            {
                if (SoNguyen(r["chenhlech"]) > 0)
                    ds.Add("- " + Convert.ToString(r["tenhang"]) + ": đề xuất " + SoNguyen(r["soluongdk"]) +
                           ", thực nhận " + SoNguyen(r["soluong"]));
            }
            return ds;
        }
        // ===================== LƯU PHIẾU NHẬP =====================
        // Kiểm tra dữ liệu (luồng phụ 1) rồi lưu. Trả về mã phiếu nhập.
        public static string NhapKho(string madexuat, DataTable ct)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được nhập kho.");
            if (string.IsNullOrEmpty(madexuat))
                throw new Exception("Vui lòng chọn phiếu đề xuất đã duyệt.");
            if (ct == null || ct.Rows.Count == 0)
                throw new Exception("Phiếu đề xuất không có mặt hàng nào.");

            int soMatHang = 0;
            foreach (DataRow r in ct.Rows)
            {
                string ten = "\"" + Convert.ToString(r["tenhang"]) + "\"";
                int sl = SoNguyen(r["soluong"]);
                if (sl < 0)
                    throw new Exception("Số lượng thực nhận của " + ten + " không được âm.");
                TinhDong(r);

                // Mỗi dòng chênh lệch phải có lý do riêng
                string lydo = Convert.ToString(r["lydo"]).Trim();
                r["lydo"] = lydo;
                if (SoNguyen(r["chenhlech"]) != 0 && lydo == "")
                    throw new Exception("Vui lòng nhập lý do chênh lệch cho " + ten + ".");
                if (lydo.Length > 255)
                    throw new Exception("Lý do chênh lệch của " + ten + " tối đa 255 ký tự.");

                if (sl == 0) continue;   // không nhận được hàng này: vẫn ghi lại cùng lý do chênh lệch

                soMatHang++;
                if (SoThuc(r["tl_vang_bac"]) <= 0)
                    throw new Exception("Trọng lượng vàng/bạc của " + ten + " phải lớn hơn 0.");
                if (SoThuc(r["tl_da"]) < 0)
                    throw new Exception("Trọng lượng đá của " + ten + " không được âm.");
                if (SoThuc(r["dongianhap"]) <= 0)
                    throw new Exception("Đơn giá nhập của " + ten + " phải lớn hơn 0.");
                if (SoThuc(r["tiencong"]) < 0)
                    throw new Exception("Tiền công của " + ten + " không được âm.");
            }
            if (soMatHang == 0)
                throw new Exception("Phải có ít nhất một mặt hàng có số lượng thực nhận lớn hơn 0.");

            string ma = Functions.SinhMa("phieu_nhap_kho", "maphieunhap", "PN");
            PhieunhapDAL.LuuPhieuNhap(ma, madexuat, TT_DX_DADUYET, TT_DX_DANHAP, TT_NHAP_HOANTHANH,
                                      session.MaNhanVien, soMatHang, ct);
            return ma;
        }
        // ===================== QUẢN LÝ PHIẾU NHẬP =====================
        // Dòng đầu là "Tất cả" (giá trị rỗng). Cột: ma, ten
        public static DataTable LayNguonCombo()
        {
            DataTable dt = PhieunhapDAL.LayNguonNhap();
            DataRow r = dt.NewRow();
            r["ma"] = "";
            r["ten"] = "Tất cả";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // Dòng đầu là "Tất cả" (giá trị rỗng). Cột: manv, tennv
        public static DataTable LayNhanVienCombo()
        {
            DataTable dt = PhieunhapDAL.LayNhanVien();
            DataRow r = dt.NewRow();
            r["manv"] = "";
            r["tennv"] = "Tất cả";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // Mốc "từ ngày" mặc định để hiện tất cả phiếu nhập. Chưa có phiếu nào thì lấy hôm nay.
        public static DateTime LayNgayBatDauMacDinh()
        {
            object o = PhieunhapDAL.LayNgayNhapDauTien();
            if (o == null || o == DBNull.Value) return DateTime.Today;
            return Convert.ToDateTime(o).Date;
        }
        public static DataTable LayDanhSachPhieuNhap(string nguon, string manv, DateTime tu, DateTime den)
        {
            if (tu.Date > den.Date)
                throw new Exception("Từ ngày không được lớn hơn đến ngày.");
            return PhieunhapDAL.LayDanhSachPhieuNhap(nguon, manv, tu, den);
        }
        // Tổng tiền các phiếu đang hiển thị, không tính phiếu đã hủy
        public static decimal TinhTongTienDanhSach(DataTable dt)
        {
            decimal tong = 0;
            if (dt == null) return tong;
            foreach (DataRow r in dt.Rows)
                if (Convert.ToString(r["trangthai"]) != TT_NHAP_DAHUY)
                    tong += SoThuc(r["tongtien"]);
            return tong;
        }
        public static DataRow LayPhieuNhap(string maphieunhap)
        {
            if (string.IsNullOrWhiteSpace(maphieunhap))
                throw new Exception("Vui lòng chọn một phiếu nhập.");
            DataTable dt = PhieunhapDAL.LayPhieuNhap(maphieunhap);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy phiếu nhập " + maphieunhap + ".");
            return dt.Rows[0];
        }
        public static DataTable LayChiTietPhieuNhap(string maphieunhap)
        {
            return PhieunhapDAL.LayChiTietPhieuNhap(maphieunhap);
        }
        // ===================== HỦY PHIẾU NHẬP =====================
        // Kiểm tra trước khi hỏi lý do: đúng quyền, phiếu còn "Hoàn thành", hàng chưa bị bán
        public static void KiemTraDuocHuy(string maphieunhap)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được hủy phiếu nhập.");

            DataRow p = LayPhieuNhap(maphieunhap);
            if (Convert.ToString(p["trangthai"]) != TT_NHAP_HOANTHANH)
                throw new Exception("Chỉ hủy được phiếu nhập ở trạng thái \"" + TT_NHAP_HOANTHANH + "\".");

            // Luồng phụ: sau khi nhập phiếu này, mặt hàng đã được bán / xuất kho
            // (tồn hiện tại nhỏ hơn tồn ngay sau lần nhập) -> không cho hủy
            DataTable daBan = PhieunhapDAL.LayHangDaBan(maphieunhap, TT_XUAT_DAHUY);
            if (daBan.Rows.Count > 0)
            {
                List<string> ds = new List<string>();
                foreach (DataRow r in daBan.Rows)
                    ds.Add("- " + Convert.ToString(r["tenhang"]) + ": đã bán / xuất " + SoNguyen(r["soluongban"]) +
                           " sau khi nhập phiếu này");
                throw new Exception("Sản phẩm đã bán không thể hủy.\n\n" + string.Join("\n", ds));
            }
        }
        public static void HuyPhieuNhap(string maphieunhap, string lydo)
        {
            KiemTraDuocHuy(maphieunhap);

            lydo = (lydo ?? "").Trim();
            if (lydo == "")
                throw new Exception("Vui lòng nhập lý do hủy phiếu nhập.");
            if (lydo.Length > 255)
                throw new Exception("Lý do hủy tối đa 255 ký tự.");

            PhieunhapDAL.HuyPhieuNhap(maphieunhap, TT_NHAP_HOANTHANH, TT_NHAP_DAHUY,
                                      TT_DX_DANHAP, TT_DX_DADUYET, session.MaNhanVien, lydo);
        }
        // ===================== XUẤT EXCEL =====================
        public static void XuatExcelDanhSach(DataTable dt, string duongDan, string tieuDe)
        {
            if (dt == null || dt.Rows.Count == 0)
                throw new Exception("Không có dữ liệu để xuất.");

            string[] tieuDeCot = { "Mã phiếu nhập", "Ngày nhập", "Mã đề xuất", "Nguồn nhập", "Nhân viên lập",
                                   "Số mặt hàng", "Tổng tiền", "Trạng thái", "Nhân viên hủy", "Ngày hủy", "Lý do hủy" };
            string[] tenCot = { "maphieunhap", "ngaynhap", "madexuat", "tennguon", "tennv",
                                "tongmathang", "tongtien", "trangthai", "tennvhuy", "ngaycapnhat", "lydo" };

            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("PhieuNhap");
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
                        if (tenCot[c] == "ngaynhap" || tenCot[c] == "ngaycapnhat")
                        {
                            o.Value = Convert.ToDateTime(v);
                            o.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        }
                        else if (tenCot[c] == "tongtien")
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
                ws.Cell(dongTong, 6).Value = "Tổng (không tính phiếu hủy)";
                ws.Cell(dongTong, 6).Style.Font.SetBold();
                ws.Cell(dongTong, 7).Value = Convert.ToDouble(TinhTongTienDanhSach(dt));
                ws.Cell(dongTong, 7).Style.NumberFormat.Format = "#,##0";
                ws.Cell(dongTong, 7).Style.Font.SetBold();

                ws.Columns().AdjustToContents();
                wb.SaveAs(duongDan);
            }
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