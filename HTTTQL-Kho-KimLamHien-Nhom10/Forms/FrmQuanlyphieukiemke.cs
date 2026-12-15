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
    public partial class FrmQuanlyphieukiemke : Form
    {
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        public FrmQuanlyphieukiemke()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyphieukiemke_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            dtgridDSdon.ReadOnly = true;
            dtgridDSdon.AllowUserToAddRows = false;
            dtgridDSdon.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridDSdon.MultiSelect = false;

            dangDatGiaTri = true;
            try
            {
                // Xóa item mẫu (nếu có) trong Designer rồi nạp từ CSDL
                cboTrangthai.Items.Clear();
                cboTrangthai.DisplayMember = "ten";
                cboTrangthai.ValueMember = "ma";
                cboTrangthai.DataSource = KiemkeBLL.LayTrangThaiCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách trạng thái: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DatMacDinh();
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboTrangthai.SelectedIndexChanged -= cboTrangthai_SelectedIndexChanged;
            cboTrangthai.SelectedIndexChanged += cboTrangthai_SelectedIndexChanged;
            txtTimkiem.KeyDown -= txtTimkiem_KeyDown;
            txtTimkiem.KeyDown += txtTimkiem_KeyDown;
            btnTimkiem.Click -= btnTimkiem_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            btnXoaloc.Click -= btnXoaloc_Click;
            btnXoaloc.Click += btnXoaloc_Click;
            btnXem.Click -= btnXem_Click;
            btnXem.Click += btnXem_Click;
            dtgridDSdon.CellDoubleClick -= dtgridDSdon_CellDoubleClick;
            dtgridDSdon.CellDoubleClick += dtgridDSdon_CellDoubleClick;
            dtgridDSdon.CellFormatting -= dtgridDSdon_CellFormatting;
            dtgridDSdon.CellFormatting += dtgridDSdon_CellFormatting;
            btnXuat.Click -= btnXuat_Click;
            btnXuat.Click += btnXuat_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(false);
        }
        // Mặc định: không từ khóa, tất cả trạng thái, từ phiếu kiểm kê đầu tiên đến hôm nay
        private void DatMacDinh()
        {
            txtTimkiem.Text = "";
            if (cboTrangthai.Items.Count > 0) cboTrangthai.SelectedIndex = 0;
            try
            {
                dtpNgay1.Value = KiemkeBLL.LayNgayBatDauMacDinh();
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
                DataTable dt = KiemkeBLL.LayDanhSach(txtTimkiem.Text,
                    Convert.ToString(cboTrangthai.SelectedValue) ?? "",
                    dtpNgay1.Value, dtpNgay2.Value);
                dtHienTai = dt;
                dtgridDSdon.DataSource = dt;

                DatTieuDe("maphieukiemke", "Mã phiếu kiểm kê");
                DatTieuDe("ngaykiemke", "Ngày kiểm kê");
                DatTieuDe("tenkho", "Kho");
                DatTieuDe("manv", "Mã NV");
                DatTieuDe("tennv", "Người thực hiện");
                DatTieuDe("somathang", "Số mặt hàng");
                DatTieuDe("sodonglech", "Số dòng chênh lệch");
                DatTieuDe("trangthai", "Trạng thái");
                if (dtgridDSdon.Columns.Contains("makho"))
                    dtgridDSdon.Columns["makho"].Visible = false;
                DinhDang("ngaykiemke", "dd/MM/yyyy HH:mm");

                if (baoKhongCoDuLieu && dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy phiếu kiểm kê nào phù hợp.", "Thông báo",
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
        private void DinhDang(string cot, string dinhDang)
        {
            if (dtgridDSdon.Columns.Contains(cot))
                dtgridDSdon.Columns[cot].DefaultCellStyle.Format = dinhDang;
        }
        // Phiếu chưa hoàn tất hiện nền vàng nhạt
        private void dtgridDSdon_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dtgridDSdon.Columns.Contains("trangthai")) return;
            if (Convert.ToString(dtgridDSdon.Rows[e.RowIndex].Cells["trangthai"].Value) != KiemkeBLL.TT_HOANTAT)
                e.CellStyle.BackColor = Color.LightYellow;
        }
        private DataRow LayDongChon()
        {
            if (dtgridDSdon.CurrentRow == null) return null;
            DataRowView drv = dtgridDSdon.CurrentRow.DataBoundItem as DataRowView;
            return drv == null ? null : drv.Row;
        }
        // ===================== LỌC =====================
        // Đổi trạng thái thì lọc ngay; từ khóa bấm Enter hoặc Lọc; đổi ngày thì bấm Lọc
        private void cboTrangthai_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            TaiDuLieu(false);
        }
        private void txtTimkiem_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            TaiDuLieu(true);
        }
        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            TaiDuLieu(true);
        }
        private void btnXoaloc_Click(object sender, EventArgs e)
        {
            dangDatGiaTri = true;
            DatMacDinh();
            dangDatGiaTri = false;
            TaiDuLieu(false);
        }
        // ===================== XEM / XỬ LÝ =====================
        private void btnXem_Click(object sender, EventArgs e)
        {
            Xem();
        }
        private void dtgridDSdon_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            Xem();
        }
        // Quản lý kho + phiếu "Chờ xử lý" có chênh lệch: mở màn hình xử lý chênh lệch. Còn lại: xem chi tiết.
        private void Xem()
        {
            DataRow r = LayDongChon();
            if (r == null)
            {
                MessageBox.Show("Vui lòng chọn một phiếu kiểm kê.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string ma = Convert.ToString(r["maphieukiemke"]);
            string tt = Convert.ToString(r["trangthai"]);

            if (session.LaQuanLyKho() && KiemkeBLL.CanXuLy(tt, Convert.ToInt32(r["sodonglech"])))
            {
                using (FrmXulychenhlechkiemke f = new FrmXulychenhlechkiemke(ma))
                {
                    f.ShowDialog();
                }
                TaiDuLieu(false);
                return;
            }

            try
            {
                string thongTin = "Mã phiếu kiểm kê: " + ma +
                                  "     Ngày kiểm kê: " + Convert.ToDateTime(r["ngaykiemke"]).ToString("dd/MM/yyyy HH:mm") +
                                  "     Kho: " + Convert.ToString(r["tenkho"]) +
                                  "\nNgười thực hiện: " + Convert.ToString(r["tennv"]) + " (" + Convert.ToString(r["manv"]) + ")" +
                                  "     Trạng thái: " + tt +
                                  "\nSố mặt hàng: " + Convert.ToString(r["somathang"]) +
                                  "     Số dòng chênh lệch: " + Convert.ToString(r["sodonglech"]);

                Hopthoai.XemBang("Chi tiết phiếu kiểm kê " + ma, thongTin, KiemkeBLL.LayChiTiet(ma),
                    new[] { "mahang", "tenhang", "soluonght", "soluongtt", "chenhlech", "nguyennhan", "cachxuly" },
                    new[] { "Mã hàng", "Tên hàng", "SL hệ thống", "SL thực tế", "Chênh lệch", "Nguyên nhân", "Cách xử lý" },
                    new string[0]);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
                sfd.FileName = "DanhSachPhieuKiemKe_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string tieuDe = "DANH SÁCH PHIẾU KIỂM KÊ từ " + dtpNgay1.Value.ToString("dd/MM/yyyy") +
                                    " đến " + dtpNgay2.Value.ToString("dd/MM/yyyy");
                    KiemkeBLL.XuatExcelDanhSach(dtHienTai, sfd.FileName, tieuDe);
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