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