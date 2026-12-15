using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmThemhanghoa : Form
    {
        public string MaHangMoi = "";
        public string TenHangMoi = "";
        public string DVTMoi = "chỉ";
        public string MaLoaiMoi = "";
        public string TenLoaiMoi = "";
        public string MotaMoi = "";

        // Kho theo chất liệu: hàng bạc vào kho bạc, còn lại vào kho vàng
        private const string KHO_BAC = "KHO_B01";
        private const string KHO_VANG = "KHO_B02";
        private const int MUC_TON_TOI_THIEU = 5;

        private bool daLuu = false;

        public FrmThemhanghoa()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }

        private void FrmThemhanghoa_Load(object sender, EventArgs e)
        {
            HienThongBaoLoi("");

            string iconPath = Path.Combine(Application.StartupPath, "Images", "Giaodien", "logo1.ico");
            if (File.Exists(iconPath))
            {
                this.ShowIcon = true;
                this.Icon = new Icon(iconPath);

                using (var bmp = new Bitmap(iconPath))
                {
                    pic1.Image = new Bitmap(bmp);
                }
                pic1.SizeMode = PictureBoxSizeMode.Zoom;
            }

            // Chỉ Quản lý kho và Giám đốc được thêm hàng hóa
            if (!(session.LaQuanLyKho() || session.LaGiamDoc()))
            {
                MessageBox.Show("Chỉ Quản lý kho và Giám đốc được thêm hàng hóa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                daLuu = true;   // đóng luôn, không hỏi
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            // Designer đã gắn TinhTongTrongLuong_TextChanged: gỡ trước rồi gắn lại để không chạy 2 lần
            txtTLvangbac.TextChanged -= TinhTongTrongLuong_TextChanged;
            txtTLvangbac.TextChanged += TinhTongTrongLuong_TextChanged;
            txtTLda.TextChanged -= TinhTongTrongLuong_TextChanged;
            txtTLda.TextChanged += TinhTongTrongLuong_TextChanged;
            txtTenhang.TextChanged += (s, ev) => HienThongBaoLoi("");
            txtMahang.TextChanged += (s, ev) => HienThongBaoLoi("");

            txtMahang.MaxLength = 20;
            txtTenhang.MaxLength = 200;
            txtTongluongSP.ReadOnly = true;
            txtTLda.Text = "0";
            txtTongluongSP.Text = "0";

            this.FormClosing -= FrmThemhanghoa_FormClosing;
            this.FormClosing += FrmThemhanghoa_FormClosing;

            LoadCombo();
            this.ActiveControl = txtMahang;
        }

        private void LoadCombo()
        {
            try
            {
                // 1. Nạp danh sách loại hàng đang hoạt động
                string sqlLoai = "SELECT maloai, tenloai FROM loai_hang WHERE trangthai = N'Hoạt động' ORDER BY tenloai";
                DataTable dtLoai = Functions.GetDataToTable(sqlLoai);
                cboLoai.DataSource = dtLoai;
                cboLoai.DisplayMember = "tenloai";
                cboLoai.ValueMember = "maloai";
                if (cboLoai.Items.Count > 0) cboLoai.SelectedIndex = 0;

                // 2. Nạp đơn vị tính cố định
                DataTable dtDVT = new DataTable();
                dtDVT.Columns.Add("dvt");
                dtDVT.Rows.Add("chỉ");
                dtDVT.Rows.Add("phân");
                dtDVT.Rows.Add("gam");
                dtDVT.Rows.Add("chiếc");
                dtDVT.Rows.Add("bộ");

                cboDVT.DataSource = dtDVT;
                cboDVT.DisplayMember = "dvt";
                cboDVT.ValueMember = "dvt";
                cboDVT.SelectedValue = "chỉ"; // Mặc định là chỉ
            }
            catch (Exception ex)
            {
                HienThongBaoLoi("Lỗi tải danh mục: " + ex.Message);
            }
        }

        // Đọc số thập phân: chấp nhận cả "1.5" lẫn "1,5" (máy cài tiếng Việt coi dấu chấm là phân cách hàng nghìn)
        private static bool DocSo(string s, out decimal so)
        {
            s = (s ?? "").Trim().Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                                    CultureInfo.InvariantCulture, out so);
        }

        private void TinhTongTrongLuong_TextChanged(object sender, EventArgs e)
        {
            HienThongBaoLoi(""); // Ẩn cảnh báo ngay khi bắt đầu gõ

            decimal tlVang, tlDa;
            if (!DocSo(txtTLvangbac.Text, out tlVang)) tlVang = 0;
            if (!DocSo(txtTLda.Text, out tlDa)) tlDa = 0;

            txtTongluongSP.Text = (tlVang + tlDa).ToString("G29", CultureInfo.InvariantCulture);
        }

        private void txtMahang_Leave(object sender, EventArgs e)
        {
            string maHang = txtMahang.Text.Trim().ToUpper();
            txtMahang.Text = maHang;
            if (string.IsNullOrEmpty(maHang)) return;

            if (KiemTraTrungMa(maHang))
                HienThongBaoLoi($"⚠ Mã hàng '{maHang}' đã tồn tại! Vui lòng nhập mã khác.");
            else
                HienThongBaoLoi("");
        }

        private bool KiemTraTrungMa(string maHang)
        {
            try
            {
                string sqlCheck = "SELECT COUNT(*) FROM hang_hoa WHERE mahang = @mahang";
                int count = Convert.ToInt32(Functions.ExecuteScalarParam(sqlCheck, new SqlParameter("@mahang", maHang)) ?? 0);
                return count > 0;
            }
            catch
            {
                return false;
            }
        }

        private void HienThongBaoLoi(string thongBao)
        {
            Control lblLoi = LayControl("lblThongbao") ?? LayControl("lblTrungma");
            if (lblLoi != null)
            {
                if (string.IsNullOrEmpty(thongBao))
                {
                    lblLoi.Text = "";
                    lblLoi.Visible = false;
                }
                else
                {
                    lblLoi.Text = thongBao;
                    lblLoi.ForeColor = Color.Red;
                    lblLoi.Visible = true;
                }
            }
            else if (!string.IsNullOrEmpty(thongBao))
            {
                MessageBox.Show(thongBao, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private Control LayControl(string name)
        {
            Control[] arr = this.Controls.Find(name, true);
            return (arr.Length > 0) ? arr[0] : null;
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            HienThongBaoLoi("");

            string maHang = txtMahang.Text.Trim().ToUpper();
            string tenHang = txtTenhang.Text.Trim();
            txtMahang.Text = maHang;

            // 1. Kiểm tra mã hàng: bắt buộc, không có khoảng trắng, không trùng
            if (string.IsNullOrEmpty(maHang))
            {
                HienThongBaoLoi("⚠ Vui lòng nhập mã hàng hóa!");
                txtMahang.Focus();
                return;
            }

            if (maHang.Contains(" "))
            {
                HienThongBaoLoi("⚠ Mã hàng không được chứa khoảng trắng!");
                txtMahang.Focus();
                return;
            }

            if (KiemTraTrungMa(maHang))
            {
                HienThongBaoLoi($"⚠ Mã hàng '{maHang}' đã tồn tại! Vui lòng chọn mã khác.");
                txtMahang.Focus();
                txtMahang.SelectAll();
                return;
            }

            // 2. Kiểm tra tên hàng
            if (string.IsNullOrEmpty(tenHang))
            {
                HienThongBaoLoi("⚠ Vui lòng nhập tên hàng hóa!");
                txtTenhang.Focus();
                return;
            }

            // 3. Kiểm tra loại hàng
            if (cboLoai.SelectedIndex == -1 || cboLoai.SelectedValue == null)
            {
                HienThongBaoLoi(cboLoai.Items.Count == 0
                    ? "⚠ Chưa có loại hàng nào đang hoạt động, vui lòng thêm loại hàng trước!"
                    : "⚠ Vui lòng chọn loại hàng hóa!");
                cboLoai.Focus();
                return;
            }

            // 4. Kiểm tra trọng lượng
            decimal tlVang, tlDa = 0;

            if (string.IsNullOrEmpty(txtTLvangbac.Text.Trim()))
            {
                HienThongBaoLoi("⚠ [Trọng lượng] Vui lòng nhập trọng lượng vàng/bạc!");
                txtTLvangbac.Focus();
                return;
            }

            if (!DocSo(txtTLvangbac.Text, out tlVang) || tlVang <= 0)
            {
                HienThongBaoLoi("⚠ [Trọng lượng] Trọng lượng vàng/bạc phải là số lớn hơn 0!");
                txtTLvangbac.Focus();
                txtTLvangbac.SelectAll();
                return;
            }

            if (!string.IsNullOrEmpty(txtTLda.Text.Trim()))
            {
                if (!DocSo(txtTLda.Text, out tlDa) || tlDa < 0)
                {
                    HienThongBaoLoi("⚠ [Trọng lượng] Trọng lượng đá không hợp lệ (không được âm)!");
                    txtTLda.Focus();
                    txtTLda.SelectAll();
                    return;
                }
            }

            decimal tlTong = tlVang + tlDa;
            string sTong = tlTong.ToString("G29", CultureInfo.InvariantCulture);
            string sVang = tlVang.ToString("G29", CultureInfo.InvariantCulture);
            string sDa = tlDa.ToString("G29", CultureInfo.InvariantCulture);
            txtTongluongSP.Text = sTong;

            string maL = cboLoai.SelectedValue.ToString();
            string tenLoai = cboLoai.Text;
            string dvt = (cboDVT.SelectedValue != null) ? cboDVT.SelectedValue.ToString() : "chỉ";
            string mota = $"Tổng: {sTong} | Vàng/Bạc: {sVang} | Đá: {sDa}";

            // 5. Xác định kho hàng: loại bạc -> kho bạc, còn lại -> kho vàng
            string maKho = (maL == "HLS925" || tenLoai.ToLower().Contains("bạc")) ? KHO_BAC : KHO_VANG;

            // 6. Thêm hàng: tồn ban đầu = 0, số lượng tăng khi lập phiếu nhập kho
            string sqlInsert = @"INSERT INTO hang_hoa (mahang, tenhang, dvt, maloai, anhbia, mota, dongiavonbq, muctontoithieu, soluongton, trangthai, makho)
                                 VALUES (@mahang, @tenhang, @dvt, @maloai, @anhbia, @mota, @dongiavonbq, @muctontoithieu, @soluongton, @trangthai, @makho)";

            SqlParameter[] prms = new SqlParameter[]
            {
                new SqlParameter("@mahang", SqlDbType.VarChar) { Value = maHang },
                new SqlParameter("@tenhang", SqlDbType.NVarChar) { Value = tenHang },
                new SqlParameter("@dvt", SqlDbType.NVarChar) { Value = dvt },
                new SqlParameter("@maloai", SqlDbType.VarChar) { Value = maL },
                new SqlParameter("@anhbia", SqlDbType.NVarChar) { Value = "default.jpg" },
                new SqlParameter("@mota", SqlDbType.NVarChar) { Value = mota },
                new SqlParameter("@dongiavonbq", SqlDbType.Decimal) { Value = 0 },
                new SqlParameter("@muctontoithieu", SqlDbType.Int) { Value = MUC_TON_TOI_THIEU },
                new SqlParameter("@soluongton", SqlDbType.Decimal) { Value = 0 },
                new SqlParameter("@trangthai", SqlDbType.NVarChar) { Value = "Đang kinh doanh" },
                new SqlParameter("@makho", SqlDbType.VarChar) { Value = maKho }
            };

            try
            {
                Functions.ExecuteNonQueryParam(sqlInsert, prms);

                MaHangMoi = maHang;
                TenHangMoi = tenHang;
                DVTMoi = dvt;
                MaLoaiMoi = maL;
                TenLoaiMoi = tenLoai;
                MotaMoi = mota;

                MessageBox.Show("Thêm hàng hóa mới thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                daLuu = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                HienThongBaoLoi("Lỗi khi thêm hàng hóa: " + ex.Message);
            }
        }

        private bool IsDataChanged()
        {
            if (!string.IsNullOrEmpty(txtMahang.Text.Trim())) return true;
            if (!string.IsNullOrEmpty(txtTenhang.Text.Trim())) return true;
            if (!string.IsNullOrEmpty(txtTLvangbac.Text.Trim())) return true;
            string da = txtTLda.Text.Trim();
            if (da != "" && da != "0") return true;
            return false;
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();   // hỏi xác nhận trong FormClosing
        }

        // Bấm Hủy hoặc dấu X: còn dữ liệu chưa lưu thì hỏi lại
        private void FrmThemhanghoa_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (daLuu || !IsDataChanged()) return;

            if (MessageBox.Show("Dữ liệu đã nhập chưa được lưu. Bạn có muốn hủy không?",
                "Xác nhận", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                e.Cancel = true;
                return;
            }
            this.DialogResult = DialogResult.Cancel;
        }
    }
}