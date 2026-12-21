using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  已安装与还原页
        // =====================================================================

        private CButton _instRemove;

        private void BuildInstalled()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            Label cap = MakeLabel("已安装与还原", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(300), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("本工具安装的字体与皮肤都可单独卸载；也可以一键还原到首次使用之前的状态。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(900), U.Px(22));
            p.Controls.Add(sub);

            // 摘要卡片
            Panel sum = MakeCard(p, U.Px(24), U.Px(80), U.Px(1016), U.Px(84), "当前状态");
            _instSummary = MakeLabel("", 9f, Pal.TextMuted, false);
            _instSummary.Bounds = new Rectangle(U.Px(16), U.Px(36), U.Px(984), U.Px(42));
            _instSummary.BackColor = Pal.Panel;
            sum.Controls.Add(_instSummary);

            Label l1 = MakeLabel("本工具安装的内容（选中后可卸载）", 9.25f, Pal.TextMuted, true);
            l1.Bounds = new Rectangle(U.Px(24), U.Px(176), U.Px(560), U.Px(20));
            p.Controls.Add(l1);

            _instList = new CListBox();
            _instList.Bounds = new Rectangle(U.Px(24), U.Px(198), U.Px(620), U.Px(258));
            _instList.RowDip = 56;
            _instList.EmptyText = "本工具还没有安装任何在线字体或皮肤。";
            _instList.SelectionChanged += delegate { UpdateInstalledButtons(); };
            p.Controls.Add(_instList);

            Label l2 = MakeLabel("操作历史（最近的在上）", 9.25f, Pal.TextMuted, true);
            l2.Bounds = new Rectangle(U.Px(660), U.Px(176), U.Px(380), U.Px(20));
            p.Controls.Add(l2);

            _histList = new CListBox();
            _histList.Bounds = new Rectangle(U.Px(660), U.Px(198), U.Px(380), U.Px(258));
            _histList.RowDip = 54;
            _histList.EmptyText = "暂无记录。应用外观或还原后会在这里留下带 SHA256 的记录。";
            p.Controls.Add(_histList);

            _instRemove = MakeButton("卸载所选", U.Px(24), U.Px(470), U.Px(150), U.Px(34), CButtonKind.Normal, delegate { RemoveSelectedInstalled(); });
            p.Controls.Add(_instRemove);
            _instRescan = MakeButton("重新扫描", U.Px(184), U.Px(470), U.Px(120), U.Px(34), CButtonKind.Normal, delegate { Rescan(true); });
            p.Controls.Add(_instRescan);
            _instRestore = MakeButton("一键还原到初始状态", U.Px(856), U.Px(470), U.Px(184), U.Px(34), CButtonKind.Accent, delegate { DoRestore(); });
            p.Controls.Add(_instRestore);

            p.Controls.Add(MakeInfoStrip(U.Px(24), U.Px(520), U.Px(1016), U.Px(70), "!", "还原顺序",
                "卸载皮肤或字体前，本工具会先把 user.ini 的 Theme 切回安全值，避免 OBS 启动时因主题文件丢失而变回原生外观；" +
                "一键还原会先用初始备份覆盖 user.ini 并校验 SHA256，再清理本工具安装的字体与主题文件。OBS 安装目录始终不会被改动。", Pal.Warn));
        }

        private void UpdateInstalledButtons()
        {
            if (_instRemove == null) return;
            Row r = _instList == null ? null : _instList.SelectedRow;
            _instRemove.Enabled = !_busy && r != null && !r.Header;
        }

        private void RefreshInstalled()
        {
            if (_instList == null) return;

            // ---- 摘要 ----
            if (_instSummary != null)
            {
                string origin = _state.HasOrigin
                    ? "初始备份已记录：" + ShortSha(_state.OriginSha) + "…（" + DescribeThemeId(_state.OriginTheme) + "）"
                    : "初始备份尚未创建（第一次应用外观时自动建立）";
                string curSha = (_obs != null && File.Exists(_obs.UserIniPath)) ? Util.Sha256File(_obs.UserIniPath) : "";
                string same = "";
                if (_state.HasOrigin && curSha.Length > 0)
                    same = string.Equals(curSha, _state.OriginSha, StringComparison.OrdinalIgnoreCase)
                        ? "   ·   当前 user.ini 与初始状态一致"
                        : "   ·   当前 user.ini 已被修改（" + ShortSha(curSha) + "…）";
                _instSummary.Text = origin + same + "\r\n" +
                    "本工具创建的字体变体 / 皮肤主题：" + _state.Themes.Count + " 个文件    ·    安装到当前用户的字体：" + _state.Fonts.Count + " 个    ·    操作记录：" + _state.History.Count + " 条";
                _instSummary.ForeColor = _state.HasOrigin ? Pal.TextMuted : Pal.TextDim;
            }

            // ---- 已安装内容 ----
            List<Row> rows = new List<Row>();
            Row hf = new Row();
            hf.Header = true;
            hf.Title = "字体（当前用户，随用户登录可用）";
            rows.Add(hf);
            if (_state.Fonts.Count == 0)
            {
                Row e = new Row();
                e.Title = "没有通过本工具安装的字体";
                e.Sub = "在“在线资源”页下载并安装字体后会出现在这里。系统自带字体不受本工具管理。";
                e.Disabled = true;
                rows.Add(e);
            }
            for (int i = _state.Fonts.Count - 1; i >= 0; i--)
            {
                InstalledFontRecord f = _state.Fonts[i];
                Row r = new Row();
                r.Data = "font:" + f.RegistryValue;
                r.Obj = f;
                r.Title = f.Family + (string.IsNullOrEmpty(f.Style) ? "" : "  " + f.Style);
                bool fileOk = File.Exists(f.FilePath);
                r.Sub = (fileOk ? "已注册到 HKCU 字体项" : "字体文件已丢失：" + f.FilePath) + "    ·    安装于 " + f.InstalledAt;
                r.Right = fileOk ? "可卸载" : "仅清记录";
                if (!fileOk) r.Badge = "文件缺失";
                if (!fileOk) r.BadgeColor = Pal.Danger;
                rows.Add(r);
            }

            Row hs = new Row();
            hs.Header = true;
            hs.Title = "皮肤与主题文件（OBS 用户主题目录）";
            rows.Add(hs);
            int skinCount = 0;
            for (int i = _state.Themes.Count - 1; i >= 0; i--)
            {
                CreatedThemeRecord t = _state.Themes[i];
                Row r = new Row();
                r.Data = "theme:" + t.Id;
                r.Obj = t;
                bool ok = File.Exists(t.FilePath);
                string kind = t.Kind == "font-ovt" ? "字体变体" : (t.Kind == "skin" ? "皮肤基础文件" : "皮肤风味");
                r.Title = Path.GetFileName(t.FilePath);
                r.Sub = kind + "    ·    " + (string.IsNullOrEmpty(t.Label) ? t.Id : t.Label) + (ok ? "" : "    ·    文件已丢失");
                r.Right = ok ? "可删除" : "仅清记录";
                if (!ok) r.Badge = "文件缺失";
                if (!ok) r.BadgeColor = Pal.Danger;
                if (t.Kind != "font-ovt") skinCount++;
                rows.Add(r);
            }
            if (skinCount == 0 && _state.Themes.Count == 0)
            {
                Row e = new Row();
                e.Title = "没有由本工具创建的主题文件";
                e.Sub = "字体变体会在应用字体时自动生成；在线皮肤安装后会出现在这里。";
                e.Disabled = true;
                rows.Add(e);
            }
            _instList.SetRows(rows, -1);

            // ---- 历史 ----
            List<Row> hrows = new List<Row>();
            for (int i = _state.History.Count - 1; i >= 0 && hrows.Count < 60; i--)
            {
                HistoryEntry h = _state.History[i];
                Row r = new Row();
                r.Data = "hist:" + i;
                r.Title = h.Note;
                string shas = "";
                if (!string.IsNullOrEmpty(h.ShaBefore) || !string.IsNullOrEmpty(h.ShaAfter))
                    shas = "    ·    " + ShortSha(h.ShaBefore) + "… → " + ShortSha(h.ShaAfter) + "…";
                r.Sub = h.Time + shas + (string.IsNullOrEmpty(h.BackupPath) ? "" : "    ·    已备份");
                r.Disabled = true;
                hrows.Add(r);
            }
            _histList.SetRows(hrows, -1);

            UpdateInstalledButtons();
            if (_instRestore != null) _instRestore.Enabled = !_busy && _state.HasOrigin;
        }

        private void RemoveSelectedInstalled()
        {
            if (_busy) { ShowInfo("正在下载或安装资源，请稍候再卸载。"); return; }
            Row r = _instList == null ? null : _instList.SelectedRow;
            if (r == null || r.Header) { ShowInfo("请先在列表中选择要卸载的项目。"); return; }
            if (r.Data.StartsWith("font:")) RemoveFont(r.Obj as InstalledFontRecord);
            else if (r.Data.StartsWith("theme:")) RemoveTheme(r.Obj as CreatedThemeRecord);
        }

        private void RemoveFont(InstalledFontRecord rec)
        {
            if (rec == null) return;
            string msg = "确定要卸载字体“" + rec.Family + "”吗？\r\n\r\n" +
                         "· 将从当前用户字体项中移除注册（HKCU），并删除字体文件；\r\n" +
                         "· 若 OBS 正在使用该字体的字体变体，会先把主题切回安全值，避免 OBS 启动异常；\r\n" +
                         "· 该字体生成的字体变体主题文件也会一并删除；\r\n" +
                         "· 系统字体与其它软件安装的字体不受影响。";
            if (MessageBox.Show(this, msg, "卸载字体", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;

            SetBusyCursor(true);
            _busy = true;
            _busyKind = "remove-font";
            try
            {
                OpResult r = Ops.RemoveOnlineFont(_obs, _state, rec.RegistryValue);
                if (r.Ok)
                {
                    if (string.Equals(_fontFamily, rec.Family, StringComparison.OrdinalIgnoreCase)) { _fontFamily = ""; _fontDisplay = ""; _fontSource = "default"; }
                    Rescan(false);
                    RefreshPreviewPanels();
                    SetStatus("已卸载字体：" + rec.Family);
                    ShowInfo(r.Info);
                }
                else
                {
                    SetStatus("卸载字体失败");
                    ShowError("卸载字体失败：" + r.Error);
                }
            }
            catch (Exception ex)
            {
                Util.Log("RemoveFont: " + ex);
                ShowError("卸载字体时发生意外错误：" + ex.Message);
            }
            finally
            {
                _busy = false;
                _busyKind = "";
                SetBusyCursor(false);
                try { RefreshOnlineStatus(); RefreshOverviewLabels(); } catch { }
            }
        }

        private void RemoveTheme(CreatedThemeRecord rec)
        {
            if (rec == null) return;
            bool isFont = rec.Kind == "font-ovt";
            bool isBaseSkin = !isFont && (rec.Kind == "skin" || Path.GetExtension(rec.FilePath).Equals(".obt", StringComparison.OrdinalIgnoreCase));
            string msg = "确定要删除主题文件“" + Path.GetFileName(rec.FilePath) + "”吗？\r\n\r\n" +
                         (isFont
                            ? "· 这是本工具生成的字体变体，删除后该字体不再作用于 OBS 界面；字体本身仍保留在“已安装字体”中，可再次选用；\r\n"
                            : (isBaseSkin
                                ? "· 这是在线皮肤的基础主题（.obt），整套皮肤的其余配色变体以及依赖它的字体变体都会一并删除；\r\n"
                                : "· 这是在线皮肤的一个配色变体，只删除该变体；它的基础主题与其它变体保留；\r\n")) +
                         "· 若 OBS 当前正在使用它，会先把 Theme 切回安全值；\r\n" +
                         "· 只删除本工具创建的文件，不会碰 OBS 内置主题或你自己放进去的主题。";
            if (MessageBox.Show(this, msg, "删除主题文件", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;

            SetBusyCursor(true);
            _busy = true;
            _busyKind = "remove-theme";
            try
            {
                OpResult r = Ops.RemoveThemeFile(_obs, _state, rec.Id);
                if (r.Ok)
                {
                    Rescan(false);
                    RefreshPreviewPanels();
                    SetStatus("已删除：" + Path.GetFileName(rec.FilePath));
                    ShowInfo(r.Info);
                }
                else
                {
                    SetStatus("删除失败");
                    ShowError("删除失败：" + r.Error);
                }
            }
            catch (Exception ex)
            {
                Util.Log("RemoveTheme: " + ex);
                ShowError("删除主题文件时发生意外错误：" + ex.Message);
            }
            finally
            {
                _busy = false;
                _busyKind = "";
                SetBusyCursor(false);
                try { RefreshOnlineStatus(); RefreshOverviewLabels(); } catch { }
            }
        }

    }
}
