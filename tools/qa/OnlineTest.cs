// =====================================================================================
//  QA 集成测试（仅在 /define:OBSTUDIO_QA 的测试构建中编入；正式交付的 exe 不包含本文件）
//
//  用途：真实联网下载在线字体/皮肤，走与界面完全相同的 Ops / Downloader / FontCatalog 代码路径，
//        验证：下载 → 大小/SHA256 校验 → 安装 → 应用 → 切换皮肤 → 删除/卸载 → 回退 → 一键还原。
//  安全：测试开始前快照 user.ini 原始字节与 SHA256、主题目录、备份目录、字体注册表；
//        结束时（无论成功失败）校验并恢复快照，删除测试期间产生的备份、主题文件与用户字体。
//  运行：qa.exe --online-test      （日志写入环境变量 OBSTUDIO_QA_LOG 指定的文件）
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal static partial class Program
    {
        private sealed class QaLog
        {
            private readonly StreamWriter _w;
            public int Failures;

            public QaLog(string path)
            {
                _w = new StreamWriter(path, false, new UTF8Encoding(false));
                _w.AutoFlush = true;
            }
            public void Line(string s) { _w.WriteLine(s == null ? "" : s); }
            public void Check(bool ok, string what)
            {
                _w.WriteLine("  [" + (ok ? "通过" : "失败") + "] " + what);
                if (!ok) Failures++;
            }
            public void Close() { try { _w.Dispose(); } catch { } }
        }

        private sealed class QaCtx
        {
            public QaLog Log;
            public ObsInfo Obs;
            public State State;
            public Downloader Dl;
            public byte[] RawOrigin;
            public string ShaOrigin = "";
            public string OriginTheme = "";
            public HashSet<string> ThemesBefore;
            public HashSet<string> BackupsBefore;
        }

        private static bool QaSame(string a, string b)
        {
            return string.Equals(a ?? "", b ?? "", StringComparison.OrdinalIgnoreCase);
        }

        private static bool QaBom(byte[] raw)
        {
            return raw != null && raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        }

        private static bool QaProbe(string url, out string detail)
        {
            detail = "";
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "HEAD";
                req.Timeout = 12000;
                req.ReadWriteTimeout = 12000;
                req.Proxy = null;
                req.KeepAlive = false;
                req.UserAgent = "OBSAppearanceStudio-QA/1.0";
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    detail = "HTTP " + (int)resp.StatusCode;
                    return true;
                }
            }
            catch (WebException ex)
            {
                detail = ex.Message;
                if (ex.Response != null) return true;   // 服务器有响应即视为网络可达（例如 HEAD 不被允许）
                return false;
            }
            catch (Exception ex)
            {
                detail = ex.Message;
                return false;
            }
        }

        private static int QaFontRecordCount(State state, string kind)
        {
            int n = 0;
            for (int i = 0; i < state.Themes.Count; i++) if (state.Themes[i].Kind == kind) n++;
            return n;
        }

        private static void QaOvtCheck(QaLog L, string ovtPath, string expectExtends, bool expectDark, string label)
        {
            string fam, ext, disp; bool dark;
            bool ok = Ops.TryParseFontOvt(ovtPath, out fam, out ext, out dark, out disp);
            L.Line("    .ovt 解析：Ok=" + ok + " family=" + fam + " extends=" + ext + " dark=" + dark + " name=" + disp);
            L.Check(ok && QaSame(ext, expectExtends) && dark == expectDark, label);
        }

        private static void QaStructuralChecks(QaLog L)
        {
            L.Line("");
            L.Line("--- 内嵌清单与查找（离线） ---");
            L.Check(Catalog.AppVersion == "1.0.0", "版本号 = " + Catalog.AppVersion);
            L.Check(Catalog.Fonts.Length == 9, "在线字体条目数 = " + Catalog.Fonts.Length + "（预期 9）");
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> fams = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool licOk = true, fieldsOk = true;
            for (int i = 0; i < Catalog.Fonts.Length; i++)
            {
                FontItem f = Catalog.Fonts[i];
                if (!ids.Add(f.Id)) fieldsOk = false;
                if (!fams.Add(f.Family)) fieldsOk = false;
                if (f.LicenseId != "SIL OFL 1.1" || string.IsNullOrEmpty(f.LicenseFile)) licOk = false;
                if (string.IsNullOrEmpty(f.Url) || string.IsNullOrEmpty(f.MirrorUrl) || f.Size <= 0 || f.Sha256.Length != 64) fieldsOk = false;
            }
            L.Check(fieldsOk, "字体 id / 家族名唯一，URL、大小、SHA256 字段完整");
            L.Check(licOk, "全部字体条目标注 SIL OFL 1.1 并附许可证文件名");
            L.Check(Catalog.Skins.Length == 1 && Catalog.Skins[0].Id == "catppuccin" && Catalog.Skins[0].LicenseId == "MIT" && Catalog.Skins[0].Files.Count == 5,
                "在线皮肤条目：Catppuccin（MIT），基础主题 1 个 + 风味变体 4 个");
            L.Check(Catalog.FindSkin("catppuccin") != null && Catalog.FindSkin("com.obsproject.Catppuccin.Mocha") != null &&
                    Catalog.FindSkin("com.obsproject.Catppuccin") != null && Catalog.FindSkin("不存在") == null,
                "Catalog.FindSkin 支持皮肤 id / 主题 id，未知 id 返回 null");
            L.Check(Catalog.DefaultSkinId == "com.obsproject.Yami.Classic", "默认皮肤 = OBS 默认 Classic（" + Catalog.DefaultSkinId + "）");
            L.Check(!Catalog.PaletteFor("com.obsproject.Catppuccin.Latte").Dark && Catalog.PaletteFor("com.obsproject.Catppuccin.Mocha").Dark,
                "预览配色：Latte 为浅色、Mocha 为深色");
        }

        // 非 Inter 字体：下载 → 校验 → 安装 → 应用 → 卸载 → 回退到初始主题
        private static void QaRoundTripFont(QaCtx c, FontItem item)
        {
            QaLog L = c.Log;
            L.Line("");
            L.Line("--- 在线字体：" + item.Name + "  [" + item.Id + "]  " + item.FileName + "  " + item.Size + " B  " + item.LicenseId + " ---");
            Downloader.Result r = c.Dl.Fetch(item.Url, item.MirrorUrl, item.FileName, item.Size, item.Sha256, null, null);
            if (!r.Ok)
            {
                L.Line("    下载失败：" + r.Error);
                L.Check(false, "联网下载并通过大小 + SHA256 校验");
                return;
            }
            string sha = Util.Sha256File(r.FilePath);
            long len = new FileInfo(r.FilePath).Length;
            L.Line("    下载缓存：" + r.FilePath);
            L.Line("    实际：" + len + " B  SHA256=" + sha);
            L.Check(len == item.Size && QaSame(sha, item.Sha256), "联网下载成功，大小与 SHA256 与清单一致");

            string info = "";
            InstalledFontRecord rec;
            try { rec = Ops.InstallOnlineFont(item, r.FilePath, c.State, out info); }
            catch (Exception ex)
            {
                L.Line("    安装异常：" + ex.Message);
                L.Check(false, "安装在线字体到当前用户");
                return;
            }
            L.Line("    " + info);
            Dictionary<string, string> reg = FontCatalog.UserFontRegistry();
            string rp = "";
            bool inReg = reg.TryGetValue(rec.RegistryValue, out rp) && QaSame(rp, rec.FilePath);
            L.Check(inReg, "HKCU 用户字体注册表新增 “" + rec.RegistryValue + "” 并指向字体文件");
            L.Check(File.Exists(rec.FilePath) && FontCatalog.IsUserFontFile(rec.FilePath), "字体文件已复制到当前用户字体目录");
            L.Line("    字体文件：" + rec.FilePath);
            L.Check(FontCatalog.IsFamilyAvailable(rec.Family), "系统字体枚举可用：“" + rec.Family + "”");
            L.Check(c.State.FindFont(rec.RegistryValue) != null && c.State.Fonts.Count == 1, "状态文件记录了已安装字体（Fonts=1）");

            string expectId = OvtWriter.IdPrefix + FontCatalog.Slug(rec.Family).ToLowerInvariant();
            OpResult a = Ops.Apply(c.Obs, c.State, Catalog.DefaultSkinId, rec.Family, rec.Family);
            L.Line("    应用：" + a.Info + (string.IsNullOrEmpty(a.Error) ? "" : "  错误：" + a.Error));
            L.Check(a.Ok && a.Changed && QaSame(a.Theme, expectId), "应用到 OBS：Theme = " + a.Theme);
            UserIni ini = UserIni.Load(c.Obs.UserIniPath);
            byte[] raw = File.ReadAllBytes(c.Obs.UserIniPath);
            L.Check(QaSame(ini.Theme, expectId), "user.ini 实际 [Appearance] Theme 已指向字体变体");
            L.Check(QaBom(raw) && !ContainsCr(raw), "user.ini 仍为 UTF-8 带 BOM + LF 换行");
            int diff = CountDiffLines(c.RawOrigin, raw);
            L.Check(diff == 1, "与初始 user.ini 相比只有 Theme 一行不同（实际 " + diff + " 行）");
            string ovt = OvtWriter.FontOvtPath(c.Obs, rec.Family);
            L.Line("    变体文件：" + ovt);
            string fam, ext, disp; bool dark;
            bool parsed = Ops.TryParseFontOvt(ovt, out fam, out ext, out dark, out disp);
            L.Check(parsed && QaSame(fam, rec.Family), "字体变体 .ovt 已生成且可解析：family=" + fam + "，name=" + disp);
            L.Check(parsed && QaSame(ext, Catalog.DefaultSkinId) && dark, "变体 extends = " + ext + "（OBS 默认 Classic 皮肤，深色）");

            OpResult rm = Ops.RemoveOnlineFont(c.Obs, c.State, rec.RegistryValue);
            L.Line("    卸载：" + rm.Info + (string.IsNullOrEmpty(rm.Error) ? "" : " " + rm.Error));
            L.Check(rm.Ok, "卸载在线字体返回成功");
            reg = FontCatalog.UserFontRegistry();
            L.Check(!reg.ContainsKey(rec.RegistryValue), "HKCU 字体注册值已移除");
            L.Check(!File.Exists(rec.FilePath), "当前用户字体文件已删除");
            L.Check(!File.Exists(ovt), "该字体生成的变体 .ovt 已一并删除");
            L.Check(c.State.FindFont(rec.RegistryValue) == null && c.State.Fonts.Count == 0, "状态中不再有该字体记录（Fonts=0）");
            L.Check(QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme), "卸载正在使用的字体：Theme 自动回退到初始主题 " + c.OriginTheme);
            L.Check(QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "回退后 user.ini SHA256 与初始完全一致");
            L.Check(!File.Exists(Path.Combine(c.Dl.CacheDir, item.FileName)), "卸载后该字体的下载缓存已清理");
        }

        // 下载并安装 Catppuccin（首次从网络，之后复用缓存）。失败返回 false。
        private static bool QaFetchAndInstallSkin(QaCtx c)
        {
            QaLog L = c.Log;
            SkinItem skin = Catalog.FindSkin("catppuccin");
            L.Line("");
            L.Line("--- 在线皮肤：" + skin.Name + "（" + skin.Author + "，" + skin.LicenseId + "，" + skin.Files.Count + " 个文件） ---");
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool all = true;
            for (int i = 0; i < skin.Files.Count; i++)
            {
                SkinFile f = skin.Files[i];
                Downloader.Result r = c.Dl.Fetch(f.Url, f.MirrorUrl, f.FileName, f.Size, f.Sha256, null, null);
                if (!r.Ok)
                {
                    L.Line("    [" + f.Role + "] " + f.FileName + " 下载失败：" + r.Error);
                    all = false;
                    continue;
                }
                long len = new FileInfo(r.FilePath).Length;
                string sha = Util.Sha256File(r.FilePath);
                bool ok = len == f.Size && QaSame(sha, f.Sha256);
                L.Line("    [" + f.Role + "] " + f.FileName + "  " + len + " B  SHA256=" + sha + "  " + (ok ? "与清单一致" : "!! 不符"));
                L.Check(ok, "皮肤文件下载成功且大小/SHA256 与清单一致：" + f.FileName);
                if (ok) dict[f.FileName] = r.FilePath; else all = false;
            }
            if (!all) { L.Check(false, "皮肤全部文件校验通过后才安装"); return false; }

            string info = "";
            try
            {
                Ops.InstallOnlineSkin(skin, dict, c.Obs, c.State, out info);
            }
            catch (Exception ex)
            {
                L.Line("    安装异常：" + ex.Message);
                L.Check(false, "安装在线皮肤到用户主题目录");
                return false;
            }
            L.Line("    " + info);
            int exist = 0;
            for (int i = 0; i < skin.Files.Count; i++)
                if (File.Exists(Path.Combine(c.Obs.ThemesUserDir, skin.Files[i].FileName))) exist++;
            L.Check(exist == skin.Files.Count, "全部皮肤文件已写入用户主题目录（" + exist + "/" + skin.Files.Count + "）");
            L.Check(QaFontRecordCount(c.State, "skin") == 1 && QaFontRecordCount(c.State, "skin-variant") == 4, "状态记录：skin=1，skin-variant=4");

            List<ThemeInfo> scan = ThemeScanner.Scan(c.Obs);
            for (int i = 0; i < skin.Files.Count; i++)
            {
                SkinFile f = skin.Files[i];
                ThemeInfo t = Ops.FindTheme(scan, f.ThemeId);
                string dest = Path.Combine(c.Obs.ThemesUserDir, f.FileName);
                bool good = t != null && t.Valid && !t.BuiltIn && QaSame(t.FilePath, dest) && Ops.CanApplyAsSkin(c.State, t);
                L.Line("    扫描 → " + f.ThemeId + " : " + (t == null ? "未找到" : "name=" + t.Name + " author=" + t.Author + " dark=" + t.Dark + " valid=" + t.Valid + " kind=" + f.Role));
                L.Check(good, "主题扫描可见、有效、来源为用户主题目录且可作为皮肤应用：" + f.FileName);
                if (t != null && f.Role == "variant")
                    L.Check(t.Dark == (f.ThemeId != "com.obsproject.Catppuccin.Latte"), "风味明暗属性正确：" + f.ThemeId + " dark=" + t.Dark);
            }
            return true;
        }

        // Inter：安装 → 叠加在线皮肤 → 同字体换皮肤（改写 .ovt）→ 重复应用 → 删除字体变体后重建 → 卸载
        private static void QaInterFlow(QaCtx c)
        {
            QaLog L = c.Log;
            FontItem item = null;
            for (int i = 0; i < Catalog.Fonts.Length; i++) if (Catalog.Fonts[i].Id == "inter") item = Catalog.Fonts[i];
            if (item == null) { L.Check(false, "清单中应包含 Inter"); return; }
            const string mocha = "com.obsproject.Catppuccin.Mocha";
            const string frappe = "com.obsproject.Catppuccin.Frappe";
            const string macchiato = "com.obsproject.Catppuccin.Macchiato";
            const string latte = "com.obsproject.Catppuccin.Latte";
            const string classic = "com.obsproject.Yami.Classic";

            L.Line("");
            L.Line("--- 在线字体 Inter 与在线皮肤叠加 ---");
            Downloader.Result r = c.Dl.Fetch(item.Url, item.MirrorUrl, item.FileName, item.Size, item.Sha256, null, null);
            if (!r.Ok) { L.Line("    下载失败：" + r.Error); L.Check(false, "联网下载 Inter"); return; }
            string sha = Util.Sha256File(r.FilePath);
            L.Line("    下载缓存：" + r.FilePath);
            L.Line("    实际：" + new FileInfo(r.FilePath).Length + " B  SHA256=" + sha);
            L.Check(new FileInfo(r.FilePath).Length == item.Size && QaSame(sha, item.Sha256), "Inter 联网下载成功，大小与 SHA256 与清单一致");

            // 防篡改：内容被改动的副本必须被拒绝
            string bad = Path.Combine(Path.GetDirectoryName(c.Dl.CacheDir), "tampered-inter.ttf");
            byte[] bb = File.ReadAllBytes(r.FilePath);
            bb[bb.Length / 2] ^= 0xFF;
            File.WriteAllBytes(bad, bb);
            bool rejected = false; string rejectMsg = "";
            try { string dummy; Ops.InstallOnlineFont(item, bad, c.State, out dummy); }
            catch (Exception ex) { rejected = true; rejectMsg = ex.Message; }
            try { File.Delete(bad); } catch { }
            L.Check(rejected && c.State.Fonts.Count == 0, "被篡改的字体副本被拒绝安装：" + rejectMsg);

            string info = "";
            InstalledFontRecord rec;
            try { rec = Ops.InstallOnlineFont(item, r.FilePath, c.State, out info); }
            catch (Exception ex) { L.Line("    安装异常：" + ex.Message); L.Check(false, "安装 Inter"); return; }
            L.Line("    " + info);
            Dictionary<string, string> reg = FontCatalog.UserFontRegistry();
            string rp = "";
            L.Check(reg.TryGetValue(rec.RegistryValue, out rp) && QaSame(rp, rec.FilePath) && File.Exists(rec.FilePath), "Inter 已注册到 HKCU 且字体文件位于当前用户字体目录");
            L.Line("    字体文件：" + rec.FilePath);
            L.Check(FontCatalog.IsFamilyAvailable(rec.Family), "系统字体枚举可用：“" + rec.Family + "”");
            string interId = OvtWriter.IdPrefix + FontCatalog.Slug(rec.Family).ToLowerInvariant();
            string ovt = OvtWriter.FontOvtPath(c.Obs, rec.Family);

            OpResult a1 = Ops.Apply(c.Obs, c.State, mocha, "Inter", "Inter");
            L.Line("    应用 Mocha + Inter：" + a1.Info + (string.IsNullOrEmpty(a1.Error) ? "" : " 错误：" + a1.Error));
            L.Check(a1.Ok && a1.Changed && QaSame(a1.Theme, interId), "在在线皮肤 Mocha 上应用 Inter：Theme = " + a1.Theme);
            L.Check(QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, interId), "user.ini 实际 Theme 指向 Inter 字体变体");
            QaOvtCheck(L, ovt, mocha, true, "Inter 字体变体 extends = com.obsproject.Catppuccin.Mocha（深色）");
            byte[] raw = File.ReadAllBytes(c.Obs.UserIniPath);
            L.Check(QaBom(raw) && !ContainsCr(raw) && CountDiffLines(c.RawOrigin, raw) == 1, "user.ini 仍为 BOM + LF，且相对初始仅 Theme 一行不同");

            OpResult a2 = Ops.Apply(c.Obs, c.State, mocha, "Inter", "Inter");
            L.Line("    重复应用 Mocha + Inter：" + a2.Info);
            L.Check(a2.Ok && !a2.Changed, "同一外观重复应用判定为无需修改");

            OpResult a3 = Ops.Apply(c.Obs, c.State, frappe, "Inter", "Inter");
            L.Line("    仅切换皮肤为 Frappe（字体仍为 Inter）：" + a3.Info + (string.IsNullOrEmpty(a3.Error) ? "" : " 错误：" + a3.Error));
            L.Check(a3.Ok && a3.Changed && QaSame(a3.Theme, interId), "同一字体换皮肤：操作未跳过（Changed=True），Theme 仍为 " + a3.Theme);
            QaOvtCheck(L, ovt, frappe, true, "字体变体内容已改写：extends = com.obsproject.Catppuccin.Frappe");

            OpResult a4 = Ops.Apply(c.Obs, c.State, latte, "Inter", "Inter");
            L.Line("    切换为浅色风味 Latte：Changed=" + a4.Changed + " Theme=" + a4.Theme);
            L.Check(a4.Ok && a4.Changed && QaSame(a4.Theme, interId), "叠加浅色风味 Latte 成功");
            QaOvtCheck(L, ovt, latte, false, "Latte 为浅色：字体变体 extends = Latte，dark = false");

            OpResult a5 = Ops.Apply(c.Obs, c.State, classic, "Inter", "Inter");
            L.Line("    切回内置 Classic（字体仍为 Inter）：Changed=" + a5.Changed + " Theme=" + a5.Theme);
            L.Check(a5.Ok && a5.Changed && QaSame(a5.Theme, interId), "从在线皮肤切回内置 Classic 成功");
            QaOvtCheck(L, ovt, classic, true, "切回内置皮肤后字体变体 extends 改回 Classic，dark = true");

            // 删除字体变体：只删变体、字体保留、正在使用时回退
            OpResult d1 = Ops.RemoveThemeFile(c.Obs, c.State, interId);
            L.Line("    删除字体变体：" + d1.Info + (string.IsNullOrEmpty(d1.Error) ? "" : " " + d1.Error));
            L.Check(d1.Ok && d1.Changed, "RemoveThemeFile(字体变体) 返回成功");
            L.Check(QaSame(d1.Theme, c.OriginTheme) && QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme), "删除正在使用的字体变体：Theme 自动回退到初始主题 " + c.OriginTheme);
            L.Check(QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "回退后 user.ini SHA256 与初始一致");
            L.Check(!File.Exists(ovt), "字体变体 .ovt 文件已删除");
            reg = FontCatalog.UserFontRegistry();
            L.Check(reg.ContainsKey(rec.RegistryValue) && File.Exists(rec.FilePath) && c.State.Fonts.Count == 1, "字体本身保留：HKCU 注册值、字体文件与安装记录都在");
            L.Check(QaFontRecordCount(c.State, "font-ovt") == 0 && QaFontRecordCount(c.State, "skin") == 1 && QaFontRecordCount(c.State, "skin-variant") == 4,
                "只删除了字体变体记录；在线皮肤的 5 条记录不受影响");

            OpResult a6 = Ops.Apply(c.Obs, c.State, classic, "Inter", "Inter");
            L.Line("    再次应用 Classic + Inter：" + a6.Info + (string.IsNullOrEmpty(a6.Error) ? "" : " 错误：" + a6.Error));
            L.Check(a6.Ok && a6.Changed && QaSame(a6.Theme, interId), "删除变体后再次应用：重新生成字体变体并写入 Theme");
            QaOvtCheck(L, ovt, classic, true, "重建的字体变体 extends = Classic");
            L.Check(QaFontRecordCount(c.State, "font-ovt") == 1 && File.Exists(ovt), "状态与磁盘重新记录了该字体变体");

            OpResult rm = Ops.RemoveOnlineFont(c.Obs, c.State, rec.RegistryValue);
            L.Line("    卸载 Inter：" + rm.Info + (string.IsNullOrEmpty(rm.Error) ? "" : " " + rm.Error));
            L.Check(rm.Ok, "卸载正在使用的在线字体返回成功");
            reg = FontCatalog.UserFontRegistry();
            L.Check(!reg.ContainsKey(rec.RegistryValue) && !File.Exists(rec.FilePath), "Inter 的 HKCU 注册值与用户字体文件均已移除");
            L.Check(!File.Exists(ovt), "Inter 的字体变体 .ovt 已一并删除");
            L.Check(c.State.Fonts.Count == 0 && c.State.FindFont(rec.RegistryValue) == null && QaFontRecordCount(c.State, "font-ovt") == 0, "状态中已无 Inter 字体及其变体记录");
            L.Check(QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme) && QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "Theme 自动回退到初始主题，user.ini SHA256 与初始一致");
            L.Check(QaFontRecordCount(c.State, "skin") == 1 && QaFontRecordCount(c.State, "skin-variant") == 4, "在线皮肤记录保持完整（5 条）");
        }

        // 皮肤删除 / 卸载流程：仅删变体、删正在使用的变体、删基础主题连带整套、RemoveOnlineSkin 卸载
        private static void QaSkinDeletionFlow(QaCtx c)
        {
            QaLog L = c.Log;
            const string mocha = "com.obsproject.Catppuccin.Mocha";
            const string macchiato = "com.obsproject.Catppuccin.Macchiato";
            const string frappe = "com.obsproject.Catppuccin.Frappe";
            const string latte = "com.obsproject.Catppuccin.Latte";
            string dir = c.Obs.ThemesUserDir;

            L.Line("");
            L.Line("--- 在线皮肤的切换与删除 ---");
            OpResult s1 = Ops.Apply(c.Obs, c.State, mocha, "", "");
            L.Line("    应用 Mocha（皮肤默认字体）：" + s1.Info + (string.IsNullOrEmpty(s1.Error) ? "" : " 错误：" + s1.Error));
            L.Check(s1.Ok && s1.Changed && UserIni.Load(c.Obs.UserIniPath).Theme == mocha, "应用在线皮肤 Mocha（不叠加字体）：Theme = " + mocha);
            L.Check(QaBom(File.ReadAllBytes(c.Obs.UserIniPath)) && !ContainsCr(File.ReadAllBytes(c.Obs.UserIniPath)) && CountDiffLines(c.RawOrigin, File.ReadAllBytes(c.Obs.UserIniPath)) == 1,
                "user.ini 仍为 BOM + LF，且相对初始仅 Theme 一行不同");
            L.Check(Ops.CanApplyAsSkin(c.State, Ops.FindTheme(ThemeScanner.Scan(c.Obs), latte)), "扫描仍可应用在线皮肤 Latte");

            OpResult s2 = Ops.Apply(c.Obs, c.State, latte, "", "");
            L.Line("    应用 Latte：" + s2.Info);
            L.Check(s2.Ok && s2.Changed && UserIni.Load(c.Obs.UserIniPath).Theme == latte, "切换到浅色风味 Latte：Theme = " + latte);

            // 1) 删除未使用的变体 Frappe：只删该文件，当前主题不变
            OpResult d1 = Ops.RemoveThemeFile(c.Obs, c.State, frappe);
            L.Line("    删除未使用的变体 Frappe：" + d1.Info + (string.IsNullOrEmpty(d1.Error) ? "" : " " + d1.Error));
            L.Check(d1.Ok && d1.Changed && d1.Theme == latte && UserIni.Load(c.Obs.UserIniPath).Theme == latte, "删除未使用的变体：当前主题 Latte 不受影响");
            L.Check(!File.Exists(Path.Combine(dir, "Catppuccin_Frappe.ovt")) && File.Exists(Path.Combine(dir, "Catppuccin.obt")) && File.Exists(Path.Combine(dir, "Catppuccin_Mocha.ovt")) &&
                    File.Exists(Path.Combine(dir, "Catppuccin_Macchiato.ovt")) && File.Exists(Path.Combine(dir, "Catppuccin_Latte.ovt")),
                "只删除 Catppuccin_Frappe.ovt；基础主题、其它 3 个变体与 Latte 当前文件仍在");
            L.Check(QaFontRecordCount(c.State, "skin") == 1 && QaFontRecordCount(c.State, "skin-variant") == 3, "状态：skin=1，skin-variant=3");
            L.Check(UserIni.Load(c.Obs.UserIniPath).Theme == latte && QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin) == false, "user.ini 仍保持 Latte 主题（未回退）");
            L.Check(!File.Exists(Path.Combine(dir, "OBSAppearanceStudio_Font_Microsoft_YaHei_UI.ovt")), "无无关字体变体残留");

            // 2) 应用 Macchiato 后删除正在使用的变体：回退到安全主题，只删该变体
            OpResult s3 = Ops.Apply(c.Obs, c.State, macchiato, "", "");
            L.Line("    应用 Macchiato：" + s3.Info);
            L.Check(s3.Ok && s3.Changed && UserIni.Load(c.Obs.UserIniPath).Theme == macchiato, "应用 Macchiato 成功");
            OpResult d2 = Ops.RemoveThemeFile(c.Obs, c.State, macchiato);
            L.Line("    删除正在使用的变体 Macchiato：" + d2.Info + (string.IsNullOrEmpty(d2.Error) ? "" : " " + d2.Error));
            L.Check(d2.Ok && d2.Changed && QaSame(d2.Theme, c.OriginTheme) && QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme), "删除正在使用的变体：Theme 自动回退到安全主题 " + d2.Theme);
            L.Check(!string.IsNullOrEmpty(d2.BackupPath) && File.Exists(d2.BackupPath), "回退前已备份 user.ini：" + Path.GetFileName(d2.BackupPath));
            L.Check(QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "回退后 user.ini SHA256 与初始一致");
            L.Check(!File.Exists(Path.Combine(dir, "Catppuccin_Macchiato.ovt")) && File.Exists(Path.Combine(dir, "Catppuccin.obt")) && File.Exists(Path.Combine(dir, "Catppuccin_Mocha.ovt")) && File.Exists(Path.Combine(dir, "Catppuccin_Latte.ovt")),
                "只删除 Catppuccin_Macchiato.ovt；基础主题、Mocha、Latte 保留");
            L.Check(QaFontRecordCount(c.State, "skin") == 1 && QaFontRecordCount(c.State, "skin-variant") == 2, "状态：skin=1，skin-variant=2");

            // 3) 删除基础主题：连带全部变体；当时正在使用 Mocha 则回退
            OpResult s4 = Ops.Apply(c.Obs, c.State, mocha, "", "");
            L.Line("    应用 Mocha：" + s4.Info + " Theme=" + s4.Theme);
            L.Check(s4.Ok && UserIni.Load(c.Obs.UserIniPath).Theme == mocha, "再次应用 Mocha 成功");
            OpResult d3 = Ops.RemoveThemeFile(c.Obs, c.State, "com.obsproject.Catppuccin");
            L.Line("    删除基础主题 Catppuccin.obt：" + d3.Info + (string.IsNullOrEmpty(d3.Error) ? "" : " " + d3.Error));
            L.Check(d3.Ok && d3.Changed && QaSame(d3.Theme, c.OriginTheme) && QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme), "删除基础主题（正在使用 Mocha）：自动回退到安全主题 " + d3.Theme);
            L.Check(QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "回退后 user.ini SHA256 与初始一致");
            L.Check(!File.Exists(Path.Combine(dir, "Catppuccin.obt")) && !File.Exists(Path.Combine(dir, "Catppuccin_Mocha.ovt")) && !File.Exists(Path.Combine(dir, "Catppuccin_Latte.ovt")),
                "基础主题与剩余变体（Mocha、Latte）全部删除");
            L.Check(QaFontRecordCount(c.State, "skin") == 0 && QaFontRecordCount(c.State, "skin-variant") == 0, "状态中已无皮肤记录");
            string[] left = Directory.GetFiles(dir);
            bool onlyOurs = left.Length == c.ThemesBefore.Count;
            for (int i = 0; i < left.Length; i++) if (!c.ThemesBefore.Contains(left[i])) onlyOurs = false;
            L.Check(onlyOurs, "用户主题目录恢复为测试前的内容（仅剩用户原有的 " + c.ThemesBefore.Count + " 个 ClearType 主题）");

            // 4) RemoveOnlineSkin：重装（命中缓存）→ 叠加系统字体变体 → 卸载整套皮肤并清理悬空字体变体
            SkinItem skin = Catalog.FindSkin("catppuccin");
            bool cached = true;
            for (int i = 0; i < skin.Files.Count && cached; i++)
            {
                SkinFile f = skin.Files[i];
                if (!QaSame(Util.Sha256File(Path.Combine(c.Dl.CacheDir, f.FileName)), f.Sha256)) cached = false;
            }
            L.Check(cached, "皮肤 5 个文件仍在下载缓存中（再次安装无需重新联网）");
            if (!QaFetchAndInstallSkin(c)) return;
            OpResult s5 = Ops.Apply(c.Obs, c.State, mocha, "Microsoft YaHei UI", "Microsoft YaHei UI");
            string yaheiId = OvtWriter.IdPrefix + FontCatalog.Slug("Microsoft YaHei UI").ToLowerInvariant();
            string yaheiOvt = OvtWriter.FontOvtPath(c.Obs, "Microsoft YaHei UI");
            L.Line("    在 Mocha 上叠加系统字体 Microsoft YaHei UI：" + s5.Info + (string.IsNullOrEmpty(s5.Error) ? "" : " 错误：" + s5.Error));
            L.Check(s5.Ok && QaSame(s5.Theme, yaheiId) && File.Exists(yaheiOvt), "系统字体 Microsoft YaHei UI + 在线皮肤 Mocha 应用成功，Theme = " + s5.Theme);
            L.Check(!string.IsNullOrEmpty(s5.BackupPath) && File.Exists(s5.BackupPath), "应用前已备份 user.ini：" + Path.GetFileName(s5.BackupPath));
            QaOvtCheck(L, yaheiOvt, mocha, true, "系统字体变体 extends = Mocha，dark = true");
            L.Check(c.State.Fonts.Count == 0, "系统自带字体不会被当作在线字体记录或复制（Fonts=0）");

            OpResult u1 = Ops.RemoveOnlineSkin(c.Obs, c.State, "com.obsproject.Catppuccin.Mocha");
            L.Line("    卸载整套皮肤（以主题 id 调用 RemoveOnlineSkin）：" + u1.Info + (string.IsNullOrEmpty(u1.Error) ? "" : " 错误：" + u1.Error));
            L.Check(u1.Ok && u1.Changed && QaSame(u1.Theme, c.OriginTheme) && QaSame(UserIni.Load(c.Obs.UserIniPath).Theme, c.OriginTheme), "正在使用皮肤字体变体时卸载：Theme 自动回退到安全主题 " + u1.Theme);
            L.Check(QaSame(Util.Sha256File(c.Obs.UserIniPath), c.ShaOrigin), "回退后 user.ini SHA256 与初始一致");
            for (int i = 0; i < skin.Files.Count; i++)
                if (File.Exists(Path.Combine(dir, skin.Files[i].FileName))) L.Check(false, "皮肤文件应已删除：" + skin.Files[i].FileName);
            L.Check(!File.Exists(yaheiOvt), "依赖该皮肤的悬空字体变体 .ovt 已一并清理");
            L.Check(c.State.Themes.Count == 0 && c.State.Fonts.Count == 0, "卸载整套皮肤后状态清空（Themes=0，Fonts=0）");
            left = Directory.GetFiles(dir);
            onlyOurs = left.Length == c.ThemesBefore.Count;
            for (int i = 0; i < left.Length; i++) if (!c.ThemesBefore.Contains(left[i])) onlyOurs = false;
            L.Check(onlyOurs, "用户主题目录再次恢复为测试前的内容");
        }

        private static int RunOnlineTest(string[] args)
        {
            string logPath = Environment.GetEnvironmentVariable("OBSTUDIO_QA_LOG");
            if (string.IsNullOrEmpty(logPath)) logPath = Path.Combine(Path.GetTempPath(), "OBSAppearanceStudio-online-test.log");
            // QA 数据目录：放在测试 exe 所在目录，绝不触碰真实的 %LOCALAPPDATA%\OBSAppearanceStudio
            string rootDir = Path.GetDirectoryName(Application.ExecutablePath);
            string dataDir = Environment.GetEnvironmentVariable("OBSTUDIO_QA_DATA");
            if (string.IsNullOrEmpty(dataDir)) dataDir = Path.Combine(rootDir, "qa-data");
            try { if (Directory.Exists(dataDir)) Directory.Delete(dataDir, true); } catch { }
            Directory.CreateDirectory(dataDir);
            Util.DataDirOverride = dataDir;
            Downloader.OverrideCacheDir = Path.Combine(dataDir, "downloads");

            QaLog L = new QaLog(logPath);
            int code = 0;
            ObsInfo obs = null;
            State state = null;
            byte[] rawOrigin = null;
            string shaOrigin = "", originTheme = "";
            HashSet<string> themesBefore = null, backupsBefore = null;
            try
            {
                L.Line("=== OBS 外观工作台 在线功能集成测试（QA 构建） ===");
                L.Line("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                L.Line("程序：" + Application.ExecutablePath);
                L.Line("QA 数据目录（重定向）：" + Util.DataDir);
                L.Line("下载缓存目录：" + Downloader.OverrideCacheDir);
                obs = ObsLocator.Locate();
                if (obs == null || !obs.Found || !File.Exists(obs.UserIniPath))
                {
                    L.Line("!! 未找到 OBS 或 user.ini，无法测试。");
                    code = 3;
                }
                else
                {
                    L.Line("OBS：" + obs.Version + "  " + obs.InstallDir);
                    L.Line("user.ini：" + obs.UserIniPath);
                    L.Line("用户主题目录：" + obs.ThemesUserDir);
                    rawOrigin = File.ReadAllBytes(obs.UserIniPath);
                    shaOrigin = Util.Sha256File(obs.UserIniPath);
                    originTheme = UserIni.Load(obs.UserIniPath).Theme;
                    L.Line("初始 user.ini：SHA256=" + shaOrigin + "  Theme=" + originTheme + "  BOM=" + QaBom(rawOrigin) + "  CR=" + ContainsCr(rawOrigin));
                    state = State.Load();
                    themesBefore = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (Directory.Exists(obs.ThemesUserDir))
                        foreach (string f in Directory.GetFiles(obs.ThemesUserDir)) themesBefore.Add(f);
                    backupsBefore = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (Directory.Exists(obs.BackupsDir))
                        foreach (string f in Directory.GetFiles(obs.BackupsDir, "*.bak")) backupsBefore.Add(f);
                    L.Line("测试前：用户主题目录 " + themesBefore.Count + " 个文件，备份目录 " + backupsBefore.Count + " 个 .bak");

                    QaCtx c = new QaCtx();
                    c.Log = L; c.Obs = obs; c.State = state; c.Dl = new Downloader(); c.RawOrigin = rawOrigin; c.ShaOrigin = shaOrigin;
                    c.OriginTheme = originTheme == null ? "" : originTheme; c.ThemesBefore = themesBefore; c.BackupsBefore = backupsBefore;

                    QaStructuralChecks(L);

                    string probeDetail;
                    bool net = QaProbe(Catalog.Fonts[0].Url, out probeDetail);
                    L.Line("");
                    L.Line("--- 网络探测：" + (net ? "可达" : "不可达") + "（" + probeDetail + "） ---");
                    if (!net)
                    {
                        L.Line("!! 当前环境无法访问 CDN，在线下载能力未能实测；未对系统做任何修改。");
                        code = 6;
                    }
                    else
                    {
                        for (int i = 0; i < Catalog.Fonts.Length; i++)
                        {
                            FontItem f = Catalog.Fonts[i];
                            if (f.Id == "inter") continue;   // Inter 放到在线皮肤之后单独测试叠加场景
                            QaRoundTripFont(c, f);
                        }
                        bool skinOk = QaFetchAndInstallSkin(c);
                        QaInterFlow(c);
                        if (skinOk) QaSkinDeletionFlow(c);

                        L.Line("");
                        L.Line("--- 收尾：一键还原到初始状态 ---");
                        if (state.HasOrigin)
                        {
                            OpResult rr = Ops.RestoreOrigin(obs, state);
                            L.Line("  Ok=" + rr.Ok + "  " + rr.Info + (string.IsNullOrEmpty(rr.Error) ? "" : "  " + rr.Error));
                            L.Check(rr.Ok, "Ops.RestoreOrigin 返回成功");
                            L.Check(QaSame(Util.Sha256File(obs.UserIniPath), shaOrigin) && QaSame(UserIni.Load(obs.UserIniPath).Theme, originTheme), "一键还原后 user.ini SHA256 与 Theme 回到测试前初始值");
                            L.Check(state.Themes.Count == 0 && state.Fonts.Count == 0, "一键还原后状态中无本工具创建的主题与在线字体");
                        }
                        else L.Line("  本次测试未产生修改记录，无需还原。");
                    }
                }
            }
            catch (Exception ex)
            {
                L.Line("");
                L.Line("!! 测试过程抛出异常：" + ex);
                L.Check(false, "测试过程不应抛出未处理异常");
            }
            finally
            {
                // ---------- 安全收尾：即使中途失败，也要把系统恢复到测试前快照 ----------
                int leftoverFiles = 0, leftoverFonts = 0;
                if (obs != null && rawOrigin != null)
                {
                    try
                    {
                        string nowSha = Util.Sha256File(obs.UserIniPath);
                        if (!QaSame(nowSha, shaOrigin))
                        {
                            if (state != null) { try { Ops.RestoreOrigin(obs, state); } catch { } }
                            nowSha = Util.Sha256File(obs.UserIniPath);
                            if (!QaSame(nowSha, shaOrigin))
                            {
                                Util.AtomicWrite(obs.UserIniPath, rawOrigin);
                                L.Line("  [清理] 从内存快照恢复 user.ini");
                            }
                        }
                        bool iniOk = QaSame(Util.Sha256File(obs.UserIniPath), shaOrigin) && QaSame(UserIni.Load(obs.UserIniPath).Theme, originTheme);
                        L.Check(iniOk, "最终校验：user.ini SHA256 与 Theme 与测试前快照完全一致");
                    }
                    catch (Exception ex) { L.Line("  !! 校验/恢复 user.ini 失败：" + ex.Message); L.Check(false, "最终 user.ini 恢复校验"); }

                    try
                    {
                        Dictionary<string, string> reg = FontCatalog.UserFontRegistry();
                        List<string> keysToDrop = new List<string>();
                        foreach (KeyValuePair<string, string> kv in reg)
                        {
                            if (!FontCatalog.IsUserFontFile(kv.Value)) continue;
                            string fn = Path.GetFileName(kv.Value);
                            bool ours = false;
                            for (int i = 0; i < Catalog.Fonts.Length; i++) if (QaSame(Catalog.Fonts[i].FileName, fn)) ours = true;
                            if (ours) keysToDrop.Add(kv.Key);
                        }
                        for (int i = 0; i < keysToDrop.Count; i++)
                        {
                            string path = reg[keysToDrop[i]];
                            FontCatalog.UninstallUserFont(keysToDrop[i], path);
                            leftoverFonts++;
                            L.Line("  [清理] 卸载遗留的测试字体：" + keysToDrop[i]);
                        }
                        string tampered = Path.Combine(FontCatalog.UserFontsDir, "tampered-inter.ttf");
                        if (File.Exists(tampered)) { try { File.Delete(tampered); } catch { } }
                        string uf = FontCatalog.UserFontsDir;
                        if (Directory.Exists(uf) && Directory.GetFileSystemEntries(uf).Length == 0)
                        {
                            try { Directory.Delete(uf); L.Line("  [清理] 测试产生的空字体目录已移除：" + uf); } catch { }
                        }
                        int remain = 0;
                        foreach (KeyValuePair<string, string> kv in FontCatalog.UserFontRegistry()) if (FontCatalog.IsUserFontFile(kv.Value)) remain++;
                        L.Check(remain == 0, "最终校验：当前用户字体注册表中无遗留的在线字体（剩余 " + remain + "）");
                    }
                    catch (Exception ex) { L.Line("  !! 清理字体失败：" + ex.Message); }

                    try
                    {
                        if (Directory.Exists(obs.ThemesUserDir))
                        {
                            foreach (string fp in Directory.GetFiles(obs.ThemesUserDir))
                            {
                                if (themesBefore != null && themesBefore.Contains(fp)) continue;
                                if (Ops.IsOurFontFile(fp) || Ops.IsCatalogSkinFile(fp))
                                {
                                    try { File.Delete(fp); leftoverFiles++; L.Line("  [清理] 删除遗留主题文件：" + Path.GetFileName(fp)); }
                                    catch (Exception ex) { L.Line("  !! 无法删除遗留主题文件 " + Path.GetFileName(fp) + "：" + ex.Message); }
                                }
                                else L.Line("  !! 发现测试前不存在的未知主题文件（未删除）：" + Path.GetFileName(fp));
                            }
                        }
                        bool dirOk = true;
                        if (themesBefore != null)
                        {
                            foreach (string fp in Directory.GetFiles(obs.ThemesUserDir)) if (!themesBefore.Contains(fp)) dirOk = false;
                            if (themesBefore.Count != Directory.GetFiles(obs.ThemesUserDir).Length) dirOk = false;
                        }
                        L.Check(dirOk, "最终校验：用户主题目录内容与测试前快照一致（用户原有文件未被改动）");
                    }
                    catch (Exception ex) { L.Line("  !! 清理主题目录失败：" + ex.Message); }

                    try
                    {
                        int removedBak = 0;
                        if (Directory.Exists(obs.BackupsDir) && backupsBefore != null)
                        {
                            foreach (string bp in Directory.GetFiles(obs.BackupsDir, "*.bak"))
                            {
                                if (backupsBefore.Contains(bp)) continue;
                                try { File.Delete(bp); removedBak++; } catch { }
                            }
                            bool bakOk = true;
                            foreach (string bp in Directory.GetFiles(obs.BackupsDir, "*.bak")) if (!backupsBefore.Contains(bp)) bakOk = false;
                            L.Check(bakOk, "最终校验：测试期间新增的 " + removedBak + " 个自动备份已清理，仅保留测试前已有的备份");
                        }
                    }
                    catch (Exception ex) { L.Line("  !! 清理备份失败：" + ex.Message); }
                }
                L.Line("");
                if (code == 0 && L.Failures > 0) code = 4;
                L.Line(code == 0 ? "=== 在线功能集成测试通过：全部检查项成功 ===" : (code == 6 ? "=== 未测试：网络不可达 ===" : "=== 测试未通过：失败/异常项 " + L.Failures + "，退出码 " + code + " ==="));
                L.Close();
            }
            return code;
        }
    }
}
