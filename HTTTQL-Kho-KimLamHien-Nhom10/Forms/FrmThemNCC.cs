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
    public partial class FrmThemNCC : Form
    {
        private string cheDo = "THEM";
        private string maNCCSua = "";

        // Giá trị ban đầu, để biết người dùng đã sửa gì chưa
        private string tenGoc = "", sdtGoc = "", diachiGoc = "";
        private bool daLuu = false;

        public string MaNCCMoi = "";
        public string TenNCCMoi = "";

        public FrmThemNCC()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.cheDo = "THEM";
        }

        public FrmThemNCC(string cheDo, string maNCC)
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
            this.cheDo = cheDo;
            this.maNCCSua = maNCC;
        }

        private void FrmThemNCC_Load(object sender, EventArgs e)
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

            // Chỉ Quản lý kho và Giám đốc được thêm / sửa nhà cung cấp
            if (!NguonnhapBLL.DuocQuanLy())
            {
                MessageBox.Show("Chỉ Quản lý kho và Giám đốc được thêm / sửa nhà cung cấp.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                daLuu = true;   // đóng luôn, không hỏi
                this.BeginInvoke(new Action(this.Close));
                return;
            }

            txtNCC.MaxLength = 100;
            txtDiachi.MaxLength = 255;
            lblCanhbao.Visible = false;
            lblCanhbao.Text = "⚠ Nhà cung cấp đã tồn tại!";

            this.FormClosing -= FrmThemNCC_FormClosing;
            this.FormClosing += FrmThemNCC_FormClosing;

            if (cheDo == "SUA")
            {
                this.Text = "Sửa nhà cung cấp";
                label1.Text = "SỬA NHÀ CUNG CẤP";
                if (!LoadThongTin()) return;
            }
            else
            {
                this.Text = "Thêm mới nhà cung cấp";
                label1.Text = "THÊM NHÀ CUNG CẤP";
            }

            this.ActiveControl = txtNCC;
        }

        // Tự động sinh mã nhà cung cấp mới: NCC001, NCC002...
        private string SinhMaNCC()
        {
            string maMoi = "NCC001";
            try
            {
                string sql = @"SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(mancc, 4, 10) AS INT)), 0)
                               FROM nha_cung_cap
                               WHERE mancc LIKE 'NCC%'";
                int so = Convert.ToInt32(Functions.ExecuteScalarParam(sql) ?? 0);
                maMoi = "NCC" + (so + 1).ToString("D3");
            }
            catch
            {
                maMoi = "NCC001";
            }
            return maMoi;
        }

        // Kiểm tra trùng tên nhà cung cấp trong CSDL (không phân biệt hoa thường, bỏ khoảng trắng 2 đầu)
        private bool KiemTraTenTrung(string tenNCC)
        {
            try
            {
                string sql = @"SELECT COUNT(*) FROM nha_cung_cap
                               WHERE LTRIM(RTRIM(tenncc)) = @ten AND mancc <> @ma";
                object kq = Functions.ExecuteScalarParam(sql,
                    new SqlParameter("@ten", tenNCC),
                    new SqlParameter("@ma", cheDo == "SUA" ? maNCCSua : ""));
                return Convert.ToInt32(kq ?? 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        // Số điện thoại đã thuộc nhà cung cấp khác chưa
        private bool KiemTraSDTTrung(string sdt)
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM nha_cung_cap WHERE sdt = @sdt AND mancc <> @ma";
                object kq = Functions.ExecuteScalarParam(sql,
                    new SqlParameter("@sdt", sdt),
                    new SqlParameter("@ma", cheDo == "SUA" ? maNCCSua : ""));
                return Convert.ToInt32(kq ?? 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        private void txtNCC_Leave(object sender, EventArgs e)
        {
            string tenNCC = txtNCC.Text.Trim();
            if (string.IsNullOrEmpty(tenNCC))
            {
                lblCanhbao.Visible = false;
                return;
            }

            lblCanhbao.Visible = KiemTraTenTrung(tenNCC);
        }

        private void txtNCC_TextChanged(object sender, EventArgs e)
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
                string sql = "SELECT mancc, tenncc, sdt, diachi FROM nha_cung_cap WHERE mancc = @ma";
                DataTable dt = Functions.GetDataToTableParam(sql, new SqlParameter("@ma", maNCCSua));

                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà cung cấp!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    daLuu = true;
                    this.BeginInvoke(new Action(this.Close));
                    return false;
                }

                DataRow row = dt.Rows[0];
                txtNCC.Text = row["tenncc"].ToString().Trim();
                mskSDT.Text = row["sdt"].ToString().Trim();
                txtDiachi.Text = row["diachi"].ToString().Trim();

                tenGoc = txtNCC.Text;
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
            string tenNCC = txtNCC.Text.Trim();
            string diaChi = txtDiachi.Text.Trim();
            string rawSDT = LaySDT();

            // 1. Kiểm tra bắt buộc nhập tên nhà cung cấp
            if (string.IsNullOrEmpty(tenNCC))
            {
                MessageBox.Show("Vui lòng nhập tên nhà cung cấp!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNCC.Focus();
                return;
            }

            // 2. Kiểm tra tên nhà cung cấp đã tồn tại
            if (KiemTraTenTrung(tenNCC))
            {
                MessageBox.Show("Tên nhà cung cấp đã tồn tại, vui lòng nhập tên khác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lblCanhbao.Visible = true;
                txtNCC.Focus();
                return;
            }

            // 3. Kiểm tra số điện thoại: đủ 10 số, bắt đầu bằng 0, không trùng nhà cung cấp khác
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
                MessageBox.Show("Số điện thoại đã được dùng cho nhà cung cấp khác!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                mskSDT.Focus();
                return;
            }

            // 4. Kiểm tra địa chỉ
            if (string.IsNullOrEmpty(diaChi))
            {
                MessageBox.Show("Vui lòng nhập địa chỉ nhà cung cấp!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtDiachi.Focus();
                return;
            }

            // Sửa mà không đổi gì thì đóng luôn
            if (cheDo == "SUA" && !CoThayDoi())
            {
                MessageBox.Show("Thông tin nhà cung cấp không có thay đổi.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                    string maMoi = SinhMaNCC();
                    string sqlInsert = @"INSERT INTO nha_cung_cap (mancc, tenncc, sdt, diachi, trangthai)
                                         VALUES (@mancc, @tenncc, @sdt, @diachi, N'Hoạt động')";

                    Functions.ExecuteNonQueryParam(sqlInsert,
                        new SqlParameter("@mancc", maMoi),
                        new SqlParameter("@tenncc", tenNCC),
                        new SqlParameter("@sdt", rawSDT),
                        new SqlParameter("@diachi", diaChi));

                    MaNCCMoi = maMoi;
                    TenNCCMoi = tenNCC;

                    MessageBox.Show("Thêm nhà cung cấp mới thành công!\nMã nhà cung cấp: " + maMoi, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    string sqlUpdate = @"UPDATE nha_cung_cap 
                                         SET tenncc = @tenncc, sdt = @sdt, diachi = @diachi 
                                         WHERE mancc = @mancc;
                                         SELECT @@ROWCOUNT;";

                    object kq = Functions.ExecuteScalarParam(sqlUpdate,
                        new SqlParameter("@mancc", maNCCSua),
                        new SqlParameter("@tenncc", tenNCC),
                        new SqlParameter("@sdt", rawSDT),
                        new SqlParameter("@diachi", diaChi));

                    if (Convert.ToInt32(kq ?? 0) == 0)
                    {
                        MessageBox.Show("Nhà cung cấp không còn tồn tại, không thể cập nhật!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    MaNCCMoi = maNCCSua;
                    TenNCCMoi = tenNCC;

                    MessageBox.Show("Cập nhật nhà cung cấp thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            return txtNCC.Text.Trim() != tenGoc
                || LaySDT() != sdtGoc
                || txtDiachi.Text.Trim() != diachiGoc;
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();   // hỏi xác nhận trong FormClosing
        }

        // Bấm Hủy hoặc dấu X: còn dữ liệu chưa lưu thì hỏi lại
        private void FrmThemNCC_FormClosing(object sender, FormClosingEventArgs e)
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