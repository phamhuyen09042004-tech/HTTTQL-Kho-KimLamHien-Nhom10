using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    // Giám đốc gửi yêu cầu kiểm kê: lưu thành phiếu "Chờ kiểm kê" cho kho được chọn.
    // Quản lý kho thấy yêu cầu ở màn hình Chọn kho kiểm kê.
    public partial class FrmTaoyeucaukiemke : Form
    {
        public string MaPhieuVuaTao { get; private set; } = "";
        private bool dangNap = false;

        public FrmTaoyeucaukiemke()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }

        private void FrmTaoyeucaukiemke_Load(object sender, EventArgs e)
        {
            string iconPath = Path.Combine(Application.StartupPath, "Images", "Giaodien", "logo1.ico");
            if (File.Exists(iconPath))
            {
                this.ShowIcon = true;
                this.Icon = new Icon(iconPath);

                using (var bmp = new Bitmap(iconPath))
                {
                    pic1.Image = new Bitmap(bmp);
                }
                pic1.SizeMode = PictureBoxSizeMode.Zoom;
            }

            if (!session.LaGiamDoc())
            {
                MessageBox.Show("Chỉ Giám đốc được tạo yêu cầu kiểm kê.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            // Ngày yêu cầu = lúc gửi, người lập = người đang đăng nhập: chỉ để xem
            dtpThoigian.Value = DateTime.Now;
            dtpThoigian.Enabled = false;
            cboTenNV.Enabled = false;

            // Ghi chú lưu vào cột phieu_kiem_ke_kho.ghichu, quản lý kho đọc ở màn Chọn kho kiểm kê
            txtChiTiet.MaxLength = YeucaukiemkeBLL.GHICHU_TOIDA;

            cboKho.SelectedIndexChanged -= cboKho_SelectedIndexChanged;
            cboKho.SelectedIndexChanged += cboKho_SelectedIndexChanged;

            LoadNguoiLap();
            LoadDanhSachKho();
        }

        private void LoadNguoiLap()
        {
            try
            {
                DataTable dt = YeucaukiemkeBLL.LayNguoiLap();
                cboTenNV.DataSource = dt;
                cboTenNV.DisplayMember = "tennv";
                cboTenNV.ValueMember = "manv";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải thông tin người lập: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDanhSachKho()
        {
            try
            {
                dangNap = true;
                cboKho.DataSource = YeucaukiemkeBLL.LayKhoHoatDong();
                cboKho.DisplayMember = "tenkho";
                cboKho.ValueMember = "makho";
                dangNap = false;
                HienTinhTrangKho(false);
            }
            catch (Exception ex)
            {
                dangNap = false;
                MessageBox.Show("Lỗi tải danh sách kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cboKho_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangNap) return;
            HienTinhTrangKho(true);
        }

        // Kho đang có phiếu chưa hoàn tất thì khóa nút Gửi (baoLoi = true: hiện thông báo chi tiết)
        private void HienTinhTrangKho(bool baoLoi)
        {
            string makho = cboKho.SelectedValue == null ? "" : Convert.ToString(cboKho.SelectedValue);
            if (makho == "")
            {
                btnLuu.Enabled = false;
                return;
            }
            try
            {
                DataTable dt = YeucaukiemkeBLL.LayPhieuChuaHoanTat(makho);
                btnLuu.Enabled = dt.Rows.Count == 0;
                if (dt.Rows.Count > 0 && baoLoi)
                    MessageBox.Show("Kho [" + cboKho.Text + "] đang có đợt kiểm kê chưa hoàn tất, không thể gửi yêu cầu mới:\n\n" +
                                    YeucaukiemkeBLL.MoTaPhieuDangDo(dt), "Cảnh báo",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                btnLuu.Enabled = false;
                MessageBox.Show("Không kiểm tra được tình trạng kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (cboKho.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn kho cần kiểm kê!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cboKho.Focus();
                return;
            }

            string maKho = Convert.ToString(cboKho.SelectedValue);
            string tenKho = cboKho.Text;

            if (MessageBox.Show("Gửi yêu cầu kiểm kê [" + tenKho + "] cho quản lý kho?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string ma = YeucaukiemkeBLL.TaoYeuCau(maKho, txtChiTiet.Text);
                MaPhieuVuaTao = ma;
                MessageBox.Show("Đã gửi yêu cầu kiểm kê!\nMã phiếu: " + ma + "\nKho: " + tenKho +
                                "\n\nQuản lý kho sẽ thấy yêu cầu này ở màn hình Chọn kho kiểm kê.",
                                "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                HienTinhTrangKho(false);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            if (txtChiTiet.Text.Trim() != "" &&
                MessageBox.Show("Yêu cầu chưa được gửi, bạn có chắc muốn thoát không?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}