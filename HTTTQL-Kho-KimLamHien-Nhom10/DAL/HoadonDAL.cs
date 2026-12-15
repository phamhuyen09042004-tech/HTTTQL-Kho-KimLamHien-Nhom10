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
                         "h.manv, n.tennv, h.makh, k.tenkh, k.diachi, k.sdt, h.lydohuy " +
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
        // ===================== QUẢN LÝ HÓA ĐƠN =====================
        // trangthai rỗng = tất cả, tukhoa rỗng = tất cả (tìm theo mã HĐ hoặc tên khách)
        public static DataTable LayDanhSachHoaDon(string trangthai, DateTime tu, DateTime den, string tukhoa)
        {
            string sql = "SELECT h.mahd, k.tenkh, k.sdt, h.ngaylap, n.tennv, h.ptthanhtoan, h.tongtien, h.trangthai " +
                         "FROM hoa_don h " +
                         "LEFT JOIN khach_hang k ON h.makh = k.makh " +
                         "LEFT JOIN nhan_vien n ON h.manv = n.manv " +
                         "WHERE (@tt = '' OR h.trangthai = @tt) " +
                         "AND CAST(h.ngaylap AS date) BETWEEN @tu AND @den " +
                         "AND (@tk = '' OR h.mahd LIKE @like OR k.tenkh LIKE @like) " +
                         "ORDER BY h.ngaylap DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@tt", trangthai ?? ""),
                new SqlParameter("@tu", SqlDbType.Date) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.Date) { Value = den.Date },
                new SqlParameter("@tk", tukhoa ?? ""),
                new SqlParameter("@like", "%" + (tukhoa ?? "") + "%"));
        }
        // Chi tiết hóa đơn để xuất kho: kèm kho, tồn hiện tại và giá vốn của lần nhập gần nhất
        // (chưa từng nhập thì lấy giá vốn bình quân trong hang_hoa)
        public static DataTable LayChiTietXuatKho(string mahd, string ttNhap)
        {
            string sql = "SELECT c.mahang, h.tenhang, h.makho, h.soluongton, c.soluong, " +
                         "c.tl_sp, c.tl_vang_bac, c.tl_da, ISNULL(n.dongianhap, h.dongiavonbq) AS dongiavon " +
                         "FROM ct_hoa_don c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "OUTER APPLY (SELECT TOP 1 x.dongianhap FROM ct_phieu_nhap x " +
                         "             JOIN phieu_nhap_kho p ON x.maphieunhap = p.maphieunhap " +
                         "             WHERE x.mahang = c.mahang AND p.trangthai = @ttnhap " +
                         "             ORDER BY p.ngaynhap DESC) n " +
                         "WHERE c.mahd = @mahd " +
                         "ORDER BY h.makho, c.mahang";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@mahd", mahd),
                new SqlParameter("@ttnhap", ttNhap));
        }
        // Hủy hóa đơn: chuyển sang ttHuy và lưu lý do (chỉ khi còn ở trạng thái ttCho). Không đụng tới tồn kho.
        public static void HuyHoaDon(string mahd, string lydohuy, string ttCho, string ttHuy)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                int soDong = ChayLenh("UPDATE hoa_don SET trangthai = @moi, lydohuy = @lydo " +
                                      "WHERE mahd = @mahd AND trangthai = @cu", tran,
                    new SqlParameter("@moi", ttHuy),
                    new SqlParameter("@lydo", string.IsNullOrWhiteSpace(lydohuy) ? (object)DBNull.Value : lydohuy.Trim()),
                    new SqlParameter("@mahd", mahd),
                    new SqlParameter("@cu", ttCho));
                if (soDong == 0)
                    throw new Exception("Hóa đơn " + mahd + " không còn ở trạng thái \"" + ttCho + "\".");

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
        // Xác nhận hóa đơn + tạo phiếu xuất (mỗi kho một phiếu) + trừ tồn, tất cả trong một transaction.
        // chitiet: kết quả LayChiTietXuatKho. maPhieuTheoKho: makho -> mã phiếu xuất.
        public static void XacNhanVaXuatKho(string mahd, string ttCho, string ttDaXacNhan, string ttXuat,
                                            DataTable chitiet, Dictionary<string, string> maPhieuTheoKho)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                int soDong = ChayLenh("UPDATE hoa_don SET trangthai = @moi WHERE mahd = @mahd AND trangthai = @cu", tran,
                    new SqlParameter("@moi", ttDaXacNhan),
                    new SqlParameter("@mahd", mahd),
                    new SqlParameter("@cu", ttCho));
                if (soDong == 0)
                    throw new Exception("Hóa đơn " + mahd + " không còn ở trạng thái \"" + ttCho + "\".");

                foreach (KeyValuePair<string, string> kp in maPhieuTheoKho)
                {
                    int soMatHang = 0;
                    decimal tienVon = 0;
                    foreach (DataRow r in chitiet.Rows)
                    {
                        if (Convert.ToString(r["makho"]) != kp.Key) continue;
                        soMatHang++;
                        tienVon += Convert.ToDecimal(r["dongiavon"]) * Convert.ToInt32(r["soluong"]);
                    }

                    ChayLenh("INSERT INTO phieu_xuat_kho (maphieuxuat, ngayxuat, tongmathang, trangthai, thanhtienvon, mahd) " +
                             "VALUES (@ma, GETDATE(), @somh, @tt, @von, @mahd)", tran,
                        new SqlParameter("@ma", kp.Value),
                        new SqlParameter("@somh", soMatHang),
                        new SqlParameter("@tt", ttXuat),
                        new SqlParameter("@von", Math.Round(tienVon, 2)),
                        new SqlParameter("@mahd", mahd));

                    foreach (DataRow r in chitiet.Rows)
                    {
                        if (Convert.ToString(r["makho"]) != kp.Key) continue;

                        ChayLenh("INSERT INTO ct_phieu_xuat (maphieuxuat, mahang, tl_sp, tl_vang_bac, tl_da, soluong, dongiavon) " +
                                 "VALUES (@ma, @mahang, @tlsp, @tlvb, @tlda, @sl, @von)", tran,
                            new SqlParameter("@ma", kp.Value),
                            new SqlParameter("@mahang", r["mahang"]),
                            new SqlParameter("@tlsp", r["tl_sp"]),
                            new SqlParameter("@tlvb", r["tl_vang_bac"]),
                            new SqlParameter("@tlda", r["tl_da"]),
                            new SqlParameter("@sl", r["soluong"]),
                            new SqlParameter("@von", Math.Round(Convert.ToDecimal(r["dongiavon"]), 2)));

                        // Chỉ trừ khi còn đủ hàng (chặn trường hợp người khác vừa bán mất)
                        int daTru = ChayLenh("UPDATE hang_hoa SET soluongton = soluongton - @sl " +
                                             "WHERE mahang = @mahang AND soluongton >= @sl", tran,
                            new SqlParameter("@sl", r["soluong"]),
                            new SqlParameter("@mahang", r["mahang"]));
                        if (daTru == 0)
                            throw new Exception("Tồn kho của \"" + Convert.ToString(r["tenhang"]) + "\" không đủ để xuất.");
                    }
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