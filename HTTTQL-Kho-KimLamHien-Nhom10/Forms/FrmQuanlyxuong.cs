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
    public partial class FrmQuanlyxuong : Form
    {
        private const bool LA_NCC = false;
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        private bool duocQuanLy = false;   // chỉ Quản lý kho và Giám đốc được thêm / sửa / khóa
        public FrmQuanlyxuong()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyxuong_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
                txtMaNCC.IconLeft = Image.FromFile(Application.StartupPath + @"\Images\User\ql8.png");
                btnSua.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql6.png");
                btnThem.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql3.png");
                btnKhoa.Image = Image.FromFile(Application.StartupPath + @"\Images\User\ql7.png");
            }
            catch { }

            dtgridX.ReadOnly = true;
            dtgridX.AllowUserToAddRows = false;
            dtgridX.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridX.MultiSelect = false;
            dtgridX.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            txtMaNCC.ReadOnly = false;   // ô tìm theo mã
            txtMaNCC.PlaceholderText = "Nhập mã xưởng...";
            duocQuanLy = NguonnhapBLL.DuocQuanLy();
            btnThem.Enabled = duocQuanLy;
            txtTimkiem.PlaceholderText = "Nhập tên xưởng...";
            label4.AutoSize = true;
            label5.AutoSize = true;
            label2.AutoSize = true;

            // Thay item mẫu của Designer: "Tất cả", "Hoạt động", "Ngưng hoạt động"
            dangDatGiaTri = true;
            cboTrangthai.Items.Clear();
            cboTrangthai.Items.AddRange(NguonnhapBLL.DanhSachLocTrangThai());
            cboTrangthai.SelectedIndex = 0;
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            txtTimkiem.TextChanged -= txtTimkiem_TextChanged;
            txtTimkiem.TextChanged += txtTimkiem_TextChanged;
            txtMaNCC.TextChanged -= txtMa_TextChanged;
            txtMaNCC.TextChanged += txtMa_TextChanged;
            cboTrangthai.SelectedIndexChanged -= cboTrangthai_SelectedIndexChanged;
            cboTrangthai.SelectedIndexChanged += cboTrangthai_SelectedIndexChanged;
            dtgridX.SelectionChanged -= grid_SelectionChanged;
            dtgridX.SelectionChanged += grid_SelectionChanged;
            dtgridX.CellDoubleClick -= grid_CellDoubleClick;
            dtgridX.CellDoubleClick += grid_CellDoubleClick;
            dtgridX.CellFormatting -= grid_CellFormatting;
            dtgridX.CellFormatting += grid_CellFormatting;
            // Lưới nạp lại dữ liệu thì đặt lại độ rộng cột
            dtgridX.DataBindingComplete -= grid_DataBindingComplete;
            dtgridX.DataBindingComplete += grid_DataBindingComplete;
            btnThem.Click -= btnThem_Click;
            btnThem.Click += btnThem_Click;
            btnSua.Click -= btnSua_Click;
            btnSua.Click += btnSua_Click;
            btnKhoa.Click -= btnKhoa_Click;
            btnKhoa.Click += btnKhoa_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(null);
        }
        // ===================== TẢI DỮ LIỆU =====================
        // maChon: mã cần chọn lại sau khi tải (vừa thêm / sửa / khóa)
        private void TaiDuLieu(string maChon)
        {
            try
            {
                DataTable dt = NguonnhapBLL.LayDanhSach(LA_NCC, txtTimkiem.Text, txtMaNCC.Text, Convert.ToString(cboTrangthai.SelectedItem));
                dtHienTai = dt;
                dtgridX.DataSource = dt;

                DatTieuDe("ma", "Mã xưởng");
                DatTieuDe("ten", "Tên xưởng");
                DatTieuDe("sdt", "Số điện thoại");
                DatTieuDe("diachi", "Địa chỉ");
                DatTieuDe("trangthai", "Trạng thái");
                DatTieuDe("sophieunhap", "Số phiếu nhập");
                DinhDangCot();

                int tong, hoatDong, ngung;
                NguonnhapBLL.DemTrangThai(dt, out tong, out hoatDong, out ngung);
                label4.Text = "Tổng đơn vị xưởng: " + tong;
                label5.Text = "Đang hợp tác: " + hoatDong;
                label2.Text = "Ngừng hợp tác: " + ngung;

                if (!string.IsNullOrEmpty(maChon))
                {
                    foreach (DataGridViewRow row in dtgridX.Rows)
                    {
                        if (Convert.ToString(row.Cells["ma"].Value) == maChon)
                        {
                            dtgridX.CurrentCell = row.Cells["ten"];
                            break;
                        }
                    }
                }
                HienDongDangChon();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được dữ liệu: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridX.Columns.Contains(cot))
                dtgridX.Columns[cot].HeaderText = tieuDe;
        }
        private void grid_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            DinhDangCot();
        }
        // Độ rộng: tên và địa chỉ chia nhau phần còn trống, các cột khác vừa đủ nội dung.
        private void DinhDangCot()
        {
            foreach (DataGridViewColumn c in dtgridX.Columns)
            {
                c.AutoSizeMode = (c.Name == "ten" || c.Name == "diachi")
                    ? DataGridViewAutoSizeColumnMode.Fill
                    : DataGridViewAutoSizeColumnMode.AllCells;
            }
            if (dtgridX.Columns.Contains("sophieunhap"))
                dtgridX.Columns["sophieunhap"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        // Đơn vị ngưng hoạt động hiện màu xám
        private void grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dtgridX.Columns.Contains("trangthai")) return;
            if (!NguonnhapBLL.DangHoatDong(Convert.ToString(dtgridX.Rows[e.RowIndex].Cells["trangthai"].Value)))
                e.CellStyle.ForeColor = Color.Gray;
        }
        private DataRow LayDongChon()
        {
            if (dtgridX.CurrentRow == null) return null;
            DataRowView drv = dtgridX.CurrentRow.DataBoundItem as DataRowView;
            return drv == null ? null : drv.Row;
        }
        private void grid_SelectionChanged(object sender, EventArgs e)
        {
            HienDongDangChon();
        }
        // Nút Sửa / Khóa theo dòng đang chọn; nút Khóa đổi chữ theo trạng thái
        private void HienDongDangChon()
        {
            DataRow r = LayDongChon();
            btnSua.Enabled = duocQuanLy && r != null;
            btnKhoa.Enabled = duocQuanLy && r != null;
            btnKhoa.Text = (r == null || NguonnhapBLL.DangHoatDong(Convert.ToString(r["trangthai"]))) ? "Khóa" : "Mở khóa";
        }
        // ===================== LỌC =====================
        private void txtTimkiem_TextChanged(object sender, EventArgs e)
        {
            TaiDuLieu(null);
        }
        private void txtMa_TextChanged(object sender, EventArgs e)
        {
            TaiDuLieu(null);
        }
        private void cboTrangthai_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangDatGiaTri) return;
            TaiDuLieu(null);
        }
        // ===================== THÊM / SỬA =====================
        private void btnThem_Click(object sender, EventArgs e)
        {
            using (FrmThemxuong f = new FrmThemxuong())
            {
                if (f.ShowDialog() == DialogResult.OK)
                    TaiDuLieu(f.MaXuongMoi);
            }
        }
        private void btnSua_Click(object sender, EventArgs e)
        {
            Sua();
        }
        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            Sua();
        }
        private void Sua()
        {
            if (!duocQuanLy) return;
            DataRow r = LayDongChon();
            if (r == null)
            {
                MessageBox.Show("Vui lòng chọn xưởng cần sửa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string ma = Convert.ToString(r["ma"]);
            using (FrmThemxuong f = new FrmThemxuong("SUA", ma))
            {
                if (f.ShowDialog() == DialogResult.OK)
                    TaiDuLieu(ma);
            }
        }
        // ===================== KHÓA / MỞ KHÓA =====================
        private void btnKhoa_Click(object sender, EventArgs e)
        {
            DataRow r = LayDongChon();
            if (r == null)
            {
                MessageBox.Show("Vui lòng chọn xưởng cần khóa / mở khóa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string ma = Convert.ToString(r["ma"]);
            string ten = Convert.ToString(r["ten"]);
            string tt = Convert.ToString(r["trangthai"]);
            bool khoa = NguonnhapBLL.DangHoatDong(tt);

            string hoi;
            if (khoa)
            {
                hoi = "Khóa (ngừng hợp tác) xưởng \"" + ten + "\"?\n" +
                      "Sau khi khóa sẽ không chọn được xưởng này khi lập đơn đề xuất mới.";
                try
                {
                    int soDx = NguonnhapBLL.DemDeXuatDangXuLy(LA_NCC, ma);
                    if (soDx > 0)
                        hoi += "\n\nLưu ý: xưởng này còn " + soDx + " đơn đề xuất chưa nhập kho " +
                               "(nháp / chờ duyệt / đã duyệt). Các đơn này vẫn giữ nguyên.";
                }
                catch { }
            }
            else
            {
                hoi = "Mở khóa (hợp tác lại) xưởng \"" + ten + "\"?";
            }

            if (MessageBox.Show(hoi, "Xác nhận", MessageBoxButtons.YesNo,
                                khoa ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string moi = NguonnhapBLL.DoiTrangThai(LA_NCC, ma, tt);
                MessageBox.Show((NguonnhapBLL.DangHoatDong(moi) ? "Đã mở khóa " : "Đã khóa ") + "xưởng \"" + ten + "\".",
                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu(ma);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                TaiDuLieu(ma);
            }
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // Designer đang gắn sẵn các handler này
        private void guna2ShadowPanel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void txtMaNCC_TextChanged(object sender, EventArgs e)
        {

        }
    }
}