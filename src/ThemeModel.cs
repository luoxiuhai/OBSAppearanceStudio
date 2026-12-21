using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsAppearanceStudio
{
    internal sealed class ThemeInfo
    {
        public string FilePath = "";
        public string FileName = "";
        public string Name = "";
        public string Id = "";
        public string Extends = "";
        public string Author = "";
        public bool Dark;
        public bool IsBase;
        public bool IsHighContrast;
        public bool IsVisible = true;
        public bool BuiltIn;
        public bool Valid = true;
        public string InvalidReason = "";
        public string ParentId = "";
        public bool HasFontFamily;
        public bool UsesFontScale;
        public bool UsesDensity;
        public long Size;

        public string KindLabel
        {
            get
            {
                if (IsHighContrast) return "高对比度";
                return IsBase ? "基础主题" : "变体";
            }
        }

        public string SourceLabel { get { return BuiltIn ? "OBS 内置" : "用户安装"; } }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Name) ? FileName : Name;
        }
    }

    internal static class ThemeScanner
    {
        public static List<ThemeInfo> Scan(ObsInfo obs)
        {
            List<ThemeInfo> list = new List<ThemeInfo>();
            if (obs == null) return list;
            if (!string.IsNullOrEmpty(obs.ThemesDir)) ScanDir(obs.ThemesDir, true, list);
            if (!string.IsNullOrEmpty(obs.ThemesUserDir)) ScanDir(obs.ThemesUserDir, false, list);
            Validate(list);
            return list;
        }

        private static void ScanDir(string dir, bool builtIn, List<ThemeInfo> list)
        {
            if (!Directory.Exists(dir)) return;
            string[] files;
            try { files = Directory.GetFiles(dir); }
            catch { return; }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string ext = Path.GetExtension(files[i]).ToLowerInvariant();
                if (ext != ".obt" && ext != ".ovt" && ext != ".oha") continue;
                ThemeInfo t = Parse(files[i], builtIn);
                if (t == null) continue;
                bool dup = false;
                for (int j = 0; j < list.Count; j++)
                {
                    if (string.Equals(list[j].Id, t.Id, StringComparison.Ordinal)) { dup = true; break; }
                }
                if (dup) continue;   // OBS 规则：先扫描到者生效（内置优先）
                list.Add(t);
            }
        }

        public static ThemeInfo Parse(string path, bool builtIn)
        {
            ThemeInfo t = new ThemeInfo();
            t.FilePath = path;
            t.FileName = Path.GetFileName(path);
            t.BuiltIn = builtIn;
            t.IsBase = path.EndsWith(".obt", StringComparison.OrdinalIgnoreCase);
            t.IsHighContrast = path.EndsWith(".oha", StringComparison.OrdinalIgnoreCase);
            t.IsVisible = path.IndexOf("System", StringComparison.OrdinalIgnoreCase) < 0;
            try { t.Size = new FileInfo(path).Length; }
            catch { }

            string text;
            try { text = File.ReadAllText(path, Encoding.UTF8); }
            catch (Exception ex)
            {
                t.Valid = false;
                t.InvalidReason = "无法读取：" + ex.Message;
                return t;
            }

            Dictionary<string, string> meta = ParseMeta(text);
            string v;
            if (meta.TryGetValue("name", out v)) t.Name = v;
            if (meta.TryGetValue("id", out v)) t.Id = v;
            if (meta.TryGetValue("extends", out v)) t.Extends = v;
            if (meta.TryGetValue("author", out v)) t.Author = v;
            if (meta.TryGetValue("dark", out v)) t.Dark = string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(t.Name)) t.Name = Path.GetFileNameWithoutExtension(path);

            t.HasFontFamily = text.IndexOf("font-family", StringComparison.OrdinalIgnoreCase) >= 0;
            t.UsesFontScale = text.IndexOf("obsFontScale", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              text.IndexOf("--font_base", StringComparison.OrdinalIgnoreCase) >= 0;
            t.UsesDensity = text.IndexOf("obsPadding", StringComparison.OrdinalIgnoreCase) >= 0;

            if (string.IsNullOrEmpty(t.Id))
            {
                t.Valid = false;
                t.InvalidReason = "缺少 id";
            }
            else if (!t.IsBase && string.IsNullOrEmpty(t.Extends))
            {
                t.Valid = false;
                t.InvalidReason = "变体缺少 extends";
            }
            return t;
        }

        /// <summary>仿 OBS cf_parser：抓 @OBSThemeMeta { key : 'value' ; ... }</summary>
        public static Dictionary<string, string> ParseMeta(string text)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int start = text.IndexOf("@OBSThemeMeta", StringComparison.Ordinal);
            if (start < 0) return d;
            int brace = text.IndexOf('{', start);
            if (brace < 0) return d;
            int end = text.IndexOf('}', brace);
            if (end < 0) return d;
            string body = text.Substring(brace + 1, end - brace - 1);

            int i = 0;
            while (i < body.Length)
            {
                int colon = body.IndexOf(':', i);
                if (colon < 0) break;
                string key = body.Substring(i, colon - i).Trim();
                int p = colon + 1;
                while (p < body.Length && char.IsWhiteSpace(body[p])) p++;
                if (p >= body.Length) break;
                char q = body[p];
                if (q != '\'' && q != '"')
                {
                    int semi0 = body.IndexOf(';', colon);
                    if (semi0 < 0) break;
                    string v0 = body.Substring(colon + 1, semi0 - colon - 1).Trim();
                    if (key.Length > 0) d[key] = v0;
                    i = semi0 + 1;
                    continue;
                }
                int close = body.IndexOf(q, p + 1);
                if (close < 0) break;
                string val = body.Substring(p + 1, close - p - 1);
                if (key.Length > 0) d[key] = val;
                int semi = body.IndexOf(';', close);
                if (semi < 0) break;
                i = semi + 1;
            }
            return d;
        }

        /// <summary>复刻 OBS FindThemes 的依赖链校验与 parent（第一个 base 祖先）归属。</summary>
        public static void Validate(List<ThemeInfo> themes)
        {
            Dictionary<string, ThemeInfo> byId = new Dictionary<string, ThemeInfo>(StringComparer.Ordinal);
            for (int i = 0; i < themes.Count; i++)
                if (!byId.ContainsKey(themes[i].Id)) byId[themes[i].Id] = themes[i];

            for (int i = 0; i < themes.Count; i++)
            {
                ThemeInfo t = themes[i];
                if (!t.Valid) continue;
                if (t.IsBase && string.IsNullOrEmpty(t.Extends)) continue;   // 纯 base 主题

                string cur = t.Extends;
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                seen.Add(t.Id);
                ThemeInfo firstBase = null;
                bool ok = true;
                string why = "";
                int guard = 0;

                while (!string.IsNullOrEmpty(cur))
                {
                    if (++guard > 32) { ok = false; why = "extends 链过深"; break; }
                    if (!seen.Add(cur)) { ok = false; why = "extends 链循环"; break; }
                    ThemeInfo p;
                    if (!byId.TryGetValue(cur, out p)) { ok = false; why = "找不到父主题：" + cur; break; }
                    if (!p.Valid) { ok = false; why = "父主题无效：" + p.Name; break; }
                    if (!p.IsBase && string.IsNullOrEmpty(p.Extends)) { ok = false; why = "父主题缺少 extends：" + p.Name; break; }
                    if (firstBase == null && p.IsBase) firstBase = p;
                    cur = p.Extends;
                }

                if (!ok)
                {
                    t.Valid = false;
                    t.InvalidReason = why;
                    continue;
                }
                if (firstBase == null)
                {
                    t.Valid = false;
                    t.InvalidReason = "extends 链中没有基础主题";
                    continue;
                }
                if (!t.IsBase) t.ParentId = firstBase.Id;
            }
        }
    }
}
