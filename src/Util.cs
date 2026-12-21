using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal static class Util
    {
        public static float Scale = 1f;
        public static string UiFamily = "Segoe UI";
        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();
        private static readonly object LogLock = new object();

        public static string ExeDir
        {
            get { return Path.GetDirectoryName(Application.ExecutablePath); }
        }

        public static string DataDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OBSAppearanceStudio");
                if (Util.DataDirOverride != null) d = Util.DataDirOverride;
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        /// <summary>
        /// 仅限 QA 构建使用：把本工具自己的数据目录（state.json / app.log / downloads）重定向到临时目录，
        /// 避免自动化测试污染真实记录与回调备份路径。正式构建中永远不会被赋值（恒为 null）。
        /// </summary>
        public static string DataDirOverride;

        public static void InitDpi()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Scale = g.DpiX / 96f;
            }
            catch { Scale = 1f; }
            if (Scale < 1f) Scale = 1f;

            // 窗口按 1220×780 DIP 设计（含边框约 1240×830）。若按系统缩放算出来的尺寸比屏幕
            // 工作区还大（例如 1366×768 屏 + 150%），则按工作区反算一个上限，保证窗口完整可见。
            try
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                double maxByH = (wa.Height - 48) / 830.0;
                double maxByW = (wa.Width - 48) / 1240.0;
                double max = Math.Min(maxByH, maxByW);
                if (max < Scale) Scale = (float)Math.Max(0.85, max);
            }
            catch { }

            UiFamily = PickUiFamily();
        }

        private static string PickUiFamily()
        {
            string[] prefer = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Tahoma" };
            try
            {
                using (InstalledFontCollection col = new InstalledFontCollection())
                {
                    for (int i = 0; i < prefer.Length; i++)
                    {
                        for (int j = 0; j < col.Families.Length; j++)
                        {
                            if (string.Equals(col.Families[j].Name, prefer[i], StringComparison.OrdinalIgnoreCase))
                                return col.Families[j].Name;
                        }
                    }
                }
            }
            catch { }
            return "Segoe UI";
        }

        public static int Px(double dip) { return (int)Math.Round(dip * Scale); }

        public static float Pf(double dip) { return (float)(dip * Scale); }

        public static Font GetFont(double pt, FontStyle style)
        {
            string key = pt.ToString("0.##") + "|" + ((int)style).ToString();
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            f = new Font(UiFamily, (float)pt, style, GraphicsUnit.Point);
            FontCache[key] = f;
            return f;
        }

        public static Font GetFont(double pt) { return GetFont(pt, FontStyle.Regular); }

        public static Font GetFontFamily(string family, double pt, FontStyle style)
        {
            string key = "F:" + family + "|" + pt.ToString("0.##") + "|" + ((int)style).ToString();
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            try
            {
                f = new Font(family, (float)pt, style, GraphicsUnit.Point);
            }
            catch
            {
                f = GetFont(pt, style);
            }
            FontCache[key] = f;
            return f;
        }

        public static void Log(string msg)
        {
            try
            {
                lock (LogLock)
                {
                    File.AppendAllText(Path.Combine(DataDir, "app.log"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine,
                        new UTF8Encoding(true));
                }
            }
            catch { }
        }

        public static string Sha256File(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] h = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                    return sb.ToString();
                }
            }
        }

        public static void AtomicWrite(string path, byte[] data)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, data);
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        try { File.Replace(tmp, path, null); }
                        catch (PlatformNotSupportedException) { File.Delete(path); File.Move(tmp, path); }
                    }
                    else File.Move(tmp, path);
                    return;
                }
                catch (IOException)
                {
                    System.Threading.Thread.Sleep(120);
                }
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static object ParseJson(string s)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 8 * 1024 * 1024;
            return ser.DeserializeObject(s);
        }

        public static string ToJson(object o)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 8 * 1024 * 1024;
            return ser.Serialize(o);
        }

        public static Dictionary<string, object> AsDict(object o)
        {
            return o as Dictionary<string, object>;
        }

        public static string S(Dictionary<string, object> d, string key, string def)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return Convert.ToString(v);
            return def;
        }

        public static int I(Dictionary<string, object> d, string key, int def)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null)
            {
                int r;
                if (int.TryParse(Convert.ToString(v), out r)) return r;
            }
            return def;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
        }

        public static void UI(Control c, MethodInvoker m)
        {
            if (c == null || c.IsDisposed) return;
            try
            {
                if (c.InvokeRequired) c.BeginInvoke(m);
                else m();
            }
            catch { }
        }

        public static bool IsWin10OrLater()
        {
            try { return Environment.OSVersion.Version.Major >= 10; }
            catch { return true; }
        }
    }

    /// <summary>短别名，供界面与业务代码使用（与 Util 为同一套静态状态）。</summary>
    internal static class U
    {
        public static float Scale { get { return Util.Scale; } set { Util.Scale = value; } }
        public static string UiFamily { get { return Util.UiFamily; } set { Util.UiFamily = value; } }
        public static string ExeDir { get { return Util.ExeDir; } }
        public static string DataDir { get { return Util.DataDir; } }
        public static void InitDpi() { Util.InitDpi(); }
        public static int Px(double d) { return Util.Px(d); }
        public static float Pf(double d) { return Util.Pf(d); }
        public static Font GetFont(double pt, FontStyle s) { return Util.GetFont(pt, s); }
        public static Font GetFont(double pt) { return Util.GetFont(pt); }
        public static Font GetFontFamily(string f, double pt, FontStyle s) { return Util.GetFontFamily(f, pt, s); }
        public static void Log(string m) { Util.Log(m); }
        public static void UI(Control c, MethodInvoker m) { Util.UI(c, m); }
        public static string FormatSize(long b) { return Util.FormatSize(b); }
        public static string Sha256File(string p) { return Util.Sha256File(p); }
        public static void AtomicWrite(string p, byte[] d) { Util.AtomicWrite(p, d); }
        public static object ParseJson(string s) { return Util.ParseJson(s); }
        public static string ToJson(object o) { return Util.ToJson(o); }
        public static bool IsWin10OrLater() { return Util.IsWin10OrLater(); }
    }
}
