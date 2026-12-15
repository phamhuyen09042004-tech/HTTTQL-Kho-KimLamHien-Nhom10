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
    public partial class FrmTaodondexuatnhap : Form
    {
        private readonly string maSua;   // rỗng = tạo mới, có mã = sửa phiếu nháp / phiếu bị từ chối
        private DataTable dtChiTiet = PhieudexuatBLL.TaoBangChiTiet();
        private bool dangNapDuLieu = false;
        public FrmTaodondexuatnhap() : this("")
        {
        }
        public FrmTaodondexuatnhap(string madexuat)
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            maSua = madexuat ?? "";
        }

        private void FrmTaodondexuatnhap_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            txtTimkiem.PlaceholderText = "Mã / tên hàng";

            // Lưới tìm sản phẩm: chỉ xem, nhấp đúp để thêm
            dtgridSanpham.ReadOnly = true;
            dtgridSanpham.AllowUserToAddRows = false;
            dtgridSanpham.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridSanpham.MultiSelect = false;

            // Lưới danh sách sản phẩm của phiếu: sửa số lượng, đơn giá ngay trên lưới
            dtgridPhieudx.ReadOnly = false;
            dtgridPhieudx.AllowUserToAddRows = false;
            dtgridPhieudx.AllowUserToDeleteRows = false;
            dtgridPhieudx.EditMode = DataGridViewEditMode.EditOnEnter;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            rdNCC.CheckedChanged -= rdNguon_CheckedChanged;
            rdNCC.CheckedChanged += rdNguon_CheckedChanged;
            rdXuong.CheckedChanged -= rdNguon_CheckedChanged;
            rdXuong.CheckedChanged += rdNguon_CheckedChanged;
            txtTimkiem.TextChanged -= txtTimkiem_TextChanged;
            txtTimkiem.TextChanged += txtTimkiem_TextChanged;
            btnThemsp.Click -= btnThemsp_Click;
            btnThemsp.Click += btnThemsp_Click;
            dtgridSanpham.CellDoubleClick -= dtgridSanpham_CellDoubleClick;
            dtgridSanpham.CellDoubleClick += dtgridSanpham_CellDoubleClick;
            dtgridPhieudx.CellEndEdit -= dtgridPhieudx_CellEndEdit;
            dtgridPhieudx.CellEndEdit += dtgridPhieudx_CellEndEdit;
            dtgridPhieudx.DataError -= dtgridPhieudx_DataError;
            dtgridPhieudx.DataError += dtgridPhieudx_DataError;
            dtgridPhieudx.CellContentClick -= dtgridPhieudx_CellContentClick;
            dtgridPhieudx.CellContentClick += dtgridPhieudx_CellContentClick;
            btnGui.Click -= btnGui_Click;
            btnGui.Click += btnGui_Click;
            btnLuunhap.Click -= btnLuunhap_Click;
            btnLuunhap.Click += btnLuunhap_Click;
            btnHuy.Click -= btnHuy_Click;
            btnHuy.Click += btnHuy_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            GanChiTiet();
            TaiHangHoa();
            if (maSua == "")
                LamMoi();
            else
                NapPhieuSua();
        }
        // ===================== NGUỒN NHẬP =====================
        private void rdNguon_CheckedChanged(object sender, EventArgs e)
        {
            // Mỗi lần đổi, cả 2 radio cùng báo: chỉ xử lý 1 lần (theo rdNCC)
            if (dangNapDuLieu || sender != rdNCC) return;
            TaiNguonNhap("");
        }
        private void TaiNguonNhap(string maDangChon)
        {
            try
            {
                cboNCC.DataSource = null;
                cboNCC.Items.Clear();
                cboNCC.DisplayMember = "ten";
                cboNCC.ValueMember = "ma";
                cboNCC.DataSource = PhieudexuatBLL.LayNguonNhap(rdNCC.Checked, maDangChon);
                if (maDangChon != "")
                    cboNCC.SelectedValue = maDangChon;
                else
                    cboNCC.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách đơn vị cung cấp: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== TÌM SẢN PHẨM =====================
        private void txtTimkiem_TextChanged(object sender, EventArgs e)
        {
            TaiHangHoa();
        }
        // Ô tìm kiếm trống = hiện các mặt hàng dưới mức tồn tối thiểu để tham khảo
        private void TaiHangHoa()
        {
            try
            {
                dtgridSanpham.DataSource = PhieudexuatBLL.LayHangHoa(txtTimkiem.Text);
                DatTieuDe(dtgridSanpham, "mahang", "Mã hàng");
                DatTieuDe(dtgridSanpham, "tenhang", "Tên hàng");
                DatTieuDe(dtgridSanpham, "tenloai", "Loại");
                DatTieuDe(dtgridSanpham, "soluongton", "Tồn");
                DatTieuDe(dtgridSanpham, "muctontoithieu", "Tối thiểu");
                DatTieuDe(dtgridSanpham, "dongiadk", "Giá nhập gần nhất");
                if (dtgridSanpham.Columns.Contains("dongiadk"))
                    dtgridSanpham.Columns["dongiadk"].DefaultCellStyle.Format = "N0";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được hàng hóa: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnThemsp_Click(object sender, EventArgs e)
        {
            if (dtgridSanpham.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm cần thêm.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ThemSanPham(dtgridSanpham.CurrentRow.Index);
        }
        private void dtgridSanpham_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            ThemSanPham(e.RowIndex);
        }
        private void ThemSanPham(int rowIndex)
        {
            DataRowView drv = dtgridSanpham.Rows[rowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            PhieudexuatBLL.ThemSanPham(dtChiTiet, drv.Row);
            CapNhatTongTien();
        }
        // ===================== DANH SÁCH SẢN PHẨM CỦA PHIẾU =====================
        private void GanChiTiet()
        {
            dtgridPhieudx.DataSource = dtChiTiet;

            DatTieuDe(dtgridPhieudx, "mahang", "Mã hàng");
            DatTieuDe(dtgridPhieudx, "tenhang", "Tên hàng");
            DatTieuDe(dtgridPhieudx, "soluongton", "Tồn kho");
            DatTieuDe(dtgridPhieudx, "soluongdk", "Số lượng đề xuất");
            DatTieuDe(dtgridPhieudx, "dongiadk", "Đơn giá dự kiến");
            DatTieuDe(dtgridPhieudx, "thanhtien", "Thành tiền");
            dtgridPhieudx.Columns["dongiadk"].DefaultCellStyle.Format = "N0";
            dtgridPhieudx.Columns["thanhtien"].DefaultCellStyle.Format = "N0";

            // Chỉ cho sửa số lượng và đơn giá
            foreach (DataGridViewColumn c in dtgridPhieudx.Columns)
                c.ReadOnly = c.Name != "soluongdk" && c.Name != "dongiadk";
            dtgridPhieudx.Columns["soluongdk"].DefaultCellStyle.BackColor = Color.LightYellow;
            dtgridPhieudx.Columns["dongiadk"].DefaultCellStyle.BackColor = Color.LightYellow;

            if (!dtgridPhieudx.Columns.Contains("colXoa"))
            {
                DataGridViewButtonColumn colXoa = new DataGridViewButtonColumn();
                colXoa.Name = "colXoa";
                colXoa.HeaderText = "";
                colXoa.Text = "Xóa";
                colXoa.UseColumnTextForButtonValue = true;
                colXoa.Width = 70;
                dtgridPhieudx.Columns.Add(colXoa);
            }
            dtgridPhieudx.Columns["colXoa"].DisplayIndex = dtgridPhieudx.Columns.Count - 1;
        }
        private void dtgridPhieudx_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataRowView drv = dtgridPhieudx.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            PhieudexuatBLL.TinhDong(drv.Row);
            CapNhatTongTien();
        }
        // Gõ chữ hoặc số sai định dạng vào ô số lượng / đơn giá
        private void dtgridPhieudx_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            string cot = dtgridPhieudx.Columns[e.ColumnIndex].Name;
            MessageBox.Show(cot == "soluongdk" ? "Số lượng phải là số nguyên." : "Đơn giá phải là số.", "Lỗi",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            e.Cancel = true;
        }
        private void dtgridPhieudx_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dtgridPhieudx.Columns[e.ColumnIndex].Name != "colXoa") return;
            dtgridPhieudx.EndEdit();
            DataRowView drv = dtgridPhieudx.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            drv.Row.Delete();
            CapNhatTongTien();
        }
        private void CapNhatTongTien()
        {
            label6.Text = "TỔNG TIỀN: " + PhieudexuatBLL.TinhTongTien(dtChiTiet).ToString("N0") + " đ";
        }
        private void DatTieuDe(DataGridView grid, string cot, string tieuDe)
        {
            if (grid.Columns.Contains(cot))
                grid.Columns[cot].HeaderText = tieuDe;
        }
        // ===================== LƯU =====================
        private void btnGui_Click(object sender, EventArgs e)
        {
            Luu(true);
        }
        private void btnLuunhap_Click(object sender, EventArgs e)
        {
            Luu(false);
        }
        private void Luu(bool guiDuyet)
        {
            dtgridPhieudx.EndEdit();
            try
            {
                string maNguon = Convert.ToString(cboNCC.SelectedValue) ?? "";
                string ma = PhieudexuatBLL.LuuPhieu(maSua, guiDuyet, rdNCC.Checked, maNguon, dtChiTiet);

                MessageBox.Show(guiDuyet ? "Đã gửi đề xuất thành công. Mã phiếu: " + ma
                                         : "Đã lưu nháp phiếu " + ma + ".",
                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (maSua != "")
                {
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                    LamMoi();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== HỦY / MỚI / SỬA =====================
        // Hủy phiếu: bỏ những gì đang nhập, không lưu gì vào CSDL
        private void btnHuy_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Hủy phiếu? Thông tin chưa lưu sẽ bị mất.", "Xác nhận",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (maSua != "")
                this.Close();
            else
                LamMoi();
        }
        private void LamMoi()
        {
            dangNapDuLieu = true;
            rdNCC.Checked = true;
            dangNapDuLieu = false;
            TaiNguonNhap("");
            txtTimkiem.Text = "";
            dtChiTiet.Rows.Clear();
            CapNhatTongTien();
        }
        private void NapPhieuSua()
        {
            try
            {
                DataRow phieu;
                DataTable ct;
                PhieudexuatBLL.LayPhieuDeSua(maSua, out phieu, out ct);

                guna2HtmlLabel5.Text = "SỬA ĐƠN ĐỀ XUẤT NHẬP HÀNG";
                this.Text = "SỬA ĐƠN ĐỀ XUẤT NHẬP HÀNG - " + maSua;

                bool laNCC = phieu["mancc"] != DBNull.Value;
                dangNapDuLieu = true;
                rdNCC.Checked = laNCC;
                rdXuong.Checked = !laNCC;
                dangNapDuLieu = false;
                TaiNguonNhap(Convert.ToString(laNCC ? phieu["mancc"] : phieu["maxuong"]));

                dtChiTiet.Rows.Clear();
                foreach (DataRow r in ct.Rows)
                    dtChiTiet.ImportRow(r);
                CapNhatTongTien();

                if (Convert.ToString(phieu["trangthai"]) == PhieudexuatBLL.TT_DX_TUCHOI)
                {
                    MessageBox.Show("Phiếu " + maSua + " đã bị từ chối.\n\nLý do: " + Convert.ToString(phieu["lydo"]) +
                                    "\n\nChỉnh sửa rồi bấm \"Gửi đề xuất\" để gửi lại xin duyệt.",
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        // ===================== Designer đang gắn sẵn, giữ lại để không lỗi build =====================
        private void btnThemNCC_Click(object sender, EventArgs e)
        {
        }
        private void cboNCC_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
        private void guna2Panel3_Paint(object sender, PaintEventArgs e)
        {
        }
        private void label8_Click(object sender, EventArgs e)
        {
        }
        private void dtpThoigian_ValueChanged(object sender, EventArgs e)
        {
        }
        private void label5_Click(object sender, EventArgs e)
        {
        }
    }
}