using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsAppearanceStudio
{
    internal sealed class InstalledFontRecord
    {
        public string Family = "";
        public string Style = "";
        public string RegistryValue = "";
        public string FilePath = "";
        public string InstalledAt = "";
        public string Source = "";
    }

    internal sealed class CreatedThemeRecord
    {
        public string FilePath = "";
        public string Id = "";
        public string Kind = "";      // "font-ovt" / "skin" / "skin-variant"
        public string Label = "";
        public string CreatedAt = "";
    }

    internal sealed class HistoryEntry
    {
        public string Time = "";
        public string BackupPath = "";
        public string ShaBefore = "";
        public string ShaAfter = "";
        public string ThemeBefore = "";
        public string ThemeAfter = "";
        public string Note = "";
    }

    internal sealed class State
    {
        public string OriginIniPath = "";
        public string OriginSha = "";
        public string OriginTheme = "";
        public string LastAppliedFont = "";
        public string LastAppliedSkin = "";
        public List<InstalledFontRecord> Fonts = new List<InstalledFontRecord>();
        public List<CreatedThemeRecord> Themes = new List<CreatedThemeRecord>();
        public List<HistoryEntry> History = new List<HistoryEntry>();

        private static string FilePath
        {
            get { return Path.Combine(Util.DataDir, "state.json"); }
        }

        public static State Load()
        {
            try
            {
                if (!File.Exists(State.FilePath)) return new State();   // 用 State.FilePath：QA 构建会重定向数据目录
                string json = File.ReadAllText(FilePath, Encoding.UTF8);
                Dictionary<string, object> d = Util.AsDict(Util.ParseJson(json));
                if (d == null) return new State();
                State s = new State();
                s.OriginIniPath = Util.S(d, "OriginIniPath", "");
                s.OriginSha = Util.S(d, "OriginSha", "");
                s.OriginTheme = Util.S(d, "OriginTheme", "");
                s.LastAppliedFont = Util.S(d, "LastAppliedFont", "");
                s.LastAppliedSkin = Util.S(d, "LastAppliedSkin", "");

                object o;
                if (d.TryGetValue("Fonts", out o))
                {
                    object[] arr = o as object[];
                    if (arr != null)
                    {
                        for (int i = 0; i < arr.Length; i++)
                        {
                            Dictionary<string, object> e = Util.AsDict(arr[i]);
                            if (e == null) continue;
                            InstalledFontRecord r = new InstalledFontRecord();
                            r.Family = Util.S(e, "Family", "");
                            r.Style = Util.S(e, "Style", "");
                            r.RegistryValue = Util.S(e, "RegistryValue", "");
                            r.FilePath = Util.S(e, "FilePath", "");
                            r.InstalledAt = Util.S(e, "InstalledAt", "");
                            r.Source = Util.S(e, "Source", "");
                            s.Fonts.Add(r);
                        }
                    }
                }
                if (d.TryGetValue("Themes", out o))
                {
                    object[] arr = o as object[];
                    if (arr != null)
                    {
                        for (int i = 0; i < arr.Length; i++)
                        {
                            Dictionary<string, object> e = Util.AsDict(arr[i]);
                            if (e == null) continue;
                            CreatedThemeRecord r = new CreatedThemeRecord();
                            r.FilePath = Util.S(e, "FilePath", "");
                            r.Id = Util.S(e, "Id", "");
                            r.Kind = Util.S(e, "Kind", "");
                            r.Label = Util.S(e, "Label", "");
                            r.CreatedAt = Util.S(e, "CreatedAt", "");
                            s.Themes.Add(r);
                        }
                    }
                }
                if (d.TryGetValue("History", out o))
                {
                    object[] arr = o as object[];
                    if (arr != null)
                    {
                        for (int i = 0; i < arr.Length; i++)
                        {
                            Dictionary<string, object> e = Util.AsDict(arr[i]);
                            if (e == null) continue;
                            HistoryEntry r = new HistoryEntry();
                            r.Time = Util.S(e, "Time", "");
                            r.BackupPath = Util.S(e, "BackupPath", "");
                            r.ShaBefore = Util.S(e, "ShaBefore", "");
                            r.ShaAfter = Util.S(e, "ShaAfter", "");
                            r.ThemeBefore = Util.S(e, "ThemeBefore", "");
                            r.ThemeAfter = Util.S(e, "ThemeAfter", "");
                            r.Note = Util.S(e, "Note", "");
                            s.History.Add(r);
                        }
                    }
                }
                return s;
            }
            catch (Exception ex)
            {
                Util.Log("读取状态失败：" + ex.Message);
                return new State();
            }
        }

        public void Save()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["OriginIniPath"] = OriginIniPath;
            d["OriginSha"] = OriginSha;
            d["OriginTheme"] = OriginTheme;
            d["LastAppliedFont"] = LastAppliedFont;
            d["LastAppliedSkin"] = LastAppliedSkin;

            List<object> fonts = new List<object>();
            for (int i = 0; i < Fonts.Count; i++)
            {
                Dictionary<string, object> e = new Dictionary<string, object>();
                e["Family"] = Fonts[i].Family;
                e["Style"] = Fonts[i].Style;
                e["RegistryValue"] = Fonts[i].RegistryValue;
                e["FilePath"] = Fonts[i].FilePath;
                e["InstalledAt"] = Fonts[i].InstalledAt;
                e["Source"] = Fonts[i].Source;
                fonts.Add(e);
            }
            d["Fonts"] = fonts.ToArray();

            List<object> themes = new List<object>();
            for (int i = 0; i < Themes.Count; i++)
            {
                Dictionary<string, object> e = new Dictionary<string, object>();
                e["FilePath"] = Themes[i].FilePath;
                e["Id"] = Themes[i].Id;
                e["Kind"] = Themes[i].Kind;
                e["Label"] = Themes[i].Label;
                e["CreatedAt"] = Themes[i].CreatedAt;
                themes.Add(e);
            }
            d["Themes"] = themes.ToArray();

            List<object> hist = new List<object>();
            for (int i = 0; i < History.Count; i++)
            {
                Dictionary<string, object> e = new Dictionary<string, object>();
                e["Time"] = History[i].Time;
                e["BackupPath"] = History[i].BackupPath;
                e["ShaBefore"] = History[i].ShaBefore;
                e["ShaAfter"] = History[i].ShaAfter;
                e["ThemeBefore"] = History[i].ThemeBefore;
                e["ThemeAfter"] = History[i].ThemeAfter;
                e["Note"] = History[i].Note;
                hist.Add(e);
            }
            d["History"] = hist.ToArray();

            Util.AtomicWrite(FilePath, new UTF8Encoding(true).GetBytes(Util.ToJson(d)));
        }

        public bool HasOrigin
        {
            get { return !string.IsNullOrEmpty(OriginIniPath) && File.Exists(OriginIniPath); }
        }

        public CreatedThemeRecord FindTheme(string path)
        {
            for (int i = 0; i < Themes.Count; i++)
                if (string.Equals(Themes[i].FilePath, path, StringComparison.OrdinalIgnoreCase)) return Themes[i];
            return null;
        }

        public InstalledFontRecord FindFont(string registryValue)
        {
            for (int i = 0; i < Fonts.Count; i++)
                if (string.Equals(Fonts[i].RegistryValue, registryValue, StringComparison.OrdinalIgnoreCase)) return Fonts[i];
            return null;
        }
    }
}
