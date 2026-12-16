using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmLogin : Form
    {
        // Nếu icon bị ngược (mắt gạch lúc hiện) thì đổi chỗ 2 tên file này
        private const string ANH_AN = "login5.jpg";    // mật khẩu đang ẩn
        private const string ANH_HIEN = "login.jpg";   // mật khẩu đang hiện
        private const string TB_QUEN = "Quên mật khẩu? Vui lòng liên hệ Giám đốc để được cấp lại.";

        private Image imgAn, imgHien;
        public FrmLogin()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            this.Resize += (s, ev) => CanIconMatKhau();
        }
        private void FrmLogin_Load(object sender, EventArgs e)
        {
            piclogo.Image = NapAnh("login1.png");
            picButton.Image = NapAnh("logo.jpg");
            picDesign.Image = NapAnh("login3.png");
            this.BackgroundImage = NapAnh("login4.png");
            this.BackgroundImageLayout = ImageLayout.Stretch;

            imgAn = NapAnh(ANH_AN);
            imgHien = NapAnh(ANH_HIEN);
            picShow.Image = imgAn;
            picShow.Cursor = Cursors.Hand;

            txtDangnhap.PlaceholderText = "Nhập tên đăng nhập";
            txtMatkhau.PlaceholderText = "Nhập mật khẩu";
            txtMatkhau.UseSystemPasswordChar = true;

            lblThongbao.ForeColor = Color.DimGray;
            lblThongbao.Text = TB_QUEN;
            txtDangnhap.Focus();
            this.AcceptButton = btnDangnhap;
            CanIconMatKhau();
        }

        private void CanIconMatKhau()
        {
            if (picShow == null || txtMatkhau == null) return;
            picShow.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            picShow.Dock = DockStyle.None;
            picShow.SizeMode = PictureBoxSizeMode.StretchImage;
            picShow.Size = new Size(36, 36);
            picShow.Location = new Point(
                txtMatkhau.Right - picShow.Width - 10,
                txtMatkhau.Top + (txtMatkhau.Height - picShow.Height) / 2);
            picShow.BackColor = Color.White;
            picShow.BringToFront();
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
        private void btnDangnhap_Click(object sender, EventArgs e)
        {
            if (txtDangnhap.Text.Trim().Length == 0)
            {
                MessageBox.Show("Bạn phải nhập tên đăng nhập!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtDangnhap.Focus();
                return;
            }
            if (txtMatkhau.Text.Length == 0)
            {
                MessageBox.Show("Bạn phải nhập mật khẩu!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtMatkhau.Focus();
                return;
            }

            try
            {
                bool phaiDoiMK = NguoidungBLL.DangNhap(txtDangnhap.Text, txtMatkhau.Text);

                if (phaiDoiMK)
                {
                    MessageBox.Show("Đây là lần đăng nhập đầu tiên.\n" +
                                    "Vui lòng đổi mật khẩu trước khi vào hệ thống.",
                                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    string tenDN = session.TenDangNhap;
                    DialogResult kq;
                    using (FrmDoimatkhau f = new FrmDoimatkhau(tenDN, true))
                    {
                        this.Hide();
                        kq = f.ShowDialog();
                        this.Show();
                    }

                    session.Dangxuat();   // dù đổi hay không đều phải đăng nhập lại
                    ResetValue();
                    if (kq == DialogResult.OK)
                    {
                        txtDangnhap.Text = tenDN;   // điền sẵn tên, chỉ cần nhập mật khẩu mới
                        txtMatkhau.Focus();
                        lblThongbao.ForeColor = Color.Green;
                        lblThongbao.Text = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại bằng mật khẩu mới.";
                    }
                    return;
                }

                Form frm = TaoGiaoDien();
                if (frm == null)
                {
                    MessageBox.Show("Chức vụ không hợp lệ!", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    session.Dangxuat();
                    ResetValue();
                    return;
                }

                // Dashboard đóng (đăng xuất hoặc bấm X) thì hiện lại đăng nhập, ô trống
                frm.FormClosed += (s, args) =>
                {
                    session.Dangxuat();
                    this.Show();
                    CanIconMatKhau();
                    this.Invalidate(true);
                    this.Update();
                    ResetValue();
                };

                lblThongbao.ForeColor = Color.DimGray;
                lblThongbao.Text = TB_QUEN;
                this.Hide();
                frm.Show();
            }
            catch (Exception ex)
            {
                lblThongbao.ForeColor = Color.Red;
                lblThongbao.Text = ex.Message;
                lblThongbao.Visible = true;
                lblThongbao.BringToFront();
                txtMatkhau.Text = "";
                txtMatkhau.Focus();
            }
        }

        private Form TaoGiaoDien()
        {
            string chucvu = session.Chucvu;
            switch (chucvu)
            {
                case "Giám đốc":
                    return new FrmGiaodienadmin();
                case "Quản lý kho":
                    return new FrmGiaodienquanlykho();
                case "Nhân viên kế toán":
                case "Kế toán":
                    return new FrmGiaodienKT();
                case "Nhân viên bán hàng":
                case "Nhân viên thu ngân":
                    return new FrmGiaodienbanhang();
                default:
                    return null;
            }
        }
        private void ResetValue()
        {
            txtDangnhap.Text = "";
            txtMatkhau.Text = "";
            txtMatkhau.UseSystemPasswordChar = true;
            picShow.Image = imgAn;
            txtDangnhap.Focus();
        }

        private void picShow_Click(object sender, EventArgs e)
        {
            txtMatkhau.UseSystemPasswordChar = !txtMatkhau.UseSystemPasswordChar;
            picShow.Image = txtMatkhau.UseSystemPasswordChar ? imgAn : imgHien;
        }
    }
}
