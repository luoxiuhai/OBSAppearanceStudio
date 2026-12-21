using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsAppearanceStudio
{
    /// <summary>生成字体变体 .ovt 文件（extends 到指定皮肤）。</summary>
    internal static class OvtWriter
    {
        public const string IdPrefix = "local.obsstudio.font.";
        public const string FilePrefix = "OBSAppearanceStudio_Font_";

        public static string BuildFontOvt(string family, string parentId, bool parentDark, string displayName)
        {
            string slug = FontCatalog.Slug(family);
            StringBuilder sb = new StringBuilder();
            sb.Append("@OBSThemeMeta {\n");
            sb.Append("    name: '界面字体 - ").Append(Escape(displayName)).Append("';\n");
            sb.Append("    id: '").Append(IdPrefix).Append(slug.ToLowerInvariant()).Append("';\n");
            sb.Append("    extends: '").Append(Escape(parentId)).Append("';\n");
            sb.Append("    author: 'OBS Appearance Studio';\n");
            sb.Append("    dark: '").Append(parentDark ? "true" : "false").Append("';\n");
            sb.Append("}\n\n");
            sb.Append("/* 由 OBS Appearance Studio 生成：只覆写界面字体，不影响配色与布局。 */\n");
            sb.Append("QWidget {\n");
            sb.Append("    font-family: '").Append(Escape(family)).Append("', 'Segoe UI', sans-serif;\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("'", "\\'");
        }

        public static string FontOvtPath(ObsInfo obs, string family)
        {
            string dir = obs.ThemesUserDir;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, FilePrefix + FontCatalog.Slug(family) + ".ovt");
        }

        /// <summary>写入字体变体文件，返回文件路径。</summary>
        public static string WriteFontOvt(ObsInfo obs, string family, string parentId, bool parentDark,
            string displayName, out string id)
        {
            string path = FontOvtPath(obs, family);
            string text = BuildFontOvt(family, parentId, parentDark, displayName);
            Util.AtomicWrite(path, new UTF8Encoding(false).GetBytes(text));
            id = IdPrefix + FontCatalog.Slug(family).ToLowerInvariant();
            return path;
        }
    }
}
