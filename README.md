# OBS 外观工作台（OBS Appearance Studio）1.0.0

给 **OBS Studio for Windows** 替换界面字体和界面皮肤的桌面小工具。界面采用 OBS 经典（Yami Classic）暗色调，与 OBS 本身风格一致；默认提供系统已装字体、OBS 自带皮肤与 OBS 原始默认字体，需要时可在软件内下载经过校验的开源字体与开源皮肤，一键应用到 OBS，并可随时单独卸载或整体还原。

> 免安装：单个 `OBSAppearanceStudio.exe`（约 160 KB），只依赖 Windows 10/11 自带的 .NET Framework 4.x，无需管理员权限。建议把同一目录下的 `catalog.json` 与 `licenses\` 文件夹和 exe 放在一起（见下文“交付清单”）。

---

## 1. 交付清单

| 路径 | 说明 |
| --- | --- |
| [`release/OBSAppearanceStudio.exe`](release/OBSAppearanceStudio.exe) | 主程序（发布版，WinForms，AnyCPU，约 160 KB，SHA256 见下）。直接下载即可使用；亦可从 [**GitHub Releases**](https://github.com/luoxiuhai/OBSAppearanceStudio/releases) 获取带发布说明的正式版 |
| [`catalog.json`](catalog.json) | 资源清单：9 款字体 + 1 套皮肤的下载地址、镜像、字节数、SHA256、许可证与上游 commit，用于审计/核对 |
| [`licenses/`](licenses) | 10 份许可全文：`OFL_*.txt` × 9（SIL OFL 1.1）与 `MIT_Catppuccin.txt`（MIT） |
| [`src/`](src) | 完整 C# 源码（24 个 `.cs`，C# 5 / .NET Framework 4.x，无 NuGet 依赖） |
| [`tools/qa/OnlineTest.cs`](tools/qa/OnlineTest.cs) | 在线功能集成测试（仅测试构建编入，见第 7 节） |
| [`tools/render/RenderTool.cs`](tools/render/RenderTool.cs) / [`tools/probe/`](tools/probe) | 开发期离屏渲染截图工具与主题变量探针 |

`release/OBSAppearanceStudio.exe` 的 SHA256：

```
DFE5EA67708CE4C3F84207040EFC77E5F251891740EAD9ABF519A784A99C04AE
```

程序运行时会从**自身所在目录**读取 `licenses\`（“关于”页的“打开许可目录”）；`catalog.json` 是导出件，可用“关于 → 导出资源清单”在 exe 旁重新生成；在线的资源清单本身编译内嵌在 exe 里，不依赖外部文件。

### 1.1 首次运行遇到 Windows 蓝色提示怎么办（SmartScreen）

本工具是未签名的本地编译程序，Windows 的 SmartScreen 对“未知发布者”首次运行时可能弹出蓝色全屏提示 **“Windows 已保护你的电脑”**。这是**正常的**，不是病毒或损坏：

1. 在蓝色提示页点击 **“更多信息”**（More info）；
2. 再点击 **“仍要运行”**（Run anyway）；
3. 程序随即正常启动。

> 说明：
> - 程序**不需要管理员权限**，也**不需要“以管理员身份运行”**——它只读写当前用户的目录与注册表。请始终以普通方式双击运行，不要勾选“以管理员身份运行”。
> - 若点击“仍要运行”后**几秒钟内没有出窗口**，请看一眼任务栏：本工具是**单实例**程序，如果上一次的进程还残留着，第二次双击只会弹出“已经在运行了”的提示。到任务管理器结束残留的 `OBSAppearanceStudio.exe` 进程再启动即可。
> - 放行过一次之后，SmartScreen 一般不会再拦截第二次。

### 1.2 常见问题：为什么同一个 exe，有的副本双击就要管理员/弹蓝框？

**现象**：从 GitHub 下载的副本双击即用、没有蓝框、不用管理员；但本地已有的旧副本却弹出“需要管理员权限”或 SmartScreen 蓝框。两份文件哈希完全一样。

**原因**：问题不在 exe 文件本身，而在 **Windows 对某个文件路径的“历史记忆”**（程序兼容性助手 PCA 的记录）。若某个副本曾被以管理员身份运行，或曾被 SmartScreen 拦截过，Windows 会把这条记录写进注册表（`HKCU\...\AppCompatFlags\Compatibility Assistant\Store`），之后该路径的副本就一直带着这个“坏名声”——强制弹 UAC 或蓝框，即使程序自身是 `asInvoker`（不请求管理员）。

**怎么解决**：
1. 删掉那个“要管理员”的旧副本，改用本仓库 `release/` 或重新从 GitHub 下载的副本（新路径没有历史记录，即双击即用）。
2. 如希望旧路径也干净，可删除该路径在 `HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Compatibility Assistant\Store` 下的对应记录后再使用。
3. 验证是否同类问题：对比文件哈希（见上），若一致但表现不同，基本就是“历史记录”作怪，而不是文件损坏。

> 本工具内嵌清单为 `requestedExecutionLevel=asInvoker`，**不需要也不应**以管理员身份运行。若某份副本强制要求管理员，请按上面方法更换干净副本，而不是提升权限。

---

## 2. 运行环境

- **系统**：Windows 10 / Windows 11（x64）。开发与实测环境：Windows 11 22631（150% DPI）。
- **运行时**：.NET Framework 4.x（Windows 自带 `csc.exe` + `System.Windows.Forms` / `System.Drawing`，无需另外安装）。
- **OBS**：OBS Studio 33.0.3（实测版本，安装于 `D:\Program Files\obs-studio`）。OBS 需至少启动过一次并生成 `%APPDATA%\obs-studio\user.ini`。本工具不读写 OBS 安装目录。
- **权限**：普通用户即可。在线字体装到**当前用户**字体目录并只写 `HKCU` 注册表。

**启动**：双击 `OBSAppearanceStudio.exe`。单实例运行；按 `F5` 或菜单“重新检测 OBS”可重新扫描字体/皮肤与 OBS 状态。

---

## 3. 功能与使用步骤

主窗口 1220×780（按 DPI 缩放，标题栏含边框约 1240×830），左侧 6 个导航页：**概览 / 界面字体 / 界面皮肤 / 在线资源 / 已安装与还原 / 关于**。

### 3.1 概览：实时预览 + 一键应用

- 顶部信息条显示 OBS 检测结果（版本、安装目录、`user.ini` 是否存在、OBS 是否正在运行等）。
- 中间是所选字体 + 所选皮肤的**实时预览**（用与真实主题一致的配色和界面布局绘制直播软件示例），切换选择立即更新。
- “应用到 OBS”直接应用当前预览中的组合；“还原到初始状态”回到首次使用前。

### 3.2 界面字体：系统自带字体 + OBS 原始默认

- 列出系统已装字体（本机实测 140 个族），按语言/名称搜索（如“中文”“等宽”“YaHei”），推荐字体置顶并附说明。
- 始终可选的 **OBS 默认字体**（跟随皮肤自身字体）；另有“恢复皮肤默认字体”按钮。
- 选中字体后右侧/下方显示该字体的用途、字形说明与预览，点击“应用到 OBS”。
- **实现方式**：换字体不会改皮肤。本工具在 `%APPDATA%\obs-studio\themes\` 生成一个“字体变体”主题 `OBSAppearanceStudio_Font_<Slug>.ovt`，`extends` 指向当前皮肤，只覆写 `QWidget { font-family: '<字体>', 'Segoe UI', sans-serif; }`，然后把 `user.ini` 的 `[Appearance] Theme` 指向该变体 id（`local.obsstudio.font.<slug>`）。这样配色/控件仍完全由皮肤决定，两者可以任意叠加。

### 3.3 界面皮肤：OBS 内置主题 + 已安装的在线皮肤

- 内置皮肤来自 OBS 自带主题目录（`…\data\obs-studio\themes`），本机识别到 7 个可作为皮肤的 Yami 系变体，其中 **Classic 为 OBS 默认**（本工具默认选中）；System 等不适用条目被过滤。
- 只允许应用 OBS 内置的可见 Yami 系变体，或由本工具安装的在线皮肤（基础主题/风味变体）；其他未知主题不会被当作皮肤列出或应用。
- “恢复 OBS Classic”一键回到默认皮肤。

### 3.4 在线资源：软件内下载开源字体与皮肤

- 左列：开源字体（SIL OFL 1.1）9 款 + 开源皮肤（MIT）1 套；右列显示作者、许可、说明、注意事项和文件大小；底部进度条与状态文字实时显示下载进度，可点“取消下载”。
- 选中字体/皮肤 → “下载并安装字体 / 皮肤”。皮肤会一次下载并安装全部 5 个文件（基础主题 + 4 个风味）。已安装的条目会标记“已安装”。
- 下载源为 jsDelivr CDN（`cdn.jsdelivr.net`），失败自动回退 `fastly.jsdelivr.net` 镜像；支持 Range 断点续传、4 轮重试；下载完成后按内嵌清单的**字节数 + SHA256** 双重校验，全部通过才安装。
- 在线字体安装：校验 → 复制到 `%LOCALAPPDATA%\Microsoft\Windows\Fonts\` → 在 `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts` 登记 → 通知系统字体变更；随后即可在“界面字体”中像系统字体一样选用。
- 在线皮肤安装：校验 → 写入 `%APPDATA%\obs-studio\themes\` → 之后在“界面皮肤”中出现全部风味。
- 未安装或已卸载的在线条目仍会保留在资源列表里，可随时重新下载（已卸载字体的下载缓存会被清理，确保下次重新联网获取）。

### 3.5 已安装与还原

- 上半区列出本工具创建的字体变体、在线皮肤文件与已安装的在线字体（选中后可“卸载所选”）；
- 下半区是操作历史（应用、换皮肤、卸载回退、还原等，含时间、前后 SHA256、前后主题）；
- “还原到初始状态”把外观整体恢复到首次使用本工具之前：`user.ini` 回到初始内容并核对 SHA256，删除本工具创建的全部主题文件并卸载本工具安装的在线字体。

### 3.6 关于

版本、运行环境、许可说明；按钮：打开许可目录 / 打开数据目录 / 查看运行日志 / 导出资源清单。

### 3.7 生效方式与常见提示

- 应用后需要**重启 OBS**（或彻底退出再启动）才能看到新字体/皮肤。本工具不会关闭正在运行的 OBS，只写入用户配置；若 OBS 正在运行会在确认对话框里提示“重启 OBS 后生效”。
- 应用前会在 `%APPDATA%\obs-studio\backups\` 生成带时间戳的 `user.ini.<时间>.bak` 备份；重复应用同一个外观会提示“当前已经是该外观，无需修改。”而不写盘。
- OBS 退出时可能回写自己的配置；若应用后又手动改动了 `user.ini`，工具会在写入前检测并发改动并提示重新扫描（详见第 5 节）。

---

## 4. 在线资源清单与许可

所有资源都来自开源仓库并**固定到具体 commit**，程序内置精确字节数与 SHA256，校验不符绝不安装。清单可审计：[`catalog.json`](../catalog.json)。

### 4.1 开源字体：9 款，全部 SIL Open Font License 1.1

上游：[`google/fonts`](https://github.com/google/fonts/tree/ba5b6e57f9ba58c967fbe54dafb5eaa12fcc77c9)，commit `ba5b6e57f9ba58c967fbe54dafb5eaa12fcc77c9`。下载地址 `https://cdn.jsdelivr.net/gh/google/fonts@<commit>/ofl/<路径>`。

