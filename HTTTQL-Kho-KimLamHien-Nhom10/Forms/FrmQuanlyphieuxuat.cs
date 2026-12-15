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
    public partial class FrmQuanlyphieuxuat : Form
    {
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        public FrmQuanlyphieuxuat()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyphieuxuat_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            dtgridPhieuxuatkho.ReadOnly = true;
            dtgridPhieuxuatkho.AllowUserToAddRows = false;
            dtgridPhieuxuatkho.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridPhieuxuatkho.MultiSelect = false;

            dangDatGiaTri = true;
            try
            {
                // Designer có sẵn item mẫu, xóa đi rồi nạp từ CSDL
                cboKho.Items.Clear();
                cboKho.DisplayMember = "tenkho";
                cboKho.ValueMember = "makho";
                cboKho.DataSource = PhieuxuatBLL.LayKhoCombo();

                cboTenNV.Items.Clear();
                cboTenNV.DisplayMember = "tennv";
                cboTenNV.ValueMember = "manv";
                cboTenNV.DataSource = PhieuxuatBLL.LayNhanVienCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách kho / nhân viên: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DatMacDinh();
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboKho.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboKho.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            cboTenNV.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboTenNV.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            btnLoc.Click -= btnLoc_Click;
            btnLoc.Click += btnLoc_Click;
            guna2Xoaloc.Click -= guna2Xoaloc_Click;
            guna2Xoaloc.Click += guna2Xoaloc_Click;
            btnXemchitiet.Click -= btnXemchitiet_Click;
            btnXemchitiet.Click += btnXemchitiet_Click;
            dtgridPhieuxuatkho.CellDoubleClick -= dtgridPhieuxuatkho_CellDoubleClick;
            dtgridPhieuxuatkho.CellDoubleClick += dtgridPhieuxuatkho_CellDoubleClick;
            btnXuatexcel.Click -= btnXuatexcel_Click;
            btnXuatexcel.Click += btnXuatexcel_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(false);
        }
        // Mặc định: tất cả kho, tất cả nhân viên, 1 tháng gần nhất
        // Mặc định: tất cả kho, tất cả nhân viên, tất cả ngày (từ phiếu xuất đầu tiên đến hôm nay)
        private void DatMacDinh()
        {
            if (cboKho.Items.Count > 0) cboKho.SelectedIndex = 0;
            if (cboTenNV.Items.Count > 0) cboTenNV.SelectedIndex = 0;
            try
            {
                dtpNgay1.Value = PhieuxuatBLL.LayNgayBatDauMacDinh();
            }
            catch
            {
                dtpNgay1.Value = DateTime.Today;
            }
            dtpNgay2.Value = DateTime.Today;
        }
        // ===================== TẢI DỮ LIỆU =====================
        private void TaiDuLieu(bool baoKhongCoDuLieu)
        {
            try
            {
                string makho = Convert.ToString(cboKho.SelectedValue) ?? "";
                string manv = Convert.ToString(cboTenNV.SelectedValue) ?? "";

                DataTable dt = PhieuxuatBLL.LayDanhSachPhieuXuat(makho, manv, dtpNgay1.Value, dtpNgay2.Value);
                dtHienTai = dt;
                dtgridPhieuxuatkho.DataSource = dt;

                DatTieuDe("maphieuxuat", "Mã phiếu xuất");
                DatTieuDe("ngayxuat", "Ngày xuất");
                DatTieuDe("mahd", "Mã hóa đơn");
                DatTieuDe("tenkho", "Kho");
                DatTieuDe("tenkh", "Khách hàng");
                DatTieuDe("tennv", "Nhân viên lập HĐ");
                DatTieuDe("tongmathang", "Số mặt hàng");
                DatTieuDe("thanhtienvon", "Thành tiền vốn");
                DatTieuDe("trangthai", "Trạng thái");
                if (dtgridPhieuxuatkho.Columns.Contains("ngayxuat"))
                    dtgridPhieuxuatkho.Columns["ngayxuat"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                if (dtgridPhieuxuatkho.Columns.Contains("thanhtienvon"))
                    dtgridPhieuxuatkho.Columns["thanhtienvon"].DefaultCellStyle.Format = "N0";

                lblTong.Text = "TỔNG THÀNH TIỀN VỐN: " + PhieuxuatBLL.TinhTongVon(dt).ToString("N0") + " đ";

                if (baoKhongCoDuLieu && dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy phiếu xuất nào phù hợp.", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được dữ liệu: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridPhieuxuatkho.Columns.Contains(cot))
                dtgridPhieuxuatkho.Columns[cot].HeaderText = tieuDe;
        }
        private string LayMaDangChon()
        {
            if (dtgridPhieuxuatkho.CurrentRow == null || !dtgridPhieuxuatkho.Columns.Contains("maphieuxuat")) return "";
            return Convert.ToString(dtgridPhieuxuatkho.CurrentRow.Cells["maphieuxuat"].Value);
        }
        // ===================== LỌC =====================
        private void cboLoc_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            TaiDuLieu(false);
        }
        private void btnLoc_Click(object sender, EventArgs e)
        {
            TaiDuLieu(true);
        }
        private void guna2Xoaloc_Click(object sender, EventArgs e)
        {
            dangDatGiaTri = true;
            DatMacDinh();
            dangDatGiaTri = false;
            TaiDuLieu(false);
        }
        // ===================== XEM CHI TIẾT =====================
        private void btnXemchitiet_Click(object sender, EventArgs e)
        {
            string ma = LayMaDangChon();
            if (ma == "")
            {
                MessageBox.Show("Vui lòng chọn một phiếu xuất.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MoChiTiet(ma);
        }
        private void dtgridPhieuxuatkho_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            MoChiTiet(Convert.ToString(dtgridPhieuxuatkho.Rows[e.RowIndex].Cells["maphieuxuat"].Value));
        }
        private void MoChiTiet(string ma)
        {
            using (FrmChitietphieuxuat f = new FrmChitietphieuxuat(ma))
            {
                f.ShowDialog();
            }
        }
        // ===================== XUẤT EXCEL =====================
        private void btnXuatexcel_Click(object sender, EventArgs e)
        {
            if (dtHienTai == null || dtHienTai.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                sfd.FileName = "DanhSachPhieuXuat_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string tieuDe = "DANH SÁCH PHIẾU XUẤT KHO từ " + dtpNgay1.Value.ToString("dd/MM/yyyy") +
                                    " đến " + dtpNgay2.Value.ToString("dd/MM/yyyy");
                    PhieuxuatBLL.XuatExcelDanhSach(dtHienTai, sfd.FileName, tieuDe);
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