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
    public partial class FrmQuanlyhoadonban : Form
    {
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        public FrmQuanlyhoadonban()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyhoadonban_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd1.png");
            }
            catch { }

            txtTimkiem.PlaceholderText = "Tìm theo mã hóa đơn hoặc tên khách hàng";
            dtgridDSdon.ReadOnly = true;
            dtgridDSdon.AllowUserToAddRows = false;
            dtgridDSdon.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridDSdon.MultiSelect = false;

            dangDatGiaTri = true;
            cboTrangthai.DisplayMember = "Text";
            cboTrangthai.ValueMember = "Value";
            cboTrangthai.DataSource = HoadonBLL.LayTrangThaiCombo();
            DatMacDinh();
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboTrangthai.SelectedIndexChanged -= cboTrangthai_SelectedIndexChanged;
            cboTrangthai.SelectedIndexChanged += cboTrangthai_SelectedIndexChanged;
            btnTimkiem.Click -= btnTimkiem_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            txtTimkiem.KeyDown -= txtTimkiem_KeyDown;
            txtTimkiem.KeyDown += txtTimkiem_KeyDown;
            btnXoaloc.Click -= btnXoaloc_Click;
            btnXoaloc.Click += btnXoaloc_Click;
            btnXem.Click -= btnXem_Click;
            btnXem.Click += btnXem_Click;
            dtgridDSdon.CellDoubleClick -= dtgridDSdon_CellDoubleClick;
            dtgridDSdon.CellDoubleClick += dtgridDSdon_CellDoubleClick;
            btnXuat.Click -= btnXuat_Click;
            btnXuat.Click += btnXuat_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(false);
        }
        // Mặc định: hóa đơn "Chờ xác nhận" trong 1 tháng gần nhất
        private void DatMacDinh()
        {
            cboTrangthai.SelectedValue = HoadonBLL.TT_HD_CHOXACNHAN;
            dtpNgay1.Value = DateTime.Today.AddMonths(-1);
            dtpNgay2.Value = DateTime.Today;
            txtTimkiem.Text = "";
        }
        // ===================== TẢI DỮ LIỆU =====================
        private void TaiDuLieu(bool baoKhongCoDuLieu)
        {
            try
            {
                string maDangChon = LayMaDangChon();
                string trangthai = Convert.ToString(cboTrangthai.SelectedValue) ?? "";

                DataTable dt = HoadonBLL.LayDanhSachHoaDon(trangthai, dtpNgay1.Value, dtpNgay2.Value, txtTimkiem.Text);
                dtHienTai = dt;
                dtgridDSdon.DataSource = dt;

                DatTieuDe("mahd", "Mã hóa đơn");
                DatTieuDe("tenkh", "Khách hàng");
                DatTieuDe("sdt", "Số điện thoại");
                DatTieuDe("ngaylap", "Ngày lập");
                DatTieuDe("tennv", "Nhân viên lập");
                DatTieuDe("ptthanhtoan", "PT thanh toán");
                DatTieuDe("tongtien", "Tổng tiền");
                DatTieuDe("trangthai", "Trạng thái");
                if (dtgridDSdon.Columns.Contains("ngaylap"))
                    dtgridDSdon.Columns["ngaylap"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                if (dtgridDSdon.Columns.Contains("tongtien"))
                    dtgridDSdon.Columns["tongtien"].DefaultCellStyle.Format = "N0";

                // Chọn lại dòng đang chọn trước đó (nếu còn)
                for (int i = 0; i < dtgridDSdon.Rows.Count; i++)
                {
                    if (Convert.ToString(dtgridDSdon.Rows[i].Cells["mahd"].Value) == maDangChon)
                    {
                        dtgridDSdon.CurrentCell = dtgridDSdon.Rows[i].Cells[0];
                        break;
                    }
                }

                lblTongtien.Text = "TỔNG TIỀN: " + HoadonBLL.TinhTongTienDanhSach(dt).ToString("N0") + " đ";

                if (baoKhongCoDuLieu && dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy hóa đơn nào phù hợp.", "Thông báo",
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
            if (dtgridDSdon.Columns.Contains(cot))
                dtgridDSdon.Columns[cot].HeaderText = tieuDe;
        }
        private string LayMaDangChon()
        {
            if (dtgridDSdon.CurrentRow == null || !dtgridDSdon.Columns.Contains("mahd")) return "";
            return Convert.ToString(dtgridDSdon.CurrentRow.Cells["mahd"].Value);
        }
        // ===================== LỌC =====================
        private void cboTrangthai_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            TaiDuLieu(false);
        }
        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            TaiDuLieu(true);
        }
        private void txtTimkiem_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TaiDuLieu(true);
            }
        }
        private void btnXoaloc_Click(object sender, EventArgs e)
        {
            dangDatGiaTri = true;
            DatMacDinh();
            dangDatGiaTri = false;
            TaiDuLieu(false);
        }
        // ===================== XEM / SỬA =====================
        private void btnXem_Click(object sender, EventArgs e)
        {
            string mahd = LayMaDangChon();
            if (mahd == "")
            {
                MessageBox.Show("Vui lòng chọn một hóa đơn.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MoForm(new FrmChitietdonhang(mahd));
        }
        // Nhấp đúp: hóa đơn "Chờ xác nhận" thì mở để sửa (luồng phụ 4), trạng thái khác thì xem chi tiết
        private void dtgridDSdon_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = dtgridDSdon.Rows[e.RowIndex];
            string mahd = Convert.ToString(row.Cells["mahd"].Value);
            string trangthai = Convert.ToString(row.Cells["trangthai"].Value);

            if (trangthai == HoadonBLL.TT_HD_CHOXACNHAN)
                MoForm(new FrmTaohoadonban(mahd));
            else
                MoForm(new FrmChitietdonhang(mahd));
        }
        // Mở form khác dạng dialog, đóng xong thì tải lại lưới
        private void MoForm(Form f)
        {
            using (f)
            {
                f.ShowDialog();
            }
            TaiDuLieu(false);
        }
        // ===================== XUẤT EXCEL =====================
        private void btnXuat_Click(object sender, EventArgs e)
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
                sfd.FileName = "DanhSachHoaDon_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string tieuDe = "DANH SÁCH HÓA ĐƠN BÁN từ " + dtpNgay1.Value.ToString("dd/MM/yyyy") +
                                    " đến " + dtpNgay2.Value.ToString("dd/MM/yyyy");
                    HoadonBLL.XuatExcelDanhSach(dtHienTai, sfd.FileName, tieuDe);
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