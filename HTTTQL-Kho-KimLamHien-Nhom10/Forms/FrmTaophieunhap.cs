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
    public partial class FrmTaophieunhap : Form
    {
        private DataTable dtChiTiet;
        private bool dangNapDuLieu = false;
        public FrmTaophieunhap()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmTaophieunhap_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            // Ngày nhập kho luôn là hôm nay: chỉ cho chọn đúng ngày hôm nay
            dtpNgay.Value = DateTime.Today;
            dtpNgay.MinDate = DateTime.Today;
            dtpNgay.MaxDate = DateTime.Today;

            txtTimkiem.PlaceholderText = "Nhập tên nhà cung cấp / xưởng rồi bấm Tìm kiếm";
            txtLydo.Multiline = true;
            txtLydo.MaxLength = 255;

            dtgridNhapkho.ReadOnly = false;
            dtgridNhapkho.AllowUserToAddRows = false;
            dtgridNhapkho.AllowUserToDeleteRows = false;
            dtgridNhapkho.EditMode = DataGridViewEditMode.EditOnEnter;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboPhieudexuat.SelectedIndexChanged -= cboPhieudexuat_SelectedIndexChanged;
            cboPhieudexuat.SelectedIndexChanged += cboPhieudexuat_SelectedIndexChanged;
            btnTimkiem.Click -= btnTimkiem_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            txtTimkiem.KeyDown -= txtTimkiem_KeyDown;
            txtTimkiem.KeyDown += txtTimkiem_KeyDown;
            txtTimkiem.TextChanged -= txtTimkiem_TextChanged;
            txtTimkiem.TextChanged += txtTimkiem_TextChanged;
            dtgridNhapkho.CellEndEdit -= dtgridNhapkho_CellEndEdit;
            dtgridNhapkho.CellEndEdit += dtgridNhapkho_CellEndEdit;
            dtgridNhapkho.DataError -= dtgridNhapkho_DataError;
            dtgridNhapkho.DataError += dtgridNhapkho_DataError;
            dtgridNhapkho.CellFormatting -= dtgridNhapkho_CellFormatting;
            dtgridNhapkho.CellFormatting += dtgridNhapkho_CellFormatting;
            dtgridNhapkho.SelectionChanged -= dtgridNhapkho_SelectionChanged;
            dtgridNhapkho.SelectionChanged += dtgridNhapkho_SelectionChanged;
            txtLydo.TextChanged -= txtLydo_TextChanged;
            txtLydo.TextChanged += txtLydo_TextChanged;
            btnXacnhan.Click -= btnXacnhan_Click;
            btnXacnhan.Click += btnXacnhan_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDeXuat("");
        }
        // ===================== PHIẾU ĐỀ XUẤT ĐÃ DUYỆT =====================
        // Trả về số phiếu tìm được
        private int TaiDeXuat(string tukhoa)
        {
            try
            {
                DataTable dt = PhieunhapBLL.LayDeXuatCombo(tukhoa);
                if (dt.Rows.Count == 0 && tukhoa.Trim() != "") return 0;   // giữ nguyên danh sách đang có

                dangNapDuLieu = true;
                cboPhieudexuat.DataSource = null;
                cboPhieudexuat.Items.Clear();
                cboPhieudexuat.DisplayMember = "hienthi";
                cboPhieudexuat.ValueMember = "madexuat";
                cboPhieudexuat.DataSource = dt;
                cboPhieudexuat.SelectedIndex = dt.Rows.Count > 0 ? 0 : -1;
                dangNapDuLieu = false;

                // Nạp chi tiết của phiếu đang hiện trong combobox (phiếu đầu tiên)
                NapChiTiet();
                return dt.Rows.Count;
            }
            catch (Exception ex)
            {
                dangNapDuLieu = false;
                MessageBox.Show("Không tải được danh sách phiếu đề xuất: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return -1;
            }
        }
        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            TimKiem();
        }
        private void txtTimkiem_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TimKiem();
            }
        }
        // Xóa hết từ khóa = bỏ lọc, hiện lại tất cả phiếu đề xuất đã duyệt
        private void txtTimkiem_TextChanged(object sender, EventArgs e)
        {
            if (txtTimkiem.Text.Trim() == "")
                TaiDeXuat("");
        }
        private void TimKiem()
        {
            string tukhoa = txtTimkiem.Text.Trim();
            if (tukhoa == "")
            {
                TaiDeXuat("");
                return;
            }
            if (TaiDeXuat(tukhoa) == 0)
            {
                MessageBox.Show("Không có phiếu đề xuất đã duyệt nào của đơn vị \"" + tukhoa + "\".", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void cboPhieudexuat_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangNapDuLieu) return;
            NapChiTiet();
        }
        private void NapChiTiet()
        {
            string ma = Convert.ToString(cboPhieudexuat.SelectedValue) ?? "";
            if (ma == "")
            {
                XoaChiTiet();
                return;
            }
            try
            {
                dtChiTiet = PhieunhapBLL.LayChiTietNhap(ma);
                GanChiTiet();
                CapNhatChenhLech();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được chi tiết phiếu đề xuất: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== LƯỚI NHẬP KHO =====================
        private void GanChiTiet()
        {
            dtgridNhapkho.DataSource = dtChiTiet;

            DatTieuDe("mahang", "Mã hàng");
            DatTieuDe("tenhang", "Tên hàng");
            DatTieuDe("tenkho", "Kho");
            DatTieuDe("soluongdk", "SL đề xuất");
            DatTieuDe("soluong", "SL thực nhận");
            DatTieuDe("chenhlech", "Chênh lệch");
            DatTieuDe("tl_vang_bac", "TL vàng/bạc");
            DatTieuDe("tl_da", "TL đá");
            DatTieuDe("tl_sp", "TL sản phẩm");
            DatTieuDe("dongianhap", "Đơn giá nhập");
            DatTieuDe("tiencong", "Tiền công");
            DatTieuDe("thanhtien", "Thành tiền");
            DatTieuDe("lydo", "Lý do chênh lệch");
            dtgridNhapkho.Columns["dongianhap"].DefaultCellStyle.Format = "N0";
            dtgridNhapkho.Columns["tiencong"].DefaultCellStyle.Format = "N0";
            dtgridNhapkho.Columns["thanhtien"].DefaultCellStyle.Format = "N0";

            // Chỉ cho sửa: số lượng thực nhận, trọng lượng, đơn giá nhập, tiền công
            string[] cotSua = { "soluong", "tl_vang_bac", "tl_da", "dongianhap", "tiencong" };
            foreach (DataGridViewColumn c in dtgridNhapkho.Columns)
            {
                c.ReadOnly = !cotSua.Contains(c.Name);
                if (!c.ReadOnly) c.DefaultCellStyle.BackColor = Color.LightYellow;
            }
        }
        private void XoaChiTiet()
        {
            dtChiTiet = null;
            dtgridNhapkho.DataSource = null;
            CapNhatChenhLech();
        }
        private void dtgridNhapkho_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataRowView drv = dtgridNhapkho.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            PhieunhapBLL.TinhDong(drv.Row);
            CapNhatChenhLech();
        }
        // Gõ chữ hoặc số sai định dạng
        private void dtgridNhapkho_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            string cot = dtgridNhapkho.Columns[e.ColumnIndex].Name;
            MessageBox.Show(cot == "soluong" ? "Số lượng thực nhận phải là số nguyên." : "Giá trị phải là số.", "Lỗi",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            e.Cancel = true;
        }
        // Tô đỏ nhạt các dòng có số lượng thực nhận khác đề xuất
        private void dtgridNhapkho_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dtChiTiet == null) return;
            DataRowView drv = dtgridNhapkho.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            if (Convert.ToInt32(drv.Row["chenhlech"]) != 0)
            {
                e.CellStyle.BackColor = Color.MistyRose;
                e.CellStyle.ForeColor = Color.DarkRed;
            }
        }
        // Cập nhật tổng tiền; có dòng chênh lệch thì hiện cảnh báo và mở ô lý do
        private void CapNhatChenhLech()
        {
            lblTongtien.Text = "TỔNG TIỀN: " + PhieunhapBLL.TinhTongTien(dtChiTiet).ToString("N0") + " đ";

            int soDong = dtChiTiet == null ? 0 : PhieunhapBLL.DemDongChenhLech(dtChiTiet);
            lblThongbao1.Visible = soDong > 0;
            lblThongbao.Visible = soDong > 0;
            lblThongbao.Text = "Có " + soDong + " dòng bị chênh lệch!";
            dtgridNhapkho.Invalidate();
            HienLyDoDongChon();
        }
        // ===================== LÝ DO CHÊNH LỆCH TỪNG DÒNG =====================
        // Ô lý do bên phải là lý do của dòng đang chọn trong lưới
        private DataRow LayDongChon()
        {
            if (dtChiTiet == null || dtgridNhapkho.CurrentRow == null) return null;
            DataRowView drv = dtgridNhapkho.CurrentRow.DataBoundItem as DataRowView;
            return drv == null ? null : drv.Row;
        }
        private void HienLyDoDongChon()
        {
            DataRow r = LayDongChon();
            bool coChenhLech = r != null && Convert.ToInt32(r["chenhlech"]) != 0;

            dangNapDuLieu = true;
            txtLydo.Text = coChenhLech ? Convert.ToString(r["lydo"]) : "";
            dangNapDuLieu = false;
            txtLydo.Enabled = coChenhLech;
            label4.Text = coChenhLech ? "Lý do chênh lệch của " + Convert.ToString(r["mahang"]) + "*:"
                                      : "Lý do chênh lệch*:";
        }
        private void dtgridNhapkho_SelectionChanged(object sender, EventArgs e)
        {
            HienLyDoDongChon();
        }
        private void txtLydo_TextChanged(object sender, EventArgs e)
        {
            if (dangNapDuLieu || !txtLydo.Enabled) return;
            DataRow r = LayDongChon();
            if (r == null) return;
            r["lydo"] = txtLydo.Text;
            dtgridNhapkho.InvalidateRow(dtgridNhapkho.CurrentRow.Index);
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridNhapkho.Columns.Contains(cot))
                dtgridNhapkho.Columns[cot].HeaderText = tieuDe;
        }
        // ===================== XÁC NHẬN NHẬP KHO =====================
        private void btnXacnhan_Click(object sender, EventArgs e)
        {
            dtgridNhapkho.EndEdit();
            string madexuat = Convert.ToString(cboPhieudexuat.SelectedValue) ?? "";
            if (madexuat == "" || dtChiTiet == null)
            {
                MessageBox.Show("Vui lòng chọn phiếu đề xuất đã duyệt.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Dòng chênh lệch chưa có lý do: chọn dòng đó và bắt nhập lý do
            int thieu = PhieunhapBLL.LayDongThieuLyDo(dtChiTiet);
            if (thieu >= 0)
            {
                MessageBox.Show("Vui lòng nhập lý do chênh lệch cho mặt hàng \"" +
                                Convert.ToString(dtChiTiet.Rows[thieu]["tenhang"]) + "\".", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dtgridNhapkho.CurrentCell = dtgridNhapkho.Rows[thieu].Cells["mahang"];
                txtLydo.Focus();
                return;
            }

            // Luồng phụ: thực nhận nhiều hơn đề xuất -> cảnh báo, hỏi xác nhận
            List<string> vuot = PhieunhapBLL.LayDongVuotDeXuat(dtChiTiet);
            if (vuot.Count > 0 &&
                MessageBox.Show("Số lượng thực nhận vượt số lượng đề xuất:\n\n" + string.Join("\n", vuot) +
                                "\n\nVẫn tiếp tục nhập kho?", "Cảnh báo",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            if (MessageBox.Show("Xác nhận nhập kho theo phiếu đề xuất " + madexuat + "?\n" +
                                "Hệ thống sẽ cộng tồn kho và tính lại giá vốn bình quân.",
                                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string ma = PhieunhapBLL.NhapKho(madexuat, dtChiTiet);
                MessageBox.Show("Đã hoàn tất.\nMã phiếu nhập: " + ma, "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Phiếu đề xuất vừa nhập không còn "Đã duyệt" nên tải lại danh sách
                txtTimkiem.Text = "";
                TaiDeXuat("");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== HỦY TRƯỚC KHI LƯU =====================
        // Đang chọn phiếu thì hỏi lại; đồng ý thì đóng form, không ghi gì vào CSDL
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            if (dtChiTiet != null &&
                MessageBox.Show("Bạn có chắc muốn hủy không?\nThông tin nhập kho chưa lưu sẽ bị mất.", "Xác nhận",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            this.Close();
        }
    }
}