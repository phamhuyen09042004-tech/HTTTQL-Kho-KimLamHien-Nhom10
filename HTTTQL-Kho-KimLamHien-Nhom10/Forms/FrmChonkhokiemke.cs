using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    // Quản lý kho chọn kho (vàng / bạc) để kiểm kê.
    // - Kho không có phiếu dở: kiểm kê mới.
    // - Kho có yêu cầu "Chờ kiểm kê" của giám đốc: kiểm kê theo yêu cầu đó.
    // - Kho có phiếu dở khác (vd. Chờ xử lý): từ chối, hiện mã phiếu / ngày / người thực hiện.
    public partial class FrmChonkhokiemke : Form
    {
        private string makhoChon = "";
        private string tenkhoChon = "";

        public FrmChonkhokiemke()
        {
            InitializeComponent();
            Class.Functions.ApplyGlobalStyles(this);
        }

        private void FrmChonkhokiemke_Load(object sender, EventArgs e)
        {
            string iconPath = Path.Combine(Application.StartupPath, "Images", "Giaodien", "logo1.ico");
            if (File.Exists(iconPath))
            {
                this.ShowIcon = true;
                this.Icon = new Icon(iconPath);

                // Nạp logo vào ô PictureBox pic1
                using (var bmp = new Bitmap(iconPath))
                {
                    pic1.Image = new Bitmap(bmp);
                }
                pic1.SizeMode = PictureBoxSizeMode.Zoom;
            }

            if (!session.LaQuanLyKho())
            {
                MessageBox.Show("Chỉ Quản lý kho được thực hiện kiểm kê kho.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            // Đặt mặc định trạng thái ban đầu
            txtXacnhankho.Text = "";
            guna2TextBox1.Text = "";
            txtThongtin.Text = "";

            // Khóa chỉ đọc
            txtXacnhankho.ReadOnly = true;
            guna2TextBox1.ReadOnly = true;
            txtThongtin.ReadOnly = true;

            // Cho phép hiển thị nhiều dòng nếu thông báo dài
            txtThongtin.Multiline = true;
            txtThongtin.WordWrap = true;
            txtThongtin.ScrollBars = ScrollBars.Vertical;
            txtThongtin.Height = 110;
            label2.Text = "Thông tin:";

            btnLuu.Text = "Xác nhận";
            btnLuu.Enabled = false;   // chọn kho xong mới bấm được

            HienYeuCauDangCho();
        }

        // Lúc mới mở: báo các yêu cầu kiểm kê giám đốc đã gửi
        private void HienYeuCauDangCho()
        {
            try
            {
                DataTable dt = YeucaukiemkeBLL.LayYeuCauDangCho();
                if (dt.Rows.Count == 0)
                {
                    txtThongtin.Text = "Chưa có yêu cầu kiểm kê nào từ giám đốc. Chọn kho để bắt đầu kiểm kê.";
                    return;
                }

                string s = "📋 Giám đốc đang yêu cầu kiểm kê " + dt.Rows.Count + " kho:" + Environment.NewLine;
                foreach (DataRow r in dt.Rows)
                    s += Convert.ToString(r["tenkho"]) + ": " +
                         YeucaukiemkeBLL.MoTaPhieu(r, "Người yêu cầu") + Environment.NewLine;
                txtThongtin.Text = s + "Chọn kho để bắt đầu kiểm kê.";
            }
            catch (Exception ex)
            {
                txtThongtin.Text = "Không tải được yêu cầu kiểm kê: " + ex.Message;
            }
        }

        private void rdKho_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton rb = sender as RadioButton;
            if (rb == null || !rb.Checked) return;

            makhoChon = rdKhovang.Checked ? YeucaukiemkeBLL.KHO_VANG : YeucaukiemkeBLL.KHO_BAC;
            tenkhoChon = rdKhovang.Checked ? "Kho vàng" : "Kho bạc";
            txtXacnhankho.Text = tenkhoChon;
            KiemTraKho();
        }

        // Kiểm tra phiếu dở của kho đang chọn, hiện thông tin và bật / tắt nút Xác nhận.
        // Trả về bảng phiếu dở (null nếu lỗi).
        private DataTable KiemTraKho()
        {
            try
            {
                DataTable dt = YeucaukiemkeBLL.LayPhieuChuaHoanTat(makhoChon);
                DataRow yeuCau = YeucaukiemkeBLL.LayYeuCauCuaKho(dt);
                bool duoc = YeucaukiemkeBLL.DuocKiemKe(dt);

                // Yêu cầu của giám đốc không tính là phiếu dở
                guna2TextBox1.Text = (dt.Rows.Count - (yeuCau != null && duoc ? 1 : 0)).ToString();

                if (dt.Rows.Count == 0)
                {
                    txtThongtin.Text = $"Tất cả phiếu kiểm kê tại {tenkhoChon} đã hoàn tất. Đủ điều kiện tạo đợt kiểm kê mới.";
                }
                else if (duoc)
                {
                    txtThongtin.Text = "📋 Có yêu cầu kiểm kê từ giám đốc:" + Environment.NewLine +
                                       YeucaukiemkeBLL.MoTaPhieu(yeuCau, "Người yêu cầu") + Environment.NewLine +
                                       "Bấm Xác nhận để kiểm kê theo yêu cầu này.";
                }
                else
                {
                    txtThongtin.Text = "Kho này đang được kiểm kê, vui lòng hoàn tất đợt cũ trước khi tạo mới." + Environment.NewLine +
                                       YeucaukiemkeBLL.MoTaPhieuDangDo(dt) + Environment.NewLine +
                                       "Vào Quản lý phiếu kiểm kê để hoàn tất phiếu cũ.";
                }
                btnLuu.Enabled = duoc;
                return dt;
            }
            catch (Exception ex)
            {
                btnLuu.Enabled = false;
                MessageBox.Show("Lỗi truy vấn dữ liệu kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (!rdKhovang.Checked && !rdKhobac.Checked)
            {
                MessageBox.Show("Vui lòng chọn kho hàng cần kiểm kê!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Kiểm tra lại ngay lúc bấm: có thể người khác vừa tạo phiếu cho kho này
            DataTable dt = KiemTraKho();
            if (dt == null) return;
            if (!YeucaukiemkeBLL.DuocKiemKe(dt))
            {
                MessageBox.Show("Kho này đang được kiểm kê, vui lòng hoàn tất đợt cũ trước khi tạo mới.\n\n" +
                                YeucaukiemkeBLL.MoTaPhieuDangDo(dt),
                                "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Màn hình nhập kết quả đọc mã kho từ đây; nếu kho có yêu cầu "Chờ kiểm kê"
            // thì kết quả được ghi vào chính phiếu yêu cầu đó.
            session.YeuCauKiemKeKho = makhoChon;

            this.Hide();
            using (FrmKetquakiemke frm = new FrmKetquakiemke())
            {
                frm.ShowDialog();
            }
            this.Close();
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}