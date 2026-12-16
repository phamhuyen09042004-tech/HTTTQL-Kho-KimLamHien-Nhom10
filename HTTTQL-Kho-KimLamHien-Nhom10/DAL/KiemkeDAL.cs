using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.DAL
{
    internal class KiemkeDAL
    {
        // ===================== QUẢN LÝ PHIẾU KIỂM KÊ =====================
        // Các trạng thái đang có trong CSDL. Cột: ma, ten
        public static DataTable LayTrangThai()
        {
            return Functions.GetDataToTableParam(
                "SELECT DISTINCT trangthai AS ma, trangthai AS ten FROM phieu_kiem_ke_kho ORDER BY trangthai");
        }
        // Ngày kiểm kê của phiếu cũ nhất (NULL nếu chưa có phiếu nào)
        public static object LayNgayKiemKeDauTien()
        {
            return Functions.ExecuteScalarParam("SELECT MIN(ngaykiemke) FROM phieu_kiem_ke_kho");
        }
        // Số mặt hàng đã kiểm và số dòng có chênh lệch của từng phiếu
        private const string SQL_PHIEU =
            "SELECT p.maphieukiemke, p.ngaykiemke, p.makho, k.tenkho, p.manv, nv.tennv, " +
            "ISNULL(c.somathang, 0) AS somathang, ISNULL(c.sodonglech, 0) AS sodonglech, p.trangthai " +
            "FROM phieu_kiem_ke_kho p " +
            "LEFT JOIN kho k ON p.makho = k.makho " +
            "LEFT JOIN nhan_vien nv ON p.manv = nv.manv " +
            "OUTER APPLY (SELECT COUNT(*) AS somathang, " +
            "                    SUM(CASE WHEN x.chenhlech <> 0 THEN 1 ELSE 0 END) AS sodonglech " +
            "             FROM ct_phieu_kiem_ke x WHERE x.maphieukiemke = p.maphieukiemke) c ";
        // tukhoa: mã phiếu / mã hoặc tên người thực hiện. trangthai rỗng = tất cả.
        // Phiếu chưa hoàn tất lên đầu, sau đó mới nhất trước.
        public static DataTable LayDanhSach(string tukhoa, string trangthai, DateTime tu, DateTime den, string ttHoanTat)
        {
            string sql = SQL_PHIEU +
                         "WHERE (@tk = '' OR p.maphieukiemke LIKE @like OR p.manv LIKE @like OR nv.tennv LIKE @like) " +
                         "AND (@tt = '' OR p.trangthai = @tt) " +
                         "AND CAST(p.ngaykiemke AS date) BETWEEN @tu AND @den " +
                         "ORDER BY CASE WHEN p.trangthai <> @ht THEN 0 ELSE 1 END, p.ngaykiemke DESC, p.maphieukiemke DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@tk", tukhoa ?? ""),
                new SqlParameter("@like", "%" + (tukhoa ?? "") + "%"),
                new SqlParameter("@tt", trangthai ?? ""),
                new SqlParameter("@tu", SqlDbType.Date) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.Date) { Value = den.Date },
                new SqlParameter("@ht", ttHoanTat));
        }
        public static DataTable LayPhieu(string maphieukiemke)
        {
            return Functions.GetDataToTableParam(SQL_PHIEU + "WHERE p.maphieukiemke = @ma",
                new SqlParameter("@ma", maphieukiemke));
        }
        // Chi tiết phiếu kèm kết quả xử lý (nếu đã xử lý)
        public static DataTable LayChiTiet(string maphieukiemke)
        {
            string sql = "SELECT c.mahang, h.tenhang, c.soluonght, c.soluongtt, c.chenhlech, " +
                         "ls.nguyennhan, ls.cachxuly " +
                         "FROM ct_phieu_kiem_ke c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "LEFT JOIN lich_su_dieu_chinh_kiem_ke ls " +
                         "       ON ls.maphieukiemke = c.maphieukiemke AND ls.mahang = c.mahang " +
                         "WHERE c.maphieukiemke = @ma " +
                         "ORDER BY CASE WHEN c.chenhlech <> 0 THEN 0 ELSE 1 END, h.tenhang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieukiemke));
        }
        // Chỉ các dòng có chênh lệch khác 0
        public static DataTable LayDongChenhLech(string maphieukiemke)
        {
            string sql = "SELECT c.mahang, h.tenhang, c.soluonght, c.soluongtt, c.chenhlech, h.soluongton AS tonhientai " +
             "FROM ct_phieu_kiem_ke c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "WHERE c.maphieukiemke = @ma AND c.chenhlech <> 0 " +
                         "ORDER BY h.tenhang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieukiemke));
        }

        // ===================== TẠO / NHẬP KẾT QUẢ KIỂM KÊ =====================
        public static string LayTenKho(string makho)
        {
            object o = Functions.ExecuteScalarParam(
                "SELECT tenkho FROM kho WHERE makho = @makho",
                new SqlParameter("@makho", makho));
            return o == null || o == DBNull.Value ? "" : Convert.ToString(o);
        }

        // Sinh mã PKK dự kiến để hiển thị khi chưa lưu
        public static string LaySinhMaPhieuTam()
        {
            return Functions.SinhMa("phieu_kiem_ke_kho", "maphieukiemke", "PKK");
        }

        // Danh sách hàng hóa đang lưu tại kho cần kiểm kê
        public static DataTable LayHangHoaTheoKho(string makho)
        {
            string sql = "SELECT h.mahang, h.tenhang, CAST(ISNULL(h.soluongton, 0) AS int) AS soluonght " +
                         "FROM hang_hoa h " +
                         "WHERE h.makho = @makho " +
                         "ORDER BY h.tenhang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@makho", makho));
        }

        // Chi tiết thuần (không kèm lịch sử điều chỉnh) cho màn hình kết quả ở chế độ xem
        public static DataTable LayChiTietDeXem(string maphieukiemke)
        {
            string sql = "SELECT c.mahang, h.tenhang, c.soluonght, c.soluongtt, c.chenhlech " +
                         "FROM ct_phieu_kiem_ke c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "WHERE c.maphieukiemke = @ma " +
                         "ORDER BY CASE WHEN c.chenhlech <> 0 THEN 0 ELSE 1 END, h.tenhang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieukiemke));
        }

        // Lưu kết quả kiểm kê trong 1 transaction.
        // Nếu maYeuCau khác rỗng (phiếu "Chờ kiểm kê" từ Giám đốc), ghi đè vào chính phiếu đó; ngược lại tạo phiếu mới.
        public static string LuuPhieuKiemKe(string maYeuCau, string makho, string manv, DateTime ngay,
                                            string trangthai, string ttChoKiemKe, string ttHoanTat, DataTable chitiet)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                string maphieu = (maYeuCau ?? "").Trim();
                if (!string.IsNullOrEmpty(maphieu))
                {
                    int soDong = ChayLenh(
                        "UPDATE phieu_kiem_ke_kho WITH (UPDLOCK, HOLDLOCK) " +
                        "SET ngaykiemke = @ngay, trangthai = @tt, manv = @manv " +
                        "WHERE maphieukiemke = @ma AND makho = @makho AND trangthai = @chokiem", tran,
                        new SqlParameter("@ngay", SqlDbType.DateTime) { Value = ngay },
                        new SqlParameter("@tt", trangthai),
                        new SqlParameter("@manv", manv),
                        new SqlParameter("@ma", maphieu),
                        new SqlParameter("@makho", makho),
                        new SqlParameter("@chokiem", ttChoKiemKe));
                    if (soDong == 0)
                        throw new Exception("Phiếu yêu cầu kiểm kê " + maphieu + " không còn ở trạng thái \"" + ttChoKiemKe + "\".");

                    ChayLenh("DELETE FROM ct_phieu_kiem_ke WHERE maphieukiemke = @ma", tran,
                        new SqlParameter("@ma", maphieu));
                }
                else
                {
                    object dangDo = LayGiaTri(
                        "SELECT TOP 1 maphieukiemke FROM phieu_kiem_ke_kho WITH (UPDLOCK, HOLDLOCK) " +
                        "WHERE makho = @makho AND trangthai <> @ht", tran,
                        new SqlParameter("@makho", makho),
                        new SqlParameter("@ht", ttHoanTat));
                    if (dangDo != null && dangDo != DBNull.Value)
                        throw new Exception("Kho này đang có phiếu kiểm kê chưa hoàn tất (" + Convert.ToString(dangDo) + ").");

                    object maxObj = LayGiaTri(
                        "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(maphieukiemke, 4, 10) AS INT)), 0) " +
                        "FROM phieu_kiem_ke_kho WITH (UPDLOCK, HOLDLOCK) " +
                        "WHERE maphieukiemke LIKE 'PKK%'", tran);
                    int so = Convert.ToInt32(maxObj) + 1;
                    maphieu = "PKK" + (so < 1000 ? so.ToString("000") : so.ToString());

                    ChayLenh(
                        "INSERT INTO phieu_kiem_ke_kho (maphieukiemke, ngaykiemke, trangthai, makho, manv) " +
                        "VALUES (@ma, @ngay, @tt, @makho, @manv)", tran,
                        new SqlParameter("@ma", maphieu),
                        new SqlParameter("@ngay", SqlDbType.DateTime) { Value = ngay },
                        new SqlParameter("@tt", trangthai),
                        new SqlParameter("@makho", makho),
                        new SqlParameter("@manv", manv));
                }

                foreach (DataRow r in chitiet.Rows)
                {
                    int slht = Convert.ToInt32(r["soluonght"]);
                    int sltt = Convert.ToInt32(r["soluongtt"]);
                    int chenhlech = sltt - slht;

                    ChayLenh(
                        "INSERT INTO ct_phieu_kiem_ke (maphieukiemke, mahang, soluongtt, soluonght, chenhlech) " +
                        "VALUES (@ma, @mahang, @tt, @ht, @cl)", tran,
                        new SqlParameter("@ma", maphieu),
                        new SqlParameter("@mahang", Convert.ToString(r["mahang"])),
                        new SqlParameter("@tt", sltt),
                        new SqlParameter("@ht", slht),
                        new SqlParameter("@cl", chenhlech));
                }

                tran.Commit();
                return maphieu;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
            finally
            {
                Functions.Ngatketnoi();
            }
        }
        // ===================== XỬ LÝ CHÊNH LỆCH =====================
        // Một transaction: chuyển phiếu ttChoXuLy -> ttHoanTat, rồi với từng dòng:
        // phương án paDieuChinh thì tồn kho += chênh lệch (= thực tế nếu từ lúc kiểm đến giờ không có nhập/xuất),
        // các phương án khác giữ nguyên tồn. Dòng nào cũng ghi lịch sử (kể cả bỏ qua).
        // chitiet: mahang, tenhang, soluonght, soluongtt, chenhlech, phuongan, nguyennhan
        public static void LuuXuLy(string maphieukiemke, string ttChoXuLy, string ttHoanTat,
                                   string paDieuChinh, string manv, DataTable chitiet)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                int soDong = ChayLenh("UPDATE phieu_kiem_ke_kho SET trangthai = @ht " +
                                      "WHERE maphieukiemke = @ma AND trangthai = @cho", tran,
                    new SqlParameter("@ht", ttHoanTat),
                    new SqlParameter("@ma", maphieukiemke),
                    new SqlParameter("@cho", ttChoXuLy));
                if (soDong == 0)
                    throw new Exception("Phiếu kiểm kê " + maphieukiemke + " không còn ở trạng thái \"" + ttChoXuLy + "\".");

                foreach (DataRow r in chitiet.Rows)
                {
                    string mahang = Convert.ToString(r["mahang"]);
                    string ten = Convert.ToString(r["tenhang"]);
                    int chenhlech = Convert.ToInt32(r["chenhlech"]);
                    string phuongan = Convert.ToString(r["phuongan"]);
                    bool dieuChinh = phuongan == paDieuChinh;

                    object o = LayGiaTri("SELECT soluongton FROM hang_hoa WITH (UPDLOCK) WHERE mahang = @mahang", tran,
                        new SqlParameter("@mahang", mahang));
                    if (o == null || o == DBNull.Value)
                        throw new Exception("Không tìm thấy mặt hàng " + ten + ".");
                    int tonTruoc = Convert.ToInt32(o);
                    int tonSau = dieuChinh ? tonTruoc + chenhlech : tonTruoc;
                    if (tonSau < 0)
                        throw new Exception("Không thể điều chỉnh " + ten + ": tồn kho hiện tại (" + tonTruoc +
                                            ") không đủ để trừ chênh lệch " + chenhlech + ".");

                    if (dieuChinh)
                    {
                        ChayLenh("UPDATE hang_hoa SET soluongton = @sau WHERE mahang = @mahang", tran,
                            new SqlParameter("@sau", tonSau),
                            new SqlParameter("@mahang", mahang));
                    }

                    // Bảng lịch sử không có cột tồn sau / người thực hiện nên ghi kèm vào cột cachxuly
                    string cachxuly = phuongan + ". Tồn trước: " + tonTruoc + ", tồn sau: " + tonSau +
                                      ". Người thực hiện: " + manv + ".";
                    ChayLenh("INSERT INTO lich_su_dieu_chinh_kiem_ke " +
                             "(maphieukiemke, mahang, soluongtt, soluonght, chenhlech, nguyennhan, cachxuly) " +
                             "VALUES (@ma, @mahang, @tt, @ht, @cl, @nn, @cxl)", tran,
                        new SqlParameter("@ma", maphieukiemke),
                        new SqlParameter("@mahang", mahang),
                        new SqlParameter("@tt", r["soluongtt"]),
                        new SqlParameter("@ht", r["soluonght"]),
                        new SqlParameter("@cl", chenhlech),
                        new SqlParameter("@nn", Convert.ToString(r["nguyennhan"])),
                        new SqlParameter("@cxl", cachxuly));
                }

                tran.Commit();
            }
            catch
            {
                tran.Rollback();
                throw;
            }
            finally
            {
                Functions.Ngatketnoi();
            }
        }
        private static int ChayLenh(string sql, SqlTransaction tran, params SqlParameter[] prms)
        {
            using (SqlCommand cmd = new SqlCommand(sql, Functions.Conn, tran))
            {
                cmd.Parameters.AddRange(prms);
                return cmd.ExecuteNonQuery();
            }
        }
        private static object LayGiaTri(string sql, SqlTransaction tran, params SqlParameter[] prms)
        {
            using (SqlCommand cmd = new SqlCommand(sql, Functions.Conn, tran))
            {
                cmd.Parameters.AddRange(prms);
                return cmd.ExecuteScalar();
            }
        }
    }
}