using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Globalization;
using ClosedXML.Excel;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    // Lỗi riêng cho luồng phụ "tồn kho không đủ" để form biết mà mời sửa hóa đơn tạm
    internal class TonKhoKhongDuException : Exception
    {
        public TonKhoKhongDuException(string thongBao) : base(thongBao) { }
    }
    internal class HoadonBLL
    {
        public const string TT_HD_CHOXACNHAN = "Chờ xác nhận";
        public const string TT_HD_HOANTHANH = "Hoàn thành";
        public const string TT_HD_DAHUY = "Đã hủy";
        private const string TT_XUAT_HOANTHANH = "Hoàn thành";
        private const string TT_HH_KINHDOANH = "Đang kinh doanh";
        private const string TT_NHAP_HOANTHANH = "Hoàn thành";
        // ===================== HÀNG HÓA - GIÁ =====================
        public static DataTable LayHangHoa(string maloai, string tukhoa)
        {
            return HoadonDAL.LayHangHoa(maloai, (tukhoa ?? "").Trim(), TT_HH_KINHDOANH, TT_NHAP_HOANTHANH);
        }
        // Luồng phụ 6: hàng vừa thêm thuộc loại chưa có giá hôm nay thì trả về câu cảnh báo. Rỗng = giá hôm nay.
        public static string CanhBaoGiaKhiThem(DataRow hang)
        {
            if (!LaGiaCu(hang["ngaythaydoi"])) return "";
            return "\"" + Convert.ToString(hang["tenhang"]) + "\" thuộc loại \"" + Convert.ToString(hang["tenloai"]) +
                   "\" chưa cập nhật giá hôm nay.\n\n" +
                   "Đang dùng giá gần nhất: " + SoThuc(hang["giaban"]).ToString("N0") + " đ\n" +
                   "Cập nhật lúc: " + Convert.ToDateTime(hang["ngaythaydoi"]).ToString("dd/MM/yyyy HH:mm");
        }
        // Khi mở hóa đơn tạm để sửa: liệt kê các loại hàng trong hóa đơn chưa có giá hôm nay. Rỗng = không có.
        public static string CanhBaoGiaHoaDon(DataTable gio)
        {
            List<string> daXet = new List<string>();
            List<string> canhBao = new List<string>();
            foreach (DataRow r in gio.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                string maloai = Convert.ToString(r["maloai"]);
                if (daXet.Contains(maloai)) continue;
                daXet.Add(maloai);

                if (LaGiaCu(r["ngaygia"]))
                    canhBao.Add("- " + MoTaGiaCu(Convert.ToString(r["tenloai"]), r["ngaygia"]));
            }
            if (canhBao.Count == 0) return "";
            return "Các loại hàng sau chưa cập nhật giá hôm nay, đang dùng giá gần nhất:\n\n" +
                   string.Join("\n", canhBao);
        }
        // Giá không phải của hôm nay (hoặc không rõ thời điểm)
        public static bool LaGiaCu(object ngayGia)
        {
            return ngayGia == null || ngayGia == DBNull.Value || Convert.ToDateTime(ngayGia).Date != DateTime.Today;
        }
        private static string MoTaGiaCu(string tenloai, object ngayGia)
        {
            if (ngayGia == null || ngayGia == DBNull.Value)
                return tenloai + " (giá cũ)";
            return tenloai + " (giá lúc " + Convert.ToDateTime(ngayGia).ToString("dd/MM/yyyy HH:mm") + ")";
        }
        // ===================== KHÁCH HÀNG =====================
        // Không tìm thấy thì trả về null
        public static DataRow TimKhachHangTheoSDT(string sdt)
        {
            sdt = (sdt ?? "").Trim();
            if (sdt.Length != 10 || !sdt.All(char.IsDigit))
                throw new Exception("Vui lòng nhập đủ 10 số điện thoại.");

            DataTable dt = HoadonDAL.LayKhachHangTheoSDT(sdt);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }
        public static DataRow LayKhachHang(string makh)
        {
            DataTable dt = HoadonDAL.LayKhachHangTheoMa(makh);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy khách hàng " + makh + ".");
            return dt.Rows[0];
        }
        // ===================== GIỎ HÀNG (chi tiết hóa đơn trên form) =====================
        public static DataTable TaoBangGio()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("mahang", typeof(string));
            dt.Columns.Add("tenhang", typeof(string));
            dt.Columns.Add("maloai", typeof(string));
            dt.Columns.Add("tenloai", typeof(string));
            dt.Columns.Add("ngaygia", typeof(DateTime));
            dt.Columns.Add("soluongton", typeof(int));
            dt.Columns.Add("soluong", typeof(int));
            dt.Columns.Add("tl_vang_bac", typeof(decimal));
            dt.Columns.Add("tl_da", typeof(decimal));
            dt.Columns.Add("tl_sp", typeof(decimal));
            dt.Columns.Add("tiencong", typeof(decimal));
            dt.Columns.Add("giaban", typeof(decimal));
            dt.Columns.Add("thanhtien", typeof(decimal));
            return dt;
        }
        // hang: một dòng của LayHangHoa. Đã có trong giỏ thì tăng số lượng thêm 1.
        // Trả về true nếu là dòng mới thêm, false nếu chỉ tăng số lượng.
        public static bool ThemVaoGio(DataTable gio, DataRow hang)
        {
            string mahang = Convert.ToString(hang["mahang"]);
            string tenhang = Convert.ToString(hang["tenhang"]);
            int ton = SoNguyen(hang["soluongton"]);

            if (hang["giaban"] == DBNull.Value)
                throw new Exception("Loại hàng của \"" + tenhang + "\" chưa có giá bán. Vui lòng cập nhật giá trước.");

            DataRow daCo = TimTrongGio(gio, mahang);
            if (daCo != null)
            {
                int slMoi = SoNguyen(daCo["soluong"]) + 1;
                if (slMoi > ton)
                    throw new Exception("\"" + tenhang + "\" chỉ còn " + ton + " trong kho.");
                daCo["soluong"] = slMoi;
                TinhDong(daCo);
                return false;
            }

            if (ton <= 0)
                throw new Exception("\"" + tenhang + "\" đã hết hàng.");

            DataRow r = gio.NewRow();
            r["mahang"] = mahang;
            r["tenhang"] = tenhang;
            r["maloai"] = hang["maloai"];
            r["tenloai"] = hang["tenloai"];
            r["ngaygia"] = hang["ngaythaydoi"];
            r["soluongton"] = ton;
            r["soluong"] = 1;
            r["tl_vang_bac"] = hang["tl_vang_bac"];
            r["tl_da"] = hang["tl_da"];
            r["tiencong"] = hang["tiencong"];
            r["giaban"] = hang["giaban"];
            TinhDong(r);
            gio.Rows.Add(r);
            return true;
        }
        private static DataRow TimTrongGio(DataTable gio, string mahang)
        {
            foreach (DataRow r in gio.Rows)
            {
                if (r.RowState != DataRowState.Deleted && Convert.ToString(r["mahang"]) == mahang)
                    return r;
            }
            return null;
        }
        // TL SP = TL vàng/bạc + TL đá. Thành tiền = (Giá bán * TL SP + Tiền công) * Số lượng
        public static void TinhDong(DataRow r)
        {
            decimal tlsp = SoThuc(r["tl_vang_bac"]) + SoThuc(r["tl_da"]);
            r["tl_sp"] = tlsp;
            r["thanhtien"] = Math.Round((SoThuc(r["giaban"]) * tlsp + SoThuc(r["tiencong"])) * SoNguyen(r["soluong"]), 0);
        }
        public static decimal TinhTamTinh(DataTable gio)
        {
            decimal tong = 0;
            foreach (DataRow r in gio.Rows)
            {
                if (r.RowState != DataRowState.Deleted)
                    tong += SoThuc(r["thanhtien"]);
            }
            return tong;
        }
        // Giảm giá nhập theo %. Rỗng = 0. Sai thì ném Exception.
        public static decimal DocGiamGia(string text)
        {
            text = (text ?? "").Trim().Replace(',', '.');
            if (text == "") return 0;

            decimal gg;
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out gg) || gg < 0 || gg > 100)
                throw new Exception("Giảm giá phải là số từ 0 đến 100 (%).");
            return gg;
        }
        // Tổng tiền = Tổng các thành tiền * (1 - giảm giá)
        public static decimal TinhTongTien(decimal tamTinh, decimal giamGia)
        {
            return Math.Round(tamTinh * (1 - giamGia / 100), 0);
        }
        // ===================== HÓA ĐƠN =====================
        public static string SinhMaHoaDon()
        {
            return Functions.SinhMa("hoa_don", "mahd", "HD");
        }
        // maHDSua rỗng = tạo mới. Kiểm tra dữ liệu rồi lưu ở trạng thái "Chờ xác nhận" (không trừ tồn kho).
        // Trả về mã hóa đơn đã lưu.
        public static string LuuTam(string maHDSua, string makh, string ptthanhtoan, string giamGiaText, DataTable gio)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (string.IsNullOrEmpty(makh))
                throw new Exception("Vui lòng tìm hoặc thêm mới khách hàng.");
            if (string.IsNullOrEmpty(ptthanhtoan))
                throw new Exception("Vui lòng chọn phương thức thanh toán.");

            decimal giamGia = DocGiamGia(giamGiaText);

            int soDong = 0;
            foreach (DataRow r in gio.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                soDong++;
                KiemTraDong(r);
                TinhDong(r);
            }
            if (soDong == 0)
                throw new Exception("Hóa đơn chưa có mặt hàng nào.");

            decimal tongTien = TinhTongTien(TinhTamTinh(gio), giamGia);

            bool laMoi = string.IsNullOrEmpty(maHDSua);
            string mahd = laMoi ? SinhMaHoaDon() : maHDSua;
            HoadonDAL.LuuHoaDon(laMoi, mahd, DateTime.Now, tongTien, TT_HD_CHOXACNHAN,
                                ptthanhtoan, session.MaNhanVien, makh, gio);
            return mahd;
        }
        private static void KiemTraDong(DataRow r)
        {
            string ten = "\"" + Convert.ToString(r["tenhang"]) + "\"";
            int sl = SoNguyen(r["soluong"]);
            int ton = SoNguyen(r["soluongton"]);

            if (sl <= 0)
                throw new Exception("Số lượng của " + ten + " phải lớn hơn 0.");
            if (sl > ton)
                throw new Exception(ten + " chỉ còn " + ton + " trong kho.");
            if (SoThuc(r["tl_vang_bac"]) <= 0)
                throw new Exception("Trọng lượng vàng/bạc của " + ten + " phải lớn hơn 0.");
            if (SoThuc(r["tl_da"]) < 0)
                throw new Exception("Trọng lượng đá của " + ten + " không được âm.");
            if (SoThuc(r["tiencong"]) < 0)
                throw new Exception("Tiền công của " + ten + " không được âm.");
            if (SoThuc(r["giaban"]) <= 0)
                throw new Exception(ten + " chưa có giá bán.");
        }
        // Mở lại hóa đơn tạm để sửa. Tiền công và % giảm giá không lưu riêng nên tính ngược từ thành tiền, tổng tiền
        // theo giá cũ, sau đó mọi dòng được cập nhật sang giá bán hiện tại.
        public static void LayHoaDonTam(string mahd, out DataRow hoaDon, out DataTable gio, out decimal giamGia)
        {
            DataTable dt = HoadonDAL.LayHoaDon(mahd);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy hóa đơn " + mahd + ".");

            hoaDon = dt.Rows[0];
            if (Convert.ToString(hoaDon["trangthai"]) != TT_HD_CHOXACNHAN)
                throw new Exception("Chỉ sửa được hóa đơn đang ở trạng thái \"" + TT_HD_CHOXACNHAN + "\".");

            DataTable ct = HoadonDAL.LayChiTietHoaDon(mahd);
            gio = TaoBangGio();
            decimal tamTinhCu = 0;
            foreach (DataRow c in ct.Rows)
            {
                tamTinhCu += SoThuc(c["thanhtien"]);
                int sl = SoNguyen(c["soluong"]);
                decimal tienCong = sl > 0
                    ? SoThuc(c["thanhtien"]) / sl - SoThuc(c["giaban"]) * SoThuc(c["tl_sp"])
                    : 0;

                DataRow r = gio.NewRow();
                r["mahang"] = c["mahang"];
                r["tenhang"] = c["tenhang"];
                r["maloai"] = c["maloai"];
                r["tenloai"] = c["tenloai"];
                r["soluongton"] = c["soluongton"];
                r["soluong"] = sl;
                r["tl_vang_bac"] = c["tl_vang_bac"];
                r["tl_da"] = c["tl_da"];
                r["tl_sp"] = c["tl_sp"];
                r["tiencong"] = Math.Max(0, Math.Round(tienCong, 0));
                // Cập nhật theo giá hiện tại; loại hàng không còn bản ghi giá nào thì giữ giá cũ
                if (c["giahientai"] != DBNull.Value)
                {
                    r["giaban"] = c["giahientai"];
                    r["ngaygia"] = c["ngaygia"];
                }
                else
                {
                    r["giaban"] = c["giaban"];   // ngaygia để trống = giá cũ, sẽ bị cảnh báo
                }
                TinhDong(r);
                gio.Rows.Add(r);
            }

            decimal tongTien = SoThuc(hoaDon["tongtien"]);
            giamGia = tamTinhCu > 0 ? Math.Round((1 - tongTien / tamTinhCu) * 100, 2) : 0;
            if (giamGia < 0) giamGia = 0;
        }
        // ===================== QUẢN LÝ HÓA ĐƠN =====================
        // Combo trạng thái, dòng đầu "Tất cả" (giá trị rỗng). Cột: Text, Value
        public static DataTable LayTrangThaiCombo()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Text");
            dt.Columns.Add("Value");
            dt.Rows.Add("Tất cả", "");
            dt.Rows.Add(TT_HD_CHOXACNHAN, TT_HD_CHOXACNHAN);
            dt.Rows.Add(TT_HD_HOANTHANH, TT_HD_HOANTHANH);
            dt.Rows.Add(TT_HD_DAHUY, TT_HD_DAHUY);
            return dt;
        }
        public static DataTable LayDanhSachHoaDon(string trangthai, DateTime tu, DateTime den, string tukhoa)
        {
            if (tu.Date > den.Date)
                throw new Exception("Từ ngày không được lớn hơn đến ngày.");
            return HoadonDAL.LayDanhSachHoaDon(trangthai, tu, den, (tukhoa ?? "").Trim());
        }
        public static decimal TinhTongTienDanhSach(DataTable dt)
        {
            decimal tong = 0;
            foreach (DataRow r in dt.Rows)
                tong += SoThuc(r["tongtien"]);
            return tong;
        }
        public static DataRow LayThongTinHoaDon(string mahd)
        {
            if (string.IsNullOrWhiteSpace(mahd))
                throw new Exception("Vui lòng chọn một hóa đơn.");
            DataTable dt = HoadonDAL.LayHoaDon(mahd);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy hóa đơn " + mahd + ".");
            return dt.Rows[0];
        }
        public static DataTable LayChiTietHoaDon(string mahd)
        {
            return HoadonDAL.LayChiTietHoaDon(mahd);
        }
        // Luồng phụ 2 (ca Lưu tạm): hủy hóa đơn tạm -> trạng thái "Đã hủy", bắt buộc nhập lý do.
        // Chỉ hủy được hóa đơn "Chờ xác nhận". Hóa đơn hủy vẫn giữ lại để tra cứu.
        public static void HuyHoaDonTam(string mahd, string lydohuy)
        {
            DataRow hd = LayThongTinHoaDon(mahd);
            if (Convert.ToString(hd["trangthai"]) != TT_HD_CHOXACNHAN)
                throw new Exception("Chỉ hủy được hóa đơn đang ở trạng thái \"" + TT_HD_CHOXACNHAN + "\".");
            if (string.IsNullOrWhiteSpace(lydohuy))
                throw new Exception("Vui lòng nhập lý do hủy đơn.");
            if (lydohuy.Trim().Length > 255)
                throw new Exception("Lý do hủy tối đa 255 ký tự.");
            HoadonDAL.HuyHoaDon(mahd, lydohuy, TT_HD_CHOXACNHAN, TT_HD_DAHUY);
        }
        // Xác nhận hoàn tất: kiểm tra tồn, chuyển "Hoàn thành", tạo phiếu xuất (mỗi kho một phiếu), trừ tồn.
        // Trả về danh sách mã phiếu xuất đã tạo. Thiếu hàng thì ném TonKhoKhongDuException, không thay đổi gì.
        public static List<string> XacNhanHoaDon(string mahd)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");

            DataRow hd = LayThongTinHoaDon(mahd);
            if (Convert.ToString(hd["trangthai"]) != TT_HD_CHOXACNHAN)
                throw new Exception("Chỉ xác nhận được hóa đơn đang ở trạng thái \"" + TT_HD_CHOXACNHAN + "\".");

            DataTable ct = HoadonDAL.LayChiTietXuatKho(mahd, TT_NHAP_HOANTHANH);
            if (ct.Rows.Count == 0)
                throw new Exception("Hóa đơn " + mahd + " không có mặt hàng nào.");

            // Luồng phụ 1: so với tồn thực tế tại thời điểm xuất kho
            List<string> thieu = new List<string>();
            foreach (DataRow r in ct.Rows)
            {
                int can = SoNguyen(r["soluong"]);
                int ton = SoNguyen(r["soluongton"]);
                if (can > ton)
                    thieu.Add("- " + Convert.ToString(r["tenhang"]) + ": cần " + can + ", tồn kho còn " + ton);
            }
            if (thieu.Count > 0)
                throw new TonKhoKhongDuException("Tồn kho không đủ để xuất:\n\n" + string.Join("\n", thieu) +
                                                 "\n\nVui lòng báo khách hàng và điều chỉnh lại hóa đơn tạm.");

            // Mỗi kho (vàng / bạc) một phiếu xuất, mã nối tiếp nhau
            List<string> dsKho = new List<string>();
            foreach (DataRow r in ct.Rows)
            {
                string makho = Convert.ToString(r["makho"]);
                if (!dsKho.Contains(makho)) dsKho.Add(makho);
            }
            string maDau = Functions.SinhMa("phieu_xuat_kho", "maphieuxuat", "PX");
            int soDau = int.Parse(maDau.Substring(2));
            Dictionary<string, string> maPhieuTheoKho = new Dictionary<string, string>();
            List<string> dsMaPhieu = new List<string>();
            for (int i = 0; i < dsKho.Count; i++)
            {
                string ma = "PX" + (soDau + i).ToString("000");
                maPhieuTheoKho.Add(dsKho[i], ma);
                dsMaPhieu.Add(ma);
            }

            HoadonDAL.XacNhanVaXuatKho(mahd, TT_HD_CHOXACNHAN, TT_HD_HOANTHANH, TT_XUAT_HOANTHANH,
                                       ct, maPhieuTheoKho);
            return dsMaPhieu;
        }
        // Xuất danh sách hóa đơn đang hiển thị ra Excel (ClosedXML)
        public static void XuatExcelDanhSach(DataTable dt, string duongDan, string tieuDe)
        {
            if (dt == null || dt.Rows.Count == 0)
                throw new Exception("Không có dữ liệu để xuất.");

            string[] tieuDeCot = { "Mã hóa đơn", "Khách hàng", "Số điện thoại", "Ngày lập",
                                   "Nhân viên", "PT thanh toán", "Tổng tiền", "Trạng thái" };
            string[] tenCot = { "mahd", "tenkh", "sdt", "ngaylap", "tennv", "ptthanhtoan", "tongtien", "trangthai" };

            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("HoaDon");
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
                        if (tenCot[c] == "ngaylap")
                        {
                            o.Value = Convert.ToDateTime(v);
                            o.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        }
                        else if (tenCot[c] == "tongtien")
                        {
                            o.Value = Convert.ToDouble(v);
                            o.Style.NumberFormat.Format = "#,##0";
                        }
                        else
                            o.Value = Convert.ToString(v);
                    }
                }

                int dongTong = dt.Rows.Count + 4;
                ws.Cell(dongTong, 6).Value = "Tổng cộng";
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