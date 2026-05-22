using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LibraryMS.Database;
using LibraryMS.Models;

namespace LibraryMS.Forms
{
    public class LoginForm : Form
    {
        private TextBox  txtEmployeeId, txtPassword;
        private CheckBox chkShowPwd;
        private Button   btnLogin;
        private LinkLabel lnkForgot;
        private Label    lblError;

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS — Sign In";
            Size            = new Size(820, 560);
            MinimumSize     = new Size(820, 560);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            Font            = Theme.FontBody;

            // ── Left sidebar ──────────────────────────────────────────────────
            var sidebar = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Theme.Navy };

            void AddSideLabel(string text, Font font, Color color, int top, int height)
            {
                sidebar.Controls.Add(new Label
                {
                    Text = text, Font = font, ForeColor = color,
                    Left = 32, Top = top, Width = 256, Height = height, AutoSize = false
                });
            }

            AddSideLabel("Library\nManagement\nSystem", new Font("Georgia", 22f), Color.White, 80, 110);
            sidebar.Controls.Add(new Panel { Left = 32, Top = 200, Width = 48, Height = 4, BackColor = Theme.Gold });
            AddSideLabel("Your complete digital\nlibrary solution.\nManage · Track · Report.",
                         Theme.FontBody, Color.FromArgb(160, 190, 220), 216, 72);

            string[] feats = { "Book Catalog & ISBN Search", "Member & Borrowing Tracker",
                                "User Account Management",   "Comprehensive Reports" };
            int fy = 318;
            foreach (var f in feats)
            {
                sidebar.Controls.Add(new Panel { Width = 6, Height = 6, Left = 32, Top = fy + 5, BackColor = Theme.Gold });
                sidebar.Controls.Add(new Label { Text = f, Font = Theme.FontSmall, ForeColor = Color.FromArgb(170, 200, 220), Left = 46, Top = fy, Width = 240, Height = 20 });
                fy += 26;
            }
            AddSideLabel("v2.1  ·  © 2025 LibraryMS", Theme.FontSmall, Color.FromArgb(90, 120, 150), 490, 18);

            // ── Login card ────────────────────────────────────────────────────
            var card = new Panel
            {
                Width = 420, Height = 460,
                Left  = 360, Top   = 48,
                BackColor = Theme.White
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var p = new Pen(Theme.Border);
                e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };

            int cy = 28;
            void C(Control ctrl, int left, int width) { ctrl.Left = left; ctrl.Width = width; card.Controls.Add(ctrl); }
            void Row(Control ctrl, int leftPad = 32, int width = 356) { ctrl.Top = cy; C(ctrl, leftPad, width); }

            Row(new Label { Text = "Welcome back", Font = new Font("Georgia", 20f), ForeColor = Theme.Navy, Height = 36, AutoSize = false });
            cy += 38;
            Row(new Label { Text = "Sign in with your Employee / Member ID", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Height = 18, AutoSize = false });
            cy += 34;

            Row(Theme.MakeSectionLabel("Employee / Member ID")); cy += 22;
            txtEmployeeId = new TextBox { PlaceholderText = "e.g. LIB-0001", Height = Theme.InputH }; Row(txtEmployeeId); Theme.StyleInput(txtEmployeeId); cy += 44;

            Row(Theme.MakeSectionLabel("Password")); cy += 22;
            txtPassword = new TextBox { PlaceholderText = "Enter your password", PasswordChar = '●', Height = Theme.InputH }; Row(txtPassword); Theme.StyleInput(txtPassword); cy += 44;

            chkShowPwd = new CheckBox { Text = "Show password", Font = Theme.FontSmall, ForeColor = Theme.TextMid, Height = 22, Cursor = Cursors.Hand };
            chkShowPwd.CheckedChanged += (s, e) => txtPassword.PasswordChar = chkShowPwd.Checked ? '\0' : '●';
            Row(chkShowPwd); cy += 30;

            lblError = new Label { Text = "", ForeColor = Theme.Danger, Font = Theme.FontSmall, Height = 18, AutoSize = false };
            Row(lblError); cy += 22;

            btnLogin = new Button { Text = "Sign In" };
            Theme.StyleButtonPrimary(btnLogin);
            Row(btnLogin); btnLogin.Click += BtnLogin_Click; cy += 46;

            var sep = Theme.MakeSeparator(356); Row(sep); cy += 14;

            lnkForgot = new LinkLabel { Text = "Forgot your password?  Click here to recover", Font = Theme.FontSmall, LinkColor = Theme.Navy, Height = 20, TextAlign = ContentAlignment.TopCenter };
            Row(lnkForgot);
            lnkForgot.LinkClicked += (s, e) => { new PasswordRecoveryForm().Show(); Hide(); };

            Controls.Add(sidebar);
            Controls.Add(card);
            AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblError.Text = "";
            string id  = txtEmployeeId.Text.Trim();
            string pwd = txtPassword.Text;

            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(pwd))
            { lblError.Text = "⚠  Please enter your ID and password."; return; }

            btnLogin.Enabled = false;
            btnLogin.Text    = "Signing in…";

            try
            {
                var repo = new UserRepository();
                UserModel? user = repo.Authenticate(id, pwd);

                if (user == null)
                { lblError.Text = "⚠  Invalid credentials or account is inactive."; return; }

                // Store logged-in user in a simple static session
                Session.CurrentUser = user;

                var dash = new DashboardForm();
                dash.Show();
                Hide();
            }
            catch (Exception ex)
            {
                lblError.Text = $"⚠  Database error: {ex.Message}";
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text    = "Sign In";
            }
        }
    }
}
