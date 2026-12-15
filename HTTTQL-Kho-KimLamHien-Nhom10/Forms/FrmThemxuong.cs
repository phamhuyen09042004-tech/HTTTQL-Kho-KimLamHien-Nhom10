using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmThemxuong : Form
    {
        private string cheDo = "THEM";
        private string maXuongSua = "";

        // Giá trị ban đầu, để biết người dùng đã sửa gì chưa
        private string tenGoc = "", sdtGoc = "", diachiGoc = "";
        private bool daLuu = false;

        public string MaXuongMoi = "";
        public string TenXuongMoi = "";

        public FrmThemxuong()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.cheDo = "THEM";
        }

        public FrmThemxuong(string cheDo, string maXuong)
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.cheDo = cheDo;
            this.maXuongSua = maXuong;
        }

        private void FrmThemxuong_Load(object sender, EventArgs e)
        {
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

            // Chỉ Quản lý kho và Giám đốc được thêm / sửa xưởng
            if (!NguonnhapBLL.DuocQuanLy())
            {
                MessageBox.Show("Chỉ Quản lý kho và Giám đốc được thêm / sửa xưởng chế tác.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                daLuu = true;   // đóng luôn, không hỏi
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            txtTenXuong.MaxLength = 100;
            txtDiachi.MaxLength = 255;
            lblCanhbao.Visible = false;
            lblCanhbao.Text = "⚠ Xưởng chế tác đã tồn tại!";

            this.FormClosing -= FrmThemxuong_FormClosing;
            this.FormClosing += FrmThemxuong_FormClosing;

            if (cheDo == "SUA")
            {
                this.Text = "Sửa xưởng chế tác";
                label3.Text = "SỬA XƯỞNG CHẾ TÁC";
                if (!LoadThongTin()) return;
            }
            else
            {
                this.Text = "Thêm xưởng chế tác";
                label3.Text = "THÊM XƯỞNG CHẾ TÁC";
            }

            this.ActiveControl = txtTenXuong;
        }

        // Tự động sinh mã xưởng mới: XC001, XC002...
        private string SinhMaXuong()
        {
            string maMoi = "XC001";
            try
            {
                string sql = @"SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(maxuong, 3, 10) AS INT)), 0)
                               FROM xuong_che_tac
                               WHERE maxuong LIKE 'XC%'";
                int so = Convert.ToInt32(Functions.ExecuteScalarParam(sql) ?? 0);
                maMoi = "XC" + (so + 1).ToString("D3");
            }
            catch
            {
                maMoi = "XC001";
            }
            return maMoi;
        }

        // Kiểm tra trùng tên xưởng trong CSDL (không phân biệt hoa thường, bỏ khoảng trắng 2 đầu)
        private bool KiemTraTenTrung(string tenXuong)
        {
            try
            {
                string sql = @"SELECT COUNT(*) FROM xuong_che_tac
                               WHERE LTRIM(RTRIM(tenxuong)) = @ten AND maxuong <> @ma";
                object kq = Functions.ExecuteScalarParam(sql,
                    new SqlParameter("@ten", tenXuong),
                    new SqlParameter("@ma", cheDo == "SUA" ? maXuongSua : ""));
                return Convert.ToInt32(kq ?? 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        // Số điện thoại đã thuộc xưởng khác chưa
        private bool KiemTraSDTTrung(string sdt)
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM xuong_che_tac WHERE sdt = @sdt AND maxuong <> @ma";
                object kq = Functions.ExecuteScalarParam(sql,
                    new SqlParameter("@sdt", sdt),
                    new SqlParameter("@ma", cheDo == "SUA" ? maXuongSua : ""));
                return Convert.ToInt32(kq ?? 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        private void txtTenXuong_Leave(object sender, EventArgs e)
        {
            string tenXuong = txtTenXuong.Text.Trim();
            if (string.IsNullOrEmpty(tenXuong))
            {
                lblCanhbao.Visible = false;
                return;
            }

            lblCanhbao.Visible = KiemTraTenTrung(tenXuong);
        }

        private void txtTenXuong_TextChanged(object sender, EventArgs e)
        {
            lblCanhbao.Visible = false;
        }

        private string LaySDT()
        {
            return mskSDT.Text.Replace("(", "").Replace(")", "").Replace("-", "").Replace(" ", "").Replace("_", "").Trim();
        }

        private bool LoadThongTin()
        {
            try
            {
                string sql = "SELECT maxuong, tenxuong, sdt, diachi FROM xuong_che_tac WHERE maxuong = @ma";
                DataTable dt = Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maXuongSua));

                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy thông tin xưởng chế tác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    daLuu = true;
                    this.BeginInvoke(new Action(this.Close));
                    return false;
                }

                DataRow row = dt.Rows[0];
                txtTenXuong.Text = row["tenxuong"].ToString().Trim();
                mskSDT.Text = row["sdt"].ToString().Trim();
                txtDiachi.Text = row["diachi"].ToString().Trim();

                tenGoc = txtTenXuong.Text;
                sdtGoc = LaySDT();
                diachiGoc = txtDiachi.Text;
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lấy thông tin: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                daLuu = true;
                this.BeginInvoke(new Action(this.Close));
                return false;
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            string tenXuong = txtTenXuong.Text.Trim();
            string diaChi = txtDiachi.Text.Trim();
            string rawSDT = LaySDT();

            // 1. Kiểm tra bắt buộc nhập tên xưởng
            if (string.IsNullOrEmpty(tenXuong))
            {
                MessageBox.Show("Vui lòng nhập tên xưởng chế tác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTenXuong.Focus();
                return;
            }

            // 2. Kiểm tra tên xưởng đã tồn tại
            if (KiemTraTenTrung(tenXuong))
            {
                MessageBox.Show("Xưởng chế tác đã tồn tại, vui lòng nhập tên khác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lblCanhbao.Visible = true;
                txtTenXuong.Focus();
                return;
            }

            // 3. Kiểm tra số điện thoại: đủ 10 số, bắt đầu bằng 0, không trùng xưởng khác
            if (string.IsNullOrEmpty(rawSDT))
            {
                MessageBox.Show("Vui lòng nhập số điện thoại!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                mskSDT.Focus();
                return;
            }

            if (!mskSDT.MaskFull || rawSDT.Length != 10)
            {
                MessageBox.Show("Số điện thoại chưa nhập đủ 10 số. Vui lòng nhập đầy đủ!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                mskSDT.Focus();
                return;
            }

            if (rawSDT[0] != '0')
            {
                MessageBox.Show("Số điện thoại phải bắt đầu bằng số 0!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                mskSDT.Focus();
                return;
            }

            if (KiemTraSDTTrung(rawSDT))
            {
                MessageBox.Show("Số điện thoại đã được dùng cho xưởng chế tác khác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                mskSDT.Focus();
                return;
            }

            // 4. Kiểm tra địa chỉ
            if (string.IsNullOrEmpty(diaChi))
            {
                MessageBox.Show("Vui lòng nhập địa chỉ xưởng chế tác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtDiachi.Focus();
                return;
            }

            // Sửa mà không đổi gì thì đóng luôn
            if (cheDo == "SUA" && !CoThayDoi())
            {
                MessageBox.Show("Thông tin xưởng chế tác không có thay đổi.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                daLuu = true;
                this.DialogResult = DialogResult.Cancel;
                this.Close();
                return;
            }

            // 5. Lưu vào Database
            try
            {
                if (cheDo == "THEM")
                {
                    string maMoi = SinhMaXuong();
                    string sqlInsert = @"INSERT INTO xuong_che_tac (maxuong, tenxuong, sdt, diachi, trangthai)
                                         VALUES (@maxuong, @tenxuong, @sdt, @diachi, N'Hoạt động')";

                    Functions.ExecuteNonQueryParam(sqlInsert,
                        new SqlParameter("@maxuong", maMoi),
                        new SqlParameter("@tenxuong", tenXuong),
                        new SqlParameter("@sdt", rawSDT),
                        new SqlParameter("@diachi", diaChi));

                    MaXuongMoi = maMoi;
                    TenXuongMoi = tenXuong;

                    MessageBox.Show("Thêm xưởng chế tác mới thành công!\nMã xưởng: " + maMoi, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    string sqlUpdate = @"UPDATE xuong_che_tac 
                                         SET tenxuong = @tenxuong, sdt = @sdt, diachi = @diachi 
                                         WHERE maxuong = @maxuong;
                                         SELECT @@ROWCOUNT;";

                    object kq = Functions.ExecuteScalarParam(sqlUpdate,
                        new SqlParameter("@maxuong", maXuongSua),
                        new SqlParameter("@tenxuong", tenXuong),
                        new SqlParameter("@sdt", rawSDT),
                        new SqlParameter("@diachi", diaChi));

                    if (Convert.ToInt32(kq ?? 0) == 0)
                    {
                        MessageBox.Show("Xưởng chế tác không còn tồn tại, không thể cập nhật!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    MaXuongMoi = maXuongSua;
                    TenXuongMoi = tenXuong;

                    MessageBox.Show("Cập nhật xưởng chế tác thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                daLuu = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lưu dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Thêm: có nhập gì chưa. Sửa: có khác giá trị ban đầu không.
        private bool CoThayDoi()
        {
            return txtTenXuong.Text.Trim() != tenGoc
                || LaySDT() != sdtGoc
                || txtDiachi.Text.Trim() != diachiGoc;
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();   // hỏi xác nhận trong FormClosing
        }

        // Bấm Hủy hoặc dấu X: còn dữ liệu chưa lưu thì hỏi lại
        private void FrmThemxuong_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (daLuu || !CoThayDoi()) return;

            if (MessageBox.Show("Dữ liệu đã nhập chưa được lưu. Bạn có muốn hủy không?", "Xác nhận",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                e.Cancel = true;
                return;
            }
            this.DialogResult = DialogResult.Cancel;
        }
    }
}