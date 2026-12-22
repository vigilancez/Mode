# Mode 设计文档

> **文档维护约定**：每次新增功能、修改交互逻辑或调整数据结构时，须同步更新本文档并在文末「变更记录」中登记。

---

## 1. 产品定位与核心目标

**Mode** 是一款轻量级 Windows 桌面工具，用于按场景（如「游戏模式」「工作模式」）组织电脑上的常用软件，实现一键批量启动。

### 核心设计原则
- **轻量常驻**：原生 .NET WPF 应用，零第三方 NuGet 依赖，内存占用低，开机可静默驻留系统托盘。
- **拖拽即用**：直接把桌面快捷方式、可执行程序、Steam 游戏链接或脚本拖入即可，自动解析路径与原生图标。
- **防重复拉起**：启动前自动检测目标程序是否已在运行，避免重复多开；支持按间隔顺序启动，防止同时弹窗卡顿。
- **可扩展架构**：一期聚焦“导入与启动”，配置模型与服务分层为二期“关闭其他模式软件”等能力预留扩展位。

---

## 2. 技术栈与项目结构

- **运行框架**：`.NET 11.0`（`net11.0-windows`），WPF + Windows Forms（仅用于原生 `NotifyIcon` 系统托盘）
- **视觉风格**：Windows 11 原生 Fluent 主题（`ThemeMode="System"`），配合自适应深浅色语义调色板
- **系统集成**：纯 Win32 P/Invoke 与 COM（`WScript.Shell`、`SHGetFileInfo`、`ExtractIconEx`、`RegisterHotKey`、`QueryFullProcessImageName`、注册表自启）

### 目录结构
```text
模式切换器/
├── ModeSwitcher.csproj          # 项目配置（零外部包依赖）
├── app.manifest                 # PerMonitorV2 DPI 感知与清单配置
├── App.xaml / App.xaml.cs       # 单实例控制、生命周期、托盘与热键总控
├── DESIGN.md                    # 本文档
├── docs/                        # GitHub Pages 静态宣传网页（含在线互动演示、中英与暗亮切换）
├── build-installer.ps1          # 一键构建单文件 Mode.exe 与 Mode_Setup.exe 安装包脚本
├── Installer/                   # 原生 WPF Fluent 安装与卸载向导项目（生成 dist/Mode_Setup.exe）
├── Assets/
│   ├── app.ico                  # 多尺寸黑白拟物立体三档旋钮应用图标（16~256px）
│   └── app.png                  # 512×512 高清图标源图
├── Models/
│   └── AppConfig.cs             # AppConfig、ModeProfile、LaunchItem 数据模型
├── Services/
│   ├── ConfigService.cs         # JSON 持久化（原子写入）与初始化
│   ├── LocalizationService.cs   # 中英双语资源引擎与无重启实时切换
│   ├── ShortcutResolver.cs      # .lnk/.exe/.url/.bat/.cmd 解析与图标提取缓存
│   ├── InstalledAppsService.cs  # shell:AppsFolder 枚举、微软商店应用图标提取与 AUMID 解析
│   ├── LaunchEngine.cs          # 进程检测（含商店应用包族名）、顺序延迟启动与运行状态刷新
│   ├── HotkeyService.cs         # 全局热键注册、解析与分发
│   ├── AutoStartService.cs      # HKCU Run 注册表开机自启管理
│   └── TrayService.cs           # 系统托盘图标、右键菜单、气泡通知与动态绘制图标
├── Helpers/
│   ├── ThemeHelper.cs           # 读取系统深浅色并注入语义画刷
│   ├── Converters.cs            # XAML 值转换器
│   └── InsertionAdorner.cs      # 拖拽排序蓝色插入线与文件拖放高亮 Adorner
├── Controls/
│   └── HotkeyCaptureBox.xaml(.cs) # 快捷键录入与清除控件
└── Views/
    ├── MainWindow.xaml(.cs)       # 主管理窗口（模式管理、拖拽导入与排序）
    ├── QuickPopupWindow.xaml(.cs) # 紧凑悬浮切换面板
    ├── ModeDialog.xaml(.cs)       # 新建/编辑模式弹窗
    ├── InstalledAppsDialog.xaml(.cs) # 从已安装应用 / 微软商店应用搜索多选弹窗
    ├── AppDialog.xaml(.cs)        # 统一深浅色 Fluent 风格的确认与提示弹窗
    └── SettingsWindow.xaml(.cs)   # 全局设置窗口
```

