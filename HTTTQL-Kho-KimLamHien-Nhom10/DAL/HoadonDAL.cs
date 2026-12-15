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
    internal class HoadonDAL
    {
        // ===================== HÀNG HÓA =====================
        // maloai rỗng = tất cả, tukhoa rỗng = tất cả.
        // Kèm trọng lượng + tiền công của lần nhập gần nhất và giá bán mới nhất của loại hàng.
        public static DataTable LayHangHoa(string maloai, string tukhoa, string ttKinhDoanh, string ttNhap)
        {
            string sql = "SELECT h.mahang, h.tenhang, h.dvt, h.soluongton, h.maloai, l.tenloai, " +
                         "ISNULL(n.tl_vang_bac, 0) AS tl_vang_bac, ISNULL(n.tl_da, 0) AS tl_da, " +
                         "ISNULL(n.tiencong, 0) AS tiencong, g.giaban, g.ngaythaydoi " +
                         "FROM hang_hoa h " +
                         "LEFT JOIN loai_hang l ON h.maloai = l.maloai " +
                         "OUTER APPLY (SELECT TOP 1 c.tl_vang_bac, c.tl_da, c.tiencong " +
                         "             FROM ct_phieu_nhap c " +
                         "             JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "             WHERE c.mahang = h.mahang AND p.trangthai = @ttnhap " +
                         "             ORDER BY p.ngaynhap DESC) n " +
                         "OUTER APPLY (SELECT TOP 1 giaban, ngaythaydoi FROM gia " +
                         "             WHERE maloai = h.maloai AND ngaythaydoi <= GETDATE() " +
                         "             ORDER BY ngaythaydoi DESC) g " +
                         "WHERE h.trangthai = @tt " +
                         "AND (@maloai = '' OR h.maloai = @maloai) " +
                         "AND (@tk = '' OR h.tenhang LIKE @like OR h.mahang LIKE @like) " +
                         "ORDER BY h.tenhang";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ttnhap", ttNhap),
                new SqlParameter("@tt", ttKinhDoanh),
                new SqlParameter("@maloai", maloai ?? ""),
                new SqlParameter("@tk", tukhoa ?? ""),
                new SqlParameter("@like", "%" + (tukhoa ?? "") + "%"));
        }
        // ===================== KHÁCH HÀNG =====================
        public static DataTable LayKhachHangTheoSDT(string sdt)
        {
            return Functions.GetDataToTableParam(
                "SELECT makh, tenkh, diachi, sdt FROM khach_hang WHERE sdt = @sdt",
                new SqlParameter("@sdt", sdt));
        }
        public static DataTable LayKhachHangTheoMa(string makh)
        {
            return Functions.GetDataToTableParam(
                "SELECT makh, tenkh, diachi, sdt FROM khach_hang WHERE makh = @makh",
                new SqlParameter("@makh", makh));
        }
        // ===================== HÓA ĐƠN =====================
        public static DataTable LayHoaDon(string mahd)
        {
            string sql = "SELECT h.mahd, h.ngaylap, h.tongtien, h.trangthai, h.ptthanhtoan, " +
                         "h.manv, n.tennv, h.makh, k.tenkh, k.diachi, k.sdt " +
                         "FROM hoa_don h " +
                         "LEFT JOIN nhan_vien n ON h.manv = n.manv " +
                         "LEFT JOIN khach_hang k ON h.makh = k.makh " +
                         "WHERE h.mahd = @mahd";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@mahd", mahd));
        }
        // Kèm giá bán mới nhất hiện tại của loại hàng (giahientai, ngaygia) để cập nhật lại giá khi sửa
        public static DataTable LayChiTietHoaDon(string mahd)
        {
            string sql = "SELECT c.mahang, h.tenhang, h.maloai, l.tenloai, h.soluongton, c.soluong, " +
                         "c.tl_vang_bac, c.tl_da, c.tl_sp, c.giaban, c.thanhtien, " +
                         "g.giaban AS giahientai, g.ngaythaydoi AS ngaygia " +
                         "FROM ct_hoa_don c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "LEFT JOIN loai_hang l ON h.maloai = l.maloai " +
                         "OUTER APPLY (SELECT TOP 1 giaban, ngaythaydoi FROM gia " +
                         "             WHERE maloai = h.maloai AND ngaythaydoi <= GETDATE() " +
                         "             ORDER BY ngaythaydoi DESC) g " +
                         "WHERE c.mahd = @mahd";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@mahd", mahd));
        }
        // laMoi = true: thêm hóa đơn mới; false: cập nhật hóa đơn đang ở trạng thái trangthai.
        // Ghi hóa đơn + toàn bộ chi tiết trong một transaction. Không đụng tới tồn kho.
        public static void LuuHoaDon(bool laMoi, string mahd, DateTime ngaylap, decimal tongtien,
                                     string trangthai, string ptthanhtoan, string manv, string makh,
                                     DataTable chitiet)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                if (laMoi)
                {
                    string sqlHD = "INSERT INTO hoa_don (mahd, ngaylap, tongtien, trangthai, ptthanhtoan, manv, makh) " +
                                   "VALUES (@mahd, @ngaylap, @tongtien, @tt, @pttt, @manv, @makh)";
                    ChayLenh(sqlHD, tran,
                        new SqlParameter("@mahd", mahd),
                        new SqlParameter("@ngaylap", SqlDbType.DateTime) { Value = ngaylap },
                        new SqlParameter("@tongtien", tongtien),
                        new SqlParameter("@tt", trangthai),
                        new SqlParameter("@pttt", ptthanhtoan),
                        new SqlParameter("@manv", manv),
                        new SqlParameter("@makh", makh));
                }
                else
                {
                    string sqlHD = "UPDATE hoa_don SET tongtien = @tongtien, ptthanhtoan = @pttt, makh = @makh " +
                                   "WHERE mahd = @mahd AND trangthai = @tt";
                    int soDong = ChayLenh(sqlHD, tran,
                        new SqlParameter("@tongtien", tongtien),
                        new SqlParameter("@pttt", ptthanhtoan),
                        new SqlParameter("@makh", makh),
                        new SqlParameter("@mahd", mahd),
                        new SqlParameter("@tt", trangthai));
                    if (soDong == 0)
                        throw new Exception("Hóa đơn " + mahd + " không còn ở trạng thái \"" + trangthai + "\".");

                    ChayLenh("DELETE FROM ct_hoa_don WHERE mahd = @mahd", tran,
                        new SqlParameter("@mahd", mahd));
                }

                string sqlCT = "INSERT INTO ct_hoa_don (mahd, mahang, tl_sp, tl_vang_bac, tl_da, giaban, soluong, thanhtien) " +
                               "VALUES (@mahd, @mahang, @tlsp, @tlvb, @tlda, @giaban, @sl, @thanhtien)";
                foreach (DataRow r in chitiet.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;
                    ChayLenh(sqlCT, tran,
                        new SqlParameter("@mahd", mahd),
                        new SqlParameter("@mahang", r["mahang"]),
                        new SqlParameter("@tlsp", r["tl_sp"]),
                        new SqlParameter("@tlvb", r["tl_vang_bac"]),
                        new SqlParameter("@tlda", r["tl_da"]),
                        new SqlParameter("@giaban", r["giaban"]),
                        new SqlParameter("@sl", r["soluong"]),
                        new SqlParameter("@thanhtien", r["thanhtien"]));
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
