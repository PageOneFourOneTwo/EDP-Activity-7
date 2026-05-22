using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class BorrowBookForm : Form
    {
        private readonly TransactionRepository _repo = new();

        // Selected values
        private int    _selectedMemberId = -1;
        private int    _selectedCopyId   = -1;
        private string _selectedMemberName = "";
        private string _selectedBookTitle  = "";

        // Controls
        private DateTimePicker dtpLoanDate, dtpDueDate;
        private TextBox        txtMemberSearch, txtBookSearch, txtNotes;
        private Button         btnMemberSearch, btnBookSearch, btnIssue, btnClear;
        private DataGridView   dgvMembers, dgvBooks;
        private Label          lblSelectedMember, lblSelectedBook, lblStatus;

        public BorrowBookForm()
        {
            InitializeComponent();
            LoadMembers();
            LoadAvailableBooks();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — Borrow a Book";
            Size            = new Size(900, 680);
            MinimumSize     = new Size(900, 680);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            Font            = Theme.FontBody;

            // ── Header ────────────────────────────────────────────────────────
            var hdr = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "📖  Borrow a Book", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 20, Top = 12, Width = 400, Height = 30 });
            hdr.Controls.Add(new Label { Text = "Issue a book copy to a library member", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 20, Top = 42, Width = 500, Height = 16 });

            // ── Dates row ─────────────────────────────────────────────────────
            var pnlDates = new Panel { Left = 20, Top = 72, Width = 850, Height = 60, BackColor = Theme.White };
            pnlDates.Paint += PaintCard;

            pnlDates.Controls.Add(new Label { Text = "LOAN DATE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = 8, Width = 120, Height = 16 });
            dtpLoanDate = new DateTimePicker { Left = 16, Top = 26, Width = 180, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            dtpLoanDate.ValueChanged += (s, e) => dtpDueDate.Value = dtpLoanDate.Value.AddDays(14);

            pnlDates.Controls.Add(new Label { Text = "DUE DATE (default: +14 days)", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 216, Top = 8, Width = 220, Height = 16 });
            dtpDueDate = new DateTimePicker { Left = 216, Top = 26, Width = 180, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(14) };

            pnlDates.Controls.AddRange(new Control[] { dtpLoanDate, dtpDueDate });

            // ── Member section ────────────────────────────────────────────────
            var lblMemberSec = MakeSectionBar("SELECT MEMBER", 144);

            txtMemberSearch = new TextBox { PlaceholderText = "Search by name or email...", Left = 20, Top = 170, Width = 320, Height = Theme.InputH };
            Theme.StyleInput(txtMemberSearch);
            txtMemberSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadMembers(txtMemberSearch.Text); };

            btnMemberSearch = new Button { Text = "Search", Left = 348, Top = 170, Width = 90 };
            Theme.StyleButtonPrimary(btnMemberSearch);
            btnMemberSearch.Click += (s, e) => LoadMembers(txtMemberSearch.Text);

            dgvMembers = MakeGrid(20, 210, 850, 130);
            dgvMembers.SelectionChanged += DgvMembers_SelectionChanged;

            lblSelectedMember = new Label { Text = "No member selected", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 20, Top = 348, Width = 850, Height = 20 };

            // ── Book section ──────────────────────────────────────────────────
            var lblBookSec = MakeSectionBar("SELECT AVAILABLE BOOK", 376);

            txtBookSearch = new TextBox { PlaceholderText = "Search by title, author or genre...", Left = 20, Top = 402, Width = 320, Height = Theme.InputH };
            Theme.StyleInput(txtBookSearch);
            txtBookSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadAvailableBooks(txtBookSearch.Text); };

            btnBookSearch = new Button { Text = "Search", Left = 348, Top = 402, Width = 90 };
            Theme.StyleButtonPrimary(btnBookSearch);
            btnBookSearch.Click += (s, e) => LoadAvailableBooks(txtBookSearch.Text);

            dgvBooks = MakeGrid(20, 442, 850, 110);
            dgvBooks.SelectionChanged += DgvBooks_SelectionChanged;

            lblSelectedBook = new Label { Text = "No book selected", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 20, Top = 560, Width = 850, Height = 20 };

            // ── Notes ─────────────────────────────────────────────────────────
            var lblNotes = Theme.MakeSectionLabel("Notes / Remarks (optional)");
            lblNotes.Left = 20; lblNotes.Top = 586;

            txtNotes = new TextBox { Left = 20, Top = 604, Width = 530, Height = Theme.InputH, PlaceholderText = "Optional remarks..." };
            Theme.StyleInput(txtNotes);

            // ── Status ────────────────────────────────────────────────────────
            lblStatus = new Label { Left = 20, Top = 608, Width = 560, Height = 20, Font = Theme.FontSmall };

            // ── Buttons ───────────────────────────────────────────────────────
            btnClear = new Button { Text = "Clear", Left = 660, Top = 604, Width = 90 };
            Theme.StyleButtonSecondary(btnClear);
            btnClear.Click += BtnClear_Click;

            btnIssue = new Button { Text = "📖  Issue Book", Left = 758, Top = 604, Width = 112 };
            Theme.StyleButtonGold(btnIssue);
            btnIssue.Click += BtnIssue_Click;

            // ── Assemble ──────────────────────────────────────────────────────
            Controls.AddRange(new Control[]
            {
                hdr, pnlDates,
                lblMemberSec, txtMemberSearch, btnMemberSearch, dgvMembers, lblSelectedMember,
                lblBookSec, txtBookSearch, btnBookSearch, dgvBooks, lblSelectedBook,
                lblNotes, txtNotes, lblStatus, btnClear, btnIssue
            });
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private Panel MakeSectionBar(string title, int top)
        {
            var p = new Panel { Left = 20, Top = top, Width = 850, Height = 24, BackColor = Color.Transparent };
            p.Controls.Add(new Panel { Left = 0, Top = 5, Width = 4, Height = 14, BackColor = Theme.Gold });
            p.Controls.Add(new Label { Text = title, Font = Theme.FontBold, ForeColor = Theme.Navy, Left = 10, Top = 0, Width = 830, Height = 24 });
            Controls.Add(p);
            return p;
        }

        private DataGridView MakeGrid(int left, int top, int width, int height)
        {
            var dgv = new DataGridView
            {
                Left = left, Top = top, Width = width, Height = height,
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
            dgv.EnableHeadersVisualStyles = false;
            return dgv;
        }

        private void PaintCard(object? sender, System.Windows.Forms.PaintEventArgs e)
        {
            var p = (Panel)sender!;
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        }

        // ── Data loading ──────────────────────────────────────────────────────
        private void LoadMembers(string search = "")
        {
            try
            {
                var dt = _repo.GetMembers(search);
                dgvMembers.DataSource = dt;
                if (dgvMembers.Columns.Count > 0)
                {
                    dgvMembers.Columns["member_id"].HeaderText    = "ID";
                    dgvMembers.Columns["member_id"].Width         = 50;
                    dgvMembers.Columns["first_name"].HeaderText   = "First Name";
                    dgvMembers.Columns["last_name"].HeaderText    = "Last Name";
                    dgvMembers.Columns["email"].HeaderText        = "Email";
                    dgvMembers.Columns["membership_date"].HeaderText = "Joined";
                    dgvMembers.Columns["membership_date"].Width   = 90;
                    dgvMembers.Columns["active_loans"].HeaderText = "Active Loans";
                    dgvMembers.Columns["active_loans"].Width      = 90;
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"Error loading members: {ex.Message}";
            }
        }

        private void LoadAvailableBooks(string search = "")
        {
            try
            {
                var dt = _repo.GetAvailableBooks(search);
                dgvBooks.DataSource = dt;
                if (dgvBooks.Columns.Count > 0)
                {
                    dgvBooks.Columns["copy_id"].HeaderText     = "Copy ID";
                    dgvBooks.Columns["copy_id"].Width          = 60;
                    dgvBooks.Columns["title"].HeaderText       = "Title";
                    dgvBooks.Columns["author_name"].HeaderText = "Author";
                    dgvBooks.Columns["genre"].HeaderText       = "Genre";
                    dgvBooks.Columns["genre"].Width            = 90;
                    dgvBooks.Columns["copy_number"].HeaderText = "Copy #";
                    dgvBooks.Columns["copy_number"].Width      = 60;
                    dgvBooks.Columns["status_"].HeaderText     = "Status";
                    dgvBooks.Columns["status_"].Width          = 80;
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"Error loading books: {ex.Message}";
            }
        }

        // ── Selection handlers ────────────────────────────────────────────────
        private void DgvMembers_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvMembers.SelectedRows.Count == 0) return;
            var row = dgvMembers.SelectedRows[0];
            _selectedMemberId   = Convert.ToInt32(row.Cells["member_id"].Value);
            _selectedMemberName = $"{row.Cells["first_name"].Value} {row.Cells["last_name"].Value}";
            lblSelectedMember.ForeColor = Theme.Success;
            lblSelectedMember.Text      = $"✓  Selected Member: {_selectedMemberName} (ID: {_selectedMemberId})";
        }

        private void DgvBooks_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvBooks.SelectedRows.Count == 0) return;
            var row = dgvBooks.SelectedRows[0];
            _selectedCopyId    = Convert.ToInt32(row.Cells["copy_id"].Value);
            _selectedBookTitle = $"{row.Cells["title"].Value} (Copy #{row.Cells["copy_number"].Value})";
            lblSelectedBook.ForeColor = Theme.Success;
            lblSelectedBook.Text      = $"✓  Selected Book: {_selectedBookTitle} (Copy ID: {_selectedCopyId})";
        }

        // ── Issue Book ────────────────────────────────────────────────────────
        private void BtnIssue_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "";

            // Validation
            if (_selectedMemberId == -1)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Please select a member."; return; }
            if (_selectedCopyId == -1)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Please select a book copy."; return; }
            if (dtpDueDate.Value.Date <= dtpLoanDate.Value.Date)
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Due date must be after loan date."; return; }

            var confirm = MessageBox.Show(
                $"Confirm borrowing:\n\n" +
                $"  Member : {_selectedMemberName}\n" +
                $"  Book   : {_selectedBookTitle}\n" +
                $"  Loan   : {dtpLoanDate.Value:MMM dd, yyyy}\n" +
                $"  Due    : {dtpDueDate.Value:MMM dd, yyyy}",
                "Confirm Borrow", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                int loanId = _repo.BorrowBook(
                    _selectedMemberId, _selectedCopyId,
                    dtpLoanDate.Value, dtpDueDate.Value);

                if (loanId < 0)
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Failed to issue book. Please try again."; return; }

                MessageBox.Show(
                    $"✓  Book issued successfully!\n\n" +
                    $"  Loan ID : {loanId}\n" +
                    $"  Member  : {_selectedMemberName}\n" +
                    $"  Book    : {_selectedBookTitle}\n" +
                    $"  Due     : {dtpDueDate.Value:MMM dd, yyyy}",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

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
            _selectedMemberId   = -1;
            _selectedCopyId     = -1;
            _selectedMemberName = "";
            _selectedBookTitle  = "";
            txtMemberSearch.Text      = "";
            txtBookSearch.Text        = "";
            txtNotes.Text             = "";
            dtpLoanDate.Value         = DateTime.Today;
            dtpDueDate.Value          = DateTime.Today.AddDays(14);
            lblSelectedMember.ForeColor = Theme.TextLight;
            lblSelectedMember.Text    = "No member selected";
            lblSelectedBook.ForeColor = Theme.TextLight;
            lblSelectedBook.Text      = "No book selected";
            lblStatus.Text            = "";
            LoadMembers();
            LoadAvailableBooks();
        }
    }
}
