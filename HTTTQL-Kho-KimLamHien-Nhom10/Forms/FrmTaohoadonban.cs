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
    public partial class FrmTaohoadonban : Form
    {
        private string maHDSua = "";      // rỗng = tạo mới, có mã = sửa hóa đơn tạm
        private string makhChon = "";
        private string sdtChon = "";
        private DataTable dtGio = HoadonBLL.TaoBangGio();
        private bool dangNapDuLieu = false;
        public FrmTaohoadonban()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
        }
        // Mở lại hóa đơn tạm (trạng thái "Chờ xác nhận") để sửa
        public FrmTaohoadonban(string mahd) : this()
        {
            maHDSua = mahd ?? "";
        }

        private void FrmTaohoadonban_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
                btnTimkiem.Image = Image.FromFile(Application.StartupPath + @"\Images\Login\ql4.png");
            }
            catch { }

            mskSDT.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
            txtTenKH.ReadOnly = true;
            txtDiachi.ReadOnly = true;
            txtGiamgia.PlaceholderText = "Nhập % giảm giá (0 - 100)";
            txtTimkiem.PlaceholderText = "Nhập tên hoặc mã hàng...";
            cboThanhtoan.SelectedIndex = 0;

            dtgridHang.ReadOnly = true;
            dtgridHang.AllowUserToAddRows = false;
            dtgridHang.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dtgridHang.MultiSelect = false;
            dtgridHoadon.ReadOnly = false;
            dtgridHoadon.AllowUserToAddRows = false;
            dtgridHoadon.AllowUserToDeleteRows = false;  // xóa dòng bằng nút "Xóa" ở cuối mỗi dòng

            dangNapDuLieu = true;
            cboLoaihang.DisplayMember = "tenloai";
            cboLoaihang.ValueMember = "maloai";
            cboLoaihang.DataSource = BaocaoBLL.LayLoaiHangCombo();
            cboLoaihang.SelectedIndex = 0;
            dangNapDuLieu = false;

            lblNVVal.Text = "Nhân viên: " + session.TenNhanVien;
            lblNgayVal.Text = "Ngày lập: " + DateTime.Now.ToString("dd/MM/yyyy");

            // -= trước để không gắn đôi nếu Designer đã gắn sẵn
            cboLoaihang.SelectedIndexChanged -= cboLoaihang_SelectedIndexChanged;
            cboLoaihang.SelectedIndexChanged += cboLoaihang_SelectedIndexChanged;
            txtTimkiem.TextChanged -= txtTimkiem_TextChanged;
            txtTimkiem.TextChanged += txtTimkiem_TextChanged;
            dtgridHang.CellDoubleClick -= dtgridHang_CellDoubleClick;
            dtgridHang.CellDoubleClick += dtgridHang_CellDoubleClick;
            dtgridHoadon.CellEndEdit -= dtgridHoadon_CellEndEdit;
            dtgridHoadon.CellEndEdit += dtgridHoadon_CellEndEdit;
            dtgridHoadon.DataError -= dtgridHoadon_DataError;
            dtgridHoadon.DataError += dtgridHoadon_DataError;
            dtgridHoadon.CellFormatting -= dtgridHoadon_CellFormatting;
            dtgridHoadon.CellFormatting += dtgridHoadon_CellFormatting;
            dtgridHoadon.CellContentClick -= dtgridHoadon_CellContentClick;
            dtgridHoadon.CellContentClick += dtgridHoadon_CellContentClick;
            txtGiamgia.TextChanged -= txtGiamgia_TextChanged;
            txtGiamgia.TextChanged += txtGiamgia_TextChanged;
            btnTimkiem.Click -= btnTimkiem_Click;
            btnTimkiem.Click += btnTimkiem_Click;
            mskSDT.KeyDown -= mskSDT_KeyDown;
            mskSDT.KeyDown += mskSDT_KeyDown;
            mskSDT.TextChanged -= mskSDT_TextChanged;
            mskSDT.TextChanged += mskSDT_TextChanged;
            btnThemKH.Click -= btnThemKH_Click;
            btnThemKH.Click += btnThemKH_Click;
            btnLuutam.Click -= btnLuutam_Click;
            btnLuutam.Click += btnLuutam_Click;
            btnHuy.Click -= btnHuy_Click;
            btnHuy.Click += btnHuy_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiHangHoa();
            if (maHDSua != "")
                NapHoaDonSua();
            else
                LamMoi();
        }
        // ===================== DANH SÁCH HÀNG HÓA =====================
        private void TaiHangHoa()
        {
            try
            {
                string maloai = Convert.ToString(cboLoaihang.SelectedValue) ?? "";
                dtgridHang.DataSource = HoadonBLL.LayHangHoa(maloai, txtTimkiem.Text);

                DatTieuDe(dtgridHang, "mahang", "Mã hàng");
                DatTieuDe(dtgridHang, "tenhang", "Tên hàng");
                DatTieuDe(dtgridHang, "dvt", "ĐVT");
                DatTieuDe(dtgridHang, "soluongton", "Tồn kho");
                DatTieuDe(dtgridHang, "giaban", "Giá bán");
                AnCot(dtgridHang, "maloai", "tenloai", "tl_vang_bac", "tl_da", "tiencong", "ngaythaydoi");
                DinhDang(dtgridHang, "giaban", "N0");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách hàng: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void cboLoaihang_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dangNapDuLieu) return;
            TaiHangHoa();
        }
        private void txtTimkiem_TextChanged(object sender, EventArgs e)
        {
            TaiHangHoa();
        }
        // Nhấp đúp một mặt hàng để đưa vào hóa đơn
        private void dtgridHang_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataRowView drv = dtgridHang.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;

            try
            {
                bool laDongMoi = HoadonBLL.ThemVaoGio(dtGio, drv.Row);
                CapNhatTongTien();

                // Luồng phụ 6: chỉ báo khi vừa thêm dòng mới, tăng số lượng thì không báo lại
                string canhBao = laDongMoi ? HoadonBLL.CanhBaoGiaKhiThem(drv.Row) : "";
                if (canhBao != "")
                    MessageBox.Show(canhBao, "Cảnh báo giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        // ===================== CHI TIẾT HÓA ĐƠN =====================
        private void GanGio(DataTable gio)
        {
            dtGio = gio;
            dtgridHoadon.DataSource = dtGio;

            DatTieuDe(dtgridHoadon, "tenhang", "Tên hàng");
            DatTieuDe(dtgridHoadon, "soluong", "SL");
            DatTieuDe(dtgridHoadon, "tl_vang_bac", "TL vàng/bạc");
            DatTieuDe(dtgridHoadon, "tl_da", "TL đá");
            DatTieuDe(dtgridHoadon, "tl_sp", "TL SP");
            DatTieuDe(dtgridHoadon, "tiencong", "Tiền công");
            DatTieuDe(dtgridHoadon, "giaban", "Giá bán");
            DatTieuDe(dtgridHoadon, "thanhtien", "Thành tiền");
            AnCot(dtgridHoadon, "mahang", "maloai", "tenloai", "ngaygia", "soluongton");
            DinhDang(dtgridHoadon, "tiencong", "N0");
            DinhDang(dtgridHoadon, "giaban", "N0");
            DinhDang(dtgridHoadon, "thanhtien", "N0");

            // Cột nút "Xóa" ở cuối mỗi dòng (chỉ thêm một lần, gán lại nguồn dữ liệu thì đưa về cuối)
            if (!dtgridHoadon.Columns.Contains("colXoa"))
            {
                DataGridViewButtonColumn colXoa = new DataGridViewButtonColumn();
                colXoa.Name = "colXoa";
                colXoa.HeaderText = "";
                colXoa.Text = "Xóa";
                colXoa.UseColumnTextForButtonValue = true;
                colXoa.Width = 70;
                colXoa.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dtgridHoadon.Columns.Add(colXoa);
            }
            dtgridHoadon.Columns["colXoa"].DisplayIndex = dtgridHoadon.Columns.Count - 1;

            // Chỉ cho sửa số lượng, trọng lượng, tiền công
            foreach (DataGridViewColumn col in dtgridHoadon.Columns)
            {
                col.ReadOnly = !(col.Name == "soluong" || col.Name == "tl_vang_bac" ||
                                 col.Name == "tl_da" || col.Name == "tiencong");
            }
        }
        private void dtgridHoadon_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataRowView drv = dtgridHoadon.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;

            drv.EndEdit();
            HoadonBLL.TinhDong(drv.Row);
            CapNhatTongTien();
        }
        private void dtgridHoadon_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            MessageBox.Show("Giá trị không hợp lệ, vui lòng nhập số.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        // Bấm nút "Xóa" để bỏ mặt hàng khỏi hóa đơn
        private void dtgridHoadon_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dtgridHoadon.Columns[e.ColumnIndex].Name != "colXoa") return;
            DataRowView drv = dtgridHoadon.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;

            dtgridHoadon.EndEdit();
            drv.Row.Delete();
            CapNhatTongTien();
        }
        // Ô giá bán của dòng đang dùng giá cũ (chưa có giá hôm nay) tô vàng để dễ nhận ra
        private void dtgridHoadon_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dtgridHoadon.Columns[e.ColumnIndex].Name != "giaban") return;
            DataRowView drv = dtgridHoadon.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (drv == null || !HoadonBLL.LaGiaCu(drv.Row["ngaygia"])) return;

            e.CellStyle.BackColor = Color.LightGoldenrodYellow;
            e.CellStyle.ForeColor = Color.DarkGoldenrod;
        }
        private void txtGiamgia_TextChanged(object sender, EventArgs e)
        {
            CapNhatTongTien();
        }
        private void CapNhatTongTien()
        {
            decimal tamTinh = HoadonBLL.TinhTamTinh(dtGio);
            lblTamtinh.Text = tamTinh.ToString("N0") + " đ";
            try
            {
                decimal giamGia = HoadonBLL.DocGiamGia(txtGiamgia.Text);
                decimal tongTien = HoadonBLL.TinhTongTien(tamTinh, giamGia);
                lblGiamgia.Text = (tamTinh - tongTien).ToString("N0") + " đ (" + giamGia.ToString("0.##") + "%)";
                lblTongtien.Text = tongTien.ToString("N0") + " đ";
            }
            catch (Exception ex)
            {
                lblGiamgia.Text = ex.Message;
                lblTongtien.Text = "";
            }
        }
        // ===================== KHÁCH HÀNG =====================
        private void btnTimkiem_Click(object sender, EventArgs e)
        {
            TimKhachHang();
        }
        private void mskSDT_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TimKhachHang();
            }
        }
        // Đổi số điện thoại sau khi đã chọn khách thì bỏ chọn khách cũ
        private void mskSDT_TextChanged(object sender, EventArgs e)
        {
            if (makhChon != "" && mskSDT.Text != sdtChon)
                BoChonKhachHang();
        }
        private void TimKhachHang()
        {
            try
            {
                DataRow kh = HoadonBLL.TimKhachHangTheoSDT(mskSDT.Text);
                if (kh != null)
                {
                    GanKhachHang(kh);
                    return;
                }

                DialogResult kq = MessageBox.Show(
                    "Không tìm thấy khách hàng có số " + mskSDT.Text + ".\nThêm mới khách hàng này?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (kq == DialogResult.Yes)
                    ThemKhachHang();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void btnThemKH_Click(object sender, EventArgs e)
        {
            ThemKhachHang();
        }
        // Luồng phụ 5: mở form thêm khách hàng (điền sẵn SĐT), thêm xong thì chọn luôn khách đó
        private void ThemKhachHang()
        {
            string maMoi = "";
            using (FrmThemkhachhang f = new FrmThemkhachhang(mskSDT.Text))
            {
                if (f.ShowDialog() == DialogResult.OK)
                    maMoi = f.MaKHMoi;
            }
            if (maMoi == "") return;

            try
            {
                GanKhachHang(HoadonBLL.LayKhachHang(maMoi));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void GanKhachHang(DataRow kh)
        {
            makhChon = "";
            mskSDT.Text = Convert.ToString(kh["sdt"]);
            sdtChon = mskSDT.Text;
            makhChon = Convert.ToString(kh["makh"]);
            txtTenKH.Text = Convert.ToString(kh["tenkh"]);
            txtDiachi.Text = Convert.ToString(kh["diachi"]);
        }
        private void BoChonKhachHang()
        {
            makhChon = "";
            sdtChon = "";
            txtTenKH.Text = "";
            txtDiachi.Text = "";
        }
        // ===================== LƯU TẠM / HỦY =====================
        private void btnLuutam_Click(object sender, EventArgs e)
        {
            dtgridHoadon.EndEdit();
            try
            {
                string pttt = cboThanhtoan.SelectedIndex > 0 ? cboThanhtoan.SelectedItem.ToString().Trim() : "";
                string mahd = HoadonBLL.LuuTam(maHDSua, makhChon, pttt, txtGiamgia.Text, dtGio);

                MessageBox.Show("Đã lưu hóa đơn tạm thành công.\n\n" +
                                "Mã hóa đơn: " + mahd + "\n" +
                                "Trạng thái: " + HoadonBLL.TT_HD_CHOXACNHAN,
                                "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (maHDSua != "")
                {
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                    return;
                }
                LamMoi();
            }
            catch (Exception ex)
            {
                // Luồng phụ 1: dữ liệu không hợp lệ thì báo lỗi, giữ nguyên để nhân viên sửa
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void btnHuy_Click(object sender, EventArgs e)
        {
            if (dtGio.Rows.Count > 0 || makhChon != "")
            {
                DialogResult kq = MessageBox.Show("Bỏ toàn bộ thông tin đang nhập?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (kq != DialogResult.Yes) return;
            }

            if (maHDSua != "")
                this.Close();
            else
                LamMoi();
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        // Xóa trắng form để lập hóa đơn mới
        private void LamMoi()
        {
            mskSDT.Text = "";
            BoChonKhachHang();
            cboThanhtoan.SelectedIndex = 0;
            txtGiamgia.Text = "";
            GanGio(HoadonBLL.TaoBangGio());
            CapNhatTongTien();

            try
            {
                lblMaHDVal.Text = "Mã HĐ: " + HoadonBLL.SinhMaHoaDon();
            }
            catch
            {
                lblMaHDVal.Text = "Mã HĐ: ";
            }
            lblNgayVal.Text = "Ngày lập: " + DateTime.Now.ToString("dd/MM/yyyy");
        }
        // Luồng phụ 4: nạp hóa đơn tạm lên form để sửa
        private void NapHoaDonSua()
        {
            try
            {
                DataRow hd;
                DataTable gio;
                decimal giamGia;
                HoadonBLL.LayHoaDonTam(maHDSua, out hd, out gio, out giamGia);

                this.Text = "SỬA HÓA ĐƠN BÁN HÀNG";
                guna2HtmlLabel5.Text = "SỬA HÓA ĐƠN BÁN HÀNG";
                lblMaHDVal.Text = "Mã HĐ: " + maHDSua;
                lblNgayVal.Text = "Ngày lập: " + Convert.ToDateTime(hd["ngaylap"]).ToString("dd/MM/yyyy");
                lblNVVal.Text = "Nhân viên: " + Convert.ToString(hd["tennv"]);

                GanKhachHang(hd);

                string pttt = Convert.ToString(hd["ptthanhtoan"]).Trim();
                cboThanhtoan.SelectedIndex = 0;
                for (int i = 1; i < cboThanhtoan.Items.Count; i++)
                {
                    if (cboThanhtoan.Items[i].ToString().Trim() == pttt)
                    {
                        cboThanhtoan.SelectedIndex = i;
                        break;
                    }
                }

                GanGio(gio);
                txtGiamgia.Text = giamGia == 0 ? "" : giamGia.ToString("0.##");
                CapNhatTongTien();

                string canhBao = HoadonBLL.CanhBaoGiaHoaDon(dtGio);
                if (canhBao != "")
                    MessageBox.Show(canhBao, "Cảnh báo giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Close();
            }
        }
        // ===================== TIỆN ÍCH LƯỚI =====================
        private void DatTieuDe(DataGridView dgv, string cot, string tieuDe)
        {
            if (dgv.Columns.Contains(cot))
                dgv.Columns[cot].HeaderText = tieuDe;
        }
        private void AnCot(DataGridView dgv, params string[] cot)
        {
            foreach (string c in cot)
            {
                if (dgv.Columns.Contains(c))
                    dgv.Columns[c].Visible = false;
            }
        }
        private void DinhDang(DataGridView dgv, string cot, string dinhDang)
        {
            if (dgv.Columns.Contains(cot))
                dgv.Columns[cot].DefaultCellStyle.Format = dinhDang;
        }
    }
}
