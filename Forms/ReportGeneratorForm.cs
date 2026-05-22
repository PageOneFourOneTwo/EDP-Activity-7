using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LibraryMS.Database;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace LibraryMS.Forms
{
    public class ReportGeneratorForm : Form
    {
        private readonly ReportRepository _repo = new();

        // Filter controls
        private ComboBox       cboReportType;
        private DateTimePicker dtpFrom, dtpTo;
        private Button         btnGenerate, btnClear, btnExport, btnClose;

        // Display
        private DataGridView   dgvReport;
        private Label          lblReportInfo, lblStatus;

        // Signature
        private TextBox        txtSignedBy, txtDesignation;

        // Current data
        private DataTable?     _currentData;
        private string         _currentReportName = "";

        public ReportGeneratorForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — Report Generator";
            Size            = new Size(1060, 720);
            MinimumSize     = new Size(1060, 720);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            Font            = Theme.FontBody;

            // ── Header ────────────────────────────────────────────────────────
            var hdr = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "📊  Report Generator", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 20, Top = 12, Width = 500, Height = 30 });
            hdr.Controls.Add(new Label { Text = "Generate reports and export to Excel with charts", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 20, Top = 42, Width = 600, Height = 16 });

            // ── Filter panel ──────────────────────────────────────────────────
            var pnlFilter = new Panel { Left = 20, Top = 72, Width = 1010, Height = 72, BackColor = Theme.White };
            pnlFilter.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlFilter.Width - 1, pnlFilter.Height - 1); };

            pnlFilter.Controls.Add(MiniLabel("REPORT TYPE", 16, 6));
            cboReportType = new ComboBox { Left = 16, Top = 24, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cboReportType.Items.AddRange(new object[] { "Borrowing Report", "Overdue & Fines Report", "Member Activity Report" });
            cboReportType.SelectedIndex = 0;
            Theme.StyleInput(cboReportType);
            pnlFilter.Controls.Add(cboReportType);

            pnlFilter.Controls.Add(MiniLabel("FROM DATE", 252, 6));
            dtpFrom = new DateTimePicker { Left = 252, Top = 24, Width = 160, Format = DateTimePickerFormat.Short, Value = new DateTime(DateTime.Today.Year, 1, 1) };
            pnlFilter.Controls.Add(dtpFrom);

            pnlFilter.Controls.Add(MiniLabel("TO DATE", 428, 6));
            dtpTo = new DateTimePicker { Left = 428, Top = 24, Width = 160, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlFilter.Controls.Add(dtpTo);

            btnGenerate = new Button { Text = "🔍  Generate", Left = 608, Top = 22, Width = 130 };
            Theme.StyleButtonPrimary(btnGenerate);
            btnGenerate.Click += BtnGenerate_Click;
            pnlFilter.Controls.Add(btnGenerate);

            btnClear = new Button { Text = "↺ Clear", Left = 746, Top = 22, Width = 90 };
            Theme.StyleButtonSecondary(btnClear);
            btnClear.Click += (s, e) => { dgvReport.DataSource = null; lblReportInfo.Text = ""; lblStatus.Text = ""; _currentData = null; };
            pnlFilter.Controls.Add(btnClear);

            // ── Report info label ─────────────────────────────────────────────
            lblReportInfo = new Label { Left = 20, Top = 154, Width = 1010, Height = 22, Font = Theme.FontBold, ForeColor = Theme.Navy };

            // ── DataGridView ──────────────────────────────────────────────────
            dgvReport = new DataGridView
            {
                Left = 20, Top = 180, Width = 1010, Height = 370,
                ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.White, BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false, Font = Theme.FontSmall,
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 248, 252) },
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Theme.Navy, ForeColor = Color.White,
                    Font = Theme.FontLabel, Alignment = DataGridViewContentAlignment.MiddleLeft,
                    Padding = new Padding(4, 0, 0, 0)
                }
            };
            dgvReport.EnableHeadersVisualStyles = false;

            // ── Signature section ─────────────────────────────────────────────
            var pnlSig = new Panel { Left = 20, Top = 558, Width = 1010, Height = 70, BackColor = Theme.White };
            pnlSig.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlSig.Width - 1, pnlSig.Height - 1); };

            pnlSig.Controls.Add(MiniLabel("PREPARED / SIGNED BY", 16, 6));
            txtSignedBy = new TextBox { Left = 16, Top = 24, Width = 280, Text = Session.CurrentUser?.FullName ?? "" };
            Theme.StyleInput(txtSignedBy);
            pnlSig.Controls.Add(txtSignedBy);

            pnlSig.Controls.Add(MiniLabel("DESIGNATION", 312, 6));
            txtDesignation = new TextBox { Left = 312, Top = 24, Width = 200, PlaceholderText = "e.g. Head Librarian" };
            txtDesignation.Text = Session.CurrentUser?.RoleName ?? "";
            Theme.StyleInput(txtDesignation);
            pnlSig.Controls.Add(txtDesignation);

            // Export button inside sig panel
            btnExport = new Button { Text = "📄  Export to Excel", Left = 750, Top = 18, Width = 170, Height = 38 };
            Theme.StyleButtonGold(btnExport);
            btnExport.Click += BtnExport_Click;
            pnlSig.Controls.Add(btnExport);

            // ── Status + close ────────────────────────────────────────────────
            lblStatus = new Label { Left = 20, Top = 640, Width = 800, Height = 22, Font = Theme.FontSmall };

            btnClose = new Button { Text = "Close", Left = 910, Top = 636, Width = 120 };
            Theme.StyleButtonSecondary(btnClose);
            btnClose.Click += (s, e) => Close();

            // ── Assemble ──────────────────────────────────────────────────────
            Controls.AddRange(new Control[]
            {
                hdr, pnlFilter, lblReportInfo, dgvReport, pnlSig, lblStatus, btnClose
            });
        }

        private Label MiniLabel(string text, int left, int top) =>
            new Label { Text = text, Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = left, Top = top, Width = 220, Height = 16 };

        // ── Generate report ───────────────────────────────────────────────────
        private void BtnGenerate_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "";
            if (dtpFrom.Value > dtpTo.Value)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  From date cannot be after To date."; return; }

            try
            {
                btnGenerate.Enabled = false;
                btnGenerate.Text    = "Loading...";

                _currentReportName = cboReportType.Text;
                _currentData = _currentReportName switch
                {
                    "Borrowing Report"       => _repo.GetBorrowingReport(dtpFrom.Value, dtpTo.Value),
                    "Overdue & Fines Report" => _repo.GetOverdueFinesReport(dtpFrom.Value, dtpTo.Value),
                    _                        => _repo.GetMemberActivityReport(dtpFrom.Value, dtpTo.Value)
                };

                dgvReport.DataSource = _currentData;

                // Style header
                foreach (DataGridViewColumn col in dgvReport.Columns)
                    col.MinimumWidth = 80;

                lblReportInfo.Text = $"  {_currentReportName}   |   " +
                                     $"{_currentData.Rows.Count} record(s)   |   " +
                                     $"{dtpFrom.Value:MMM dd, yyyy} — {dtpTo.Value:MMM dd, yyyy}";

                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text      = $"✓  Report generated successfully. {_currentData.Rows.Count} record(s) found.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"⚠  {ex.Message}";
            }
            finally
            {
                btnGenerate.Enabled = true;
                btnGenerate.Text    = "🔍  Generate";
            }
        }

        // ── Export to Excel ───────────────────────────────────────────────────
        private void BtnExport_Click(object? sender, EventArgs e)
        {
            if (_currentData == null || _currentData.Rows.Count == 0)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Generate a report first before exporting."; return; }

            using var dlg = new SaveFileDialog
            {
                Title    = "Save Excel Report",
                FileName = $"{_currentReportName.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}",
                Filter   = "Excel Files (*.xlsx)|*.xlsx"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                btnExport.Enabled = false;
                btnExport.Text    = "Exporting...";

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var pkg = new ExcelPackage();

                // ── SHEET 1 — Data ────────────────────────────────────────────
                var ws = pkg.Workbook.Worksheets.Add("Report Data");

                // Row 1 — Company name (big)
                ws.Row(1).Height = 30;
                ws.Cells["A1"].Value = "LIBRARY MANAGEMENT SYSTEM";
                ws.Cells["A1"].Style.Font.Size = 18;
                ws.Cells["A1"].Style.Font.Bold = true;
                ws.Cells["A1"].Style.Font.Color.SetColor(Color.FromArgb(26, 39, 68));
                ws.Cells[1, 1, 1, _currentData.Columns.Count].Merge = true;

                // Row 2 — Report name
                ws.Row(2).Height = 18;
                ws.Cells["A2"].Value = _currentReportName;
                ws.Cells["A2"].Style.Font.Size = 12;
                ws.Cells["A2"].Style.Font.Color.SetColor(Color.FromArgb(74, 74, 90));
                ws.Cells[2, 1, 2, _currentData.Columns.Count].Merge = true;

                // Row 3 — Date range & generated by
                ws.Row(3).Height = 16;
                ws.Cells["A3"].Value = $"Date Range: {dtpFrom.Value:MMM dd, yyyy} to {dtpTo.Value:MMM dd, yyyy}     |     Generated: {DateTime.Now:MMM dd, yyyy hh:mm tt}     |     By: {Session.CurrentUser?.FullName} ({Session.CurrentUser?.RoleName})";
                ws.Cells["A3"].Style.Font.Size  = 9;
                ws.Cells["A3"].Style.Font.Color.SetColor(Color.FromArgb(122, 122, 138));
                ws.Cells[3, 1, 3, _currentData.Columns.Count].Merge = true;

                // Row 4 — blank separator
                ws.Row(4).Height = 8;

                // Row 5 — Column headers
                int headerRow = 5;
                ws.Row(headerRow).Height = 20;
                for (int c = 0; c < _currentData.Columns.Count; c++)
                {
                    var cell = ws.Cells[headerRow, c + 1];
                    cell.Value = _currentData.Columns[c].ColumnName;
                    cell.Style.Font.Bold  = true;
                    cell.Style.Font.Color.SetColor(Color.White);
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(26, 39, 68));
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                    cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Bottom.Color.SetColor(Color.FromArgb(201, 168, 76));
                }

                // Rows 6+ — Data
                for (int r = 0; r < _currentData.Rows.Count; r++)
                {
                    int excelRow = headerRow + 1 + r;
                    ws.Row(excelRow).Height = 16;
                    for (int c = 0; c < _currentData.Columns.Count; c++)
                    {
                        var cell = ws.Cells[excelRow, c + 1];
                        cell.Value = _currentData.Rows[r][c];
                        // Alternate row shading
                        if (r % 2 == 1)
                        {
                            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(248, 245, 238));
                        }
                        cell.Style.Border.Bottom.Style = ExcelBorderStyle.Hair;
                        cell.Style.Border.Bottom.Color.SetColor(Color.FromArgb(210, 210, 220));
                    }
                }

                // Auto-fit columns
                ws.Cells[ws.Dimension.Address].AutoFitColumns();

                // ── Signature rows ────────────────────────────────────────────
                int lastDataRow = headerRow + _currentData.Rows.Count + 1;
                int sigRow      = lastDataRow + 3;

                ws.Cells[sigRow, 1].Value     = "Prepared by:";
                ws.Cells[sigRow, 1].Style.Font.Bold = true;
                ws.Cells[sigRow + 1, 1].Value = "___________________________";
                ws.Cells[sigRow + 2, 1].Value = txtSignedBy.Text;
                ws.Cells[sigRow + 2, 1].Style.Font.Bold = true;
                ws.Cells[sigRow + 3, 1].Value = txtDesignation.Text;
                ws.Cells[sigRow + 3, 1].Style.Font.Color.SetColor(Color.FromArgb(122, 122, 138));

                ws.Cells[sigRow, 4].Value     = "Noted by:";
                ws.Cells[sigRow, 4].Style.Font.Bold = true;
                ws.Cells[sigRow + 1, 4].Value = "___________________________";
                ws.Cells[sigRow + 2, 4].Value = "Librarian-in-Charge";
                ws.Cells[sigRow + 2, 4].Style.Font.Bold = true;

                // ── SHEET 2 — Chart ───────────────────────────────────────────
                var wsChart = pkg.Workbook.Worksheets.Add("Chart");
                wsChart.Cells["A1"].Value = "Category";
                wsChart.Cells["B1"].Value = "Value";
                wsChart.Cells["A1"].Style.Font.Bold = true;
                wsChart.Cells["B1"].Style.Font.Bold = true;

                // Pull chart data based on report type
                int chartRows = BuildChartData(wsChart, _currentData, _currentReportName);

                // Create chart — EPPlus 6 compatible
                if (_currentReportName == "Member Activity Report")
                {
                    var pieChart = wsChart.Drawings.AddChart("ActivityChart",
                        OfficeOpenXml.Drawing.Chart.eChartType.Pie) as OfficeOpenXml.Drawing.Chart.ExcelPieChart;
                    if (pieChart != null)
                    {
                        pieChart.Title.Text = "Loan Distribution by Member";
                        pieChart.Series.Add(wsChart.Cells[2, 2, chartRows + 1, 2],
                                            wsChart.Cells[2, 1, chartRows + 1, 1]);
                        pieChart.SetPosition(2, 0, 3, 0);
                        pieChart.SetSize(700, 400);
                    }
                }
                else
                {
                    var barChart = wsChart.Drawings.AddChart("ReportChart",
                        OfficeOpenXml.Drawing.Chart.eChartType.ColumnClustered) as OfficeOpenXml.Drawing.Chart.ExcelBarChart;
                    if (barChart != null)
                    {
                        barChart.Title.Text = _currentReportName;
                        barChart.Series.Add(wsChart.Cells[2, 2, chartRows + 1, 2],
                                            wsChart.Cells[2, 1, chartRows + 1, 1]);
                        barChart.SetPosition(2, 0, 3, 0);
                        barChart.SetSize(700, 400);
                    }
                }

                // Style the chart sheet header
                wsChart.Cells["A1"].Value = _currentReportName + " — Chart";
                wsChart.Cells["A1"].Style.Font.Size = 14;
                wsChart.Cells["A1"].Style.Font.Bold = true;
                wsChart.Cells["A1"].Style.Font.Color.SetColor(Color.FromArgb(26, 39, 68));

                // ── Save ──────────────────────────────────────────────────────
                pkg.SaveAs(new FileInfo(dlg.FileName));

                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text      = $"✓  Exported to: {dlg.FileName}";

                // Ask to open the file
                var open = MessageBox.Show(
                    "Report exported successfully!\n\nWould you like to open it now?",
                    "Export Complete", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (open == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"⚠  Export failed: {ex.Message}";
            }
            finally
            {
                btnExport.Enabled = true;
                btnExport.Text    = "📄  Export to Excel";
            }
        }

        /// <summary>
        /// Populates Sheet 2 with the category/value pairs for the chart.
        /// Returns the number of data rows written.
        /// </summary>
        private int BuildChartData(OfficeOpenXml.ExcelWorksheet ws, DataTable dt, string reportType)
        {
            ws.Cells["A1"].Value = "Label";
            ws.Cells["B1"].Value = "Value";

            int row = 2;
            switch (reportType)
            {
                case "Borrowing Report":
                    // Count borrows per status
                    var statusCount = new System.Collections.Generic.Dictionary<string, int>();
                    foreach (DataRow dr in dt.Rows)
                    {
                        string status = dr["Status"]?.ToString() ?? "Unknown";
                        if (!statusCount.ContainsKey(status)) statusCount[status] = 0;
                        statusCount[status]++;
                    }
                    foreach (var kvp in statusCount)
                    {
                        ws.Cells[row, 1].Value = kvp.Key;
                        ws.Cells[row, 2].Value = kvp.Value;
                        row++;
                    }
                    break;

                case "Overdue & Fines Report":
                    // Fine amount per member (top 10)
                    int max = Math.Min(dt.Rows.Count, 10);
                    for (int i = 0; i < max; i++)
                    {
                        ws.Cells[row, 1].Value = dt.Rows[i]["Member Name"]?.ToString();
                        ws.Cells[row, 2].Value = Convert.ToDouble(dt.Rows[i]["Fine Amount (P)"]);
                        row++;
                    }
                    break;

                default: // Member Activity Report
                    // Total borrowed per member (top 10)
                    int maxM = Math.Min(dt.Rows.Count, 10);
                    for (int i = 0; i < maxM; i++)
                    {
                        ws.Cells[row, 1].Value = dt.Rows[i]["Member Name"]?.ToString();
                        ws.Cells[row, 2].Value = Convert.ToInt32(dt.Rows[i]["Total Borrowed"]);
                        row++;
                    }
                    break;
            }
            return row - 2; // number of data rows
        }
    }
}
