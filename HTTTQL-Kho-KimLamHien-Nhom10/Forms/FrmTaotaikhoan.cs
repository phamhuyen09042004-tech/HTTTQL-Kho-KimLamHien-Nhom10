using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmTaotaikhoan : Form
    {
        private string cheDo = "THEM";   // THEM | XEM | SUA
        private string maNV = "";

        public FrmTaotaikhoan()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }
        public FrmTaotaikhoan(string cheDo, string maNV) : this()
        {
            this.cheDo = cheDo;
            this.maNV = maNV;
        }

        private void FrmTaotaikhoan_Load(object sender, EventArgs e)
        {
            DataTable dtChucVu = new DataTable();
            dtChucVu.Columns.Add("Text");
            dtChucVu.Columns.Add("Value");
            dtChucVu.Rows.Add("-- Chọn chức vụ --", "");
            dtChucVu.Rows.Add("Giám đốc", "Giám đốc");
            dtChucVu.Rows.Add("Quản lý kho", "Quản lý kho");
            dtChucVu.Rows.Add("Nhân viên bán hàng", "Nhân viên bán hàng");
            dtChucVu.Rows.Add("Nhân viên thu ngân", "Nhân viên thu ngân");
            dtChucVu.Rows.Add("Kế toán", "Kế toán");

            cboChucVu.DataSource = dtChucVu;
            cboChucVu.DisplayMember = "Text";
            cboChucVu.ValueMember = "Value";
            cboChucVu.SelectedIndex = 0;

            try
            {
                if (cheDo == "THEM")
                {
                    this.Text = "Tạo tài khoản nhân viên";
                    lblTitle.Text = "TẠO TÀI KHOẢN MỚI";

                    txtMaNV.Text = NguoidungBLL.SinhMaMoi();
                    txtMaNV.Enabled = false;

                    // Mật khẩu tạm sinh sẵn để Giám đốc đưa cho nhân viên
                    txtMatKhauTam.Text = NguoidungBLL.TaoMatKhauTam();
                    txtMatKhauTam.Enabled = false;

                    lblTrangThai.Text = "✔ Hoạt động";
                    lblTrangThai.ForeColor = Color.ForestGreen;
                    lblNgayTao.Text = DateTime.Now.ToString("dd/MM/yyyy");
                }
                else if (cheDo == "XEM")
                {
                    this.Text = "Xem thông tin nhân viên";
                    lblTitle.Text = "THÔNG TIN NGƯỜI DÙNG";
                    LoadThongTin();
                    KhoaTatCaO();
                    lblMatKhau.Visible = false;
                    txtMatKhauTam.Visible = false;
                    btnLuu.Visible = false;
                    btnHuy.Text = "Đóng";
                }
                else if (cheDo == "SUA")
                {
                    this.Text = "Sửa thông tin nhân viên";
                    lblTitle.Text = "THÔNG TIN NGƯỜI DÙNG";
                    LoadThongTin();

                    // Không cho sửa mã, tên đăng nhập, mật khẩu
                    txtMaNV.Enabled = false;
                    txtTenDangNhap.Enabled = false;
                    txtMatKhauTam.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được dữ liệu: " + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void LoadThongTin()
        {
            DataTable dt = NguoidungBLL.LayChiTiet(maNV);
            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Không tìm thấy thông tin nhân viên!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Close();
                return;
            }
            DataRow r = dt.Rows[0];
            txtMaNV.Text = Convert.ToString(r["manv"]);
            txtHoTen.Text = Convert.ToString(r["tennv"]);
            txtTenDangNhap.Text = Convert.ToString(r["tendangnhap"]);
            txtSDT.Text = Convert.ToString(r["sdt"]);
            txtDiaChi.Text = Convert.ToString(r["diachi"]);
            txtEmail.Text = Convert.ToString(r["email"]);
            cboChucVu.SelectedValue = Convert.ToString(r["chucvu"]);

            string tt = Convert.ToString(r["trangthai"]);
            if (tt == NguoidungBLL.TT_DAKHOA)
            {
                lblTrangThai.Text = "✖ " + tt;
                lblTrangThai.ForeColor = Color.Red;
            }
            else
            {
                lblTrangThai.Text = "✔ " + tt;
                lblTrangThai.ForeColor = Color.ForestGreen;
            }

            if (r["ngaytao"] != DBNull.Value)
                lblNgayTao.Text = Convert.ToDateTime(r["ngaytao"]).ToString("dd/MM/yyyy");
        }

        private void KhoaTatCaO()
        {
            txtMaNV.Enabled = false;
            txtHoTen.ReadOnly = true;
            txtTenDangNhap.ReadOnly = true;
            txtSDT.ReadOnly = true;
            txtDiaChi.ReadOnly = true;
            txtEmail.ReadOnly = true;
            cboChucVu.Enabled = false;
        }
        // Chế độ Thêm: tự gợi ý tên đăng nhập từ họ tên (vẫn sửa được)
        private void txtHoTen_TextChanged(object sender, EventArgs e)
        {
            if (cheDo != "THEM") return;
            txtTenDangNhap.Text = ChuyenHoTenThanhUsername(txtHoTen.Text.Trim());
        }
        private string ChuyenHoTenThanhUsername(string hoTen)
        {
            if (hoTen == "") return "";

            string s = hoTen.Normalize(NormalizationForm.FormD);
            s = Regex.Replace(s, @"\p{IsCombiningDiacriticalMarks}+", "")
                     .Replace('\u0111', 'd').Replace('\u0110', 'D');

            string[] tu = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tu.Length == 0) return "";

            string ten = tu[tu.Length - 1].ToLower();
            string hoLot = "";
            for (int i = 0; i < tu.Length - 1; i++)
                hoLot += tu[i].Substring(0, 1).ToLower();

            return Regex.Replace(ten + hoLot, @"[^a-z0-9]", "");
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            try
            {
                string chucvu = Convert.ToString(cboChucVu.SelectedValue) ?? "";

                if (cheDo == "THEM")
                {
                    string matkhauTam = txtMatKhauTam.Text;
                    NguoidungBLL.ThemNhanVien(txtMaNV.Text.Trim(), txtHoTen.Text, chucvu,
                        txtSDT.Text, txtDiaChi.Text, txtEmail.Text,
                        txtTenDangNhap.Text, matkhauTam);

                    MessageBox.Show(
                        "Thêm tài khoản thành công!\n" +
                        "Tên đăng nhập: " + txtTenDangNhap.Text.Trim() + "\n" +
                        "Mật khẩu tạm: " + matkhauTam + "\n\n" +
                        "Vui lòng thông báo mật khẩu này cho nhân viên.\n" +
                        "Họ sẽ được yêu cầu đổi mật khẩu khi đăng nhập lần đầu.",
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cheDo == "SUA")
                {
                    NguoidungBLL.CapNhatThongTin(txtMaNV.Text.Trim(), txtHoTen.Text, chucvu,
                        txtSDT.Text, txtDiaChi.Text, txtEmail.Text);

                    MessageBox.Show("Cập nhật thông tin thành công!", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            if (cheDo == "XEM")
            {
                this.Close();
                return;
            }

            if (MessageBox.Show("Dữ liệu chưa được lưu! Bạn chắc chắn muốn thoát?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.Close();
            }
        }
    }
}