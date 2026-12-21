using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  界面皮肤页
        // =====================================================================

        private void BuildSkins()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            Label cap = MakeLabel("界面皮肤", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(300), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("内置 OBS 主题开箱即用；在线皮肤安装后可选。皮肤决定配色，字体可单独叠加。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(504), U.Px(22));
            p.Controls.Add(sub);

            _skinList = new CListBox();
            _skinList.Bounds = new Rectangle(U.Px(24), U.Px(86), U.Px(470), U.Px(532));
            _skinList.RowDip = 58;
            _skinList.EmptyText = "尚未发现可用皮肤。";
            _skinList.SelectionChanged += delegate { OnSkinRowSelected(); };
            _skinList.ItemActivated += delegate { ApplySelection(); };
            p.Controls.Add(_skinList);

            Panel card = MakeCard(p, U.Px(516), U.Px(86), U.Px(500), U.Px(196), "皮肤详情");
            _skinDetailName = MakeLabel("", 15f, Pal.Text, true);
            _skinDetailName.Bounds = new Rectangle(U.Px(16), U.Px(42), U.Px(468), U.Px(34));
            _skinDetailName.AutoEllipsis = true;
            card.Controls.Add(_skinDetailName);
            _skinDetailMeta = MakeLabel("", 9f, Pal.TextMuted, false);
            _skinDetailMeta.Bounds = new Rectangle(U.Px(16), U.Px(82), U.Px(468), U.Px(22));
            _skinDetailMeta.AutoEllipsis = true;
            card.Controls.Add(_skinDetailMeta);
            _skinDetailNote = MakeLabel("", 9f, Pal.TextMuted, false);
            _skinDetailNote.Bounds = new Rectangle(U.Px(16), U.Px(110), U.Px(468), U.Px(56));
            card.Controls.Add(_skinDetailNote);
            _skinStateLabel = MakeLabel("", 9f, Pal.TextMuted, false);
            _skinStateLabel.Bounds = new Rectangle(U.Px(16), U.Px(168), U.Px(468), U.Px(20));
            _skinStateLabel.AutoEllipsis = true;
            card.Controls.Add(_skinStateLabel);

            Label pvCap = MakeLabel("实时预览", 11.5f, Pal.Text, true);
            pvCap.Bounds = new Rectangle(U.Px(518), U.Px(294), U.Px(120), U.Px(26));
            p.Controls.Add(pvCap);
            _pvSkin = new PreviewPanel();
            _pvSkin.Bounds = new Rectangle(U.Px(516), U.Px(324), U.Px(500), U.Px(294));
            _pvSkin.Caption = "配色取自主题变量 · 仅预览";
            p.Controls.Add(_pvSkin);

            // 页面高度按内容定长（_content 为 640 DIP）；按钮宽度略收窄以免挤占副标题。
            _skinApply = MakeButton("应用到 OBS", U.Px(812), U.Px(42), U.Px(204), U.Px(32), CButtonKind.Accent, delegate { ApplySelection(); });
            p.Controls.Add(_skinApply);
            _skinApply.BringToFront();
            _skinReset = MakeButton("恢复 OBS Classic", U.Px(540), U.Px(42), U.Px(262), U.Px(32), CButtonKind.Normal, delegate { ResetSkinSelection(); });
            p.Controls.Add(_skinReset);
            _skinReset.BringToFront();
        }

        private void RefreshSkinRows(bool initial)
        {
            List<Row> rows = new List<Row>();
            // 内置
            rows.Add(new Row { Header = true, Title = "OBS 内置皮肤（随 OBS 安装，选中即用）" });
            List<ThemeInfo> builtIn = new List<ThemeInfo>();
            for (int i = 0; i < _themes.Count; i++)
                if (Ops.IsBuiltInSkin(_themes[i])) builtIn.Add(_themes[i]);
            // 排序：Classic 第一，其次 Acri, Original, Grey, Rachni, Light
            string[] order = new string[] { "com.obsproject.Yami.Classic", "com.obsproject.Yami.Acri", "com.obsproject.Yami.Original", "com.obsproject.Yami.Grey", "com.obsproject.Yami.Rachni", "com.obsproject.Yami.Light" };
            List<ThemeInfo> sorted = new List<ThemeInfo>();
            for (int k = 0; k < order.Length; k++)
                for (int i = 0; i < builtIn.Count; i++)
                    if (builtIn[i].Id == order[k] && !sorted.Contains(builtIn[i])) sorted.Add(builtIn[i]);
            for (int i = 0; i < builtIn.Count; i++) if (!sorted.Contains(builtIn[i])) sorted.Add(builtIn[i]);
            if (sorted.Count == 0)
            {
                rows.Add(new Row { Header = true, Title = builtIn.Count == 0 ? "（未检测到内置 Yami 系主题）" : "", Disabled = true });
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                ThemeInfo t = sorted[i];
                Row r = new Row();
                r.Title = t.Name;
                r.Sub = SkinSummary(t);
                r.Badge = t.Id == Catalog.DefaultSkinId ? "默认皮肤" : (t.Dark ? "深色" : "浅色");
                r.BadgeColor = t.Id == Catalog.DefaultSkinId ? Pal.Ok : (t.Dark ? Color.FromArgb(130, 170, 220) : Color.FromArgb(240, 200, 110));
                r.Data = t.Id;
                r.Obj = t;
                rows.Add(r);
            }

            // 在线已安装
            List<Row> onlineRows = new List<Row>();
            for (int i = 0; i < _themes.Count; i++)
            {
                ThemeInfo t = _themes[i];
                if (!Ops.IsInstalledOnlineSkin(_state, t)) continue;
                Row r = new Row();
                r.Title = t.Name + "  ·  " + ProviderNameOf(t);
                r.Sub = "在线皮肤 · " + (t.Dark ? "深色" : "浅色") + " · 基于 " + t.ParentId + " · 由本工具安装";
                r.Badge = "已下载";
                r.BadgeColor = Color.FromArgb(110, 170, 230);
                r.Data = t.Id;
                r.Obj = t;
                onlineRows.Add(r);
            }
            if (onlineRows.Count > 0)
            {
                rows.Add(new Row { Header = true, Title = "已下载的在线皮肤（用户主题目录）" });
                rows.AddRange(onlineRows);
            }
            else
            {
                rows.Add(new Row { Header = true, Title = "已下载的在线皮肤" });
                Row hint = new Row();
                hint.Title = "尚未安装在线皮肤";
                hint.Sub = "前往“在线资源”下载开源皮肤（如 Catppuccin for OBS，MIT 许可）";
                hint.Disabled = true;
                rows.Add(hint);
            }

            // 其它用户主题（只读展示）
            List<ThemeInfo> others = new List<ThemeInfo>();
            for (int i = 0; i < _themes.Count; i++)
            {
                ThemeInfo t = _themes[i];
                if (t.BuiltIn) continue;
                if (Ops.IsInstalledOnlineSkin(_state, t)) continue;
                if (Ops.IsOurFontId(t.Id)) continue;
                others.Add(t);
            }
            if (others.Count > 0)
            {
                rows.Add(new Row { Header = true, Title = "用户主题目录中的其它文件（非本工具创建，仅展示，不会被改动或删除）" });
                for (int i = 0; i < others.Count; i++)
                {
                    ThemeInfo t = others[i];
                    Row r = new Row();
                    r.Data = "other:" + t.Id;
                    r.Obj = t;
                    r.Disabled = true;
                    if (!t.Valid)
                    {
                        r.Title = t.Name + "（" + t.FileName + "）";
                        r.Sub = "主题文件无效，OBS 不会加载：" + t.InvalidReason;
                        r.Badge = "无效";
                        r.BadgeColor = Pal.Danger;
                    }
                    else
                    {
                        string kind = t.HasFontFamily && t.Extends.StartsWith("com.obsproject.Yami", StringComparison.Ordinal) && t.Author == "local" ? "旧版字体变体（非本工具创建，保留，仅展示）" : "用户自定义主题";
                        r.Title = t.Name;
                        r.Sub = kind + " · 继承 " + (string.IsNullOrEmpty(t.Extends) ? "（基础主题）" : t.Extends);
                        r.Badge = "只读";
                        r.BadgeColor = Pal.TextMuted;
                    }
                    rows.Add(r);
                }
            }

            string want = _skinId;
            int sel = -1;
            for (int i = 0; i < rows.Count; i++) if (!rows[i].Header && !rows[i].Disabled && rows[i].Data == want) { sel = i; break; }
            _skinList.SetRows(rows, sel);
            if (sel >= 0)
            {
                // SetRows 不会触发 SelectionChanged，这里手动刷新右侧详情，否则详情卡会一直是空白。
                ThemeInfo chosen = Ops.FindTheme(_themes, _skinId);
                if (chosen != null) UpdateSkinDetail(chosen);
                else UpdateSkinDetailFallback();
            }
            if (sel < 0)
            {
                // 当前皮肤不在列表中：仍用于预览与说明
                UpdateSkinDetailFallback();
                RefreshOverviewLabels();
            }
        }

        private string ProviderNameOf(ThemeInfo t)
        {
            string lbl = "";
            for (int i = 0; i < _state.Themes.Count; i++)
            {
                CreatedThemeRecord r = _state.Themes[i];
                if (!string.Equals(r.FilePath, t.FilePath, StringComparison.OrdinalIgnoreCase)) continue;
                for (int s = 0; s < Catalog.Skins.Length; s++)
                    for (int f = 0; f < Catalog.Skins[s].Files.Count; f++)
                        if (Catalog.Skins[s].Files[f].ThemeId == t.Id) return Catalog.Skins[s].Name;
                lbl = r.Label;
            }
            return string.IsNullOrEmpty(lbl) ? "在线皮肤" : lbl;
        }

        private static string SkinSummary(ThemeInfo t)
        {
            if (t.Id == "com.obsproject.Yami.Classic") return "OBS 默认 · 经典暗灰配色 · 直角面板 · 蓝色强调";
            if (t.Id == "com.obsproject.Yami.Acri") return "内置暗色 · 高对比深蓝黑强调";
            if (t.Id == "com.obsproject.Yami.Original") return "内置原始 Yami · 原生蓝灰配色";
            if (t.Id == "com.obsproject.Yami.Grey") return "内置中性灰度 · 纯灰阶配色";
            if (t.Id == "com.obsproject.Yami.Rachni") return "内置暗色 · 灰蓝底 + 玫红强调";
            if (t.Id == "com.obsproject.Yami.Light") return "内置浅色 · 明亮浅灰底 · 适合日间";
            return (t.Dark ? "深色" : "浅色") + " · " + t.KindLabel;
        }

        private void OnSkinRowSelected()
        {
            Row r = _skinList.SelectedRow;
            if (r == null || r.Disabled || r.Data.StartsWith("other:")) return;
            ThemeInfo t = r.Obj as ThemeInfo;
            if (t == null) return;
            _skinId = t.Id;
            _skinChosenByUser = true;
            _previewPalOverride = null;
            UpdateSkinDetail(t);
            RefreshOverviewLabels();
            SetStatus("预览皮肤：" + t.Name + "（尚未应用）");
        }

        private void UpdateSkinDetailFallback()
        {
            ThemeInfo t = Ops.FindTheme(_themes, _skinId);
            if (t != null) { UpdateSkinDetail(t); return; }
            _skinDetailName.Text = _skinId;
            _skinDetailMeta.Text = "未在当前 OBS 主题扫描结果中找到该主题";
            _skinDetailNote.Text = "它可能已被删除或来自其他版本。请选择其它皮肤，或点击“还原到初始状态”。";
            _skinStateLabel.Text = "当前预览沿用最接近的配色";
        }

        private void UpdateSkinDetail(ThemeInfo t)
        {
            if (_skinDetailName == null) return;
            _skinDetailName.Text = t.Name;
            string origin;
            if (t.BuiltIn) origin = "OBS 内置主题（" + t.KindLabel + "）";
            else if (Ops.IsInstalledOnlineSkin(_state, t)) origin = "在线开源皮肤（由本工具安装到用户主题目录）";
            else origin = "用户主题";
            _skinDetailMeta.Text = "id：" + t.Id + "    ·    " + origin + "    ·    " + (t.Dark ? "深色" : "浅色");
            _skinDetailNote.Text = "继承自：" + (string.IsNullOrEmpty(t.Extends) ? "（基础主题）" : t.Extends) + "    作者：" + (string.IsNullOrEmpty(t.Author) ? "—" : t.Author) + "\r\n" +
                "本工具只修改 user.ini 的 Theme 项来选择皮肤；不覆盖 OBS 安装目录中的任何文件。\r\n内置 Yami 系主题变体与 Catppuccin 皮肤均支持叠加本工具的字体变体。";
            _skinStateLabel.Text = "预览已选中，点击“应用到 OBS”后生效。";
            _skinStateLabel.ForeColor = Pal.TextMuted;
        }

        private void ResetSkinSelection()
        {
            string id = Catalog.DefaultSkinId;
            ThemeInfo t = Ops.FindTheme(_themes, id);
            _skinId = id;
            _skinChosenByUser = true;
            _previewPalOverride = null;
            UpdateSkinDetail(t ?? new ThemeInfo { Name = "Classic", Id = id, BuiltIn = true, Dark = true });
            RefreshOverviewLabels();
            int idx = _skinList.IndexOfData(id);
            if (idx >= 0) _skinList.SelectData(id);
            SetStatus("已选择 OBS 默认皮肤（Classic，尚未应用）");
        }
    }
}
