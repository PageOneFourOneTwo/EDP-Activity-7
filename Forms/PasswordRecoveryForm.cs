using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LibraryMS.Database;

namespace LibraryMS.Forms
{
    public class PasswordRecoveryForm : Form
    {
        private int    _step        = 1;
        private string _employeeId  = "";
        private int    _questionId  = 0;
        private string _generatedOtp = "";

        private Panel   pnlStep1, pnlStep2, pnlStep3;
        private Panel[] stepCircles = new Panel[3];

        private TextBox   txtEmpId, txtAnswer, txtNewPwd, txtConfirmPwd;
        private Label     lblQuestion;
        private TextBox[] txtOtp = new TextBox[6];
        private Button    btnBack, btnNext;
        private Label     lblStatus;

        public PasswordRecoveryForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text            = "LibraryMS - Password Recovery";
            Size            = new Size(520, 590);
            MinimumSize     = new Size(520, 590);
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Theme.Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            Font            = Theme.FontBody;

            var hdr = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Theme.Navy };
            hdr.Controls.Add(new Label { Text = "Password Recovery", Font = new Font("Georgia", 16f), ForeColor = Color.White, Left = 24, Top = 12, Width = 400, Height = 30 });
            hdr.Controls.Add(new Label { Text = "Verify your identity to reset your password", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 24, Top = 44, Width = 440, Height = 18 });

