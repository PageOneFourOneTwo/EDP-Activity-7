using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class DashboardForm : Form
    {
        private Panel  pnlSidebar, pnlContent;
        private Label  lblPageTitle, lblUserInfo;
        private Button? activeNavBtn;

        public DashboardForm()
        {
            InitializeComponent();
            LoadDashboard();
        }

        private void InitializeComponent()
        {
            Text            = $"LibraryMS — Dashboard  ({Session.CurrentUser?.RoleName})";
            Size            = new Size(1120, 700);
            MinimumSize     = new Size(1120, 700);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            Font            = Theme.FontBody;

            // ── Top bar ───────────────────────────────────────────────────────
            var topBar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Theme.Navy };
            topBar.Controls.Add(new Label { Text = "📚  LibraryMS", Font = new Font("Georgia", 14f), ForeColor = Color.White, Left = 18, Top = 12, Width = 200, Height = 28 });
            lblUserInfo = new Label { Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 230, Top = 18, Width = 700, Height = 18 };
            lblUserInfo.Text = $"👤  {Session.CurrentUser?.FullName}  ·  {Session.CurrentUser?.RoleName}  ·  {DateTime.Now:dddd, MMMM d, yyyy}";
            topBar.Controls.Add(lblUserInfo);

            var btnLogout = new Button { Text = "Log Out", Left = 1020, Top = 11, Width = 80, Height = 30 };
            btnLogout.FlatStyle = FlatStyle.Flat; btnLogout.FlatAppearance.BorderColor = Color.FromArgb(90, 120, 160);
            btnLogout.FlatAppearance.BorderSize = 1; btnLogout.BackColor = Color.Transparent;
            btnLogout.ForeColor = Color.White; btnLogout.Font = Theme.FontSmall; btnLogout.Cursor = Cursors.Hand;
            btnLogout.Click += (s, e) => { Session.CurrentUser = null; new LoginForm().Show(); Close(); };
            topBar.Controls.Add(btnLogout);

            // ── Sidebar ───────────────────────────────────────────────────────
            pnlSidebar = new Panel { Left = 0, Top = 52, Width = 210, Height = ClientSize.Height - 52, BackColor = Color.FromArgb(20, 30, 55) };

            (string Label, string Tag, bool AdminOnly)[] navItems =
            {
                ("🏠  Dashboard",        "dashboard",    false),
                ("📚  Books",            "books",        false),
                ("👥  Members",          "members",      false),
                ("📖  Borrow Book",      "borrow",       false),
                ("↩️  Return Book",      "return",       false),
                ("👤  Register Member",  "register",     false),
                ("⚠️  Overdue / Fines",  "overdue",      false),
                ("👤  User Accounts",    "users",        true ),
                ("📊  Reports",          "reports",      false),
            };

            int ny = 16;
            foreach (var (label, tag, adminOnly) in navItems)
            {
                if (adminOnly && !Session.IsLibrarian) continue; // hide if no permission

                var btn = new Button
                {
                    Text = label, Tag = tag,
                    Left = 6, Top = ny, Width = 196, Height = 42,
                    FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(14, 0, 0, 0), Font = Theme.FontBody,
                    ForeColor = Color.FromArgb(180, 205, 228), BackColor = Color.Transparent, Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 255, 255, 255);
                btn.Click += NavBtn_Click;
                pnlSidebar.Controls.Add(btn);
                if (tag == "dashboard") SetActiveNav(btn);
                ny += 46;
            }

            // Separator + About
            pnlSidebar.Controls.Add(new Panel { Left = 14, Top = ny + 4, Width = 182, Height = 1, BackColor = Color.FromArgb(50, 255, 255, 255) });
            var btnAbout = new Button
            {
                Text = "ℹ  About", Left = 6, Top = ny + 14, Width = 196, Height = 36,
                FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0), Font = Theme.FontSmall,
                ForeColor = Color.FromArgb(120, 160, 190), BackColor = Color.Transparent, Cursor = Cursors.Hand
            };
            btnAbout.FlatAppearance.BorderSize = 0;
            btnAbout.FlatAppearance.MouseOverBackColor = Color.FromArgb(20, 255, 255, 255);
            btnAbout.Click += (s, e) => new AboutForm().ShowDialog();
            pnlSidebar.Controls.Add(btnAbout);

            // ── Content ───────────────────────────────────────────────────────
            pnlContent = new Panel
            {
                Left = 210, Top = 52,
                Width = ClientSize.Width - 210, Height = ClientSize.Height - 52,
                BackColor = Theme.Cream, AutoScroll = true, Padding = new Padding(24)
            };

            lblPageTitle = new Label { Text = "Dashboard", Font = new Font("Georgia", 18f), ForeColor = Theme.Navy, Left = 24, Top = 16, Width = 600, Height = 36 };
            pnlContent.Controls.Add(lblPageTitle);

            Controls.Add(topBar);
            Controls.Add(pnlSidebar);
            Controls.Add(pnlContent);

            Resize += (s, e) =>
            {
                pnlSidebar.Height = ClientSize.Height - 52;
                pnlContent.Width  = ClientSize.Width  - 210;
                pnlContent.Height = ClientSize.Height - 52;
            };
        }

        // ── Navigation ────────────────────────────────────────────────────────
        private void NavBtn_Click(object? sender, EventArgs e)
        {
            var btn = (Button)sender!;
            SetActiveNav(btn);
            string tag = btn.Tag?.ToString() ?? "";
            ClearContent();

            switch (tag)
            {
                case "dashboard":
                    lblPageTitle.Text = "Dashboard";
                    LoadDashboard();
                    break;
                case "borrow":
                    new BorrowBookForm().Show();
                    break;
                case "return":
                    new ReturnBookForm().Show();
                    break;
                case "register":
                    new MemberRegistrationForm().Show();
                    break;
                case "users":
                    new UserManagementForm().Show();
                    break;
                case "reports":
                    new ReportGeneratorForm().Show();
                    break;
                case "books":
                    lblPageTitle.Text = "Book Catalog";
                    LoadBooksContent();
                    break;
                case "members":
                    lblPageTitle.Text = "Members";
                    LoadMembersContent();
                    break;
                case "transactions":
                    lblPageTitle.Text = "Transactions";
                    LoadTransactionContent();
                    break;
                default:
                    lblPageTitle.Text = btn.Text.TrimStart("🏠📚👥↔⚠👤📊⚙ℹ️ ".ToCharArray());
                    pnlContent.Controls.Add(new Label { Text = $"[ {lblPageTitle.Text.Trim()} — connect to your data layer ]", Font = Theme.FontBody, ForeColor = Theme.TextLight, Left = 24, Top = 70, Width = 600, Height = 28 });
                    break;
            }
        }

        private void SetActiveNav(Button btn)
        {
            if (activeNavBtn != null) { activeNavBtn.BackColor = Color.Transparent; activeNavBtn.ForeColor = Color.FromArgb(180, 205, 228); }
            btn.BackColor = Color.FromArgb(45, 201, 168, 76); btn.ForeColor = Theme.GoldLight;
            activeNavBtn  = btn;
        }

        private void ClearContent()
        {
            var keep = new System.Collections.Generic.List<Control> { lblPageTitle };
            var toRemove = new System.Collections.Generic.List<Control>();
            foreach (Control c in pnlContent.Controls) if (!keep.Contains(c)) toRemove.Add(c);
            foreach (var c in toRemove) pnlContent.Controls.Remove(c);
        }

        // ── DASHBOARD panel ───────────────────────────────────────────────────
        private void LoadDashboard()
        {
            int y = 62;

            // KPI row
            (string Val, string Lbl, Color Bg)[] kpis =
            {
                ("4,812", "Total Books",     Color.FromArgb(224, 232, 255)),
                ("638",   "Active Members",  Color.FromArgb(255, 240, 210)),
                ("143",   "Borrowed Today",  Color.FromArgb(210, 237, 218)),
                ("27",    "Overdue Returns", Color.FromArgb(253, 232, 232))
            };
            int kx = 24;
            foreach (var (val, lbl, bg) in kpis) { pnlContent.Controls.Add(MakeKpiCard(val, lbl, bg, kx, y)); kx += 200; }
            y += 118;

            // Quick-access links
            pnlContent.Controls.Add(MakeSectionBar("Quick Actions", y)); y += 38;

            (string Text, string Tag)[] actions =
            {
                ("📚 Books",       "books"),
                ("👥 Members",     "members"),
                ("👤 User Accts",  "users"),
                ("📊 Reports",     "reports")
            };
            int ax = 24;
            foreach (var (text, tag) in actions)
            {
                var ab = new Button { Text = text, Left = ax, Top = y, Width = 140, Tag = tag }; Theme.StyleButtonSecondary(ab); ab.Click += NavBtn_Click;
                pnlContent.Controls.Add(ab); ax += 152;
            }
            y += 52;

            // Recent loans table
            pnlContent.Controls.Add(MakeSectionBar("Recent Loans (from database)", y)); y += 38;
            pnlContent.Controls.Add(MakeLoansListView(y)); y += 220;

            // Activity
            pnlContent.Controls.Add(MakeSectionBar("Activity Log", y)); y += 38;
            string[] acts = { "09:12  —  Book 'Harry Potter' borrowed by Juan Dela Cruz", "08:55  —  Member account MEM-0214 activated", "08:30  —  Overdue fine issued — copy #3 of 'Pride and Prejudice'", "08:10  —  Password reset completed for LIB-0002" };
            foreach (var a in acts) { pnlContent.Controls.Add(new Panel { Left = 24, Top = y + 7, Width = 8, Height = 8, BackColor = Theme.Gold }); pnlContent.Controls.Add(new Label { Text = a, Font = Theme.FontBody, ForeColor = Theme.TextMid, Left = 40, Top = y, Width = 800, Height = 22 }); y += 26; }
        }

        private Panel MakeKpiCard(string val, string lbl, Color bg, int left, int top)
        {
            var p = new Panel { Left = left, Top = top, Width = 188, Height = 96, BackColor = Theme.White };
            p.Paint += (s, e) => { using var pen = new Pen(Theme.Border); e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };
            p.Controls.Add(new Panel { Left = 14, Top = 14, Width = 32, Height = 32, BackColor = bg });
            p.Controls.Add(new Label { Text = val, Font = new Font("Segoe UI", 21f), ForeColor = Theme.Navy, Left = 14, Top = 52, Width = 160, Height = 30 });
            p.Controls.Add(new Label { Text = lbl, Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 14, Top = 78, Width = 160, Height = 16 });
            return p;
        }

        private Panel MakeSectionBar(string title, int top)
        {
            var p = new Panel { Left = 24, Top = top, Width = 820, Height = 28, BackColor = Color.Transparent };
            p.Controls.Add(new Panel { Left = 0, Top = 6, Width = 4, Height = 18, BackColor = Theme.Gold });
            p.Controls.Add(new Label { Text = title, Font = Theme.FontBold, ForeColor = Theme.Navy, Left = 12, Top = 0, Width = 800, Height = 28 });
            return p;
        }

        private ListView MakeLoansListView(int top)
        {
            var lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Left = 24, Top = top, Width = 820, Height = 200, Font = Theme.FontBody, BackColor = Theme.White, BorderStyle = BorderStyle.FixedSingle };
            lv.Columns.Add("Loan ID", 70); lv.Columns.Add("Member", 160); lv.Columns.Add("Book Title", 220); lv.Columns.Add("Author", 140); lv.Columns.Add("Loan Date", 100); lv.Columns.Add("Return Date", 110);

            try
            {
                using var conn = LibraryMS.Database.DatabaseConnection.Instance.GetConnection();
                using var cmd  = conn.CreateCommand();
                cmd.CommandText = "SELECT loan_id,CONCAT(first_name,' ',last_name),book_title,author_name,loan_date,return_date FROM view_borrowed_books ORDER BY loan_id DESC LIMIT 20";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    var item = new ListViewItem(rdr[0].ToString());
                    for (int i = 1; i < 6; i++) item.SubItems.Add(rdr[i]?.ToString() ?? "");
                    lv.Items.Add(item);
                }
            }
            catch { lv.Items.Add(new ListViewItem(new[] { "—", "DB not connected", "", "", "", "" })); }

            return lv;
        }

        // ── Books content ─────────────────────────────────────────────────────
        private void LoadBooksContent()
        {
            int y = 62;
            var txtS = new TextBox { PlaceholderText = "Search title, author, genre…", Left = 24, Top = y, Width = 320 }; Theme.StyleInput(txtS);
            var btnS = new Button { Text = "Search", Left = 350, Top = y, Width = 90 }; Theme.StyleButtonPrimary(btnS);
            var btnAdd = new Button { Text = "+ Add Book", Left = 680, Top = y, Width = 120 }; Theme.StyleButtonGold(btnAdd); btnAdd.Enabled = Session.IsLibrarian;
            pnlContent.Controls.AddRange(new Control[] { txtS, btnS, btnAdd });
            y += 50;

            var lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Left = 24, Top = y, Width = 820, Height = 380, Font = Theme.FontBody, BackColor = Theme.White };
            lv.Columns.Add("Book ID", 70); lv.Columns.Add("Title", 250); lv.Columns.Add("Author", 170); lv.Columns.Add("Genre", 110); lv.Columns.Add("Copies", 60); lv.Columns.Add("Available", 80);

            void LoadBooks(string q = "")
            {
                lv.Items.Clear();
                try
                {
                    using var conn = DatabaseConnection.Instance.GetConnection();
                    using var cmd  = conn.CreateCommand();
                    cmd.CommandText = "SELECT b.book_id,b.title,a.author_name,b.genre,COUNT(bc.copy_id),(SELECT COUNT(*) FROM book_copies bc2 WHERE bc2.book_id=b.book_id AND bc2.status_='Available') FROM books b JOIN authors a ON b.author_id=a.author_id LEFT JOIN book_copies bc ON bc.book_id=b.book_id WHERE (@q='' OR b.title LIKE @like OR a.author_name LIKE @like OR b.genre LIKE @like) GROUP BY b.book_id ORDER BY b.book_id";
                    cmd.Parameters.AddWithValue("@q",    q);
                    cmd.Parameters.AddWithValue("@like", $"%{q}%");
                    using var rdr = cmd.ExecuteReader();
                    while (rdr.Read()) { var it = new ListViewItem(rdr[0].ToString()); for (int i = 1; i < 6; i++) it.SubItems.Add(rdr[i]?.ToString() ?? "0"); lv.Items.Add(it); }
                }
                catch { lv.Items.Add(new ListViewItem(new[] { "—", "DB not connected", "", "", "", "" })); }
            }
            LoadBooks();
            btnS.Click += (s, e) => LoadBooks(txtS.Text);
            pnlContent.Controls.Add(lv);
        }

        // ── Members content ───────────────────────────────────────────────────
        private void LoadMembersContent()
        {
            int y = 62;
            var txtS = new TextBox { PlaceholderText = "Search by name or email…", Left = 24, Top = y, Width = 300 }; Theme.StyleInput(txtS);
            var btnS = new Button { Text = "Search", Left = 330, Top = y, Width = 90 }; Theme.StyleButtonPrimary(btnS);
            var btnAdd = new Button { Text = "+ Add Member", Left = 680, Top = y, Width = 140 }; Theme.StyleButtonGold(btnAdd); btnAdd.Enabled = Session.IsLibrarian;
            pnlContent.Controls.AddRange(new Control[] { txtS, btnS, btnAdd });
            y += 50;

            var lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Left = 24, Top = y, Width = 820, Height = 400, Font = Theme.FontBody, BackColor = Theme.White };
            lv.Columns.Add("ID", 70); lv.Columns.Add("First Name", 130); lv.Columns.Add("Last Name", 130); lv.Columns.Add("Email", 200); lv.Columns.Add("Joined", 110); lv.Columns.Add("Total Loans", 90);

            void Load(string q = "")
            {
                lv.Items.Clear();
                try
                {
                    using var conn = DatabaseConnection.Instance.GetConnection();
                    using var cmd  = conn.CreateCommand();
                    cmd.CommandText = "SELECT m.member_id,m.first_name,m.last_name,m.email,m.membership_date,COUNT(l.loan_id) FROM members m LEFT JOIN loans l ON m.member_id=l.member_id WHERE (@q='' OR m.first_name LIKE @like OR m.last_name LIKE @like OR m.email LIKE @like) GROUP BY m.member_id ORDER BY m.member_id";
                    cmd.Parameters.AddWithValue("@q", q); cmd.Parameters.AddWithValue("@like", $"%{q}%");
                    using var rdr = cmd.ExecuteReader();
                    while (rdr.Read()) { var it = new ListViewItem(rdr[0].ToString()); for (int i = 1; i < 6; i++) it.SubItems.Add(rdr[i]?.ToString() ?? ""); lv.Items.Add(it); }
                }
                catch { lv.Items.Add(new ListViewItem(new[] { "—", "DB not connected", "", "", "", "" })); }
            }
            Load();
            btnS.Click += (s, e) => Load(txtS.Text);
            pnlContent.Controls.Add(lv);
        }

        // ── Transactions content ──────────────────────────────────────────────
        private void LoadTransactionContent()
        {
            int y = 62;
            var lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Left = 24, Top = y, Width = 820, Height = 450, Font = Theme.FontBody, BackColor = Theme.White };
            lv.Columns.Add("Loan ID", 80); lv.Columns.Add("Member", 180); lv.Columns.Add("Book Title", 240); lv.Columns.Add("Author", 150); lv.Columns.Add("Loan Date", 100); lv.Columns.Add("Return Date", 110);
            try
            {
                using var conn = DatabaseConnection.Instance.GetConnection();
                using var cmd  = conn.CreateCommand();
                cmd.CommandText = "SELECT loan_id,CONCAT(first_name,' ',last_name),book_title,author_name,loan_date,IFNULL(return_date,'Pending') FROM view_borrowed_books ORDER BY loan_id DESC";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) { var it = new ListViewItem(rdr[0].ToString()); for (int i = 1; i < 6; i++) it.SubItems.Add(rdr[i]?.ToString() ?? ""); lv.Items.Add(it); }
            }
            catch { lv.Items.Add(new ListViewItem(new[] { "—", "DB error", "", "", "", "" })); }
            pnlContent.Controls.Add(lv);
        }
    }
}