---

## 3. 数据模型与持久化

配置文件路径：`%AppData%\Mode\config.json`（通过临时文件 + `File.Move` 原子写入，避免异常退出损坏配置；首次运行时会自动兼容迁移旧目录 `%AppData%\ModeSwitcher\config.json` 与备份）。导入覆盖前的自动备份保存在 `%AppData%\Mode\backups\config_yyyyMMdd_HHmmss.json`。

### 配置结构（Schema v1）
```json
{
  "schemaVersion": 1,
  "panelHotkey": "Alt+M",
  "startWithWindows": false,
  "startupBehavior": 2,
  "isDarkTheme": true,
  "language": "auto",
  "defaultLaunchDelayMs": 300,
  "modes": [
    {
      "id": "guid",
      "name": "游戏模式",
      "accentColor": "#8B5CF6",
      "launchDelayMs": 300,
      "hotkey": "Ctrl+Alt+1",
      "items": [
        {
          "id": "guid",
          "displayName": "Steam",
          "sourcePath": "C:\\Users\\...\\Desktop\\Steam.lnk",
          "targetPath": "C:\\Program Files (x86)\\Steam\\steam.exe",
          "arguments": "",
          "workingDirectory": "C:\\Program Files (x86)\\Steam",
          "iconLocation": "",
          "iconIndex": 0,
          "kind": 1,
          "isEnabled": true,
          "runAsAdmin": false
        }
      ]
    }
  ]
}
```

### 字段说明
- `ModeProfile.Items` 的数组顺序即为软件启动顺序；`AppConfig.Modes` 的数组顺序同步决定主窗口侧边栏、快捷面板及托盘菜单的展示顺序。
- `LaunchItem.Kind`：`Executable (0)`、`Shortcut (1)`、`UrlShortcut (2)`、`Script (3)`、`StoreApp (4)`（`TargetPath` 存储 `AppUserModelID`）。
- 首次启动若无配置文件，自动创建「游戏模式」与「工作模式」两个空模式。

---

## 4. 核心模块设计

### 4.1 快捷方式解析与图标提取（`ShortcutResolver`）
- **支持类型**：`.lnk`、`.exe`、`.url`、`.bat`、`.cmd`。
- **`.lnk` 解析**：通过 `WScript.Shell` COM 对象读取真实 `TargetPath`、`Arguments`、`WorkingDirectory` 与 `IconLocation`。
- **`.url` 解析**：按 INI 格式读取 `URL=`、`IconFile=`、`IconIndex=`（兼容 Steam 游戏快捷方式 `steam://rungameid/...`）。
- **图标提取**：优先按 `IconLocation + IconIndex` 使用 `ExtractIconEx` 提取，失败时回退至 `SHGetFileInfo`（`SHGFI_ICON | SHGFI_LARGEICON`），结果在内存中按路径键缓存并 `Freeze()`。

### 4.2 已安装应用与微软商店应用支持（`InstalledAppsService`）
- 通过 Windows Shell `FOLDERID_AppsFolder`（`shell:AppsFolder`）枚举所有已安装应用（含微软商店 MSIX/UWP 应用如 ChatGPT，以及开始菜单桌面应用），提取 `AppUserModelID`（AUMID）并通过 `IShellItemImageFactory` 获取高清应用图标。
- 启动时通过 `explorer.exe shell:AppsFolder\<AUMID>` 拉起；运行状态检测通过 Win32 `GetPackageFamilyName` 匹配商店应用包族名，实现精准的「运行中」标签与防重复启动。

