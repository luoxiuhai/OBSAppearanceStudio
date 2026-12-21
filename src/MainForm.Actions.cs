using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  应用 / 重置 / 还原（所有会写文件的入口都汇聚到这里）
        // =====================================================================

        /// <summary>把当前预览的“皮肤 + 字体”应用到 OBS。全程先确认、先备份、可回滚。</summary>
        private void ApplySelection()
        {
            if (_busy) { ShowInfo("正在下载或安装资源，请稍候再应用外观。"); return; }
            if (_obs == null || !_obs.Found) { ShowError("未检测到 OBS Studio，无法应用外观。\r\n请先安装 OBS Studio 并启动一次生成 user.ini，然后按 F5 重新检测。"); return; }
            if (!File.Exists(_obs.UserIniPath)) { ShowError("找不到 OBS 配置文件：\r\n" + _obs.UserIniPath + "\r\n请先启动一次 OBS Studio，让它生成 user.ini，再回到本工具应用。"); return; }

            // 目标皮肤
            ThemeInfo skin = Ops.FindTheme(_themes, _skinId);
            if (skin == null || !Ops.CanApplyAsSkin(_state, skin))
            {
                ShowInfo("所选皮肤当前不可用（可能已被卸载或文件缺失），已改为 OBS 默认皮肤 Classic。");
                _skinId = Catalog.DefaultSkinId;
                _skinChosenByUser = true;
                _previewPalOverride = null;
                skin = Ops.FindTheme(_themes, _skinId);
                if (skin == null || !Ops.CanApplyAsSkin(_state, skin)) { ShowError("找不到可用的皮肤（包括默认皮肤 Classic）。请确认 OBS 安装完整后按 F5 重新检测。"); return; }
                RefreshSkinRows(false);
            }

            // 目标字体
            string fam = (_fontFamily ?? "").Trim();
            string disp = string.IsNullOrEmpty(_fontDisplay) ? fam : _fontDisplay;
            if (fam.Length > 0 && !FontCatalog.IsFamilyAvailable(fam))
            {
                ShowError("字体“" + fam + "”当前不可用（可能尚未安装完成，或需要重启系统后才会出现在系统中）。\r\n请重新选择字体，或点“恢复皮肤默认字体”。");
                return;
            }

            // 确认框：列出将要改动的内容
            string curTheme = Ops.SafeIniTheme(_obs) ?? "";
            string curDesc;
            if (string.Equals(curTheme, skin.Id, StringComparison.Ordinal)) curDesc = skin.Name + "（默认字体）";
            else
            {
                ThemeInfo ct = Ops.FindTheme(_themes, curTheme);
                curDesc = ct != null ? ct.Name + (ct.Id == skin.Id ? "（默认字体）" : "") : curTheme;
            }
            string fontLine = fam.Length > 0 ? disp + "  [" + fam + "]" : "不使用额外字体（跟随皮肤默认）";
            string targetLine = fam.Length > 0 ? "字体变体 " + OvtWriter.IdPrefix + FontCatalog.Slug(fam).ToLowerInvariant() + "（extends " + skin.Id + "）" : skin.Id;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("即将把以下外观应用到 OBS：");
            sb.AppendLine();
            sb.AppendLine("  皮肤：" + skin.Name + "  [" + skin.Id + "]");
            sb.AppendLine("  字体：" + fontLine);
            sb.AppendLine();
            sb.AppendLine("OBS 当前生效的主题：" + curDesc);
            sb.AppendLine("写入后的 [Appearance] Theme：" + targetLine);
            sb.AppendLine();
            sb.AppendLine("只修改 user.ini 中的 Theme 一行，字体缩放（FontScale）与界面密度（Density）保持不变。");
            if (fam.Length > 0) sb.AppendLine("将把字体变体主题文件写入 OBS 用户主题目录（不覆盖任何已有文件）。");
            sb.AppendLine("修改前会自动备份 user.ini，备份校验通过后才会写入；失败会回滚。");
            if (_obs.Running) sb.AppendLine();
            if (_obs.Running) sb.AppendLine("注意：OBS 正在运行。写入后请手动完全退出并重新启动 OBS 使新外观生效；不要让 OBS 在退出时覆盖设置。");
            sb.AppendLine();
            sb.Append("确定要继续吗？");

            if (MessageBox.Show(this, sb.ToString(), "确认应用到 OBS", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;

            SetBusyCursor(true);
            _busy = true;
            _busyKind = "apply";
            RefreshOnlineStatus();
            try
            {
                OpResult r = Ops.Apply(_obs, _state, skin.Id, fam, disp);
                if (r.Ok)
                {
                    if (r.Changed)
                    {
                        _state.LastAppliedSkin = skin.Id;
                        _state.LastAppliedFont = fam;
                        try { _state.Save(); } catch { }
                    }
                    Rescan(false);
                    string msg = r.Info;
                    if (r.Changed)
                    {
                        msg += "\r\n\r\n备份文件：" + r.BackupPath +
                               "\r\nuser.ini SHA256：" + ShortSha(r.ShaBefore) + " … → " + ShortSha(r.ShaAfter) + " …" +
                               (_obs.Running ? "\r\n\r\n请手动完全退出并重新启动 OBS，新外观才会显示。" : "\r\n\r\n现在启动 OBS 即可看到新外观。");
                    }
                    SetStatus("已应用：" + skin.Name + " · " + (fam.Length > 0 ? disp : "皮肤默认字体"));
                    ShowInfo(msg);
                }
                else
                {
                    SetStatus("应用失败，OBS 配置未被更改（或已回滚）");
                    ShowError("应用失败：" + r.Error + "\r\n\r\nOBS 的 user.ini 未被更改（若写入中途失败已自动回滚）。");
                }
            }
            catch (Exception ex)
            {
                Util.Log("ApplySelection: " + ex);
                SetStatus("应用失败");
                ShowError("应用时发生意外错误：" + ex.Message);
            }
            finally
            {
                _busy = false;
                _busyKind = "";
                SetBusyCursor(false);
                try { RefreshOnlineStatus(); RefreshOverviewLabels(); } catch { }
            }
        }

        /// <summary>仅在预览中重置为 OBS 默认外观（不写入任何文件）。</summary>
        private void ResetSelection()
        {
            _fontFamily = "";
            _fontDisplay = "";
            _fontSource = "default";
            _skinId = Catalog.DefaultSkinId;
            _skinChosenByUser = true;
            _previewPalOverride = null;
            _previewPalLabel = "";
            UpdateSkinDetailOrFallback();
            UpdateFontDetail();
            RefreshFontRows(false);
            RefreshSkinRows(false);
            RefreshOverviewLabels();
            SetStatus("已将预览恢复为 OBS 默认外观（Classic + 皮肤默认字体），尚未应用");
        }

        private void UpdateSkinDetailOrFallback()
        {
            ThemeInfo t = Ops.FindTheme(_themes, _skinId);
            if (t != null) UpdateSkinDetail(t);
            else
            {
                _skinId = Catalog.DefaultSkinId;
                _previewPalOverride = null;
                UpdateSkinDetailFallback();
            }
        }

        /// <summary>一键还原：user.ini 回到首次使用前，卸载本工具装的字体，删除本工具创建的主题。</summary>
        private void DoRestore()
        {
            if (_busy) { ShowInfo("正在下载或安装资源，请稍候再还原。"); return; }
            if (_obs == null || !_obs.Found) { ShowError("未检测到 OBS Studio，无法还原。"); return; }
            if (_state == null || !_state.HasOrigin)
            {
                ShowInfo("当前没有需要还原的修改：本工具还没有对 OBS 应用过任何外观（没有初始配置备份记录）。");
                return;
            }
            string curSha = File.Exists(_obs.UserIniPath) ? Util.Sha256File(_obs.UserIniPath) : "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("确定要一键还原到本工具首次修改之前的状态吗？");
            sb.AppendLine();
            if (string.Equals(curSha, _state.OriginSha, StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("· user.ini 当前已经与初始状态一致，不会改写。");
            else
            {
                sb.AppendLine("· 将当前 user.ini 另存为新的备份（before-restore）；");
                sb.AppendLine("· 用初始备份覆盖 user.ini，并校验 SHA256 必须与初始值完全一致。");
            }
            sb.AppendLine("· 初始状态记录的主题：" + DescribeThemeId(_state.OriginTheme));
            sb.AppendLine("· 将卸载本工具为当前用户安装的在线字体 " + _state.Fonts.Count + " 个（移除 HKCU 字体注册项与字体文件）；");
            sb.AppendLine("· 将删除本工具创建的字体变体 / 在线皮肤主题文件 " + _state.Themes.Count + " 个；");
            sb.AppendLine("· 不会改动 OBS 安装目录、已有的用户主题文件或其它系统字体。");
            sb.AppendLine();
            sb.Append("还原后本工具记录的安装历史会保留，但可用字体与皮肤将回到首次使用前。是否继续？");
            if (MessageBox.Show(this, sb.ToString(), "还原到初始状态", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;

            SetBusyCursor(true);
            _busy = true;
            _busyKind = "restore";
            try
            {
                OpResult r = Ops.RestoreOrigin(_obs, _state);
                if (r.Ok)
                {
                    _fontFamily = ""; _fontDisplay = ""; _fontSource = "default";
                    _skinId = Catalog.DefaultSkinId;
                    _previewPalOverride = null;
                    _previewPalLabel = "";
                    Rescan(false);
                    RefreshPreviewPanels();
                    SetStatus("已还原到初始状态，user.ini SHA256 = " + ShortSha(r.ShaAfter) + "…");
                    string msg = r.Info + "\r\n\r\n当前 user.ini SHA256 = " + r.ShaAfter;
                    if (!string.IsNullOrEmpty(r.BackupPath)) msg += "\r\n还原前的配置已另存备份：" + r.BackupPath;
                    if (_obs.Running) msg += "\r\n\r\nOBS 正在运行：请手动重启 OBS 以使还原生效。";
                    ShowInfo(msg);
                }
                else
                {
                    SetStatus("还原未完全成功");
                    ShowError("还原未完全成功：" + r.Error);
                    Rescan(false);
                }
            }
            catch (Exception ex)
            {
                Util.Log("DoRestore: " + ex);
                ShowError("还原时发生意外错误：" + ex.Message);
            }
            finally
            {
                _busy = false;
                _busyKind = "";
                SetBusyCursor(false);
                try { RefreshOverviewLabels(); } catch { }
            }
        }
    }
}
