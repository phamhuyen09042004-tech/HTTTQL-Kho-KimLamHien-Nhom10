using ClosedXML.Excel;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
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

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmQuanlyhanghoa : Form
    {
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        public FrmQuanlyhanghoa()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyhanghoa_Load(object sender, EventArgs e)
        {
            btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            btnTimkiem.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql4.png");
            btnXem.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql5.png");
            txtMahang.IconLeft = Image.FromFile(Application.StartupPath + @"\Images\User\ql8.png");
            btnSua.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql6.png");
            btnThem.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql3.png");
            btnKhoa.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql2.png");
            btnXuat.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql7.png");
            cboLoaihang.Height = 50;
            dtgridSp.AllowUserToAddRows = false;
            dtgridSp.ReadOnly = true;
            dtgridSp.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridSp.MultiSelect = false;
            dtgridSp.ScrollBars = ScrollBars.Vertical;

            try
            {
                dangDatGiaTri = true;
                cboLoaihang.DisplayMember = "tenloai";
                cboLoaihang.ValueMember = "maloai";
                cboLoaihang.DataSource = HanghoaBLL.LayLoaiHangCombo();
                cboLoaihang.SelectedIndex = 0;
                dangDatGiaTri = false;
            }
            catch (Exception ex)
            {
                dangDatGiaTri = false;
                MessageBox.Show("Không tải được danh sách loại hàng: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // Chỉ Giám đốc được Thêm, Sửa, Khóa
            bool giamDoc = HanghoaBLL.ChoPhepSua();
            btnThem.Enabled = giamDoc;
            btnSua.Enabled = giamDoc;
            btnKhoa.Enabled = giamDoc;

            LoadDuLieu();
            LoadThongKe();
        }
        private void LoadDuLieu()
        {
            try
            {
                string maDangChon = txtMahang.Text;
                string maloai = Convert.ToString(cboLoaihang.SelectedValue) ?? "";

                DataTable dt = HanghoaBLL.LayDanhSach(maloai);
                dtHienTai = dt;
                dtgridSp.DataSource = dt;

                DatTieuDe("mahang", "Mã hàng");
                DatTieuDe("tenhang", "Tên hàng");
                DatTieuDe("tenloai", "Loại hàng");
                DatTieuDe("dvt", "Đơn vị tính");
                DatTieuDe("soluongton", "Số lượng tồn");
                DatTieuDe("dongiavonbq", "Đơn giá vốn");

                if (dtgridSp.Columns.Contains("dongiavonbq"))
                    dtgridSp.Columns["dongiavonbq"].DefaultCellStyle.Format = "N0";

                AnCot("trangthai");
                AnCot("makho");
                AnCot("muctontoithieu");
                AnCot("chuanhapgia");

                ToMau();

                // Chọn lại sản phẩm đang chọn trước đó (nếu còn)
                bool timThay = false;
                if (maDangChon != "")
                {
                    for (int i = 0; i < dtgridSp.Rows.Count; i++)
                    {
                        if (Convert.ToString(dtgridSp.Rows[i].Cells["mahang"].Value) == maDangChon)
                        {
                            dtgridSp.CurrentCell = dtgridSp.Rows[i].Cells[0];
                            CapNhatChon(dtgridSp.Rows[i]);
                            timThay = true;
                            break;
                        }
                    }
                }
                if (!timThay) ResetChon();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được dữ liệu: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadThongKe()
        {
            try
            {
                DataRow r = HanghoaBLL.LayThongKe().Rows[0];
                lblTongtonkho.Text = "Tổng số sản phẩm: " + r["tong"];
                label2.Text = "Tồn kho thấp: " + r["tonthap"];
                lblDangnhap.Text = "Đang bán: " + r["dangban"];
                lblCapnhat.Text = "Ngừng bán: " + r["ngungban"];
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi thống kê: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridSp.Columns.Contains(cot))
                dtgridSp.Columns[cot].HeaderText = tieuDe;
        }

        private void AnCot(string cot)
        {
            if (dtgridSp.Columns.Contains(cot))
                dtgridSp.Columns[cot].Visible = false;
        }

        // Ngừng bán: xám. Chưa có giá bán cho loại hàng: vàng nhạt.
        private void ToMau()
        {
            for (int i = 0; i < dtgridSp.Rows.Count; i++)
            {
                DataGridViewRow row = dtgridSp.Rows[i];
                string tt = Convert.ToString(row.Cells["trangthai"].Value).Trim();
                string chuaGia = Convert.ToString(row.Cells["chuanhapgia"].Value).Trim();

                if (tt == HanghoaBLL.TT_NGUNGBAN) row.DefaultCellStyle.BackColor = Color.Gainsboro;
                else if (chuaGia == "1") row.DefaultCellStyle.BackColor = Color.LemonChiffon;
                else row.DefaultCellStyle.BackColor = Color.White;

                row.DefaultCellStyle.ForeColor = Color.Black;
            }
        }

        private void dtgridSp_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            CapNhatChon(dtgridSp.Rows[e.RowIndex]);
        }
        private void CapNhatChon(DataGridViewRow row)
        {
            txtMahang.Text = Convert.ToString(row.Cells["mahang"].Value);
            lblTonkho.Text = "Tổng tồn kho: " + row.Cells["soluongton"].Value;

            string tt = Convert.ToString(row.Cells["trangthai"].Value).Trim();
            btnKhoa.Text = (tt == HanghoaBLL.TT_NGUNGBAN) ? "Mở khóa" : "Khóa";

            HienThiAnhBia(txtMahang.Text);
        }

        private void ResetChon()
        {
            txtMahang.Text = "";
            lblTonkho.Text = "Tổng tồn kho: ";
            btnKhoa.Text = "Khóa";
            picBia.Image = null;
            dtgridSp.ClearSelection();
        }

        private bool CoChon()
        {
            if (txtMahang.Text.Trim().Length == 0)
            {
                MessageBox.Show("Vui lòng chọn một sản phẩm!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void HienThiAnhBia(string mahang)
        {
            picBia.Image = null;
            try
            {
                string duongDan = HanghoaBLL.TimFileAnh(Convert.ToString(HanghoaBLL.LayChiTiet(mahang).Rows[0]["anhbia"]));
                if (duongDan == "") return;

                using (Image img = Image.FromFile(duongDan))
                {
                    picBia.Image = new Bitmap(img);   // copy để không khóa file
                }
                picBia.SizeMode = PictureBoxSizeMode.Zoom;
            }
            catch { }
        }
        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            LoadDuLieu();
        }
        private void cboLoaihang_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            LoadDuLieu();
        }

        private void btnXem_Click(object sender, EventArgs e)
        {
            if (!CoChon()) return;
            MoForm(new FrmChitiethanghoa("XEM", txtMahang.Text.Trim()));
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            if (!CoChon()) return;
            MoForm(new FrmChitiethanghoa("SUA", txtMahang.Text.Trim()));
        }

        private void btnThem_Click(object sender, EventArgs e)
        {
            MoForm(new FrmThemhanghoa());   // TODO: new FrmThemhanghoa()
        }
        private void MoForm(Form f)
        {
            if (f == null)
            {
                MessageBox.Show("Chức năng này chưa được gắn form.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (f)
            {
                f.ShowDialog();
            }
            LoadDuLieu();
            LoadThongKe();
        }
        private void btnKhoa_Click(object sender, EventArgs e)
        {
            if (!CoChon()) return;

            string hanhDong = btnKhoa.Text.ToLower();
            try
            {
                // Báo ràng buộc trước khi hỏi xác nhận
                if (btnKhoa.Text == "Khóa")
                {
                    string loi = HanghoaBLL.KiemTraRangBuocKhoa(txtMahang.Text.Trim());
                    if (loi != "")
                    {
                        MessageBox.Show(loi, "Không thể khóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                if (MessageBox.Show("Bạn có muốn " + hanhDong + " sản phẩm " + txtMahang.Text + " không?",
                    "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                string thongBao = HanghoaBLL.KhoaMo(txtMahang.Text.Trim());
                LoadDuLieu();
                LoadThongKe();
                MessageBox.Show(thongBao, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXuat_Click(object sender, EventArgs e)
        {
            if (dtHienTai == null || dtHienTai.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                sfd.FileName = "DanhSachSanPham_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    HanghoaBLL.XuatExcel(dtHienTai, sfd.FileName,
                        "DANH SÁCH SẢN PHẨM - ngày xuất " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                    MessageBox.Show("Xuất Excel thành công.", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không xuất được file: " + ex.Message, "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
