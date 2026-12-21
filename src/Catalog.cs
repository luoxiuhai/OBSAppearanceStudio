using System;
using System.Collections.Generic;
using System.Drawing;

namespace ObsAppearanceStudio
{
    internal sealed class FontItem
    {
        public string Id = "";
        public string Name = "";
        public string Family = "";
        public string Author = "";
        public string LicenseId = "";
        public string LicenseFile = "";
        public string Url = "";
        public string MirrorUrl = "";
        public string FileName = "";
        public long Size;
        public string Sha256 = "";
        public string Description = "";
        public string Note = "";
        public string Keywords = "";
    }

    internal sealed class SkinFile
    {
        public string Role = "";       // base / variant
        public string ThemeId = "";
        public string Name = "";
        public string Url = "";
        public string MirrorUrl = "";
        public string FileName = "";
        public long Size;
        public string Sha256 = "";
    }

    internal sealed class SkinItem
    {
        public string Id = "";
        public string Name = "";
        public string Author = "";
        public string LicenseId = "";
        public string LicenseFile = "";
        public string Description = "";
        public string PreviewThemeId = "";
        public string Keywords = "";
        public List<SkinFile> Files = new List<SkinFile>();
    }

    /// <summary>用于实时预览的配色（取自各主题实测变量；仅用于本工具的预览框）。</summary>
    internal sealed class SkinPalette
    {
        public string ThemeId = "";
        public bool Dark = true;
        public Color WindowBg;
        public Color PanelBg;
        public Color HeaderBg;
        public Color ControlBg;
        public Color BorderCol;
        public Color TextCol;
        public Color MutedCol;
        public Color AccentCol;
        public Color AccentHoverCol;
        public Color PreviewBg;
        public Color AccentText;
    }

    /// <summary>内嵌资源目录：条目全部固定到上游 commit，含精确字节数与 SHA256。</summary>
    internal static class Catalog
    {
        public const string AppVersion = "1.0.0";
        public const string GoogleFontsCommit = "ba5b6e57f9ba58c967fbe54dafb5eaa12fcc77c9";
        public const string CatppuccinCommit = "054a297d303a5bac4f1652a13b17d78a13201c0e";
        public const string GoogleBase = "https://cdn.jsdelivr.net/gh/google/fonts@" + GoogleFontsCommit + "/ofl/";
        public const string GoogleMirror = "https://fastly.jsdelivr.net/gh/google/fonts@" + GoogleFontsCommit + "/ofl/";
        public const string CatBase = "https://cdn.jsdelivr.net/gh/catppuccin/obs@" + CatppuccinCommit + "/";
        public const string CatMirror = "https://fastly.jsdelivr.net/gh/catppuccin/obs@" + CatppuccinCommit + "/";
        public const string DefaultSkinId = "com.obsproject.Yami.Classic";

        private static string EncodeRel(string rel)
        {
            string[] parts = rel.Split('/');
            for (int i = 0; i < parts.Length; i++) parts[i] = Uri.EscapeDataString(parts[i]);
            return string.Join("/", parts);
        }

        private static FontItem Font(string id, string name, string family, string style, string author,
            string licFile, string rel, long size, string sha, string desc, string note, string keywords)
        {
            FontItem f = new FontItem();
            f.Id = id;
            f.Name = name;
            f.Family = family;
            f.Author = author;
            f.LicenseId = "SIL OFL 1.1";
            f.LicenseFile = licFile;
            f.Url = GoogleBase + EncodeRel(rel);
            f.MirrorUrl = GoogleMirror + EncodeRel(rel);
            f.FileName = rel.Substring(rel.LastIndexOf('/') + 1);
            f.Size = size;
            f.Sha256 = sha;
            f.Description = desc;
            f.Note = note;
            f.Keywords = keywords;
            return f;
        }

