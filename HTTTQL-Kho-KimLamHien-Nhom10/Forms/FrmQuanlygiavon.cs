using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmQuanlygiavon : Form
    {
        public FrmQuanlygiavon()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }

        private void FrmQuanlygiavon_Load(object sender, EventArgs e)
        {
            string imgPath = Application.StartupPath + @"\Images\Giaodien\gd10.png";
            if (File.Exists(imgPath))
                btnQuaylai.Image = Image.FromFile(imgPath);

            // Thiết lập khoảng ngày mặc định: từ đầu tháng hiện tại đến ngày hiện tại
            DateTime today = DateTime.Today;
            dtpNgay1.Value = new DateTime(today.Year, today.Month, 1);
            dtpNgay2.Value = today;
            txtTimkiem.PlaceholderText = "Tìm theo tên loại hàng...";

            // Đăng ký sự kiện cho các nút (giữ nguyên Designer.cs)
            btnQuaylai.Click += btnQuaylai_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            btnXoaloc.Click += btnXoaloc_Click;

            LoadDuLieu();
        }

        private void LoadDuLieu(bool thongBaoKhiTrong = false)
        {
            try
            {
                DataTable dt = GiaBLL.LayLichSu(txtTimkiem.Text.Trim(), dtpNgay1.Value, dtpNgay2.Value);
                dtgridDSdon.DataSource = dt;
                dtgridDSdon.ReadOnly = true;
                dtgridDSdon.AllowUserToAddRows = false;

                if (dtgridDSdon.Columns.Contains("magia"))
                {
                    dtgridDSdon.Columns["magia"].HeaderText = "Mã bản ghi";
                    dtgridDSdon.Columns["magia"].Width = 170;
                }
                if (dtgridDSdon.Columns.Contains("tenloai"))
                {
                    dtgridDSdon.Columns["tenloai"].HeaderText = "Loại sản phẩm";
                    dtgridDSdon.Columns["tenloai"].Width = 220;
                }
                if (dtgridDSdon.Columns.Contains("giatt"))
                {
                    dtgridDSdon.Columns["giatt"].HeaderText = "Giá vốn";
                    dtgridDSdon.Columns["giatt"].DefaultCellStyle.Format = "N0";
                    dtgridDSdon.Columns["giatt"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (dtgridDSdon.Columns.Contains("giaban"))
                {
                    dtgridDSdon.Columns["giaban"].HeaderText = "Giá bán";
                    dtgridDSdon.Columns["giaban"].DefaultCellStyle.Format = "N0";
                    dtgridDSdon.Columns["giaban"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (dtgridDSdon.Columns.Contains("loinhuan"))
                {
                    dtgridDSdon.Columns["loinhuan"].HeaderText = "Tỷ lệ lợi nhuận";
                    dtgridDSdon.Columns["loinhuan"].DefaultCellStyle.Format = "P1";
                    dtgridDSdon.Columns["loinhuan"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (dtgridDSdon.Columns.Contains("ngaythaydoi"))
                {
                    dtgridDSdon.Columns["ngaythaydoi"].HeaderText = "Ngày cập nhật";
                    dtgridDSdon.Columns["ngaythaydoi"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm:ss";
                }
                if (dtgridDSdon.Columns.Contains("tennv"))
                {
                    dtgridDSdon.Columns["tennv"].HeaderText = "Người thực hiện";
                }

                dtgridDSdon.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                if (thongBaoKhiTrong && (dt == null || dt.Rows.Count == 0))
                {
                    MessageBox.Show("Không có dữ liệu phù hợp với điều kiện lọc!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Có lỗi xảy ra khi lấy dữ liệu lịch sử giá vốn: " + ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            LoadDuLieu(true);
        }

        private void btnXoaloc_Click(object sender, EventArgs e)
        {
            txtTimkiem.Text = "";
            DateTime today = DateTime.Today;
            dtpNgay1.Value = new DateTime(today.Year, today.Month, 1);
            dtpNgay2.Value = today;
            LoadDuLieu();
        }
    }
}
