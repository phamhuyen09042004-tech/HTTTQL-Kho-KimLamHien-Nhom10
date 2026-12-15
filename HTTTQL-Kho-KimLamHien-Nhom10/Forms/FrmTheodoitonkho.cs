using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ClosedXML.Excel;
using HTTTQL_Kho_KimLamHien_Nhom10.BLL;
using HTTTQL_Kho_KimLamHien_Nhom10.Class;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Forms
{
    public partial class FrmTheodoitonkho : Form
    {
        private DataTable dtChiTiet;

        public FrmTheodoitonkho()
        {
            InitializeComponent();
            Functions.ApplyGlobalStyles(this);
        }

        private void FrmTheodoitonkho_Load(object sender, EventArgs e)
        {
            string imgPath = Application.StartupPath + @"\Images\Giaodien\gd10.png";
            if (File.Exists(imgPath))
                btnQuaylai.Image = Image.FromFile(imgPath);

            // Thiết lập giá trị mặc định cho DatePicker
            dtpNgay1.Value = DateTime.Today;
            dtpNgay1.MaxDate = DateTime.Today;

            // Khởi tạo ComboBox loại kho theo dữ liệu bảng kho (KHO_B02: Kho vàng, KHO_B01: Kho bạc)
            cboTenNV.Items.Clear();
            cboTenNV.Items.Add("Tất cả");
            cboTenNV.Items.Add("Kho vàng");
            cboTenNV.Items.Add("Kho bạc");
            cboTenNV.SelectedIndex = 0;

            // Thiết lập trạng thái chỉ đọc cho các TextBox tổng hợp
            txtTongDT.ReadOnly = true;
            guna2TextBox1.ReadOnly = true;
            guna2TextBox2.ReadOnly = true;

            // Đăng ký sự kiện cho các nút (giữ nguyên Designer.cs)
            btnLoc.Click += btnLoc_Click;
            guna2Xoaloc.Click += guna2Xoaloc_Click;
            btnQuaylai.Click += btnQuaylai_Click;
            guna2Button1.Click += btnQuaylai_Click;    // nút Hủy
            guna2Button2.Click += btnXuatExcel_Click;  // nút Xuất Excel

            LoadDuLieu();
        }

        private void LoadDuLieu()
        {
            DateTime ngay = dtpNgay1.Value.Date;
            string makho = "ALL";
            if (cboTenNV.Text == "Kho vàng") makho = "KHO_B02";
            else if (cboTenNV.Text == "Kho bạc") makho = "KHO_B01";

            try
            {
                // 1. Tải bảng tồn kho chi tiết
                dtChiTiet = BaocaoBLL.LayChiTietTheoDoiTonKho(ngay, makho);

                if (dtChiTiet == null || dtChiTiet.Rows.Count == 0)
                {
                    MessageBox.Show("Không có dữ liệu trong ngày này", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dtgridDSdon.DataSource = null;
                    dtgridSanpham.DataSource = null;

                    txtTongDT.Text = "0 VNĐ";
                    guna2TextBox1.Text = "0 HĐ (TB: 0 VNĐ/HĐ)";
                    guna2TextBox2.Text = "Vốn: 0 | Lãi: 0 (0.00%)";
                    return;
                }

                dtgridDSdon.DataSource = dtChiTiet;
                DinhDangGridDSdon();

                // 2. Lọc danh sách hàng sắp hết (tồn cuối <= ngưỡng tối thiểu)
                DataView dvWarning = new DataView(dtChiTiet);
                dvWarning.RowFilter = "TonCuoiNgay <= NguongCanhBao";
                DataTable dtWarning = dvWarning.ToTable();
                dtgridSanpham.DataSource = dtWarning;
                DinhDangGridSanpham();

                // 3. Tải tổng hợp doanh thu ngày
                DataTable dtDoanhThu = BaocaoBLL.LayTongHopDoanhThuNgay(ngay, makho);
                decimal tongDoanhThu = 0;
                int soHoaDon = 0;
                decimal tongGiaVon = 0;

                if (dtDoanhThu != null && dtDoanhThu.Rows.Count > 0)
                {
                    tongDoanhThu = Convert.ToDecimal(dtDoanhThu.Rows[0]["TongDoanhThu"]);
                    soHoaDon = Convert.ToInt32(dtDoanhThu.Rows[0]["SoHoaDon"]);
                    tongGiaVon = Convert.ToDecimal(dtDoanhThu.Rows[0]["TongGiaVon"]);
                }

                decimal loiNhuanGop = tongDoanhThu - tongGiaVon;
                decimal tyLeLoiNhuan = tongDoanhThu > 0 ? (loiNhuanGop / tongDoanhThu) * 100 : 0;
                decimal doanhThuTB = soHoaDon > 0 ? tongDoanhThu / soHoaDon : 0;

                txtTongDT.Text = tongDoanhThu.ToString("N0") + " VNĐ";
                guna2TextBox1.Text = soHoaDon.ToString("N0") + " HĐ (TB: " + doanhThuTB.ToString("N0") + " VNĐ/HĐ)";
                guna2TextBox2.Text = "Vốn: " + tongGiaVon.ToString("N0") + " | Lãi: " + loiNhuanGop.ToString("N0") + " (" + tyLeLoiNhuan.ToString("F2") + "%)";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tải dữ liệu theo dõi tồn kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DinhDangGridDSdon()
        {
            if (dtgridDSdon.Columns.Count == 0) return;

            dtgridDSdon.ReadOnly = true;
            dtgridDSdon.AllowUserToAddRows = false;

            dtgridDSdon.Columns["MaHang"].HeaderText = "Mã hàng";
            dtgridDSdon.Columns["TenHang"].HeaderText = "Tên hàng";
            dtgridDSdon.Columns["LoaiHang"].HeaderText = "Loại hàng";
            dtgridDSdon.Columns["DVT"].HeaderText = "ĐVT";
            dtgridDSdon.Columns["TonDauNgay"].HeaderText = "Tồn đầu";
            dtgridDSdon.Columns["NhapTrongNgay"].HeaderText = "Nhập";
            dtgridDSdon.Columns["BanTrongNgay"].HeaderText = "Bán";
            dtgridDSdon.Columns["TonCuoiNgay"].HeaderText = "Tồn cuối";
            dtgridDSdon.Columns["TrongLuongTon"].HeaderText = "TL tồn";
            dtgridDSdon.Columns["GiaVonBinhQuan"].HeaderText = "Giá vốn BQ";
            dtgridDSdon.Columns["TongGiaVonBan"].HeaderText = "Giá vốn bán";

            if (dtgridDSdon.Columns.Contains("NguongCanhBao"))
                dtgridDSdon.Columns["NguongCanhBao"].Visible = false;

            string[] cotSoNguyen = { "TonDauNgay", "NhapTrongNgay", "BanTrongNgay", "TonCuoiNgay", "GiaVonBinhQuan", "TongGiaVonBan" };
            foreach (string col in cotSoNguyen)
            {
                dtgridDSdon.Columns[col].DefaultCellStyle.Format = "#,##0";
                dtgridDSdon.Columns[col].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            dtgridDSdon.Columns["TrongLuongTon"].DefaultCellStyle.Format = "#,##0.00";
            dtgridDSdon.Columns["TrongLuongTon"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void DinhDangGridSanpham()
        {
            if (dtgridSanpham.Columns.Count == 0) return;

            dtgridSanpham.ReadOnly = true;
            dtgridSanpham.AllowUserToAddRows = false;

            foreach (DataGridViewColumn col in dtgridSanpham.Columns)
            {
                if (col.Name == "MaHang" || col.Name == "TenHang" || col.Name == "TonCuoiNgay" || col.Name == "NguongCanhBao")
                {
                    col.Visible = true;
                    if (col.Name == "MaHang") col.HeaderText = "Mã hàng";
                    else if (col.Name == "TenHang") col.HeaderText = "Tên hàng";
                    else if (col.Name == "TonCuoiNgay") col.HeaderText = "Tồn cuối";
                    else if (col.Name == "NguongCanhBao") col.HeaderText = "Tồn tối thiểu";
                }
                else
                {
                    col.Visible = false;
                }
            }

            dtgridSanpham.Columns["TonCuoiNgay"].DefaultCellStyle.Format = "#,##0";
            dtgridSanpham.Columns["NguongCanhBao"].DefaultCellStyle.Format = "#,##0";
            dtgridSanpham.Columns["TonCuoiNgay"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgridSanpham.Columns["NguongCanhBao"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void btnLoc_Click(object sender, EventArgs e)
        {
            if (dtpNgay1.Value.Date > DateTime.Today)
            {
                MessageBox.Show("Không được chọn ngày lớn hơn ngày hiện tại!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadDuLieu();
        }

        private void guna2Xoaloc_Click(object sender, EventArgs e)
        {
            dtpNgay1.Value = DateTime.Today;
            cboTenNV.SelectedIndex = 0;
            LoadDuLieu();
        }

        private void btnQuaylai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnXuatExcel_Click(object sender, EventArgs e)
        {
            if (dtChiTiet == null || dtChiTiet.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất Excel!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel Workbook|*.xlsx";
                    sfd.FileName = "TheoDoiTonKho_" + dtpNgay1.Value.ToString("yyyyMMdd") + "_" + DateTime.Now.ToString("HHmmss");

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        using (var wb = new XLWorkbook())
                        {
                            var ws = wb.Worksheets.Add("Theo dõi tồn kho");

                            // 1. Ghi tiêu đề báo cáo
                            ws.Cell(1, 1).Value = "BÁO CÁO THEO DÕI TỒN KHO HÀNG NGÀY";
                            ws.Cell(1, 1).Style.Font.Bold = true;
                            ws.Cell(1, 1).Style.Font.FontSize = 16;
                            ws.Cell(1, 1).Style.Font.FontColor = XLColor.DarkRed;
                            ws.Range("A1:K1").Merge();
                            ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            ws.Cell(2, 1).Value = "Ngày theo dõi: " + dtpNgay1.Value.ToString("dd/MM/yyyy");
                            ws.Cell(2, 1).Style.Font.Italic = true;
                            ws.Range("A2:K2").Merge();
                            ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            ws.Cell(3, 1).Value = "Loại kho: " + cboTenNV.Text;
                            ws.Cell(3, 1).Style.Font.Italic = true;
                            ws.Range("A3:K3").Merge();
                            ws.Cell(3, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            // 2. Ghi tiêu đề cột (Header)
                            string[] headers = { "Mã hàng", "Tên hàng", "Loại hàng", "ĐVT", "Tồn đầu", "Nhập trong ngày", "Bán trong ngày", "Tồn cuối", "Trọng lượng tồn", "Giá vốn bình quân", "Tổng giá vốn đã bán" };
                            for (int i = 0; i < headers.Length; i++)
                            {
                                var cell = ws.Cell(5, i + 1);
                                cell.Value = headers[i];
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.FromArgb(139, 0, 0);
                                cell.Style.Font.FontColor = XLColor.White;
                                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            }

                            // 3. Ghi dữ liệu
                            int r = 6;
                            foreach (DataRow row in dtChiTiet.Rows)
                            {
                                ws.Cell(r, 1).Value = row["MaHang"].ToString();
                                ws.Cell(r, 2).Value = row["TenHang"].ToString();
                                ws.Cell(r, 3).Value = row["LoaiHang"].ToString();
                                ws.Cell(r, 4).Value = row["DVT"].ToString();

                                ws.Cell(r, 5).Value = Convert.ToDouble(row["TonDauNgay"]);
                                ws.Cell(r, 5).Style.NumberFormat.Format = "#,##0";

                                ws.Cell(r, 6).Value = Convert.ToDouble(row["NhapTrongNgay"]);
                                ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0";

                                ws.Cell(r, 7).Value = Convert.ToDouble(row["BanTrongNgay"]);
                                ws.Cell(r, 7).Style.NumberFormat.Format = "#,##0";

                                ws.Cell(r, 8).Value = Convert.ToDouble(row["TonCuoiNgay"]);
                                ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0";

                                ws.Cell(r, 9).Value = Convert.ToDouble(row["TrongLuongTon"]);
                                ws.Cell(r, 9).Style.NumberFormat.Format = "#,##0.00";

                                ws.Cell(r, 10).Value = Convert.ToDouble(row["GiaVonBinhQuan"]);
                                ws.Cell(r, 10).Style.NumberFormat.Format = "#,##0";

                                ws.Cell(r, 11).Value = Convert.ToDouble(row["TongGiaVonBan"]);
                                ws.Cell(r, 11).Style.NumberFormat.Format = "#,##0";

                                for (int col = 1; col <= 11; col++)
                                    ws.Cell(r, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                r++;
                            }

                            // 4. Ghi tổng hợp tài chính cuối bảng
                            r += 1;
                            ws.Cell(r, 1).Value = "TỔNG HỢP TRONG NGÀY:";
                            ws.Cell(r, 1).Style.Font.Bold = true;
                            ws.Range(ws.Cell(r, 1), ws.Cell(r, 4)).Merge();

                            r += 1;
                            ws.Cell(r, 2).Value = "Tổng doanh thu:";
                            ws.Cell(r, 3).Value = txtTongDT.Text;
                            ws.Cell(r, 3).Style.Font.Bold = true;

                            r += 1;
                            ws.Cell(r, 2).Value = "Số hóa đơn hoàn tất:";
                            ws.Cell(r, 3).Value = guna2TextBox1.Text;
                            ws.Cell(r, 3).Style.Font.Bold = true;

                            r += 1;
                            ws.Cell(r, 2).Value = "Tổng giá vốn & lợi nhuận:";
                            ws.Cell(r, 3).Value = guna2TextBox2.Text;
                            ws.Cell(r, 3).Style.Font.Bold = true;

                            ws.Columns().AdjustToContents();
                            wb.SaveAs(sfd.FileName);

                            MessageBox.Show("Xuất file Excel thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi xuất file Excel: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
