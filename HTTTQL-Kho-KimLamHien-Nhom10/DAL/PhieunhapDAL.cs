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
    internal class PhieunhapDAL
    {
        // ===================== PHIẾU ĐỀ XUẤT ĐÃ DUYỆT =====================
        // tukhoa rỗng = tất cả, có từ khóa = lọc theo tên nhà cung cấp / xưởng
        public static DataTable LayDeXuatDaDuyet(string ttDaDuyet, string tukhoa)
        {
            string sql = "SELECT p.madexuat, p.ngaydexuat, p.mancc, p.maxuong, " +
                         "CASE WHEN p.mancc IS NOT NULL THEN N'Nhà cung cấp' ELSE N'Xưởng' END AS loainguon, " +
                         "ISNULL(n.tenncc, x.tenxuong) AS tennguon " +
                         "FROM phieu_de_xuat_nhap p " +
                         "LEFT JOIN nha_cung_cap n ON p.mancc = n.mancc " +
                         "LEFT JOIN xuong_che_tac x ON p.maxuong = x.maxuong " +
                         "WHERE p.trangthai = @tt " +
                         "AND (@tk = '' OR n.tenncc LIKE @like OR x.tenxuong LIKE @like) " +
                         "ORDER BY p.ngaydexuat, p.madexuat";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@tt", ttDaDuyet),
                new SqlParameter("@tk", tukhoa ?? ""),
                new SqlParameter("@like", "%" + (tukhoa ?? "") + "%"));
        }
        // Chi tiết đề xuất + kho của từng mặt hàng + trọng lượng, tiền công của lần nhập gần nhất (làm gợi ý)
        public static DataTable LayChiTietDeXuat(string madexuat, string ttNhap)
        {
            string sql = "SELECT c.mahang, h.tenhang, k.tenkho, c.soluongdk, c.dongiadk, " +
                         "ISNULL(n.tl_vang_bac, 0) AS tl_vang_bac, ISNULL(n.tl_da, 0) AS tl_da, " +
                         "ISNULL(n.tiencong, 0) AS tiencong " +
                         "FROM ct_phieu_de_xuat c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "LEFT JOIN kho k ON h.makho = k.makho " +
                         "OUTER APPLY (SELECT TOP 1 x.tl_vang_bac, x.tl_da, x.tiencong FROM ct_phieu_nhap x " +
                         "             JOIN phieu_nhap_kho p ON x.maphieunhap = p.maphieunhap " +
                         "             WHERE x.mahang = c.mahang AND p.trangthai = @ttnhap " +
                         "             ORDER BY p.ngaynhap DESC) n " +
                         "WHERE c.madexuat = @ma " +
                         "ORDER BY k.tenkho, h.tenhang";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ma", madexuat),
                new SqlParameter("@ttnhap", ttNhap));
        }
        // ===================== LƯU PHIẾU NHẬP =====================
        // Một transaction: chuyển đề xuất sang ttDaNhap (chỉ khi còn ttDaDuyet), tạo phiếu nhập, ghi chi tiết,
        // cộng tồn và tính lại giá vốn bình quân di động cho từng dòng có số lượng > 0.
        // Cột "lydo" của từng dòng ghi vào ct_phieu_nhap.lydo (chỉ dòng có số lượng thực nhận khác đề xuất).
        public static void LuuPhieuNhap(string maphieunhap, string madexuat, string ttDaDuyet, string ttDaNhap,
                                        string ttHoanThanh, string manvlap, int tongmathang,
                                                                               DataTable chitiet)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                int soDong = ChayLenh("UPDATE phieu_de_xuat_nhap SET trangthai = @moi " +
                                      "WHERE madexuat = @ma AND trangthai = @cu", tran,
                    new SqlParameter("@moi", ttDaNhap),
                    new SqlParameter("@ma", madexuat),
                    new SqlParameter("@cu", ttDaDuyet));
                if (soDong == 0)
                    throw new Exception("Phiếu đề xuất " + madexuat + " không còn ở trạng thái \"" + ttDaDuyet + "\".");

                // Nguồn nhập lấy thẳng từ phiếu đề xuất
                ChayLenh("INSERT INTO phieu_nhap_kho (maphieunhap, ngaynhap, tongmathang, trangthai, mancc, maxuong, manvlap, madexuat) " +
                         "SELECT @pn, GETDATE(), @somh, @tt, mancc, maxuong, @nv, madexuat " +
                         "FROM phieu_de_xuat_nhap WHERE madexuat = @ma", tran,
                    new SqlParameter("@pn", maphieunhap),
                    new SqlParameter("@somh", tongmathang),
                    new SqlParameter("@tt", ttHoanThanh),
                    new SqlParameter("@nv", manvlap),
                    new SqlParameter("@ma", madexuat));

                foreach (DataRow r in chitiet.Rows)
                {
                    int sl = Convert.ToInt32(r["soluong"]);
                    bool chenhLech = sl != Convert.ToInt32(r["soluongdk"]);

                    ChayLenh("INSERT INTO ct_phieu_nhap (maphieunhap, mahang, lydo, tl_sp, tl_vang_bac, tl_da, dongianhap, tiencong, soluong) " +
                             "VALUES (@pn, @mahang, @lydo, @tlsp, @tlvb, @tlda, @gia, @tiencong, @sl)", tran,
                        new SqlParameter("@pn", maphieunhap),
                        new SqlParameter("@mahang", r["mahang"]),
                        new SqlParameter("@lydo", chenhLech ? r["lydo"] : DBNull.Value),
                        new SqlParameter("@tlsp", r["tl_sp"]),
                        new SqlParameter("@tlvb", r["tl_vang_bac"]),
                        new SqlParameter("@tlda", r["tl_da"]),
                        new SqlParameter("@gia", r["dongianhap"]),
                        new SqlParameter("@tiencong", r["tiencong"]),
                        new SqlParameter("@sl", sl));

                    if (sl <= 0) continue;

                    // Bình quân di động: (tồn * giá vốn cũ + SL nhập * giá nhập) / (tồn + SL nhập)
                    // Vế phải của SET dùng giá trị cũ của dòng nên tính trong một câu lệnh là đúng.
                    ChayLenh("UPDATE hang_hoa SET " +
                             "dongiavonbq = CASE WHEN soluongton + @sl > 0 " +
                             "              THEN ROUND((soluongton * dongiavonbq + @sl * @gia) / (soluongton + @sl), 2) " +
                             "              ELSE @gia END, " +
                             "soluongton = soluongton + @sl " +
                             "WHERE mahang = @mahang", tran,
                        new SqlParameter("@sl", sl),
                        new SqlParameter("@gia", r["dongianhap"]),
                        new SqlParameter("@mahang", r["mahang"]));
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
    }
}