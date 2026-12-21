using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    /// <summary>OBS Classic（Yami Classic）配色。</summary>
    internal static class Pal
    {
        public static readonly Color Win = Color.FromArgb(58, 57, 58);          // --grey7 窗口底色
        public static readonly Color Panel = Color.FromArgb(31, 30, 31);        // --grey6 面板/列表底色
        public static readonly Color PanelHead = Color.FromArgb(70, 69, 70);    // --grey5 面板标题条
        public static readonly Color Control = Color.FromArgb(76, 76, 76);      // --grey4 输入框/按钮
        public static readonly Color ControlHover = Color.FromArgb(97, 97, 97); // --grey1
        public static readonly Color Border = Color.FromArgb(31, 30, 31);
        public static readonly Color BorderLight = Color.FromArgb(86, 85, 86);
        public static readonly Color Accent = Color.FromArgb(25, 52, 76);       // --primary
        public static readonly Color AccentHover = Color.FromArgb(33, 71, 109); // --primary_light
        public static readonly Color Text = Color.FromArgb(255, 255, 255);
        public static readonly Color TextMuted = Color.FromArgb(150, 150, 150);
        public static readonly Color TextDim = Color.FromArgb(110, 110, 110);
        public static readonly Color TitleBar = Color.FromArgb(46, 45, 46);     // --grey8
        public static readonly Color Ok = Color.FromArgb(122, 184, 122);
        public static readonly Color Warn = Color.FromArgb(224, 176, 92);
        public static readonly Color Danger = Color.FromArgb(214, 96, 96);
        public static readonly Color HoverRow = Color.FromArgb(70, 69, 70);

        public static void DrawBorder(Graphics g, Rectangle r, Color c)
        {
            using (Pen p = new Pen(c))
            {
                g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }

        public static void Fill(Graphics g, Rectangle r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r);
        }

        public static void TextAt(Graphics g, string text, Font f, Color c, Rectangle r,
            TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, f, r, c, flags);
        }

        public static readonly TextFormatFlags LeftMid =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
            TextFormatFlags.EndEllipsis;
        public static readonly TextFormatFlags LeftTop =
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix |
            TextFormatFlags.WordBreak;
        public static readonly TextFormatFlags CenterMid =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        public static readonly TextFormatFlags RightMid =
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
    }
}
