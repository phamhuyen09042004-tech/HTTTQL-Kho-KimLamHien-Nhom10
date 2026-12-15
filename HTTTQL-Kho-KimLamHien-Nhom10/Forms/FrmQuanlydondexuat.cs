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
    public partial class FrmQuanlydondexuat : Form
    {
        private bool dangDatGiaTri = false;
        public FrmQuanlydondexuat()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlydondexuat_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            dtgridPhieudx.ReadOnly = true;
            dtgridPhieudx.AllowUserToAddRows = false;
            dtgridPhieudx.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridPhieudx.MultiSelect = false;
            txtMadonnhap.ReadOnly = true;
            txtLydo.MaxLength = 255;

            // Chỉ Giám đốc được duyệt / từ chối. Quản lý kho dùng form này để xem kết quả và sửa phiếu.
            btnDuyet.Visible = session.LaGiamDoc();
            btnTuchoi.Visible = session.LaGiamDoc();

            dangDatGiaTri = true;
            try
            {
                // Xóa item mẫu (nếu có) trong Designer rồi nạp từ CSDL
                cboKho.Items.Clear();
                cboNCC.Items.Clear();
                cboNV.Items.Clear();
                cboKho.DisplayMember = "tenkho";
                cboKho.ValueMember = "makho";
                cboKho.DataSource = PhieudexuatBLL.LayKhoCombo();

                cboNCC.DisplayMember = "ten";
                cboNCC.ValueMember = "ma";
                cboNCC.DataSource = PhieudexuatBLL.LayNguonCombo();

                cboNV.DisplayMember = "tennv";
                cboNV.ValueMember = "manv";
                cboNV.DataSource = PhieudexuatBLL.LayNhanVienCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được dữ liệu bộ lọc: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DatMacDinh();
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboKho.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboKho.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            cboNCC.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboNCC.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            cboNV.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboNV.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            btnTimkiem.Click -= btnTimkiem_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            btnXoaloc.Click -= btnXoaloc_Click;
            btnXoaloc.Click += btnXoaloc_Click;
            dtgridPhieudx.SelectionChanged -= dtgridPhieudx_SelectionChanged;
            dtgridPhieudx.SelectionChanged += dtgridPhieudx_SelectionChanged;
            dtgridPhieudx.CellDoubleClick -= dtgridPhieudx_CellDoubleClick;
            dtgridPhieudx.CellDoubleClick += dtgridPhieudx_CellDoubleClick;
            dtgridPhieudx.CellFormatting -= dtgridPhieudx_CellFormatting;
            dtgridPhieudx.CellFormatting += dtgridPhieudx_CellFormatting;
            btnXem.Click -= btnXem_Click;
            btnXem.Click += btnXem_Click;
            btnDuyet.Click -= btnDuyet_Click;
            btnDuyet.Click += btnDuyet_Click;
            btnTuchoi.Click -= btnTuchoi_Click;
            btnTuchoi.Click += btnTuchoi_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(false);
        }
        // Mặc định: tất cả kho, nguồn, nhân viên; từ phiếu đề xuất đầu tiên đến hôm nay
        private void DatMacDinh()
        {
            if (cboKho.Items.Count > 0) cboKho.SelectedIndex = 0;
            if (cboNCC.Items.Count > 0) cboNCC.SelectedIndex = 0;
            if (cboNV.Items.Count > 0) cboNV.SelectedIndex = 0;
            try
            {
                dtp1.Value = PhieudexuatBLL.LayNgayBatDauMacDinh();
            }
            catch
            {
                dtp1.Value = DateTime.Today;
            }
            dtp2.Value = DateTime.Today;
        }
        // ===================== TẢI DỮ LIỆU =====================
        private void TaiDuLieu(bool baoKhongCoDuLieu)
        {
            try
            {
                DataTable dt = PhieudexuatBLL.LayDanhSach(
                    Convert.ToString(cboKho.SelectedValue) ?? "",
                    Convert.ToString(cboNCC.SelectedValue) ?? "",
                    Convert.ToString(cboNV.SelectedValue) ?? "",
                    dtp1.Value, dtp2.Value);
                dtgridPhieudx.DataSource = dt;

                DatTieuDe("madexuat", "Mã đề xuất");
                DatTieuDe("ngaydexuat", "Ngày đề xuất");
                DatTieuDe("tennguon", "Nguồn nhập");
                DatTieuDe("tennvlap", "Người lập");
                DatTieuDe("tongtiendk", "Tổng tiền dự kiến");
                DatTieuDe("tinhtrang", "Trạng thái");
                DatTieuDe("ngayduyet", "Ngày duyệt");
                DatTieuDe("tennvduyet", "Người duyệt");
                DatTieuDe("lydo", "Lý do từ chối");
                if (dtgridPhieudx.Columns.Contains("trangthai"))
                    dtgridPhieudx.Columns["trangthai"].Visible = false;
                DinhDang("ngaydexuat", "dd/MM/yyyy HH:mm");
                DinhDang("ngayduyet", "dd/MM/yyyy HH:mm");
                DinhDang("tongtiendk", "N0");

                HienPhieuDangChon();

                if (baoKhongCoDuLieu && dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy đơn đề xuất nào phù hợp.", "Thông báo",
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
            if (dtgridPhieudx.Columns.Contains(cot))
                dtgridPhieudx.Columns[cot].HeaderText = tieuDe;
        }
        private void DinhDang(string cot, string dinhDang)
        {
            if (dtgridPhieudx.Columns.Contains(cot))
                dtgridPhieudx.Columns[cot].DefaultCellStyle.Format = dinhDang;
        }
        // Chờ duyệt: vàng nhạt, Từ chối: đỏ nhạt, Đã duyệt: xanh nhạt
        private void dtgridPhieudx_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dtgridPhieudx.Columns.Contains("trangthai")) return;
            string tt = Convert.ToString(dtgridPhieudx.Rows[e.RowIndex].Cells["trangthai"].Value);
            if (tt == PhieudexuatBLL.TT_DX_CHODUYET) e.CellStyle.BackColor = Color.LightYellow;
            else if (tt == PhieudexuatBLL.TT_DX_TUCHOI) e.CellStyle.BackColor = Color.MistyRose;
            else if (tt == PhieudexuatBLL.TT_DX_DADUYET) e.CellStyle.BackColor = Color.Honeydew;
        }
        private DataRow LayDongChon()
        {
            if (dtgridPhieudx.CurrentRow == null) return null;
            DataRowView drv = dtgridPhieudx.CurrentRow.DataBoundItem as DataRowView;
            return drv == null ? null : drv.Row;
        }
        // ===================== PHIẾU ĐANG CHỌN =====================
        private void dtgridPhieudx_SelectionChanged(object sender, EventArgs e)
        {
            HienPhieuDangChon();
        }
        // Từ chối: hiện lý do (chỉ đọc). Chờ duyệt + Giám đốc: cho nhập lý do và bấm Duyệt / Từ chối.
        private void HienPhieuDangChon()
        {
            DataRow r = LayDongChon();
            string tt = r == null ? "" : Convert.ToString(r["trangthai"]);
            bool choDuyet = session.LaGiamDoc() && tt == PhieudexuatBLL.TT_DX_CHODUYET;

            txtMadonnhap.Text = r == null ? "" : Convert.ToString(r["madexuat"]);
            txtLydo.Text = tt == PhieudexuatBLL.TT_DX_TUCHOI ? Convert.ToString(r["lydo"]) : "";
            txtLydo.ReadOnly = !choDuyet;
            lblLydo.Text = choDuyet ? "Lý do từ chối*:" : "Lý do từ chối:";
            btnDuyet.Enabled = choDuyet;
            btnTuchoi.Enabled = choDuyet;
        }
        // ===================== LỌC =====================
        // Đổi combobox thì lọc ngay; đổi ngày thì bấm Lọc
        private void cboLoc_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            TaiDuLieu(false);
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
        // ===================== XEM / SỬA =====================
        private void btnXem_Click(object sender, EventArgs e)
        {
            Xem();
        }
        private void dtgridPhieudx_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            Xem();
        }
        // Quản lý kho + phiếu nháp / bị từ chối: mở form đề xuất để sửa và gửi lại. Còn lại: xem chi tiết.
        private void Xem()
        {
            DataRow r = LayDongChon();
            if (r == null)
            {
                MessageBox.Show("Vui lòng chọn một đơn đề xuất.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string ma = Convert.ToString(r["madexuat"]);
            string tt = Convert.ToString(r["trangthai"]);

            if (session.LaQuanLyKho() && PhieudexuatBLL.DuocSua(tt))
            {
                using (FrmTaodondexuatnhap f = new FrmTaodondexuatnhap(ma))
                {
                    f.ShowDialog();
                }
                TaiDuLieu(false);
                return;
            }

            try
            {
                string thongTin = "Mã đề xuất: " + ma +
                                  "     Ngày đề xuất: " + Convert.ToDateTime(r["ngaydexuat"]).ToString("dd/MM/yyyy HH:mm") +
                                  "     Trạng thái: " + Convert.ToString(r["tinhtrang"]) +
                                  "\nNguồn nhập: " + Convert.ToString(r["tennguon"]) +
                                  "     Người lập: " + Convert.ToString(r["tennvlap"]) +
                                  "     Tổng tiền dự kiến: " + Convert.ToDecimal(r["tongtiendk"]).ToString("N0") + " đ";
                if (r["ngayduyet"] != DBNull.Value)
                    thongTin += "\nNgười duyệt: " + Convert.ToString(r["tennvduyet"]) +
                                "     Ngày duyệt: " + Convert.ToDateTime(r["ngayduyet"]).ToString("dd/MM/yyyy HH:mm");
                if (tt == PhieudexuatBLL.TT_DX_TUCHOI)
                    thongTin += "\nLý do từ chối: " + Convert.ToString(r["lydo"]);

                Hopthoai.XemBang("Chi tiết đơn đề xuất " + ma, thongTin, PhieudexuatBLL.LayChiTietXem(ma),
                    new[] { "mahang", "tenhang", "soluongton", "soluongdk", "dongiadk", "thanhtien" },
                    new[] { "Mã hàng", "Tên hàng", "Tồn hiện tại", "SL đề xuất", "Đơn giá dự kiến", "Thành tiền" },
                    new[] { "dongiadk", "thanhtien" });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== DUYỆT / TỪ CHỐI =====================
        private void btnDuyet_Click(object sender, EventArgs e)
        {
            string ma = txtMadonnhap.Text.Trim();
            if (ma == "") return;
            if (MessageBox.Show("Duyệt đơn đề xuất " + ma + "?", "Xác nhận",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                PhieudexuatBLL.Duyet(ma);
                MessageBox.Show("Đơn đề xuất đã được duyệt.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnTuchoi_Click(object sender, EventArgs e)
        {
            string ma = txtMadonnhap.Text.Trim();
            if (ma == "") return;
            if (txtLydo.Text.Trim() == "")
            {
                MessageBox.Show("Vui lòng nhập lý do từ chối.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtLydo.Focus();
                return;
            }
            if (MessageBox.Show("Từ chối đơn đề xuất " + ma + "?", "Xác nhận",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                PhieudexuatBLL.TuChoi(ma, txtLydo.Text);
                MessageBox.Show("Đã từ chối đơn đề xuất " + ma + ".", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void dtp1_ValueChanged(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void dtp2_ValueChanged(object sender, EventArgs e)
        {

        }
    }
}