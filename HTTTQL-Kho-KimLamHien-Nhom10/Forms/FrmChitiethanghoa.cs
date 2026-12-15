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
        private string cheDo;          // XEM | SUA
        private string maHang;
        private string anhMoi = "";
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

            // Giới hạn NumericUpDown
            numTonkho.Minimum = 0; numTonkho.Maximum = 9_999_999;
            numGiavon.Minimum = 0; numGiavon.Maximum = 999_999_999;
            numGiaban.Minimum = 0; numGiaban.Maximum = 999_999_999;
            numMuctontoithieu.Minimum = 0; numMuctontoithieu.Maximum = 9_999_999;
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

            ApplyMode();
        }
        private void HienThiThongTin()
        {
            DataRow r = HanghoaBLL.LayChiTiet(maHang).Rows[0];

            txtTenhang.Text = Convert.ToString(r["tenhang"]);
            txtDVT.Text = Convert.ToString(r["dvt"]);
            txtLoaihang.Text = Convert.ToString(r["tenloai"]);
            txtTrangthai.Text = HanghoaBLL.TenTrangThai(Convert.ToString(r["trangthai"]));

            DatSo(numTonkho, Convert.ToDecimal(r["soluongton"]));
            DatSo(numGiaban, Convert.ToDecimal(r["giaban"]));
            DatSo(numGiavon, Convert.ToDecimal(r["giavon"]));
            DatSo(numMuctontoithieu, Convert.ToDecimal(r["nguongton"]));

            rtbMota.Text = r["mota"] == DBNull.Value ? "" : Convert.ToString(r["mota"]);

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
        }// Gán giá trị không vượt khoảng cho phép của ô số
        private void DatSo(Guna.UI2.WinForms.Guna2NumericUpDown num, decimal v)
        {
            num.Value = Math.Max(num.Minimum, Math.Min(num.Maximum, v));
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

            bool sua = (cheDo == "SUA");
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
            if (cheDo == "SUA" &&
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
