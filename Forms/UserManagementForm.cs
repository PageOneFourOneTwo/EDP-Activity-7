using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using LibraryMS.Database;
using LibraryMS.Models;

namespace LibraryMS.Forms
{
    /// <summary>
    /// User Management module:
    ///   • Account list with search
    ///   • Add new account
    ///   • Edit / Update account profile
    ///   • Activate / Deactivate account
    /// Only Admin and Librarian roles can open this form.
    /// Only Admin can add/edit/toggle accounts.
    /// </summary>
    public class UserManagementForm : Form
    {
        private TextBox   txtSearch;
        private Button    btnSearch, btnAdd, btnEdit, btnToggle, btnRefresh;
        private ListView  lvUsers;
        private Label     lblStatus;
        private Panel     pnlToolbar;

        private readonly UserRepository _repo = new();
        private List<UserModel> _users = new();

        public UserManagementForm()
        {
            InitializeComponent();
            LoadUsers();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — User Account Management";
            Size            = new Size(960, 620);
            MinimumSize     = new Size(960, 620);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            Font            = Theme.FontBody;

            // ── Header ────────────────────────────────────────────────────────
            var hdr = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "User Account Management", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 20, Top = 14, Width = 500, Height = 30 });
            hdr.Controls.Add(new Label { Text = $"Logged in as: {Session.CurrentUser?.FullName} ({Session.CurrentUser?.RoleName})", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 20, Top = 44, Width = 500, Height = 16 });

            // ── Toolbar ───────────────────────────────────────────────────────
            pnlToolbar = new Panel { Left = 0, Top = 60, Width = ClientSize.Width, Height = 54, BackColor = Theme.White };
            pnlToolbar.Paint += (s, e) => { using var pen = new Pen(Theme.Border); e.Graphics.DrawLine(pen, 0, pnlToolbar.Height - 1, pnlToolbar.Width, pnlToolbar.Height - 1); };