### 4.3 启动引擎（`LaunchEngine`）
- **已运行检测**：遍历系统进程，结合 `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` + `QueryFullProcessImageName` 获取完整可执行路径（可识别管理员权限进程），同时收集进程名集合作为兜底（兼容 Squirrel/Electron 等多版本目录应用）。
- **跳过策略**：`.exe` 及指向 `.exe` 的 `.lnk` 在启动前检查是否已运行，已运行则自动跳过；`.url` 与脚本类型不跳过。
- **启动策略**：按列表顺序依次拉起已启用项，通过 `UseShellExecute = true` 启动；勾选 `RunAsAdmin` 时附加 `Verb = "runas"`；相邻两个实际启动的软件之间等待 `LaunchDelayMs`（被跳过的软件不产生等待）。

### 4.3 全局热键（`HotkeyService`）
- 通过隐藏的 `HwndSource` 窗口监听 `WM_HOTKEY (0x0312)`。
- 统一注册「呼出快捷面板热键」（默认 `Alt+M`）以及所有模式绑定的专属直达热键。
- 附加 `MOD_NOREPEAT` 防止长按重复触发；若某快捷键被其他程序占用，通过状态栏和托盘警告气泡提示用户。

### 4.4 单实例、托盘与开机自启
- **单实例**：使用命名 `Mutex`（`Local\ModeSwitcher_SingleInstance_Mutex`）与 `EventWaitHandle`；重复打开 exe 时通知已有实例唤起主管理窗口并退出新进程。
- **系统托盘（`TrayService`）**：从程序集内嵌资源加载多尺寸 `Assets/app.ico`（与 exe、任务栏及所有窗口标题栏图标完全一致）；左键单击切换紧凑面板，双击打开主管理窗口，右键菜单动态列出所有模式（点击直接启动）、打开管理窗口、设置与退出。
- **开机自启（`AutoStartService`）**：读写 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `Mode` 键值（参数 `--autostart`，并自动清理迁移旧 `ModeSwitcher` 项），启动后的窗口形态由独立的 `StartupBehavior` 配置决定（静默驻留托盘 / 屏幕中央显示快捷切换面板 / 屏幕中央显示主窗口）。

---

## 5. 交互与界面设计

### 5.1 主管理窗口（`MainWindow`）
- **关闭行为**：点击右上角关闭按钮直接静默隐藏到系统托盘（不弹出气泡打扰）；仅通过托盘右键「退出」真正关闭程序。
- **主界面纯图标操作体系**：主窗口全部操作按钮均采用矢量 `Path` 图标（轻量无边框悬停风格，核心操作「新建模式」「启动此模式」保留蓝色圆角高亮，「删除」悬停变红，「管理员权限」使用盾牌图标开关激活高亮琥珀色），全部附带中文 `ToolTip` 提示；对话框保留「保存/取消」文字便于确认。
- **左侧模式列表**：
  - 支持新建、编辑（名称、8 色主题色板、启动间隔、专属热键）、删除模式。
  - 每个模式卡片右侧常驻纯矢量 `▶` 启动图标按钮（悬停高亮蓝色），点击直接启动该模式，不干扰拖拽排序。
  - **自由拖拽排序**：按住模式卡片任意位置上下拖动即可调整顺序，悬停处显示带圆点的蓝色插入指示线（`InsertionAdorner`），松手后立即保存并同步至快捷面板和托盘菜单。
  - **直接拖入文件**：支持将桌面快捷方式/程序直接拖到左侧任意模式卡片上（悬停时由 `DropTargetAdorner` 蓝色边框高亮），松手直接添加至该模式，无需先切换选中。
- **右侧软件列表**：
  - 顶部模式卡片展示主题色条、软件数、启动间隔、快捷键及「▶ 启动此模式」按钮。
  - 支持全局拖放区域导入文件（带拖放遮罩提示）与文件对话框多选添加，自动去重。
  - 支持行内拖拽排序（同样使用 `InsertionAdorner` 蓝色插入指示线）、单项启用/禁用开关、实时「运行中」绿色标签、单项「管理员」运行开关、单项测试启动与移除。

