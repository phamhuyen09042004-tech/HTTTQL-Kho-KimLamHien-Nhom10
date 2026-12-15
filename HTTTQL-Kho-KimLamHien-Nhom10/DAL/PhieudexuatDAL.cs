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
    internal class PhieudexuatDAL
    {
        // ===================== NGUỒN NHẬP =====================
        // Cột trả về: ma, ten. maDangChon: giữ lại đơn vị đang gắn với phiếu dù đã ngừng hoạt động.
        public static DataTable LayNhaCungCap(string ttHoatDong, string maDangChon)
        {
            return Functions.GetDataToTableParam(
                "SELECT mancc AS ma, tenncc AS ten FROM nha_cung_cap " +
                "WHERE trangthai = @tt OR mancc = @ma ORDER BY tenncc",
                new SqlParameter("@tt", ttHoatDong),
                new SqlParameter("@ma", maDangChon ?? ""));
        }
        public static DataTable LayXuong(string ttHoatDong, string maDangChon)
        {
            return Functions.GetDataToTableParam(
                "SELECT maxuong AS ma, tenxuong AS ten FROM xuong_che_tac " +
                "WHERE trangthai = @tt OR maxuong = @ma ORDER BY tenxuong",
                new SqlParameter("@tt", ttHoatDong),
                new SqlParameter("@ma", maDangChon ?? ""));
        }
        // ===================== HÀNG HÓA =====================
        // tukhoa rỗng: chỉ lấy hàng dưới mức tồn tối thiểu (để tham khảo). Có từ khóa: tìm trong mọi hàng đang kinh doanh.
        // Đơn giá dự kiến gợi ý = đơn giá nhập lần gần nhất, chưa nhập lần nào thì lấy giá vốn bình quân.
        public static DataTable LayHangHoa(string tukhoa, string ttKinhDoanh, string ttNhap)
        {
            string sql = "SELECT h.mahang, h.tenhang, l.tenloai, h.soluongton, h.muctontoithieu, " +
                         "ISNULL(n.dongianhap, h.dongiavonbq) AS dongiadk " +
                         "FROM hang_hoa h " +
                         "LEFT JOIN loai_hang l ON h.maloai = l.maloai " +
                         "OUTER APPLY (SELECT TOP 1 c.dongianhap FROM ct_phieu_nhap c " +
                         "             JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "             WHERE c.mahang = h.mahang AND p.trangthai = @ttnhap " +
                         "             ORDER BY p.ngaynhap DESC) n " +
                         "WHERE h.trangthai = @tt " +
                         "AND ((@tk = '' AND h.soluongton < h.muctontoithieu) " +
                         "     OR (@tk <> '' AND (h.tenhang LIKE @like OR h.mahang LIKE @like))) " +
                         "ORDER BY h.soluongton - h.muctontoithieu, h.tenhang";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@ttnhap", ttNhap),
                new SqlParameter("@tt", ttKinhDoanh),
                new SqlParameter("@tk", tukhoa ?? ""),
                new SqlParameter("@like", "%" + (tukhoa ?? "") + "%"));
        }
        // ===================== PHIẾU ĐỀ XUẤT =====================
        public static DataTable LayPhieuDeXuat(string madexuat)
        {
            return Functions.GetDataToTableParam(
                "SELECT madexuat, ngaydexuat, tongtiendk, trangthai, ngayduyet, lydo, " +
                "manvlap, manvduyet, maxuong, mancc FROM phieu_de_xuat_nhap WHERE madexuat = @ma",
                new SqlParameter("@ma", madexuat));
        }
        public static DataTable LayChiTietDeXuat(string madexuat)
        {
            return Functions.GetDataToTableParam(
                "SELECT c.mahang, h.tenhang, h.soluongton, c.soluongdk, c.dongiadk " +
                "FROM ct_phieu_de_xuat c JOIN hang_hoa h ON c.mahang = h.mahang " +
                "WHERE c.madexuat = @ma ORDER BY h.tenhang",
                new SqlParameter("@ma", madexuat));
        }
        // laMoi = true: thêm phiếu mới. false: cập nhật phiếu đang ở một trong các trạng thái ttDuocSua
        // (nháp hoặc bị từ chối), xóa thông tin duyệt cũ. Ghi phiếu + toàn bộ chi tiết trong một transaction.
        public static void LuuPhieuDeXuat(bool laMoi, string madexuat, string trangthai, decimal tongtiendk,
                                          string manvlap, string mancc, string maxuong,
                                          string ttNhap, string ttTuChoi, DataTable chitiet)
        {
            object nccParam = string.IsNullOrEmpty(mancc) ? (object)DBNull.Value : mancc;
            object xuongParam = string.IsNullOrEmpty(maxuong) ? (object)DBNull.Value : maxuong;

            Functions.Ketnoi();
            SqlTransaction tran = Functions.Conn.BeginTransaction();
            try
            {
                if (laMoi)
                {
                    ChayLenh("INSERT INTO phieu_de_xuat_nhap (madexuat, ngaydexuat, tongtiendk, trangthai, manvlap, mancc, maxuong) " +
                             "VALUES (@ma, GETDATE(), @tong, @tt, @nv, @ncc, @xuong)", tran,
                        new SqlParameter("@ma", madexuat),
                        new SqlParameter("@tong", tongtiendk),
                        new SqlParameter("@tt", trangthai),
                        new SqlParameter("@nv", manvlap),
                        new SqlParameter("@ncc", nccParam),
                        new SqlParameter("@xuong", xuongParam));
                }
                else
                {
                    int soDong = ChayLenh("UPDATE phieu_de_xuat_nhap SET ngaydexuat = GETDATE(), tongtiendk = @tong, " +
                                          "trangthai = @tt, mancc = @ncc, maxuong = @xuong, " +
                                          "ngayduyet = NULL, manvduyet = NULL, lydo = NULL " +
                                          "WHERE madexuat = @ma AND trangthai IN (@ttnhap, @tttuchoi)", tran,
                        new SqlParameter("@tong", tongtiendk),
                        new SqlParameter("@tt", trangthai),
                        new SqlParameter("@ncc", nccParam),
                        new SqlParameter("@xuong", xuongParam),
                        new SqlParameter("@ma", madexuat),
                        new SqlParameter("@ttnhap", ttNhap),
                        new SqlParameter("@tttuchoi", ttTuChoi));
                    if (soDong == 0)
                        throw new Exception("Phiếu " + madexuat + " không còn ở trạng thái được sửa.");

                    ChayLenh("DELETE FROM ct_phieu_de_xuat WHERE madexuat = @ma", tran,
                        new SqlParameter("@ma", madexuat));
                }

                foreach (DataRow r in chitiet.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;
                    ChayLenh("INSERT INTO ct_phieu_de_xuat (madexuat, mahang, soluongdk, dongiadk) " +
                             "VALUES (@ma, @mahang, @sl, @gia)", tran,
                        new SqlParameter("@ma", madexuat),
                        new SqlParameter("@mahang", r["mahang"]),
                        new SqlParameter("@sl", r["soluongdk"]),
                        new SqlParameter("@gia", r["dongiadk"]));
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
        // ===================== QUẢN LÝ ĐƠN ĐỀ XUẤT =====================
        public static DataTable LayKho()
        {
            return Functions.GetDataToTableParam("SELECT makho, tenkho FROM kho ORDER BY tenkho");
        }
        // Nguồn nhập gồm cả nhà cung cấp và xưởng. Cột: ma, ten
        public static DataTable LayTatCaNguon()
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
        // Ngày đề xuất của phiếu cũ nhất (NULL nếu chưa có phiếu nào)
        public static object LayNgayDeXuatDauTien()
        {
            return Functions.ExecuteScalarParam("SELECT MIN(ngaydexuat) FROM phieu_de_xuat_nhap");
        }
        // makho / nguon / manv rỗng = tất cả. anNhap = true: không lấy phiếu nháp (ttNhap).
        // Phiếu chờ duyệt (ttChoDuyet) lên đầu, sau đó mới nhất trước.
        public static DataTable LayDanhSachDeXuat(string makho, string nguon, string manv, DateTime tu, DateTime den,
                                                  bool anNhap, string ttNhap, string ttChoDuyet)
        {
            string sql = "SELECT p.madexuat, p.ngaydexuat, " +
                         "CASE WHEN p.mancc IS NOT NULL THEN N'Nhà cung cấp: ' ELSE N'Xưởng: ' END + " +
                         "ISNULL(n.tenncc, x.tenxuong) AS tennguon, " +
                         "nl.tennv AS tennvlap, p.tongtiendk, p.trangthai, p.ngayduyet, " +
                         "nd.tennv AS tennvduyet, p.lydo " +
                         "FROM phieu_de_xuat_nhap p " +
                         "LEFT JOIN nha_cung_cap n ON p.mancc = n.mancc " +
                         "LEFT JOIN xuong_che_tac x ON p.maxuong = x.maxuong " +
                         "LEFT JOIN nhan_vien nl ON p.manvlap = nl.manv " +
                         "LEFT JOIN nhan_vien nd ON p.manvduyet = nd.manv " +
                         "WHERE (@makho = '' OR EXISTS (SELECT 1 FROM ct_phieu_de_xuat c " +
                         "       JOIN hang_hoa h ON c.mahang = h.mahang " +
                         "       WHERE c.madexuat = p.madexuat AND h.makho = @makho)) " +
                         "AND (@nguon = '' OR p.mancc = @nguon OR p.maxuong = @nguon) " +
                         "AND (@manv = '' OR p.manvlap = @manv) " +
                         "AND CAST(p.ngaydexuat AS date) BETWEEN @tu AND @den " +
                         "AND (@annhap = 0 OR p.trangthai <> @ttnhap) " +
                         "ORDER BY CASE WHEN p.trangthai = @ttcho THEN 0 ELSE 1 END, p.ngaydexuat DESC, p.madexuat DESC";
            return Functions.GetDataToTableParam(sql,
                new SqlParameter("@makho", makho ?? ""),
                new SqlParameter("@nguon", nguon ?? ""),
                new SqlParameter("@manv", manv ?? ""),
                new SqlParameter("@tu", SqlDbType.Date) { Value = tu.Date },
                new SqlParameter("@den", SqlDbType.Date) { Value = den.Date },
                new SqlParameter("@annhap", anNhap ? 1 : 0),
                new SqlParameter("@ttnhap", ttNhap),
                new SqlParameter("@ttcho", ttChoDuyet));
        }
        // Duyệt / từ chối: chỉ cập nhật khi phiếu còn ttChoDuyet. Trả về số dòng cập nhật.
        public static int CapNhatKetQuaDuyet(string madexuat, string ttChoDuyet, string ttMoi,
                                             string manvduyet, string lydo)
        {
            object kq = Functions.ExecuteScalarParam(
                "UPDATE phieu_de_xuat_nhap SET trangthai = @moi, ngayduyet = GETDATE(), " +
                "manvduyet = @nv, lydo = @lydo " +
                "WHERE madexuat = @ma AND trangthai = @cho; " +
                "SELECT @@ROWCOUNT;",
                new SqlParameter("@moi", ttMoi),
                new SqlParameter("@nv", manvduyet),
                new SqlParameter("@lydo", string.IsNullOrEmpty(lydo) ? (object)DBNull.Value : lydo),
                new SqlParameter("@ma", madexuat),
                new SqlParameter("@cho", ttChoDuyet));
            return Convert.ToInt32(kq);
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