        public static readonly FontItem[] Fonts = new FontItem[]
        {
            Font("inter", "Inter", "Inter", "Regular", "The Inter Project Authors", "OFL_inter.txt",
                "inter/Inter[opsz,wght].ttf", 876576L, "29160a80ff49ddcab2c97711247e08b1fab27a484a329ce8b813d820dc559031",
                "为屏幕阅读设计的现代无衬线字体，字形开阔、数字清晰，适合英文界面的 OBS 标签、菜单与计数显示。",
                "拉丁字体，不含中文字形；中文由系统字体回退显示。可变字体，Windows 使用其默认实例。", "英文 现代 无衬线 界面 清晰"),
            Font("jetbrainsmono", "JetBrains Mono", "JetBrains Mono", "Regular", "The JetBrains Mono Project Authors", "OFL_jetbrainsmono.txt",
                "jetbrainsmono/JetBrainsMono[wght].ttf", 187208L, "48715a42ec242c21e9f02692891e147d022299a52e48d5e413e1a942193ffeda",
                "为开发者设计的等宽字体，字符区分度高，适合时间码、计时器、帧率与日志数字。",
                "等宽拉丁字体，不含中文字形；中文由系统字体回退显示。", "英文 等宽 数字 计时 开发者"),
            Font("opensans", "Open Sans", "Open Sans", "Regular", "The Open Sans Project Authors", "OFL_opensans.txt",
                "opensans/OpenSans[wdth,wght].ttf", 532636L, "36643644f318a812aab2d2ed3bb98f8cf0872527f835fe9398d95fe6b9adb878",
                "OBS Yami 皮肤的默认首选字体，中性、清晰、耐看，适合英文界面与数字显示。",
                "拉丁字体，不含中文字形；中文由系统字体回退显示。", "英文 中性 界面 OBS 清晰"),
            Font("montserrat", "Montserrat（细体）", "Montserrat Thin", "Regular", "The Montserrat Project Authors", "OFL_montserrat.txt",
                "montserrat/Montserrat[wght].ttf", 744936L, "0f7b311b2f3279e4eef9b2f968bcdbab6e28f4daeb1f049f4f278a902bcd82f7",
                "几何无衬线字体，字形圆润舒展，适合标题、大字号数字与展示型界面。",
                "注意：该可变字体在 Windows 中注册的家族名为 Montserrat Thin，默认呈现细体，小字号下可能偏细；不含中文。", "英文 几何 标题 展示 细体"),
            Font("worksans", "Work Sans", "Work Sans", "Regular", "The Work Sans Project Authors", "OFL_worksans.txt",
                "worksans/WorkSans[wght].ttf", 361072L, "f50f61f2ba738e239442d40bf1069adb195c224b6a5a73a581fc2f3ed62a9f63",
                "针对中小字号优化的无衬线字体，比例均衡，适合直播软件的英文界面与读数。",
                "拉丁字体，不含中文字形；中文由系统字体回退显示。", "英文 均衡 小字号 界面"),
            Font("zcoolkuaile", "站酷快乐体", "ZCOOL KuaiLe", "Regular", "The ZCOOL KuaiLe Project Authors", "OFL_zcoolkuaile.txt",
                "zcoolkuaile/ZCOOLKuaiLe-Regular.ttf", 1514968L, "812a6fc1fe54b6d73a419245c32dfeba8aa33104d5be90d1cf6af082007cb71d",
                "圆润活泼的趣味展示字体，适合游戏、娱乐、派对风格的标题与场景名。",
                "装饰性中文字体：笔画粗圆、风格强烈，小字号正文可读性一般，不建议整界面长期使用。", "中文 趣味 圆润 标题 展示 游戏"),
            Font("longcang", "龙藏体", "Long Cang", "Regular", "The Long Cang Project Authors", "OFL_longcang.txt",
                "longcang/LongCang-Regular.ttf", 5162508L, "e5bf2c3f24ef2327c6f136d8f73e2f9dfdf44896fdbeb35a9515f44777bb91bc",
                "手写毛笔书法风，笔意连贯洒脱，适合国风、文化、书画类直播的标题点缀。",
                "手写书法体：连笔多、小字号辨识度较低，建议只用于标题或大字号，不建议作为正文界面字体。", "中文 书法 手写 毛笔 国风 标题"),
            Font("zcoolxiaowei", "站酷小薇体", "ZCOOL XiaoWei", "Regular", "The ZCOOL XiaoWei Project Authors", "OFL_zcoolxiaowei.txt",
                "zcoolxiaowei/ZCOOLXiaoWei-Regular.ttf", 6313808L, "a42b620140f493db42f741351dfbf343c0936d58588ee8004b8b2a218d997ff1",
                "宋体风格的标题字体，横细竖粗、优雅清秀，适合文艺、国风、知识类直播的界面点缀。",
                "标题型字体：笔画纤细，小字号界面可读性一般，建议搭配较大字号或仅用于标题。", "中文 宋体 优雅 标题 国风 文艺"),
            Font("mashanzheng", "马善政毛笔楷书", "Ma Shan Zheng", "Regular", "The Ma Shan Zheng Project Authors", "OFL_mashanzheng.txt",
                "mashanzheng/MaShanZheng-Regular.ttf", 5857936L, "6d2546bb189c732a8ca29af9e22457b152387d158aa459e4ac2ce1e51788b7fb",
                "毛笔楷书字体，端庄有力、墨韵浓厚，适合书法、传统文化、节庆类直播的标题。",
                "书法字体：笔画粗细对比明显，小字号可读性不如黑体，建议仅用于标题或大字号展示。", "中文 楷书 毛笔 书法 国风 标题")
        };

