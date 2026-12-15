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
    internal class PhieunhapBLL
    {
        public const string TT_NHAP_HOANTHANH = "Hoàn thành";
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