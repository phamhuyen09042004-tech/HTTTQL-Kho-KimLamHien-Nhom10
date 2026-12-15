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
        // ===================== QUẢN LÝ PHIẾU NHẬP =====================
        // Nguồn nhập gồm cả nhà cung cấp và xưởng. Cột: ma, ten
        public static DataTable LayNguonNhap()
        {
            return Functions.GetDataToTableParam(
                "SELECT mancc AS ma, N'Nhà cung cấp: ' + tenncc AS ten FROM nha_cung_cap " +
                "UNION ALL " +
                "SELECT maxuong, N'Xưởng: ' + tenxuong FROM xuong_che_tac " +
                "ORDER BY ten");
        }
        public static DataTable LayNhanVien()
        {
            return Functions.GetDataToTableParam("SELECT manv, tennv FROM nhan_vien ORDER BY tennv");
        }
        // Ngày nhập của phiếu nhập cũ nhất (NULL nếu chưa có phiếu nào)
        public static object LayNgayNhapDauTien()
        {
            return Functions.ExecuteScalarParam("SELECT MIN(ngaynhap) FROM phieu_nhap_kho");
        }
        // Tổng tiền phiếu = tổng SL * (đơn giá nhập + tiền công) của các dòng chi tiết
        private const string SQL_PHIEU_NHAP =
            "SELECT p.maphieunhap, p.ngaynhap, p.madexuat, " +
            "CASE WHEN p.mancc IS NOT NULL THEN N'Nhà cung cấp: ' ELSE N'Xưởng: ' END + " +
            "ISNULL(n.tenncc, x.tenxuong) AS tennguon, " +
            "nv.tennv, p.tongmathang, ISNULL(t.tongtien, 0) AS tongtien, p.trangthai, " +
            "nh.tennv AS tennvhuy, p.ngaycapnhat, p.lydo " +
            "FROM phieu_nhap_kho p " +
            "LEFT JOIN nha_cung_cap n ON p.mancc = n.mancc " +
            "LEFT JOIN xuong_che_tac x ON p.maxuong = x.maxuong " +
            "LEFT JOIN nhan_vien nv ON p.manvlap = nv.manv " +
            "LEFT JOIN nhan_vien nh ON p.manvhuy = nh.manv " +
            "OUTER APPLY (SELECT SUM(c.soluong * (c.dongianhap + c.tiencong)) AS tongtien " +
            "             FROM ct_phieu_nhap c WHERE c.maphieunhap = p.maphieunhap) t ";
        // nguon / manv rỗng = tất cả
        public static DataTable LayDanhSachPhieuNhap(string nguon, string manv, DateTime tu, DateTime den)
        {
            string sql = SQL_PHIEU_NHAP +
                         "WHERE (@nguon = '' OR p.mancc = @nguon OR p.maxuong = @nguon) " +
                         "AND (@manv = '' OR p.manvlap = @manv) " +
                         "AND CAST(p.ngaynhap AS date) BETWEEN @tu AND @den " +
                         "ORDER BY p.ngaynhap DESC, p.maphieunhap DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@nguon", nguon ?? ""),
                new SqlParameter("@manv", manv ?? ""),
                new SqlParameter("@tu", SqlDbType.Date) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.Date) { Value = den.Date });
        }
        public static DataTable LayPhieuNhap(string maphieunhap)
        {
            return Functions.GetDataToTableParam(SQL_PHIEU_NHAP + "WHERE p.maphieunhap = @ma",
                new SqlParameter("@ma", maphieunhap));
        }
        public static DataTable LayChiTietPhieuNhap(string maphieunhap)
        {
            string sql = "SELECT c.mahang, h.tenhang, k.tenkho, c.soluong, c.tl_vang_bac, c.tl_da, c.tl_sp, " +
                         "c.dongianhap, c.tiencong, c.soluong * (c.dongianhap + c.tiencong) AS thanhtien, c.lydo " +
                         "FROM ct_phieu_nhap c " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "LEFT JOIN kho k ON h.makho = k.makho " +
                         "WHERE c.maphieunhap = @ma " +
                         "ORDER BY k.tenkho, h.tenhang";
            return Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maphieunhap));
        }
        // Mặt hàng của phiếu đã được bán / xuất kho SAU thời điểm nhập phiếu này
        // (tồn kho hiện tại đã giảm so với tồn ngay sau khi nhập). Bỏ qua phiếu xuất đã hủy.
        public static DataTable LayHangDaBan(string maphieunhap, string ttXuatHuy)
        {
            string sql = "SELECT h.tenhang, SUM(cx.soluong) AS soluongban " +
                         "FROM ct_phieu_nhap c " +
                         "JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "JOIN ct_phieu_xuat cx ON cx.mahang = c.mahang " +
                         "JOIN phieu_xuat_kho px ON cx.maphieuxuat = px.maphieuxuat " +
                         "WHERE c.maphieunhap = @ma AND c.soluong > 0 " +
                         "AND px.ngayxuat > p.ngaynhap AND px.trangthai <> @huy " +
                         "GROUP BY h.tenhang";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ma", maphieunhap),
                new SqlParameter("@huy", ttXuatHuy));
        }
        // ===================== HỦY PHIẾU NHẬP =====================
        // Một transaction: đổi trạng thái phiếu (chỉ khi còn ttHoanThanh), trừ lại tồn kho,
        // tính lại giá vốn về trước lúc nhập, đưa phiếu đề xuất từ ttDxDaNhap về ttDxDaDuyet.
        public static void HuyPhieuNhap(string maphieunhap, string ttHoanThanh, string ttDaHuy,
                                        string ttDxDaNhap, string ttDxDaDuyet, string manvhuy, string lydo)
        {
            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                int soDong = ChayLenh("UPDATE phieu_nhap_kho SET trangthai = @huy, manvhuy = @nv, " +
                                      "ngaycapnhat = GETDATE(), lydo = @lydo " +
                                      "WHERE maphieunhap = @ma AND trangthai = @ht", tran,
                    new SqlParameter("@huy", ttDaHuy),
                    new SqlParameter("@nv", manvhuy),
                    new SqlParameter("@lydo", lydo),
                    new SqlParameter("@ma", maphieunhap),
                    new SqlParameter("@ht", ttHoanThanh));
                if (soDong == 0)
                    throw new Exception("Phiếu nhập " + maphieunhap + " không còn ở trạng thái \"" + ttHoanThanh + "\".");

                DataTable ct = new DataTable();
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT c.mahang, h.tenhang, c.soluong, c.dongianhap FROM ct_phieu_nhap c " +
                    "JOIN hang_hoa h ON c.mahang = h.mahang " +
                    "WHERE c.maphieunhap = @ma AND c.soluong > 0", Functions.Conn, tran))
                {
                    cmd.Parameters.AddWithValue("@ma", maphieunhap);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        da.Fill(ct);
                }

                foreach (DataRow r in ct.Rows)
                {
                    // Giá vốn cũ = (tồn * giá vốn hiện tại - SL hủy * giá nhập hủy) / (tồn - SL hủy).
                    // Hết hàng hoặc kết quả không dương thì giữ nguyên giá vốn hiện tại.
                    soDong = ChayLenh("UPDATE hang_hoa SET " +
                                      "dongiavonbq = CASE WHEN soluongton - @sl > 0 " +
                                      "                    AND soluongton * dongiavonbq - @sl * @gia > 0 " +
                                      "              THEN ROUND((soluongton * dongiavonbq - @sl * @gia) / (soluongton - @sl), 2) " +
                                      "              ELSE dongiavonbq END, " +
                                      "soluongton = soluongton - @sl " +
                                      "WHERE mahang = @mahang AND soluongton >= @sl", tran,
                        new SqlParameter("@sl", r["soluong"]),
                        new SqlParameter("@gia", r["dongianhap"]),
                        new SqlParameter("@mahang", r["mahang"]));
                    if (soDong == 0)
                        throw new Exception("Sản phẩm đã bán không thể hủy: " + Convert.ToString(r["tenhang"]) + ".");
                }

                ChayLenh("UPDATE phieu_de_xuat_nhap SET trangthai = @dd " +
                         "WHERE trangthai = @dn AND madexuat = " +
                         "(SELECT madexuat FROM phieu_nhap_kho WHERE maphieunhap = @ma)", tran,
                    new SqlParameter("@dd", ttDxDaDuyet),
                    new SqlParameter("@dn", ttDxDaNhap),
                    new SqlParameter("@ma", maphieunhap));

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