using System.Drawing;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(243, 244, 246);
        public static readonly Color Dark = Color.FromArgb(30, 41, 59);
        public static readonly Color DarkHover = Color.FromArgb(51, 65, 85);
        public static readonly Color Primary = Color.FromArgb(79, 70, 229);
        public static readonly Color PrimaryHover = Color.FromArgb(99, 102, 241);
        public static readonly Color Card = Color.White;
        public static readonly Color CardHover = Color.FromArgb(238, 242, 255);
        public static readonly Color Border = Color.FromArgb(209, 213, 219);
        public static readonly Color Text = Color.FromArgb(17, 24, 39);
        public static readonly Color Muted = Color.FromArgb(107, 114, 128);
        public static readonly Color Error = Color.FromArgb(220, 38, 38);

        public static Font F(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style);
        }

        public static void StylePrimary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Primary;
            b.ForeColor = Color.White;
            b.Font = F(10.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.MouseEnter += (s, e) => b.BackColor = PrimaryHover;
            b.MouseLeave += (s, e) => b.BackColor = Primary;
        }

        public static void StyleHeaderButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Dark;
            b.ForeColor = Color.White;
            b.Font = F(10.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.MouseEnter += (s, e) => b.BackColor = DarkHover;
            b.MouseLeave += (s, e) => b.BackColor = Dark;
        }

        public static void StyleCard(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Border;
            b.BackColor = Card;
            b.ForeColor = Text;
            b.Font = F(13f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.MouseEnter += (s, e) =>
            {
                b.BackColor = CardHover;
                b.FlatAppearance.BorderColor = Primary;
            };
            b.MouseLeave += (s, e) =>
            {
                b.BackColor = Card;
                b.FlatAppearance.BorderColor = Border;
            };
        }
    }
}
