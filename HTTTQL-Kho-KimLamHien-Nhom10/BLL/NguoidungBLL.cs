using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    internal class NguoidungBLL
    {
        public const string TT_HOATDONG = "Hoạt động";
        public const string TT_DAKHOA = "Đã khóa";
        public static bool ChoPhepTruyCap()
        {
            return session.LaGiamDoc();
        }
        public static DataTable LayDanhSach(string ten, string chucvu)
        {
            return NguoidungDAL.LayDanhSach((ten ?? "").Trim(), chucvu);
        }
        // Combo chức vụ, dòng đầu là "-- Chọn chức vụ --" (giá trị rỗng)
        public static DataTable LayChucVuCombo()
        {
            DataTable dt = NguoidungDAL.LayChucVu();
            DataRow r = dt.NewRow();
            r["chucvu"] = "";
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
        // Khóa nếu đang hoạt động, mở khóa nếu đang bị khóa. Trả về thông báo kết quả.
        public static string KhoaMo(string manv)
        {
            DataRow nv = LayNhanVienHopLe(manv);

            if (manv == session.MaNhanVien)
                throw new Exception("Không thể khóa chính tài khoản đang đăng nhập.");

            string hienTai = Convert.ToString(nv["trangthai"]);
            if (hienTai == TT_DAKHOA)
            {
                NguoidungDAL.DoiTrangThai(manv, TT_HOATDONG);
                return "Đã mở khóa tài khoản " + manv + ".";
            }
            NguoidungDAL.DoiTrangThai(manv, TT_DAKHOA);
            return "Đã khóa tài khoản " + manv + ".";
        }
        // Tạo mật khẩu tạm, lưu bản băm, bắt đổi mật khẩu ở lần đăng nhập sau. Trả về mật khẩu tạm.
        public static string DatLaiMatKhau(string manv)
        {
            DataRow nv = LayNhanVienHopLe(manv);

            string matkhauTam = Functions.TaoMatKhauNgauNhien();
            string hash = BCrypt.Net.BCrypt.HashPassword(matkhauTam, workFactor: 12);
            Functions.CapNhatMatKhau(Convert.ToString(nv["tendangnhap"]), hash, true);
            return matkhauTam;
        }
        private static DataRow LayNhanVienHopLe(string manv)
        {
            if (string.IsNullOrWhiteSpace(manv))
                throw new Exception("Vui lòng chọn một nhân viên.");

            DataTable dt = NguoidungDAL.LayMotNhanVien(manv);
            if (dt.Rows.Count == 0)
                throw new Exception("Không tìm thấy nhân viên " + manv + ".");
            return dt.Rows[0];
        }
        // Đăng nhập. Sai thì ném Exception. Trả về true nếu phải đổi mật khẩu (lanDNdau = 1).
        public static bool DangNhap(string tendn, string matkhau)
        {
            tendn = (tendn ?? "").Trim();
            if (tendn == "") throw new Exception("Vui lòng nhập tên đăng nhập.");
            if (string.IsNullOrEmpty(matkhau)) throw new Exception("Vui lòng nhập mật khẩu.");

            const string SAI = "Tên đăng nhập hoặc mật khẩu không đúng.";

            DataTable dt = NguoidungDAL.LayTheoTenDangNhap(tendn);
            if (dt.Rows.Count == 0) throw new Exception(SAI);
            DataRow r = dt.Rows[0];

            bool dung;
            try { dung = BCrypt.Net.BCrypt.Verify(matkhau, Convert.ToString(r["matkhau"])); }
            catch { dung = false; }   // mật khẩu trong DB không phải bản băm hợp lệ
            if (!dung) throw new Exception(SAI);

            if (Convert.ToString(r["trangthai"]) == TT_DAKHOA)
                throw new Exception("Tài khoản đã bị khóa. Vui lòng liên hệ Giám đốc.");

            session.Dangnhap(Convert.ToString(r["manv"]), Convert.ToString(r["tennv"]),
                             Convert.ToString(r["tendangnhap"]), Convert.ToString(r["chucvu"]));
            return Convert.ToInt32(r["landndau"]) == 1;
        }

        // 5 tiêu chí: [0] có số, [1] đủ 6 ký tự, [2] có chữ in hoa, [3] có ký tự đặc biệt, [4] trùng khớp
        public static bool[] KiemTraTieuChi(string moi, string nhapLai)
        {
            moi = moi ?? "";
            bool[] kq = new bool[5];
            kq[1] = moi.Length >= 6;
            for (int i = 0; i < moi.Length; i++)
            {
                char c = moi[i];
                if (char.IsDigit(c)) kq[0] = true;
                if (char.IsUpper(c)) kq[2] = true;
                if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)) kq[3] = true;
            }
            kq[4] = moi != "" && moi == (nhapLai ?? "");
            return kq;
        }
        public static void DoiMatKhau(string tendn, string cu, string moi, string nhapLai)
        {
            if (string.IsNullOrEmpty(cu)) throw new Exception("Vui lòng nhập mật khẩu cũ.");

            bool[] tc = KiemTraTieuChi(moi, nhapLai);
            for (int i = 0; i < tc.Length; i++)
                if (!tc[i]) throw new Exception("Mật khẩu mới chưa đạt đủ các yêu cầu bên dưới.");

            DataTable dt = NguoidungDAL.LayTheoTenDangNhap(tendn);
            if (dt.Rows.Count == 0) throw new Exception("Không tìm thấy tài khoản.");

            bool dung;
            try { dung = BCrypt.Net.BCrypt.Verify(cu, Convert.ToString(dt.Rows[0]["matkhau"])); }
            catch { dung = false; }
            if (!dung) throw new Exception("Mật khẩu cũ không đúng.");

            if (moi == cu) throw new Exception("Mật khẩu mới phải khác mật khẩu cũ.");

            string hash = BCrypt.Net.BCrypt.HashPassword(moi, workFactor: 12);
            NguoidungDAL.CapNhatMatKhau(tendn, hash, false);
        }
        public static string SinhMaMoi()
        {
            return NguoidungDAL.SinhMaMoi();
        }

        public static DataTable LayChiTiet(string ma)
        {
            return NguoidungDAL.LayTheoMa(ma);
        }

        public static string TaoMatKhauTam()
        {
            return Functions.TaoMatKhauNgauNhien();
        }

        // Kiểm tra dữ liệu nhập chung cho Thêm và Sửa. Sai thì ném Exception.
        private static string KiemTraDuLieu(string tennv, string chucvu, string sdt, string diachi, string email)
        {
            if (string.IsNullOrWhiteSpace(tennv)) throw new Exception("Họ tên không được để trống.");
            if (string.IsNullOrWhiteSpace(chucvu)) throw new Exception("Vui lòng chọn chức vụ.");

            string soDT = Regex.Replace(sdt ?? "", @"\D", "");   // chỉ giữ chữ số
            if (!Regex.IsMatch(soDT, @"^0\d{9}$"))
                throw new Exception("Số điện thoại phải đủ 10 chữ số và bắt đầu bằng 0.");

            if (string.IsNullOrWhiteSpace(diachi)) throw new Exception("Địa chỉ không được để trống.");
            if (string.IsNullOrWhiteSpace(email)) throw new Exception("Email không được để trống.");
            if (!Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new Exception("Email không đúng định dạng.");

            return soDT;
        }

        public static void ThemNhanVien(string manv, string tennv, string chucvu, string sdt,
                                        string diachi, string email, string tendn, string matkhautam)
        {
            string soDT = KiemTraDuLieu(tennv, chucvu, sdt, diachi, email);

            tendn = (tendn ?? "").Trim();
            if (tendn == "") throw new Exception("Tên đăng nhập không được để trống.");
            if (!Regex.IsMatch(tendn, @"^[A-Za-z0-9_.]+$"))
                throw new Exception("Tên đăng nhập chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới.");
            if (NguoidungDAL.DemTenDangNhap(tendn) > 0)
                throw new Exception("Tên đăng nhập này đã tồn tại.");

            string hash = BCrypt.Net.BCrypt.HashPassword(matkhautam, workFactor: 12);
            NguoidungDAL.ThemNhanVien(manv, tennv.Trim(), chucvu, soDT, diachi.Trim(), email.Trim(), tendn, hash);
        }

        public static void CapNhatThongTin(string manv, string tennv, string chucvu,
                                           string sdt, string diachi, string email)
        {
            string soDT = KiemTraDuLieu(tennv, chucvu, sdt, diachi, email);
            NguoidungDAL.CapNhatThongTin(manv, tennv.Trim(), chucvu, soDT, diachi.Trim(), email.Trim());
        }
    }
}
