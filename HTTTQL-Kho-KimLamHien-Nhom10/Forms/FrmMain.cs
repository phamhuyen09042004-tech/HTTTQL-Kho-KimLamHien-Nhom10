using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmMain : Form
    {
        public FrmMain()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            this.Resize += (s, ev) => AlignControls();
        }

        private void FrmMain_Load(object sender, EventArgs e)
        {
            // Gán icon góc trái Form từ thư mục Images
            Class.Functions.Ketnoi();
            this.BackgroundImage = Image.FromFile(Application.StartupPath + @"\Images\Login\login2.png");
            this.BackgroundImageLayout = ImageLayout.Stretch;
            AlignControls();
        }
        private void AlignControls()
        {
            btnDangnhap.Left = (this.ClientSize.Width - btnDangnhap.Width) / 2;
            label1.Left = (this.ClientSize.Width - label1.Width) / 2;
            btnDangnhap.Top = this.ClientSize.Height - btnDangnhap.Height - 60;
            label1.Top = btnDangnhap.Top - 30;
        }
        private void btnDangnhap_Click(object sender, EventArgs e)
        {
            this.Hide();
            FrmLogin f = new FrmLogin();
            f.FormClosed += (s, ev) =>
            {
                this.Show();       // tắt form đăng nhập thì về màn hình chào
                AlignControls();
            };
            f.Show();
        }
    }
}