using System.Drawing;
using System.Windows.Forms;

namespace LibraryMS
{
    public static class Theme
    {
        public static readonly Color Navy       = Color.FromArgb(26,  39,  68);
        public static readonly Color NavyLight  = Color.FromArgb(37,  53,  96);
        public static readonly Color Gold       = Color.FromArgb(201, 168, 76);
        public static readonly Color GoldLight  = Color.FromArgb(232, 201, 122);
        public static readonly Color Cream      = Color.FromArgb(248, 245, 238);
        public static readonly Color CreamDark  = Color.FromArgb(237, 232, 219);
        public static readonly Color White      = Color.White;
        public static readonly Color Border     = Color.FromArgb(210, 210, 220);
        public static readonly Color TextDark   = Color.FromArgb(26,  26,  26);
        public static readonly Color TextMid    = Color.FromArgb(74,  74,  90);
        public static readonly Color TextLight  = Color.FromArgb(122, 122, 138);
        public static readonly Color Success    = Color.FromArgb(46,  125, 82);
        public static readonly Color SuccessBg  = Color.FromArgb(212, 237, 218);
        public static readonly Color Warning    = Color.FromArgb(122, 88,  0);
        public static readonly Color WarningBg  = Color.FromArgb(255, 243, 205);
        public static readonly Color Danger     = Color.FromArgb(160, 32,  32);
        public static readonly Color DangerBg   = Color.FromArgb(253, 232, 232);

        public static readonly Font FontTitle   = new Font("Georgia",   18f, FontStyle.Regular);
        public static readonly Font FontHeading = new Font("Georgia",   14f, FontStyle.Regular);
        public static readonly Font FontBody    = new Font("Segoe UI",  10f, FontStyle.Regular);
        public static readonly Font FontSmall   = new Font("Segoe UI",  8.5f, FontStyle.Regular);
        public static readonly Font FontBold    = new Font("Segoe UI",  10f, FontStyle.Bold);
        public static readonly Font FontLabel   = new Font("Segoe UI",  8f,  FontStyle.Bold);

        public const int InputH = 36;
        public const int BtnH   = 38;

        public static void StyleInput(Control c)
        {
            c.Font = FontBody; c.BackColor = White; c.ForeColor = TextDark;
            if (c is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
        }

        public static void StyleButtonPrimary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
            b.BackColor = Navy; b.ForeColor = White; b.Font = FontBold;
            b.Height = BtnH; b.Cursor = Cursors.Hand;
            b.FlatAppearance.MouseOverBackColor = NavyLight;
        }

        public static void StyleButtonGold(Button b)
        {
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
            b.BackColor = Gold; b.ForeColor = Navy; b.Font = FontBold;
            b.Height = BtnH; b.Cursor = Cursors.Hand;
            b.FlatAppearance.MouseOverBackColor = GoldLight;
        }

        public static void StyleButtonSecondary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Border; b.FlatAppearance.BorderSize = 1;
            b.BackColor = White; b.ForeColor = TextMid; b.Font = FontBody;
            b.Height = BtnH; b.Cursor = Cursors.Hand;
            b.FlatAppearance.MouseOverBackColor = CreamDark;
        }

        public static void StyleButtonDanger(Button b)
        {
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
            b.BackColor = Danger; b.ForeColor = White; b.Font = FontBody;
            b.Height = BtnH; b.Cursor = Cursors.Hand;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(130, 20, 20);
        }

        public static Label MakeSectionLabel(string text)
        {
            return new Label
            {
                Text = text.ToUpper(), Font = FontLabel,
                ForeColor = TextLight, AutoSize = true
            };
        }

        public static Panel MakeSeparator(int width)
            => new Panel { Height = 1, Width = width, BackColor = Border };
    }
}