| 中文名 | 字体族（安装后的注册名） | 文件 | 大小 | SHA256 | 许可文件 |
| --- | --- | --- | ---: | --- | --- |
| Inter | Inter | `Inter[opsz,wght].ttf` | 876,576 | `29160a80…559031` | `OFL_inter.txt` |
| JetBrains Mono | JetBrains Mono | `JetBrainsMono[wght].ttf` | 187,208 | `48715a42…ffeda` | `OFL_jetbrainsmono.txt` |
| Open Sans | Open Sans | `OpenSans[wdth,wght].ttf` | 532,636 | `36643644…db878` | `OFL_opensans.txt` |
| Montserrat（细体） | **Montserrat Thin** | `Montserrat[wght].ttf` | 744,936 | `0f7b311b…d82f7` | `OFL_montserrat.txt` |
| Work Sans | Work Sans | `WorkSans[wght].ttf` | 361,072 | `f50f61f2…a9f63` | `OFL_worksans.txt` |
| 站酷快乐体 | ZCOOL KuaiLe | `ZCOOLKuaiLe-Regular.ttf` | 1,514,968 | `812a6fc1…7cb71d` | `OFL_zcoolkuaile.txt` |
| 龙藏体 | Long Cang | `LongCang-Regular.ttf` | 5,162,508 | `e5bf2c3f…bb91bc` | `OFL_longcang.txt` |
| 站酷小薇体 | ZCOOL XiaoWei | `ZCOOLXiaoWei-Regular.ttf` | 6,313,808 | `a42b6201…997ff1` | `OFL_zcoolxiaowei.txt` |
| 马善政毛笔楷书 | Ma Shan Zheng | `MaShanZheng-Regular.ttf` | 5,857,936 | `6d2546bb…188b7fb`（完整值见 catalog.json） | `OFL_mashanzheng.txt` |

