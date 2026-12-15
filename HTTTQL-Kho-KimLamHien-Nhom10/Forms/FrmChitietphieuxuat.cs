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
    public partial class FrmChitietphieuxuat : Form
    {
        private readonly string maphieuxuat;
        public FrmChitietphieuxuat(string maphieuxuat)
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
            this.DoubleBuffered = true;
            this.maphieuxuat = maphieuxuat;
        }

        private void FrmChitietphieuxuat_Load(object sender, EventArgs e)
        {
            try
            {
                btnQuaylai.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\gd10.png");
            }
            catch { }

            // Form chỉ để xem
            txtTenKhachhang.ReadOnly = true;
            txtDiaChi.ReadOnly = true;
            mskSDT.ReadOnly = true;
            mskSDT.Mask = "";

            dtgridChitiet.ReadOnly = true;
            dtgridChitiet.AllowUserToAddRows = false;
            dtgridChitiet.AllowUserToDeleteRows = false;
            dtgridChitiet.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            btnQuaylai.Click -= btnQuaylai_Click;
            btnQuaylai.Click += btnQuaylai_Click;

            TaiDuLieu();
        }
        // ===================== TẢI DỮ LIỆU =====================
        private void TaiDuLieu()
        {
            try
            {
                DataRow px = PhieuxuatBLL.LayPhieuXuat(maphieuxuat);

                lblMaPX.Text = "Mã phiếu xuất: " + Convert.ToString(px["maphieuxuat"]);
                lblNgayLap.Text = "Ngày xuất phiếu: " + Convert.ToDateTime(px["ngayxuat"]).ToString("dd/MM/yyyy HH:mm");
                lblMaHD.Text = "Mã hóa đơn: " + Convert.ToString(px["mahd"]);
                lblKho.Text = "Kho: " + Convert.ToString(px["tenkho"]);
                lblTrangthai.Text = "Trạng thái: " + Convert.ToString(px["trangthai"]);
                lblNhanvien.Text = "Nhân viên lập: " + Convert.ToString(px["tennv"]);
                lblThanhtienvon.Text = "Tổng thành tiền vốn: " + SoTien(px["thanhtienvon"]);
                lblTongtienban.Text = "Tổng tiền hóa đơn: " + SoTien(px["tongtien"]);

                txtTenKhachhang.Text = Convert.ToString(px["tenkh"]);
                mskSDT.Text = Convert.ToString(px["sdt"]);
                txtDiaChi.Text = Convert.ToString(px["diachi"]);

                dtgridChitiet.DataSource = PhieuxuatBLL.LayChiTietPhieuXuat(maphieuxuat);
                DatTieuDe("mahang", "Mã hàng");
                DatTieuDe("tenhang", "Tên hàng");
                DatTieuDe("soluong", "Số lượng");
                DatTieuDe("tl_vang_bac", "TL vàng/bạc");
                DatTieuDe("tl_da", "TL đá");
                DatTieuDe("tl_sp", "TL sản phẩm");
                DatTieuDe("dongiavon", "Đơn giá vốn");
                DatTieuDe("thanhtienvon", "Thành tiền vốn");
                DinhDang("dongiavon", "N0");
                DinhDang("thanhtienvon", "N0");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được phiếu xuất: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private string SoTien(object o)
        {
            return (o == null || o == DBNull.Value) ? "" : Convert.ToDecimal(o).ToString("N0") + " đ";
        }
        private void DatTieuDe(string cot, string tieuDe)
        {
            if (dtgridChitiet.Columns.Contains(cot))
                dtgridChitiet.Columns[cot].HeaderText = tieuDe;
        }
        private void DinhDang(string cot, string format)
        {
            if (dtgridChitiet.Columns.Contains(cot))
                dtgridChitiet.Columns[cot].DefaultCellStyle.Format = format;
        }
        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}