using System;
using System.Drawing;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class ReportForm : Form
    {
        private ComboBox cboType, cboRange, cboBranch;
        private Button   btnPreview;
        private ListView lvReport;
        private Label    lblSummary;

        public ReportForm()
        {
            Text = "LibraryMS — Report Generator"; Size = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen; BackColor = Theme.Cream; Font = Theme.FontBody;

            int y = 20;
            Controls.Add(new Label { Text = "Report Generator", Font = new Font("Georgia", 18f), ForeColor = Theme.Navy, Left = 24, Top = y, Width = 600, Height = 34 }); y += 50;

            // Filters
            var pnlF = new Panel { Left = 24, Top = y, Width = 900, Height = 70, BackColor = Theme.White };
            pnlF.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlF.Width-1, pnlF.Height-1); };

            cboType  = MakeCombo(pnlF, new[] { "Borrowing Summary", "Overdue Loans", "Member Activity", "Book Inventory", "Available Books" }, 16,  18, 200);
            cboRange = MakeCombo(pnlF, new[] { "All Time", "This Month", "This Quarter", "This Year", "Last 30 Days" },                          228, 18, 180);
            cboBranch= MakeCombo(pnlF, new[] { "All Branches", "Main Branch" },                                                                   420, 18, 160);

            pnlF.Controls.Add(MiniLabel("Report Type", 16, 4));
            pnlF.Controls.Add(MiniLabel("Date Range",  228, 4));
            pnlF.Controls.Add(MiniLabel("Branch",      420, 4));

            btnPreview = new Button { Text = "▶  Generate Preview", Left = 700, Top = 18, Width = 180 }; Theme.StyleButtonPrimary(btnPreview); btnPreview.Click += BtnPreview_Click; pnlF.Controls.Add(btnPreview);
            Controls.Add(pnlF); y += 84;

            // Summary
            lblSummary = new Label { Left = 24, Top = y, Width = 900, Height = 24, Font = Theme.FontBold, ForeColor = Theme.Navy }; Controls.Add(lblSummary); y += 30;

            // Table
            lvReport = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Left = 24, Top = y, Width = 900, Height = 380, Font = Theme.FontBody, BackColor = Theme.White };
            Controls.Add(lvReport);
            y += 394;

            // Export
            var pnlEx = new Panel { Left = 24, Top = y, Width = 900, Height = 44, BackColor = Theme.CreamDark };
            pnlEx.Controls.Add(new Label { Text = "Export as:", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 14, Top = 13, Width = 70, Height = 18 });
            int ex = 90;
            foreach (var fmt in new[] { "PDF", "Excel", "CSV", "Print" })
            {
                var eb = new Button { Text = fmt, Left = ex, Top = 7, Width = 80, Height = 30, FlatStyle = FlatStyle.Flat, Font = Theme.FontSmall, BackColor = Theme.White, Cursor = Cursors.Hand };
                eb.FlatAppearance.BorderColor = Theme.Border;
                eb.Click += (s, e) =>
                {
                    if (fmt == "Print") { MessageBox.Show("Integrate PrintDocument for real printing.", "Print", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                    using var dlg = new SaveFileDialog { FileName = $"LibraryReport_{DateTime.Now:yyyyMMdd}", Filter = fmt == "PDF" ? "PDF|*.pdf" : fmt == "Excel" ? "Excel|*.xlsx" : "CSV|*.csv" };
                    if (dlg.ShowDialog() == DialogResult.OK) MessageBox.Show($"Saved to:\n{dlg.FileName}\n\n(Integrate iTextSharp/EPPlus/CsvHelper for real export.)", "Exported");
                };
                pnlEx.Controls.Add(eb); ex += 88;
            }
            Controls.Add(pnlEx);
        }

        private void BtnPreview_Click(object? sender, EventArgs e)
        {
            lvReport.Items.Clear(); lvReport.Columns.Clear();

            string type = cboType.Text;
            try
            {
                using var conn = DatabaseConnection.Instance.GetConnection();
                using var cmd  = conn.CreateCommand();

                switch (type)
                {
                    case "Borrowing Summary":
                        lvReport.Columns.Add("Loan ID", 80); lvReport.Columns.Add("Member", 180); lvReport.Columns.Add("Book", 220); lvReport.Columns.Add("Author", 140); lvReport.Columns.Add("Loan Date", 100); lvReport.Columns.Add("Return Date", 110);
                        cmd.CommandText = "SELECT loan_id,CONCAT(first_name,' ',last_name),book_title,author_name,loan_date,IFNULL(return_date,'Pending') FROM view_borrowed_books ORDER BY loan_id DESC";
                        break;
                    case "Available Books":
                        lvReport.Columns.Add("Copy ID", 70); lvReport.Columns.Add("Title", 260); lvReport.Columns.Add("Author", 180); lvReport.Columns.Add("Copy #", 70); lvReport.Columns.Add("Status", 90);
                        cmd.CommandText = "SELECT copy_id,title,author_name,copy_number,status FROM view_available_books";
                        break;
                    case "Member Activity":
                        lvReport.Columns.Add("Member ID", 90); lvReport.Columns.Add("First Name", 130); lvReport.Columns.Add("Last Name", 130); lvReport.Columns.Add("Total Borrowed", 120);
                        cmd.CommandText = "SELECT member_id,first_name,last_name,total_books_borrowed FROM view_member_loan_history ORDER BY total_books_borrowed DESC";
                        break;
                    case "Book Inventory":
                        lvReport.Columns.Add("Book ID", 70); lvReport.Columns.Add("Title", 250); lvReport.Columns.Add("Author", 170); lvReport.Columns.Add("Genre", 110); lvReport.Columns.Add("Copies", 70); lvReport.Columns.Add("Available", 80);
                        cmd.CommandText = "SELECT b.book_id,b.title,a.author_name,b.genre,COUNT(bc.copy_id),(SELECT COUNT(*) FROM book_copies bc2 WHERE bc2.book_id=b.book_id AND bc2.status_='Available') FROM books b JOIN authors a ON b.author_id=a.author_id LEFT JOIN book_copies bc ON bc.book_id=b.book_id GROUP BY b.book_id";
                        break;
                    default:
                        lvReport.Columns.Add("Loan ID", 80); lvReport.Columns.Add("Member", 180); lvReport.Columns.Add("Book", 220); lvReport.Columns.Add("Loan Date", 100); lvReport.Columns.Add("Return Date", 110);
                        cmd.CommandText = "SELECT loan_id,CONCAT(first_name,' ',last_name),book_title,loan_date,return_date FROM view_borrowed_books WHERE return_date IS NULL OR return_date < CURDATE()";
                        break;
                }

                int count = 0;
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    var item = new ListViewItem(rdr[0]?.ToString() ?? "");
                    for (int i = 1; i < rdr.FieldCount; i++) item.SubItems.Add(rdr[i]?.ToString() ?? "");
                    lvReport.Items.Add(item); count++;
                }
                lblSummary.Text = $"  {type}  ·  {count} row(s)  ·  {cboRange.Text}  ·  {cboBranch.Text}";
            }
            catch (Exception ex)
            {
                lblSummary.Text = $"Error: {ex.Message}";
            }
        }

        private ComboBox MakeCombo(Panel parent, string[] items, int left, int top, int width)
        {
            var cb = new ComboBox { Left = left, Top = top, Width = width, DropDownStyle = ComboBoxStyle.DropDownList }; Theme.StyleInput(cb); cb.Items.AddRange(items); cb.SelectedIndex = 0; parent.Controls.Add(cb); return cb;
        }

        private Label MiniLabel(string text, int left, int top) => new Label { Text = text.ToUpper(), Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = left, Top = top, Width = 200, Height = 14 };
    }
}