> 完整 64 位 SHA256 见 [`catalog.json`](../catalog.json) 或 [`src/Catalog.cs`](src/Catalog.cs)。SIL OFL 1.1 允许免费使用、修改与再分发（包括随软件分发），要求保留版权与许可声明、不得单独出售字体本身、修改后的字体不得使用原保留字体名。本工具只原样分发、不修改字体文件。

### 4.2 开源皮肤：Catppuccin for OBS（MIT）

上游：[`catppuccin/obs`](https://github.com/catppuccin/obs/tree/054a297d303a5bac4f1652a13b17d78a13201c0e)，commit `054a297d303a5bac4f1652a13b17d78a13201c0e`，作者 Catppuccin，MIT License（全文见 [`licenses/MIT_Catppuccin.txt`](licenses/MIT_Catppuccin.txt)）。

| 角色 | 主题 id | 名称 | 文件 | 大小 | SHA256 | 明暗 |
| --- | --- | --- | --- | ---: | --- | --- |
| base | `com.obsproject.Catppuccin` | Catppuccin（基础） | `Catppuccin.obt` | 8,573 | `7c9e1ff9…06f8c` | 基础主题 |
| variant | `com.obsproject.Catppuccin.Mocha` | Mocha | `Catppuccin_Mocha.ovt` | 1,292 | `837c1872…e401` | 深色 |
| variant | `com.obsproject.Catppuccin.Frappe` | Frappé | `Catppuccin_Frappe.ovt` | 1,295 | `cca046f7…8324` | 深色 |
| variant | `com.obsproject.Catppuccin.Macchiato` | Macchiato | `Catppuccin_Macchiato.ovt` | 1,300 | `3f5cc396…51f4e` | 深色 |
| variant | `com.obsproject.Catppuccin.Latte` | Latte（浅色） | `Catppuccin_Latte.ovt` | 8,701 | `6f82b425…5f93` | **浅色** |

> 说明：上游该 commit 的 `.obt` 为 OBS 主题工程源文件，Catppuccin 的 `.ovt` 变体 `extends` 它；OBS 33 的主题系统可直接识别 `.obt` 基础主题 + `.ovt` 继承变体（已实测扫描到 5 个 id 且可作为皮肤应用）。

### 4.3 未上架的候选资源（如实说明）

- 站酷庆科黄油体 `ZCOOLQingKeHuangYou-Regular.ttf`：实测其字体表缺少 `name` 表、文件残缺，无法可靠读取家族名，**未收录**。
- 其他第三方 OBS 主题（如 Xaymar/obs-retratic、FluentOBS 等）：未完成许可与兼容性验证，**未收录**，不会出现在在线列表中。

---

## 5. 安全机制与还原

### 5.1 本工具触及的路径（全部为用户级）

| 路径 | 读写内容 |
| --- | --- |
| `%APPDATA%\obs-studio\user.ini` | **只改** `[Appearance]` 段的 `Theme=` 一行；`FontScale`、`Density` 以及其余所有段/行原样保留；UTF-8 BOM 与 LF/CRLF 换行按原样保留 |
| `%APPDATA%\obs-studio\themes\OBSAppearanceStudio_Font_*.ovt`、`Catppuccin*.obt/.ovt` | 本工具生成的字体变体与在线皮肤文件（只删除有本工具状态记录且位于该目录内的文件） |
| `%APPDATA%\obs-studio\backups\user.ini.<时间>*.bak` | 每次写入前的完整备份 |
| `%LOCALAPPDATA%\Microsoft\Windows\Fonts\` 与 `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts` | 仅在安装/卸载**在线字体**时增删对应的当前用户字体 |
| `%LOCALAPPDATA%\OBSAppearanceStudio\` | 本工具自己的数据：`state.json`（初始状态、已安装记录、历史）、`app.log`（运行日志）、`downloads\`（下载缓存） |

**从不改动**：`D:\Program Files\obs-studio`（OBS 安装目录及其内置主题、内置字体）、系统字体目录 `C:\Windows\Fonts`、OBS 进程、用户自己放入主题目录的主题文件（例如用户已有的 `ClearType_*.ovt`）。

### 5.2 写入流程

1. **备份**：把 `user.ini` 复制为带时间戳的备份，重新读取备份计算 SHA256，与源文件一致才继续（备份校验失败则不做任何修改）。
2. **记录初始状态**：首次应用时把原始 SHA256、原始 Theme、对应的初始备份路径写入 `state.json`（`OriginSha / OriginTheme / OriginIniPath`），作为“一键还原”的基准。
3. **原子写入 + 校验**：新内容写入同目录临时文件后原子替换；写后重新读取并核对 SHA256 与 Theme 值。
4. **失败回滚**：写 `user.ini` 失败时，把字体变体 `.ovt` 恢复为修改前字节（或删除新建文件），并恢复配置，不留下半成品。
5. **防并发**：写入前比对当前 `user.ini` 的 SHA256 是否仍是本次操作读到的值；若期间被 OBS 或其他程序改动则中止并提示，需重新扫描后再应用（CAS 思路）。
6. **无需修改判定**：目标 Theme 与当前一致，且字体变体内容（family、extends、dark、显示名）完全一致时才判定“无需修改”；**换皮肤但字体不变时会改写 `.ovt` 的 `extends` 并正常写入**，不会误判。
7. **状态同步**：每次成功操作都记录历史（时间、备份路径、前后 SHA256、前后主题、说明）。

### 5.3 卸载与回退

- **卸载在线字体**：若 OBS 正在使用该字体的变体 → 先备份、记录回退、把 Theme 切回安全主题（优先初始主题，其次 Classic 等可用的内置 Yami 皮肤）→ 删除该字体的变体 `.ovt`、移除 HKCU 注册值、删除当前用户字体文件与安装记录、清理下载缓存 → 保存状态并回报结果。对未使用的字体只做删除，不碰 Theme。
- **删除主题文件（已安装与还原页）**分三种：
  - 字体变体：只删该 `.ovt` 并取消“已应用”，字体本身保留可再次选用；若正在使用则先切回安全主题；
  - 在线皮肤的单个风味变体：只删该变体；若正在使用则先切回安全主题，基础主题与其它风味保留；
  - 在线皮肤的基础主题（`.obt`）：整套皮肤（基础主题 + 剩余风味 + 依赖它的本工具字体变体）一并删除；若当前 Theme 受影响则先切回安全主题。
- **一键还原（RestoreOrigin）**：以 `state.json` 记录的初始状态为准，恢复 `user.ini` 原始字节并核对 SHA256（不符会报错），删除本工具创建的全部主题文件、卸载本工具安装的在线字体，清空相应记录，历史保留。若初始备份已不存在但 `user.ini` 当前 SHA256 已与记录的初始值一致，则视为已处于初始状态：**不再报错**，只清理本工具创建的主题文件与在线字体并正常返回（幂等分支）。
- 任何删除都只针对被本工具状态记录、且位于 OBS 用户主题目录内的文件；路径前缀校验防止越界删除。

### 5.4 下载安全

- 资源固定到上游 commit 的不可变 URL，清单内嵌字节数与 SHA256，**双重校验**通过才安装；被篡改的文件（例如改了一个字节的副本）会被拒绝安装（集成测试有专项用例）。
- 每一个在线条目按“先校验后安装”处理，且**下载失败/取消绝不留下半成品**：中途失败或取消会删除 `.part` 临时文件，已验证完毕的完整缓存文件才保留；缓存命中也会重新校验大小与 SHA256，不符即删除重下。
- 显式启用 TLS 1.2 以兼容部分默认未开启的 Windows 10 机器。

---

## 6. 从源码构建

不需要 Visual Studio 或 .NET SDK，使用 Windows 自带的 .NET Framework 4.x 编译器即可（C# 5 语法）。在 PowerShell 中执行（路径按需调整）：

```powershell
$ws  = 'C:\dev'   # 示例：请改为 obs-appearance-studio 项目目录的上级目录
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refs = '/r:System.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll','/r:System.Core.dll'
$src = (Get-ChildItem "$ws\obs-appearance-studio\src\*.cs").FullName

# 1) 发布版 exe
& $csc /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /out:"$ws\OBSAppearanceStudio.exe" @refs $src

# 2) 带离线自检的同一程序：复制到临时目录后运行
Copy-Item "$ws\OBSAppearanceStudio.exe" "$env:TEMP\OBSAppearanceStudio-test.exe" -Force
& "$env:TEMP\OBSAppearanceStudio-test.exe" --selftest

# 3) 导出资源清单（写到 exe 同目录的 catalog.json）
& "$env:TEMP\OBSAppearanceStudio-test.exe" --export-catalog
```

- 发布版代码中**不含**任何测试逻辑：`--online-test` 只有加 `/define:OBSTUDIO_QA` 并额外编译 `tools\qa\OnlineTest.cs` 才存在；`Util.DataDirOverride`、`Downloader.OverrideCacheDir` 在发布版中恒为 `null`，数据目录固定为 `%LOCALAPPDATA%\OBSAppearanceStudio`。
- 编译输出有 6 条无害的“字段/事件未使用”警告（见第 8 节），0 错误。

---

## 7. 测试与验证

### 7.1 离线自检 `--selftest`（发布版内置隐藏参数，直接走真实 Ops 代码）

在临时副本上对真实 OBS 用户配置执行“应用字体 → 验证 → 重复应用 → 还原”，并清理产生的备份/主题文件。验证点包括：只改 `Theme` 一行、BOM/LF 保留、`FontScale`/`Density` 不变、字体变体生成及其 `extends`、备份创建、重复应用“无需修改”、还原后 SHA256 回到原值、工具创建的 `.ovt` 已删除。结束行 `=== 自检通过：全部检查项成功 ===`，退出码 0。

### 7.2 在线功能集成测试（QA 构建）

`tools\qa\OnlineTest.cs` 只在 `/define:OBSTUDIO_QA` 时编入，测试数据目录与下载缓存重定向到临时目录（`Util.DataDirOverride` / `Downloader.OverrideCacheDir`），不污染真实工具数据。流程：

1. 内嵌清单结构检查（条目数、字段完整、许可标注、`FindSkin` 查找、预览配色）；
2. 网络可达性探测；
3. 每款在线字体：真实下载 → 大小 + SHA256 校验 → `Ops.InstallOnlineFont` → 校验 HKCU 注册值、用户字体文件、字体枚举可用、状态记录 → `Ops.Apply` → 校验 `user.ini` 实际 Theme、BOM/LF、仅一行差异、字体变体 `extends/dark/family` → `Ops.RemoveOnlineFont` → 校验注册值/文件/变体/缓存/记录全部清除、Theme 回退到初始主题且 SHA256 与初始一致；
4. Catppuccin 皮肤：5 个文件逐一真实下载校验证 → `Ops.InstallOnlineSkin` → `ThemeScanner.Scan` 看到 5 个 id 且有效、来源为用户主题目录、可作为皮肤应用、明暗属性正确（Latte 浅色，其余深色）；
5. Inter 叠加流程：被篡改的字体副本被拒绝安装 → 安装 Inter → 在在线皮肤 Mocha 上应用 Inter → 重复应用“无需修改” → **同一字体仅切换皮肤为 Frappé 时 `.ovt` 的 `extends` 被改写** → 切到浅色 Latte 时 `dark=false` → 切回内置 Classic 时 `extends` 改回 Classic → 删除字体变体（正在使用 → 回退；字体保留；皮肤记录不受影响）→ 再次应用重建变体 → 卸载 Inter（全部清理，皮肤记录保持）；
6. 皮肤切换与删除：不带字体应用 Mocha/Latte → 删除未使用的风味 Frappé 只删该文件、当前主题不变 → 应用并删除正在使用的 Macchiato 时回退且只删该变体 → 删除基础主题时整套（含依赖它的字体变体）一起删除并回退 → 重装（命中缓存）→ 叠加系统字体 Microsoft YaHei UI（生成 `extends=Mocha` 的字体变体，系统字体不进安装记录）→ `RemoveOnlineSkin` 卸载整套皮肤并清理悬空字体变体；
7. 收尾：`Ops.RestoreOrigin` 一键还原并核对 SHA256；
8. 无论成功失败，`finally` 中按快照恢复并**最终校验**：`user.ini` SHA256 与 Theme、HKCU 无遗留在线字体、用户主题目录与测试前完全一致、测试新增备份已清理。

编译与运行：

```powershell
& $csc /nologo /target:exe /platform:anycpu /codepage:65001 /optimize+ /define:OBSTUDIO_QA "/out:$env:TEMP\qa-online.exe" @refs $src "$ws\obs-appearance-studio\tools\qa\OnlineTest.cs"
$env:OBSTUDIO_QA_LOG = "$env:TEMP\online-test.log"      # 日志路径
$env:OBSTUDIO_QA_DATA = "$env:TEMP\qa-run"              # 重定向后的工具数据目录
& "$env:TEMP\qa-online.exe" --online-test               # 退出码 0 全部通过；6 网络不可达；4 存在失败项
```

### 7.3 界面渲染验证

自动化会话无法取得桌面 GUI 交互权限（CUA 审批超时），因此界面采用**离屏 `DrawToBitmap` 渲染**到 PNG（`tools\render\RenderTool.cs`）后逐页人工检查 6 个页面：无控件重叠、无文字截断/省略号遮挡；真实网卡下载、安装、卸载、还原路径由 7.1/7.2 的库级自动化测试覆盖——它们调用的是与界面按钮完全相同的 `Ops` / `Downloader` / `FontCatalog` 方法。

---

## 8. 已知限制与注意事项

- **需要重启 OBS**：本工具只写配置，不会替你关闭/重启 OBS；OBS 退出时可能回写 `user.ini`，建议先退出 OBS 再应用（或在应用后立即重启 OBS，不再手动修改外观）。
- **只改外观主题**：不修改 OBS 安装目录、程序文件、插件、界面布局、字体缩放（`FontScale`）与界面密度（`Density`）；目前不提供在工具内调节这两项。
- **字体变体的适用范围**：字体通过继承式主题（`.ovt extends`）注入 `font-family`。OBS 内置 Yami 系皮肤与 Catppuccin 已验证；若某个自定义主题没有可继承的 `QWidget` 字体规则或自身用更高优先级规则指定字体，字体可能不生效或不完全生效。
- **中文与字形**：Inter / JetBrains Mono / Open Sans / Montserrat / Work Sans 是拉丁字体，不含中文字形，中文由系统字体回退显示；站酷快乐体、龙藏体、站酷小薇体、马善政毛笔楷书、Montserrat（细体）为装饰/标题/手写风格，小字号正文可读性差，更适合标题或大字号展示。
- **可变字体**：文件名带 `[wght]` 等的可变字体在 Windows 中安装后使用默认实例呈现，无法在 OBS 中单独调节字重。Montserrat 注册的家族名为 `Montserrat Thin`（默认细体），工具列表中已按真实族名显示。
- **仅当前用户**：在线字体只安装到当前 Windows 用户，不写系统级 `HKLM`，其他账户不可见；卸载只删除本工具安装并记录的字体。
- **在线资源范围**：当前只上架了 1 套在线皮肤（Catppuccin）；作者未验证或不兼容的主题不会出现。皮肤文件来自上游固定 commit，若上游未来删除该 commit，镜像仍保留了固定版本（jsDelivr 的 `@commit` 不可变寻址）；离线时只能使用系统字体、OBS 内置皮肤和已缓存/已安装的资源。
- **不支持 `.oha` 高对比度主题**作为皮肤；不解析/不应用除 `dark/extends/author/id/name` 外的主题元数据。
- **网络**：下载依赖 jsDelivr 可达。开发环境实测中首次连接偶有超时（自动重试/回退镜像后成功），下载较大文件耗时可能达数分钟，界面可取消。
- **编译警告**：6 条无害警告（`MenuBar.Closed` 事件未使用；`Downloader.OverrideCacheDir`、`Util.DataDirOverride` 仅 QA 赋值；`MainForm._ovRestore`、`_skinFilter`、`_fontNoteCache` 为未使用的预留字段）。
- **测试构建说明**：`OBSTUDIO_QA` 测试版 `--online-test` 会真实修改当前用户的 `user.ini`、用户主题目录与 HKCU 字体项（测试结束自动还原并校验）。请勿在重要 OBS 配置上随意运行；发布版 exe 不含该参数。
- **免责声明**：OBS Studio 为 OBS Project 的商标，本工具与其无隶属关系。本工具仅修改用户级外观配置；若你在应用后手动编辑过 `user.ini`，还原会以初始状态为准并核对 SHA256，不符时报错而不强行覆盖。使用本工具的风险由使用者自行承担，建议应用前关闭 OBS。

---

## 9. 许可与致谢

- 本工具内置的开源字体归各字体项目作者所有，均按 **SIL Open Font License 1.1** 原样分发，许可全文位于 [`licenses/`](licenses)。
- 在线皮肤 **Catppuccin for OBS** 归 Catppuccin 贡献者所有，按 **MIT License** 分发，全文见 [`licenses/MIT_Catppuccin.txt`](licenses/MIT_Catppuccin.txt)。
- 界面配色与控件风格参照 OBS Studio 自带主题（GPLv2）的视觉样式，仅在预览绘制中使用实测色值，未复制 OBS 源码。
