using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  在线资源页
        // =====================================================================

        private void BuildOnline()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            Label cap = MakeLabel("在线资源", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(300), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("只收录可商用 / 开源授权的字体与皮肤；下载后按内置 SHA256 校验，通过才会安装。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(900), U.Px(22));
            p.Controls.Add(sub);

            // ---------- 左列：两个列表 ----------
            Label lf = MakeLabel("开源字体（SIL OFL 1.1）", 9.25f, Pal.TextMuted, true);
            lf.Bounds = new Rectangle(U.Px(24), U.Px(78), U.Px(400), U.Px(20));
            p.Controls.Add(lf);

            _onlineFontList = new CListBox();
            _onlineFontList.Bounds = new Rectangle(U.Px(24), U.Px(100), U.Px(470), U.Px(190));
            _onlineFontList.RowDip = 52;
            _onlineFontList.EmptyText = "资源列表为空。";
            _onlineFontList.SelectionChanged += delegate { OnOnlineFontSelected(); };
            _onlineFontList.ItemActivated += delegate { StartOnlineFontInstall(); };
            p.Controls.Add(_onlineFontList);

            Label ls = MakeLabel("开源皮肤（MIT）", 9.25f, Pal.TextMuted, true);
            ls.Bounds = new Rectangle(U.Px(24), U.Px(298), U.Px(400), U.Px(20));
            p.Controls.Add(ls);

            _onlineSkinList = new CListBox();
            // 170 = 3 行 × 52 DIP + 列表内边距；当前目录只有 1 款在线皮肤，其余空间留白属正常。
            _onlineSkinList.Bounds = new Rectangle(U.Px(24), U.Px(320), U.Px(470), U.Px(118));
            _onlineSkinList.RowDip = 52;
            _onlineSkinList.EmptyText = "暂无在线皮肤。";
            _onlineSkinList.SelectionChanged += delegate { OnOnlineSkinSelected(); };
            _onlineSkinList.ItemActivated += delegate { StartOnlineSkinInstall(); };
            p.Controls.Add(_onlineSkinList);

            _onlineProgress = new FlatProgressBar();
            _onlineProgress.Bounds = new Rectangle(U.Px(24), U.Px(446), U.Px(470), U.Px(10));
            p.Controls.Add(_onlineProgress);

            _onlineFontStatus = MakeLabel("选择条目后可下载并安装；下载过程可随时取消。", 8.75f, Pal.TextMuted, false);
            _onlineFontStatus.Bounds = new Rectangle(U.Px(24), U.Px(462), U.Px(470), U.Px(44));
            _onlineFontStatus.AutoEllipsis = false;
            p.Controls.Add(_onlineFontStatus);

            // 信息条改为固定两行文案（标题一行 + 正文一行），不再依赖 WordBreak 的换行余量。
            p.Controls.Add(MakeInfoStrip(U.Px(24), U.Px(512), U.Px(470), U.Px(66), "i", "许可与安全",
                "仅收录开放许可的字体/皮肤；字体装到当前用户，皮肤装到用户主题目录，均可卸载。", Pal.Ok));

            // ---------- 右列：字体详情 ----------
            Panel fcard = MakeCard(p, U.Px(516), U.Px(80), U.Px(500), U.Px(186), "字体详情");
            _onlineFontName = MakeLabel("", 13.5f, Pal.Text, true);
            _onlineFontName.Bounds = new Rectangle(U.Px(16), U.Px(40), U.Px(468), U.Px(28));
            _onlineFontName.AutoEllipsis = true;
            fcard.Controls.Add(_onlineFontName);
            _onlineFontMeta = MakeLabel("", 8.75f, Pal.TextMuted, false);
            _onlineFontMeta.Bounds = new Rectangle(U.Px(16), U.Px(70), U.Px(468), U.Px(20));
            _onlineFontMeta.AutoEllipsis = true;
            fcard.Controls.Add(_onlineFontMeta);
            _onlineFontDesc = MakeLabel("", 9f, Pal.TextMuted, false);
            _onlineFontDesc.Bounds = new Rectangle(U.Px(16), U.Px(94), U.Px(468), U.Px(44));
            fcard.Controls.Add(_onlineFontDesc);
            _onlineFontNote = MakeLabel("", 8.75f, Pal.TextDim, false);
            _onlineFontNote.Bounds = new Rectangle(U.Px(16), U.Px(140), U.Px(468), U.Px(36));
            fcard.Controls.Add(_onlineFontNote);

            _onlineFontBtn = MakeButton("下载并安装字体", U.Px(516), U.Px(272), U.Px(240), U.Px(34), CButtonKind.Accent,
                delegate { StartOnlineFontInstall(); });
            p.Controls.Add(_onlineFontBtn);
            _onlineCancel = MakeButton("取消下载", U.Px(776), U.Px(272), U.Px(240), U.Px(34), CButtonKind.Normal,
                delegate { CancelOnline(); });
            _onlineCancel.Enabled = false;
            p.Controls.Add(_onlineCancel);

            // ---------- 右列：皮肤详情 ----------
            Panel scard = MakeCard(p, U.Px(516), U.Px(316), U.Px(500), U.Px(152), "皮肤详情");
            _onlineSkinName = MakeLabel("", 13.5f, Pal.Text, true);
            _onlineSkinName.Bounds = new Rectangle(U.Px(16), U.Px(40), U.Px(468), U.Px(28));
            _onlineSkinName.AutoEllipsis = true;
            scard.Controls.Add(_onlineSkinName);
            _onlineSkinMeta = MakeLabel("", 8.75f, Pal.TextMuted, false);
            _onlineSkinMeta.Bounds = new Rectangle(U.Px(16), U.Px(70), U.Px(468), U.Px(20));
            _onlineSkinMeta.AutoEllipsis = true;
            scard.Controls.Add(_onlineSkinMeta);
            _onlineSkinDesc = MakeLabel("", 9f, Pal.TextMuted, false);
            _onlineSkinDesc.Bounds = new Rectangle(U.Px(16), U.Px(92), U.Px(468), U.Px(36));
            scard.Controls.Add(_onlineSkinDesc);
            _onlineSkinStatus = MakeLabel("", 8.75f, Pal.TextDim, false);
            _onlineSkinStatus.Bounds = new Rectangle(U.Px(16), U.Px(126), U.Px(468), U.Px(20));
            _onlineSkinStatus.AutoEllipsis = true;
            scard.Controls.Add(_onlineSkinStatus);

            _onlineSkinBtn = MakeButton("下载并安装皮肤", U.Px(516), U.Px(474), U.Px(240), U.Px(34), CButtonKind.Accent,
                delegate { StartOnlineSkinInstall(); });
            p.Controls.Add(_onlineSkinBtn);

            Label cacheHint = MakeLabel("下载缓存：" + _downloader.CacheDir, 8.25f, Pal.TextDim, false);
            cacheHint.Bounds = new Rectangle(U.Px(770), U.Px(478), U.Px(246), U.Px(26));
            cacheHint.AutoEllipsis = true;
            p.Controls.Add(cacheHint);
        }

        private void RefreshOnlineRows()
        {
            if (_onlineFontList == null) return;

            // 字体
            List<Row> rows = new List<Row>();
            string wantFont = "";
            if (_onlineFontSel >= 0 && _onlineFontSel < Catalog.Fonts.Length) wantFont = Catalog.Fonts[_onlineFontSel].Id;
            int selF = -1;
            for (int i = 0; i < Catalog.Fonts.Length; i++)
            {
                FontItem it = Catalog.Fonts[i];
                Row r = new Row();
                r.Title = it.Name;
                r.Sub = it.Family + "  ·  " + it.LicenseId;
                r.Right = Util.FormatSize(it.Size);
                r.Data = it.Id;
                r.Obj = it;
                bool installed = IsFontInstalled(it.Family);
                if (installed)
                {
                    r.Badge = "已安装";
                    r.BadgeColor = Pal.Ok;
                }
                else if (IsCached(it.FileName, it.Size))
                {
                    r.Badge = "已缓存";
                    r.BadgeColor = Color.FromArgb(110, 170, 230);
                }
                if (installed && r.Sub.IndexOf("中文") < 0) r.Sub += "  ·  当前用户已安装";
                rows.Add(r);
                if (it.Id == wantFont) selF = i;
            }
            _onlineFontList.SetRows(rows, selF);
            if (selF < 0 && rows.Count > 0) { _onlineFontList.SetRows(rows, 0); }
            _onlineFontSel = _onlineFontList.SelectedIndex;

            // 皮肤
            List<Row> srows = new List<Row>();
            string wantSkin = "";
            if (_onlineSkinSel >= 0 && _onlineSkinSel < Catalog.Skins.Length) wantSkin = Catalog.Skins[_onlineSkinSel].Id;
            int selS = -1;
            long skinBytes = 0;
            for (int i = 0; i < Catalog.Skins.Length; i++)
            {
                SkinItem it = Catalog.Skins[i];
                long bytes = 0;
                for (int j = 0; j < it.Files.Count; j++) bytes += it.Files[j].Size;
                skinBytes = bytes;
                Row r = new Row();
                r.Title = it.Name;
                r.Sub = it.Author + "  ·  " + it.LicenseId + "  ·  " + it.Files.Count + " 个文件";
                r.Right = Util.FormatSize(bytes);
                r.Data = it.Id;
                r.Obj = it;
                int have = CountInstalledSkinFiles(it);
                if (have >= it.Files.Count)
                {
                    r.Badge = "已安装";
                    r.BadgeColor = Pal.Ok;
                }
                else if (have > 0)
                {
                    r.Badge = "部分安装";
                    r.BadgeColor = Pal.Warn;
                }
                else if (AllCached(it))
                {
                    r.Badge = "已缓存";
                    r.BadgeColor = Color.FromArgb(110, 170, 230);
                }
                srows.Add(r);
                if (it.Id == wantSkin) selS = i;
            }
            _onlineSkinList.SetRows(srows, selS < 0 && srows.Count > 0 ? 0 : selS);
            _onlineSkinSel = _onlineSkinList.SelectedIndex;

            OnOnlineFontSelected();
            OnOnlineSkinSelected();
            RefreshOnlineStatus();
        }

        private bool IsFontInstalled(string family)
        {
            if (_state == null) return false;
            for (int i = 0; i < _state.Fonts.Count; i++)
                if (string.Equals(_state.Fonts[i].Family, family, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private bool IsCached(string fileName, long size)
        {
            try
            {
                string p = Path.Combine(_downloader.CacheDir, fileName);
                if (!File.Exists(p)) return false;
                return size <= 0 || new FileInfo(p).Length == size;
            }
            catch { return false; }
        }

        private int CountInstalledSkinFiles(SkinItem it)
        {
            int n = 0;
            try
            {
                if (_obs == null || string.IsNullOrEmpty(_obs.ThemesUserDir)) return 0;
                for (int i = 0; i < it.Files.Count; i++)
                    if (File.Exists(Path.Combine(_obs.ThemesUserDir, it.Files[i].FileName))) n++;
            }
            catch { }
            return n;
        }

        private bool AllCached(SkinItem it)
        {
            for (int i = 0; i < it.Files.Count; i++)
                if (!IsCached(it.Files[i].FileName, it.Files[i].Size)) return false;
            return it.Files.Count > 0;
        }

        private FontItem SelectedOnlineFont()
        {
            Row r = _onlineFontList == null ? null : _onlineFontList.SelectedRow;
            if (r == null) return null;
            return r.Obj as FontItem;
        }

        private SkinItem SelectedOnlineSkin()
        {
            Row r = _onlineSkinList == null ? null : _onlineSkinList.SelectedRow;
            if (r == null) return null;
            return r.Obj as SkinItem;
        }

        private void OnOnlineFontSelected()
        {
            if (_onlineFontList == null) return;
            _onlineFontSel = _onlineFontList.SelectedIndex;
            FontItem it = SelectedOnlineFont();
            if (it == null)
            {
                _onlineFontName.Text = "未选择字体";
                _onlineFontMeta.Text = "";
                _onlineFontDesc.Text = "从左侧列表选择一款字体查看详情。";
                _onlineFontNote.Text = "";
                RefreshOnlineStatus();
                return;
            }
            _onlineFontName.Text = it.Name;
            _onlineFontMeta.Text = "字体族：" + it.Family + "    ·    " + it.LicenseId + "    ·    " + Util.FormatSize(it.Size) + "    ·    " + it.Author;
            _onlineFontDesc.Text = it.Description;
            string state = IsFontInstalled(it.Family) ? "已安装到当前用户，可直接在“界面字体”中选择并应用。"
                : (IsCached(it.FileName, it.Size) ? "安装包已在本地缓存，点“下载并安装字体”可直接安装（无需联网）。"
                : "尚未下载。点“下载并安装字体”开始，支持断点续传与镜像回退。");
            _onlineFontNote.Text = it.Note + "\r\n" + state + "  许可全文：licenses\\" + it.LicenseFile;
            RefreshOnlineStatus();
        }

        private void OnOnlineSkinSelected()
        {
            if (_onlineSkinList == null) return;
            _onlineSkinSel = _onlineSkinList.SelectedIndex;
            SkinItem it = SelectedOnlineSkin();
            if (it == null)
            {
                _onlineSkinName.Text = "未选择皮肤";
                _onlineSkinMeta.Text = "";
                _onlineSkinDesc.Text = "从左侧列表选择一款皮肤查看详情。";
                _onlineSkinStatus.Text = "";
                RefreshOnlineStatus();
                return;
            }
            long bytes = 0;
            for (int i = 0; i < it.Files.Count; i++) bytes += it.Files[i].Size;
            _onlineSkinName.Text = it.Name;
            _onlineSkinMeta.Text = "作者：" + it.Author + "    ·    " + it.LicenseId + "    ·    " + it.Files.Count + " 个文件 / " + Util.FormatSize(bytes);
            _onlineSkinDesc.Text = it.Description;
            int have = CountInstalledSkinFiles(it);
            if (have >= it.Files.Count) _onlineSkinStatus.Text = "已安装：可在“界面皮肤”页切换风味并应用到 OBS。许可全文：licenses\\" + it.LicenseFile;
            else if (have > 0) _onlineSkinStatus.Text = "仅安装了 " + have + " / " + it.Files.Count + " 个文件，建议重新安装以补齐。";
            else if (AllCached(it)) _onlineSkinStatus.Text = "安装包已在本地缓存，可直接安装（无需联网）。";
            else _onlineSkinStatus.Text = "尚未安装。安装后可在“界面皮肤”页选择风味。";
            RefreshOnlineStatus();
        }

        private void RefreshOnlineStatus()
        {
            if (_onlineFontBtn == null) return;
            bool idle = !_busy;
            _onlineFontBtn.Enabled = idle && SelectedOnlineFont() != null;
            _onlineSkinBtn.Enabled = idle && SelectedOnlineSkin() != null;
            _onlineCancel.Enabled = _busy;
            if (idle) SetBusyCursor(false);
        }

        private void CancelOnline()
        {
            if (!_busy) return;
            _cancelRequested = true;
            _onlineFontStatus.Text = "正在取消…（已下载的部分会保留，下次可续传）";
            _onlineCancel.Enabled = false;
        }

        private void OnDownloadProgress(DownloadProgress p)
        {
            if (p == null) return;
            DownloadProgress copy = p;
            Util.UI(this, delegate
            {
                if (_onlineProgress == null) return;
                _onlineProgress.Value = copy.Total > 0 ? (double)copy.Done / (double)copy.Total : 0;
                string s = copy.Status;
                if (copy.Total > 0)
                    s += "    " + Util.FormatSize(copy.Done) + " / " + Util.FormatSize(copy.Total) +
                         "    " + ((int)Math.Round(100.0 * copy.Done / copy.Total)) + "%";
                _onlineFontStatus.Text = s;
            });
        }

        private void StartOnlineFontInstall()
        {
            if (_busy) return;
            FontItem item = SelectedOnlineFont();
            if (item == null) { ShowInfo("请先在左侧列表选择一款字体。"); return; }
            _busy = true;
            _busyKind = "font:" + item.Id;
            _cancelRequested = false;
            _onlineProgress.Value = 0;
            _onlineFontStatus.Text = "正在准备下载 " + item.Name + "…";
            RefreshOnlineStatus();
            SetBusyCursor(true);
            SetStatus("正在下载字体：" + item.Name);

            Thread t = new Thread(new ThreadStart(delegate
            {
                bool ok = false;
                string msg = "";
                string err = "";
                string fam = "";
                try
                {
                    Downloader.Result r = _downloader.Fetch(item.Url, item.MirrorUrl, item.FileName, item.Size, item.Sha256,
                        OnDownloadProgress, delegate { return _cancelRequested; });
                    if (!r.Ok) { err = r.Error; }
                    else
                    {
                        string info;
                        InstalledFontRecord rec = Ops.InstallOnlineFont(item, r.FilePath, _state, out info);
                        fam = rec.Family;
                        ok = true;
                        msg = info;
                    }
                }
                catch (Exception ex)
                {
                    Util.Log("在线字体安装失败：" + ex);
                    err = ex.Message;
                }

                Util.UI(this, delegate
                {
                    _busy = false;
                    _busyKind = "";
                    SetBusyCursor(false);
                    if (ok)
                    {
                        _onlineProgress.Value = 1;
                        _onlineFontStatus.Text = "已完成：" + msg;
                        _fontFamily = fam;
                        _fontDisplay = fam;
                        _fontSource = "online";
                        RefreshOnlineRows();
                        RefreshFontRows(false);
                        RefreshSkinRows(false);
                        RefreshInstalled();
                        RefreshOverviewLabels();
                        RefreshPreviewPanels();
                        SetStatus("已安装字体：" + fam + "（尚未应用到 OBS）");
                        ShowInfo(msg + "\r\n\r\n该字体已自动选为当前预览字体。请在“界面字体”或“概览”页点“应用到 OBS”使其生效。" +
                            (_obs != null && _obs.Running ? "\r\nOBS 正在运行，应用后请手动重启 OBS。" : ""));
                    }
                    else
                    {
                        _onlineProgress.Value = 0;
                        bool cancelled = string.Equals(err, "已取消", StringComparison.Ordinal);
                        _onlineFontStatus.Text = cancelled ? "已取消下载。" : "下载或安装失败：" + err;
                        SetStatus(cancelled ? "已取消下载" : "字体下载失败");
                        if (!cancelled) ShowError("字体下载或安装失败：" + err + "\r\n\r\n没有任何文件被安装；已下载的部分会保留，下次可续传。");
                        RefreshOnlineStatus();
                    }
                });
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void StartOnlineSkinInstall()
        {
            if (_busy) return;
            SkinItem item = SelectedOnlineSkin();
            if (item == null) { ShowInfo("请先在左侧列表选择一款皮肤。"); return; }
            if (_obs == null || !_obs.Found) { ShowError("未检测到 OBS Studio，无法确定用户主题目录。"); return; }
            _busy = true;
            _busyKind = "skin:" + item.Id;
            _cancelRequested = false;
            _onlineProgress.Value = 0;
            _onlineFontStatus.Text = "正在准备下载 " + item.Name + "…";
            RefreshOnlineStatus();
            SetBusyCursor(true);
            SetStatus("正在下载皮肤：" + item.Name);

            SkinItem work = item;
            Thread t = new Thread(new ThreadStart(delegate
            {
                bool ok = false;
                string msg = "";
                string err = "";
                try
                {
                    long totalBytes = 0;
                    for (int i = 0; i < work.Files.Count; i++) totalBytes += work.Files[i].Size;
                    long doneBytes = 0;
                    Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < work.Files.Count; i++)
                    {
                        SkinFile f = work.Files[i];
                        long baseDone = doneBytes;
                        string label = f.Name + "（" + (i + 1) + "/" + work.Files.Count + "）";
                        Downloader.Result r = _downloader.Fetch(f.Url, f.MirrorUrl, f.FileName, f.Size, f.Sha256,
                            delegate(DownloadProgress p)
                            {
                                DownloadProgress q = new DownloadProgress();
                                q.Done = baseDone + p.Done;
                                q.Total = totalBytes;
                                q.Status = label + "  " + p.Status;
                                OnDownloadProgress(q);
                            },
                            delegate { return _cancelRequested; });
                        if (!r.Ok) { err = r.Error; break; }
                        dict[f.FileName] = r.FilePath;
                        doneBytes += f.Size;
                    }
                    if (string.IsNullOrEmpty(err))
                    {
                        string info;
                        Ops.InstallOnlineSkin(work, dict, _obs, _state, out info);
                        ok = true;
                        msg = info;
                    }
                }
                catch (Exception ex)
                {
                    Util.Log("在线皮肤安装失败：" + ex);
                    err = ex.Message;
                }

                Util.UI(this, delegate
                {
                    _busy = false;
                    _busyKind = "";
                    SetBusyCursor(false);
                    if (ok)
                    {
                        _onlineProgress.Value = 1;
                        _onlineFontStatus.Text = "已完成：" + msg;
                        RefreshOnlineRows();
                        RefreshSkinRows(false);
                        RefreshFontRows(false);
                        RefreshInstalled();
                        RefreshOverviewLabels();
                        // 自动切到该皮肤的首个风味作为预览
                        ThemeInfo pick = null;
                        for (int i = 0; i < work.Files.Count; i++)
                        {
                            ThemeInfo tt = Ops.FindTheme(_themes, work.Files[i].ThemeId);
                            if (tt != null && tt.Dark) { pick = tt; break; }
                        }
                        if (pick == null)
                            for (int i = 0; i < work.Files.Count; i++)
                            {
                                ThemeInfo tt = Ops.FindTheme(_themes, work.Files[i].ThemeId);
                                if (tt != null) { pick = tt; break; }
                            }
                        if (pick != null)
                        {
                            _skinId = pick.Id;
                            _skinChosenByUser = true;
                            _previewPalOverride = null;
                            RefreshSkinRows(false);
                            RefreshOverviewLabels();
                        }
                        SetStatus("已安装皮肤：" + work.Name + "（尚未应用到 OBS）");
                        ShowInfo(msg + "\r\n\r\n请在“界面皮肤”页选择喜欢的风味，再点“应用到 OBS”。" +
                            (_obs != null && _obs.Running ? "\r\nOBS 正在运行，应用后请手动重启 OBS。" : ""));
                    }
                    else
                    {
                        _onlineProgress.Value = 0;
                        bool cancelled = string.Equals(err, "已取消", StringComparison.Ordinal);
                        _onlineFontStatus.Text = cancelled ? "已取消下载。" : "下载或安装失败：" + err;
                        SetStatus(cancelled ? "已取消下载" : "皮肤下载失败");
                        if (!cancelled) ShowError("皮肤下载或安装失败：" + err + "\r\n\r\n没有向 OBS 主题目录写入任何文件；已下载的部分会保留，下次可续传。");
                        RefreshOnlineStatus();
                    }
                });
            }));
            t.IsBackground = true;
            t.Start();
        }
    }
}
