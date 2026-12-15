using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmCapnhatgia : Form
    {
        private string maLoaiDangChon = "";
        private bool dangNap = false;
        private ErrorProvider errorProvider = new ErrorProvider();
        public FrmCapnhatgia()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmCapnhatgia_Load(object sender, EventArgs e)
        {
            btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            try
            {
                dangNap = true;
                lstLoaihang.DataSource = GiaBLL.LayLoaiHang();
                lstLoaihang.DisplayMember = "tenloai";
                lstLoaihang.ValueMember = "maloai";
                lstLoaihang.SelectedIndex = -1;
                dangNap = false;
            }
            catch (Exception ex)
            {
                dangNap = false;
                MessageBox.Show("Không tải được danh sách loại hàng: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            DatChuaChon("Chưa chọn");
            XoaVungNhapGia();
        }

        private void lstLoaihang_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangNap) return;

            if (lstLoaihang.SelectedIndex == -1 || lstLoaihang.SelectedValue == null
                || lstLoaihang.SelectedValue is DataRowView)
            {
                maLoaiDangChon = "";
                DatChuaChon("Chưa chọn");
                XoaVungNhapGia();
                return;
            }

            maLoaiDangChon = Convert.ToString(lstLoaihang.SelectedValue);
            HienThiGiaHienTai();
            XoaVungNhapGia();
        }
        private void DatChuaChon(string chu)
        {
            lblGiaTTnow.Text = "Giá thị trường hiện tại: " + chu;
            lblGiabannow.Text = "Giá bán hiện tại: " + chu;
            lblLNnow.Text = "Lợi nhuận hiện tại: " + chu;
            lblThoigian.Text = "Cập nhật lúc: " + chu;
            lblCanhbaogia.Visible = false;
        }

        private void HienThiGiaHienTai()
        {
            try
            {
                DataTable dt = GiaBLL.LayGiaHienTai(maLoaiDangChon);
                if (dt.Rows.Count == 0)
                {
                    DatChuaChon("Chưa có dữ liệu");
                    return;
                }

                DataRow r = dt.Rows[0];
                decimal giatt = Convert.ToDecimal(r["giatt"]);
                decimal giaban = Convert.ToDecimal(r["giaban"]);
                decimal loinhuan = Convert.ToDecimal(r["loinhuan"]);
                DateTime ngay = Convert.ToDateTime(r["ngaythaydoi"]);

                lblGiaTTnow.Text = "Giá thị trường hiện tại: " + giatt.ToString("N0") + " VNĐ/chỉ";
                lblGiabannow.Text = "Giá bán hiện tại: " + giaban.ToString("N0") + " VNĐ/chỉ";
                lblLNnow.Text = "Lợi nhuận hiện tại: " + (loinhuan * 100).ToString("N1") + "%";
                lblThoigian.Text = "Cập nhật lúc: " + ngay.ToString("dd/MM/yyyy HH:mm");

                bool daCapNhat = GiaBLL.DaCapNhatHomNay(maLoaiDangChon);
                lblCanhbaogia.Visible = !daCapNhat;
                if (!daCapNhat)
                    lblCanhbaogia.Text = "⚠ Chưa cập nhật giá hôm nay. Đang dùng giá từ " + ngay.ToString("dd/MM/yyyy HH:mm");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được giá hiện tại: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtGiamoi_TextChanged(object sender, EventArgs e)
        {
            TinhVaHienThiGiaBan();
        }

        private void txtLoinhuanmoi_TextChanged(object sender, EventArgs e)
        {
            TinhVaHienThiGiaBan();
        }
        private void TinhVaHienThiGiaBan()
        {
            errorProvider.SetError(txtGiamoi, "");
            errorProvider.SetError(txtLoinhuanmoi, "");
            lblTongtien.Text = "GIÁ BÁN:";

            decimal giatt, loinhuan;
            string loiGia = GiaBLL.KiemTraGiaTT(txtGiamoi.Text, out giatt);
            if (loiGia != "")
            {
                if (txtGiamoi.Text.Trim() != "") errorProvider.SetError(txtGiamoi, loiGia);
                return;
            }

            string loiLN = GiaBLL.KiemTraLoiNhuan(txtLoinhuanmoi.Text, out loinhuan);
            if (loiLN != "")
            {
                if (txtLoinhuanmoi.Text.Trim() != "") errorProvider.SetError(txtLoinhuanmoi, loiLN);
                return;
            }

            lblTongtien.Text = "GIÁ BÁN:   " + GiaBLL.TinhGiaBan(giatt, loinhuan).ToString("N0") + " VNĐ/chỉ";
        }

        private void XoaVungNhapGia()
        {
            txtGiamoi.Text = "";
            txtLoinhuanmoi.Text = "";
            lblTongtien.Text = "GIÁ BÁN:";
            errorProvider.SetError(txtGiamoi, "");
            errorProvider.SetError(txtLoinhuanmoi, "");
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            try
            {
                GiaBLL.LuuGiaMoi(maLoaiDangChon, txtGiamoi.Text, txtLoinhuanmoi.Text);

                MessageBox.Show("Cập nhật giá thành công!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                HienThiGiaHienTai();
                XoaVungNhapGia();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            XoaVungNhapGia();
        }

        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void lstLoaihang_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            ListBox lb = (ListBox)sender;
            string text = lb.GetItemText(lb.Items[e.Index]);
            bool chon = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color nen = chon ? Color.DarkGoldenrod : Color.White;
            Color chu = chon ? Color.White : Color.FromArgb(64, 64, 64);

            using (SolidBrush b = new SolidBrush(nen))
                e.Graphics.FillRectangle(b, e.Bounds);

            using (Pen pen = new Pen(Color.FromArgb(240, 240, 240), 1))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            using (Font font = new Font("Segoe UI Semibold", 12f, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(chu))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = StringAlignment.Near;
                Rectangle rect = e.Bounds;
                rect.X += 15;
                e.Graphics.DrawString(text, font, b, rect, sf);
            }
        }
    }
}
