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
    public partial class FrmQuanlyphieunhap : Form
    {
        private DataTable dtHienTai;
        private bool dangDatGiaTri = false;
        public FrmQuanlyphieunhap()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }

        private void FrmQuanlyphieunhap_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            dtgridPhieunhapkho.ReadOnly = true;
            dtgridPhieunhapkho.AllowUserToAddRows = false;
            dtgridPhieunhapkho.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridPhieunhapkho.MultiSelect = false;

            // Chỉ Quản lý kho được hủy phiếu nhập
            btnHuy.Visible = session.LaQuanLyKho();

            dangDatGiaTri = true;
            try
            {
                // Designer có sẵn item mẫu, xóa đi rồi nạp từ CSDL
                cboTenNCC.Items.Clear();
                cboTenNCC.DisplayMember = "ten";
                cboTenNCC.ValueMember = "ma";
                cboTenNCC.DataSource = PhieunhapBLL.LayNguonCombo();

                cboTenNV.Items.Clear();
                cboTenNV.DisplayMember = "tennv";
                cboTenNV.ValueMember = "manv";
                cboTenNV.DataSource = PhieunhapBLL.LayNhanVienCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách nguồn nhập / nhân viên: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DatMacDinh();
            dangDatGiaTri = false;

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboTenNCC.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboTenNCC.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            cboTenNV.SelectedIndexChanged -= cboLoc_SelectedIndexChanged;
            cboTenNV.SelectedIndexChanged += cboLoc_SelectedIndexChanged;
            btnLoc.Click -= btnLoc_Click;
            btnLoc.Click += btnLoc_Click;
            guna2Xoaloc.Click -= guna2Xoaloc_Click;
            guna2Xoaloc.Click += guna2Xoaloc_Click;
            btnXemchitiet.Click -= btnXemchitiet_Click;
            btnXemchitiet.Click += btnXemchitiet_Click;
            dtgridPhieunhapkho.CellDoubleClick -= dtgridPhieunhapkho_CellDoubleClick;
            dtgridPhieunhapkho.CellDoubleClick += dtgridPhieunhapkho_CellDoubleClick;
            dtgridPhieunhapkho.CellFormatting -= dtgridPhieunhapkho_CellFormatting;
            dtgridPhieunhapkho.CellFormatting += dtgridPhieunhapkho_CellFormatting;
            btnHuy.Click -= btnHuy_Click;
            btnHuy.Click += btnHuy_Click;
            btnXuatexcel.Click -= btnXuatexcel_Click;
            btnXuatexcel.Click += btnXuatexcel_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu(false);
        }
        // Mặc định: tất cả nguồn, tất cả nhân viên, tất cả ngày (từ phiếu nhập đầu tiên đến hôm nay)
        private void DatMacDinh()
        {
            if (cboTenNCC.Items.Count > 0) cboTenNCC.SelectedIndex = 0;
            if (cboTenNV.Items.Count > 0) cboTenNV.SelectedIndex = 0;
            try
            {
                dtpNgay1.Value = PhieunhapBLL.LayNgayBatDauMacDinh();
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
                string nguon = Convert.ToString(cboTenNCC.SelectedValue) ?? "";
                string manv = Convert.ToString(cboTenNV.SelectedValue) ?? "";

                DataTable dt = PhieunhapBLL.LayDanhSachPhieuNhap(nguon, manv, dtpNgay1.Value, dtpNgay2.Value);
                dtHienTai = dt;
                dtgridPhieunhapkho.DataSource = dt;

                DatTieuDe("maphieunhap", "Mã phiếu nhập");
                DatTieuDe("ngaynhap", "Ngày nhập");
                DatTieuDe("madexuat", "Mã đề xuất");
                DatTieuDe("tennguon", "Nguồn nhập");
                DatTieuDe("tennv", "Nhân viên lập");
                DatTieuDe("tongmathang", "Số mặt hàng");
                DatTieuDe("tongtien", "Tổng tiền");
                DatTieuDe("trangthai", "Trạng thái");
                DatTieuDe("tennvhuy", "Nhân viên hủy");
                DatTieuDe("ngaycapnhat", "Ngày hủy");
                DatTieuDe("lydo", "Lý do hủy");
                DinhDang("ngaynhap", "dd/MM/yyyy HH:mm");
                DinhDang("ngaycapnhat", "dd/MM/yyyy HH:mm");
                DinhDang("tongtien", "N0");

                label15.Text = "TỔNG TIỀN: " + PhieunhapBLL.TinhTongTienDanhSach(dt).ToString("N0") + " đ";

                if (baoKhongCoDuLieu && dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy phiếu nhập nào phù hợp.", "Thông báo",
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
            if (dtgridPhieunhapkho.Columns.Contains(cot))
                dtgridPhieunhapkho.Columns[cot].HeaderText = tieuDe;
        }
        private void DinhDang(string cot, string dinhDang)
        {
            if (dtgridPhieunhapkho.Columns.Contains(cot))
                dtgridPhieunhapkho.Columns[cot].DefaultCellStyle.Format = dinhDang;
        }
        // Phiếu đã hủy hiện màu xám
        private void dtgridPhieunhapkho_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dtgridPhieunhapkho.Columns.Contains("trangthai")) return;
            if (Convert.ToString(dtgridPhieunhapkho.Rows[e.RowIndex].Cells["trangthai"].Value) == PhieunhapBLL.TT_NHAP_DAHUY)
                e.CellStyle.ForeColor = Color.Gray;
        }
        private string LayMaDangChon()
        {
            if (dtgridPhieunhapkho.CurrentRow == null || !dtgridPhieunhapkho.Columns.Contains("maphieunhap")) return "";
            return Convert.ToString(dtgridPhieunhapkho.CurrentRow.Cells["maphieunhap"].Value);
        }
        // ===================== LỌC =====================
        // Đổi combobox thì lọc ngay; đổi ngày thì bấm Lọc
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
                MessageBox.Show("Vui lòng chọn một phiếu nhập.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            XemChiTiet(ma);
        }
        private void dtgridPhieunhapkho_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            XemChiTiet(Convert.ToString(dtgridPhieunhapkho.Rows[e.RowIndex].Cells["maphieunhap"].Value));
        }
        private void XemChiTiet(string ma)
        {
            try
            {
                DataRow p = PhieunhapBLL.LayPhieuNhap(ma);
                DataTable ct = PhieunhapBLL.LayChiTietPhieuNhap(ma);

                string thongTin = "Mã phiếu nhập: " + ma +
                                  "     Ngày nhập: " + Convert.ToDateTime(p["ngaynhap"]).ToString("dd/MM/yyyy HH:mm") +
                                  "     Mã đề xuất: " + Convert.ToString(p["madexuat"]) +
                                  "\nNguồn nhập: " + Convert.ToString(p["tennguon"]) +
                                  "     Nhân viên lập: " + Convert.ToString(p["tennv"]) +
                                  "\nTrạng thái: " + Convert.ToString(p["trangthai"]) +
                                  "     Tổng tiền: " + Convert.ToDecimal(p["tongtien"]).ToString("N0") + " đ";
                if (Convert.ToString(p["trangthai"]) == PhieunhapBLL.TT_NHAP_DAHUY)
                    thongTin += "\nĐã hủy bởi " + Convert.ToString(p["tennvhuy"]) +
                                (p["ngaycapnhat"] == DBNull.Value ? "" : " lúc " + Convert.ToDateTime(p["ngaycapnhat"]).ToString("dd/MM/yyyy HH:mm")) +
                                ". Lý do: " + Convert.ToString(p["lydo"]);

                Hopthoai.XemBang("Chi tiết phiếu nhập " + ma, thongTin, ct,
                    new[] { "mahang", "tenhang", "tenkho", "soluong", "tl_vang_bac", "tl_da", "tl_sp",
                            "dongianhap", "tiencong", "thanhtien", "lydo" },
                    new[] { "Mã hàng", "Tên hàng", "Kho", "SL", "TL vàng/bạc", "TL đá", "TL SP",
                            "Đơn giá nhập", "Tiền công", "Thành tiền", "Lý do chênh lệch" },
                    new[] { "dongianhap", "tiencong", "thanhtien" });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ===================== HỦY PHIẾU NHẬP =====================
        private void btnHuy_Click(object sender, EventArgs e)
        {
            string ma = LayMaDangChon();
            if (ma == "")
            {
                MessageBox.Show("Vui lòng chọn phiếu nhập cần hủy.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                // Không thỏa điều kiện (đã hủy, hàng đã bán...) thì báo ngay, không hỏi lý do
                PhieunhapBLL.KiemTraDuocHuy(ma);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string lydo = Hopthoai.NhapLyDo("Hủy phiếu nhập " + ma, "Lý do hủy phiếu nhập " + ma + " (*):");
            if (lydo == null) return;

            if (MessageBox.Show("Hủy phiếu nhập " + ma + "?\n" +
                                "Hệ thống sẽ trừ lại tồn kho, tính lại giá vốn và đưa phiếu đề xuất về \"Đã duyệt\".",
                                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                PhieunhapBLL.HuyPhieuNhap(ma, lydo);
                MessageBox.Show("Hủy phiếu thành công.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                sfd.FileName = "DanhSachPhieuNhap_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string tieuDe = "DANH SÁCH PHIẾU NHẬP KHO từ " + dtpNgay1.Value.ToString("dd/MM/yyyy") +
                                    " đến " + dtpNgay2.Value.ToString("dd/MM/yyyy");
                    PhieunhapBLL.XuatExcelDanhSach(dtHienTai, sfd.FileName, tieuDe);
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