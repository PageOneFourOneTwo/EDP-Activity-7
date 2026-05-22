using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LibraryMS.Forms
{
    public class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "LibraryMS — About"; Size = new Size(600, 560); StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Cream; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; Font = Theme.FontBody;

            int y = 20;

            // Hero
            var hero = new Panel { Left = 20, Top = y, Width = 548, Height = 100, BackColor = Theme.Navy };
            hero.Paint += (s, e) => { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; };
            hero.Controls.Add(new Label { Text = "Library Management System", Font = new Font("Georgia", 17f), ForeColor = Color.White, Left = 18, Top = 16, Width = 500, Height = 30 });
            hero.Controls.Add(new Label { Text = "Version 2.1.0  ·  .NET 8 / WinForms / MySQL", Font = Theme.FontSmall, ForeColor = Color.FromArgb(160, 190, 220), Left = 18, Top = 48, Width = 500, Height = 18 });
            hero.Controls.Add(new Label { Text = "Stable Release  ·  © 2025 LibraryMS", Font = Theme.FontSmall, ForeColor = Color.FromArgb(120, 160, 190), Left = 18, Top = 68, Width = 500, Height = 18 });
            Controls.Add(hero); y += 116;

            // Features
            Controls.Add(new Label { Text = "KEY FEATURES", Font = Theme.FontLabel, ForeColor = Theme.TextLight, Left = 20, Top = y, AutoSize = true }); y += 20;
            foreach (var f in new[] { "MySQL-backed authentication with SHA-256 password hashing", "3-step password recovery with OTP and security questions", "Role-based access: Admin, Librarian, Member", "User account management (add, edit, activate, deactivate)", "Book catalog, member management, loan tracking", "Report generator with export (PDF/Excel/CSV)" })
            {
                Controls.Add(new Panel { Left = 24, Top = y + 6, Width = 7, Height = 7, BackColor = Theme.Gold });
                Controls.Add(new Label { Text = f, Font = Theme.FontBody, ForeColor = Theme.TextDark, Left = 40, Top = y, Width = 520, Height = 22 });
                y += 26;
            }
            y += 10;

            Controls.Add(Theme.MakeSeparator(548).Also(s => { s.Left = 20; s.Top = y; })); y += 14;
            Controls.Add(new Label { Text = "Database: MySQL / MariaDB  ·  Connector: MySqlConnector 2.3  ·  Platform: Windows / .NET 8", Font = Theme.FontSmall, ForeColor = Theme.TextLight, Left = 20, Top = y, Width = 548, Height = 20, TextAlign = System.Drawing.ContentAlignment.TopCenter }); y += 34;

            var btnClose = new Button { Text = "Close", Left = 224, Top = y, Width = 120 }; Theme.StyleButtonPrimary(btnClose); btnClose.Click += (s, e) => Close(); Controls.Add(btnClose);
            Height = y + 74;
        }
    }

    // Reuse the same extension from UserManagementForm (also declared there, so guard with partial class trick)
    // MakeSeparator already on Theme; just need the .Also helper — declared in UserManagementForm.cs
}