            txtSearch  = new TextBox { PlaceholderText = "Search by name, ID, username or email…", Left = 16, Top = 9, Width = 320, Height = Theme.InputH }; Theme.StyleInput(txtSearch);
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadUsers(txtSearch.Text); };

            btnSearch  = new Button { Text = "Search", Left = 342, Top = 9, Width = 86 };  Theme.StyleButtonPrimary(btnSearch);   btnSearch.Click  += (s, e) => LoadUsers(txtSearch.Text);
            btnRefresh = new Button { Text = "↺ Refresh", Left = 434, Top = 9, Width = 96 }; Theme.StyleButtonSecondary(btnRefresh); btnRefresh.Click += (s, e) => { txtSearch.Text = ""; LoadUsers(); };
            btnAdd     = new Button { Text = "+ Add Account", Left = 580, Top = 9, Width = 130 }; Theme.StyleButtonGold(btnAdd);    btnAdd.Click  += BtnAdd_Click;
            btnEdit    = new Button { Text = "✏ Edit Profile",  Left = 718, Top = 9, Width = 120 }; Theme.StyleButtonSecondary(btnEdit);  btnEdit.Click += BtnEdit_Click;   btnEdit.Enabled = false;
            btnToggle  = new Button { Text = "⏸ Deactivate",   Left = 846, Top = 9, Width = 100 }; Theme.StyleButtonDanger(btnToggle); btnToggle.Click += BtnToggle_Click; btnToggle.Enabled = false;

            // Restrict write actions to Admin only
            if (!Session.IsAdmin) { btnAdd.Enabled = false; btnEdit.Enabled = false; btnToggle.Enabled = false; }

            pnlToolbar.Controls.AddRange(new Control[] { txtSearch, btnSearch, btnRefresh, btnAdd, btnEdit, btnToggle });

            // ── ListView ──────────────────────────────────────────────────────
            lvUsers = new ListView
            {
                View = View.Details, FullRowSelect = true, GridLines = true,
                Left = 0, Top = 114, Width = ClientSize.Width, Height = ClientSize.Height - 160,
                Font = Theme.FontBody, BackColor = Theme.White, BorderStyle = BorderStyle.None
            };
            lvUsers.Columns.Add("User ID",      70);
            lvUsers.Columns.Add("Employee ID",  110);
            lvUsers.Columns.Add("Username",     120);
            lvUsers.Columns.Add("Full Name",    180);
            lvUsers.Columns.Add("Email",        210);
            lvUsers.Columns.Add("Role",          90);
            lvUsers.Columns.Add("Status",        80);
            lvUsers.Columns.Add("Created",      130);
            lvUsers.SelectedIndexChanged += LvUsers_SelectionChanged;
            lvUsers.DoubleClick          += (s, e) => BtnEdit_Click(s, e);

            // ── Status bar ────────────────────────────────────────────────────
            lblStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = 26,
                Font = Theme.FontSmall, ForeColor = Theme.TextLight,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0),
                BackColor = Theme.CreamDark
            };

            Controls.Add(hdr);
            Controls.Add(pnlToolbar);
            Controls.Add(lvUsers);
            Controls.Add(lblStatus);

            Resize += (s, e) =>
            {
                pnlToolbar.Width = ClientSize.Width;
                lvUsers.Width    = ClientSize.Width;
                lvUsers.Height   = ClientSize.Height - 160;
            };
        }

        // ── Data loading ──────────────────────────────────────────────────────
        private void LoadUsers(string search = "")
        {
            try
            {
                _users = _repo.GetAllUsers(search);
                lvUsers.Items.Clear();
                foreach (var u in _users)
                {
                    var item = new ListViewItem(u.UserId.ToString());
                    item.SubItems.Add(u.EmployeeId);
                    item.SubItems.Add(u.Username);
                    item.SubItems.Add(u.FullName);
                    item.SubItems.Add(u.Email);
                    item.SubItems.Add(u.RoleName);
                    item.SubItems.Add(u.IsActive ? "Active" : "Inactive");
                    item.SubItems.Add(u.IsActive ? "" : ""); // placeholder for created_at if needed
                    item.Tag      = u.UserId;
                    item.ForeColor = u.IsActive ? Theme.TextDark : Theme.TextLight;
                    if (!u.IsActive) item.BackColor = Color.FromArgb(252, 248, 248);
                    lvUsers.Items.Add(item);
                }
                lblStatus.Text = $"  {_users.Count} account(s) found.";
                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading users:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LvUsers_SelectionChanged(object? sender, EventArgs e) => UpdateActionButtons();

        private void UpdateActionButtons()
        {
            bool selected = lvUsers.SelectedItems.Count > 0;
            if (!Session.IsAdmin) return;
            btnEdit.Enabled   = selected;
            btnToggle.Enabled = selected;

            if (selected)
            {
                var u = GetSelectedUser();
                if (u != null)
                {
                    btnToggle.Text      = u.IsActive ? "⏸ Deactivate" : "▶ Activate";
                    btnToggle.BackColor = u.IsActive ? Theme.Danger : Theme.Success;
                }
            }
        }

        private UserModel? GetSelectedUser()
        {
            if (lvUsers.SelectedItems.Count == 0) return null;
            int uid = (int)lvUsers.SelectedItems[0].Tag!;
            return _users.Find(u => u.UserId == uid);
        }

        // ── Add account ───────────────────────────────────────────────────────
        private void BtnAdd_Click(object? sender, EventArgs e)
        {
            using var dlg = new AccountEditorDialog(_repo, null);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                LoadUsers();
                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text      = "  ✓  New account created successfully.";
            }
        }

        // ── Edit account ──────────────────────────────────────────────────────
        private void BtnEdit_Click(object? sender, EventArgs e)
        {
            var u = GetSelectedUser();
            if (u == null) return;
            using var dlg = new AccountEditorDialog(_repo, u);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                LoadUsers(txtSearch.Text);
                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text      = $"  ✓  Account '{u.Username}' updated.";
            }
        }

        // ── Activate / Deactivate ─────────────────────────────────────────────
        private void BtnToggle_Click(object? sender, EventArgs e)
        {
            var u = GetSelectedUser();
            if (u == null) return;

            // Prevent self-deactivation
            if (u.UserId == Session.CurrentUser?.UserId && u.IsActive)
            {
                MessageBox.Show("You cannot deactivate your own account.", "Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string action = u.IsActive ? "deactivate" : "activate";
            var confirm = MessageBox.Show($"Are you sure you want to {action} '{u.FullName}' ({u.EmployeeId})?",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            bool ok = u.IsActive ? _repo.DeactivateUser(u.UserId) : _repo.ActivateUser(u.UserId);
            if (ok)
            {
                LoadUsers(txtSearch.Text);
                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text      = $"  ✓  Account '{u.Username}' {action}d.";
            }
            else
            {
                MessageBox.Show("Operation failed.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Inner dialog: Add or Edit an account
    // ─────────────────────────────────────────────────────────────────────────
    internal class AccountEditorDialog : Form
    {
        private readonly UserRepository _repo;
        private readonly UserModel?     _editUser;   // null = create new

        private TextBox  txtEmpId, txtUsername, txtPassword, txtFirstName, txtLastName, txtEmail;
        private ComboBox cboRole, cboQuestion;
        private TextBox  txtAnswer;
        private Label    lblTitle, lblPwdNote;
        private Button   btnSave, btnCancel;

        public AccountEditorDialog(UserRepository repo, UserModel? editUser)
        {
            _repo     = repo;
            _editUser = editUser;
            InitializeComponent();
            PopulateDropdowns();
            if (editUser != null) FillFields(editUser);
        }

        private void InitializeComponent()
        {
            bool isEdit = _editUser != null;
            Text            = isEdit ? $"Edit Account — {_editUser!.Username}" : "Add New Account";
            Size            = new Size(500, 580);
            StartPosition   = FormStartPosition.CenterParent;
            BackColor       = Theme.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox     = false; MinimizeBox = false;
            Font            = Theme.FontBody;

            int y = 20;
            void Add(string label, Control ctrl, bool fullWidth = true)
            {
                Controls.Add(Theme.MakeSectionLabel(label).Also(l => { l.Left = 24; l.Top = y; }));
                y += 20;
                ctrl.Left = 24; ctrl.Top = y; ctrl.Width = fullWidth ? 440 : 200;
                Theme.StyleInput(ctrl);
                Controls.Add(ctrl);
                y += 44;
            }

            lblTitle = new Label { Text = isEdit ? "Update Account Profile" : "Create New Account", Font = new Font("Georgia", 14f), ForeColor = Theme.Navy, Left = 24, Top = y, Width = 440, Height = 30 }; Controls.Add(lblTitle); y += 44;

            txtEmpId     = new TextBox(); Add("Employee / Member ID", txtEmpId);
            txtFirstName = new TextBox(); Add("First Name", txtFirstName);
            txtLastName  = new TextBox(); Add("Last Name",  txtLastName);
            txtEmail     = new TextBox(); Add("Email Address", txtEmail);

            Controls.Add(Theme.MakeSectionLabel("Role").Also(l => { l.Left = 24; l.Top = y; })); y += 20;
            cboRole = new ComboBox { Left = 24, Top = y, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList }; Theme.StyleInput(cboRole); Controls.Add(cboRole); y += 44;

            if (!isEdit)
            {
                txtUsername = new TextBox(); Add("Username", txtUsername);
                txtPassword = new TextBox { PasswordChar = '●' }; Add("Password", txtPassword);
                lblPwdNote  = new Label { Text = "Min. 8 characters", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 24, Top = y - 28, Width = 440, Height = 16 }; Controls.Add(lblPwdNote);

                Controls.Add(Theme.MakeSectionLabel("Security Question").Also(l => { l.Left = 24; l.Top = y; })); y += 20;
                cboQuestion = new ComboBox { Left = 24, Top = y, Width = 440, DropDownStyle = ComboBoxStyle.DropDownList }; Theme.StyleInput(cboQuestion); Controls.Add(cboQuestion); y += 44;
                txtAnswer = new TextBox { PlaceholderText = "Your answer (case-insensitive)" }; Add("Security Answer", txtAnswer);
            }
            else
            {
                // Edit: show username read-only
                Controls.Add(Theme.MakeSectionLabel("Username (read-only)").Also(l => { l.Left = 24; l.Top = y; })); y += 20;
                txtUsername = new TextBox { ReadOnly = true, BackColor = Theme.CreamDark }; txtUsername.Left = 24; txtUsername.Top = y; txtUsername.Width = 440; Theme.StyleInput(txtUsername); Controls.Add(txtUsername); y += 44;
            }

            btnSave   = new Button { Text = isEdit ? "Save Changes" : "Create Account", Left = 24,  Top = y, Width = 210 }; Theme.StyleButtonPrimary(btnSave);    btnSave.Click   += BtnSave_Click;   Controls.Add(btnSave);
            btnCancel = new Button { Text = "Cancel",                                    Left = 242, Top = y, Width = 100 }; Theme.StyleButtonSecondary(btnCancel); btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); }; Controls.Add(btnCancel);

            Height = y + 90;
        }

        private void PopulateDropdowns()
        {
            var roles = _repo.GetRoles();
            foreach (var (id, name) in roles)
                cboRole.Items.Add(new ComboItem(id, name));
            if (cboRole.Items.Count > 0) cboRole.SelectedIndex = 1; // default: Librarian

            if (cboQuestion != null)
            {
                var qs = _repo.GetSecurityQuestions();
                foreach (var (id, text) in qs)
                    cboQuestion.Items.Add(new ComboItem(id, text));
                if (cboQuestion.Items.Count > 0) cboQuestion.SelectedIndex = 0;
            }
        }

        private void FillFields(UserModel u)
        {
            txtEmpId.Text     = u.EmployeeId;
            txtUsername.Text  = u.Username;
            txtFirstName.Text = u.FirstName;
            txtLastName.Text  = u.LastName;
            txtEmail.Text     = u.Email;
            // Select matching role
            foreach (ComboItem item in cboRole.Items)
                if (item.Name == u.RoleName) { cboRole.SelectedItem = item; break; }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            string empId = txtEmpId.Text.Trim(), fn = txtFirstName.Text.Trim(),
                   ln    = txtLastName.Text.Trim(), email = txtEmail.Text.Trim();

            if (string.IsNullOrEmpty(empId) || string.IsNullOrEmpty(fn) || string.IsNullOrEmpty(ln) || string.IsNullOrEmpty(email))
            { MessageBox.Show("Please fill in all required fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            var role = (ComboItem?)cboRole.SelectedItem;
            if (role == null) { MessageBox.Show("Please select a role.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            try
            {
                if (_editUser == null)
                {
                    // CREATE
                    string uname = txtUsername.Text.Trim(), pwd = txtPassword.Text;
                    if (string.IsNullOrEmpty(uname)) { MessageBox.Show("Username is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (pwd.Length < 8) { MessageBox.Show("Password must be at least 8 characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    var q = (ComboItem?)cboQuestion.SelectedItem;
                    if (q == null || string.IsNullOrEmpty(txtAnswer.Text.Trim())) { MessageBox.Show("Select a security question and enter an answer.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                    int newId = _repo.CreateUser(empId, uname, pwd, fn, ln, email, role.Id, q.Id, txtAnswer.Text.Trim());
                    if (newId < 0) { MessageBox.Show("Failed to create account. Employee ID, username, or email may already exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                }
                else
                {
                    // UPDATE
                    bool ok = _repo.UpdateUser(_editUser.UserId, fn, ln, email, role.Id);
                    if (!ok) { MessageBox.Show("Update failed.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private class ComboItem
        {
            public int    Id   { get; }
            public string Name { get; }
            public ComboItem(int id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }
    }

    // Extension to allow inline property setting on label
    internal static class ControlExt
    {
        public static T Also<T>(this T ctrl, Action<T> action) where T : Control { action(ctrl); return ctrl; }
    }
}