### 5.2 紧凑快捷切换面板（`QuickPopupWindow`）
- 无边框圆角悬浮窗，取消固定高度滚动条：6 个及以内模式单列自动撑高全部展示，超过 6 个模式自动切换为双列网格完整展示（无可见滚动条），且所有卡片按钮统一为固定高 66px 等宽对齐。
- 无论通过全局快捷键（如 `Alt+M`）、左键点击系统托盘图标、主窗口左下角闪电按钮还是开机弹出，一律统一在当前活动屏幕中央弹出（支持多显示器 DPI 换算）。
- 展示各模式卡片（主题色条、名称、软件数/运行中数、快捷键徽章），点击即隐藏面板并异步启动该模式，通过托盘气泡反馈启动结果。
- 失去焦点或按 `Esc` 自动隐藏。

### 5.3 设置窗口（`SettingsWindow`）
- 配置呼出快捷切换面板的全局快捷键、新建模式默认启动间隔。
- 独立配置「开机自动启动」开关与「启动时显示方式」三选一（静默驻留系统托盘 / 屏幕中央显示快捷切换面板 / 屏幕中央显示主窗口）。
- **配置文件导入导出与备份**：
  - **导出配置**：将当前完整配置导出为格式化 `.json` 文件（默认文件名 `ModeSwitcher_配置_yyyyMMdd.json`）。
  - **导入配置**：读取并校验外部 `.json` 文件合法性，弹窗提示模式/软件数量并确认覆盖；确认后自动备份当前配置至 `backups/` 目录，随后覆盖并即时热加载模式列表、图标、运行状态、全局与模式热键及托盘菜单（同时保留本机原有的开机自启注册表状态）。
  - **打开目录**：一键打开 `%AppData%\ModeSwitcher` 配置目录。

---

## 6. 构建与打包

```powershell
# 开发编译
dotnet build ModeSwitcher.csproj -c Release

# 一键打包轻量级安装包（输出 dist\Mode_Setup.exe）
.\build-installer.ps1
```

- 独立运行产物：`publish\app\Mode.exe`（单文件绿色版）
- 标准安装程序：`dist\Mode_Setup.exe`（Fluent 安装/卸载向导，默认安装至 `%LocalAppData%\Programs\Mode`，支持桌面/开始菜单快捷方式及 Windows「应用和功能」正常卸载）。

---

## 7. 后续规划（待定）

- **模式切换时关闭其他模式软件**：预留“全量清理其他模式（带共享保护）”、“单模式豁免关闭”及“先温和关闭再强杀兜底”方案，待需要时基于现有 `ModeProfile` 扩展。

---

## 8. 变更记录

