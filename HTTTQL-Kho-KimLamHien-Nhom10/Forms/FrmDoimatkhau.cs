using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmDoimatkhau : Form
    {
        private const string ANH_AN = "login5.jpg";    // mật khẩu đang ẩn
        private const string ANH_HIEN = "login.jpg";   // mật khẩu đang hiện
        private string tenDangNhap;
        private Image imgAn, imgHien;
        public FrmDoimatkhau() : this(session.TenDangNhap, false)
        {
        }
        public FrmDoimatkhau(string tenDangNhap) : this(tenDangNhap, false)
        {
        }
        public FrmDoimatkhau(string tenDangNhap, bool batBuoc)
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            this.tenDangNhap = tenDangNhap;
            this.ControlBox = !batBuoc;
        }
        private void FrmDoimatkhau_Load(object sender, EventArgs e)
        {
            this.BackgroundImage = NapAnh("login4.png");
            this.BackgroundImageLayout = ImageLayout.Stretch;
            picDesign.Image = NapAnh("login3.png");
            picButton.Image = NapAnh("logo.jpg");

            imgAn = NapAnh(ANH_AN);
            imgHien = NapAnh(ANH_HIEN);
            pic1.Image = imgAn;
            pic2.Image = imgAn;
            pic3.Image = imgAn;
            pic1.Cursor = Cursors.Hand;
            pic2.Cursor = Cursors.Hand;
            pic3.Cursor = Cursors.Hand;

            txtDangnhap.Text = tenDangNhap;
            txtDangnhap.Enabled = false;

            txtMatkhau.UseSystemPasswordChar = true;
            txtMatkhaumoi.UseSystemPasswordChar = true;
            txtNhaplaiMK.UseSystemPasswordChar = true;
            pic1.Click += (s, ev) => DoiHienAn(pic1, txtMatkhau);
            pic2.Click += (s, ev) => DoiHienAn(pic2, txtMatkhaumoi);
            pic3.Click += (s, ev) => DoiHienAn(pic3, txtNhaplaiMK);
            txtMatkhaumoi.TextChanged += (s, ev) => CapNhatTieuChi();
            txtNhaplaiMK.TextChanged += (s, ev) => CapNhatTieuChi();
            // 5 dòng tiêu chí (lblThongbao là dòng "trùng khớp", label7 là tiêu đề nên không đụng)
            lblTieuchi1.Text = "Mật khẩu phải có ít nhất một chữ số";
            lblTieuchi2.Text = "Mật khẩu phải có ít nhất 6 kí tự";
            lblTieuchi3.Text = "Mật khẩu phải có ít nhất một chữ in hoa";
            lblTieuchi4.Text = "Mật khẩu phải có ít nhất một kí tự đặc biệt";
            lblThongbao.Text = "Mật khẩu trùng khớp";
            this.AcceptButton = btnXacnhan;

            txtMatkhau.Focus();
        }
        private Image NapAnh(string ten)
        {
            string duongDan = Path.Combine(Application.StartupPath, "Images", "Login", ten);
            if (!File.Exists(duongDan)) return null;
            using (Image img = Image.FromFile(duongDan))
            {
                return new Bitmap(img);   // copy để không khóa file
            }
        }

        private void DoiHienAn(PictureBox pic, Guna.UI2.WinForms.Guna2TextBox txt)
        {
            txt.UseSystemPasswordChar = !txt.UseSystemPasswordChar;
            pic.Image = txt.UseSystemPasswordChar ? imgAn : imgHien;
        }

        // Thứ tự: số, 6 ký tự, chữ in hoa, ký tự đặc biệt, trùng khớp
        private void CapNhatTieuChi()
        {
            bool[] tc = NguoidungBLL.KiemTraTieuChi(txtMatkhaumoi.Text, txtNhaplaiMK.Text);
            bool trong = txtMatkhaumoi.Text == "" && txtNhaplaiMK.Text == "";

            Label[] nhan = { lblTieuchi1, lblTieuchi2, lblTieuchi3, lblTieuchi4, lblThongbao };
            for (int i = 0; i < nhan.Length; i++)
            {
                if (trong) nhan[i].ForeColor = Color.DimGray;
                else nhan[i].ForeColor = tc[i] ? Color.Green : Color.Firebrick;
            }
        }
        private void btnXacnhan_Click(object sender, EventArgs e)
        {
            try
            {
                NguoidungBLL.DoiMatKhau(tenDangNhap, txtMatkhau.Text, txtMatkhaumoi.Text, txtNhaplaiMK.Text);
                MessageBox.Show("Đổi mật khẩu thành công.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
        }
    }
}
