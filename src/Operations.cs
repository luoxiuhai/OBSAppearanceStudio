using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ObsAppearanceStudio
{
    internal sealed class OpResult
    {
        public bool Ok;
        public string Error = "";
        public string Info = "";
        public string Theme = "";
        public string BackupPath = "";
        public string ShaBefore = "";
        public string ShaAfter = "";
        public bool Changed;
    }

    /// <summary>
    /// 所有会改动 OBS 的操作集中在这里：先备份、校验、记录，失败尽量回滚。
    /// 只触碰：user.ini 的 [Appearance] Theme、%APPDATA%\obs-studio\themes 下由本工具创建的文件、
    /// 当前用户字体目录与 HKCU 字体注册表。绝不改动 OBS 安装目录与用户已有的主题文件。
    /// </summary>
    internal static class Ops
    {
        public static string Now() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }

        public static string Backup(ObsInfo obs, string tag)
        {
            if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
            string ini = obs.UserIniPath;
            if (!File.Exists(ini)) throw new FileNotFoundException("找不到 OBS 配置文件 user.ini，请先启动一次 OBS。", ini);
            if (!Directory.Exists(obs.BackupsDir)) Directory.CreateDirectory(obs.BackupsDir);
            string baseName = "user.ini." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + (string.IsNullOrEmpty(tag) ? "" : "-" + tag) + ".bak";
            string path = Path.Combine(obs.BackupsDir, baseName);
            int n = 2;
            while (File.Exists(path))
            {
                path = Path.Combine(obs.BackupsDir, "user.ini." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + (string.IsNullOrEmpty(tag) ? "" : "-" + tag) + "-" + n + ".bak");
                n++;
            }
            string before = Util.Sha256File(ini);
            File.Copy(ini, path, false);
            string after = Util.Sha256File(path);
            if (!string.Equals(before, after, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(path); } catch { }
                throw new IOException("备份校验失败，未做任何修改。");
            }
            Util.Log("已备份 user.ini -> " + path);
            return path;
        }

        private static void NoteOrigin(State state, string beforeSha, string beforeTheme, string backupPath)
        {
            if (string.IsNullOrEmpty(state.OriginSha))
            {
                state.OriginSha = beforeSha;
                state.OriginTheme = beforeTheme == null ? "" : beforeTheme;
                state.OriginIniPath = backupPath;
            }
        }

        public static string SafeIniTheme(ObsInfo obs)
        {
            try
            {
                if (!File.Exists(obs.UserIniPath)) return null;
                return UserIni.Load(obs.UserIniPath).Theme;
            }
            catch { return null; }
        }

        public static bool IsOurFontId(string id)
        {
            return !string.IsNullOrEmpty(id) && id.StartsWith(OvtWriter.IdPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsOurFontFile(string path)
        {
            try
            {
                return string.Equals(Path.GetExtension(path), ".ovt", StringComparison.OrdinalIgnoreCase) &&
                       Path.GetFileName(path).StartsWith(OvtWriter.FilePrefix, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        /// <summary>解析本工具生成的字体变体：取得字体族、显示名、父主题等。</summary>
        public static bool TryParseFontOvt(string path, out string family, out string extends, out bool dark, out string displayName)
        {
            family = ""; extends = ""; dark = true; displayName = "";
            try
            {
                if (!File.Exists(path) || !IsOurFontFile(path)) return false;
                string text = File.ReadAllText(path, Encoding.UTF8);
                Dictionary<string, string> meta = ThemeScanner.ParseMeta(text);
                string v;
                if (meta.TryGetValue("extends", out v)) extends = v;
                if (meta.TryGetValue("name", out v)) displayName = v;
                if (meta.TryGetValue("dark", out v)) dark = string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                Match m = Regex.Match(text, @"font-family\s*:\s*'((?:[^'\\]|\\.)*)'");
                if (!m.Success) return false;
                family = m.Groups[1].Value.Replace("\\'", "'").Replace("\\\\", "\\");
                return family.Length > 0 && extends.Length > 0;
            }
            catch { return false; }
        }

        /// <summary>OBS 内置、可见、有效的 Yami 系变体即界面皮肤。</summary>
        public static bool IsBuiltInSkin(ThemeInfo t)
        {
            return t != null && t.BuiltIn && t.Valid && t.IsVisible && !t.IsHighContrast && !t.IsBase &&
                   t.Id.StartsWith("com.obsproject.Yami", StringComparison.Ordinal);
        }

        public static bool IsInstalledOnlineSkin(State state, ThemeInfo t)
        {
            if (t == null || state == null) return false;
            CreatedThemeRecord r = state.FindTheme(t.FilePath);
            return r != null && (r.Kind == "skin" || r.Kind == "skin-variant");
        }

        /// <summary>该主题是否允许作为皮肤应用。</summary>
        public static bool CanApplyAsSkin(State state, ThemeInfo t)
        {
            if (t == null || !t.Valid) return false;
            return IsBuiltInSkin(t) || IsInstalledOnlineSkin(state, t);
        }

        public static ThemeInfo FindTheme(List<ThemeInfo> themes, string id)
        {
            if (themes == null || id == null) return null;
            for (int i = 0; i < themes.Count; i++)
                if (string.Equals(themes[i].Id, id, StringComparison.Ordinal)) return themes[i];
            return null;
        }

        private static string PickFallback(ObsInfo obs, List<ThemeInfo> themes, State state, HashSet<string> exclude)
        {
            string[] cand = new string[] { state == null ? "" : state.OriginTheme, Catalog.DefaultSkinId, "com.obsproject.Yami.Original", "com.obsproject.Yami.Grey", "com.obsproject.Yami.Acri", "com.obsproject.Yami.Rachni", "com.obsproject.Yami.Light" };
            for (int i = 0; i < cand.Length; i++)
            {
                string id = cand[i];
                if (string.IsNullOrEmpty(id) || IsOurFontId(id)) continue;
                if (exclude != null && exclude.Contains(id)) continue;
                ThemeInfo t = FindTheme(themes, id);
                if (t != null && t.Valid && t.IsVisible) return t.Id;
            }
            return Catalog.DefaultSkinId;
        }

        private static void WriteThemeAndVerify(ObsInfo obs, string themeId, string expectedBeforeSha, out string afterSha)
        {
            UserIni ini = UserIni.Load(obs.UserIniPath);
            if (!string.Equals(ini.Sha256, expectedBeforeSha, StringComparison.OrdinalIgnoreCase))
                throw new IOException("user.ini 在操作期间被其他程序修改，请关闭 OBS 后重试。");
            ini.SetTheme(themeId);
            ini.Save();
            UserIni check = UserIni.Load(obs.UserIniPath);
            if (!string.Equals(check.Theme, themeId, StringComparison.Ordinal))
                throw new IOException("写入后校验失败：Theme 未生效。");
            if (!string.Equals(check.Sha256, ini.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("写入后校验失败：文件校验和不一致。");
            afterSha = check.Sha256;
        }

        private static void AddHistory(State state, string backup, string shaBefore, string shaAfter, string themeBefore, string themeAfter, string note)
        {
            HistoryEntry h = new HistoryEntry();
            h.Time = Now();
            h.BackupPath = backup == null ? "" : backup;
            h.ShaBefore = shaBefore == null ? "" : shaBefore;
            h.ShaAfter = shaAfter == null ? "" : shaAfter;
            h.ThemeBefore = themeBefore == null ? "" : themeBefore;
            h.ThemeAfter = themeAfter == null ? "" : themeAfter;
            h.Note = note == null ? "" : note;
            state.History.Add(h);
        }

        /// <summary>
        /// 应用外观。skinId：内置皮肤或本工具安装的在线皮肤变体；fontFamily 为空表示使用皮肤默认字体，
        /// 非空则由本工具生成字体变体 .ovt（extends 当前皮肤）并把 Theme 指向它。
        /// 若 skinId 本身是本工具之前生成的字体变体，则自动换算为父皮肤 + 对应字体。
        /// </summary>
        public static OpResult Apply(ObsInfo obs, State state, string skinId, string fontFamily, string fontDisplay)
        {
            OpResult r = new OpResult();
            string backupPath = null;
            string ovtPath = null;
            bool ovtExistedBefore = false;
            byte[] ovtBeforeBytes = null;
            try
            {
                if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
                if (!File.Exists(obs.UserIniPath)) throw new FileNotFoundException("找不到 OBS 配置文件 user.ini，请先启动一次 OBS。");
                if (state == null) throw new ArgumentNullException("state");
                fontFamily = (fontFamily ?? "").Trim();
                fontDisplay = (fontDisplay ?? "").Trim();
                if (fontFamily.Length > 0 && (fontFamily.IndexOf('\'') >= 0 || fontFamily.IndexOf('\\') >= 0 || fontFamily.IndexOf('\n') >= 0 || fontFamily.IndexOf('\r') >= 0))
                    throw new InvalidOperationException("字体族名包含不支持的字符。");

                List<ThemeInfo> themes = ThemeScanner.Scan(obs);
                ThemeInfo skin = FindTheme(themes, skinId);
                if (skin == null) throw new InvalidOperationException("所选皮肤不存在：" + skinId);

                // 直接选中了本工具的字体变体
                if (IsOurFontId(skin.Id) && IsOurFontFile(skin.FilePath))
                {
                    string fam, ext, disp; bool dark;
                    if (!TryParseFontOvt(skin.FilePath, out fam, out ext, out dark, out disp))
                        throw new InvalidOperationException("字体变体文件已损坏，无法读取。");
                    skin = FindTheme(themes, ext);
                    if (skin == null) throw new InvalidOperationException("字体变体依赖的皮肤不存在：" + ext);
                    if (fontFamily.Length == 0) { fontFamily = fam; fontDisplay = disp; }
                }
                if (!CanApplyAsSkin(state, skin))
                    throw new InvalidOperationException("该主题不允许通过本工具应用（仅支持 OBS 内置 Yami 系皮肤与本工具安装在线的皮肤）。");

                string fontName = "";
                if (fontFamily.Length > 0)
                {
                    if (fontDisplay.Length == 0) fontDisplay = fontFamily;
                    if (!FontCatalog.IsFamilyAvailable(fontFamily))
                        throw new InvalidOperationException("字体“" + fontFamily + "”当前不可用（可能尚未安装或需要重启系统），请重新选择。");
                    fontName = fontFamily;
                }

                UserIni cur = UserIni.Load(obs.UserIniPath);
                string beforeSha = cur.Sha256;
                string beforeTheme = cur.Theme;

                string targetId;
                string desiredOvt = "";
                if (fontName.Length > 0)
                {
                    ovtPath = OvtWriter.FontOvtPath(obs, fontName);
                    ovtExistedBefore = File.Exists(ovtPath);
                    if (ovtExistedBefore) ovtBeforeBytes = File.ReadAllBytes(ovtPath);
                    desiredOvt = OvtWriter.BuildFontOvt(fontName, skin.Id, skin.Dark, fontDisplay);
                    targetId = OvtWriter.IdPrefix + FontCatalog.Slug(fontName).ToLowerInvariant();
                }
                else
                {
                    targetId = skin.Id;
                }

                // 仅当 Theme 已指向目标、且（若有字体变体）现有 .ovt 内容与期望完全一致时才视为无需修改。
                // 换皮肤但沿用同一字体时 Theme id 不变，而 .ovt 的 extends/name 需要改写，不能走捷径。
                bool ovtSame = true;
                if (fontName.Length > 0)
                {
                    if (!ovtExistedBefore) ovtSame = false;
                    else
                    {
                        string oldText = File.ReadAllText(ovtPath, Encoding.UTF8);
                        ovtSame = string.Equals(oldText.Replace("\r\n", "\n"), desiredOvt, StringComparison.Ordinal);
                    }
                }
                if (string.Equals(beforeTheme, targetId, StringComparison.Ordinal) && ovtSame)
                {
                    r.Ok = true;
                    r.Changed = false;
                    r.Theme = targetId;
                    r.ShaBefore = beforeSha; r.ShaAfter = beforeSha;
                    r.Info = "当前已经是该外观，无需修改。";
                    // 即便无需修改也同步状态，保证“已应用”记录准确
                    state.LastAppliedSkin = skin.Id;
                    state.LastAppliedFont = fontName;
                    state.Save();
                    return r;
                }
                if (fontName.Length > 0)
                {
                    Util.AtomicWrite(ovtPath, new UTF8Encoding(false).GetBytes(desiredOvt));
                }

                backupPath = Backup(obs, "");
                NoteOrigin(state, beforeSha, beforeTheme, backupPath);
                r.BackupPath = backupPath;

                string afterSha;
                try
                {
                    WriteThemeAndVerify(obs, targetId, beforeSha, out afterSha);
                }
                catch
                {
                    // 回滚 ovt
                    try
                    {
                        if (fontName.Length > 0)
                        {
                            if (ovtExistedBefore && ovtBeforeBytes != null) Util.AtomicWrite(ovtPath, ovtBeforeBytes);
                            else if (!ovtExistedBefore && File.Exists(ovtPath)) File.Delete(ovtPath);
                        }
                    }
                    catch { }
                    throw;
                }

                if (fontName.Length > 0)
                {
                    CreatedThemeRecord rec = state.FindTheme(ovtPath);
                    if (rec == null)
                    {
                        rec = new CreatedThemeRecord();
                        rec.FilePath = ovtPath;
                        rec.Kind = "font-ovt";
                        rec.CreatedAt = Now();
                        state.Themes.Add(rec);
                    }
                    rec.Id = targetId;
                    rec.Label = "界面字体 - " + fontDisplay + "（基于 " + skin.Name + "）";
                }

                state.LastAppliedSkin = skin.Id;
                state.LastAppliedFont = fontName;
                string note = fontName.Length > 0 ? "应用字体 “" + fontName + "” + 皮肤 “" + skin.Name + "”" : "应用皮肤 “" + skin.Name + "”（默认字体）";
                AddHistory(state, backupPath, beforeSha, afterSha, beforeTheme, targetId, note);
                state.Save();

                r.Ok = true; r.Changed = true; r.Theme = targetId; r.ShaBefore = beforeSha; r.ShaAfter = afterSha;
                r.Info = note;
                Util.Log("应用成功：" + note + " Theme=" + targetId + " SHA256=" + afterSha);
                return r;
            }
            catch (Exception ex)
            {
                Util.Log("应用失败：" + ex);
                r.Ok = false;
                r.Error = ex.Message;
                r.BackupPath = backupPath;
                return r;
            }
        }

        /// <summary>卸载一个在线字体（当前用户级）。若正在使用其字体变体，先切回可用皮肤。</summary>
        public static OpResult RemoveOnlineFont(ObsInfo obs, State state, string registryValue)
        {
            OpResult r = new OpResult();
            try
            {
                if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
                InstalledFontRecord rec = state.FindFont(registryValue);
                if (rec == null) throw new InvalidOperationException("未找到该字体的安装记录。");
                string backupPath = null;
                string beforeSha = "", beforeTheme = "";
                bool switched = false;
                string fallback = "";
                List<ThemeInfo> themes = ThemeScanner.Scan(obs);
                string curTheme = SafeIniTheme(obs);
                string fontId = OvtWriter.IdPrefix + FontCatalog.Slug(rec.Family).ToLowerInvariant();
                List<CreatedThemeRecord> toDelete = new List<CreatedThemeRecord>();
                for (int i = 0; i < state.Themes.Count; i++)
                {
                    CreatedThemeRecord t = state.Themes[i];
                    if (t.Kind == "font-ovt" && (string.Equals(t.Id, fontId, StringComparison.OrdinalIgnoreCase) || IsOurFontFile(t.FilePath) && Path.GetFileName(t.FilePath).IndexOf(FontCatalog.Slug(rec.Family), StringComparison.OrdinalIgnoreCase) >= 0))
                        toDelete.Add(t);
                }
                bool active = false;
                for (int i = 0; i < toDelete.Count; i++) if (string.Equals(toDelete[i].Id, curTheme, StringComparison.OrdinalIgnoreCase)) active = true;
                if (File.Exists(obs.UserIniPath) && active)
                {
                    UserIni cur = UserIni.Load(obs.UserIniPath);
                    beforeSha = cur.Sha256; beforeTheme = cur.Theme;
                    backupPath = Backup(obs, "");
                    NoteOrigin(state, beforeSha, beforeTheme, backupPath);
                    HashSet<string> ex = null;
                    fallback = PickFallback(obs, themes, state, ex);
                    string afterSha;
                    WriteThemeAndVerify(obs, fallback, beforeSha, out afterSha);
                    switched = true;
                    r.ShaBefore = beforeSha; r.ShaAfter = afterSha;
                    if (string.Equals(state.LastAppliedFont, rec.Family, StringComparison.OrdinalIgnoreCase)) state.LastAppliedFont = "";
                    state.LastAppliedSkin = fallback;
                    AddHistory(state, backupPath, beforeSha, afterSha, beforeTheme, fallback, "卸载字体 “" + rec.Family + "”：当前正在使用其字体变体，已切换回 “" + fallback + "”");
                }
                // 删除由该字体生成的字体变体（仅限本工具文件）
                List<string> removedFiles = new List<string>();
                for (int i = 0; i < toDelete.Count; i++)
                {
                    string p = toDelete[i].FilePath;
                    if (IsOurFontFile(p) && IsInDir(obs.ThemesUserDir, p))
                    {
                        if (File.Exists(p)) File.Delete(p);
                        removedFiles.Add(Path.GetFileName(p));
                    }
                    state.Themes.Remove(toDelete[i]);
                }
                // 卸载注册表值 + 删除当前用户字体文件
                FontCatalog.UninstallUserFont(rec.RegistryValue, rec.FilePath);
                Dictionary<string, string> reg = FontCatalog.UserFontRegistry();
                bool regGone = !reg.ContainsKey(rec.RegistryValue);
                bool fileGone = !File.Exists(rec.FilePath);
                state.Fonts.Remove(rec);
                if (switched)
                {
                    // 记录已在前面加入历史，这里只保存
                }
                // 清理该字体的下载缓存，便于以后重新联网安装
                try
                {
                    for (int i = 0; i < Catalog.Fonts.Length; i++)
                    {
                        if (string.Equals(Catalog.Fonts[i].Family, rec.Family, StringComparison.OrdinalIgnoreCase))
                        {
                            string[] cacheDirs = new string[] { Path.Combine(Util.DataDir, Downloader.DownloadDirName), Downloader.OverrideCacheDir };
                            for (int ci = 0; ci < cacheDirs.Length; ci++)
                            {
                                if (string.IsNullOrEmpty(cacheDirs[ci])) continue;
                                string cached = Path.Combine(cacheDirs[ci], Catalog.Fonts[i].FileName);
                                if (File.Exists(cached)) File.Delete(cached);
                            }
                        }
                    }
                }
                catch { }
                state.Save();
                r.Ok = true; r.Changed = true; r.BackupPath = backupPath;
                r.Theme = switched ? fallback : (curTheme ?? "");
                StringBuilder sb = new StringBuilder();
                sb.Append("已卸载在线字体 “").Append(rec.Family).Append("”");
                if (regGone) sb.Append("，已移除当前用户字体注册项"); else sb.Append("（注意：字体注册项未能移除）");
                if (!fileGone) sb.Append("（注意：字体文件被占用未能删除：" + rec.FilePath + "）");
                if (removedFiles.Count > 0) sb.Append("，已删除字体变体文件 ").Append(string.Join("、", removedFiles.ToArray()));
                if (switched) sb.Append("。该字体当时正在使用，已将界面切回 “").Append(fallback).Append("”，原配置备份于 ").Append(backupPath);
                r.Info = sb.ToString();
                Util.Log(r.Info);
                return r;
            }
            catch (Exception ex)
            {
                Util.Log("卸载字体失败：" + ex);
                r.Ok = false; r.Error = ex.Message;
                return r;
            }
        }

        private static bool IsInDir(string dir, string path)
        {
            try
            {
                string d = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
                string p = Path.GetFullPath(path);
                return p.StartsWith(d, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        /// <summary>卸载一个在线皮肤（含其全部变体）。仅删除由本工具安装并记录的文件。</summary>
        public static OpResult RemoveOnlineSkin(ObsInfo obs, State state, string skinId)
        {
            OpResult r = new OpResult();
            try
            {
                if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
                SkinItem item = Catalog.FindSkin(skinId);
                if (item == null) throw new InvalidOperationException("未知的在线皮肤：" + skinId);
                List<ThemeInfo> themes = ThemeScanner.Scan(obs);

                List<CreatedThemeRecord> group = new List<CreatedThemeRecord>();
                HashSet<string> removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < state.Themes.Count; i++)
                {
                    CreatedThemeRecord t = state.Themes[i];
                    if (t.Kind != "skin" && t.Kind != "skin-variant") continue;
                    string fn = Path.GetFileName(t.FilePath);
                    bool mine = false;
                    for (int j = 0; j < item.Files.Count; j++)
                        if (string.Equals(item.Files[j].FileName, fn, StringComparison.OrdinalIgnoreCase)) { mine = true; break; }
                    if (!mine) continue;
                    group.Add(t);
                    removedIds.Add(t.Id);
                }
                if (group.Count == 0)
                {
                    r.Ok = false; r.Error = "没有找到该皮肤由本工具安装的记录。";
                    return r;
                }

                // 依赖该皮肤的所有本工具字体变体
                List<CreatedThemeRecord> orphanOvt = new List<CreatedThemeRecord>();
                for (int i = 0; i < state.Themes.Count; i++)
                {
                    CreatedThemeRecord t = state.Themes[i];
                    if (t.Kind != "font-ovt") continue;
                    string fam, ext, disp; bool dark;
                    if (TryParseFontOvt(t.FilePath, out fam, out ext, out dark, out disp) && removedIds.Contains(ext))
                        orphanOvt.Add(t);
                }

                string curTheme = SafeIniTheme(obs);
                bool curInRemoved = !string.IsNullOrEmpty(curTheme) && removedIds.Contains(curTheme);
                bool curOvtAffected = false;
                for (int i = 0; i < orphanOvt.Count; i++) if (string.Equals(orphanOvt[i].Id, curTheme, StringComparison.OrdinalIgnoreCase)) curOvtAffected = true;

                bool switched = false;
                string backupPath = null;
                string fallback = "";
                if (File.Exists(obs.UserIniPath) && (curInRemoved || curOvtAffected))
                {
                    UserIni cur = UserIni.Load(obs.UserIniPath);
                    string beforeSha = cur.Sha256, beforeTheme = cur.Theme;
                    backupPath = Backup(obs, "");
                    NoteOrigin(state, beforeSha, beforeTheme, backupPath);
                    fallback = PickFallback(obs, themes, state, removedIds);
                    string afterSha;
                    WriteThemeAndVerify(obs, fallback, beforeSha, out afterSha);
                    switched = true;
                    r.ShaBefore = beforeSha; r.ShaAfter = afterSha; r.BackupPath = backupPath;
                    state.LastAppliedSkin = fallback;
                    if (curOvtAffected) state.LastAppliedFont = "";
                    AddHistory(state, backupPath, beforeSha, afterSha, beforeTheme, fallback,
                        "卸载皮肤 “" + item.Name + "”：当前外观依赖它，已切换回 “" + fallback + "”");
                }

                List<string> removedFiles = new List<string>();
                for (int i = 0; i < group.Count; i++)
                {
                    CreatedThemeRecord t = group[i];
                    if (IsInDir(obs.ThemesUserDir, t.FilePath) && File.Exists(t.FilePath))
                    {
                        File.Delete(t.FilePath);
                        removedFiles.Add(Path.GetFileName(t.FilePath));
                    }
                    state.Themes.Remove(t);
                }
                // 清理不再有效的字体变体（仅本工具文件）
                for (int i = 0; i < orphanOvt.Count; i++)
                {
                    CreatedThemeRecord t = orphanOvt[i];
                    if (IsOurFontFile(t.FilePath) && IsInDir(obs.ThemesUserDir, t.FilePath) && File.Exists(t.FilePath))
                    {
                        File.Delete(t.FilePath);
                        removedFiles.Add(Path.GetFileName(t.FilePath));
                    }
                    state.Themes.Remove(t);
                }
                state.Save();
                r.Ok = true; r.Changed = true;
                r.Theme = switched ? fallback : (curTheme ?? "");
                StringBuilder sb = new StringBuilder();
                sb.Append("已卸载在线皮肤 “").Append(item.Name).Append("”，删除文件 ").Append(removedFiles.Count).Append(" 个");
                if (removedFiles.Count > 0) sb.Append("（").Append(string.Join("、", removedFiles.ToArray())).Append("）");
                if (switched) sb.Append("。当时正在使用该皮肤或其字体变体，已将界面切回 “").Append(fallback).Append("”，原配置备份于 ").Append(backupPath);
                r.Info = sb.ToString();
                Util.Log(r.Info);
                return r;
            }
            catch (Exception ex)
            {
                Util.Log("卸载皮肤失败：" + ex);
                r.Ok = false; r.Error = ex.Message;
                return r;
            }
        }

        /// <summary>一键还原到本工具首次修改之前的 user.ini，并清理本工具创建的全部文件与在线字体。</summary>
        public static OpResult RestoreOrigin(ObsInfo obs, State state)
        {
            OpResult r = new OpResult();
            try
            {
                if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
                if (state == null) throw new ArgumentNullException("state");
                string originSha = state.OriginSha == null ? "" : state.OriginSha.Trim();
                List<string> removed = null;
                List<string> failed = null;
                bool originGone = string.IsNullOrEmpty(state.OriginIniPath) || !File.Exists(state.OriginIniPath);
                if (originGone && File.Exists(obs.UserIniPath) && originSha.Length > 0 &&
                    string.Equals(Util.Sha256File(obs.UserIniPath), originSha, StringComparison.OrdinalIgnoreCase))
                {
                    // 初始配置备份已缺失，但 user.ini 当前已是初始状态：无需回写，只清理本工具创建的主题文件与在线字体。
                    CleanupOurArtifacts(obs, state, out removed, out failed);
                    string theme = OrNull(UserIni.Load(obs.UserIniPath).Theme);
                    state.LastAppliedFont = "";
                    state.LastAppliedSkin = "";
                    AddHistory(state, "", originSha, originSha, theme, theme, "还原（初始备份缺失，user.ini 已处于初始状态）");
                    state.Save();
                    r.Ok = failed.Count == 0;
                    r.Changed = false;
                    r.ShaBefore = originSha; r.ShaAfter = originSha; r.Theme = theme;
                    StringBuilder sb = new StringBuilder();
                    sb.Append("user.ini 已处于初始状态（初始配置备份已不存在），无需改写；已清理本工具创建的主题文件");
                    if (removed.Count > 0) sb.Append("：").Append(string.Join("、", removed.ToArray()));
                    if (failed.Count > 0) { sb.Append("；以下文件未能清理：").Append(string.Join("、", failed.ToArray())); r.Error = sb.ToString(); }
                    r.Info = sb.ToString();
                    Util.Log(r.Info);
                    return r;
                }
                if (originGone)
                    throw new InvalidOperationException("没有找到初始配置备份，无法还原。若此前从未用本工具应用过外观，则无需还原。");
                if (originSha.Length > 0 && !string.Equals(Util.Sha256File(state.OriginIniPath), originSha, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("初始备份文件校验和不符（可能已被修改），为安全起见已停止还原：" + state.OriginIniPath);

                byte[] originBytes = File.ReadAllBytes(state.OriginIniPath);
                string beforeSha = File.Exists(obs.UserIniPath) ? Util.Sha256File(obs.UserIniPath) : "";
                string beforeTheme = File.Exists(obs.UserIniPath) ? OrNull(UserIni.Load(obs.UserIniPath).Theme) : "";
                string backupPath = "";
                if (!string.Equals(beforeSha, originSha, StringComparison.OrdinalIgnoreCase))
                {
                    backupPath = Backup(obs, "before-restore");
                    Util.AtomicWrite(obs.UserIniPath, originBytes);
                }
                string afterSha = Util.Sha256File(obs.UserIniPath);
                string afterTheme = OrNull(UserIni.Load(obs.UserIniPath).Theme);
                if (!string.Equals(afterSha, originSha, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("还原后 user.ini 校验和不符，请检查 " + obs.UserIniPath);

                List<string> removed2;
                List<string> failed2;
                CleanupOurArtifacts(obs, state, out removed2, out failed2);
                state.LastAppliedFont = "";
                state.LastAppliedSkin = "";
                AddHistory(state, backupPath, beforeSha, afterSha, beforeTheme, afterTheme, "还原到初始状态");
                state.Save();

                r.Ok = failed2.Count == 0;
                r.Changed = true;
                r.ShaBefore = beforeSha; r.ShaAfter = afterSha; r.Theme = afterTheme; r.BackupPath = backupPath;
                StringBuilder sb2 = new StringBuilder();
                sb2.Append("已还原到首次使用本工具之前的初始状态。user.ini SHA256 = ").Append(afterSha).Append("（与初始备份一致），Theme = ").Append(afterTheme);
                if (removed2.Count > 0) sb2.Append("；已删除本工具创建的主题文件：").Append(string.Join("、", removed2.ToArray()));
                if (failed2.Count > 0) { sb2.Append("；以下文件未能清理：").Append(string.Join("、", failed2.ToArray())); r.Error = sb2.ToString(); }
                r.Info = sb2.ToString();
                Util.Log(r.Info);
                return r;
            }
            catch (Exception ex)
            {
                Util.Log("还原失败：" + ex);
                r.Ok = false; r.Error = ex.Message;
                return r;
            }
        }

        /// <summary>删除本工具记录且位于用户主题目录内的主题文件，并卸载全部已安装的在线字体（不改动 user.ini）。</summary>
        private static void CleanupOurArtifacts(ObsInfo obs, State state, out List<string> removed, out List<string> failed)
        {
            removed = new List<string>();
            failed = new List<string>();
            for (int i = state.Themes.Count - 1; i >= 0; i--)
            {
                CreatedThemeRecord t = state.Themes[i];
                string p = t.FilePath;
                bool owned = IsOurFontFile(p) || IsCatalogSkinFile(p);
                if (!owned) { failed.Add(Path.GetFileName(p)); continue; }
                if (IsInDir(obs.ThemesUserDir, p) && File.Exists(p))
                {
                    try { File.Delete(p); removed.Add(Path.GetFileName(p)); }
                    catch { failed.Add(Path.GetFileName(p)); continue; }
                }
                state.Themes.RemoveAt(i);
            }
            for (int i = state.Fonts.Count - 1; i >= 0; i--)
            {
                InstalledFontRecord f = state.Fonts[i];
                FontCatalog.UninstallUserFont(f.RegistryValue, f.FilePath);
                state.Fonts.RemoveAt(i);
            }
        }

        private static string OrNull(string s) { return s == null ? "" : s; }

        /// <summary>
        /// 删除一个由本工具生成/安装的主题文件（字体变体 .ovt 或在线皮肤文件）。
        /// 若它正被 user.ini 使用，先备份并切回安全主题再删文件；只删本工具记录且位于用户主题目录内的文件。
        /// 删除在线皮肤的基础主题时，会连带清理同一皮肤的其余文件；删除皮肤变体时若同名基础主题仍在使用则先回退。
        /// </summary>
        public static OpResult RemoveThemeFile(ObsInfo obs, State state, string themeId)
        {
            OpResult r = new OpResult();
            try
            {
                if (obs == null || !obs.Found) throw new InvalidOperationException("未找到 OBS。");
                if (state == null) throw new ArgumentNullException("state");
                CreatedThemeRecord target = null;
                for (int i = 0; i < state.Themes.Count; i++)
                    if (string.Equals(state.Themes[i].Id, themeId, StringComparison.OrdinalIgnoreCase)) { target = state.Themes[i]; break; }
                if (target == null) throw new InvalidOperationException("没有找到该主题文件由本工具创建的记录。");

                bool isFont = target.Kind == "font-ovt";
                List<CreatedThemeRecord> group = new List<CreatedThemeRecord>();
                if (isFont)
                {
                    if (!IsOurFontFile(target.FilePath)) throw new InvalidOperationException("只能删除本工具生成的字体变体。");
                    group.Add(target);
                    // 保险：同字体族的其它变体记录（正常只有一条）
                    string fam, ext, disp; bool dark;
                    if (TryParseFontOvt(target.FilePath, out fam, out ext, out dark, out disp))
                    {
                        string famId = OvtWriter.IdPrefix + FontCatalog.Slug(fam).ToLowerInvariant();
                        for (int i = 0; i < state.Themes.Count; i++)
                        {
                            CreatedThemeRecord t = state.Themes[i];
                            if (t != target && t.Kind == "font-ovt" && string.Equals(t.Id, famId, StringComparison.OrdinalIgnoreCase)) group.Add(t);
                        }
                    }
                }
                else
                {
                    if (!IsCatalogSkinFile(target.FilePath)) throw new InvalidOperationException("只能删除本工具从在线资源安装的皮肤文件。");
                    SkinItem item = Catalog.FindSkin(target.Id);
                    if (item == null) item = Catalog.FindSkin(Path.GetFileNameWithoutExtension(target.FilePath));
                    if (item == null) throw new InvalidOperationException("未知的在线皮肤。");
                    // 基础主题（.obt）是整套皮肤的根：删除它必然连带全部变体；删除变体只删该变体。
                    bool deleteWholeSkin = target.Kind == "skin" || Path.GetExtension(target.FilePath).Equals(".obt", StringComparison.OrdinalIgnoreCase);
                    for (int i = 0; i < state.Themes.Count; i++)
                    {
                        CreatedThemeRecord t = state.Themes[i];
                        if (t.Kind != "skin" && t.Kind != "skin-variant") continue;
                        string fn = Path.GetFileName(t.FilePath);
                        bool mine = false;
                        for (int j = 0; j < item.Files.Count; j++)
                            if (string.Equals(item.Files[j].FileName, fn, StringComparison.OrdinalIgnoreCase)) { mine = true; break; }
                        if (!mine) continue;
                        if (deleteWholeSkin || t == target) group.Add(t);
                    }
                    // 皮肤文件被删除后，extends 指向已删主题的本工具字体变体也一并清理，避免留下悬空主题。
                    HashSet<string> removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < group.Count; i++) removedIds.Add(group[i].Id);
                    for (int i = 0; i < state.Themes.Count; i++)
                    {
                        CreatedThemeRecord t = state.Themes[i];
                        if (t.Kind != "font-ovt" || group.Contains(t)) continue;
                        string fam, ext, disp; bool dark;
                        if (TryParseFontOvt(t.FilePath, out fam, out ext, out dark, out disp) && removedIds.Contains(ext)) group.Add(t);
                    }
                }

                HashSet<string> gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < group.Count; i++) gone.Add(group[i].Id);

                string curTheme = SafeIniTheme(obs);
                bool curAffected = !string.IsNullOrEmpty(curTheme) && gone.Contains(curTheme);
                // 若当前主题不在本工具记录中（例如用户手工写的本地变体），检查它是否 extends 了即将删除的皮肤
                if (!curAffected && !string.IsNullOrEmpty(curTheme) && File.Exists(obs.UserIniPath))
                {
                    List<ThemeInfo> all = ThemeScanner.Scan(obs);
                    ThemeInfo cur = FindTheme(all, curTheme);
                    if (cur != null && gone.Contains(cur.Extends)) curAffected = true;
                }

                bool switched = false;
                string backupPath = null;
                string fallback = "";
                if (curAffected && !string.IsNullOrEmpty(curTheme))
                {
                    UserIni cur = UserIni.Load(obs.UserIniPath);
                    string beforeSha = cur.Sha256, beforeTheme = cur.Theme;
                    backupPath = Backup(obs, "");
                    NoteOrigin(state, beforeSha, beforeTheme, backupPath);
                    List<ThemeInfo> themes = ThemeScanner.Scan(obs);
                    fallback = PickFallback(obs, themes, state, gone);
                    string afterSha;
                    WriteThemeAndVerify(obs, fallback, beforeSha, out afterSha);
                    switched = true;
                    r.ShaBefore = beforeSha; r.ShaAfter = afterSha; r.BackupPath = backupPath;
                    state.LastAppliedSkin = fallback;
                    state.LastAppliedFont = "";
                    AddHistory(state, backupPath, beforeSha, afterSha, beforeTheme, fallback,
                        "删除主题文件 “" + Path.GetFileName(target.FilePath) + "”：当前外观依赖它，已切换回 “" + fallback + "”");
                }
                else if (!isFont)
                {
                    // 删除的皮肤可能生成了若干字体变体；已安装字体仍在，只清掉失效的变体记录即可。
                    if (gone.Contains(state.LastAppliedSkin ?? "")) state.LastAppliedSkin = curTheme ?? "";
                }

                List<string> removedFiles = new List<string>();
                List<string> failed = new List<string>();
                for (int i = 0; i < group.Count; i++)
                {
                    CreatedThemeRecord t = group[i];
                    if (IsInDir(obs.ThemesUserDir, t.FilePath) && File.Exists(t.FilePath))
                    {
                        try { File.Delete(t.FilePath); removedFiles.Add(Path.GetFileName(t.FilePath)); }
                        catch { failed.Add(Path.GetFileName(t.FilePath)); continue; }
                    }
                    state.Themes.Remove(t);
                }
                state.Save();
                r.Ok = failed.Count == 0;
                r.Changed = removedFiles.Count > 0;
                r.Theme = switched ? fallback : (curTheme ?? "");
                StringBuilder sb = new StringBuilder();
                sb.Append("已删除主题文件 ").Append(removedFiles.Count).Append(" 个");
                if (removedFiles.Count > 0) sb.Append("（").Append(string.Join("、", removedFiles.ToArray())).Append("）");
                if (switched) sb.Append("。当时正在使用它，已将界面切回 “").Append(fallback).Append("”，原配置备份于 ").Append(backupPath);
                if (failed.Count > 0) sb.Append("；以下文件未能删除：").Append(string.Join("、", failed.ToArray()));
                r.Info = sb.ToString();
                if (failed.Count > 0) r.Error = r.Info;
                Util.Log(r.Info);
                return r;
            }
            catch (Exception ex)
            {
                Util.Log("删除主题文件失败：" + ex);
                r.Ok = false; r.Error = ex.Message;
                return r;
            }
        }


        public static bool IsCatalogSkinFile(string path)
        {
            try
            {
                string fn = Path.GetFileName(path);
                for (int i = 0; i < Catalog.Skins.Length; i++)
                    for (int j = 0; j < Catalog.Skins[i].Files.Count; j++)
                        if (string.Equals(Catalog.Skins[i].Files[j].FileName, fn, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
            catch { return false; }
        }

        /// <summary>安装已下载并通过校验的在线字体。返回字体记录。</summary>
        public static InstalledFontRecord InstallOnlineFont(FontItem item, string cachedFile, State state, out string info)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (!File.Exists(cachedFile)) throw new FileNotFoundException("字体缓存文件不存在。", cachedFile);
            if (!string.Equals(Util.Sha256File(cachedFile), item.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("字体文件 SHA256 校验失败，已停止安装。");
            InstalledFontRecord existing = null;
            for (int i = 0; i < state.Fonts.Count; i++)
                if (string.Equals(state.Fonts[i].Family, item.Family, StringComparison.OrdinalIgnoreCase)) existing = state.Fonts[i];
            if (existing != null)
            {
                info = "字体 “" + existing.Family + "” 已安装。";
                return existing;
            }
            FontFace face = FontCatalog.InstallForCurrentUser(cachedFile, item.Family);
            Dictionary<string, string> reg = FontCatalog.UserFontRegistry();
            string regPath;
            if (!reg.TryGetValue(face.RegistryValue, out regPath) || !File.Exists(face.FilePath))
            {
                try { FontCatalog.UninstallUserFont(face.RegistryValue, face.FilePath); } catch { }
                throw new IOException("字体安装后校验失败：未能写入当前用户字体注册表。");
            }
            InstalledFontRecord rec = new InstalledFontRecord();
            rec.Family = face.Family;
            rec.Style = face.Style;
            rec.RegistryValue = face.RegistryValue;
            rec.FilePath = face.FilePath;
            rec.InstalledAt = Now();
            rec.Source = item.Id;
            state.Fonts.Add(rec);
            state.Save();
            info = "已为当前用户安装字体 “" + face.Family + "”（" + face.Style + "），注册值：" + face.RegistryValue;
            Util.Log(info + " -> " + face.FilePath);
            return rec;
        }

        /// <summary>安装已下载并通过校验的在线皮肤（基础主题 + 全部变体）。仅写入用户主题目录，不覆盖非本工具文件。</summary>
        public static void InstallOnlineSkin(SkinItem item, Dictionary<string, string> cachedFiles, ObsInfo obs, State state, out string info)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (obs == null || string.IsNullOrEmpty(obs.ConfigDir)) throw new InvalidOperationException("无法确定 OBS 用户配置目录。");
            if (!Directory.Exists(obs.ThemesUserDir)) Directory.CreateDirectory(obs.ThemesUserDir);
            List<string> written = new List<string>();
            List<CreatedThemeRecord> added = new List<CreatedThemeRecord>();
            try
            {
                // 先整体校验
                for (int i = 0; i < item.Files.Count; i++)
                {
                    SkinFile f = item.Files[i];
                    string src;
                    if (!cachedFiles.TryGetValue(f.FileName, out src) || !File.Exists(src))
                        throw new FileNotFoundException("缺少皮肤文件：" + f.FileName);
                    if (!string.Equals(Util.Sha256File(src), f.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("皮肤文件 SHA256 校验失败：" + f.FileName);
                    string dest = Path.Combine(obs.ThemesUserDir, f.FileName);
                    if (File.Exists(dest) && state.FindTheme(dest) == null)
                        throw new IOException("用户主题目录中已存在同名文件且不是本工具创建的，为安全起见未覆盖：" + dest);
                }
                for (int i = 0; i < item.Files.Count; i++)
                {
                    SkinFile f = item.Files[i];
                    string src = cachedFiles[f.FileName];
                    string dest = Path.Combine(obs.ThemesUserDir, f.FileName);
                    byte[] bytes = File.ReadAllBytes(src);
                    bool existed = File.Exists(dest);
                    Util.AtomicWrite(dest, bytes);
                    if (!existed) written.Add(dest);
                    if (!string.Equals(Util.Sha256File(dest), f.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("皮肤文件写入后校验失败：" + f.FileName);
                    CreatedThemeRecord rec = state.FindTheme(dest);
                    if (rec == null)
                    {
                        rec = new CreatedThemeRecord();
                        rec.FilePath = dest;
                        rec.Id = f.ThemeId;
                        rec.Kind = f.Role == "base" ? "skin" : "skin-variant";
                        rec.Label = item.Name + " · " + f.Name;
                        rec.CreatedAt = Now();
                        state.Themes.Add(rec);
                        added.Add(rec);
                    }
                }
                state.Save();
                info = "已安装皮肤 “" + item.Name + "”（" + item.Files.Count + " 个文件）到用户主题目录。请在“界面皮肤”中选择变体并应用。";
                Util.Log(info);
            }
            catch
            {
                for (int i = 0; i < added.Count; i++) state.Themes.Remove(added[i]);
                for (int i = 0; i < written.Count; i++) { try { if (File.Exists(written[i])) File.Delete(written[i]); } catch { } }
                try { state.Save(); } catch { }
                throw;
            }
        }
    }
}