            var pnlSteps = new Panel { Left = 24, Top = 86, Width = 460, Height = 60 };
            string[] names = { "1. Verify", "2. OTP Code", "3. New Password" };
            int sx = 0;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                stepCircles[i] = new Panel { Width = 32, Height = 32, Left = sx, Top = 2, BackColor = idx == 0 ? Theme.Gold : Theme.CreamDark, Tag = idx };
                stepCircles[i].Paint += (s, ev) => PaintCircle(s, ev, (int)((Panel)s!).Tag!);
                pnlSteps.Controls.Add(stepCircles[i]);
                pnlSteps.Controls.Add(new Label { Text = names[i], Font = Theme.FontSmall, ForeColor = idx == 0 ? Theme.Navy : Theme.TextLight, Left = sx - 18, Top = 38, Width = 110, TextAlign = ContentAlignment.TopCenter });
                if (i < 2) { pnlSteps.Controls.Add(new Panel { Left = sx + 32, Top = 17, Width = 100, Height = 2, BackColor = Theme.Border }); sx += 134; }
            }

            lblStatus = new Label { Left = 24, Top = 152, Width = 460, Height = 20, Font = Theme.FontSmall };

            // Step 1
            pnlStep1 = new Panel { Left = 24, Top = 178, Width = 460, Height = 310, Visible = true };
            var l1 = Theme.MakeSectionLabel("Employee / Member ID"); l1.Top = 0;
            txtEmpId = new TextBox { PlaceholderText = "e.g. LIB-0001", Top = 18, Width = 360 };
            Theme.StyleInput(txtEmpId);
            var btnLookup = new Button { Text = "Look Up", Top = 18, Left = 368, Width = 90 };
            Theme.StyleButtonSecondary(btnLookup);
            btnLookup.Click += BtnLookup_Click;
            lblQuestion = new Label { Text = "Security question will appear here after lookup.", Font = Theme.FontBody, ForeColor = Theme.TextLight, Top = 72, Width = 460, Height = 36, AutoSize = false };
            var l2 = Theme.MakeSectionLabel("Your Answer"); l2.Top = 118;
            txtAnswer = new TextBox { PlaceholderText = "Case-insensitive", Top = 136, Width = 460 };
            Theme.StyleInput(txtAnswer);
            var infoBox = new Panel { Left = 0, Top = 196, Width = 460, Height = 52, BackColor = Color.FromArgb(230, 242, 255) };
            infoBox.Controls.Add(new Label { Text = "A 6-digit one-time code will be shown on screen (demo).", Font = Theme.FontSmall, ForeColor = Color.FromArgb(20, 70, 150), Dock = DockStyle.Fill, Padding = new Padding(10, 8, 0, 0) });
            pnlStep1.Controls.AddRange(new Control[] { l1, txtEmpId, btnLookup, lblQuestion, l2, txtAnswer, infoBox });

            // Step 2
            pnlStep2 = new Panel { Left = 24, Top = 178, Width = 460, Height = 310, Visible = false };
            pnlStep2.Controls.Add(new Label { Text = "Enter the 6-digit one-time code", Font = Theme.FontBody, ForeColor = Theme.TextMid, Top = 10, Width = 460, Height = 24 });
            int ox = 0;
            for (int i = 0; i < 6; i++)
            {
                int ci = i;
                txtOtp[i] = new TextBox { MaxLength = 1, Left = ox, Top = 50, Width = 56, Height = 60, Font = new Font("Segoe UI", 22f, FontStyle.Bold), TextAlign = HorizontalAlignment.Center };
                Theme.StyleInput(txtOtp[i]);
                txtOtp[i].TextChanged += (s, e) => { if (txtOtp[ci].TextLength == 1 && ci < 5) txtOtp[ci + 1].Focus(); };
                pnlStep2.Controls.Add(txtOtp[i]);
                ox += 64;
            }
            pnlStep2.Controls.Add(new Label { Text = "Code valid for 10 minutes.", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Top = 126, Width = 460, Height = 18 });

            // Step 3
            pnlStep3 = new Panel { Left = 24, Top = 178, Width = 460, Height = 310, Visible = false };
            var l3 = Theme.MakeSectionLabel("New Password"); l3.Top = 0;
            txtNewPwd = new TextBox { PlaceholderText = "Minimum 8 characters", PasswordChar = '*', Top = 18, Width = 460 };
            Theme.StyleInput(txtNewPwd);
            var l4 = Theme.MakeSectionLabel("Confirm New Password"); l4.Top = 68;
            txtConfirmPwd = new TextBox { PlaceholderText = "Re-enter password", PasswordChar = '*', Top = 86, Width = 460 };
            Theme.StyleInput(txtConfirmPwd);
            var rules = new Panel { Left = 0, Top = 140, Width = 460, Height = 70, BackColor = Theme.CreamDark };
            int ry = 8;
            foreach (var r in new[] { "At least 8 characters", "At least one uppercase letter", "At least one number or symbol" })
            {
                rules.Controls.Add(new Label { Text = "  " + r, Font = Theme.FontSmall, ForeColor = Theme.TextMid, Left = 10, Top = ry, Width = 440, Height = 18 });
                ry += 22;
            }
            pnlStep3.Controls.AddRange(new Control[] { l3, txtNewPwd, l4, txtConfirmPwd, rules });

            // Navigation
            btnBack = new Button { Text = "Back", Left = 24, Top = 500, Width = 130 };
            Theme.StyleButtonSecondary(btnBack);
            btnBack.Click += BtnBack_Click;

            btnNext = new Button { Text = "Verify Identity", Left = 168, Top = 500, Width = 316 };
            Theme.StyleButtonPrimary(btnNext);
            btnNext.Click += BtnNext_Click;

            var lnkBack = new LinkLabel { Text = "Back to Login", Left = 24, Top = 545, Font = Theme.FontSmall, LinkColor = Theme.Navy, AutoSize = true };
            lnkBack.LinkClicked += (s, e) => { new LoginForm().Show(); Close(); };

            Controls.AddRange(new Control[] { hdr, pnlSteps, lblStatus, pnlStep1, pnlStep2, pnlStep3, btnBack, btnNext, lnkBack });
        }

        private void PaintCircle(object? sender, PaintEventArgs e, int idx)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = idx + 1 < _step  ? Theme.Success :
                       idx + 1 == _step ? Theme.Gold : Theme.CreamDark;
            Color fg = idx + 1 <= _step ? Theme.Navy : Theme.TextLight;
            g.FillEllipse(new SolidBrush(bg), 0, 0, 31, 31);
            string num = idx + 1 < _step ? "V" : (idx + 1).ToString();
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(num, new Font("Segoe UI", 11f, FontStyle.Bold), new SolidBrush(fg), new RectangleF(0, 0, 32, 32), sf);
        }

        private void RefreshStepUI()
        {
            pnlStep1.Visible = _step == 1;
            pnlStep2.Visible = _step == 2;
            pnlStep3.Visible = _step == 3;
            for (int i = 0; i < 3; i++) stepCircles[i].Invalidate();
            btnNext.Text = _step == 1 ? "Send OTP" : _step == 2 ? "Verify Code" : "Reset Password";
            lblStatus.Text = "";
        }

        private void BtnLookup_Click(object? sender, EventArgs e)
        {
            string eid = txtEmpId.Text.Trim();
            if (string.IsNullOrEmpty(eid))
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = "Enter your Employee / Member ID first.";
                return;
            }
            try
            {
                var (qid, qtext) = new UserRepository().GetSecurityQuestion(eid);
                if (qid == 0)
                {
                    lblStatus.ForeColor = Theme.Danger;
                    lblStatus.Text = "No account found for that ID.";
                    return;
                }
                _questionId = qid;
                lblQuestion.Text = qtext;
                lblQuestion.ForeColor = Theme.TextDark;
                lblStatus.ForeColor = Theme.Success;
                lblStatus.Text = "Question loaded. Enter your answer below.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnNext_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "";
            try
            {
                if (_step == 1)
                {
                    if (_questionId == 0)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Click Look Up to load your security question.";
                        return;
                    }
                    if (string.IsNullOrWhiteSpace(txtAnswer.Text))
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Please enter your security answer.";
                        return;
                    }

                    // DEBUG popup — shows exactly what the app is hashing
                    string debugAnswer = txtAnswer.Text.Trim().ToLower();
                    string debugHash   = UserRepository.HashSha256(debugAnswer);
                    string debugMsg    = "Answer entered  : [" + txtAnswer.Text + "]\r\n"
                                      + "After trim+lower: [" + debugAnswer + "]\r\n"
                                      + "Hash generated  : " + debugHash + "\r\n\r\n"
                                      + "Employee ID     : [" + txtEmpId.Text.Trim() + "]\r\n\r\n"
                                      + "Copy the hash above and compare with DB:\r\n"
                                      + "SELECT security_answer FROM users WHERE employee_id='" + txtEmpId.Text.Trim() + "';";
                    MessageBox.Show(debugMsg, "Debug Info", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    bool ok = new UserRepository().VerifySecurityAnswer(
                        txtEmpId.Text.Trim(), _questionId, txtAnswer.Text.Trim());

                    if (!ok)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Incorrect answer. Please try again.";
                        return;
                    }

                    _employeeId   = txtEmpId.Text.Trim();
                    _generatedOtp = new Random().Next(100000, 999999).ToString();
                    new UserRepository().SetResetToken(_employeeId, _generatedOtp);

                    MessageBox.Show(
                        "Your one-time code (demo):\r\n\r\n  " + _generatedOtp,
                        "OTP Issued", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    _step = 2;
                }
                else if (_step == 2)
                {
                    string entered = "";
                    foreach (var t in txtOtp) entered += t.Text;
                    if (entered.Length < 6)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Enter all 6 digits.";
                        return;
                    }
                    bool valid = new UserRepository().ValidateToken(_employeeId, entered);
                    if (!valid)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Code is incorrect or has expired.";
                        return;
                    }
                    _step = 3;
                }
                else
                {
                    if (txtNewPwd.Text.Length < 8)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Password must be at least 8 characters.";
                        return;
                    }
                    if (txtNewPwd.Text != txtConfirmPwd.Text)
                    {
                        lblStatus.ForeColor = Theme.Danger;
                        lblStatus.Text = "Passwords do not match.";
                        return;
                    }
                    new UserRepository().ResetPassword(_employeeId, txtNewPwd.Text);
                    MessageBox.Show(
                        "Password reset successfully!\r\nYou can now log in with your new password.",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    new LoginForm().Show();
                    Close();
                    return;
                }
                RefreshStepUI();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Theme.Danger;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnBack_Click(object? sender, EventArgs e)
        {
            if (_step == 1) { new LoginForm().Show(); Close(); return; }
            _step--;
            RefreshStepUI();
        }
    }
}
