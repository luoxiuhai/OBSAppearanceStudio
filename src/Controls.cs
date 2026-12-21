using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    /// <summary>自绘列表中的一行（也可作为分组标题行）。</summary>
    internal sealed class Row
    {
        public string Title = "";
        public string Sub = "";
        public string Right = "";
        public string Badge = "";
        public Color BadgeColor = Pal.TextMuted;
        public string Data = "";
        public object Obj;
        public bool Header;
        public bool Disabled;
    }

    /// <summary>OBS Classic 风格自绘列表：悬停/选中/滚轮/键盘/细滚动条。</summary>
    internal sealed class CListBox : Control
    {
        private List<Row> _rows = new List<Row>();
        private int _sel = -1;
        private int _top;
        private int _hover = -1;
        public int RowDip = 56;
        public string EmptyText = "暂无内容";
        public event EventHandler SelectionChanged;
        public event EventHandler ItemActivated;

        public CListBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Pal.Panel;
            TabStop = true;
            Font = U.GetFont(9.75);
        }

        public List<Row> Rows { get { return _rows; } }

        public Row SelectedRow
        {
            get { return _sel >= 0 && _sel < _rows.Count ? _rows[_sel] : null; }
        }

        public int SelectedIndex
        {
            get { return _sel; }
        }

        /// <summary>重新填充行（不触发 SelectionChanged）。</summary>
        public void SetRows(List<Row> rows, int selectedIndex)
        {
            _rows = rows ?? new List<Row>();
            _sel = selectedIndex;
            if (_sel < 0 || _sel >= _rows.Count || _rows[_sel].Header || _rows[_sel].Disabled) _sel = -1;
            _hover = -1;
            _top = Math.Max(0, Math.Min(_top, MaxTop()));
            Invalidate();
        }

        public void SelectData(string data)
        {
            int idx = IndexOfData(data);
            if (idx == _sel) return;
            _sel = idx;
            if (_sel >= 0) EnsureVisible(_sel);
            Invalidate();
        }

        public int IndexOfData(string data)
        {
            for (int i = 0; i < _rows.Count; i++)
                if (!_rows[i].Header && string.Equals(_rows[i].Data, data, StringComparison.Ordinal)) return i;
            return -1;
        }

        private int RowPx(Row r) { return U.Px(r.Header ? 36 : RowDip); }

        private int TotalHeight()
        {
            int total = 0;
            for (int i = 0; i < _rows.Count; i++) total += RowPx(_rows[i]);
            return total;
        }

        private int MaxTop()
        {
            return Math.Max(0, TotalHeight() - Height);
        }

        private int ScrollBarWidth() { return TotalHeight() > Height ? U.Px(10) : 0; }

        private void SelectIndex(int i, bool user)
        {
            if (i < 0 || i >= _rows.Count || _rows[i].Header || _rows[i].Disabled) return;
            if (_sel == i) return;
            _sel = i;
            EnsureVisible(i);
            Invalidate();
            if (user && SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        private void EnsureVisible(int i)
        {
            if (i < 0 || i >= _rows.Count) return;
            int top = 0;
            for (int k = 0; k < i; k++) top += RowPx(_rows[k]);
            int bottom = top + RowPx(_rows[i]);
            if (top < _top) _top = top;
            else if (bottom > _top + Height) _top = bottom - Height;
            _top = Math.Max(0, Math.Min(_top, MaxTop()));
        }

        private int HitTest(int y)
        {
            int pos = -_top;
            for (int i = 0; i < _rows.Count; i++)
            {
                int h = RowPx(_rows[i]);
                if (y >= pos && y < pos + h) return i;
                pos += h;
            }
            return -1;
        }

        private bool RowSelectable(int i)
        {
            return i >= 0 && i < _rows.Count && !_rows[i].Header && !_rows[i].Disabled;
        }

        private int MoveSelectable(int from, int dir)
        {
            int i = from + dir;
            while (i >= 0 && i < _rows.Count && !RowSelectable(i)) i += dir;
            return i >= 0 && i < _rows.Count ? i : from;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Pal.Panel);
            int sb = ScrollBarWidth();
            int viewW = Width - sb;

            if (_rows.Count == 0)
            {
                TextRenderer.DrawText(g, EmptyText, U.GetFont(9.75), new Rectangle(U.Px(24), 0, Width - U.Px(48), Height),
                    Pal.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                Pal.DrawBorder(g, new Rectangle(0, 0, Width, Height), Pal.PanelHead);
                return;
            }

            GraphicsState state = g.Save();
            g.SetClip(new Rectangle(0, 0, viewW, Height), CombineMode.Intersect);
            int y = -_top;
            for (int i = 0; i < _rows.Count; i++)
            {
                Row r = _rows[i];
                int h = RowPx(r);
                Rectangle rect = new Rectangle(0, y, viewW, h);
                y += h;
                if (rect.Bottom < 0) continue;
                if (rect.Top > Height) break;
                if (r.Header)
                {
                    Pal.Fill(g, new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), Pal.TitleBar);
                    Pal.Fill(g, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), Pal.Border);
                    TextRenderer.DrawText(g, r.Title, U.GetFont(8.75, FontStyle.Bold),
                        new Rectangle(U.Px(14), rect.Y, rect.Width - U.Px(28), rect.Height), Pal.TextMuted, Pal.LeftMid);
                    continue;
                }
                bool selected = i == _sel;
                bool hover = i == _hover && !r.Disabled;
                if (selected)
                {
                    Pal.Fill(g, rect, Pal.Accent);
                    Pal.Fill(g, new Rectangle(rect.X, rect.Y, U.Px(3), rect.Height), Color.FromArgb(78, 150, 220));
                }
                else if (hover)
                {
                    Pal.Fill(g, rect, Pal.HoverRow);
                }
                // 行分隔线
                if (!selected)
                    Pal.Fill(g, new Rectangle(rect.X + U.Px(14), rect.Bottom - 1, rect.Width - U.Px(28), 1),
                        Color.FromArgb(44, 43, 44));

                int left = U.Px(16);
                int right = rect.Right - U.Px(14);
                Color titleCol = r.Disabled ? Pal.TextDim : Pal.Text;
                Color subCol = r.Disabled ? Color.FromArgb(92, 92, 92) : (selected ? Color.FromArgb(200, 214, 230) : Pal.TextMuted);

                int badgeW = 0;
                if (!string.IsNullOrEmpty(r.Badge))
                {
                    Font bf = U.GetFont(8.25, FontStyle.Bold);
                    Size bs = TextRenderer.MeasureText(g, r.Badge, bf);
                    badgeW = bs.Width + U.Px(12);
                    int bh = U.Px(21);
                    Rectangle br = new Rectangle(right - badgeW, rect.Y + (h - bh) / 2, badgeW, bh);
                    Color bc = r.Disabled ? Pal.TextDim : r.BadgeColor;
                    using (SolidBrush fb = new SolidBrush(Color.FromArgb(28, bc)))
                        g.FillRectangle(fb, br);
                    Pal.DrawBorder(g, br, Color.FromArgb(150, bc));
                    TextRenderer.DrawText(g, r.Badge, bf, br, bc, Pal.CenterMid);
                    right -= badgeW + U.Px(10);
                }

                bool hasSub = !string.IsNullOrEmpty(r.Sub);
                if (!string.IsNullOrEmpty(r.Right))
                {
                    Font rf = U.GetFont(8.75);
                    Size rs = TextRenderer.MeasureText(g, r.Right, rf);
                    int rw = Math.Min(rs.Width + 2, Math.Max(U.Px(20), right - left - U.Px(80)));
                    if (rw > 0 && right - left > U.Px(100))
                    {
                        TextRenderer.DrawText(g, r.Right, rf, new Rectangle(right - rw, rect.Y, rw, rect.Height), subCol,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                        right -= rw + U.Px(10);
                    }
                }

                Font tf = U.GetFont(10, selected ? FontStyle.Bold : FontStyle.Regular);
                Font sf = U.GetFont(8.75);
                if (hasSub)
                {
                    int th = U.Px(21);
                    int sh = U.Px(18);
                    int gap = U.Px(1);
                    int ty = rect.Y + (rect.Height - (th + sh + gap)) / 2;
                    Rectangle tr = new Rectangle(left, ty, Math.Max(U.Px(10), right - left), th);
                    Rectangle sr = new Rectangle(left, ty + th + gap, Math.Max(U.Px(10), right - left), sh);
                    TextRenderer.DrawText(g, r.Title, tf, tr, titleCol, Pal.LeftMid);
                    TextRenderer.DrawText(g, r.Sub, sf, sr, subCol, Pal.LeftMid);
                }
                else
                {
                    Rectangle tr = new Rectangle(left, rect.Y, Math.Max(U.Px(10), right - left), rect.Height);
                    TextRenderer.DrawText(g, r.Title, tf, tr, titleCol, Pal.LeftMid);
                }
            }
            g.Restore(state);

            // 滚动条
            if (sb > 0)
            {
                Rectangle track = new Rectangle(Width - sb, 0, sb, Height);
                Pal.Fill(g, track, Color.FromArgb(26, 25, 26));
                int total = TotalHeight();
                int thumbH = Math.Max(U.Px(28), (int)((long)Height * Height / Math.Max(1, total)));
                thumbH = Math.Min(Height, thumbH);
                int maxT = Math.Max(1, MaxTop());
                int thumbY = (int)((long)(Height - thumbH) * _top / maxT);
                Rectangle thumb = new Rectangle(Width - sb + U.Px(2), thumbY + U.Px(2), sb - U.Px(4), Math.Max(U.Px(8), thumbH - U.Px(4)));
                Pal.Fill(g, thumb, Color.FromArgb(105, 104, 105));
                Pal.Fill(g, new Rectangle(thumb.X, thumb.Y, thumb.Width, 1), Color.FromArgb(140, 139, 140));
            }
            Pal.DrawBorder(g, new Rectangle(0, 0, Width, Height), Pal.PanelHead);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Y);
            int newHover = RowSelectable(hit) && e.X < Width - ScrollBarWidth() ? hit : -1;
            if (newHover != _hover)
            {
                _hover = newHover;
                Cursor = newHover >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTest(e.Y);
            if (!RowSelectable(hit)) return;
            bool same = hit == _sel;
            SelectIndex(hit, true);
            if (e.Clicks >= 2 && same && ItemActivated != null) ItemActivated(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int delta = -e.Delta * U.Px(RowDip) * 3 / 360;   // 每格约 3 行
            if (delta == 0) delta = e.Delta > 0 ? -U.Px(RowDip) : U.Px(RowDip);
            int nt = Math.Max(0, Math.Min(MaxTop(), _top + delta));
            if (nt != _top) { _top = nt; _hover = -1; Invalidate(); }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Up || k == Keys.Down || k == Keys.Home || k == Keys.End || k == Keys.PageUp || k == Keys.PageDown) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_rows.Count == 0) return;
            if (e.KeyCode == Keys.Enter)
            {
                if (_sel >= 0 && ItemActivated != null) ItemActivated(this, EventArgs.Empty);
                e.Handled = true;
                return;
            }
            int target = _sel;
            if (e.KeyCode == Keys.Down) target = MoveSelectable(_sel < 0 ? -1 : _sel, 1);
            else if (e.KeyCode == Keys.Up) target = _sel < 0 ? MoveSelectable(_rows.Count, -1) : MoveSelectable(_sel, -1);
            else if (e.KeyCode == Keys.PageDown) { int n = Math.Max(1, Height / U.Px(RowDip) - 1); for (int i = 0; i < n; i++) target = MoveSelectable(target < 0 ? -1 : target, 1); }
            else if (e.KeyCode == Keys.PageUp) { int n = Math.Max(1, Height / U.Px(RowDip) - 1); for (int i = 0; i < n; i++) target = MoveSelectable(target < 0 ? _rows.Count : target, -1); }
            else if (e.KeyCode == Keys.Home) target = MoveSelectable(-1, 1);
            else if (e.KeyCode == Keys.End) target = MoveSelectable(_rows.Count, -1);
            else return;
            SelectIndex(target, true);
            e.Handled = true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _top = Math.Max(0, Math.Min(_top, MaxTop()));
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); if (_hover != -1) { _hover = -1; } Invalidate(); }
    }

    internal enum CButtonKind { Normal, Accent }

    /// <summary>OBS Classic 风格纯色直角按钮。</summary>
    internal sealed class CButton : Control
    {
        private bool _hover, _down;
        public CButtonKind Kind = CButtonKind.Normal;

        public CButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Pal.Win;
            ForeColor = Pal.Text;
            Font = U.GetFont(9.75, FontStyle.Bold);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { Focus(); _down = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (_down) { _down = false; Invalidate(); } }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); _hover = false; _down = false; Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (!Enabled) return;
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color bg, border, fg;
            if (!Enabled)
            {
                bg = Kind == CButtonKind.Accent ? Color.FromArgb(48, 56, 64) : Pal.PanelHead;
                border = Color.FromArgb(72, 72, 73);
                fg = Pal.TextDim;
            }
            else if (Kind == CButtonKind.Accent)
            {
                bg = _down ? Color.FromArgb(19, 40, 58) : (_hover ? Pal.AccentHover : Pal.Accent);
                border = _hover ? Color.FromArgb(96, 156, 214) : Color.FromArgb(64, 118, 166);
                fg = Pal.Text;
            }
            else
            {
                bg = _down ? Pal.PanelHead : (_hover ? Pal.ControlHover : Pal.Control);
                border = _hover ? Color.FromArgb(130, 130, 130) : Pal.BorderLight;
                fg = Pal.Text;
            }
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            Pal.Fill(g, r, bg);
            // OBS 方按钮的细微高光边
            Pal.Fill(g, new Rectangle(1, 1, Width - 2, 1), Color.FromArgb(Enabled ? (Kind == CButtonKind.Accent ? 28 : 24) : 10, 255, 255, 255));
            Pal.DrawBorder(g, r, border);
            if (Focused && Enabled && ShowFocusCues)
            {
                Rectangle fr = new Rectangle(U.Px(3), U.Px(3), Width - U.Px(6) - 1, Height - U.Px(6) - 1);
                using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255)))
                {
                    p.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(p, fr.X, fr.Y, fr.Width - 1, fr.Height - 1);
                }
            }
            TextRenderer.DrawText(g, Text, Font, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class FlatProgressBar : Control
    {
        private double _value;
        public double Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(1, value)); Invalidate(); }
        }

        public FlatProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            Pal.Fill(g, r, Color.FromArgb(22, 22, 23));
            int w = (int)Math.Round((Width - 2) * _value);
            if (w > 0)
            {
                Rectangle fill = new Rectangle(1, 1, w, Height - 2);
                Pal.Fill(g, fill, Color.FromArgb(64, 128, 190));
                Pal.Fill(g, new Rectangle(fill.X, fill.Y, fill.Width, Math.Max(1, fill.Height / 3)), Color.FromArgb(104, 164, 218));
            }
            Pal.DrawBorder(g, r, Pal.PanelHead);
        }
    }

    /// <summary>顶部经典菜单条（自绘文字项，点击弹出下拉菜单）。</summary>
    internal sealed class MenuBar : Control
    {
        public static readonly string[] Items = new string[] { "文件", "工具", "帮助" };
        private int _hot = -1;
        private int _open = -1;
        private int[] _left = new int[3];
        private int[] _right = new int[3];
        public event EventHandler<EventArgs> ItemChosen;
        public event EventHandler Closed;

        public MenuBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.TitleBar;
            Height = U.Px(32);
        }

        public int ItemLeft(int i) { return i >= 0 && i < _left.Length ? _left[i] : 0; }

        public void SetOpen(int i)
        {
            _open = i;
            Invalidate();
        }

        public void NotifyClosed()
        {
            _open = -1;
            _hot = -1;
            Invalidate();
        }

        private void LayoutItems(Graphics g)
        {
            Font f = U.GetFont(9.75);
            int x = U.Px(12);
            for (int i = 0; i < Items.Length; i++)
            {
                Size s = TextRenderer.MeasureText(g, Items[i], f);
                int w = s.Width + U.Px(22);
                _left[i] = x;
                _right[i] = x + w;
                x += w;
            }
        }

        private int Hit(int x)
        {
            for (int i = 0; i < Items.Length; i++) if (x >= _left[i] && x < _right[i]) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            LayoutItems(g);
            g.Clear(Pal.TitleBar);
            Pal.Fill(g, new Rectangle(0, Height - 1, Width, 1), Pal.Border);
            Font f = U.GetFont(9.75);
            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle r = new Rectangle(_left[i], 0, _right[i] - _left[i], Height - 1);
                if (i == _open) Pal.Fill(g, r, Pal.Accent);
                else if (i == _hot) Pal.Fill(g, r, Pal.PanelHead);
                TextRenderer.DrawText(g, Items[i], f, r, Pal.Text, Pal.CenterMid);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = Hit(e.X);
            if (hit != _hot) { _hot = hit; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_open < 0 && _hot != -1) { _hot = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = Hit(e.X);
            if (hit >= 0 && ItemChosen != null) ItemChosen(this, new MenuHitArgs(hit));   // 由窗体决定弹出哪个菜单
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Height = U.Px(32); }
    }

    internal sealed class MenuHitArgs : EventArgs
    {
        public int Index;
        public MenuHitArgs(int index) { Index = index; }
    }

    /// <summary>顶部品牌区：应用名、副标题与 OBS 状态徽标。</summary>
    internal sealed class HeaderBar : Control
    {
        public string ObsVersion = "";
        public bool ObsFound;
        public bool ObsRunning;

        public HeaderBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Win;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Pal.Win);
            int h = Height;
            // 左侧标志方块
            Rectangle mark = new Rectangle(U.Px(22), (h - U.Px(44)) / 2, U.Px(44), U.Px(44));
            Pal.Fill(g, mark, Pal.Accent);
            Pal.Fill(g, new Rectangle(mark.X, mark.Y, mark.Width, U.Px(2)), Color.FromArgb(84, 150, 214));
            Pal.DrawBorder(g, mark, Color.FromArgb(64, 118, 166));
            TextRenderer.DrawText(g, "Aa", U.GetFont(15, FontStyle.Bold), mark, Pal.Text, Pal.CenterMid);

            int tx = U.Px(80);
            TextRenderer.DrawText(g, "OBS 外观工作台", U.GetFont(15.5, FontStyle.Bold),
                new Rectangle(tx, U.Px(12), U.Px(430), U.Px(32)), Pal.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "OBS Appearance Studio  ·  更换界面字体与皮肤  ·  自动备份，随时还原", U.GetFont(9),
                new Rectangle(tx, U.Px(42), U.Px(620), U.Px(22)), Pal.TextMuted, Pal.LeftMid);

            // 右侧 OBS 状态徽标
            string badge;
            Color dot;
            if (!ObsFound) { badge = "未检测到 OBS Studio"; dot = Pal.Danger; }
            else if (ObsRunning) { badge = "OBS " + ObsVersion + " · 正在运行"; dot = Pal.Warn; }
            else { badge = "OBS " + ObsVersion + " · 已就绪（未运行）"; dot = Pal.Ok; }
            Font bf = U.GetFont(9.25, FontStyle.Bold);
            Size bs = TextRenderer.MeasureText(g, badge, bf);
            int bw = bs.Width + U.Px(44);
            int bh = U.Px(30);
            int bx = Width - U.Px(24) - bw;
            Rectangle br = new Rectangle(bx, (h - bh) / 2, bw, bh);
            Pal.Fill(g, br, Pal.Panel);
            Pal.DrawBorder(g, br, Pal.PanelHead);
            using (SolidBrush db = new SolidBrush(dot))
                g.FillEllipse(db, br.X + U.Px(14), br.Y + br.Height / 2 - U.Px(4), U.Px(8), U.Px(8));
            TextRenderer.DrawText(g, badge, bf, new Rectangle(br.X + U.Px(30), br.Y, bw - U.Px(36), bh), Pal.Text, Pal.LeftMid);

            Pal.Fill(g, new Rectangle(0, h - 1, Width, 1), Pal.Border);
        }
    }
}
