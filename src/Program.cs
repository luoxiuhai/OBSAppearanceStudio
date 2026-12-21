using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal static partial class Program
    {
        private const string MutexName = "Local\\OBSAppearanceStudio.SingleInstance";
        private static Mutex _mutex;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            bool selftest = HasArg(args, "--selftest");
            bool exportCatalog = HasArg(args, "--export-catalog");

            try { SetProcessDPIAware(); }
            catch { }

            if (selftest) return RunSelfTest();
            if (exportCatalog) return RunExportCatalog();
#if OBSTUDIO_QA
            // 仅限 QA 构建（/define:OBSTUDIO_QA + tools\qa\OnlineTest.cs）：真实联网下载并安装/卸载/还原的集成测试。
            if (HasArg(args, "--online-test")) return RunOnlineTest(args);
#endif

            bool created;
            try
            {
                _mutex = new Mutex(true, MutexName, out created);
            }
            catch { created = true; }
            if (!created)
            {
                MessageBox.Show("OBS 外观工作台已经在运行了。\r\n请在任务栏切换到已打开的窗口。", "OBS 外观工作台",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            try
            {
                U.InitDpi();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { ReportCrash(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { ReportCrash(e.ExceptionObject as Exception); };
                Application.Run(new MainForm());
                return 0;
            }
            catch (Exception ex)
            {
                ReportCrash(ex);
                return 1;
            }
            finally
            {
                try { if (_mutex != null) { _mutex.ReleaseMutex(); _mutex.Dispose(); } } catch { }
            }
        }

        private static bool HasArg(string[] args, string name)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void ReportCrash(Exception ex)
        {
            if (ex == null) return;
            try { Util.Log("未处理异常：" + ex); } catch { }
            try
            {
                MessageBox.Show("程序遇到意外错误：\r\n\r\n" + ex.Message +
                    "\r\n\r\n如果问题与 OBS 配置有关，可在“已安装与还原”页一键还原。\r\n日志：" + Path.Combine(U.DataDir, "app.log"),
                    "OBS 外观工作台", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        private static int RunExportCatalog()
        {
            try
            {
                string p = Path.Combine(U.ExeDir, "catalog.json");
                Util.AtomicWrite(p, new UTF8Encoding(false).GetBytes(Util.ToJson(Catalog.ToJsonObject())));
                return 0;
            }
            catch (Exception ex)
            {
                try { Util.Log("导出清单失败：" + ex); } catch { }
                return 2;
            }
        }

        // =====================================================================
        //  自检：真实读写一次 user.ini，然后还原并校验 SHA256
        // =====================================================================

        private static int RunSelfTest()
        {
            string logPath = Environment.GetEnvironmentVariable("OBSTUDIO_SELFTEST_LOG");
            if (string.IsNullOrEmpty(logPath)) logPath = Path.Combine(Path.GetTempPath(), "OBSAppearanceStudio-selftest.log");
            StringBuilder log = new StringBuilder();
            int failures = 0;
            Action<string> line = delegate(string s) { log.AppendLine(s); };

            try
            {
                try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)); } catch { }
                U.InitDpi();
                line("=== OBS 外观工作台 自检 ===");
                line("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                line("DPI 缩放：" + U.Scale.ToString("0.###") + "    界面字体：" + U.UiFamily);
                line("");

                ObsInfo obs = ObsLocator.Locate();
                line("OBS 检测：" + (obs.Found ? "找到" : "未找到") + "  版本 " + obs.Version);
                line("  安装目录：" + obs.InstallDir);
                line("  配置目录：" + obs.ConfigDir);
                line("  user.ini：" + obs.UserIniPath);
                line("  用户主题目录：" + obs.ThemesUserDir);
                if (!obs.Found || !File.Exists(obs.UserIniPath))
                {
                    line("!! 无法自检：未找到 OBS 或 user.ini。请先启动一次 OBS。");
                    return Finish(log, logPath, 3, failures + 1);
                }

                string sha0 = Util.Sha256File(obs.UserIniPath);
                byte[] raw0 = File.ReadAllBytes(obs.UserIniPath);
                bool bom0 = raw0.Length >= 3 && raw0[0] == 0xEF && raw0[1] == 0xBB && raw0[2] == 0xBF;
                bool crlf0 = ContainsCr(raw0);
                UserIni ini0 = UserIni.Load(obs.UserIniPath);
                string theme0 = ini0.Theme;
                string fs0 = ini0.GetValue("Appearance", "FontScale");
                string dens0 = ini0.GetValue("Appearance", "Density");
                line("初始 user.ini：SHA256=" + sha0);
                line("  BOM=" + bom0 + "  CRLF=" + crlf0 + "  Theme=" + theme0 + "  FontScale=" + fs0 + "  Density=" + dens0);

                List<ThemeInfo> themes = ThemeScanner.Scan(obs);
                line("  主题扫描：" + themes.Count + " 个（内置 " + CountBuiltIn(themes) + "）");
                if (FindById(themes, Catalog.DefaultSkinId) == null)
                {
                    line("!! 未找到默认皮肤 " + Catalog.DefaultSkinId);
                    failures++;
                }

                string backupsDir = obs.BackupsDir;
                int bak0 = Directory.Exists(backupsDir) ? Directory.GetFiles(backupsDir, "*.bak").Length : 0;
                line("  备份文件数（前）：" + bak0);

                State state = State.Load();
                line("  状态文件：" + (state.HasOrigin ? "已有初始记录 " + state.OriginSha : "无初始记录") +
                     "，字体记录 " + state.Fonts.Count + "，主题记录 " + state.Themes.Count + "，历史 " + state.History.Count);
                line("");

                string font = "Microsoft YaHei UI";
                line("--- 1) 应用字体 “" + font + "” + 默认皮肤 ---");
                OpResult r1 = Ops.Apply(obs, state, Catalog.DefaultSkinId, font, font);
                line("  Ok=" + r1.Ok + "  Changed=" + r1.Changed);
                if (!r1.Ok)
                {
                    line("!! 应用失败：" + r1.Error);
                    failures++;
                }
                else
                {
                    line("  Theme=" + r1.Theme);
                    line("  备份=" + r1.BackupPath);
                    line("  SHA " + r1.ShaBefore + " -> " + r1.ShaAfter);
                }

                string sha1 = Util.Sha256File(obs.UserIniPath);
                UserIni ini1 = UserIni.Load(obs.UserIniPath);
                byte[] raw1 = File.ReadAllBytes(obs.UserIniPath);
                bool bom1 = raw1.Length >= 3 && raw1[0] == 0xEF && raw1[1] == 0xBB && raw1[2] == 0xBF;
                bool crlf1 = ContainsCr(raw1);
                line("  写入后：SHA256=" + sha1 + "  BOM=" + bom1 + "  CRLF=" + crlf1 + "  Theme=" + ini1.Theme);
                Check(log, ref failures, bom0 == bom1, "BOM 保持不变");
                Check(log, ref failures, crlf0 == crlf1, "换行风格保持不变");
                Check(log, ref failures, string.Equals(ini1.GetValue("Appearance", "FontScale"), fs0, StringComparison.Ordinal), "FontScale 未被改动");
                Check(log, ref failures, string.Equals(ini1.GetValue("Appearance", "Density"), dens0, StringComparison.Ordinal), "Density 未被改动");
                Check(log, ref failures, ini1.Theme != null && ini1.Theme.StartsWith(OvtWriter.IdPrefix, StringComparison.Ordinal), "Theme 指向本工具的字体变体");
                Check(log, ref failures, !string.Equals(sha1, sha0, StringComparison.OrdinalIgnoreCase), "user.ini 已变更");

                int diff = CountDiffLines(raw0, raw1);
                line("  与原始文件相比不同的行数：" + diff);
                Check(log, ref failures, diff == 1, "只有 1 行不同（Theme 行）");

                string ovtPath = OvtWriter.FontOvtPath(obs, font);
                line("  字体变体文件：" + ovtPath);
                Check(log, ref failures, File.Exists(ovtPath), "字体变体 .ovt 已生成");
                if (File.Exists(ovtPath))
                {
                    string txt = File.ReadAllText(ovtPath, Encoding.UTF8);
                    string fam, ext, disp; bool dark;
                    bool parsed = Ops.TryParseFontOvt(ovtPath, out fam, out ext, out dark, out disp);
                    line("    解析：Ok=" + parsed + " family=" + fam + " extends=" + ext + " name=" + disp);
                    Check(log, ref failures, parsed && ext == Catalog.DefaultSkinId, ".ovt 的 extends 为所选皮肤");
                    Check(log, ref failures, txt.IndexOf("font-family", StringComparison.Ordinal) >= 0, ".ovt 含 font-family 规则");
                    Check(log, ref failures, txt.IndexOf("Microsoft YaHei", StringComparison.Ordinal) >= 0, ".ovt 写入规范字体名");
                }

                int bak1 = Directory.GetFiles(backupsDir, "*.bak").Length;
                line("  备份文件数（后）：" + bak1);
                Check(log, ref failures, bak1 == bak0 + 1, "新增了 1 个备份文件");

                // 重复应用同一外观：应为“无需修改”
                line("");
                line("--- 2) 重复应用同一外观（应判定为无需修改） ---");
                OpResult r2 = Ops.Apply(obs, state, Catalog.DefaultSkinId, font, font);
                line("  Ok=" + r2.Ok + "  Changed=" + r2.Changed + "  Info=" + r2.Info);
                Check(log, ref failures, r2.Ok && !r2.Changed, "重复应用不重复写入");
                Check(log, ref failures, string.Equals(Util.Sha256File(obs.UserIniPath), sha1, StringComparison.OrdinalIgnoreCase), "重复应用后 user.ini 未变");

                line("");
                line("--- 3) 还原到初始状态 ---");
                OpResult r3 = Ops.RestoreOrigin(obs, state);
                line("  Ok=" + r3.Ok + "  Error=" + r3.Error);
                line("  Info=" + r3.Info);
                if (!r3.Ok) failures++;
                string sha2 = Util.Sha256File(obs.UserIniPath);
                line("  还原后 SHA256=" + sha2);
                Check(log, ref failures, string.Equals(sha2, sha0, StringComparison.OrdinalIgnoreCase), "user.ini 回到原始 SHA256");
                Check(log, ref failures, !File.Exists(ovtPath), "字体变体文件已清理");

                UserIni ini2 = UserIni.Load(obs.UserIniPath);
                Check(log, ref failures, string.Equals(ini2.Theme, theme0, StringComparison.Ordinal), "Theme 回到原始值");

                line("");
                line(failures == 0 ? "=== 自检通过：全部检查项成功 ===" : "=== 自检失败：失败项 " + failures + " ===");
                return Finish(log, logPath, failures == 0 ? 0 : 4, failures);
            }
            catch (Exception ex)
            {
                line("");
                line("!! 自检异常：" + ex);
                return Finish(log, logPath, 5, failures + 1);
            }
        }

        private static int Finish(StringBuilder log, string logPath, int code, int failures)
        {
            try { File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false)); } catch { }
            try { Util.Log("自检结束，退出码 " + code + "，失败项 " + failures); } catch { }
            try { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "selftest-fallback.log"), log.ToString(), new UTF8Encoding(false)); } catch { }
            return code;
        }

        private static void Check(StringBuilder log, ref int failures, bool ok, string what)
        {
            log.AppendLine("  [" + (ok ? "通过" : "失败") + "] " + what);
            if (!ok) failures++;
        }

        private static bool ContainsCr(byte[] raw)
        {
            for (int i = 0; i < raw.Length; i++) if (raw[i] == 0x0D) return true;
            return false;
        }

        private static string[] SplitLines(byte[] raw)
        {
            int off = (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF) ? 3 : 0;
            string text = Encoding.UTF8.GetString(raw, off, raw.Length - off);
            return text.Replace("\r\n", "\n").Split('\n');
        }

        private static int CountDiffLines(byte[] a, byte[] b)
        {
            string[] la = SplitLines(a);
            string[] lb = SplitLines(b);
            if (la.Length != lb.Length) return Math.Max(la.Length, lb.Length);
            int n = 0;
            for (int i = 0; i < la.Length; i++) if (!string.Equals(la[i], lb[i], StringComparison.Ordinal)) n++;
            return n;
        }

        private static int CountBuiltIn(List<ThemeInfo> list)
        {
            int n = 0;
            for (int i = 0; i < list.Count; i++) if (list[i].BuiltIn) n++;
            return n;
        }

        private static ThemeInfo FindById(List<ThemeInfo> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase)) return list[i];
            return null;
        }
    }
}
