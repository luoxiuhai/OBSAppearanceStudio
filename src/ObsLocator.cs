using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace ObsAppearanceStudio
{
    internal sealed class ObsInfo
    {
        public bool Found;
        public string ExePath = "";
        public string InstallDir = "";
        public string ThemesDir = "";
        public string ConfigDir = "";
        public string Version = "";
        public bool Running;
        public string Source = "";

        public string ThemesUserDir
        {
            get { return Path.Combine(ConfigDir, "themes"); }
        }

        public string BackupsDir
        {
            get { return Path.Combine(ConfigDir, "backups"); }
        }

        public string UserIniPath
        {
            get { return Path.Combine(ConfigDir, "user.ini"); }
        }
    }

    internal static class ObsLocator
    {
        public static ObsInfo Locate()
        {
            ObsInfo info = new ObsInfo();
            info.ConfigDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obs-studio");

            List<string> candidates = new List<string>();

            foreach (string exe in ScanRegistry())
                if (!string.IsNullOrEmpty(exe)) candidates.Add(exe);

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string[] drives = new string[] { "C:", "D:", "E:", "F:" };
            foreach (string drive in drives)
            {
                candidates.Add(Path.Combine(drive + "\\", "Program Files", "obs-studio", "bin", "64bit", "obs64.exe"));
                candidates.Add(Path.Combine(drive + "\\", "Program Files (x86)", "obs-studio", "bin", "64bit", "obs64.exe"));
                candidates.Add(Path.Combine(drive + "\\", "Program Files", "OBS Studio", "bin", "64bit", "obs64.exe"));
            }
            if (!string.IsNullOrEmpty(pf)) candidates.Add(Path.Combine(pf, "obs-studio", "bin", "64bit", "obs64.exe"));
            if (!string.IsNullOrEmpty(pf86)) candidates.Add(Path.Combine(pf86, "obs-studio", "bin", "64bit", "obs64.exe"));

            foreach (string c in candidates)
            {
                string exe = NormalizeExe(c);
                if (exe == null) continue;
                info.ExePath = exe;
                info.InstallDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(exe)));
                info.Source = info.Source == "" ? "自动检测" : info.Source;
                info.Found = true;
                break;
            }

            if (info.Found)
            {
                info.Version = ReadVersion(info.ExePath);
                string themes = Path.Combine(info.InstallDir, "data", "obs-studio", "themes");
                if (Directory.Exists(themes)) info.ThemesDir = themes;
            }

            info.Running = IsRunning();
            return info;
        }

        public static bool IsRunning()
        {
            try
            {
                return Process.GetProcessesByName("obs64").Length > 0 ||
                       Process.GetProcessesByName("obs32").Length > 0;
            }
            catch { return false; }
        }

        private static string ReadVersion(string exe)
        {
            try
            {
                FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exe);
                if (!string.IsNullOrEmpty(vi.ProductVersion)) return vi.ProductVersion.Trim();
                if (!string.IsNullOrEmpty(vi.FileVersion)) return vi.FileVersion.Trim();
            }
            catch { }
            return "";
        }

        private static string NormalizeExe(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string p = path.Trim().Trim('"');
            int comma = p.LastIndexOf(',');
            if (comma > 3 && comma > p.LastIndexOf('"')) p = p.Substring(0, comma).Trim();
            p = p.Trim('"').Trim();
            if (p.Length == 0) return null;
            try
            {
                if (File.Exists(p) && p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return p;
                if (Directory.Exists(p))
                {
                    string[] subs = new string[] { "bin\\64bit\\obs64.exe", "obs64.exe", "bin\\32bit\\obs64.exe" };
                    for (int i = 0; i < subs.Length; i++)
                    {
                        string t = Path.Combine(p, subs[i]);
                        if (File.Exists(t)) return t;
                    }
                }
            }
            catch { }
            return null;
        }

        private static List<string> ScanRegistry()
        {
            List<string> found = new List<string>();
            RegistryHive[] hives = new RegistryHive[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 };
            for (int h = 0; h < hives.Length; h++)
            {
                for (int v = 0; v < views.Length; v++)
                {
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hives[h], views[v]))
                        using (RegistryKey uninst = baseKey.OpenSubKey(
                            "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall"))
                        {
                            if (uninst == null) continue;
                            string[] names = uninst.GetSubKeyNames();
                            for (int i = 0; i < names.Length; i++)
                            {
                                string name = names[i];
                                if (name.IndexOf("obs", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    name.IndexOf("OBS", StringComparison.Ordinal) < 0)
                                {
                                    // 仍需检查显示名，继续
                                }
                                using (RegistryKey app = uninst.OpenSubKey(name))
                                {
                                    if (app == null) continue;
                                    string display = Convert.ToString(app.GetValue("DisplayName"));
                                    string publisher = Convert.ToString(app.GetValue("Publisher"));
                                    if (display == null) display = "";
                                    if (publisher == null) publisher = "";
                                    bool isObs = display.IndexOf("OBS Studio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 publisher.IndexOf("OBS Project", StringComparison.OrdinalIgnoreCase) >= 0;
                                    if (!isObs) continue;

                                    string icon = Convert.ToString(app.GetValue("DisplayIcon"));
                                    string loc = Convert.ToString(app.GetValue("InstallLocation"));
                                    if (!string.IsNullOrEmpty(icon)) found.Add(icon);
                                    if (!string.IsNullOrEmpty(loc)) found.Add(loc);
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            return found;
        }

        /// <summary>把用户手选的文件或目录规范化为 obs64.exe。</summary>
        public static string NormalizeUserPick(string path)
        {
            string exe = NormalizeExe(path);
            if (exe != null) return exe;
            return null;
        }
    }
}