        private static SkinFile SFile(string role, string themeId, string name, string rel, long size, string sha)
        {
            SkinFile f = new SkinFile();
            f.Role = role;
            f.ThemeId = themeId;
            f.Name = name;
            f.FileName = rel.Substring(rel.LastIndexOf('/') + 1);
            f.Url = CatBase + EncodeRel(rel);
            f.MirrorUrl = CatMirror + EncodeRel(rel);
            f.Size = size;
            f.Sha256 = sha;
            return f;
        }

        public static readonly SkinItem[] Skins = new SkinItem[]
        {
            MakeCatppuccin()
        };

        private static SkinItem MakeCatppuccin()
        {
            SkinItem s = new SkinItem();
            s.Id = "catppuccin";
            s.Name = "Catppuccin for OBS";
            s.Author = "Catppuccin";
            s.LicenseId = "MIT";
            s.LicenseFile = "MIT_Catppuccin.txt";
            s.PreviewThemeId = "com.obsproject.Catppuccin.Mocha";
            s.Keywords = "皮肤 主题 配色 暗色 浅色 柔和 马卡龙 mocha frappe macchiato latte";
            s.Description = "柔和的低饱和配色，一套包含 4 种风味：Mocha（深色）、Frappé（深色）、Macchiato（深色）、Latte（浅色）。下载后基础主题与 4 个配色变体一起安装，可在“界面皮肤”中逐个切换。";
            s.Files.Add(SFile("base", "com.obsproject.Catppuccin", "Catppuccin（基础）", "themes/Catppuccin.obt", 8573L,
                "7c9e1ff973254146b629fc3c9ffc34b5b59c4907b7a203527ed1ca8b8a406f8c"));
            s.Files.Add(SFile("variant", "com.obsproject.Catppuccin.Mocha", "Mocha", "themes/Catppuccin_Mocha.ovt", 1292L,
                "837c187217627f3811bc44e9efd5f6a3e0654b23fcaa524b34702db1ddd7e401"));
            s.Files.Add(SFile("variant", "com.obsproject.Catppuccin.Frappe", "Frappé", "themes/Catppuccin_Frappe.ovt", 1295L,
                "cca046f7fcb45e1a084428421ae0dfd2361bf5cfcade54c0b7a803b08e6c8324"));
            s.Files.Add(SFile("variant", "com.obsproject.Catppuccin.Macchiato", "Macchiato", "themes/Catppuccin_Macchiato.ovt", 1300L,
                "3f5cc3961e3d7cef40674079255281238649022ac2ce4128f7fc1053ee251f4e"));
            s.Files.Add(SFile("variant", "com.obsproject.Catppuccin.Latte", "Latte（浅色）", "themes/Catppuccin_Latte.ovt", 8701L,
                "6f82b425bc394e28c683c77ee149a69d784c9fdd5e4e050385ac89da012d5f93"));
            return s;
        }

