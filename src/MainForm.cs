using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    /// <summary>OBS 外观工作台主窗口：自绘 OBS Classic 风格界面。</summary>
    internal sealed partial class MainForm : Form
    {
        // ---------- 配色常量（自绘界面统一使用 Pal） ----------
        private ObsInfo _obs;
        private State _state;
        private List<ThemeInfo> _themes = new List<ThemeInfo>();
        private readonly Downloader _downloader = new Downloader();

        // 选择状态
        private string _fontFamily = "";        // 待应用 / 预览的字体族（空 = 使用皮肤默认字体）
        private string _fontDisplay = "";
        private string _skinId = Catalog.DefaultSkinId;
        private bool _skinChosenByUser;
        private string _fontSource = "default"; // default / online / system

        // 页面与控件
        private int _page;
        private readonly string[] _navNames = new string[] { "概览", "界面字体", "界面皮肤", "在线资源", "已安装与还原", "关于" };
        private Rectangle[] _navRects = new Rectangle[6];
        private int _navHot = -1;
        private HeaderBar _header;
        private MenuBar _menuBar;
        private Panel _content;
        private readonly List<Panel> _pages = new List<Panel>();
        private PreviewPanel _pvOverview, _pvFont, _pvSkin;
        private Panel _statusBar;
        private string _statusText = "就绪";

        // 概览
        private Label _ovObs, _ovIni, _ovTheme, _ovState;
        private CButton _ovApply, _ovRestore;

        // 字体页
        private CListBox _fontList;
        private TextBox _fontSearch;
        private Label _fontDetailName, _fontDetailMeta, _fontDetailNote, _fontStateLabel;
        private CButton _fontApply, _fontClear;
        private string _fontFilter = "";
        private List<string> _systemFamilies = new List<string>();

        // 皮肤页
        private CListBox _skinList;
        private Label _skinDetailName, _skinDetailMeta, _skinDetailNote, _skinStateLabel;
        private CButton _skinApply, _skinReset;
        private string _skinFilter = "all";

        // 在线页
        private CListBox _onlineFontList, _onlineSkinList;
        private Label _onlineFontName, _onlineFontMeta, _onlineFontDesc, _onlineFontNote, _onlineFontStatus;
        private Label _onlineSkinName, _onlineSkinMeta, _onlineSkinDesc, _onlineSkinStatus;
        private CButton _onlineFontBtn, _onlineSkinBtn, _onlineCancel;
        private FlatProgressBar _onlineProgress;
        private int _onlineFontSel = -1, _onlineSkinSel = -1;
        private volatile bool _cancelRequested;
        private volatile bool _busy;
        private string _busyKind = "";

        // 已安装与还原页
        private CListBox _instList, _histList;
        private Label _instSummary;
        private CButton _instRestore, _instRescan;

        // 关于页
        private TextBox _aboutBox;

        public MainForm()
        {
            U.InitDpi();
            _obs = ObsLocator.Locate();
            _state = State.Load();
            _themes = ThemeScanner.Scan(_obs);
            _systemFamilies = FontCatalog.InstalledFamilies();
            InitializeWindow();
            BuildUi();
            ApplyHeaderState();
            RefreshAll(true);
            Page = 0;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;   // WS_EX_COMPOSITED：减少重绘闪烁
                return cp;
            }
        }

        private void InitializeWindow()
        {
            Text = "OBS 外观工作台";
            Font = U.GetFont(9.75);
            BackColor = Pal.Win;
            ForeColor = Pal.Text;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(U.Px(1220), U.Px(780));
            MinimumSize = Size;
            DoubleBuffered = true;
            KeyPreview = true;
            Icon = AppIcon.Create();
            try { AutoScaleDimensions = new SizeF(96f, 96f); } catch { }
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        // =====================================================================
        //  界面搭建
        // =====================================================================

        private CButton MakeButton(string text, int x, int y, int w, int h, CButtonKind kind, EventHandler click)
        {
            CButton b = new CButton();
            b.Text = text;
            b.Kind = kind;
            // 调用方传入的坐标已经是像素（均以 U.Px(...) 换算），这里直接使用，不能再缩放一次。
            b.Bounds = new Rectangle(x, y, w, h);
            if (click != null) b.Click += click;
            return b;
        }

        private Label MakeLabel(string text, float pt, Color col, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = U.GetFont(pt, bold ? FontStyle.Bold : FontStyle.Regular);
            l.ForeColor = col;
            l.BackColor = Color.Transparent;
            l.AutoSize = false;
            l.UseMnemonic = false;
            return l;
        }

        private Panel MakePanel()
        {
            Panel p = new Panel();
            p.BackColor = Pal.Win;
            p.Margin = Padding.Empty;
            return p;
        }

        private void BuildUi()
        {
            _header = new HeaderBar();
            _header.Bounds = new Rectangle(0, 0, ClientSize.Width, U.Px(76));
            _header.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_header);

            _menuBar = new MenuBar();
            _menuBar.Location = new Point(0, U.Px(76));
            _menuBar.Width = ClientSize.Width;
            _menuBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _menuBar.ItemChosen += OnMenuChosen;
            Controls.Add(_menuBar);

            // 内容区域（位于左侧导航栏右边）
            _content = new Panel();
            _content.Location = new Point(U.Px(181), U.Px(108));
            _content.Width = ClientSize.Width - U.Px(181);
            _content.Height = U.Px(640);
            _content.BackColor = Pal.Win;
            _content.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_content);

            BuildOverview();
            BuildFonts();
            BuildSkins();
            BuildOnline();
            BuildInstalled();
            BuildAbout();
            foreach (Panel p in _pages)
            {
                p.Bounds = new Rectangle(0, 0, _content.Width, _content.Height);
                p.BackColor = Pal.Win;
                p.Visible = false;
                _content.Controls.Add(p);
            }

            // 状态栏
            _statusBar = new Panel();
            _statusBar.BackColor = Pal.TitleBar;
            _statusBar.Bounds = new Rectangle(0, ClientSize.Height - U.Px(30), ClientSize.Width, U.Px(30));
            _statusBar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _statusBar.Paint += delegate(object s, PaintEventArgs e)
            {
                Pal.Fill(e.Graphics, new Rectangle(0, 0, _statusBar.Width, 1), Pal.Border);
                Pal.Fill(e.Graphics, new Rectangle(0, 1, _statusBar.Width, _statusBar.Height - 1), Color.FromArgb(46, 45, 46));
                TextRenderer.DrawText(e.Graphics, _statusText, U.GetFont(8.75), new Rectangle(U.Px(16), 0, _statusBar.Width - U.Px(500), _statusBar.Height),
                    Pal.TextMuted, Pal.LeftMid);
                TextRenderer.DrawText(e.Graphics, "OBS Appearance Studio " + Catalog.AppVersion + "  ·  所有更改均先备份，可一键还原", U.GetFont(8.75),
                    new Rectangle(_statusBar.Width - U.Px(446), 0, U.Px(430), _statusBar.Height), Pal.TextMuted, Pal.RightMid);
            };
            Controls.Add(_statusBar);
        }

        private void SetStatus(string text)
        {
            _statusText = text;
            if (_statusBar != null) _statusBar.Invalidate();
        }

        private void OnMenuChosen(object sender, EventArgs e)
        {
            MenuHitArgs a = e as MenuHitArgs;
            if (a == null) return;
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Renderer = new ToolStripProfessionalRenderer(new ClassicColorTable());
            cm.Font = U.GetFont(9.5);
            cm.BackColor = Pal.Panel;
            cm.ForeColor = Pal.Text;
            if (a.Index == 0)
            {
                cm.Items.Add("重新检测 OBS", null, delegate { Rescan(true); });
                cm.Items.Add("打开 OBS 用户配置目录", null, delegate { OpenShell(_obs.ConfigDir); });
                cm.Items.Add("打开备份目录", null, delegate { OpenShell(_obs.BackupsDir); });
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add("退出", null, delegate { Close(); });
            }
            else if (a.Index == 1)
            {
                cm.Items.Add("刷新全部状态", null, delegate { Rescan(true); });
                cm.Items.Add("打开本工具数据目录", null, delegate { OpenShell(U.DataDir); });
                cm.Items.Add("打开下载缓存目录", null, delegate { OpenShell(_downloader.CacheDir); });
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add("重置为 OBS 默认外观（在预览中）", null, delegate { ResetSelection(); });
            }
            else
            {
                cm.Items.Add("关于 OBS 外观工作台", null, delegate { Page = 5; });
                cm.Items.Add("资源许可与来源", null, delegate { Page = 5; });
                cm.Items.Add("查看运行日志", null, delegate { string lg = Path.Combine(U.DataDir, "app.log"); if (File.Exists(lg)) OpenShell(lg); else ShowInfo("暂无运行日志。"); });
            }
            MenuBar bar = sender as MenuBar;
            if (bar != null) bar.SetOpen(a.Index);
            cm.Closed += delegate { if (bar != null) bar.NotifyClosed(); };
            cm.Show(_menuBar, new Point(_menuBar.ItemLeft(a.Index), _menuBar.Height));
        }

        private sealed class ClassicColorTable : ProfessionalColorTable
        {
            public override Color MenuItemSelected { get { return Pal.Accent; } }
            public override Color MenuItemSelectedGradientBegin { get { return Pal.Accent; } }
            public override Color MenuItemSelectedGradientEnd { get { return Pal.Accent; } }
            public override Color MenuItemBorder { get { return Pal.Accent; } }
            public override Color ToolStripDropDownBackground { get { return Pal.Panel; } }
            public override Color ImageMarginGradientBegin { get { return Pal.Panel; } }
            public override Color ImageMarginGradientMiddle { get { return Pal.Panel; } }
            public override Color ImageMarginGradientEnd { get { return Pal.Panel; } }
            public override Color MenuBorder { get { return Pal.BorderLight; } }
            public override Color SeparatorDark { get { return Color.FromArgb(62, 62, 62); } }
            public override Color SeparatorLight { get { return Color.FromArgb(62, 62, 62); } }
        }

        // =====================================================================
        //  导航（自绘左侧栏）
        // =====================================================================

        public int Page
        {
            get { return _page; }
            set
            {
                if (value < 0 || value >= _pages.Count) return;
                _page = value;
                for (int i = 0; i < _pages.Count; i++) _pages[i].Visible = i == value;
                Invalidate();
                if (value == 3) RefreshOnlineStatus();
                if (value == 4) RefreshInstalled();
                if (value == 0) RefreshOverviewLabels();
                // 切换页面时重绘所有预览：字体/皮肤相关缓存可能在别的页面操作后发生了变化。
                RefreshPreviewPanels();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            // 左侧导航栏底（内容面板从 x=181 开始，因此这里绘制的是未被遮挡的整列）
            int navTop = _content.Top;
            int navBottom = _content.Bottom;
            Pal.Fill(g, new Rectangle(0, navTop, U.Px(180), navBottom - navTop), Pal.TitleBar);
            Pal.Fill(g, new Rectangle(U.Px(180), navTop, 1, navBottom - navTop), Pal.Border);

            int y = navTop + U.Px(22);
            Font nf = U.GetFont(10.25, FontStyle.Bold);
            for (int i = 0; i < _navNames.Length; i++)
            {
                Rectangle r = new Rectangle(U.Px(10), y, U.Px(162), U.Px(42));
                _navRects[i] = r;
                if (i == _page)
                {
                    Pal.Fill(g, r, Pal.Accent);
                    Pal.Fill(g, new Rectangle(r.X, r.Y, U.Px(3), r.Height), Color.FromArgb(84, 150, 214));
                }
                else if (i == _navHot)
                {
                    Pal.Fill(g, r, Pal.PanelHead);
                }
                Rectangle dot = new Rectangle(r.X + U.Px(12), r.Y + r.Height / 2 - U.Px(4), U.Px(8), U.Px(8));
                using (SolidBrush b = new SolidBrush(i == _page ? Color.FromArgb(150, 200, 244) : Pal.TextDim))
                    g.FillEllipse(b, dot);
                TextRenderer.DrawText(g, _navNames[i], nf, new Rectangle(r.X + U.Px(30), r.Y, r.Width - U.Px(36), r.Height),
                    i == _page ? Pal.Text : Pal.TextMuted, Pal.LeftMid);
                y += U.Px(46);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = NavHit(e.Location);
            if (hit != _navHot) { _navHot = hit; Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_navHot != -1) { _navHot = -1; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int hit = NavHit(e.Location);
                if (hit >= 0) { Page = hit; Invalidate(); }
            }
        }

        private int NavHit(Point p)
        {
            for (int i = 0; i < _navRects.Length; i++) if (_navRects[i].Contains(p)) return i;
            return -1;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F5) { Rescan(true); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.Tab)
            {
                int n = _pages.Count;
                int start = _page;
                for (int i = 1; i <= n; i++) { int cand = (start + (e.Shift ? n - i : i)) % n; if (cand != 3 || !_busy) { Page = cand; break; } }
                e.Handled = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy)
            {
                if (MessageBox.Show(this, "正在下载或安装资源，确定要退出吗？未完成的下载会在下次重试时续传。", "退出确认",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                _cancelRequested = true;
            }
            base.OnFormClosing(e);
        }

        // =====================================================================
        //  通用辅助
        // =====================================================================

        private void ShowInfo(string text)
        {
            MessageBox.Show(this, text, "OBS 外观工作台", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowError(string text)
        {
            U.Log("界面错误：" + text);
            MessageBox.Show(this, text, "出现问题", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void OpenShell(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return;
                if (File.Exists(path)) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(path)) System.Diagnostics.Process.Start("explorer.exe", "\"" + path + "\"");
                else ShowInfo("路径尚不存在（首次使用后才会创建）：\n" + path);
            }
            catch (Exception ex) { ShowError("无法打开：" + ex.Message); }
        }

        private void SetBusyCursor(bool busy)
        {
            try { Cursor = busy ? Cursors.WaitCursor : Cursors.Default; } catch { }
        }

        /// <summary>重新检测 OBS、主题与状态，不弹框。</summary>
        /// <summary>把已探测到的 OBS 状态同步到标题栏徽标。</summary>
        private void ApplyHeaderState()
        {
            if (_header == null || _obs == null) return;
            _header.ObsFound = _obs.Found;
            _header.ObsRunning = _obs.Running;
            _header.ObsVersion = string.IsNullOrEmpty(_obs.Version) ? "" : _obs.Version;
            _header.Invalidate();
        }

        private void Rescan(bool notify)
        {
            try
            {
                bool wasRunning = _obs != null && _obs.Running;
                _obs = ObsLocator.Locate();
                _state = State.Load();
                _themes = ThemeScanner.Scan(_obs);
                _systemFamilies = FontCatalog.InstalledFamilies();
                ApplyHeaderState();
                RefreshAll(false);
                if (notify)
                {
                    SetStatus("已重新检测：" + (_obs.Found ? "OBS " + _obs.Version : "未检测到 OBS") + "，主题 " + _themes.Count + " 个，系统字体 " + _systemFamilies.Count + " 个");
                    if (wasRunning != _obs.Running) ShowInfo(_obs.Running ? "检测到 OBS 正在运行。应用外观后请手动重启 OBS 使其生效。" : "OBS 当前未运行。");
                }
            }
            catch (Exception ex) { ShowError("刷新失败：" + ex.Message); }
        }

        private void RefreshAll(bool initial)
        {
            try
            {
                if (!initial && _skinChosenByUser) { }
                RefreshOverviewLabels();
                RefreshFontRows(initial);
                RefreshSkinRows(initial);
                RefreshOnlineRows();
                RefreshInstalled();
            }
            catch (Exception ex) { Util.Log("RefreshAll: " + ex); }
        }
    }
}
