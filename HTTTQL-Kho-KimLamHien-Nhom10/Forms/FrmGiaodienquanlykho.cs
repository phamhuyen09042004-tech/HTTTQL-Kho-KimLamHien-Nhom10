using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;
using LiveCharts;
using LiveCharts.Wpf;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmGiaodienquanlykho : Form
    {
        private Timer timerRealtime = new Timer();
        private int demGiay = 0;

        // Lưu cache để tránh vẽ lại biểu đồ không cần thiết
        private List<string> lastTop5Ten = new List<string>();
        private List<int> lastTop5SL = new List<int>();
        public FrmGiaodienquanlykho()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            GanSuKien();
        }

        private void FrmGiaodienquanlykho_Load(object sender, EventArgs e)
        {
            if (!GiaodienBLL.ChoPhepTruyCapKho())
            {
                MessageBox.Show("Bạn không có quyền truy cập giao diện này.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Close();
                return;
            }
            try
            {
                picAnh.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\user2.png");
                picLogo.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\logo1.ico");
                btnDangxuat1.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\nutnguon.png");
                btnTaodonNH.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\import.png");
                btnTaoPNK.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\pnk.png");
                btnTaoPKK.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\create3.png");
                btnQlyxuong.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\baocaoton.png");
                btnQlyNCC.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\ncc.png");
                btnQlyPNK.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\pnk.png");
                btnQlydondexuat.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\shipment.png");
                btnQlyPKK.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\create3.png");
                btnQlySP.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\category.png");
                btnTheodoitonkho.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\history.png");
                btnQlygiavon.Image = Image.FromFile(Application.StartupPath + @"\Images\Giaodien\history.png");
            }
            catch { }

            lblManguoidung.Text = "Nhân viên: " + session.TenNhanVien;
            lblChucvu.Text = "Chức vụ: " + session.Chucvu;
            lblTime.Text = DateTime.Now.ToString("'Hôm nay, 'HH:mm: 'Ngày' dd/MM/yy");

            // Kiểm tra thông báo yêu cầu kiểm kê chưa giải quyết từ Giám đốc (trong CSDL và session nếu có)
            HienThongBaoYeuCauKiemKe();

            // Khởi động Timer cập nhật thời gian thực, mỗi 30 giây tải lại số liệu
            timerRealtime.Interval = 1000;
            timerRealtime.Tick -= TimerRealtime_Tick;
            timerRealtime.Tick += TimerRealtime_Tick;
            timerRealtime.Start();
            TaiDuLieu();
        }

        private void HienThongBaoYeuCauKiemKe()
        {
            try
            {
                DataTable dtYeuCau = YeucaukiemkeBLL.LayYeuCauDangCho();
                if (dtYeuCau != null && dtYeuCau.Rows.Count > 0)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("📋 CÓ " + dtYeuCau.Rows.Count + " YÊU CẦU KIỂM KÊ TỪ GIÁM ĐỐC CHƯA XỬ LÝ:");
                    sb.AppendLine();
                    foreach (DataRow r in dtYeuCau.Rows)
                    {
                        sb.AppendLine("Kho: " + Convert.ToString(r["tenkho"]));
                        sb.AppendLine(YeucaukiemkeBLL.MoTaPhieu(r, "Người yêu cầu"));
                        sb.AppendLine();
                    }
                    sb.Append("Vui lòng vào mục \"Tạo phiếu kiểm kê\" để chọn kho và thực hiện kiểm kê.");
                    MessageBox.Show(sb.ToString(), "Thông báo từ Giám đốc",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(session.YeuCauKiemKeNhanVien)
                && session.YeuCauKiemKeNhanVien == session.MaNhanVien
                && !session.DaDocYeuCauKiemKe)
            {
                string noidung = $"📋 YÊU CẦU KIỂM KÊ\n\n" +
                                 $"Chi tiết: {session.YeuCauKiemKeChiTiet}";
                MessageBox.Show(noidung, "Thông báo từ quản lý",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                session.DaDocYeuCauKiemKe = true;
            }
        }

        private void TimerRealtime_Tick(object sender, EventArgs e)
        {
            lblTime.Text = DateTime.Now.ToString("'Hôm nay, 'HH:mm: 'Ngày' dd/MM/yy");
            demGiay++;
            if (demGiay >= 30)
            {
                demGiay = 0;
                TaiDuLieu();
            }
        }
        private void TaiDuLieu()
        {
            try
            {
                lblTonkho.Text = GiaodienBLL.LayTonKhoDauNgay().ToString("N0") + " sản phẩm";

                lblNhap.Text = GiaodienBLL.LayDeXuatChoXacNhan().ToString("N0") + " đơn";
                lblChoduyet.Text = GiaodienBLL.LayDeXuatChoDuyet().ToString("N0") + " đơn";
                lblDaduyet.Text = GiaodienBLL.LayDeXuatDaDuyet().ToString("N0") + " đơn";

                btnSachsaphet.Text = "Có " + GiaodienBLL.LayHangSapHet().ToString("N0") + " mặt hàng sắp hết";
                lblClicktopbanchay.Text = "TOP SẢN PHẨM BÁN CHẠY THÁNG " + DateTime.Now.Month + "/" + DateTime.Now.Year;

                VeBieuDoTop5();
            }
            catch (Exception ex)
            {
                timerRealtime.Stop();
                MessageBox.Show("Không tải được dữ liệu: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // Chỉ vẽ lại khi dữ liệu thay đổi (dùng 2 list cache có sẵn)
        private void VeBieuDoTop5()
        {
            DataTable dt = GiaodienBLL.LayTop5BanChay();
            List<string> ten = new List<string>();
            List<int> sl = new List<int>();

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ten.Add(dt.Rows[i]["tenhang"].ToString());
                sl.Add(Convert.ToInt32(dt.Rows[i]["soluong"]));
            }

            if (ten.SequenceEqual(lastTop5Ten) && sl.SequenceEqual(lastTop5SL))
                return;

            lastTop5Ten = ten;
            lastTop5SL = sl;

            ChartValues<double> giaTri = new ChartValues<double>();
            for (int i = 0; i < sl.Count; i++)
                giaTri.Add(sl[i]);

            chartTop5.Series = new SeriesCollection
            {
                new RowSeries
                {
                    Title = "Số lượng",
                    Values = giaTri,
                    DataLabels = true,
                    LabelPoint = p => p.X + " sản phẩm",
                    Fill = System.Windows.Media.Brushes.Goldenrod
                }
            };
            chartTop5.AxisY.Clear();
            chartTop5.AxisY.Add(new Axis { Labels = ten, Separator = new Separator { Step = 1 } });
            chartTop5.AxisX.Clear();
            chartTop5.AxisX.Add(new Axis { MinValue = 0 });
        }
        private void GanSuKien()
        {
            // --- Menu trái ---
            GanClick(btnTaodonNH, () => new FrmTaodondexuatnhap());        // Tạo đơn nhập hàng (phiếu đề xuất nhập)
            GanClick(btnTaoPNK, () => new FrmTaophieunhap());          // Tạo phiếu nhập kho
            GanClick(btnTaoPKK, () => new FrmChonkhokiemke());          // Tạo phiếu kiểm kê
            GanClick(btnQlyxuong, () => new FrmQuanlyxuong());        // Quản lý xưởng
            GanClick(btnQlyNCC, () => new FrmQuanlyNCC());          // Quản lý nhà cung cấp
            GanClick(btnQlyPNK, () => new FrmQuanlyphieunhap());          // Quản lý phiếu nhập kho
            GanClick(btnQlydondexuat, () => new FrmQuanlydondexuat());    // Quản lý đơn đề xuất nhập
            GanClick(btnQlySP, () => new FrmQuanlyhanghoa());           // Quản lý sản phẩm
            GanClick(btnQlyPKK, () => new FrmQuanlyphieukiemke());          // Quản lý phiếu kiểm kê
            GanClick(btnTheodoitonkho, () => new FrmTheodoitonkho());
            GanClick(btnQlygiavon, () => new FrmQuanlygiavon());             // Quản lý giá vốn

            // --- Nút Số vàng sắp hết -> Báo cáo tồn kho (tick cảnh báo ngưỡng tồn) ---
            GanClick(btnSachsaphet, () => new FrmBaocaotonkho(true));

            // --- Khối tồn kho đầu ngày -> Báo cáo tồn kho (không tick cảnh báo ngưỡng tồn) ---
            GanClick(pnlDoanhthu, () => new FrmBaocaotonkho(false));
            GanClick(lblClickTonkho, () => new FrmBaocaotonkho(false));
            GanClick(lblTonkho, () => new FrmBaocaotonkho(false));

            // --- Khối theo dõi phiếu nhập -> Quản lý đơn đề xuất nhập ---
            GanClick(lblTime, () => new FrmQuanlydondexuat());

            // --- Biểu đồ -> Báo cáo bán chạy ---
            GanClick(lblClicktopbanchay, () => new FrmBaocaobanchay());
            GanClick(chartTop5, () => new FrmBaocaobanchay());
        }
        private void GanClick(Control c, Func<Form> taoForm)
        {
            c.Cursor = Cursors.Hand;
            c.Click += (s, e) => MoForm(taoForm());
        }
        private void MoForm(Form f)
        {
            if (f == null)
            {
                MessageBox.Show("Chức năng này chưa được gắn form.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            timerRealtime.Stop();
            this.Hide();
            f.ShowDialog();
            f.Dispose();
            this.Show();

            demGiay = 0;
            TaiDuLieu();
            timerRealtime.Start();
        }
        private void btnDangxuat1_Click(object sender, EventArgs e)
        {
            DialogResult kq = MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (kq != DialogResult.Yes) return;

            timerRealtime.Stop();
            session.Dangxuat();

            Form login = null;
            foreach (Form f in Application.OpenForms)
            {
                if (f is FrmLogin)
                {
                    login = f;
                    break;
                }
            }
            if (login == null) login = new FrmLogin();

            login.Show();
            this.Close();
        }
    }
}
