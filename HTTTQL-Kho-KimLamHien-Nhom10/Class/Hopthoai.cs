using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HTTTQL_Kho_KimLamHien_Nhom10.Class
{
    // Hộp thoại dựng bằng code, không cần Designer
    internal class Hopthoai
    {
        // Ô nhập lý do. Trả về lý do đã nhập (đã Trim), null nếu bấm Hủy hoặc đóng.
        public static string NhapLyDo(string tieuDe, string nhan)
        {
            using (Form f = new Form())
            {
                f.Text = tieuDe;
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(520, 260);

                Label lbl = new Label { Text = nhan, AutoSize = true, Location = new Point(15, 15) };
                TextBox txt = new TextBox
                {
                    Multiline = true,
                    MaxLength = 255,
                    ScrollBars = ScrollBars.Vertical,
                    Location = new Point(15, 45),
                    Size = new Size(490, 140)
                };
                Button btnOk = new Button { Text = "Xác nhận", Location = new Point(275, 200), Size = new Size(110, 40) };
                Button btnHuy = new Button
                {
                    Text = "Hủy",
                    Location = new Point(395, 200),
                    Size = new Size(110, 40),
                    DialogResult = DialogResult.Cancel
                };
                btnOk.Click += (s, e) =>
                {
                    if (txt.Text.Trim() == "")
                    {
                        MessageBox.Show("Vui lòng nhập lý do.", "Thông báo",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txt.Focus();
                        return;
                    }
                    f.DialogResult = DialogResult.OK;
                };

                f.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnHuy });
                f.CancelButton = btnHuy;
                Functions.ApplyGlobalStyles(f);

                return f.ShowDialog() == DialogResult.OK ? txt.Text.Trim() : null;
            }
        }
        // Xem một bảng chỉ đọc. cot / tieuDeCot: cột hiện và tiêu đề; cotSo: cột định dạng số N0.
        public static void XemBang(string tieuDe, string thongTin, DataTable dt,
                                   string[] cot, string[] tieuDeCot, string[] cotSo)
        {
            using (Form f = new Form())
            {
                f.Text = tieuDe;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ClientSize = new Size(1100, 600);
                f.MinimizeBox = false;

                Label lbl = new Label
                {
                    Text = thongTin,
                    Dock = DockStyle.Top,
                    AutoSize = false,
                    Height = 110,
                    Padding = new Padding(10),
                    Font = new Font("Segoe UI", 11f)
                };
                DataGridView dgv = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    BackgroundColor = Color.White,
                    AutoGenerateColumns = false
                };
                for (int i = 0; i < cot.Length; i++)
                {
                    DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn
                    {
                        Name = cot[i],
                        DataPropertyName = cot[i],
                        HeaderText = tieuDeCot[i]
                    };
                    if (cotSo.Contains(cot[i]))
                    {
                        c.DefaultCellStyle.Format = "N0";
                        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                    dgv.Columns.Add(c);
                }
                dgv.DataSource = dt;

                Button btnDong = new Button
                {
                    Text = "Đóng",
                    Dock = DockStyle.Bottom,
                    Height = 45,
                    DialogResult = DialogResult.Cancel
                };

                f.Controls.Add(dgv);
                f.Controls.Add(lbl);
                f.Controls.Add(btnDong);
                f.CancelButton = btnDong;
                Functions.ApplyGlobalStyles(f);
                f.ShowDialog();
            }
        }
    }
}