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
    public partial class FrmXulychenhlechkiemke : Form
    {
        private readonly string maPhieu;
        private DataTable dtChenhLech;
        private bool dangNap = false;   // đang đổ dữ liệu dòng lên ô nhập, không ghi ngược
        private bool daThayDoi = false;
        private bool daLuu = false;

        public FrmXulychenhlechkiemke() : this(null)
        {
        }
        // maphieukiemke: phiếu kiểm kê "Chờ xử lý" cần xử lý chênh lệch
        public FrmXulychenhlechkiemke(string maphieukiemke)
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            maPhieu = maphieukiemke;
        }

        private void FrmXulychenhlechkiemke_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            // Thông tin phiếu chỉ để xem
            txtTenKH.ReadOnly = true;
            guna2TextBox1.ReadOnly = true;
            guna2TextBox2.ReadOnly = true;
            dtpThoigian.Enabled = false;
            txtLydo.MaxLength = 255;
            btnGui.Text = "Lưu xử lý";
            btnGui.Top = btnHuy.Top;
            btnGui.Visible = true;
            btnGui.BringToFront();
            btnHuy.Text = "Hủy";

            dtgridPhieudx.ReadOnly = true;
            dtgridPhieudx.AllowUserToAddRows = false;
            dtgridPhieudx.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridPhieudx.MultiSelect = false;

            // Designer có item mẫu, thay bằng các phương án xử lý
            cboTrangthai.DataSource = null;
            cboTrangthai.Items.Clear();
            cboTrangthai.Items.AddRange(KiemkeBLL.DanhSachPhuongAn());
            cboTrangthai.DropDownStyle = ComboBoxStyle.DropDownList;

            if (!TaiPhieu())
            {
                // Không xử lý được thì đóng form sau khi Load xong
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            dtgridPhieudx.SelectionChanged -= dtgridPhieudx_SelectionChanged;
            dtgridPhieudx.SelectionChanged += dtgridPhieudx_SelectionChanged;
            dtgridPhieudx.CellFormatting -= dtgridPhieudx_CellFormatting;
            dtgridPhieudx.CellFormatting += dtgridPhieudx_CellFormatting;
            cboTrangthai.SelectedIndexChanged -= cboTrangthai_SelectedIndexChanged;
            cboTrangthai.SelectedIndexChanged += cboTrangthai_SelectedIndexChanged;
            txtLydo.TextChanged -= txtLydo_TextChanged;
            txtLydo.TextChanged += txtLydo_TextChanged;
            btnGui.Click -= btnGui_Click;
            btnGui.Click += btnGui_Click;
            btnHuy.Click -= btnHuy_Click;
            btnHuy.Click += btnHuy_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;
            this.FormClosing -= FrmXulychenhlechkiemke_FormClosing;
            this.FormClosing += FrmXulychenhlechkiemke_FormClosing;

            HienDongDangChon();
        }
        // ===================== TẢI PHIẾU =====================
        private bool TaiPhieu()
        {
            if (string.IsNullOrEmpty(maPhieu))
            {
                MessageBox.Show("Chưa chọn phiếu kiểm kê cần xử lý.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            try
            {
                DataRow p;
                KiemkeBLL.LayPhieuXuLy(maPhieu, out p, out dtChenhLech);

                txtTenKH.Text = Convert.ToString(p["tenkho"]);
                guna2TextBox1.Text = maPhieu;
                dtpThoigian.Value = Convert.ToDateTime(p["ngaykiemke"]);
                guna2TextBox2.Text = Convert.ToString(p["manv"]);

                dangNap = true;
                dtgridPhieudx.DataSource = dtChenhLech;
                DatTieuDe("mahang", "Mã hàng");
                DatTieuDe("tenhang", "Tên hàng");
                DatTieuDe("soluonght", "SL hệ thống");
                DatTieuDe("soluongtt", "SL thực tế");
                DatTieuDe("chenhlech", "Chênh lệch");
                DatTieuDe("tonhientai", "Tồn hiện tại");
                DatTieuDe("phuongan", "Phương án");
                DatTieuDe("nguyennhan", "Nguyên nhân / ghi chú");
                dangNap = false;
                return true;
            }
            catch (Exception ex)
            {
                dangNap = false;
                MessageBox.Show(ex.Message, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridPhieudx.Columns.Contains(cot))
                dtgridPhieudx.Columns[cot].HeaderText = tieuDe;
        }
        private DataRow LayDongChon()
        {
            if (dtgridPhieudx.CurrentRow == null) return null;
            DataRowView drv = dtgridPhieudx.CurrentRow.DataBoundItem as DataRowView;
            return drv == null ? null : drv.Row;
        }
        // Dòng chưa đủ phương án / nguyên nhân: nền đỏ nhạt. Đủ rồi: nền xanh nhạt.
        private void dtgridPhieudx_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dtChenhLech == null) return;
            DataRowView drv = dtgridPhieudx.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;
            e.CellStyle.BackColor = KiemkeBLL.DongDaDu(drv.Row) ? Color.Honeydew : Color.MistyRose;
        }
        // ===================== NHẬP PHƯƠNG ÁN CHO TỪNG DÒNG =====================
        private void dtgridPhieudx_SelectionChanged(object sender, EventArgs e)
        {
            if (dangNap) return;
            HienDongDangChon();
        }
        // Đưa phương án và nguyên nhân của dòng đang chọn lên combobox / ô lý do
        private void HienDongDangChon()
        {
            DataRow r = LayDongChon();
            dangNap = true;
            if (r == null)
            {
                cboTrangthai.SelectedIndex = 0;
                txtLydo.Text = "";
            }
            else
            {
                int idx = cboTrangthai.Items.IndexOf(Convert.ToString(r["phuongan"]));
                cboTrangthai.SelectedIndex = idx > 0 ? idx : 0;
                txtLydo.Text = Convert.ToString(r["nguyennhan"]);
            }
            cboTrangthai.Enabled = r != null;
            txtLydo.Enabled = r != null;
            CapNhatNhanLyDo();
            dangNap = false;
        }
        // "Lý do khác" thì ô bên dưới là ghi chú, các phương án khác là nguyên nhân chênh lệch
        private void CapNhatNhanLyDo()
        {
            label6.Text = Convert.ToString(cboTrangthai.SelectedItem) == KiemkeBLL.PA_KHAC
                ? "Ghi chú (lý do khác)*:" : "Nguyên nhân chênh lệch*:";
        }
        private void cboTrangthai_SelectedIndexChanged(object sender, EventArgs e)
        {
            CapNhatNhanLyDo();
            if (dangNap) return;
            DataRow r = LayDongChon();
            if (r == null) return;
            r["phuongan"] = cboTrangthai.SelectedIndex > 0 ? Convert.ToString(cboTrangthai.SelectedItem) : "";
            daThayDoi = true;
            dtgridPhieudx.Invalidate();

            // Tồn kho đã thay đổi từ lúc kiểm kê: báo để người chọn biết tồn sẽ về bao nhiêu
            if (Convert.ToString(r["phuongan"]) == KiemkeBLL.PA_DIEUCHINH && KiemkeBLL.TonDaThayDoi(r))
            {
                MessageBox.Show("Đã có sự thay đổi tồn kho, hệ thống sẽ cập nhật lại tồn kho sau khi bạn điều chỉnh.\n\n" +
                                KiemkeBLL.MoTaThayDoiTon(r),
                                "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void txtLydo_TextChanged(object sender, EventArgs e)
        {
            if (dangNap) return;
            DataRow r = LayDongChon();
            if (r == null) return;
            r["nguyennhan"] = txtLydo.Text;
            daThayDoi = true;
            dtgridPhieudx.Invalidate();
        }
        // ===================== XÁC NHẬN ĐIỀU CHỈNH =====================
        private void btnGui_Click(object sender, EventArgs e)
        {
            if (dtChenhLech == null) return;

            // Luồng phụ 2: còn dòng chưa có phương án / nguyên nhân
            int dong = KiemkeBLL.LayDongChuaDu(dtChenhLech);
            if (dong >= 0)
            {
                ChonDong(dong);
                MessageBox.Show("Vui lòng chọn phương án xử lý và nhập nguyên nhân / ghi chú cho tất cả các dòng chênh lệch.\n" +
                                "Dòng chưa đủ: " + Convert.ToString(dtChenhLech.Rows[dong]["tenhang"]) + ".",
                                "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (cboTrangthai.SelectedIndex <= 0) cboTrangthai.Focus();
                else txtLydo.Focus();
                return;
            }

            int soDieuChinh = 0;
            foreach (DataRow r in dtChenhLech.Rows)
                if (Convert.ToString(r["phuongan"]) == KiemkeBLL.PA_DIEUCHINH) soDieuChinh++;

            string hoi = "Xác nhận xử lý " + dtChenhLech.Rows.Count + " dòng chênh lệch của phiếu " + maPhieu + "?\n" +
                         soDieuChinh + " dòng \"" + KiemkeBLL.PA_DIEUCHINH + "\" sẽ được cập nhật tồn kho theo số lượng thực tế.";
            List<string> tonThayDoi = KiemkeBLL.LayDongDieuChinhTonThayDoi(dtChenhLech);
            if (tonThayDoi.Count > 0)
                hoi += "\n\nĐã có sự thay đổi tồn kho, hệ thống sẽ cập nhật lại tồn kho sau khi bạn điều chỉnh:\n" +
                       string.Join("\n", tonThayDoi);
            if (MessageBox.Show(hoi, "Xác nhận", MessageBoxButtons.YesNo,
                                tonThayDoi.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                KiemkeBLL.XacNhanXuLy(maPhieu, dtChenhLech);
                daLuu = true;
                MessageBox.Show("Kiểm kê kho hoàn tất.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ChonDong(int i)
        {
            if (i < 0 || i >= dtgridPhieudx.Rows.Count) return;
            dtgridPhieudx.ClearSelection();
            dtgridPhieudx.CurrentCell = dtgridPhieudx.Rows[i].Cells[0];
            dtgridPhieudx.Rows[i].Selected = true;
            HienDongDangChon();
        }
        // ===================== THOÁT =====================
        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        // Luồng phụ 1: đóng màn hình khi đang nhập dở
        private void FrmXulychenhlechkiemke_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (daLuu || !daThayDoi) return;
            if (MessageBox.Show("Dữ liệu kiểm kê chưa được lưu, bạn có chắc muốn thoát không?", "Xác nhận",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                e.Cancel = true;
        }

        // Designer đang gắn sẵn các handler này
        private void guna2HtmlLabel2_Click(object sender, EventArgs e)
        {

        }

        private void guna2HtmlLabel3_Click(object sender, EventArgs e)
        {

        }

        private void label9_Click(object sender, EventArgs e)
        {

        }

        private void label7_Click(object sender, EventArgs e)
        {

        }
    }
}