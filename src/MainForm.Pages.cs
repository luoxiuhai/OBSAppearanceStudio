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
        //  概览页
        // =====================================================================

        private void BuildOverview()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            // 左列：OBS 信息 + 操作
            Label cap = MakeLabel("概览", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(420), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("查看 OBS 当前外观，选择字体与皮肤后在预览中确认，再应用到 OBS。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(620), U.Px(22));
            p.Controls.Add(sub);

            int x0 = U.Px(24), w0 = U.Px(508);
            int y = U.Px(86);
            // MakeCard 内部会把卡片加入 p；卡内文字必须挂到 card 上（相对 card 的坐标），
            // 否则后添加的不透明卡片会盖住先加入 p 的标签与按钮。
            Panel cardObs = MakeCard(p, x0, y, w0, U.Px(238), "OBS STUDIO");
            int lx = U.Px(16), lw = w0 - U.Px(32);
            Label lObs = AddCardLabel(cardObs, "OBS Studio", 8.25f, Pal.TextMuted, true, lx, 38, 160, 18);
            _ovObs = AddCardLabel(cardObs, "", 10f, Pal.Text, true, lx, 58, lw, 24);
            _ovObs.AutoEllipsis = true;

            AddCardLabel(cardObs, "配置文件 user.ini", 8.25f, Pal.TextMuted, true, lx, 90, 200, 18);
            _ovIni = AddCardLabel(cardObs, "", 9f, Pal.Text, false, lx, 110, lw, 22);
            _ovIni.AutoEllipsis = true;

            AddCardLabel(cardObs, "当前生效的外观（Theme）", 8.25f, Pal.TextMuted, true, lx, 142, 260, 18);
            _ovTheme = AddCardLabel(cardObs, "", 10f, Pal.Text, true, lx, 162, lw, 24);
            _ovTheme.AutoEllipsis = true;

            _ovState = AddCardLabel(cardObs, "", 8.75f, Pal.TextMuted, false, lx, 194, lw, 38);
            _ovState.AutoEllipsis = true;

            // 待应用选择卡片
            int y2 = U.Px(338);
            Panel cardSel = MakeCard(p, x0, y2, w0, U.Px(172), "待应用的更改");
            AddCardLabel(cardSel, "皮肤 / 字体", 8.25f, Pal.TextMuted, true, lx, 36, 200, 18);
            _ovSel = AddCardLabel(cardSel, "", 11f, Pal.Text, true, lx, 56, lw, 26);
            _ovSel.AutoEllipsis = true;
            _ovSelNote = AddCardLabel(cardSel, "", 9f, Pal.TextMuted, false, lx, 84, lw, 22);
            _ovSelNote.AutoEllipsis = true;
            AddCardLabel(cardSel, "应用前会自动备份 user.ini；本工具只修改外观主题项，不会关闭或重启 OBS。", 8.5f, Pal.TextDim, false, lx, 106, lw, 20);

            _ovApply = MakeButton("应用到 OBS", U.Px(16), U.Px(130), U.Px(150), U.Px(34), CButtonKind.Accent, delegate { ApplyFromOverview(); });
            cardSel.Controls.Add(_ovApply);
            CButton bRestore = MakeButton("还原到初始状态", U.Px(176), U.Px(130), U.Px(140), U.Px(34), CButtonKind.Normal, delegate { DoRestore(); });
            cardSel.Controls.Add(bRestore);

            // 右列：实时预览
            Label pvCap = MakeLabel("实时预览", 11.5f, Pal.Text, true);
            pvCap.Bounds = new Rectangle(U.Px(558), U.Px(14), U.Px(300), U.Px(26));
            p.Controls.Add(pvCap);
            // 预览说明行：直接自绘，避免 Label 在半透明重绘序列里出现残影/裁切。
            _ovPvCaption = new Label();
            _ovPvCaption.AutoSize = false;
            _ovPvCaption.ForeColor = Pal.TextMuted;
            _ovPvCaption.Font = U.GetFont(9f, FontStyle.Regular);
            _ovPvCaption.UseMnemonic = false;
            _ovPvCaption.Bounds = new Rectangle(U.Px(556), U.Px(41), U.Px(468), U.Px(24));
            _ovPvCaption.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.Clear(Pal.Win);
                TextRenderer.DrawText(e.Graphics, _ovPvCaption.Text, _ovPvCaption.Font,
                    new Rectangle(0, 0, _ovPvCaption.Width, _ovPvCaption.Height), _ovPvCaption.ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            };
            p.Controls.Add(_ovPvCaption);
            _pvOverview = new PreviewPanel();
            _pvOverview.Bounds = new Rectangle(U.Px(556), U.Px(72), U.Px(468), U.Px(360));
            _pvOverview.Caption = "示意图，实际效果取决于 OBS 版本与主题";
            p.Controls.Add(_pvOverview);

            // 提示框
            p.Controls.Add(MakeInfoStrip(U.Px(556), U.Px(448), U.Px(468), U.Px(62), "i", "小贴士",
                "界面字体通过“字体变体主题”实现，只覆写字体、不改变皮肤配色；所有更改在重启 OBS 后生效。", Pal.Ok));
        }

        private Label _ovSel, _ovSelNote, _ovPvCaption;

        /// <summary>画一张带标题条的 Classic 面板。</summary>
        private Panel MakeCard(Panel parent, int x, int y, int w, int h, string title)
        {
            Panel card = new Panel();
            card.Bounds = new Rectangle(x, y, w, h);
            card.BackColor = Pal.Panel;
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Pal.Fill(g, new Rectangle(0, 0, card.Width, card.Height), Pal.Panel);
                int hh = U.Px(28);
                Pal.Fill(g, new Rectangle(0, 0, card.Width, hh), Pal.PanelHead);
                Pal.Fill(g, new Rectangle(0, hh - 1, card.Width, 1), Pal.Border);
                Pal.DrawBorder(g, new Rectangle(0, 0, card.Width, card.Height), Pal.PanelHead);
                TextRenderer.DrawText(g, title, U.GetFont(9.25, FontStyle.Bold), new Rectangle(0, 0, card.Width, hh), Pal.Text, Pal.CenterMid);
            };
            parent.Controls.Add(card);
            return card;
        }

        private Label AddCardLabel(Panel card, string text, float pt, Color col, bool bold, int x, int y, int w, int h)
        {
            Label l = MakeLabel(text, pt, col, bold);
            l.Bounds = new Rectangle(U.Px(x), U.Px(y), U.Px(w), U.Px(h));
            l.BackColor = Pal.Panel;
            card.Controls.Add(l);
            return l;
        }

        private Panel MakeInfoStrip(int x, int y, int w, int h, string mark, string title, string text, Color accent)
        {
            Panel s = new Panel();
            s.Bounds = new Rectangle(x, y, w, h);
            s.BackColor = Pal.Panel;
            s.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Pal.Fill(g, new Rectangle(0, 0, s.Width, s.Height), Pal.Panel);
                Pal.Fill(g, new Rectangle(0, 0, U.Px(3), s.Height), accent);
                Pal.DrawBorder(g, new Rectangle(0, 0, s.Width, s.Height), Pal.PanelHead);
                Rectangle markR = new Rectangle(U.Px(14), U.Px(14), U.Px(22), U.Px(22));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(34, accent))) g.FillEllipse(b, markR);
                using (Pen p = new Pen(accent, 1.5f)) g.DrawEllipse(p, markR);
                TextRenderer.DrawText(g, mark, U.GetFont(9.5, FontStyle.Bold), markR, accent, Pal.CenterMid);
                TextRenderer.DrawText(g, title, U.GetFont(9.25, FontStyle.Bold), new Rectangle(U.Px(46), U.Px(8), s.Width - U.Px(56), U.Px(20)), Pal.Text, Pal.LeftMid);
                // 正文允许自然换行到两行：底部只留 8 DIP 边距，避免第二行被裁掉。
                TextRenderer.DrawText(g, text, U.GetFont(8.75), new Rectangle(U.Px(46), U.Px(26), s.Width - U.Px(56), s.Height - U.Px(34)), Pal.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            };
            return s;
        }

        private void RefreshOverviewLabels()
        {
            if (_obs == null) return;
            if (!_obs.Found)
            {
                _ovObs.Text = "未检测到 OBS Studio —— 可继续浏览，检测到后即可应用";
                _ovObs.ForeColor = Pal.Warn;
            }
            else
            {
                _ovObs.Text = "OBS Studio " + _obs.Version + (_obs.Running ? "  ·  正在运行" : "  ·  未运行");
                _ovObs.ForeColor = _obs.Running ? Pal.Warn : Pal.Text;
            }
            _ovIni.Text = _obs.UserIniPath;
            string theme = Ops.SafeIniTheme(_obs);
            if (theme == null) { _ovTheme.Text = "未找到 user.ini（请先启动一次 OBS）"; _ovTheme.ForeColor = Pal.Warn; }
            else
            {
                string label = DescribeThemeId(theme);
                _ovTheme.Text = label + "   [" + theme + "]";
                _ovTheme.ForeColor = label.StartsWith("未知") ? Pal.Warn : Pal.Text;
            }
            _ovState.Text = "已记录初始配置备份：" + (_state.HasOrigin ? "是（SHA256 " + ShortSha(_state.OriginSha) + "…）" : "否（首次应用时自动创建）") +
                (_obs.Running ? "\r\n提示：OBS 正在运行，修改后请手动重启 OBS 生效；本工具不会关闭 OBS。" : "\r\nOBS 当前未运行，应用后启动 OBS 即可看到新外观。");

            string fam = string.IsNullOrEmpty(_fontFamily) ? "（皮肤默认字体）" : _fontDisplay;
            _ovSel.Text = SkinNameForPreview() + "  +  " + fam;
            _ovSelNote.Text = "字体：" + (_fontSource == "default" ? "跟随皮肤默认" : (_fontSource == "online" ? "在线开源字体（当前用户）" : "系统自带字体")) + "    ·    皮肤：" + (_skinId.StartsWith("com.obsproject.") ? "内置" : "在线安装");
            _ovPvCaption.Text = "预览：" + _fontFamilyLabel() + "    配色：" + SkinNameForPreview();
            RefreshPreviewPanels();
            if (_ovApply != null) _ovApply.Enabled = _obs.Found && File.Exists(_obs.UserIniPath) && !_busy;
        }

        private void RefreshPreviewPanels()
        {
            SkinPalette pal = _previewPalOverride ?? Catalog.PaletteFor(_skinId);
            PreviewPanel[] pvs = new PreviewPanel[] { _pvOverview, _pvFont, _pvSkin };
            for (int i = 0; i < pvs.Length; i++)
            {
                if (pvs[i] == null) continue;
                pvs[i].Skin = pal;
                pvs[i].Family = _fontFamily;
                pvs[i].Invalidate();
            }
        }

        private string _fontFamilyLabel()
        {
            if (string.IsNullOrEmpty(_fontFamily)) return "皮肤默认字体";
            return _fontDisplay + " (" + _fontFamily + ")";
        }

        private SkinPalette _previewPalOverride;
        private string _previewPalLabel = "";
        private string SkinNameForPreview()
        {
            if (_previewPalOverride != null) return _previewPalLabel;
            ThemeInfo t = Ops.FindTheme(_themes, _skinId);
            return t != null ? t.Name : _skinId;
        }

        private static string ShortSha(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length > 12 ? s.Substring(0, 12) : s;
        }

        private string DescribeThemeId(string id)
        {
            ThemeInfo t = Ops.FindTheme(_themes, id);
            if (t != null) return t.Name + (t.BuiltIn ? "（内置）" : "（用户）");
            if (Ops.IsOurFontId(id)) return "字体变体 " + id;
            return "未知主题 " + id;
        }

        private void ApplyFromOverview()
        {
            ApplySelection();
        }
    }
}
