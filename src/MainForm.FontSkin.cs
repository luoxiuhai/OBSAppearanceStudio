using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  界面字体页
        // =====================================================================

        private void BuildFonts()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            Label cap = MakeLabel("界面字体", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(300), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("从系统已装字体中选择界面字体，推荐项置顶；原始 OBS 默认字体始终可选。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(504), U.Px(22));
            p.Controls.Add(sub);

            _fontSearch = new TextBox();
            _fontSearch.BorderStyle = BorderStyle.FixedSingle;
            _fontSearch.BackColor = Pal.Control;
            _fontSearch.ForeColor = Pal.Text;
            _fontSearch.Font = U.GetFont(10);
            _fontSearch.Bounds = new Rectangle(U.Px(24), U.Px(80), U.Px(468), U.Px(28));
            _fontSearch.TextChanged += delegate { _fontFilter = _fontSearch.Text.Trim(); RefreshFontRows(false); };
            p.Controls.Add(_fontSearch);
            Label sHint = MakeLabel("搜索字体名或语言（如：中文 / 等宽 / YaHei）", 8.5f, Pal.TextDim, false);
            sHint.Bounds = new Rectangle(U.Px(26), U.Px(112), U.Px(440), U.Px(18));
            p.Controls.Add(sHint);

            _fontList = new CListBox();
            _fontList.Bounds = new Rectangle(U.Px(24), U.Px(136), U.Px(470), U.Px(482));
            _fontList.RowDip = 54;
            _fontList.EmptyText = "没有匹配的字体，请尝试其它关键词。";
            _fontList.SelectionChanged += delegate { OnFontRowSelected(); };
            _fontList.ItemActivated += delegate { ApplySelection(); };
            p.Controls.Add(_fontList);

            // 右侧：选中字体详情
            Panel card = MakeCard(p, U.Px(516), U.Px(80), U.Px(500), U.Px(176), "字体详情");
            _fontDetailName = MakeLabel("", 15f, Pal.Text, true);
            _fontDetailName.Bounds = new Rectangle(U.Px(16), U.Px(42), U.Px(468), U.Px(34));
            _fontDetailName.AutoEllipsis = true;
            card.Controls.Add(_fontDetailName);
            _fontDetailMeta = MakeLabel("", 9f, Pal.TextMuted, false);
            _fontDetailMeta.Bounds = new Rectangle(U.Px(16), U.Px(82), U.Px(468), U.Px(22));
            _fontDetailMeta.AutoEllipsis = true;
            card.Controls.Add(_fontDetailMeta);
            _fontDetailNote = MakeLabel("", 9f, Pal.TextMuted, false);
            _fontDetailNote.Bounds = new Rectangle(U.Px(16), U.Px(110), U.Px(468), U.Px(54));
            card.Controls.Add(_fontDetailNote);
            _fontStateLabel = MakeLabel("", 9f, Pal.TextMuted, false);
            _fontStateLabel.Bounds = new Rectangle(U.Px(16), U.Px(160), U.Px(468), U.Px(20));
            _fontStateLabel.AutoEllipsis = true;
            card.Controls.Add(_fontStateLabel);

            Label pvCap = MakeLabel("实时预览", 11.5f, Pal.Text, true);
            pvCap.Bounds = new Rectangle(U.Px(518), U.Px(268), U.Px(200), U.Px(26));
            p.Controls.Add(pvCap);
            _pvFont = new PreviewPanel();
            _pvFont.Bounds = new Rectangle(U.Px(516), U.Px(300), U.Px(500), U.Px(318));
            _pvFont.Caption = "实时预览 · 不修改 OBS";
            p.Controls.Add(_pvFont);

            _fontApply = MakeButton("应用到 OBS", U.Px(778), U.Px(42), U.Px(226), U.Px(32), CButtonKind.Accent, delegate { ApplySelection(); });
            p.Controls.Add(_fontApply);
            _fontApply.BringToFront();
            _fontClear = MakeButton("恢复皮肤默认字体", U.Px(540), U.Px(42), U.Px(226), U.Px(32), CButtonKind.Normal, delegate { ClearFontSelection(); });
            p.Controls.Add(_fontClear);
            _fontClear.BringToFront();
        }

        private void RefreshFontRows(bool initial)
        {
            // InstalledFontCollection 在字体装/卸后不会自动刷新；每次刷新都强制重新枚举一次。
            List<string> sysAll = FontCatalog.InstalledFamilies();
            _systemFamilies = sysAll;
            List<Row> rows = new List<Row>();
            // OBS 默认（跟随皮肤）
            Row def = new Row();
            def.Title = "OBS 默认字体";
            def.Sub = "使用当前皮肤的默认字体（随皮肤配色方案变化）";
            def.Data = "__default__";
            def.Badge = "默认";
            def.BadgeColor = Pal.Ok;
            rows.Add(def);

            string filter = (_fontFilter ?? "").ToLowerInvariant();
            bool searching = filter.Length > 0;
            List<string> sys = new List<string>();
            for (int i = 0; i < sysAll.Count; i++)
            {
                string f = sysAll[i];
                if (filter.Length == 0 || f.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 || FuzzyFamilyMatch(f, filter)) sys.Add(f);
            }

            // 在线已装字体（即使 GDI+ 列表未刷新也显示）
            List<string> onlineFams = new List<string>();
            for (int i = 0; i < _state.Fonts.Count; i++)
            {
                string fam = _state.Fonts[i].Family;
                bool match = !searching || fam.ToLowerInvariant().Contains(filter) || "在线 开源 已安装".Contains(filter) || filter == "online";
                if (match) onlineFams.Add(fam);
            }

            List<string> recommendedShown = new List<string>();
            if (!searching)
            {
                for (int i = 0; i < FontCatalog.Recommended.Length; i++)
                {
                    string fam = FontCatalog.Recommended[i];
                    if (!sys.Contains(fam) && !onlineFams.Contains(fam)) continue;
                    Row r = new Row();
                    r.Title = fam;
                    r.Sub = FontCatalog.RecommendationNote(fam);
                    r.Data = "sys:" + fam;
                    r.Badge = "推荐";
                    r.BadgeColor = Pal.Ok;
                    rows.Add(r);
                    recommendedShown.Add(fam);
                }
            }

            // 系统字体 + 在线已装字体（去重）
            List<string> rest = new List<string>();
            HashSet<string> seenFam = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < onlineFams.Count; i++)
            {
                string fam = onlineFams[i];
                if (!searching && recommendedShown.Contains(fam)) continue;
                if (searching && !fam.ToLowerInvariant().Contains(filter)) continue;
                if (seenFam.Add(fam)) rest.Add(fam);
            }
            for (int i = 0; i < sys.Count; i++)
            {
                string fam = sys[i];
                if (recommendedShown.Contains(fam)) continue;
                if (searching && !fam.ToLowerInvariant().Contains(filter)) continue;
                bool isOnline = _state.Fonts.FindIndex(delegate(InstalledFontRecord f) { return string.Equals(f.Family, fam, StringComparison.OrdinalIgnoreCase); }) >= 0;
                if (isOnline && onlineFams.Count == 0) continue;
                if (seenFam.Add(fam)) rest.Add(fam);
            }
            Row h1 = new Row(); h1.Header = true; h1.Title = searching ? "匹配 “" + _fontFilter + "” 的字体 · " + rest.Count + " 项" : "全部可用字体 · 系统自带 " + sys.Count + " 个家族" + (onlineFams.Count > 0 ? " + 在线已装 " + onlineFams.Count + " 个" : ""); rows.Add(h1);

            rest.Sort(StringComparer.CurrentCultureIgnoreCase);
            for (int i = 0; i < rest.Count; i++)
            {
                string fam = rest[i];
                Row r = new Row();
                r.Title = fam;
                bool online = onlineFams.Contains(fam);
                if (online) r.Sub = "在线开源字体（已为当前用户安装，SIL OFL 1.1） · 可单独选用或卸载";
                else r.Sub = "系统已安装" + (LooksCjkFamily(fam) ? " · 含中文字形" : " · 西文字体为主（中文由系统回退显示）");
                r.Data = "sys:" + fam;
                if (online) { r.Badge = "已下载"; r.BadgeColor = Color.FromArgb(110, 170, 230); }
                rows.Add(r);
            }

            string want = string.IsNullOrEmpty(_fontFamily) ? "__default__" : "sys:" + _fontFamily;
            int sel = -1;
            for (int i = 0; i < rows.Count; i++) if (!rows[i].Header && rows[i].Data == want) { sel = i; break; }
            _fontList.SetRows(rows, sel);
            _fontNoteCache = "";
            if (sel < 0)
            {
                // 当前已应用的是不在列表中的字体（例如本工具不可见的历史字体）
                if (!string.IsNullOrEmpty(_fontFamily)) SelectFont("sys:" + _fontFamily, _fontDisplay, "default");
                else SelectFont("__default__", "", "default");
            }
            else
            {
                Row sr = rows[sel];
                string fam = sel == 0 ? "" : (sr.Data.StartsWith("sys:") ? sr.Data.Substring(4) : "");
                bool online = false;
                for (int i = 0; i < _state.Fonts.Count; i++) if (string.Equals(_state.Fonts[i].Family, fam, StringComparison.OrdinalIgnoreCase)) online = true;
                SelectFont(sr.Data, fam, online ? "online" : "default", false);
            }
        }

        private string _fontNoteCache = "";

        /// <summary>按语义关键词做简单匹配：如输入“中文/等宽/无衬线”等。</summary>
        private static bool FuzzyFamilyMatch(string fam, string filter)
        {
            if (string.IsNullOrEmpty(fam) || string.IsNullOrEmpty(filter)) return false;
            string low = fam.ToLowerInvariant();
            // 中文类关键词：命中含中日韩字形的家族
            if (filter == "中文" || filter == "汉字" || filter == "cjk") return LooksCjkFamily(fam);
            if (filter == "等宽" || filter == "mono" || filter == "代码") return low.Contains("mono") || low.Contains("consolas") || low.Contains("courier") || low.Contains("terminal") || low.Contains("fixed");
            if (filter == "衬线" || filter == "serif") return low.Contains("times") || low.Contains("georgia") || low.Contains("serif") || low.Contains("roman") || low.Contains("宋") || low.Contains("仿宋") || low.Contains("楷");
            if (filter == "无衬线" || filter == "sans") return low.Contains("sans") || low.Contains("黑") || low.Contains("雅黑") || low.Contains("等线");
            if (filter == "手写" || filter == "书法") return low.Contains("script") || low.Contains("hand") || low.Contains("楷") || low.Contains("行");
            return false;
        }

        private static bool LooksCjkFamily(string fam)
        {
            if (string.IsNullOrEmpty(fam)) return false;
            for (int i = 0; i < fam.Length; i++) if (fam[i] >= 0x2E80) return true;
            string[] keys = new string[] { "YaHei", "SimSun", "SimHei", "NSimSun", "FangSong", "KaiTi", "DengXian", "JhengHei", "FangSong", "KaiTi", "MingLiU", "PMingLiU", "Yu Gothic", "Meiryo", "MS Gothic", "MS Mincho", "Malgun", "Batang", "Gulim", "MingLiU", "Mono Noto", "Noto Sans SC", "Noto Serif SC", "Microsoft JhengHei", "Yu Gothic UI", "UD Digi Kyokasho" };
            for (int i = 0; i < keys.Length; i++) if (fam.IndexOf(keys[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private FontItem FindOnlineFontByFamily(string family)
        {
            for (int i = 0; i < Catalog.Fonts.Length; i++)
                if (string.Equals(Catalog.Fonts[i].Family, family, StringComparison.OrdinalIgnoreCase)) return Catalog.Fonts[i];
            return null;
        }

        /// <summary>设置当前预览字体（不修改 OBS）。</summary>
        private void SelectFont(string data, string family, string source, bool refreshRows = false)
        {
            if (data == "__default__")
            {
                _fontFamily = "";
                _fontDisplay = "";
                _fontSource = "default";
            }
            else
            {
                _fontFamily = family ?? "";
                _fontDisplay = _fontFamily;
                _fontSource = source;
            }
            _previewPalOverride = null;
            UpdateFontDetail();
            RefreshOverviewLabels();
            if (refreshRows)
            {
                string want = data;
                int idx = _fontList.IndexOfData(want);
                if (idx >= 0) _fontList.SelectData(want);
            }
        }

        private void OnFontRowSelected()
        {
            Row r = _fontList.SelectedRow;
            if (r == null) return;
            if (r.Data == "__default__") SelectFont("__default__", "", "default");
            else
            {
                string fam = r.Data.StartsWith("sys:") ? r.Data.Substring(4) : r.Data;
                bool online = _state.Fonts.FindIndex(delegate(InstalledFontRecord f) { return string.Equals(f.Family, fam, StringComparison.OrdinalIgnoreCase); }) >= 0;
                SelectFont(r.Data, fam, online ? "online" : "default", false);
            }
            SetStatus("预览字体：" + _fontFamilyLabel() + "（尚未应用）");
        }

        private void UpdateFontDetail()
        {
            if (_fontDetailName == null) return;
            if (string.IsNullOrEmpty(_fontFamily))
            {
                _fontDetailName.Text = "OBS 默认字体";
                _fontDetailMeta.Text = "类型：跟随皮肤默认    ·    来源：OBS / 皮肤主题";
                _fontDetailNote.Text = "不生成字体变体主题，直接使用当前皮肤自身的字体设置。Yami 系皮肤默认字体为 Open Sans（中文由系统回退显示）。";
                _fontStateLabel.Text = "预览：使用皮肤默认字体";
                _fontStateLabel.ForeColor = Pal.TextMuted;
                return;
            }
            FontItem item = FindOnlineFontByFamily(_fontFamily);
            _fontDetailName.Text = _fontFamily;
            if (_fontSource == "online")
            {
                _fontDetailMeta.Text = "类型：在线开源字体（SIL OFL 1.1）    ·    已安装到当前用户";
                _fontDetailNote.Text = item != null ? "作者：" + item.Author + "\r\n" + item.Description + "\r\n注意：" + item.Note : "该字体由本工具下载安装，许可为 SIL OFL 1.1。";
            }
            else
            {
                _fontDetailMeta.Text = "类型：系统自带字体    ·    来源：Windows 已安装字体";
                _fontDetailNote.Text = FontCatalog.RecommendationNote(_fontFamily) + "\r\n字形外观、字重与小字号可读性因字体而异，请以上方实时预览为准；不含中文字形的西文字体将由系统回退显示中文。";
            }
            string want = _skinChosenByUser || true ? "预览已选中，点击“应用到 OBS”后生效。" : "";
            _fontStateLabel.Text = want;
            _fontStateLabel.ForeColor = Pal.TextMuted;
        }

        private void ClearFontSelection()
        {
            SelectFont("__default__", "", "default", true);
            SetStatus("已选择皮肤默认字体（尚未应用）");
        }
    }
}