        /// <summary>按皮肤条目 id 或其中任一主题 id（如 com.obsproject.Catppuccin.Mocha）查找皮肤。</summary>
        public static SkinItem FindSkin(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Skins.Length; i++)
            {
                SkinItem s = Skins[i];
                if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) return s;
                for (int j = 0; j < s.Files.Count; j++)
                    if (string.Equals(s.Files[j].ThemeId, id, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        /// <summary>导出 catalog.json 用的可序列化结构。</summary>
        public static Dictionary<string, object> ToJsonObject()
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["schema"] = 1;
            root["generatedBy"] = "OBS Appearance Studio " + AppVersion;
            Dictionary<string, object> up = new Dictionary<string, object>();
            up["googleFonts"] = "https://github.com/google/fonts/tree/" + GoogleFontsCommit;
            up["catppuccinObs"] = "https://github.com/catppuccin/obs/tree/" + CatppuccinCommit;
            root["upstream"] = up;

            List<object> fonts = new List<object>();
            for (int i = 0; i < Fonts.Length; i++)
            {
                FontItem f = Fonts[i];
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["id"] = f.Id; d["name"] = f.Name; d["family"] = f.Family; d["author"] = f.Author;
                d["license"] = f.LicenseId; d["licenseFile"] = "licenses/" + f.LicenseFile;
                d["url"] = f.Url; d["mirrorUrl"] = f.MirrorUrl; d["fileName"] = f.FileName;
                d["size"] = f.Size; d["sha256"] = f.Sha256; d["description"] = f.Description;
                d["note"] = f.Note; d["keywords"] = f.Keywords;
                fonts.Add(d);
            }
            root["fonts"] = fonts.ToArray();

            List<object> skins = new List<object>();
            for (int i = 0; i < Skins.Length; i++)
            {
                SkinItem s = Skins[i];
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["id"] = s.Id; d["name"] = s.Name; d["author"] = s.Author;
                d["license"] = s.LicenseId; d["licenseFile"] = "licenses/" + s.LicenseFile;
                d["description"] = s.Description; d["keywords"] = s.Keywords;
                d["previewThemeId"] = s.PreviewThemeId;
                List<object> fs = new List<object>();
                for (int j = 0; j < s.Files.Count; j++)
                {
                    SkinFile f = s.Files[j];
                    Dictionary<string, object> e = new Dictionary<string, object>();
                    e["role"] = f.Role; e["themeId"] = f.ThemeId; e["name"] = f.Name;
                    e["url"] = f.Url; e["mirrorUrl"] = f.MirrorUrl; e["fileName"] = f.FileName;
                    e["size"] = f.Size; e["sha256"] = f.Sha256;
                    fs.Add(e);
                }
                d["files"] = fs.ToArray();
                skins.Add(d);
            }
            root["skins"] = skins.ToArray();
            return root;
        }

        // ---------- 预览配色 ----------

        private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

        private static SkinPalette P(string id, bool dark, Color win, Color panel, Color header, Color control,
            Color border, Color text, Color muted, Color accent, Color accentHover, Color preview, Color accentText)
        {
            SkinPalette p = new SkinPalette();
            p.ThemeId = id; p.Dark = dark; p.WindowBg = win; p.PanelBg = panel; p.HeaderBg = header;
            p.ControlBg = control; p.BorderCol = border; p.TextCol = text; p.MutedCol = muted;
            p.AccentCol = accent; p.AccentHoverCol = accentHover; p.PreviewBg = preview; p.AccentText = accentText;
            return p;
        }

        private static readonly Color White = Color.White;
        private static readonly Color Black = C(16, 16, 16);

        public static SkinPalette Classic
        {
            get
            {
                return P("com.obsproject.Yami.Classic", true, C(58, 57, 58), C(31, 30, 31), C(70, 69, 70), C(76, 76, 76),
                    C(31, 30, 31), White, C(150, 150, 150), C(25, 52, 76), C(33, 71, 109), C(76, 76, 76), White);
            }
        }

        public static SkinPalette PaletteFor(string themeId)
        {
            string id = themeId == null ? "" : themeId;
            switch (id)
            {
                case "com.obsproject.Yami.Original":
                    return P(id, true, C(29, 31, 38), C(39, 42, 51), C(50, 53, 64), C(60, 64, 77),
                        C(60, 64, 77), White, C(150, 150, 150), C(40, 76, 184), C(71, 107, 215), C(19, 20, 26), White);
                case "com.obsproject.Yami.Grey":
                    return P(id, true, C(33, 33, 33), C(47, 47, 47), C(57, 57, 57), C(67, 67, 67),
                        C(67, 67, 67), White, C(150, 150, 150), C(40, 76, 184), C(71, 107, 215), C(21, 21, 21), White);
                case "com.obsproject.Yami.Acri":
                    return P(id, true, C(16, 16, 16), C(24, 24, 25), C(40, 40, 42), C(22, 36, 88),
                        C(40, 40, 42), White, C(150, 150, 150), C(19, 26, 48), C(42, 58, 117), C(9, 9, 9), White);
                case "com.obsproject.Yami.Rachni":
                    return P(id, true, C(49, 54, 59), C(35, 38, 41), C(42, 46, 50), C(42, 46, 50),
                        C(59, 65, 71), White, C(150, 150, 150), C(145, 76, 103), C(0, 188, 212), C(34, 37, 40), White);
                case "com.obsproject.Yami.Light":
                    return P(id, false, C(211, 211, 211), C(229, 229, 229), C(236, 236, 236), C(245, 245, 245),
                        C(140, 140, 140), C(10, 10, 10), C(100, 100, 100), C(140, 181, 255), C(122, 164, 243), C(193, 193, 193), C(10, 10, 10));
                case "com.obsproject.Catppuccin.Mocha":
                    return P(id, true, C(24, 24, 37), C(30, 30, 46), C(49, 50, 68), C(49, 50, 68),
                        C(69, 71, 90), C(205, 214, 244), C(166, 173, 200), C(137, 180, 250), C(180, 190, 254), C(17, 17, 27), C(17, 17, 27));
                case "com.obsproject.Catppuccin.Frappe":
                    return P(id, true, C(41, 44, 60), C(48, 52, 70), C(65, 69, 89), C(65, 69, 89),
                        C(81, 87, 109), C(198, 208, 245), C(181, 191, 226), C(140, 170, 238), C(186, 187, 241), C(35, 38, 52), C(35, 38, 52));
                case "com.obsproject.Catppuccin.Macchiato":
                    return P(id, true, C(30, 32, 48), C(36, 39, 58), C(54, 58, 79), C(54, 58, 79),
                        C(73, 77, 100), C(202, 211, 245), C(184, 192, 224), C(138, 173, 244), C(183, 189, 248), C(24, 25, 38), C(24, 25, 38));
                case "com.obsproject.Catppuccin.Latte":
                    return P(id, false, C(230, 233, 239), C(239, 241, 245), C(204, 208, 218), C(204, 208, 218),
                        C(188, 192, 204), C(76, 79, 105), C(92, 95, 119), C(30, 102, 245), C(114, 135, 253), C(220, 224, 232), White);
                default:
                    return Classic;
            }
        }
    }
}
