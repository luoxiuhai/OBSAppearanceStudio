using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace ObsAppearanceStudio
{
    internal sealed class FontFace
    {
        public string Family = "";
        public string Style = "";
        public string FullName = "";
        public string PostScript = "";
        public string FilePath = "";
        public bool Installed;          // 是否已在系统可用
        public bool UserInstalled;      // 是否安装到当前用户（本工具或其它用户级安装）
        public string RegistryValue = "";
        public string License = "";
        public string Source = "";      // "system" / "online"
        public string Note = "";
        public string DisplayName
        {
            get { return string.IsNullOrEmpty(Style) || Style == "Regular" ? Family : Family + " " + Style; }
        }
        public override string ToString() { return DisplayName; }
    }

    internal static class FontCatalog
    {
        public const string UserFontsDirName = "Fonts";
        private const int WM_FONTCHANGE = 0x001D;
        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool RemoveFontResourceEx(string lpFileName, uint fl, IntPtr pdv);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam,
            int flags, int timeout, out IntPtr result);

        public static string UserFontsDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Windows", UserFontsDirName);
            }
        }

        private const string FontsRegPath = "Software\\Microsoft\\Windows NT\\CurrentVersion\\Fonts";

        public static void BroadcastFontChange()
        {
            try
            {
                IntPtr r;
                SendMessageTimeout(HWND_BROADCAST, WM_FONTCHANGE, IntPtr.Zero, IntPtr.Zero, 0, 1000, out r);
            }
            catch { }
        }

        /// <summary>枚举系统当前可用字体族（去重、排序）。</summary>
        public static List<string> InstalledFamilies()
        {
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (InstalledFontCollection col = new InstalledFontCollection())
                {
                    for (int i = 0; i < col.Families.Length; i++)
                    {
                        string n = col.Families[i].Name;
                        if (string.IsNullOrEmpty(n)) continue;
                        if (seen.Add(n)) names.Add(n);
                    }
                }
            }
            catch { }
            names.Sort(StringComparer.CurrentCultureIgnoreCase);
            return names;
        }

        public static bool IsFamilyAvailable(string family)
        {
            if (string.IsNullOrEmpty(family)) return false;
            try
            {
                using (InstalledFontCollection col = new InstalledFontCollection())
                {
                    for (int i = 0; i < col.Families.Length; i++)
                        if (string.Equals(col.Families[i].Name, family, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }
            // 本会话内刚安装的当前用户字体：GDI+ 集合不刷新，改查 HKCU 字体注册表
            Dictionary<string, string> reg = UserFontRegistry();
            foreach (string name in reg.Keys)
            {
                string n = name;
                int p = n.LastIndexOf(" (TrueType)", StringComparison.OrdinalIgnoreCase);
                if (p > 0) n = n.Substring(0, p);
                if (string.Equals(n, family, StringComparison.OrdinalIgnoreCase)) return true;
                if (n.StartsWith(family + " ", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>推荐（中文界面常用）字体族，按优先级。取值为本机 GDI+ 枚举到的名称。</summary>
        public static readonly string[] Recommended = new string[]
        {
            "Microsoft YaHei UI",
            "微软雅黑",
            "MiSans",
            "Segoe UI",
            "Segoe UI Variable Text",
            "微軟正黑體",
            "等线",
            "黑体",
            "宋体"
        };

        /// <summary>
        /// 把 GDI+ 本地化字体名换算为 Qt/OBS 能识别的英文规范名（写入 .ovt 时使用）。
        /// 已支持英文名的字体保持原样。
        /// </summary>
        public static string CanonicalFamily(string family)
        {
            if (string.IsNullOrEmpty(family)) return family;
            switch (family)
            {
                case "微软雅黑": return "Microsoft YaHei";
                case "微软雅黑 Light": return "Microsoft YaHei Light";
                case "微軟正黑體": return "Microsoft JhengHei";
                case "微軟正黑體 Light": return "Microsoft JhengHei Light";
                case "等线": return "DengXian";
                case "等线 Light": return "DengXian Light";
                case "黑体": return "SimHei";
                case "宋体": return "SimSun";
                case "新宋体": return "NSimSun";
                case "楷体": return "KaiTi";
                case "仿宋": return "FangSong";
                case "幼圆": return "YouYuan";
                case "隶书": return "LiSu";
                case "华文细黑": return "STXihei";
                case "华文黑体": return "STHeiti";
                case "华文楷体": return "STKaiti";
                case "华文宋体": return "STSong";
                case "华文中宋": return "STZhongsong";
                case "华文仿宋": return "STFangsong";
                default: return family;
            }
        }

        public static bool IsRecommended(string family)
        {
            for (int i = 0; i < Recommended.Length; i++)
                if (string.Equals(Recommended[i], family, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string RecommendationNote(string family)
        {
            if (string.Equals(family, "Microsoft YaHei UI", StringComparison.OrdinalIgnoreCase))
                return "Windows 中文界面标准字体（微软雅黑 UI），字形清晰，最稳妥。";
            if (string.Equals(family, "微软雅黑", StringComparison.OrdinalIgnoreCase) || string.Equals(family, "Microsoft YaHei", StringComparison.OrdinalIgnoreCase))
                return "微软雅黑，笔画略粗，标题醒目；数字与英文也很好看。";
            if (string.Equals(family, "MiSans", StringComparison.OrdinalIgnoreCase))
                return "小米开源字体，笔画均匀，现代感强（系统已预装）。";
            if (string.Equals(family, "Segoe UI", StringComparison.OrdinalIgnoreCase))
                return "Windows 英文界面字体，简洁耐看；中文回退到微软雅黑。";
            if (string.Equals(family, "Segoe UI Variable Text", StringComparison.OrdinalIgnoreCase))
                return "Windows 11 可变字体，小字号清晰，适合英文与数字。";
            if (string.Equals(family, "微軟正黑體", StringComparison.OrdinalIgnoreCase) || string.Equals(family, "Microsoft JhengHei", StringComparison.OrdinalIgnoreCase))
                return "繁体中文界面字体（微軟正黑體）。";
            if (string.Equals(family, "等线", StringComparison.OrdinalIgnoreCase) || string.Equals(family, "DengXian", StringComparison.OrdinalIgnoreCase))
                return "等线，细笔画现代黑体，适合大屏与清爽风格。";
            if (string.Equals(family, "黑体", StringComparison.OrdinalIgnoreCase) || string.Equals(family, "SimHei", StringComparison.OrdinalIgnoreCase))
                return "黑体（SimHei），笔画较粗，辨识度高。";
            if (string.Equals(family, "宋体", StringComparison.OrdinalIgnoreCase) || string.Equals(family, "SimSun", StringComparison.OrdinalIgnoreCase))
                return "宋体（SimSun），传统衬线，小字号界面可读性一般。";
            return "";
        }

        /// <summary>读取 HKCU 用户字体注册表，返回 值名 → 文件路径。</summary>
        public static Dictionary<string, string> UserFontRegistry()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(FontsRegPath))
                {
                    if (k == null) return d;
                    string[] names = k.GetValueNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        string v = Convert.ToString(k.GetValue(names[i]));
                        if (!string.IsNullOrEmpty(v)) d[names[i]] = v;
                    }
                }
            }
            catch { }
            return d;
        }

        public static bool IsUserFontFile(string path)
        {
            try
            {
                string dir = UserFontsDir;
                if (!Directory.Exists(dir)) return false;
                string full = Path.GetFullPath(path);
                string d = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
                return full.StartsWith(d, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        // ---------- TTF 名称解析 ----------

        public static FontFace ReadFace(string path)
        {
            FontFace f = new FontFace();
            f.FilePath = path;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] head = new byte[12];
                    if (fs.Read(head, 0, 12) != 12) return f;
                    if (head[0] == 't' && head[1] == 't' && head[2] == 'c' && head[3] == 'f')
                    {
                        f.Note = "字体集合（TTC），仅支持单字体文件";
                        return f;
                    }
                    int numTables = (head[4] << 8) | head[5];
                    long nameOffset = -1, nameLength = 0;
                    for (int i = 0; i < numTables; i++)
                    {
                        byte[] rec = new byte[16];
                        if (fs.Read(rec, 0, 16) != 16) break;
                        string tag = Encoding.ASCII.GetString(rec, 0, 4);
                        if (tag == "name")
                        {
                            nameOffset = ((long)rec[8] << 24) | ((long)rec[9] << 16) | ((long)rec[10] << 8) | rec[11];
                            nameLength = ((long)rec[12] << 24) | ((long)rec[13] << 16) | ((long)rec[14] << 8) | rec[15];
                            break;
                        }
                    }
                    if (nameOffset < 0 || nameLength <= 0 || nameLength > 1024 * 1024) return f;

                    fs.Position = nameOffset;
                    byte[] tbl = new byte[nameLength];
                    int read = 0;
                    while (read < tbl.Length)
                    {
                        int n = fs.Read(tbl, read, tbl.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    if (read < 6) return f;
                    int count = (tbl[2] << 8) | tbl[3];
                    int stringOff = (tbl[4] << 8) | tbl[5];

                    Dictionary<int, string> best = new Dictionary<int, string>();
                    Dictionary<int, int> bestScore = new Dictionary<int, int>();
                    for (int i = 0; i < count; i++)
                    {
                        int p = 6 + i * 12;
                        if (p + 12 > read) break;
                        int platform = (tbl[p] << 8) | tbl[p + 1];
                        int encoding = (tbl[p + 2] << 8) | tbl[p + 3];
                        int language = (tbl[p + 4] << 8) | tbl[p + 5];
                        int nameId = (tbl[p + 6] << 8) | tbl[p + 7];
                        int len = (tbl[p + 8] << 8) | tbl[p + 9];
                        int off = (tbl[p + 10] << 8) | tbl[p + 11];
                        int abs = stringOff + off;
                        if (abs < 0 || abs + len > read || len <= 0) continue;
                        if (nameId != 1 && nameId != 2 && nameId != 4 && nameId != 6 && nameId != 16) continue;

                        string val = null;
                        if (platform == 3 || platform == 0)
                        {
                            val = Encoding.BigEndianUnicode.GetString(tbl, abs, len);
                        }
                        else if (platform == 1)
                        {
                            val = Encoding.GetEncoding(1252).GetString(tbl, abs, len);
                        }
                        if (val == null) continue;
                        val = val.Replace("\0", "").Trim();
                        if (val.Length == 0) continue;

                        int score = 1;
                        if (platform == 3 && language == 0x409) score = 10;
                        else if (platform == 3) score = 7;
                        else if (platform == 1 && language == 0) score = 5;
                        else if (platform == 0) score = 6;

                        int cur;
                        if (!bestScore.TryGetValue(nameId, out cur) || score > cur)
                        {
                            bestScore[nameId] = score;
                            best[nameId] = val;
                        }
                    }

                    string fam, sub;
                    best.TryGetValue(1, out fam);
                    best.TryGetValue(2, out sub);
                    string full, ps, typo;
                    best.TryGetValue(4, out full);
                    best.TryGetValue(6, out ps);
                    best.TryGetValue(16, out typo);
                    // 使用传统 family（name id 1）：GDI / DirectWrite / Qt 都认可，
                    // 而且与系统字体枚举、注册表值名保持一致（例如 Montserrat Thin）。
                    if (string.IsNullOrEmpty(fam) && !string.IsNullOrEmpty(typo)) fam = typo;
                    f.Family = fam == null ? "" : fam;
                    f.Style = sub == null ? "" : sub;
                    f.FullName = full == null ? "" : full;
                    f.PostScript = ps == null ? "" : ps;
                }
            }
            catch (Exception ex)
            {
                f.Note = "解析字体名失败：" + ex.Message;
            }
            if (string.IsNullOrEmpty(f.Family))
            {
                f.Family = Path.GetFileNameWithoutExtension(path);
                if (f.Family.IndexOf('[') > 0) f.Family = f.Family.Substring(0, f.Family.IndexOf('['));
            }
            if (string.IsNullOrEmpty(f.Style)) f.Style = "Regular";
            return f;
        }

        /// <summary>把字体文件安装到当前用户（不需要管理员权限）。</summary>
        public static FontFace InstallForCurrentUser(string sourceFile, string familyHint)
        {
            FontFace face = ReadFace(sourceFile);
            if (string.IsNullOrEmpty(face.Family) && !string.IsNullOrEmpty(familyHint)) face.Family = familyHint;
            if (string.IsNullOrEmpty(face.Family)) throw new InvalidOperationException("无法识别字体族名");

            string dir = UserFontsDir;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string fileName = Path.GetFileName(sourceFile);
            string dest = Path.Combine(dir, fileName);
            if (File.Exists(dest))
            {
                // 同名文件：若内容相同直接复用
                if (Util.Sha256File(dest) != Util.Sha256File(sourceFile))
                    dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(fileName) + "-" +
                        DateTime.Now.ToString("HHmmss") + Path.GetExtension(fileName));
            }
            if (!File.Exists(dest)) File.Copy(sourceFile, dest, false);

            string valueName = FaceRegistryValueName(face);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(FontsRegPath))
            {
                if (k != null) k.SetValue(valueName, dest, RegistryValueKind.String);
            }
            AddFontResourceEx(dest, 0, IntPtr.Zero);
            BroadcastFontChange();

            face.FilePath = dest;
            face.Installed = true;
            face.UserInstalled = true;
            face.RegistryValue = valueName;
            return face;
        }

        public static string FaceRegistryValueName(FontFace face)
        {
            string style = face.Style == null ? "" : face.Style.Trim();
            string baseName = face.Family;
            if (style.Length > 0 && !string.Equals(style, "Regular", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(style, "Normal", StringComparison.OrdinalIgnoreCase))
                baseName = baseName + " " + style;
            return baseName + " (TrueType)";
        }

        /// <summary>卸载本工具安装的用户级字体（只删指定注册值 + 文件）。</summary>
        public static void UninstallUserFont(string registryValue, string filePath)
        {
            try
            {
                if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                    RemoveFontResourceEx(filePath, 0, IntPtr.Zero);
            }
            catch { }
            try
            {
                if (!string.IsNullOrEmpty(registryValue))
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(FontsRegPath, true))
                    {
                        if (k != null) k.DeleteValue(registryValue, false);
                    }
                }
            }
            catch { }
            try
            {
                if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath) && IsUserFontFile(filePath))
                    File.Delete(filePath);
            }
            catch { }
            BroadcastFontChange();
        }

        /// <summary>用字体族名生成文件名安全的 slug。</summary>
        public static string Slug(string family)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < family.Length; i++)
            {
                char c = family[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (c == ' ' || c == '-' || c == '_') { if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_'); }
            }
            string s = sb.ToString().Trim('_');
            if (s.Length == 0) s = "Font";
            if (s.Length > 40) s = s.Substring(0, 40);
            return s;
        }
    }
}
