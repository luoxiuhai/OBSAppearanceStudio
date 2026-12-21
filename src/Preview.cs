using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    /// <summary>
    /// 界面预览：用选中的字体族 + 皮肤配色，绘制一幅 OBS Classic 风格主窗口示意图。
    /// 只做视觉预览，不读取也不影响 OBS。
    /// </summary>
    internal sealed class PreviewPanel : Control
    {
        public string Family = "";
        public SkinPalette Skin = Catalog.Classic;
        public bool ShowCaption = true;
        public string Caption = "";

        public PreviewPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Win;
        }

        private Font F(double pt, FontStyle st)
        {
            if (!string.IsNullOrEmpty(Family)) return U.GetFontFamily(Family, pt, st);
            return U.GetFont(pt, st);
        }

        private static string Short(string s, int max)
        {
            if (s == null) return "";
            if (s.Length <= max) return s;
            return s.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            SkinPalette s = Skin ?? Catalog.Classic;

            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
            Pal.Fill(g, outer, s.WindowBg);
            Pal.DrawBorder(g, outer, Pal.Border);

            int pad = U.Px(1);
            Rectangle win = new Rectangle(outer.X + pad, outer.Y + pad, outer.Width - pad * 2, outer.Height - pad * 2);

            int menuH = U.Px(27);
            // 底部由两部分组成：按钮栏 + 独立的说明条。说明条不再用半透明浮层压住按钮/状态文字。
            bool hasCaption = ShowCaption && !string.IsNullOrEmpty(Caption);
            int buttonsH = U.Px(46);
            int stripH = hasCaption ? U.Px(24) : 0;
            int bottomH = buttonsH + stripH;
            Rectangle menu = new Rectangle(win.X, win.Y, win.Width, menuH);
            Pal.Fill(g, menu, s.HeaderBg);

            string[] menus = new string[] { "文件", "编辑", "视图", "配置文件", "场景集合", "工具", "帮助" };
            Font mf = F(8.75, FontStyle.Regular);
            int mx = menu.X + U.Px(10);
            for (int i = 0; i < menus.Length; i++)
            {
                Size sz = TextRenderer.MeasureText(g, menus[i], mf);
                Rectangle mr = new Rectangle(mx, menu.Y, sz.Width + U.Px(14), menu.Height);
                if (i == 0) Pal.Fill(g, mr, s.AccentCol);
                TextRenderer.DrawText(g, menus[i], mf, mr, s.TextCol, Pal.CenterMid);
                mx += sz.Width + U.Px(14);
            }
            Pal.Fill(g, new Rectangle(menu.X, menu.Bottom - 1, menu.Width, 1), s.BorderCol);

            Rectangle body = new Rectangle(win.X, menu.Bottom, win.Width, win.Height - menuH - bottomH);
            Rectangle bottom = new Rectangle(win.X, body.Bottom, win.Width, bottomH);

            int gap = U.Px(6);
            int leftW = (int)(body.Width * 0.63);
            int rightW = body.Width - leftW - gap;
            int topH = (int)(body.Height * 0.56);
            int botH = body.Height - topH - gap;

            Rectangle previewR = new Rectangle(body.X, body.Y, leftW - gap, topH - gap);
            Rectangle scenesR = new Rectangle(body.X + leftW, body.Y, rightW, topH - gap);
            Rectangle sourcesR = new Rectangle(body.X, body.Y + topH, leftW - gap, botH);
            Rectangle mixerR = new Rectangle(body.X + leftW, body.Y + topH, rightW, botH);

            DrawPreviewArea(g, previewR, s);
            DrawDock(g, scenesR, s, "场景", new string[] { "主场景", "游戏画面", "聊天互动", "休息中" }, 0);
            DrawDock(g, sourcesR, s, "来源", new string[] { "显示器采集", "视频采集设备", "音频输入采集", "窗口采集", "文本 (GDI+)" }, 0);
            DrawMixer(g, mixerR, s);

            // 底部按钮栏
            Rectangle btnArea = new Rectangle(bottom.X, bottom.Y, bottom.Width, buttonsH);
            Pal.Fill(g, btnArea, s.HeaderBg);
            Pal.Fill(g, new Rectangle(btnArea.X, btnArea.Y, btnArea.Width, 1), s.BorderCol);
            int bh = U.Px(28);
            int by = btnArea.Y + (btnArea.Height - bh) / 2;
            int bx = btnArea.X + U.Px(10);
            Font bf = F(8.75, FontStyle.Bold);
            bx = DrawButton(g, bx, by, bh, "开始直播", bf, s.AccentCol, s.TextCol, s);
            bx = DrawButton(g, bx, by, bh, "开始录制", bf, s.ControlBg, s.TextCol, s);
            bx = DrawButton(g, bx, by, bh, "设置", bf, s.ControlBg, s.TextCol, s);
            bx = DrawButton(g, bx, by, bh, "退出", bf, s.ControlBg, s.TextCol, s);

            // 状态文字：只画在最后一个按钮右侧的剩余空间里；空间不足时退回更短的文案，绝不压住按钮。
            int sx = bx + U.Px(2);
            int sw = btnArea.Right - sx - U.Px(8);
            if (sw > U.Px(24))
            {
                Font stf = F(8.25, FontStyle.Regular);
                string[] statusCandidates = new string[] { "30 FPS  ·  1920×1080", "30 FPS" };
                for (int i = 0; i < statusCandidates.Length; i++)
                {
                    Size need = TextRenderer.MeasureText(g, statusCandidates[i], stf);
                    if (need.Width <= sw)
                    {
                        TextRenderer.DrawText(g, statusCandidates[i], stf, new Rectangle(sx, btnArea.Y, sw, bh), s.MutedCol,
                            Pal.RightMid);
                        break;
                    }
                }
            }

            // 说明条：独占一行、右对齐，过长时省略号收尾。
            if (hasCaption)
            {
                Rectangle strip = new Rectangle(bottom.X, btnArea.Bottom, bottom.Width, stripH);
                Pal.Fill(g, strip, Color.FromArgb(24, 24, 25));
                Pal.Fill(g, new Rectangle(strip.X, strip.Y, strip.Width, 1), s.BorderCol);
                Font cf = U.GetFont(8.25);
                Rectangle cr = new Rectangle(strip.X + U.Px(10), strip.Y, strip.Width - U.Px(20), strip.Height);
                TextRenderer.DrawText(g, Caption, cf, cr, Color.FromArgb(204, 204, 204),
                    Pal.RightMid | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        private int DrawButton(Graphics g, int x, int y, int h, string text, Font f, Color bg, Color fg, SkinPalette s)
        {
            Size sz = TextRenderer.MeasureText(g, text, f);
            int w = sz.Width + U.Px(26);
            Rectangle r = new Rectangle(x, y, w, h);
            Pal.Fill(g, r, bg);
            Pal.Fill(g, new Rectangle(r.X, r.Y, r.Width, 1), Color.FromArgb(26, 255, 255, 255));
            Pal.DrawBorder(g, r, s.BorderCol);
            TextRenderer.DrawText(g, text, f, r, fg, Pal.CenterMid);
            return x + w + U.Px(6);
        }

        private void DrawPreviewArea(Graphics g, Rectangle r, SkinPalette s)
        {
            Pal.Fill(g, r, s.PanelBg);
            Pal.DrawBorder(g, r, s.BorderCol);

            // 16:9 画面区
            int pw = r.Width - U.Px(16);
            int ph = r.Height - U.Px(16);
            if (pw < 10 || ph < 10) return;
            int w = pw, h = w * 9 / 16;
            if (h > ph) { h = ph; w = h * 16 / 9; }
            Rectangle video = new Rectangle(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            Pal.Fill(g, video, s.PreviewBg);
            Pal.DrawBorder(g, video, s.BorderCol);

            // 画面里的示意内容：先排好三行文字的位置，再决定中间是否还有空间放装饰图形。
            string title = "OBS Studio 界面预览";
            int maxTextW = video.Width - U.Px(12);
            if (maxTextW < U.Px(20)) return;

            int titleH = U.Px(24);
            Rectangle tr = new Rectangle(video.X + U.Px(6), video.Y + U.Px(5), maxTextW, titleH);
            Font tf = FitFont(g, title, 11.5, FontStyle.Bold, maxTextW, 8.5);
            TextRenderer.DrawText(g, title, tf, tr, s.TextCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // 两行示例文字：从长到短尝试文案，同一字号下两行都必须能完整放进画面宽度，否则换更短的版本。
            // 最小 7.5pt；短版本仍放不下时宁可按最小字号绘制并省略，也不让字形溢出画面。
            string[][] variants = new string[][]
            {
                new string[] { "0123456789  ABC abc  abcdefg  @#%&", "中文预览  ·  混音器  ·  转场动画  ·  配置文件" },
                new string[] { "0123456789  ABC abc  @#%&", "中文预览 · 混音器 · 转场动画 · 配置文件" },
                new string[] { "0123456789  ABC abc", "中文预览 · 混音器 · 转场动画" }
            };
            string sample = "";
            string sample2 = "";
            Font sf = F(7.5, FontStyle.Regular);
            for (int vi = 0; vi < variants.Length; vi++)
            {
                string a = variants[vi][0];
                string b = variants[vi][1];
                double pt = 9.0;
                while (pt >= 7.5)
                {
                    Font cand = F(pt, FontStyle.Regular);
                    if (TextRenderer.MeasureText(g, a, cand).Width <= maxTextW
                        && TextRenderer.MeasureText(g, b, cand).Width <= maxTextW)
                    {
                        sample = a;
                        sample2 = b;
                        sf = cand;
                        break;
                    }
                    pt -= 0.5;
                }
                if (sample.Length > 0) break;
            }
            if (sample.Length == 0)
            {
                sample = variants[variants.Length - 1][0];
                sample2 = variants[variants.Length - 1][1];
            }
            int sh = U.Px(19);
            Rectangle sr2 = new Rectangle(video.X + U.Px(6), video.Bottom - sh - U.Px(5), maxTextW, sh);
            Rectangle sr = new Rectangle(video.X + U.Px(6), sr2.Y - sh, maxTextW, sh);
            TextRenderer.DrawText(g, sample, sf, sr, s.TextCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, sample2, sf, sr2, s.MutedCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // 装饰图形只画在标题与示例文字之间的空白带里。
            int bandTop = tr.Bottom + U.Px(2);
            int bandBottom = sr.Top - U.Px(2);
            int band = bandBottom - bandTop;
            if (band >= U.Px(18))
            {
                int rad = Math.Min(video.Width / 7, band * 2 / 5);
                rad = Math.Min(rad, U.Px(26));
                if (rad >= U.Px(5))
                {
                    int cx = video.X + video.Width / 2;
                    int cy = bandTop + band / 2;
                    using (Pen p = new Pen(Color.FromArgb(60, s.TextCol)))
                        g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
                }
            }
        }

        /// <summary>在给定宽度内挑选能完整放下文本的最大字号（步进 0.5pt，最小到 minPt）。</summary>
        private Font FitFont(Graphics g, string text, double pt, FontStyle st, int maxWidth, double minPt)
        {
            Font f = F(pt, st);
            double cur = pt;
            while (cur > minPt)
            {
                if (TextRenderer.MeasureText(g, text, f).Width <= maxWidth) break;
                cur -= 0.5;
                f = F(cur, st);
            }
            return f;
        }

        private void DrawDock(Graphics g, Rectangle r, SkinPalette s, string title, string[] rows, int sel)
        {
            if (r.Width < U.Px(40) || r.Height < U.Px(40)) return;
            Pal.Fill(g, r, s.PanelBg);
            Pal.DrawBorder(g, r, s.BorderCol);

            int hh = U.Px(23);
            Rectangle head = new Rectangle(r.X, r.Y, r.Width, hh);
            Pal.Fill(g, head, s.HeaderBg);
            Pal.Fill(g, new Rectangle(head.X, head.Bottom - 1, head.Width, 1), s.BorderCol);
            Font hf = F(8.75, FontStyle.Bold);
            TextRenderer.DrawText(g, title, hf, new Rectangle(head.X, head.Y, head.Width, hh), s.TextCol, Pal.CenterMid);

            int rh = U.Px(22);
            int y = head.Bottom + U.Px(3);
            Font rf = F(8.75, FontStyle.Regular);
            for (int i = 0; i < rows.Length; i++)
            {
                if (y + rh > r.Bottom - U.Px(2)) break;
                Rectangle row = new Rectangle(r.X + U.Px(3), y, r.Width - U.Px(6), rh);
                if (i == sel)
                {
                    Pal.Fill(g, row, s.AccentCol);
                    Pal.DrawBorder(g, row, Color.FromArgb(90, s.AccentHoverCol));
                }
                TextRenderer.DrawText(g, rows[i], rf, new Rectangle(row.X + U.Px(7), row.Y, row.Width - U.Px(10), rh),
                    s.TextCol, Pal.LeftMid);
                y += rh;
            }
        }

        private void DrawMixer(Graphics g, Rectangle r, SkinPalette s)
        {
            if (r.Width < U.Px(40) || r.Height < U.Px(40)) return;
            Pal.Fill(g, r, s.PanelBg);
            Pal.DrawBorder(g, r, s.BorderCol);
            int hh = U.Px(23);
            Rectangle head = new Rectangle(r.X, r.Y, r.Width, hh);
            Pal.Fill(g, head, s.HeaderBg);
            Pal.Fill(g, new Rectangle(head.X, head.Bottom - 1, head.Width, 1), s.BorderCol);
            Font hf = F(8.75, FontStyle.Bold);
            TextRenderer.DrawText(g, "混音器", hf, new Rectangle(head.X, head.Y, head.Width, hh), s.TextCol, Pal.CenterMid);

            int y = head.Bottom + U.Px(5);
            int rowH = U.Px(24);
            string[] names = new string[] { "桌面音频", "麦克风/Aux" };
            double[] levels = new double[] { 0.68, 0.34 };
            Font rf = F(8.25, FontStyle.Regular);
            for (int i = 0; i < names.Length; i++)
            {
                if (y + rowH > r.Bottom - U.Px(3)) break;
                TextRenderer.DrawText(g, names[i], rf, new Rectangle(r.X + U.Px(8), y, U.Px(96), rowH), s.TextCol, Pal.LeftMid);
                int mx = r.X + U.Px(8) + U.Px(96);
                int mw = r.Right - mx - U.Px(10);
                int mh = U.Px(7);
                int my = y + (rowH - mh) / 2;
                if (mw > U.Px(10))
                {
                    Rectangle track = new Rectangle(mx, my, mw, mh);
                    Pal.Fill(g, track, Color.FromArgb(30, 30, 31));
                    int fw = (int)(mw * levels[i]);
                    Rectangle fill = new Rectangle(track.X, track.Y, fw, mh);
                    Pal.Fill(g, fill, s.AccentCol);
                    Pal.Fill(g, new Rectangle(fill.X, fill.Y, fill.Width, Math.Max(1, mh / 2)), s.AccentHoverCol);
                    Pal.DrawBorder(g, track, s.BorderCol);
                }
                y += rowH;
            }
        }
    }
}
