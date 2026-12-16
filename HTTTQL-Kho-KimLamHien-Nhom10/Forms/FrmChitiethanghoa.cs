using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmChitiethanghoa : Form
    {
        private const decimal MUC_TON_TOI_THIEU_MAC_DINH = 5m;
        private string cheDo;          // XEM | SUA
        private string maHang;
        private string anhMoi = "";

        public FrmChitiethanghoa() : this("XEM", "")
        {
        }

        public FrmChitiethanghoa(string cheDo, string maHang)
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.cheDo = cheDo;
            this.maHang = maHang;
        }

        private void FrmChitiethanghoa_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            CauHinhNumeric();
            numMuctontoithieu.Value = MUC_TON_TOI_THIEU_MAC_DINH;

            if (!string.IsNullOrWhiteSpace(maHang))
            {
                try
                {
                    HienThiThongTin();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.Close();
                    return;
                }
            }

            ApplyMode();
        }

        private void CauHinhNumeric()
        {
            CauHinhMotNumeric(numTonkho, 0m, 9_999_999m);
            CauHinhMotNumeric(numGiavon, 0m, 99_999_999_999m);
            CauHinhMotNumeric(numGiaban, 0m, 99_999_999_999m);
            CauHinhMotNumeric(numMuctontoithieu, 0m, 9_999_999m);
        }

        private static void CauHinhMotNumeric(Guna.UI2.WinForms.Guna2NumericUpDown num, decimal min, decimal max)
        {
            num.Minimum = min;
            num.Maximum = max;
            num.DecimalPlaces = 0;
            num.Increment = 1m;
            num.ThousandsSeparator = true;

            // Giữ chữ và viền rõ ràng khi ở chế độ chỉ xem (Enabled = false)
            num.DisabledState.FillColor = Color.FromArgb(245, 245, 245);
            num.DisabledState.ForeColor = Color.FromArgb(32, 32, 32);
            num.DisabledState.BorderColor = Color.DarkGoldenrod;
            num.DisabledState.UpDownButtonFillColor = Color.DarkGray;
            num.DisabledState.UpDownButtonForeColor = Color.White;
        }
        private void HienThiThongTin()
        {
            DataRow r = HanghoaBLL.LayChiTiet(maHang).Rows[0];

            txtTenhang.Text = Convert.ToString(r["tenhang"]);
            txtDVT.Text = Convert.ToString(r["dvt"]);
            txtLoaihang.Text = Convert.ToString(r["tenloai"]);
            txtTrangthai.Text = HanghoaBLL.TenTrangThai(Convert.ToString(r["trangthai"]));

            decimal tonKho = r["soluongton"] == DBNull.Value ? 0m : Convert.ToDecimal(r["soluongton"]);
            decimal giaVonFallback = r["giavon"] == DBNull.Value ? 0m : Convert.ToDecimal(r["giavon"]);
            decimal giaBanFallback = r["giaban"] == DBNull.Value ? 0m : Convert.ToDecimal(r["giaban"]);
            decimal nguongTon = r["nguongton"] == DBNull.Value ? 0m : Convert.ToDecimal(r["nguongton"]);
            if (nguongTon <= 0m) nguongTon = MUC_TON_TOI_THIEU_MAC_DINH;

            string maLoai = Convert.ToString(r["maloai"]);
            string moTa = r["mota"] == DBNull.Value ? "" : Convert.ToString(r["mota"]);

            decimal giaVon = LayGiaVonTuPhieuNhap(maHang, giaVonFallback);
            decimal giaBan = LayGiaBanTuLichSuGia(maHang, maLoai, moTa, giaBanFallback);

            DatSo(numTonkho, tonKho);
            DatSo(numGiaban, giaBan);
            DatSo(numGiavon, giaVon);
            DatSo(numMuctontoithieu, nguongTon);

            rtbMota.Text = moTa;

            picBia.Image = null;
            string duongDan = HanghoaBLL.TimFileAnh(r["anhbia"] == DBNull.Value ? "" : Convert.ToString(r["anhbia"]));
            if (duongDan != "")
            {
                using (Image img = Image.FromFile(duongDan))
                {
                    picBia.Image = new Bitmap(img);   // copy để không khóa file
                }
                picBia.SizeMode = PictureBoxSizeMode.Zoom;
            }
        }

        // Tham chiếu đơn giá nhập gần nhất từ phiếu nhập kho (không tính phiếu đã hủy)
        private static decimal LayGiaVonTuPhieuNhap(string mahang, decimal fallback)
        {
            string sql = "SELECT TOP 1 ISNULL(c.dongianhap, 0) AS dongianhap " +
                         "FROM ct_phieu_nhap c " +
                         "JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                         "WHERE c.mahang = @ma AND ISNULL(p.trangthai, N'') <> N'Đã hủy' " +
                         "ORDER BY p.ngaynhap DESC, p.maphieunhap DESC";
            DataTable dt = Functions.GetDataToTableParam(sql, new SqlParameter("@ma", mahang));
            if (dt.Rows.Count > 0)
            {
                decimal donGiaNhap = Convert.ToDecimal(dt.Rows[0]["dongianhap"]);
                if (donGiaNhap > 0m) return donGiaNhap;
            }
            return fallback;
        }

        // Tham chiếu lịch sử giá vốn (bảng gia) mới nhất của loại hàng để nhân trọng lượng + tiền công
        private static decimal LayGiaBanTuLichSuGia(string mahang, string maloai, string mota, decimal fallback)
        {
            decimal giaBanLoai = 0m;
            if (!string.IsNullOrWhiteSpace(maloai))
            {
                string sqlGiaHienHanh = "SELECT TOP 1 ISNULL(giaban, 0) AS giaban, " +
                                        "ISNULL(giatt, 0) AS giatt, ISNULL(loinhuan, 0) AS loinhuan " +
                                        "FROM gia WHERE maloai = @maloai AND ngaythaydoi <= GETDATE() " +
                                        "ORDER BY ngaythaydoi DESC, magia DESC";
                DataTable dtGia = Functions.GetDataToTableParam(sqlGiaHienHanh, new SqlParameter("@maloai", maloai));
                if (dtGia.Rows.Count == 0)
                {
                    string sqlGiaMoiNhat = "SELECT TOP 1 ISNULL(giaban, 0) AS giaban, " +
                                           "ISNULL(giatt, 0) AS giatt, ISNULL(loinhuan, 0) AS loinhuan " +
                                           "FROM gia WHERE maloai = @maloai " +
                                           "ORDER BY ngaythaydoi DESC, magia DESC";
                    dtGia = Functions.GetDataToTableParam(sqlGiaMoiNhat, new SqlParameter("@maloai", maloai));
                }

                if (dtGia.Rows.Count > 0)
                {
                    DataRow rg = dtGia.Rows[0];
                    decimal gb = Convert.ToDecimal(rg["giaban"]);
                    decimal gtt = Convert.ToDecimal(rg["giatt"]);
                    decimal ln = Convert.ToDecimal(rg["loinhuan"]);
                    giaBanLoai = gb > 0m ? gb : GiaBLL.TinhGiaBan(gtt, ln);
                }
            }

            if (giaBanLoai <= 0m) return fallback;

            decimal tl = 0m;
            decimal tienCong = 0m;
            string sqlNhap = "SELECT TOP 1 ISNULL(c.tl_sp, 0) AS tl_sp, ISNULL(c.tiencong, 0) AS tiencong " +
                             "FROM ct_phieu_nhap c " +
                             "JOIN phieu_nhap_kho p ON c.maphieunhap = p.maphieunhap " +
                             "WHERE c.mahang = @ma AND ISNULL(p.trangthai, N'') <> N'Đã hủy' " +
                             "ORDER BY p.ngaynhap DESC, p.maphieunhap DESC";
            DataTable dtNhap = Functions.GetDataToTableParam(sqlNhap, new SqlParameter("@ma", mahang));
            if (dtNhap.Rows.Count > 0)
            {
                tl = Convert.ToDecimal(dtNhap.Rows[0]["tl_sp"]);
                tienCong = Convert.ToDecimal(dtNhap.Rows[0]["tiencong"]);
            }

            if (tl <= 0m)
            {
                tl = Functions.ParseValueFromMota(mota, "Tổng:");
                if (dtNhap.Rows.Count == 0) tienCong = 0m;
            }
            if (tl <= 0m) tl = 1m;

            return Math.Round(giaBanLoai * tl + tienCong, 0, MidpointRounding.AwayFromZero);
        }

        // Gán giá trị không vượt khoảng cho phép của ô số
        private void DatSo(Guna.UI2.WinForms.Guna2NumericUpDown num, decimal v)
        {
            num.Value = Math.Max(num.Minimum, Math.Min(num.Maximum, v));
        }

        private bool LaCheDoSua()
        {
            return string.Equals((cheDo ?? "").Trim(), "SUA", StringComparison.OrdinalIgnoreCase);
        }

        // Xem: khóa hết. Sửa: chỉ mở mức tồn tối thiểu và ảnh bìa.
        private void ApplyMode()
        {
            txtTenhang.Enabled = false;
            txtDVT.Enabled = false;
            txtLoaihang.Enabled = false;
            txtTrangthai.Enabled = false;
            numTonkho.Enabled = false;
            numGiaban.Enabled = false;
            numGiavon.Enabled = false;
            rtbMota.ReadOnly = true;

            bool sua = LaCheDoSua() && !string.IsNullOrWhiteSpace(maHang);
            numMuctontoithieu.Enabled = sua;
            btnChonanh.Enabled = sua;
            btnLuu.Enabled = sua;
            this.Text = sua ? "Sửa thông tin sản phẩm" : "Xem thông tin sản phẩm";
        }
        private void btnChonanh_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn ảnh sản phẩm";
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                ofd.Multiselect = false;
                if (ofd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    using (Image img = Image.FromFile(ofd.FileName))
                    {
                        picBia.Image = new Bitmap(img);
                    }
                    picBia.SizeMode = PictureBoxSizeMode.Zoom;
                    anhMoi = ofd.FileName;
                }
                catch
                {
                    MessageBox.Show("File đã chọn không phải ảnh hợp lệ.", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            try
            {
                this.ValidateChildren();
                HanghoaBLL.CapNhatChiTiet(maHang, numMuctontoithieu.Value, anhMoi);
                MessageBox.Show("Lưu thông tin thành công!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            if (LaCheDoSua() &&
                MessageBox.Show("Dữ liệu chưa được lưu! Bạn chắc chắn muốn thoát?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            this.Close();
        }

        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            btnHuy_Click(sender, e);
        }
    }
}
