using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmKetquakiemke : Form
    {
        private string makho = "";
        private string maYeuCau = "";
        private DataTable dtSanPham;
        private bool isSaved = false;
        private bool cheDoXem = false;
        private bool dangNap = false;

        public static string CheDoxemMaPhieu { get; set; } = null;

        public FrmKetquakiemke()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmKetquakiemke_Load(object sender, EventArgs e)
        {
            try
            {
                string iconPath = Path.Combine(Application.StartupPath, "Images", "Giaodien", "gd10.png");
                if (File.Exists(iconPath))
                    btnQuaylai.Image = Image.FromFile(iconPath);
            }
            catch { }

            txtTenKH.ReadOnly = true;
            guna2TextBox1.ReadOnly = true;
            guna2TextBox2.ReadOnly = true;
            dtpThoigian.Enabled = false;
            label8.Text = "Ngày kiểm kê:";

            btnHuy.CausesValidation = false;
            btnQuaylai.CausesValidation = false;

            btnGui.Click -= btnGui_Click;
            btnGui.Click += btnGui_Click;
            btnHuy.Click -= btnHuy_Click;
            btnHuy.Click += btnHuy_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;
            this.FormClosing -= FrmKetquakiemke_FormClosing;
            this.FormClosing += FrmKetquakiemke_FormClosing;

            dtgridPhieudx.CellFormatting -= dtgridPhieudx_CellFormatting;
            dtgridPhieudx.CellFormatting += dtgridPhieudx_CellFormatting;

            if (!string.IsNullOrEmpty(CheDoxemMaPhieu))
            {
                string maphieuXem = CheDoxemMaPhieu;
                CheDoxemMaPhieu = null;
                NapCheDoXem(maphieuXem);
                return;
            }

            NapCheDoTao();
        }

        private void NapCheDoXem(string maphieuXem)
        {
            try
            {
                DataRow phieu;
                DataTable ct;
                KiemkeBLL.LayThongTinXemPhieu(maphieuXem, out phieu, out ct);

                cheDoXem = true;
                isSaved = true;
                makho = Convert.ToString(phieu["makho"]);
                txtTenKH.Text = Convert.ToString(phieu["tenkho"]);
                guna2TextBox1.Text = maphieuXem;
                guna2TextBox2.Text = Convert.ToString(phieu["manv"]);
                dtpThoigian.Value = Convert.ToDateTime(phieu["ngaykiemke"]);

                dtSanPham = ct;
                GanDuLieuLuoi(false);

                btnGui.Enabled = false;
                btnGui.Visible = false;
                btnHuy.Text = "Đóng";
                this.Text = "Xem kết quả kiểm kê";
            }
            catch (Exception ex)
            {
                isSaved = true;
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.BeginInvoke(new Action(this.Close));
            }
        }

        private void NapCheDoTao()
        {
            makho = session.YeuCauKiemKeKho;
            if (string.IsNullOrWhiteSpace(makho))
            {
                isSaved = true;
                MessageBox.Show("Không xác định được kho hàng cần kiểm kê!", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            try
            {
                string tenKho, maphieuDuKien;
                KiemkeBLL.LayThongTinTaoPhieu(makho, out tenKho, out maphieuDuKien, out maYeuCau, out dtSanPham);

                txtTenKH.Text = tenKho;
                guna2TextBox1.Text = maphieuDuKien;
                guna2TextBox2.Text = session.MaNhanVien ?? "";
                dtpThoigian.Value = DateTime.Now;

                GanDuLieuLuoi(true);

                dtgridPhieudx.CellValueChanged -= dtgridPhieudx_CellValueChanged;
                dtgridPhieudx.CellValueChanged += dtgridPhieudx_CellValueChanged;
                dtgridPhieudx.DataError -= dtgridPhieudx_DataError;
                dtgridPhieudx.DataError += dtgridPhieudx_DataError;

                if (dtSanPham.Rows.Count == 0)
                {
                    btnGui.Enabled = false;
                    MessageBox.Show("Kho này chưa có mặt hàng nào để kiểm kê.", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                isSaved = true;
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.BeginInvoke(new Action(this.Close));
            }
        }

        private void GanDuLieuLuoi(bool choSuaThucTe)
        {
            dangNap = true;
            dtgridPhieudx.DataSource = null;
            dtgridPhieudx.DataSource = dtSanPham;
            dtgridPhieudx.AllowUserToAddRows = false;
            dtgridPhieudx.ReadOnly = !choSuaThucTe;
            dtgridPhieudx.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            DatCot("mahang", "Mã hàng", true, DataGridViewContentAlignment.MiddleLeft);
            DatCot("tenhang", "Tên hàng", true, DataGridViewContentAlignment.MiddleLeft);
            DatCot("soluonght", "SL Hệ thống", true, DataGridViewContentAlignment.MiddleRight);
            DatCot("soluongtt", "SL Thực tế", !choSuaThucTe, DataGridViewContentAlignment.MiddleRight);
            DatCot("chenhlech", "Chênh lệch", true, DataGridViewContentAlignment.MiddleRight);
            dangNap = false;
        }

        private void DatCot(string name, string header, bool readOnly, DataGridViewContentAlignment align)
        {
            if (!dtgridPhieudx.Columns.Contains(name)) return;
            DataGridViewColumn col = dtgridPhieudx.Columns[name];
            col.HeaderText = header;
            col.ReadOnly = readOnly;
            col.DefaultCellStyle.Alignment = align;
        }

        private void dtgridPhieudx_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (dangNap || cheDoXem || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dtgridPhieudx.Columns[e.ColumnIndex].Name != "soluongtt") return;

            DataGridViewRow row = dtgridPhieudx.Rows[e.RowIndex];
            int slht = row.Cells["soluonght"].Value == null || row.Cells["soluonght"].Value == DBNull.Value
                ? 0
                : Convert.ToInt32(row.Cells["soluonght"].Value);

            object rawVal = row.Cells["soluongtt"].Value;
            int sltt;
            if (rawVal == null || rawVal == DBNull.Value || !int.TryParse(Convert.ToString(rawVal), out sltt))
            {
                MessageBox.Show("Số lượng thực tế phải là số nguyên không âm hợp lệ!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dangNap = true;
                row.Cells["soluongtt"].Value = slht;
                row.Cells["chenhlech"].Value = 0;
                dangNap = false;
                return;
            }

            if (sltt < 0)
            {
                MessageBox.Show("Số lượng thực tế không được phép nhỏ hơn 0!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dangNap = true;
                row.Cells["soluongtt"].Value = slht;
                row.Cells["chenhlech"].Value = 0;
                dangNap = false;
                return;
            }

            dangNap = true;
            row.Cells["chenhlech"].Value = sltt - slht;
            dangNap = false;
            dtgridPhieudx.InvalidateRow(e.RowIndex);
        }

        private void dtgridPhieudx_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            MessageBox.Show("Vui lòng chỉ nhập số nguyên không âm hợp lệ!", "Lỗi nhập liệu",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.ThrowException = false;
        }

        private void dtgridPhieudx_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dtgridPhieudx.Columns.Contains("chenhlech")) return;
            object v = dtgridPhieudx.Rows[e.RowIndex].Cells["chenhlech"].Value;
            int cl = (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
            if (cl != 0)
                e.CellStyle.BackColor = Color.LightYellow;
        }

        private void btnGui_Click(object sender, EventArgs e)
        {
            if (cheDoXem) return;
            dtgridPhieudx.EndEdit();

            try
            {
                string trangThaiKetQua;
                string maphieu = KiemkeBLL.LuuKetQuaKiemKe(maYeuCau, makho, dtSanPham, out trangThaiKetQua);

                if (session.YeuCauKiemKeKho == makho)
                    session.YeuCauKiemKeKho = null;
                if (session.YeuCauKiemKeNhanVien == session.MaNhanVien && string.IsNullOrEmpty(session.YeuCauKiemKeKho))
                {
                    session.YeuCauKiemKeNhanVien = null;
                    session.YeuCauKiemKeChiTiet = null;
                }

                isSaved = true;

                if (trangThaiKetQua == KiemkeBLL.TT_HOANTAT)
                {
                    MessageBox.Show("Kiểm kê kho hoàn tất!\nMã phiếu: " + maphieu, "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Kiểm kê kho phát hiện chênh lệch (Mã phiếu: " + maphieu +
                                    ").\nVui lòng thực hiện xử lý chênh lệch kho.", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                // Mở hoặc kích hoạt màn hình Quản lý phiếu kiểm kê giống luồng tham khảo
                FrmQuanlyphieukiemke qlDangMo = null;
                foreach (Form f in Application.OpenForms)
                {
                    if (f is FrmQuanlyphieukiemke)
                    {
                        qlDangMo = (FrmQuanlyphieukiemke)f;
                        break;
                    }
                }

                this.Hide();
                if (qlDangMo != null)
                {
                    qlDangMo.Activate();
                }
                else
                {
                    using (FrmQuanlyphieukiemke qlForm = new FrmQuanlyphieukiemke())
                    {
                        qlForm.ShowDialog();
                    }
                }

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
            this.Close();
        }

        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void FrmKetquakiemke_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!isSaved && !cheDoXem)
            {
                DialogResult result = MessageBox.Show(
                    "Dữ liệu kiểm kê chưa được lưu, bạn có chắc muốn thoát không?",
                    "Xác nhận thoát",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (result == DialogResult.No)
                    e.Cancel = true;
            }
        }
    }
}
