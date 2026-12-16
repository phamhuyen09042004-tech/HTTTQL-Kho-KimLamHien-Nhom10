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
    internal class KiemkeBLL
    {
        public const string TT_CHOXULY = "Chờ xử lý";
        public const string TT_HOANTAT = "Hoàn tất";
        // Phương án xử lý chênh lệch
        public const string PA_CHUACHON = "Chọn phương án";
        public const string PA_DIEUCHINH = "Điều chỉnh";
        public const string PA_BOQUA = "Bỏ qua";
        public const string PA_KHAC = "Lý do khác";
        public static string[] DanhSachPhuongAn()
        {
            return new[] { PA_CHUACHON, PA_DIEUCHINH, PA_BOQUA, PA_KHAC };
        }
        // ===================== QUẢN LÝ PHIẾU KIỂM KÊ =====================
        // Dòng đầu là "Tất cả" (giá trị rỗng). Cột: ma, ten
        public static DataTable LayTrangThaiCombo()
        {
            DataTable dt = KiemkeDAL.LayTrangThai();
            DataRow r = dt.NewRow();
            r["ma"] = "";
            r["ten"] = "Tất cả";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // Mốc "từ ngày" mặc định để hiện tất cả phiếu. Chưa có phiếu nào thì lấy hôm nay.
        public static DateTime LayNgayBatDauMacDinh()
        {
            object o = KiemkeDAL.LayNgayKiemKeDauTien();
            if (o == null || o == DBNull.Value) return DateTime.Today;
            return Convert.ToDateTime(o).Date;
        }
        public static DataTable LayDanhSach(string tukhoa, string trangthai, DateTime tu, DateTime den)
        {
            if (tu.Date > den.Date)
                throw new Exception("Từ ngày không được lớn hơn đến ngày.");
            return KiemkeDAL.LayDanhSach((tukhoa ?? "").Trim(), trangthai, tu, den, TT_HOANTAT);
        }
        public static DataRow LayPhieu(string maphieukiemke)
        {
            if (string.IsNullOrWhiteSpace(maphieukiemke))
                throw new Exception("Vui lòng chọn một phiếu kiểm kê.");
            DataTable dt = KiemkeDAL.LayPhieu(maphieukiemke);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy phiếu kiểm kê " + maphieukiemke + ".");
            return dt.Rows[0];
        }
        public static DataTable LayChiTiet(string maphieukiemke)
        {
            return KiemkeDAL.LayChiTiet(maphieukiemke);
        }
        // ===================== TẠO / NHẬP KẾT QUẢ KIỂM KÊ =====================
        public static void LayThongTinTaoPhieu(string makho, out string tenkho, out string maphieuDuKien,
                                               out string maYeuCau, out DataTable dsHang)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được thực hiện kiểm kê kho.");
            if (string.IsNullOrWhiteSpace(makho))
                throw new Exception("Không xác định được kho hàng cần kiểm kê!");

            DataTable dtCho = YeucaukiemkeBLL.LayPhieuChuaHoanTat(makho);
            if (!YeucaukiemkeBLL.DuocKiemKe(dtCho))
                throw new Exception("Kho này đang có phiếu kiểm kê chưa hoàn tất, vui lòng hoàn tất trước.\n\n" +
                                    YeucaukiemkeBLL.MoTaPhieuDangDo(dtCho));

            tenkho = KiemkeDAL.LayTenKho(makho);
            if (string.IsNullOrWhiteSpace(tenkho))
                tenkho = makho == YeucaukiemkeBLL.KHO_VANG ? "Kho vàng"
                       : (makho == YeucaukiemkeBLL.KHO_BAC ? "Kho bạc" : makho);

            DataRow yeuCau = YeucaukiemkeBLL.LayYeuCauCuaKho(dtCho);
            if (yeuCau != null)
            {
                maYeuCau = Convert.ToString(yeuCau["maphieukiemke"]);
                maphieuDuKien = maYeuCau;
            }
            else
            {
                maYeuCau = "";
                maphieuDuKien = KiemkeDAL.LaySinhMaPhieuTam();
            }

            dsHang = KiemkeDAL.LayHangHoaTheoKho(makho);
            dsHang.Columns.Add("soluongtt", typeof(int));
            dsHang.Columns.Add("chenhlech", typeof(int));
            foreach (DataRow r in dsHang.Rows)
            {
                int ht = SoNguyen(r["soluonght"]);
                r["soluonght"] = ht;
                r["soluongtt"] = ht;
                r["chenhlech"] = 0;
            }
        }

        public static void LayThongTinXemPhieu(string maphieukiemke, out DataRow phieu, out DataTable ct)
        {
            phieu = LayPhieu(maphieukiemke);
            ct = KiemkeDAL.LayChiTietDeXem(maphieukiemke);
        }

        public static string LuuKetQuaKiemKe(string maYeuCau, string makho, DataTable dsHang, out string trangThaiKetQua)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được lưu phiếu kiểm kê.");
            if (string.IsNullOrWhiteSpace(makho))
                throw new Exception("Không xác định được kho hàng cần kiểm kê!");
            if (dsHang == null || dsHang.Rows.Count == 0)
                throw new Exception("Kho này chưa có mặt hàng nào để kiểm kê.");

            bool coChenhLech = false;
            foreach (DataRow r in dsHang.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                string tenHang = Convert.ToString(r["tenhang"]);
                object valTt = r["soluongtt"];
                int sltt;
                if (valTt == null || valTt == DBNull.Value || !int.TryParse(Convert.ToString(valTt), out sltt) || sltt < 0)
                    throw new Exception("Số lượng thực tế của mặt hàng \"" + tenHang + "\" phải là số nguyên không âm!");

                int slht = SoNguyen(r["soluonght"]);
                int cl = sltt - slht;
                r["soluonght"] = slht;
                r["soluongtt"] = sltt;
                r["chenhlech"] = cl;
                if (cl != 0) coChenhLech = true;
            }

            trangThaiKetQua = coChenhLech ? TT_CHOXULY : TT_HOANTAT;
            return KiemkeDAL.LuuPhieuKiemKe(maYeuCau, makho, session.MaNhanVien, DateTime.Now,
                trangThaiKetQua, YeucaukiemkeBLL.TT_CHOKIEMKE, TT_HOANTAT, dsHang);
        }
        // Phiếu "Chờ xử lý" có dòng chênh lệch thì Quản lý kho được mở màn hình xử lý
        public static bool CanXuLy(string trangthai, int soDongLech)
        {
            return trangthai == TT_CHOXULY && soDongLech > 0;
        }
        // ===================== XỬ LÝ CHÊNH LỆCH =====================
        // Lấy phiếu và các dòng chênh lệch (thêm cột phuongan, nguyennhan để người dùng điền)
        public static void LayPhieuXuLy(string maphieukiemke, out DataRow phieu, out DataTable ct)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được xử lý chênh lệch kiểm kê.");

            phieu = LayPhieu(maphieukiemke);
            if (Convert.ToString(phieu["trangthai"]) != TT_CHOXULY)
                throw new Exception("Chỉ xử lý được phiếu kiểm kê ở trạng thái \"" + TT_CHOXULY + "\".");

            ct = KiemkeDAL.LayDongChenhLech(maphieukiemke);
            if (ct.Rows.Count == 0)
                throw new Exception("Phiếu kiểm kê " + maphieukiemke + " không có mặt hàng chênh lệch cần xử lý.");
            ct.Columns.Add("phuongan", typeof(string));
            ct.Columns.Add("nguyennhan", typeof(string));
            foreach (DataRow r in ct.Rows)
            {
                r["phuongan"] = "";
                r["nguyennhan"] = "";
            }
        }
        // Dòng đã có đủ phương án và nguyên nhân / ghi chú chưa
        public static bool DongDaDu(DataRow r)
        {
            string pa = Convert.ToString(r["phuongan"]);
            bool coPhuongAn = pa == PA_DIEUCHINH || pa == PA_BOQUA || pa == PA_KHAC;
            return coPhuongAn && Convert.ToString(r["nguyennhan"]).Trim() != "";
        }
        // Tồn kho hiện tại khác số lượng hệ thống lúc kiểm (đã có nhập / xuất / bán sau khi kiểm kê)
        public static bool TonDaThayDoi(DataRow r)
        {
            return SoNguyen(r["tonhientai"]) != SoNguyen(r["soluonght"]);
        }
        // Tồn sau khi điều chỉnh = tồn hiện tại + chênh lệch.
        // VD: lúc kiểm hệ thống 6, thực tế 5 (chênh -1); sau đó bán 1 -> tồn hiện tại 5 -> sau điều chỉnh 4.
        public static int TinhTonSauDieuChinh(DataRow r)
        {
            return SoNguyen(r["tonhientai"]) + SoNguyen(r["chenhlech"]);
        }
        public static string MoTaThayDoiTon(DataRow r)
        {
            int ht = SoNguyen(r["soluonght"]);
            int hienTai = SoNguyen(r["tonhientai"]);
            int thayDoi = hienTai - ht;
            return "- " + Convert.ToString(r["tenhang"]) + ": lúc kiểm kê hệ thống " + ht +
                   ", thực tế " + SoNguyen(r["soluongtt"]) +
                   "; tồn hiện tại " + hienTai + " (" + (thayDoi > 0 ? "+" : "") + thayDoi + " do nhập / xuất sau kiểm kê)" +
                   " -> sau điều chỉnh: " + TinhTonSauDieuChinh(r);
        }
        // Các dòng chọn "Điều chỉnh" mà tồn kho đã thay đổi từ lúc kiểm kê
        public static List<string> LayDongDieuChinhTonThayDoi(DataTable ct)
        {
            List<string> ds = new List<string>();
            foreach (DataRow r in ct.Rows)
                if (Convert.ToString(r["phuongan"]) == PA_DIEUCHINH && TonDaThayDoi(r))
                    ds.Add(MoTaThayDoiTon(r));
            return ds;
        }
        // Vị trí dòng đầu tiên chưa đủ thông tin, -1 nếu đã đủ
        public static int LayDongChuaDu(DataTable ct)
        {
            for (int i = 0; i < ct.Rows.Count; i++)
                if (!DongDaDu(ct.Rows[i])) return i;
            return -1;
        }
        public static void XacNhanXuLy(string maphieukiemke, DataTable ct)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaQuanLyKho())
                throw new Exception("Chỉ Quản lý kho được xử lý chênh lệch kiểm kê.");
            if (ct == null || ct.Rows.Count == 0)
                throw new Exception("Không có dòng chênh lệch nào để xử lý.");

            foreach (DataRow r in ct.Rows)
            {
                string ten = "\"" + Convert.ToString(r["tenhang"]) + "\"";
                string pa = Convert.ToString(r["phuongan"]);
                string nn = Convert.ToString(r["nguyennhan"]).Trim();
                r["nguyennhan"] = nn;
                if (pa != PA_DIEUCHINH && pa != PA_BOQUA && pa != PA_KHAC)
                    throw new Exception("Vui lòng chọn phương án xử lý cho " + ten + ".");
                if (nn == "")
                    throw new Exception(pa == PA_KHAC
                        ? "Vui lòng nhập ghi chú cho " + ten + " (phương án \"" + PA_KHAC + "\")."
                        : "Vui lòng nhập nguyên nhân chênh lệch cho " + ten + ".");
                if (nn.Length > 255)
                    throw new Exception("Nguyên nhân / ghi chú của " + ten + " tối đa 255 ký tự.");
            }

            KiemkeDAL.LuuXuLy(maphieukiemke, TT_CHOXULY, TT_HOANTAT, PA_DIEUCHINH, session.MaNhanVien, ct);
        }
        // ===================== XUẤT EXCEL =====================
        public static void XuatExcelDanhSach(DataTable dt, string duongDan, string tieuDe)
        {
            if (dt == null || dt.Rows.Count == 0)
                throw new Exception("Không có dữ liệu để xuất.");

            string[] tieuDeCot = { "Mã phiếu kiểm kê", "Ngày kiểm kê", "Kho", "Mã NV", "Người thực hiện",
                                   "Số mặt hàng", "Số dòng chênh lệch", "Trạng thái" };
            string[] tenCot = { "maphieukiemke", "ngaykiemke", "tenkho", "manv", "tennv",
                                "somathang", "sodonglech", "trangthai" };

            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("PhieuKiemKe");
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
                        if (tenCot[c] == "ngaykiemke")
                        {
                            o.Value = Convert.ToDateTime(v);
                            o.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        }
                        else if (tenCot[c] == "somathang" || tenCot[c] == "sodonglech")
                            o.Value = Convert.ToInt32(v);
                        else
                            o.Value = Convert.ToString(v);
                    }
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(duongDan);
            }
        }
        // ===================== TIỆN ÍCH =====================
        private static int SoNguyen(object o)
        {
            return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
        }
    }
}