using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace ObsAppearanceStudio
{
    internal sealed partial class MainForm
    {
        // =====================================================================
        //  关于页
        // =====================================================================

        private void BuildAbout()
        {
            Panel p = MakePanel();
            _pages.Add(p);

            Label cap = MakeLabel("关于", 14.5f, Pal.Text, true);
            cap.Bounds = new Rectangle(U.Px(24), U.Px(14), U.Px(300), U.Px(32));
            p.Controls.Add(cap);
            Label sub = MakeLabel("OBS 外观工作台 —— 给 OBS Studio 换界面字体与皮肤的 Windows 小工具。", 9.25f, Pal.TextMuted, false);
            sub.Bounds = new Rectangle(U.Px(24), U.Px(47), U.Px(900), U.Px(22));
            p.Controls.Add(sub);

            Panel card = MakeCard(p, U.Px(24), U.Px(80), U.Px(1016), U.Px(510), "版本 " + Catalog.AppVersion + "  ·  运行环境与许可说明");

            _aboutBox = new TextBox();
            _aboutBox.Multiline = true;
            _aboutBox.ReadOnly = true;
            _aboutBox.ScrollBars = ScrollBars.Vertical;
            _aboutBox.BorderStyle = BorderStyle.None;
            _aboutBox.BackColor = Pal.Panel;
            _aboutBox.ForeColor = Pal.TextMuted;
            _aboutBox.Font = U.GetFont(9.25);
            _aboutBox.WordWrap = true;
            _aboutBox.Bounds = new Rectangle(U.Px(18), U.Px(40), U.Px(980), U.Px(456));
            _aboutBox.Text = AboutText();
            card.Controls.Add(_aboutBox);

            CButton bLic = MakeButton("打开许可目录", U.Px(24), U.Px(602), U.Px(140), U.Px(32), CButtonKind.Normal,
                delegate { OpenShell(Path.Combine(U.ExeDir, "licenses")); });
            p.Controls.Add(bLic);
            CButton bData = MakeButton("打开数据目录", U.Px(174), U.Px(602), U.Px(140), U.Px(32), CButtonKind.Normal,
                delegate { OpenShell(U.DataDir); });
            p.Controls.Add(bData);
            CButton bLog = MakeButton("查看运行日志", U.Px(324), U.Px(602), U.Px(140), U.Px(32), CButtonKind.Normal,
                delegate
                {
                    string lg = Path.Combine(U.DataDir, "app.log");
                    if (File.Exists(lg)) OpenShell(lg); else ShowInfo("暂无运行日志。");
                });
            p.Controls.Add(bLog);
            CButton bCat = MakeButton("导出资源清单", U.Px(474), U.Px(602), U.Px(140), U.Px(32), CButtonKind.Normal,
                delegate { ExportCatalog(); });
            p.Controls.Add(bCat);
        }

        private string AboutText()
        {
            string nl = "\r\n";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("OBS 外观工作台（OBS Appearance Studio） " + Catalog.AppVersion + nl);
            sb.Append("为 OBS Studio 更换界面字体与皮肤的小工具，界面风格参照 OBS 经典（Yami Classic）主题。" + nl);
            sb.Append(nl);
            sb.Append("【它做了什么】" + nl);
            sb.Append("· 只修改 OBS 用户配置 %APPDATA%\\obs-studio\\user.ini 中 [Appearance] 的 Theme 一项；" + nl);
            sb.Append("  FontScale（字体缩放）与 Density（界面密度）保持你原来的设置，不做改动。" + nl);
            sb.Append("· 换字体时，会在 OBS 用户主题目录生成一个“字体变体”主题文件（.ovt），它继承你选择的皮肤，" + nl);
            sb.Append("  只覆写 font-family，因此配色与控件风格仍由皮肤决定。" + nl);
            sb.Append("· 换皮肤时，只切换 Theme 指向的主题 id；在线皮肤的文件写入用户主题目录，不覆盖 OBS 自带主题。" + nl);
            sb.Append("· 在线字体会安装到“当前用户”字体目录（%LOCALAPPDATA%\\Microsoft\\Windows\\Fonts）并登记到 HKCU，" + nl);
            sb.Append("  不需要管理员权限，也不会影响其他 Windows 账户。" + nl);
            sb.Append(nl);
            sb.Append("【安全与还原】" + nl);
            sb.Append("· 每次写入前都会先备份 user.ini，备份文件写入磁盘后重新读取校验，通过后才继续。" + nl);
            sb.Append("· 写入采用临时文件 + 原子替换，并核对写入前后的 SHA256；任何一步失败都会回滚到修改前的内容。" + nl);
            sb.Append("· 首次应用时会记录“初始状态”（文件路径、SHA256、当时的主题），之后可一键还原到该状态并校验 SHA256。" + nl);
            sb.Append("· 卸载在线字体 / 皮肤前，会先把 Theme 切回安全值，避免 OBS 启动时找不到主题文件。" + nl);
            sb.Append("· 从不修改 OBS 安装目录（" + (string.IsNullOrEmpty(ObsInstallDirText()) ? "例如 D:\\Program Files\\obs-studio" : ObsInstallDirText()) + "）。" + nl);
            sb.Append(nl);
            sb.Append("【在线资源许可】" + nl);
            sb.Append("· 字体：9 款 SIL Open Font License 1.1 字体（Inter、JetBrains Mono、Open Sans、Montserrat、Work Sans、" + nl);
            sb.Append("  ZCOOL KuaiLe、ZCOOL XiaoWei、Long Cang、Ma Shan Zheng），允许免费使用与再分发，许可全文见 licenses\\OFL_*.txt。" + nl);
            sb.Append("· 皮肤：Catppuccin for OBS（MIT License，作者 Catppuccin），含 Mocha / Macchiato / Frappé / Latte 四种风味，" + nl);
            sb.Append("  许可全文见 licenses\\MIT_Catppuccin.txt。" + nl);
            sb.Append("· 所有下载都会校验内置的 SHA256，校验不通过不会安装；下载源为 jsDelivr CDN，失败时自动切换镜像并支持断点续传。" + nl);
            sb.Append(nl);
            sb.Append("【已知限制】" + nl);
            sb.Append("· 外观改动在重启 OBS 后生效；OBS 运行时本工具不会替你关闭它。" + nl);
            sb.Append("· 字体变体依赖“继承式”主题（Yami 系与 Catppuccin 等）；若某个自定义主题没有 font-family 规则，字体可能不生效。" + nl);
            sb.Append("· Inter / JetBrains Mono / Open Sans / Montserrat / Work Sans 不含中文字形，中文会回退到系统中文字体。" + nl);
            sb.Append("· 可变字体（文件名带 [wght] 等）安装后使用其默认字重实例，无法在 OBS 里单独调字重。" + nl);
            sb.Append("· Montserrat 的字体族名是“Montserrat Thin”，列表中已按真实族名显示。" + nl);
            sb.Append("· 只支持 Windows 10 / 11 与 .NET Framework 4.x；不支持通过本工具修改 OBS 插件或界面布局。" + nl);
            sb.Append(nl);
            sb.Append("【免责】本工具仅修改用户级外观配置，不涉及 OBS 程序文件。若你在应用后手动编辑过 user.ini，" + nl);
            sb.Append("还原会以初始备份为准覆盖外观段落，请先自行确认。OBS Studio 为 OBS Project 的商标，本工具与其无隶属关系。" + nl);
            sb.Append(nl);
            sb.Append("运行环境：" + Environment.OSVersion.VersionString + "    ·    .NET Framework " + Environment.Version + nl);
            sb.Append("程序目录：" + U.ExeDir + nl);
            sb.Append("数据目录：" + U.DataDir + nl);
            return sb.ToString();
        }

        private string ObsInstallDirText()
        {
            try
            {
                if (_obs != null && _obs.Found && !string.IsNullOrEmpty(_obs.InstallDir)) return _obs.InstallDir;
            }
            catch { }
            return "";
        }

        private void ExportCatalog()
        {
            try
            {
                string p = Path.Combine(U.ExeDir, "catalog.json");
                string json = Catalog.ToJsonObject().ToString();
                Util.AtomicWrite(p, new System.Text.UTF8Encoding(false).GetBytes(json));
                ShowInfo("资源清单已导出：\r\n" + p + "\r\n\r\n其中包含字体与皮肤的下载地址、大小、SHA256 与许可信息，可用于校验资源来源。");
            }
            catch (Exception ex) { ShowError("导出失败：" + ex.Message); }
        }
    }
}
