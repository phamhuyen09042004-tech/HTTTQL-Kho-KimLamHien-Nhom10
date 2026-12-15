using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmThemloaihang : Form
    {
        public string MaLoaiMoi = "";
        public string TenLoaiMoi = "";

        private bool daLuu = false;

        public FrmThemloaihang()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }

        private void FrmThemloaihang_Load(object sender, EventArgs e)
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
            }
            pic1.SizeMode = PictureBoxSizeMode.Zoom;

            // Chỉ Quản lý kho và Giám đốc được thêm loại hàng
            if (!(session.LaQuanLyKho() || session.LaGiamDoc()))
            {
                MessageBox.Show("Chỉ Quản lý kho và Giám đốc được thêm loại hàng.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                daLuu = true;   // đóng luôn, không hỏi
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            // Mã loại do hệ thống tự sinh, chỉ để xem
            txtMaloai.ReadOnly = true;
            txtMaloai.Text = SinhMaLoai();
            txtTenloai.MaxLength = 100;

            this.FormClosing -= FrmThemloaihang_FormClosing;
            this.FormClosing += FrmThemloaihang_FormClosing;

            this.ActiveControl = txtTenloai;
        }

        // Mã loại mới: LH01, LH02... (lấy số lớn nhất + 1, so theo số chứ không theo chuỗi)
        private string SinhMaLoai()
        {
            try
            {
                string sql = @"SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(maloai, 3, 10) AS INT)), 0)
                               FROM loai_hang WHERE maloai LIKE 'LH%'";
                int so = Convert.ToInt32(Functions.ExecuteScalarParam(sql) ?? 0);
                return "LH" + (so + 1).ToString("D2");
            }
            catch
            {
                return "LH01";
            }
        }

        // Tên loại đã có chưa (không phân biệt hoa thường, bỏ khoảng trắng 2 đầu)
        private bool TenLoaiDaCo(string tenLoai)
        {
            string sql = "SELECT COUNT(*) FROM loai_hang WHERE LTRIM(RTRIM(tenloai)) = @ten";
            object kq = Functions.ExecuteScalarParam(sql, new SqlParameter("@ten", tenLoai));
            return Convert.ToInt32(kq ?? 0) > 0;
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            string tenLoai = txtTenloai.Text.Trim();
            if (string.IsNullOrEmpty(tenLoai))
            {
                MessageBox.Show("Vui lòng nhập tên loại hàng!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTenloai.Focus();
                return;
            }

            try
            {
                if (TenLoaiDaCo(tenLoai))
                {
                    MessageBox.Show("Loại hàng \"" + tenLoai + "\" đã tồn tại, vui lòng nhập tên khác!", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtTenloai.Focus();
                    txtTenloai.SelectAll();
                    return;
                }

                // Sinh lại mã ngay lúc lưu, phòng khi người khác vừa thêm loại hàng
                string maLoai = SinhMaLoai();
                string sql = @"INSERT INTO loai_hang (maloai, tenloai, trangthai)
                               VALUES (@maloai, @tenloai, N'Hoạt động')";
                Functions.ExecuteNonQueryParam(sql,
                    new SqlParameter("@maloai", maLoai),
                    new SqlParameter("@tenloai", tenLoai));

                MaLoaiMoi = maLoai;
                TenLoaiMoi = tenLoai;
                txtMaloai.Text = maLoai;

                MessageBox.Show("Thêm loại hàng thành công!\nMã loại: " + maLoai, "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                daLuu = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lưu dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();   // hỏi xác nhận trong FormClosing
        }

        // Bấm Hủy hoặc dấu X: đã nhập tên mà chưa lưu thì hỏi lại
        private void FrmThemloaihang_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (daLuu || string.IsNullOrEmpty(txtTenloai.Text.Trim())) return;

            if (MessageBox.Show("Dữ liệu đã nhập chưa được lưu. Bạn có muốn hủy không?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            this.DialogResult = DialogResult.Cancel;
        }
    }
}