using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class MemberRegistrationForm : Form
    {
        private readonly TransactionRepository _txRepo   = new();
        private readonly UserRepository        _userRepo = new();

        // Controls — Member info
        private TextBox        txtFirstName, txtLastName, txtEmail;
        private DateTimePicker dtpMembershipDate;

        // Controls — Optional account creation
        private CheckBox       chkCreateAccount;
        private Panel          pnlAccount;
        private TextBox        txtEmpId, txtUsername, txtPassword;
        private ComboBox       cboQuestion;
        private TextBox        txtAnswer;
        private ComboBox       cboRole;

        // Controls — Member list
        private TextBox        txtSearch;
        private Button         btnSearch, btnRegister, btnClearForm;
        private DataGridView   dgvMembers;
        private Label          lblStatus;

        public MemberRegistrationForm()
        {
            InitializeComponent();
            LoadSecurityQuestions();
            LoadRoles();
            LoadMembers();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — Member Registration";
            Size            = new Size(960, 720);
            MinimumSize     = new Size(960, 720);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            Font            = Theme.FontBody;

            // ── Header ────────────────────────────────────────────────────────
            var hdr = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "👥  Member Registration", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 20, Top = 12, Width = 450, Height = 30 });
            hdr.Controls.Add(new Label { Text = "Register a new library member", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 20, Top = 42, Width = 400, Height = 16 });

            // ── Left side — form ──────────────────────────────────────────────
            var pnlForm = new Panel { Left = 20, Top = 72, Width = 440, Height = 570, BackColor = Theme.White };
            pnlForm.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlForm.Width - 1, pnlForm.Height - 1); };

            int fy = 16;
            void AddField(Panel parent, string label, Control ctrl, ref int y, int width = 400)
            {
                parent.Controls.Add(new Label { Text = label, Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = y, Width = width, Height = 16 });
                y += 18;
                ctrl.Left = 16; ctrl.Top = y; ctrl.Width = width;
                Theme.StyleInput(ctrl);
                parent.Controls.Add(ctrl);
                y += 44;
            }

            AddField(pnlForm, "FIRST NAME", txtFirstName = new TextBox { PlaceholderText = "e.g. Juan" }, ref fy);
            AddField(pnlForm, "LAST NAME",  txtLastName  = new TextBox { PlaceholderText = "e.g. Dela Cruz" }, ref fy);
            AddField(pnlForm, "EMAIL ADDRESS", txtEmail  = new TextBox { PlaceholderText = "e.g. juan@email.com" }, ref fy);

            pnlForm.Controls.Add(new Label { Text = "MEMBERSHIP DATE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = fy, Width = 400, Height = 16 }); fy += 18;
            dtpMembershipDate = new DateTimePicker { Left = 16, Top = fy, Width = 200, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlForm.Controls.Add(dtpMembershipDate); fy += 52;

            // Separator
            pnlForm.Controls.Add(new Panel { Left = 16, Top = fy, Width = 408, Height = 1, BackColor = Theme.Border }); fy += 14;

            // Optional account checkbox
            chkCreateAccount = new CheckBox
            {
                Text = "Also create a login account for this member",
                Font = Theme.FontBody, ForeColor = Theme.Navy,
                Left = 16, Top = fy, Width = 408, Height = 24, Cursor = Cursors.Hand
            };
            chkCreateAccount.CheckedChanged += (s, e) => pnlAccount.Visible = chkCreateAccount.Checked;
            pnlForm.Controls.Add(chkCreateAccount); fy += 32;

            // Account creation sub-panel
            pnlAccount = new Panel { Left = 16, Top = fy, Width = 408, Height = 230, Visible = false, BackColor = Color.FromArgb(245, 248, 255) };
            int ay = 8;
            void AddAccField(string label, Control ctrl, int width = 388)
            {
                pnlAccount.Controls.Add(new Label { Text = label, Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 8, Top = ay, Width = width, Height = 16 }); ay += 18;
                ctrl.Left = 8; ctrl.Top = ay; ctrl.Width = width;
                Theme.StyleInput(ctrl);
                pnlAccount.Controls.Add(ctrl); ay += 42;
            }

            AddAccField("EMPLOYEE / MEMBER ID", txtEmpId    = new TextBox { PlaceholderText = "e.g. MEM-0011" });
            AddAccField("USERNAME",              txtUsername = new TextBox { PlaceholderText = "e.g. jdelacruz" });
            AddAccField("PASSWORD (min 8 chars)",txtPassword = new TextBox { PlaceholderText = "••••••••", PasswordChar = '●' });

            pnlAccount.Controls.Add(new Label { Text = "ROLE", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 8, Top = ay, Width = 388, Height = 16 }); ay += 18;
            cboRole = new ComboBox { Left = 8, Top = ay, Width = 180, DropDownStyle = ComboBoxStyle.DropDownList }; Theme.StyleInput(cboRole); pnlAccount.Controls.Add(cboRole); ay += 42;

            pnlForm.Controls.Add(pnlAccount);

            // Security question section below account panel
            int sqy = fy + 246;
            pnlForm.Controls.Add(new Label { Text = "SECURITY QUESTION", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = sqy, Width = 408, Height = 16 }); sqy += 18;
            cboQuestion = new ComboBox { Left = 16, Top = sqy, Width = 408, DropDownStyle = ComboBoxStyle.DropDownList }; Theme.StyleInput(cboQuestion); pnlForm.Controls.Add(cboQuestion); sqy += 42;
            pnlForm.Controls.Add(new Label { Text = "SECURITY ANSWER", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 16, Top = sqy, Width = 408, Height = 16 }); sqy += 18;
            txtAnswer = new TextBox { Left = 16, Top = sqy, Width = 408, PlaceholderText = "Your answer (case-insensitive)" }; Theme.StyleInput(txtAnswer); pnlForm.Controls.Add(txtAnswer);

            // ── Right side — members list ─────────────────────────────────────
            var pnlList = new Panel { Left = 476, Top = 72, Width = 464, Height = 570, BackColor = Theme.White };
            pnlList.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, pnlList.Width - 1, pnlList.Height - 1); };

            pnlList.Controls.Add(new Label { Text = "EXISTING MEMBERS", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 14, Top = 12, Width = 430, Height = 16 });

            txtSearch = new TextBox { PlaceholderText = "Search by name or email...", Left = 14, Top = 32, Width = 280, Height = Theme.InputH };
            Theme.StyleInput(txtSearch);
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadMembers(txtSearch.Text); };

            btnSearch = new Button { Text = "Search", Left = 302, Top = 32, Width = 80 };
            Theme.StyleButtonPrimary(btnSearch);
            btnSearch.Click += (s, e) => LoadMembers(txtSearch.Text);

            dgvMembers = new DataGridView
            {
                Left = 14, Top = 74, Width = 436, Height = 480,
                ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.White, BorderStyle = BorderStyle.None,
                RowHeadersVisible = false, Font = Theme.FontSmall,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Theme.Navy, ForeColor = Color.White,
                    Font = Theme.FontLabel, Alignment = DataGridViewContentAlignment.MiddleLeft
                }
            };
            dgvMembers.EnableHeadersVisualStyles = false;

            pnlList.Controls.AddRange(new Control[] { txtSearch, btnSearch, dgvMembers });

            // ── Bottom bar ────────────────────────────────────────────────────
            lblStatus = new Label { Left = 20, Top = 652, Width = 620, Height = 20, Font = Theme.FontSmall };

            btnClearForm = new Button { Text = "Clear", Left = 660, Top = 648, Width = 90 };
            Theme.StyleButtonSecondary(btnClearForm);
            btnClearForm.Click += BtnClear_Click;

            btnRegister = new Button { Text = "👥  Register Member", Left = 758, Top = 648, Width = 162 };
            Theme.StyleButtonGold(btnRegister);
            btnRegister.Click += BtnRegister_Click;

            Controls.AddRange(new Control[] { hdr, pnlForm, pnlList, lblStatus, btnClearForm, btnRegister });
        }

        // ── Populate dropdowns ────────────────────────────────────────────────
        private void LoadSecurityQuestions()
        {
            try
            {
                var qs = _userRepo.GetSecurityQuestions();
                foreach (var (id, text) in qs)
                    cboQuestion.Items.Add(new ComboItem(id, text));
                if (cboQuestion.Items.Count > 0) cboQuestion.SelectedIndex = 0;
            }
            catch { }
        }

        private void LoadRoles()
        {
            try
            {
                var roles = _userRepo.GetRoles();
                foreach (var (id, name) in roles)
                    cboRole.Items.Add(new ComboItem(id, name));
                // Default to Member role
                foreach (ComboItem item in cboRole.Items)
                    if (item.Name == "Member") { cboRole.SelectedItem = item; break; }
                if (cboRole.SelectedIndex < 0 && cboRole.Items.Count > 0)
                    cboRole.SelectedIndex = 0;
            }
            catch { }
        }

        private void LoadMembers(string search = "")
        {
            try
            {
                var dt = _txRepo.GetAllMembers(search);
                dgvMembers.DataSource = dt;
                if (dgvMembers.Columns.Count > 0)
                {
                    dgvMembers.Columns["member_id"].HeaderText       = "ID";
                    dgvMembers.Columns["member_id"].Width            = 40;
                    dgvMembers.Columns["first_name"].HeaderText      = "First Name";
                    dgvMembers.Columns["last_name"].HeaderText       = "Last Name";
                    dgvMembers.Columns["email"].HeaderText           = "Email";
                    dgvMembers.Columns["membership_date"].HeaderText = "Joined";
                    dgvMembers.Columns["membership_date"].Width      = 80;
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = $"Error: {ex.Message}";
            }
        }

        // ── Register ──────────────────────────────────────────────────────────
        private void BtnRegister_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "";

            string fn    = txtFirstName.Text.Trim();
            string ln    = txtLastName.Text.Trim();
            string email = txtEmail.Text.Trim();

            // Validation
            if (string.IsNullOrEmpty(fn) || string.IsNullOrEmpty(ln))
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  First and last name are required."; return; }
            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  A valid email address is required."; return; }
            if (_txRepo.EmailExists(email))
            { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  This email is already registered."; return; }

            // Account validation
            if (chkCreateAccount.Checked)
            {
                if (string.IsNullOrEmpty(txtEmpId.Text.Trim()))
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Employee / Member ID is required for account creation."; return; }
                if (string.IsNullOrEmpty(txtUsername.Text.Trim()))
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Username is required for account creation."; return; }
                if (txtPassword.Text.Length < 8)
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Password must be at least 8 characters."; return; }
                if (string.IsNullOrEmpty(txtAnswer.Text.Trim()))
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Security answer is required."; return; }
            }

            try
            {
                // Register member
                int newMemberId = _txRepo.RegisterMember(fn, ln, email, dtpMembershipDate.Value);
                if (newMemberId < 0)
                { lblStatus.ForeColor = Theme.Danger; lblStatus.Text = "⚠  Failed to register member."; return; }

                // Create account if checked
                if (chkCreateAccount.Checked)
                {
                    var role = (ComboItem?)cboRole.SelectedItem;
                    var q    = (ComboItem?)cboQuestion.SelectedItem;
                    int roleId = role?.Id ?? 3;
                    int qId    = q?.Id    ?? 1;

                    int userId = _userRepo.CreateUser(
                        txtEmpId.Text.Trim(), txtUsername.Text.Trim(),
                        txtPassword.Text, fn, ln, email,
                        roleId, qId, txtAnswer.Text.Trim());

                    if (userId < 0)
                    {
                        MessageBox.Show(
                            $"Member registered (ID: {newMemberId}) but account creation failed.\n" +
                            "Employee ID or username may already exist.",
                            "Partial Success", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else
                    {
                        MessageBox.Show(
                            $"✓  Member registered and account created!\n\n" +
                            $"  Member ID : {newMemberId}\n" +
                            $"  User ID   : {userId}\n" +
                            $"  Name      : {fn} {ln}\n" +
                            $"  Username  : {txtUsername.Text.Trim()}",
                            "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    MessageBox.Show(
                        $"✓  Member registered successfully!\n\n" +
                        $"  Member ID : {newMemberId}\n" +
                        $"  Name      : {fn} {ln}\n" +
                        $"  Email     : {email}",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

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
            txtFirstName.Text = ""; txtLastName.Text = ""; txtEmail.Text = "";
            dtpMembershipDate.Value    = DateTime.Today;
            chkCreateAccount.Checked  = false;
            txtEmpId.Text    = ""; txtUsername.Text = ""; txtPassword.Text = ""; txtAnswer.Text = "";
            if (cboQuestion.Items.Count > 0) cboQuestion.SelectedIndex = 0;
            txtSearch.Text   = "";
            lblStatus.Text   = "";
            LoadMembers();
        }

        private class ComboItem
        {
            public int    Id   { get; }
            public string Name { get; }
            public ComboItem(int id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }
    }
}
