using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ObsAppearanceStudio
{
    /// <summary>程序图标：OBS Classic 风格深蓝渐变方块 + 白色 Aa 字形，纯 GDI+ 绘制。</summary>
    internal static class AppIcon
    {
        public static Icon Create()
        {
            try
            {
                using (Bitmap bmp = new Bitmap(64, 64))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.FromArgb(25, 52, 76));
                    Rectangle r = new Rectangle(0, 0, 64, 64);
                    using (LinearGradientBrush lb = new LinearGradientBrush(r, Color.FromArgb(38, 86, 128), Color.FromArgb(20, 40, 60), 90f))
                        g.FillRectangle(lb, 1, 1, 62, 62);
                    using (Pen p = new Pen(Color.FromArgb(88, 156, 218), 2f))
                        g.DrawRectangle(p, 2, 2, 59, 59);
                    using (Font f = new Font("Segoe UI", 26f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("Aa", f, Brushes.White, new RectangleF(0, 1, 64, 64), sf);
                    }
                    IntPtr hIcon = bmp.GetHicon();
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
            }
            catch { return null; }
        }
    }
}
