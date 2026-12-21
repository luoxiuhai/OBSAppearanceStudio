using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// 仅用于开发期验证：加载本工具的程序集，逐页把主窗体渲染成 PNG，并输出关键控件几何。
// 默认用屏幕抓取（窗体置于前台）；带 --draw 参数时改用 DrawToBitmap。不修改任何 OBS 内容。
internal static class RenderTool
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    private static StringBuilder log = new StringBuilder();
    private const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [STAThread]
    private static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(outDir);
        try
        {
            SetProcessDPIAware();
            Assembly asm = Assembly.LoadFrom(args.Length > 1 ? args[1] : "check.dll");
            Type util = asm.GetType("ObsAppearanceStudio.Util");
            util.GetMethod("InitDpi").Invoke(null, null);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Type formType = asm.GetType("ObsAppearanceStudio.MainForm");
            Form form = (Form)Activator.CreateInstance(formType, true);
            NoteCount(formType, form, "_themes");
            NoteCount(formType, form, "_systemFamilies");

            bool drawSelf = Array.IndexOf(args, "--draw") >= 0;
            form.StartPosition = FormStartPosition.Manual;
            if (drawSelf) form.Location = new Point(-6000, -6000);
            else { form.StartPosition = FormStartPosition.CenterScreen; form.TopMost = true; }
            form.Show();
            if (!drawSelf)
            {
                Rectangle w0 = form.Bounds;
                ShowWindow(form.Handle, 5);
                BringWindowToTop(form.Handle);
                SetWindowPos(form.Handle, new IntPtr(-1), w0.Left, w0.Top, w0.Width, w0.Height, 0x0040);
                SetForegroundWindow(form.Handle);
            }
            for (int k = 0; k < 12; k++) { Application.DoEvents(); Thread.Sleep(25); }

            log.AppendLine("Scale=" + util.GetField("Scale").GetValue(null) + " UiFamily=" + util.GetField("UiFamily").GetValue(null));
            log.AppendLine("Form.Bounds=" + form.Bounds + "  ClientSize=" + form.ClientSize);
            log.AppendLine("Screen.WorkingArea=" + Screen.PrimaryScreen.WorkingArea);
            log.AppendLine("Show: drawSelf=" + drawSelf + " Visible=" + form.Visible + " fgIsForm=" + (GetForegroundWindow() == form.Handle));

            PropertyInfo page = formType.GetProperty("Page");
            int pages = 6;
            for (int i = 0; i < pages; i++)
            {
                page.SetValue(form, i, null);
                form.Refresh();
                for (int k = 0; k < 16; k++) { Application.DoEvents(); Thread.Sleep(30); }
                Rectangle wr = form.Bounds;
                using (Bitmap bmp = new Bitmap(wr.Width, wr.Height))
                {
                    if (drawSelf) form.DrawToBitmap(bmp, new Rectangle(0, 0, wr.Width, wr.Height));
                    else using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(wr.Location, Point.Empty, wr.Size, CopyPixelOperation.SourceCopy);
                    bmp.Save(Path.Combine(outDir, "page" + i + ".png"), ImageFormat.Png);
                }
                log.AppendLine("Captured page " + i + " Page=" + page.GetValue(form, null) + " fgIsForm=" + (GetForegroundWindow() == form.Handle));
            }

            // 记录关键控件几何（此时页已全部隐藏，但 Bounds 仍然有效）
            foreach (string tabName in new string[] { "_ovObs", "_ovIni", "_ovTheme", "_ovState", "_ovSel", "_ovSelNote", "_ovApply", "_ovPvCaption", "_pvOverview",
                "_fontApply", "_fontClear", "_fontList", "_pvFont", "_skinApply", "_skinReset", "_skinList", "_pvSkin",
                "_onlineFontBtn", "_onlineCancel", "_onlineSkinBtn", "_onlineFontList", "_onlineSkinList", "_onlineFontStatus",
                "_instRemove", "_instRescan", "_instRestore", "_instList", "_histList" })
            {
                FieldInfo ff = formType.GetField(tabName, Priv);
                if (ff == null) { log.AppendLine("field " + tabName + " missing"); continue; }
                Control cc = ff.GetValue(form) as Control;
                if (cc == null) { log.AppendLine("field " + tabName + " null"); continue; }
                log.AppendLine("CTRL " + tabName + " bounds=" + cc.Bounds + " visible=" + cc.Visible +
                    " parent=" + (cc.Parent == null ? "null" : cc.Parent.Bounds.ToString()));
            }
            form.Close();
            form.Dispose();
            File.WriteAllText(Path.Combine(outDir, "render.log"), log.ToString(), new UTF8Encoding(false));
            return 0;
        }
        catch (Exception ex)
        {
            log.AppendLine("ERROR: " + ex);
            try { File.WriteAllText(Path.Combine(outDir, "render.log"), log.ToString(), new UTF8Encoding(false)); } catch { }
            return 1;
        }
    }

    private static void NoteCount(Type t, object o, string name)
    {
        object v = t.GetField(name, Priv).GetValue(o);
        ICollection c = v as ICollection;
        log.AppendLine(name + ".Count=" + (c == null ? "?" : c.Count.ToString()));
    }
}
