using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class ReturnBookForm : Form
    {
        private readonly TransactionRepository _repo = new();
        private const    decimal FinePerDay          = 5.00m;

        // Selected loan
        private int     _selectedLoanId   = -1;
        private int     _selectedMemberId = -1;
        private string  _selectedMember   = "";
        private string  _selectedBook     = "";
        private DateTime _dueDate         = DateTime.Today;

        // Controls
        private TextBox        txtSearch;
        private Button         btnSearch, btnReturn, btnClear;
        private DataGridView   dgvLoans;
        private DateTimePicker dtpReturnDate;
        private Label          lblSelectedLoan, lblDaysOverdue, lblFinePerDay,
                               lblTotalFine, lblStatus;
        private Panel          pnlFineWarning, pnlDetails;

        public ReturnBookForm()
        {
            InitializeComponent();
            LoadActiveLoans();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — Return a Book";
            Size            = new Size(900, 640);
            MinimumSize     = new Size(900, 640);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            Font            = Theme.FontBody;

            // ── Header ────────────────────────────────────────────────────────
            var hdr = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "↩️  Return a Book", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 20, Top = 12, Width = 400, Height = 30 });
            hdr.Controls.Add(new Label { Text = "Process book returns and calculate overdue fines", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 20, Top = 42, Width = 500, Height = 16 });

            // ── Search ────────────────────────────────────────────────────────
            var lblSec1 = MakeSectionBar("ACTIVE LOANS", 72);
            txtSearch = new TextBox { PlaceholderText = "Search by member name or book title...", Left = 20, Top = 100, Width = 360, Height = Theme.InputH };
            Theme.StyleInput(txtSearch);
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadActiveLoans(txtSearch.Text); };

            btnSearch = new Button { Text = "Search", Left = 388, Top = 100, Width = 90 };
            Theme.StyleButtonPrimary(btnSearch);
            btnSearch.Click += (s, e) => LoadActiveLoans(txtSearch.Text);

            // ── Active loans grid ─────────────────────────────────────────────
            dgvLoans = new DataGridView
            {
                Left = 20, Top = 140, Width = 850, Height = 200,
                ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.White, BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false, Font = Theme.FontSmall,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Theme.Navy, ForeColor = Color.White,
                    Font = Theme.FontLabel, Alignment = DataGridViewContentAlignment.MiddleLeft
                }
            };
            dgvLoans.EnableHeadersVisualStyles = false;
            dgvLoans.SelectionChanged          += DgvLoans_SelectionChanged;

            lblSelectedLoan = new Label { Text = "No loan selected — click a row above", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 20, Top = 348, Width = 850, Height = 20 };

            // ── Return details panel ──────────────────────────────────────────
            var lblSec2 = MakeSectionBar("RETURN DETAILS", 376);

            pnlDetails = new Panel { Left = 20, Top = 402, Width = 850, Height = 80, BackColor = Theme.White };
            pnlDetails.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlDetails.Width - 1, pnlDetails.Height - 1); };

            pnlDetails.Controls.Add(new Label { Text = "RETURN DATE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = 8, Width = 150, Height = 16 });
            dtpReturnDate = new DateTimePicker { Left = 16, Top = 26, Width = 170, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            dtpReturnDate.ValueChanged += RecalculateFine;

            pnlDetails.Controls.Add(new Label { Text = "DAYS OVERDUE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 210, Top = 8, Width = 130, Height = 16 });
            lblDaysOverdue = new Label { Text = "—", Font = Theme.FontBold, ForeColor = Theme.TextDark, Left = 210, Top = 26, Width = 130, Height = 28 };

            pnlDetails.Controls.Add(new Label { Text = "FINE PER DAY", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 360, Top = 8, Width = 120, Height = 16 });
            lblFinePerDay = new Label { Text = "₱5.00", Font = Theme.FontBold, ForeColor = Theme.TextDark, Left = 360, Top = 26, Width = 120, Height = 28 };

            pnlDetails.Controls.Add(new Label { Text = "TOTAL FINE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 500, Top = 8, Width = 120, Height = 16 });
            lblTotalFine = new Label { Text = "₱0.00", Font = new Font("Segoe UI", 14f, FontStyle.Bold), ForeColor = Theme.Navy, Left = 500, Top = 22, Width = 180, Height = 34 };

            pnlDetails.Controls.AddRange(new Control[] { dtpReturnDate, lblDaysOverdue, lblFinePerDay, lblTotalFine });

            // ── Fine warning panel ────────────────────────────────────────────
            pnlFineWarning = new Panel { Left = 20, Top = 492, Width = 850, Height = 36, BackColor = Color.FromArgb(255, 243, 205), Visible = false };
            pnlFineWarning.Controls.Add(new Label { Text = "⚠  This book is overdue. A fine will be recorded for this member.", Font = Theme.FontSmall, ForeColor = Color.FromArgb(120, 80, 0), Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) });

            // ── Status ────────────────────────────────────────────────────────
            lblStatus = new Label { Left = 20, Top = 538, Width = 600, Height = 20, Font = Theme.FontSmall };

            // ── Buttons ───────────────────────────────────────────────────────
            btnClear = new Button { Text = "Clear", Left = 660, Top = 534, Width = 90 };
            Theme.StyleButtonSecondary(btnClear);
            btnClear.Click += BtnClear_Click;

            btnReturn = new Button { Text = "↩️  Process Return", Left = 758, Top = 534, Width = 122 };
            Theme.StyleButtonGold(btnReturn);
            btnReturn.Click += BtnReturn_Click;

            // ── Assemble ──────────────────────────────────────────────────────
            Controls.AddRange(new Control[]
            {
                hdr, lblSec1, txtSearch, btnSearch, dgvLoans, lblSelectedLoan,
                lblSec2, pnlDetails, pnlFineWarning,
                lblStatus, btnClear, btnReturn
            });
        }

        private Panel MakeSectionBar(string title, int top)
        {
            var p = new Panel { Left = 20, Top = top, Width = 850, Height = 24, BackColor = Color.Transparent };
            p.Controls.Add(new Panel { Left = 0, Top = 5, Width = 4, Height = 14, BackColor = Theme.Gold });
            p.Controls.Add(new Label { Text = title, Font = Theme.FontBold, ForeColor = Theme.Navy, Left = 10, Top = 0, Width = 830, Height = 24 });
            Controls.Add(p);
            return p;
        }

        // ── Data loading ──────────────────────────────────────────────────────
        private void LoadActiveLoans(string search = "")
        {
            try
            {
                var dt = _repo.GetActiveLoans(search);
                dgvLoans.DataSource = dt;
                if (dgvLoans.Columns.Count > 0)
                {
                    dgvLoans.Columns["loan_id"].HeaderText      = "Loan ID";
                    dgvLoans.Columns["loan_id"].Width           = 65;
                    dgvLoans.Columns["member_name"].HeaderText  = "Member";
                    dgvLoans.Columns["book_title"].HeaderText   = "Book Title";
                    dgvLoans.Columns["author_name"].HeaderText  = "Author";
                    dgvLoans.Columns["loan_date"].HeaderText    = "Loan Date";
                    dgvLoans.Columns["loan_date"].Width         = 90;
                    dgvLoans.Columns["due_date"].HeaderText     = "Due Date";
                    dgvLoans.Columns["due_date"].Width          = 90;
                    dgvLoans.Columns["days_overdue"].HeaderText = "Days Overdue";
                    dgvLoans.Columns["days_overdue"].Width      = 100;
                    dgvLoans.Columns["member_id"].Visible       = false;
                    dgvLoans.Columns["copy_id"].Visible         = false;
                }

                // Highlight overdue rows in light red
                foreach (DataGridViewRow row in dgvLoans.Rows)
                {
                    if (row.Cells["days_overdue"].Value != DBNull.Value)
                    {
                        int days = Convert.ToInt32(row.Cells["days_overdue"].Value);
                        if (days > 0) row.DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 235);
                    }
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"Error: {ex.Message}";
            }
        }

        // ── Selection & fine calculation ──────────────────────────────────────
        private void DgvLoans_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvLoans.SelectedRows.Count == 0) return;
            var row = dgvLoans.SelectedRows[0];

            _selectedLoanId   = Convert.ToInt32(row.Cells["loan_id"].Value);
            _selectedMemberId = Convert.ToInt32(row.Cells["member_id"].Value);
            _selectedMember   = row.Cells["member_name"].Value?.ToString() ?? "";
            _selectedBook     = row.Cells["book_title"].Value?.ToString() ?? "";

            if (row.Cells["due_date"].Value != DBNull.Value)
                _dueDate = Convert.ToDateTime(row.Cells["due_date"].Value);

            lblSelectedLoan.ForeColor = Theme.Success;
            lblSelectedLoan.Text      = $"✓  Selected: Loan #{_selectedLoanId}  |  {_selectedMember}  |  {_selectedBook}";

            RecalculateFine(null, EventArgs.Empty);
        }

        private void RecalculateFine(object? sender, EventArgs e)
        {
            if (_selectedLoanId == -1) return;

            int     days = Math.Max(0, (dtpReturnDate.Value.Date - _dueDate.Date).Days);
            decimal fine = days * FinePerDay;

            lblDaysOverdue.Text      = days > 0 ? $"{days} day(s)" : "On time";
            lblDaysOverdue.ForeColor = days > 0 ? Theme.Danger : Theme.Success;
            lblTotalFine.Text        = $"₱{fine:N2}";
            lblTotalFine.ForeColor   = days > 0 ? Theme.Danger : Theme.Success;
            pnlFineWarning.Visible   = days > 0;
        }

        // ── Process return ────────────────────────────────────────────────────
        private void BtnReturn_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "";

            if (_selectedLoanId == -1)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Please select a loan from the list."; return; }
            if (dtpReturnDate.Value.Date < _dueDate.Date.AddDays(-30))
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Return date seems incorrect."; return; }

            int     days = Math.Max(0, (dtpReturnDate.Value.Date - _dueDate.Date).Days);
            decimal fine = days * FinePerDay;

            string fineMsg = days > 0 ? $"\n  Fine: ₱{fine:N2} ({days} days overdue)" : "\n  No fine — returned on time.";

            var confirm = MessageBox.Show(
                $"Confirm return:\n\n" +
                $"  Loan ID : {_selectedLoanId}\n" +
                $"  Member  : {_selectedMember}\n" +
                $"  Book    : {_selectedBook}\n" +
                $"  Return  : {dtpReturnDate.Value:MMM dd, yyyy}" +
                fineMsg,
                "Confirm Return", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                bool ok = _repo.ReturnBook(
                    _selectedLoanId, _selectedMemberId,
                    dtpReturnDate.Value, days, fine);

                if (!ok)
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Return failed. Please try again."; return; }

                MessageBox.Show(
                    $"✓  Book returned successfully!\n\n" +
                    $"  Member : {_selectedMember}\n" +
                    $"  Book   : {_selectedBook}\n" +
                    (days > 0 ? $"  Fine   : ₱{fine:N2} recorded." : "  No fine issued."),
                    "Return Processed", MessageBoxButtons.OK, MessageBoxIcon.Information);

                BtnClear_Click(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"⚠  {ex.Message}";
            }
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            _selectedLoanId   = -1;
            _selectedMemberId = -1;
            _selectedMember   = "";
            _selectedBook     = "";
            _dueDate          = DateTime.Today;
            txtSearch.Text    = "";
            dtpReturnDate.Value         = DateTime.Today;
            lblSelectedLoan.ForeColor   = Theme.TextLight;
            lblSelectedLoan.Text        = "No loan selected — click a row above";
            lblDaysOverdue.Text         = "—";
            lblTotalFine.Text           = "₱0.00";
            pnlFineWarning.Visible      = false;
            lblStatus.Text              = "";
            LoadActiveLoans();
        }
    }
}
