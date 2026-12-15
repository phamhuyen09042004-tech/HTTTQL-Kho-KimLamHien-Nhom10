using System;
using System.Collections.Generic;
using System.Data;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.DAL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.BLL
{
    internal class YeucaukiemkeBLL
    {
        // Yêu cầu của giám đốc, quản lý kho chưa kiểm
        public const string TT_CHOKIEMKE = "Chờ kiểm kê";
        // Mã kho trong CSDL
        public const string KHO_VANG = "KHO_B02";
        public const string KHO_BAC = "KHO_B01";
        // Độ dài tối đa cột ghichu
        public const int GHICHU_TOIDA = 500;

        public static bool LaYeuCau(string trangthai)
        {
            return trangthai == TT_CHOKIEMKE;
        }

        // ===================== GIÁM ĐỐC TẠO YÊU CẦU =====================
        public static DataTable LayKhoHoatDong()
        {
            return YeucaukiemkeDAL.LayKhoHoatDong();
        }
        public static DataTable LayNguoiLap()
        {
            return YeucaukiemkeDAL.LayNhanVien(session.MaNhanVien ?? "");
        }
        public static DataTable LayPhieuChuaHoanTat(string makho)
        {
            return YeucaukiemkeDAL.LayPhieuChuaHoanTat(makho, KiemkeBLL.TT_HOANTAT);
        }
        // Trả về mã phiếu yêu cầu vừa tạo
        public static string TaoYeuCau(string makho, string ghichu)
        {
            if (!session.DaDangnhap())
                throw new Exception("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.");
            if (!session.LaGiamDoc())
                throw new Exception("Chỉ Giám đốc được tạo yêu cầu kiểm kê.");
            if (string.IsNullOrWhiteSpace(makho))
                throw new Exception("Vui lòng chọn kho cần kiểm kê!");
            ghichu = (ghichu ?? "").Trim();
            if (ghichu.Length > GHICHU_TOIDA)
                throw new Exception("Ghi chú tối đa " + GHICHU_TOIDA + " ký tự!");

            string ma = YeucaukiemkeDAL.TaoYeuCau(makho, session.MaNhanVien, DateTime.Now, ghichu,
                                                  TT_CHOKIEMKE, KiemkeBLL.TT_HOANTAT);
            if (ma == "")
                throw new Exception("Kho này đang có đợt kiểm kê chưa hoàn tất, không thể tạo yêu cầu mới.\n\n" +
                                    MoTaPhieuDangDo(LayPhieuChuaHoanTat(makho)));
            return ma;
        }

        // ===================== QUẢN LÝ KHO CHỌN KHO =====================
        // Kho chỉ có đúng 1 phiếu dở và đó là yêu cầu "Chờ kiểm kê" thì vẫn được kiểm kê (theo yêu cầu đó).
        // Còn phiếu dở khác (vd. "Chờ xử lý") thì phải hoàn tất trước.
        public static bool DuocKiemKe(DataTable phieuDangDo)
        {
            if (phieuDangDo == null || phieuDangDo.Rows.Count == 0) return true;
            foreach (DataRow r in phieuDangDo.Rows)
                if (!LaYeuCau(Convert.ToString(r["trangthai"]))) return false;
            return phieuDangDo.Rows.Count == 1;
        }
        // Phiếu yêu cầu đang chờ của kho (null nếu không có)
        public static DataRow LayYeuCauCuaKho(DataTable phieuDangDo)
        {
            if (phieuDangDo == null) return null;
            foreach (DataRow r in phieuDangDo.Rows)
                if (LaYeuCau(Convert.ToString(r["trangthai"]))) return r;
            return null;
        }
        public static DataTable LayYeuCauDangCho()
        {
            return YeucaukiemkeDAL.LayYeuCauDangCho(TT_CHOKIEMKE);
        }

        // "• PKK001 (Chờ xử lý) - Ngày: 01/01/2026 08:00 - Người thực hiện: Nguyễn A (NV01)"
        // Có ghi chú thì thêm dòng "   Ghi chú: ..."
        public static string MoTaPhieu(DataRow r, string nhanNguoi)
        {
            string ten = Convert.ToString(r["tennv"]);
            string manv = Convert.ToString(r["manv"]);
            string nguoi = ten == "" ? manv : ten + " (" + manv + ")";
            string ghichu = Convert.ToString(r["ghichu"]).Trim();
            return "• " + r["maphieukiemke"] + " (" + r["trangthai"] + ") - Ngày: " +
                   Convert.ToDateTime(r["ngaykiemke"]).ToString("dd/MM/yyyy HH:mm") +
                   " - " + nhanNguoi + ": " + nguoi +
                   (ghichu == "" ? "" : Environment.NewLine + "   Ghi chú: " + ghichu);
        }
        public static string MoTaPhieuDangDo(DataTable dt)
        {
            List<string> dong = new List<string>();
            foreach (DataRow r in dt.Rows)
                dong.Add(MoTaPhieu(r, LaYeuCau(Convert.ToString(r["trangthai"])) ? "Người yêu cầu" : "Người thực hiện"));
            return string.Join(Environment.NewLine, dong);
        }
    }
}