| 日期 | 版本 | 变更内容 |
| :--- | :--- | :--- |
| 2026-12-22 | v1.0.0 | 完成一期核心功能：WPF Fluent 主窗口、托盘与紧凑切换面板、`.lnk/.exe/.url/.bat` 解析与图标提取、防重复顺序启动引擎、全局与模式专属热键、开机静默自启、单实例机制。 |
| 2026-12-22 | v1.1.0 | 新增左侧模式列表自由拖拽排序并实时同步托盘/快捷面板；两侧列表统一接入蓝色插入指示线（`InsertionAdorner`）；支持直接将软件文件拖放至左侧任意模式卡片完成添加（`DropTargetAdorner`）。 |
| 2026-12-22 | v1.2.0 | 设置窗口新增配置文件导入与导出功能：支持导出格式化 JSON；导入时进行格式校验、弹窗确认并在覆盖前自动备份旧配置至 `backups/` 目录，导入后即时热加载界面、图标、托盘菜单与快捷键。 |
| 2026-12-22 | v1.3.0 | 主界面及快捷面板操作按钮全面升级为高清矢量 `Path` 纯图标按钮（配中文 ToolTip），「管理员」升级为盾牌图标开关，修复旧版小按钮字符裁剪问题。 |
| 2026-12-22 | v1.4.0 | 新增「从已安装应用添加」功能（工具栏四格图标），支持搜索、筛选并多选添加微软商店（UWP/MSIX，如 ChatGPT）与开始菜单应用，支持高清图标加载、`shell:AppsFolder` 启动及基于 `GetPackageFamilyName` 的运行状态检测与防重复启动。 |
| 2026-12-22 | v1.5.0 | 拆分「开机自动启动」与「启动时显示方式」（支持静默驻留托盘 / 屏幕中央显示快捷切换面板 / 屏幕中央显示主窗口）；左侧模式列表每一项右侧新增常驻 `▶` 启动图标按钮（悬停高亮蓝色）。 |
| 2026-12-22 | v1.6.0 | 正式启用极简黑白拟物「立体三档旋钮」应用图标（`Assets/app.ico`，内含 16/24/32/48/64/128/256px 帧），同步嵌入 `ModeSwitcher.exe`、任务栏、所有窗口标题栏与系统托盘。 |
| 2026-12-22 | v1.7.0 | 设置窗口新增「快捷面板显示位置（快捷键呼出）」三选一（屏幕右下角 / 屏幕中央 / 鼠标光标附近，支持多显示器与防越界），同时保持点击托盘图标就近在右下角弹出。 |
| 2026-12-22 | v1.8.0 | 优化快捷切换面板布局：移除滚动条与 360px 固定高度上限，6 个以内单列自动撑高全量展示，超过 6 个自动切换双列网格完整展示，并统一所有模式卡片按钮为固定尺寸（高 66px、等宽对齐）。 |
| 2026-12-22 | v1.9.0 | 新增统一 Fluent 深浅色风格的自定义确认/提示弹窗（`AppDialog`），替换全部系统原生白色 `MessageBox`；关闭主窗口缩至系统托盘时不再弹出托盘气泡提示。 |
| 2026-12-22 | v1.9.1 | 精简快捷面板定位策略：移除设置中的位置下拉框，所有入口（托盘点击、全局快捷键、侧边栏按钮、开机弹出）一律统一在当前屏幕中央弹出。 |
| 2026-12-22 | v1.10.0 | 左下角设置按钮旁新增暗色/亮色模式一键切换图标按钮（太阳/月亮矢量图标），实时切换全部窗口、控件与语义配色并持久化保存。 |
| 2026-12-22 | v2.0.0 | 正式更名为 **Mode**（输出 `Mode.exe`，统一窗口、侧边栏、托盘与导出文件名）；配置目录迁移至 `%AppData%\Mode`，并内置旧版 `%AppData%\ModeSwitcher` 配置与开机自启注册表项自动无缝迁移。 |
| 2026-12-22 | v1.0 | 正式发布 **Mode v1.0**：支持多模式管理与拖拽排序、文件拖放及微软商店应用（UWP/MSIX）搜索添加、防重复顺序启动引擎、全局与模式专属快捷键、居中无滚动条快捷切换面板、暗色/亮色模式一键切换、配置导入导出与自动备份、自定义 Fluent 弹窗、3D 旋钮图标及原生 Fluent 安装/卸载程序（`Mode_Setup.exe`）。 |
| 2026-12-22 | v1.1 | 新增中英双语国际化支持（`LocalizationService`）：设置窗口支持「跟随系统 / 简体中文 / English」实时切换无需重启，覆盖主窗口、快捷面板、托盘菜单与所有弹窗；安装程序自动跟随系统语言显示中文或英文。 |
| 2026-12-22 | v1.1.1 | 新增 `docs/index.html` 产品宣传网页（支持中英/暗亮切换、内置可互动 Mode 模拟窗口与 `Alt+M` 快捷面板演示、直链最新 GitHub Release），托管于 GitHub Pages。 |
