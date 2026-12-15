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
    public partial class FrmChitietdonhang : Form
    {
        private readonly string mahd;
        // Giữ cho form khác đang gọi new FrmChitietdonhang() vẫn build được (chưa truyền mã hóa đơn)
        public FrmChitietdonhang() : this("")
        {
        }
        public FrmChitietdonhang(string mahd)
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            this.mahd = mahd;
        }

        private void FrmChitietdonhang_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            // Form chỉ để xem, không cho sửa thông tin khách và trạng thái
            txtTenKhachhang.ReadOnly = true;
            txtDiaChi.ReadOnly = true;
            mskSDT.ReadOnly = true;
            mskSDT.Mask = "";
            cboTrangThaiHienTai.Enabled = false;
            txtLyDoHuy.MaxLength = 255;
            txtLyDoHuy.PlaceholderText = "Nhập lý do hủy đơn";

            dtgridChitiet.ReadOnly = true;
            dtgridChitiet.AllowUserToAddRows = false;
            dtgridChitiet.AllowUserToDeleteRows = false;
            dtgridChitiet.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            btnXacNhan.Click -= btnXacNhan_Click;
            btnXacNhan.Click += btnXacNhan_Click;
            btnHuyDon.Click -= btnHuyDon_Click;
            btnHuyDon.Click += btnHuyDon_Click;
            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu();
        }
        // ===================== TẢI DỮ LIỆU =====================
        private void TaiDuLieu()
        {
            if (string.IsNullOrWhiteSpace(mahd))
            {
                btnXacNhan.Enabled = false;
                btnHuyDon.Enabled = false;
                txtLyDoHuy.ReadOnly = true;
                return;
            }
            try
            {
                DataRow hd = HoadonBLL.LayThongTinHoaDon(mahd);
                string trangthai = Convert.ToString(hd["trangthai"]);

                lblMaHD.Text = "Mã đơn hàng: " + Convert.ToString(hd["mahd"]);
                lblNgayLap.Text = "Ngày tạo đơn: " + Convert.ToDateTime(hd["ngaylap"]).ToString("dd/MM/yyyy HH:mm");
                lblTongtien.Text = "Tổng tiền: " + Convert.ToDecimal(hd["tongtien"]).ToString("N0") + " đ";
                lblPtThanhtoan.Text = "Phương thức thanh toán: " + Convert.ToString(hd["ptthanhtoan"]);

                txtTenKhachhang.Text = Convert.ToString(hd["tenkh"]);
                mskSDT.Text = Convert.ToString(hd["sdt"]);
                txtDiaChi.Text = Convert.ToString(hd["diachi"]);
                txtLyDoHuy.Text = Convert.ToString(hd["lydohuy"]);

                cboTrangThaiHienTai.Items.Clear();
                cboTrangThaiHienTai.Items.Add(trangthai);
                cboTrangThaiHienTai.SelectedIndex = 0;

                dtgridChitiet.DataSource = HoadonBLL.LayChiTietHoaDon(mahd);
                AnCot("maloai");
                AnCot("soluongton");
                AnCot("giahientai");
                AnCot("ngaygia");
                DatTieuDe("mahang", "Mã hàng");
                DatTieuDe("tenhang", "Tên hàng");
                DatTieuDe("tenloai", "Loại hàng");
                DatTieuDe("soluong", "Số lượng");
                DatTieuDe("tl_vang_bac", "TL vàng/bạc");
                DatTieuDe("tl_da", "TL đá");
                DatTieuDe("tl_sp", "TL sản phẩm");
                DatTieuDe("giaban", "Giá bán");
                DatTieuDe("thanhtien", "Thành tiền");
                DinhDang("giaban", "N0");
                DinhDang("thanhtien", "N0");

                // Chỉ hóa đơn "Chờ xác nhận" mới được xác nhận hoặc hủy
                bool choXacNhan = trangthai == HoadonBLL.TT_HD_CHOXACNHAN;
                btnXacNhan.Enabled = choXacNhan;
                btnHuyDon.Enabled = choXacNhan;
                // Chờ xác nhận: nhập lý do để hủy. Trạng thái khác: chỉ xem lý do đã lưu
                txtLyDoHuy.ReadOnly = !choXacNhan;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được hóa đơn: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnXacNhan.Enabled = false;
                btnHuyDon.Enabled = false;
                txtLyDoHuy.ReadOnly = true;
            }
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridChitiet.Columns.Contains(cot))
                dtgridChitiet.Columns[cot].HeaderText = tieuDe;
        }
        private void AnCot(string cot)
        {
            if (dtgridChitiet.Columns.Contains(cot))
                dtgridChitiet.Columns[cot].Visible = false;
        }
        private void DinhDang(string cot, string format)
        {
            if (dtgridChitiet.Columns.Contains(cot))
                dtgridChitiet.Columns[cot].DefaultCellStyle.Format = format;
        }
        // ===================== XÁC NHẬN =====================
        private void btnXacNhan_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Khách hàng đã đồng ý thanh toán hóa đơn " + mahd + "?\n" +
                                "Hệ thống sẽ xác nhận hóa đơn, tạo phiếu xuất kho và trừ tồn kho.",
                                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                List<string> dsPhieu = HoadonBLL.XacNhanHoaDon(mahd);
                MessageBox.Show("Xuất kho thành công.\nPhiếu xuất đã tạo: " + string.Join(", ", dsPhieu),
                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu();
            }
            catch (TonKhoKhongDuException ex)
            {
                // Luồng phụ 1: thiếu hàng -> cho mở hóa đơn tạm để điều chỉnh
                if (MessageBox.Show(ex.Message + "\n\nMở hóa đơn để điều chỉnh ngay?", "Lỗi",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
                {
                    using (FrmTaohoadonban f = new FrmTaohoadonban(mahd))
                    {
                        f.ShowDialog();
                    }
                    TaiDuLieu();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Xác nhận thất bại: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                TaiDuLieu();
            }
        }
        // ===================== HỦY =====================
        private void btnHuyDon_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLyDoHuy.Text))
            {
                MessageBox.Show("Vui lòng nhập lý do hủy đơn.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtLyDoHuy.Focus();
                return;
            }
            if (MessageBox.Show("Hủy hóa đơn tạm " + mahd + "?\nHóa đơn sẽ chuyển sang trạng thái \"" + HoadonBLL.TT_HD_DAHUY +
                                "\" và không thể xác nhận lại.",
                                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                HoadonBLL.HuyHoaDonTam(mahd, txtLyDoHuy.Text);
                MessageBox.Show("Đã hủy hóa đơn " + mahd + ".", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaiDuLieu();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hủy hóa đơn thất bại: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                TaiDuLieu();
            }
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}