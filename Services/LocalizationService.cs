using System.Globalization;
using System.Windows;

namespace ModeSwitcher.Services;

public static class LocalizationService
{
    public static bool IsEnglish { get; private set; }
    public static event Action? LanguageChanged;

    private static readonly Dictionary<string, string> Zh = new()
    {
        // Common
        ["Str_Cancel"] = "取消",
        ["Str_Save"] = "保存",
        ["Str_Ok"] = "确定",
        ["Str_GotIt"] = "知道了",
        ["Str_Delete"] = "删除",
        ["Str_Tip"] = "提示",
        ["Str_Error"] = "错误",
        ["Str_Clear"] = "清除",

        // MainWindow
        ["Str_Tooltip_NewMode"] = "新建模式",
        ["Str_Tooltip_QuickPanel"] = "呼出快捷切换面板",
        ["Str_Tooltip_Settings"] = "设置",
        ["Str_Tooltip_SwitchToLight"] = "切换到亮色模式",
        ["Str_Tooltip_SwitchToDark"] = "切换到暗色模式",
        ["Str_Tooltip_EditMode"] = "编辑模式",
        ["Str_Tooltip_DeleteMode"] = "删除模式",
        ["Str_Tooltip_LaunchMode"] = "启动此模式",
        ["Str_Tooltip_AddFiles"] = "选择本地快捷方式 / 程序",
        ["Str_Tooltip_AddInstalled"] = "从已安装应用添加（支持微软商店应用）",
        ["Str_Tooltip_RefreshRunning"] = "刷新运行状态",
        ["Str_Tooltip_DragOrder"] = "按住上下拖动调整启动顺序",
        ["Str_Tooltip_ToggleItem"] = "启用/禁用此软件",
        ["Str_Tooltip_RunAsAdmin"] = "以管理员身份运行",
        ["Str_Tooltip_LaunchSingle"] = "单独启动测试",
        ["Str_Tooltip_RemoveItem"] = "从当前模式移除",
        ["Str_Tooltip_SelectFiles"] = "选择文件添加",
        ["Str_Toolbar_Hint"] = "支持直接拖入 .lnk / .exe / .url / .bat，拖动行可排序",
        ["Str_Empty_Title"] = "把软件快捷方式拖到这里",
        ["Str_Empty_Subtitle"] = "支持桌面 .lnk 快捷方式、.exe 程序、Steam .url 游戏链接以及 .bat / .cmd 脚本",
        ["Str_Drop_Overlay"] = "松开鼠标即可添加到当前模式",
        ["Str_Status_Ready"] = "就绪 — 关闭窗口将最小化到系统托盘继续运行",
        ["Str_Badge_Running"] = "运行中",
        ["Str_AppsSuffix"] = " 个软件",

        // Kinds
        ["Str_Kind_Url"] = "URL",
        ["Str_Kind_Script"] = "脚本",
        ["Str_Kind_Shortcut"] = "快捷方式",
        ["Str_Kind_StoreApp"] = "商店应用",
        ["Str_Kind_Executable"] = "程序",
        ["Str_Kind_DesktopApp"] = "桌面应用",

        // MainWindow dynamic messages
        ["Str_Meta_NoHotkey"] = "未绑定快捷键",
        ["Str_Meta_Hotkey"] = "快捷键 {0}",
        ["Str_Meta_Format"] = "共 {0} 个软件 · 启动间隔 {1} ms · {2}",
        ["Str_Status_ModeCreated"] = "已新建模式「{0}」",
        ["Str_Status_ModeUpdated"] = "已更新模式「{0}」",
        ["Str_Status_ModeDeleted"] = "已删除模式「{0}」",
        ["Str_Status_Refreshed"] = "已刷新所有软件运行状态",
        ["Str_Status_LaunchedSingle"] = "已启动「{0}」",
        ["Str_Status_LaunchSingleFailed"] = "启动「{0}」失败：{1}",
        ["Str_Status_RemovedItem"] = "已移除「{0}」",
        ["Str_Status_AddedInstalled"] = "已向「{0}」添加 {1} 个已安装应用",
        ["Str_Status_AddedToMode"] = "已向「{0}」添加 {1} 个软件",
        ["Str_Status_SkippedDup"] = "跳过 {0} 个重复项",
        ["Str_Status_SkippedUnsupported"] = "忽略 {0} 个不支持的文件",
        ["Str_Status_ReorderedMode"] = "已调整模式「{0}」的排序",
        ["Str_Status_ReorderedItem"] = "已调整「{0}」的启动顺序",
        ["Str_Status_SettingsSaved"] = "设置已保存",
        ["Str_Status_Imported"] = "已导入配置（共 {0} 个模式）",
        ["Str_Status_LaunchingMode"] = "正在启动「{0}」...",
        ["Str_Status_SwitchedDark"] = "已切换到暗色模式",
        ["Str_Status_SwitchedLight"] = "已切换到亮色模式",
        ["Str_Dialog_DeleteMode_Title"] = "删除模式",
        ["Str_Dialog_DeleteMode_Msg"] = "确定要删除模式「{0}」吗？\n不会删除电脑上的任何软件。",
        ["Str_Dialog_SelectModeFirst"] = "请先新建并选择一个模式。",
        ["Str_FileDialog_AddTitle"] = "选择要添加的快捷方式或程序",
        ["Str_FileDialog_AddFilter"] = "支持的文件 (*.lnk;*.exe;*.url;*.bat;*.cmd)|*.lnk;*.exe;*.url;*.bat;*.cmd|所有文件 (*.*)|*.*",

        // LaunchReport
        ["Str_Report_Launched"] = "已启动 {0} 个",
        ["Str_Report_Skipped"] = "跳过 {0} 个已运行",
        ["Str_Report_Failed"] = "失败 {0} 个",
        ["Str_Report_Empty"] = "该模式暂无启用的软件",
        ["Str_Report_Separator"] = "，",
        ["Str_Tray_SwitchedTitle"] = "已切换：{0}",
        ["Str_Tray_HotkeyConflictTitle"] = "快捷键冲突提示",
        ["Str_Hotkey_PanelFail"] = "切换面板快捷键 ({0}) 注册失败，可能与其他软件冲突",
        ["Str_Hotkey_ModeFail"] = "模式「{0}」快捷键 ({1}) 注册失败，可能已被占用",

        // Tray Menu
        ["Str_Tray_LaunchPrefix"] = "启动：{0}",
        ["Str_Tray_OpenMain"] = "打开管理窗口",
        ["Str_Tray_Settings"] = "设置",
        ["Str_Tray_Exit"] = "退出",

        // QuickPopupWindow
        ["Str_Quick_Header"] = "选择要启动的模式",
        ["Str_Quick_FooterHint"] = "点击任意模式即可一键启动",
        ["Str_Quick_OpenMainTooltip"] = "打开主管理窗口",
        ["Str_Quick_EmptySub"] = "暂未添加软件",
        ["Str_Quick_RunningSub"] = "{0} 个软件 · {1} 个运行中",
        ["Str_Quick_ReadySub"] = "{0} 个软件待启动",

        // SettingsWindow
        ["Str_Settings_Title"] = "设置",
        ["Str_Settings_LanguageLabel"] = "界面语言",
        ["Str_Settings_LangAuto"] = "跟随系统",
        ["Str_Settings_LangZh"] = "简体中文",
        ["Str_Settings_LangEn"] = "English",
        ["Str_Settings_PanelHotkeyLabel"] = "呼出快捷切换面板的全局快捷键",
        ["Str_Settings_DefaultDelayLabel"] = "新建模式的默认启动间隔（毫秒）",
        ["Str_Settings_AutoStart"] = "开机自动启动",
        ["Str_Settings_StartupBehaviorLabel"] = "启动时显示方式",
        ["Str_Settings_StartupTray"] = "静默驻留系统托盘",
        ["Str_Settings_StartupQuickCenter"] = "屏幕中央显示快捷切换面板",
        ["Str_Settings_StartupMainCenter"] = "屏幕中央显示主窗口",
        ["Str_Settings_ConfigSection"] = "配置文件备份与迁移",
        ["Str_Settings_ImportBtn"] = "导入配置...",
        ["Str_Settings_ExportBtn"] = "导出配置...",
        ["Str_Settings_OpenDirBtn"] = "打开目录",
        ["Str_Settings_SaveBtn"] = "保存设置",
        ["Str_Settings_ExportTitle"] = "导出配置文件",
        ["Str_Settings_JsonFilter"] = "JSON 配置文件 (*.json)|*.json|所有文件 (*.*)|*.*",
        ["Str_Settings_ExportSuccessTitle"] = "导出成功",
        ["Str_Settings_ExportSuccessMsg"] = "配置已成功导出至：\n{0}",
        ["Str_Settings_ExportFailMsg"] = "导出配置失败：{0}",
        ["Str_Settings_ImportTitle"] = "选择要导入的配置文件",
        ["Str_Settings_ImportFailTitle"] = "导入失败",
        ["Str_Settings_ImportFailDefault"] = "无法读取所选配置文件。",
        ["Str_Settings_ImportConfirmTitle"] = "确认导入配置",
        ["Str_Settings_ImportConfirmMsg"] = "即将导入 {0} 个模式（共 {1} 个软件）并覆盖当前配置。\n覆盖前会自动将当前配置备份到 backups 目录，确定继续吗？",
        ["Str_Settings_ImportConfirmBtn"] = "导入并覆盖",
        ["Str_Settings_ImportSuccessTitle"] = "导入成功",
        ["Str_Settings_ImportSuccessMsg"] = "配置导入成功，已加载 {0} 个模式（共 {1} 个软件）。",
        ["Str_Settings_ImportBackupHint"] = "\n\n旧配置已自动备份至：\n{0}",
        ["Str_Settings_ImportErrorMsg"] = "导入配置时发生错误：{0}",
        ["Str_Settings_OpenDirFail"] = "无法打开目录：{0}",
        ["Str_Settings_DelayInvalid"] = "默认启动间隔请输入 0 到 30000 之间的整数。",
        ["Str_Settings_AutoStartFail"] = "写入开机自启注册表失败，但其他设置已保存。",

        // ModeDialog
        ["Str_ModeDialog_NewTitle"] = "新建模式",
        ["Str_ModeDialog_EditTitle"] = "编辑模式 - {0}",
        ["Str_ModeDialog_NameLabel"] = "模式名称",
        ["Str_ModeDialog_ColorLabel"] = "主题颜色",
        ["Str_ModeDialog_DelayLabel"] = "软件启动间隔（毫秒，0 表示同时并发启动）",
        ["Str_ModeDialog_HotkeyLabel"] = "专属全局快捷键（可选，按下直接启动该模式）",
        ["Str_ModeDialog_NameRequired"] = "请输入模式名称。",
        ["Str_ModeDialog_DelayInvalid"] = "启动间隔请输入 0 到 30000 之间的整数（毫秒）。",

        // HotkeyCaptureBox
        ["Str_Hotkey_Tooltip"] = "点击后直接按下快捷键组合（例如 Alt+M 或 Ctrl+Alt+1）",
        ["Str_Hotkey_Unbound"] = "未绑定（点击录入）",
        ["Str_Hotkey_Listening"] = "请按下快捷键组合...",
        ["Str_Hotkey_NeedModifier"] = "请配合 Ctrl / Alt / Shift 使用",

        // InstalledAppsDialog
        ["Str_AppsDialog_Title"] = "从已安装应用添加",
        ["Str_AppsDialog_All"] = "全部应用",
        ["Str_AppsDialog_StoreOnly"] = "仅商店应用",
        ["Str_AppsDialog_Scanning"] = "正在扫描已安装应用...",
        ["Str_AppsDialog_Loading"] = "正在读取 Windows 已安装应用列表...",
        ["Str_AppsDialog_AlreadyAdded"] = "已添加",
        ["Str_AppsDialog_AddSelected"] = "添加所选",
        ["Str_AppsDialog_SelectedCount"] = "已选择 {0} 个应用",
        ["Str_AppsDialog_CountHint"] = "显示 {0} 项（共 {1} 个已安装应用，其中 {2} 个微软商店应用）",

        // Default initial modes
        ["Str_DefaultMode_Game"] = "游戏模式",
        ["Str_DefaultMode_Work"] = "工作模式"
    };

    private static readonly Dictionary<string, string> En = new()
    {
        // Common
        ["Str_Cancel"] = "Cancel",
        ["Str_Save"] = "Save",
        ["Str_Ok"] = "OK",
        ["Str_GotIt"] = "Got it",
        ["Str_Delete"] = "Delete",
        ["Str_Tip"] = "Notice",
        ["Str_Error"] = "Error",
        ["Str_Clear"] = "Clear",

        // MainWindow
        ["Str_Tooltip_NewMode"] = "New Mode",
        ["Str_Tooltip_QuickPanel"] = "Open Quick Switcher",
        ["Str_Tooltip_Settings"] = "Settings",
        ["Str_Tooltip_SwitchToLight"] = "Switch to Light Mode",
        ["Str_Tooltip_SwitchToDark"] = "Switch to Dark Mode",
        ["Str_Tooltip_EditMode"] = "Edit Mode",
        ["Str_Tooltip_DeleteMode"] = "Delete Mode",
        ["Str_Tooltip_LaunchMode"] = "Launch Mode",
        ["Str_Tooltip_AddFiles"] = "Add Local Shortcut / App",
        ["Str_Tooltip_AddInstalled"] = "Add from Installed Apps (incl. Microsoft Store)",
        ["Str_Tooltip_RefreshRunning"] = "Refresh Running Status",
        ["Str_Tooltip_DragOrder"] = "Drag up or down to reorder launch sequence",
        ["Str_Tooltip_ToggleItem"] = "Enable / Disable item",
        ["Str_Tooltip_RunAsAdmin"] = "Run as Administrator",
        ["Str_Tooltip_LaunchSingle"] = "Test launch this app",
        ["Str_Tooltip_RemoveItem"] = "Remove from mode",
        ["Str_Tooltip_SelectFiles"] = "Browse files to add",
        ["Str_Toolbar_Hint"] = "Drop .lnk / .exe / .url / .bat here, drag rows to reorder",
        ["Str_Empty_Title"] = "Drop app shortcuts here",
        ["Str_Empty_Subtitle"] = "Supports .lnk shortcuts, .exe apps, Steam .url links, and .bat / .cmd scripts",
        ["Str_Drop_Overlay"] = "Release to add to current mode",
        ["Str_Status_Ready"] = "Ready — Closing the window minimizes to system tray",
        ["Str_Badge_Running"] = "Running",
        ["Str_AppsSuffix"] = " apps",

        // Kinds
        ["Str_Kind_Url"] = "URL",
        ["Str_Kind_Script"] = "Script",
        ["Str_Kind_Shortcut"] = "Shortcut",
        ["Str_Kind_StoreApp"] = "Store App",
        ["Str_Kind_Executable"] = "App",
        ["Str_Kind_DesktopApp"] = "Desktop App",

        // MainWindow dynamic messages
        ["Str_Meta_NoHotkey"] = "No hotkey",
        ["Str_Meta_Hotkey"] = "Hotkey {0}",
        ["Str_Meta_Format"] = "{0} apps · Delay {1} ms · {2}",
        ["Str_Status_ModeCreated"] = "Created mode \"{0}\"",
        ["Str_Status_ModeUpdated"] = "Updated mode \"{0}\"",
        ["Str_Status_ModeDeleted"] = "Deleted mode \"{0}\"",
        ["Str_Status_Refreshed"] = "Refreshed running status",
        ["Str_Status_LaunchedSingle"] = "Launched \"{0}\"",
        ["Str_Status_LaunchSingleFailed"] = "Failed to launch \"{0}\": {1}",
        ["Str_Status_RemovedItem"] = "Removed \"{0}\"",
        ["Str_Status_AddedInstalled"] = "Added {1} installed app(s) to \"{0}\"",
        ["Str_Status_AddedToMode"] = "Added {1} app(s) to \"{0}\"",
        ["Str_Status_SkippedDup"] = "skipped {0} duplicate(s)",
        ["Str_Status_SkippedUnsupported"] = "ignored {0} unsupported file(s)",
        ["Str_Status_ReorderedMode"] = "Reordered mode \"{0}\"",
        ["Str_Status_ReorderedItem"] = "Reordered \"{0}\"",
        ["Str_Status_SettingsSaved"] = "Settings saved",
        ["Str_Status_Imported"] = "Imported config ({0} modes)",
        ["Str_Status_LaunchingMode"] = "Launching \"{0}\"...",
        ["Str_Status_SwitchedDark"] = "Switched to Dark Mode",
        ["Str_Status_SwitchedLight"] = "Switched to Light Mode",
        ["Str_Dialog_DeleteMode_Title"] = "Delete Mode",
        ["Str_Dialog_DeleteMode_Msg"] = "Delete mode \"{0}\"?\nYour installed software will not be affected.",
        ["Str_Dialog_SelectModeFirst"] = "Please create and select a mode first.",
        ["Str_FileDialog_AddTitle"] = "Select shortcuts or apps to add",
        ["Str_FileDialog_AddFilter"] = "Supported files (*.lnk;*.exe;*.url;*.bat;*.cmd)|*.lnk;*.exe;*.url;*.bat;*.cmd|All files (*.*)|*.*",

        // LaunchReport
        ["Str_Report_Launched"] = "Launched {0}",
        ["Str_Report_Skipped"] = "skipped {0} running",
        ["Str_Report_Failed"] = "{0} failed",
        ["Str_Report_Empty"] = "No enabled apps in this mode",
        ["Str_Report_Separator"] = ", ",
        ["Str_Tray_SwitchedTitle"] = "Switched: {0}",
        ["Str_Tray_HotkeyConflictTitle"] = "Hotkey Conflict",
        ["Str_Hotkey_PanelFail"] = "Quick panel hotkey ({0}) failed to register — may conflict with another app",
        ["Str_Hotkey_ModeFail"] = "Mode \"{0}\" hotkey ({1}) failed to register — already in use",

        // Tray Menu
        ["Str_Tray_LaunchPrefix"] = "Launch: {0}",
        ["Str_Tray_OpenMain"] = "Open Mode",
        ["Str_Tray_Settings"] = "Settings",
        ["Str_Tray_Exit"] = "Exit",

        // QuickPopupWindow
        ["Str_Quick_Header"] = "Select a Mode to Launch",
        ["Str_Quick_FooterHint"] = "Click any mode to launch immediately",
        ["Str_Quick_OpenMainTooltip"] = "Open Main Window",
        ["Str_Quick_EmptySub"] = "No apps added yet",
        ["Str_Quick_RunningSub"] = "{0} apps · {1} running",
        ["Str_Quick_ReadySub"] = "{0} apps ready",

        // SettingsWindow
        ["Str_Settings_Title"] = "Settings",
        ["Str_Settings_LanguageLabel"] = "Language",
        ["Str_Settings_LangAuto"] = "Follow System",
        ["Str_Settings_LangZh"] = "简体中文",
        ["Str_Settings_LangEn"] = "English",
        ["Str_Settings_PanelHotkeyLabel"] = "Global Hotkey for Quick Switcher",
        ["Str_Settings_DefaultDelayLabel"] = "Default Launch Delay for New Modes (ms)",
        ["Str_Settings_AutoStart"] = "Start with Windows",
        ["Str_Settings_StartupBehaviorLabel"] = "On Startup",
        ["Str_Settings_StartupTray"] = "Minimize silently to system tray",
        ["Str_Settings_StartupQuickCenter"] = "Show Quick Switcher centered",
        ["Str_Settings_StartupMainCenter"] = "Show Main Window centered",
        ["Str_Settings_ConfigSection"] = "Configuration Backup & Migration",
        ["Str_Settings_ImportBtn"] = "Import...",
        ["Str_Settings_ExportBtn"] = "Export...",
        ["Str_Settings_OpenDirBtn"] = "Open Folder",
        ["Str_Settings_SaveBtn"] = "Save Settings",
        ["Str_Settings_ExportTitle"] = "Export Configuration",
        ["Str_Settings_JsonFilter"] = "JSON Config (*.json)|*.json|All files (*.*)|*.*",
        ["Str_Settings_ExportSuccessTitle"] = "Export Successful",
        ["Str_Settings_ExportSuccessMsg"] = "Configuration exported to:\n{0}",
        ["Str_Settings_ExportFailMsg"] = "Failed to export configuration: {0}",
        ["Str_Settings_ImportTitle"] = "Select Configuration to Import",
        ["Str_Settings_ImportFailTitle"] = "Import Failed",
        ["Str_Settings_ImportFailDefault"] = "Could not read the selected config file.",
        ["Str_Settings_ImportConfirmTitle"] = "Confirm Import",
        ["Str_Settings_ImportConfirmMsg"] = "Import {0} mode(s) ({1} apps) and overwrite current config?\nYour current config will be backed up automatically to the backups folder.",
        ["Str_Settings_ImportConfirmBtn"] = "Import & Overwrite",
        ["Str_Settings_ImportSuccessTitle"] = "Import Successful",
        ["Str_Settings_ImportSuccessMsg"] = "Imported {0} mode(s) ({1} apps).",
        ["Str_Settings_ImportBackupHint"] = "\n\nPrevious config backed up to:\n{0}",
        ["Str_Settings_ImportErrorMsg"] = "Error importing configuration: {0}",
        ["Str_Settings_OpenDirFail"] = "Could not open folder: {0}",
        ["Str_Settings_DelayInvalid"] = "Default launch delay must be an integer between 0 and 30000.",
        ["Str_Settings_AutoStartFail"] = "Failed to update Windows startup registry, but other settings were saved.",

        // ModeDialog
        ["Str_ModeDialog_NewTitle"] = "New Mode",
        ["Str_ModeDialog_EditTitle"] = "Edit Mode - {0}",
        ["Str_ModeDialog_NameLabel"] = "Mode Name",
        ["Str_ModeDialog_ColorLabel"] = "Accent Color",
        ["Str_ModeDialog_DelayLabel"] = "Launch Delay Between Apps (ms, 0 = launch simultaneously)",
        ["Str_ModeDialog_HotkeyLabel"] = "Dedicated Global Hotkey (optional, launches this mode directly)",
        ["Str_ModeDialog_NameRequired"] = "Please enter a mode name.",
        ["Str_ModeDialog_DelayInvalid"] = "Launch delay must be an integer between 0 and 30000.",

        // HotkeyCaptureBox
        ["Str_Hotkey_Tooltip"] = "Click and press a key combination (e.g. Alt+M or Ctrl+Alt+1)",
        ["Str_Hotkey_Unbound"] = "Not bound (click to set)",
        ["Str_Hotkey_Listening"] = "Press key combination...",
        ["Str_Hotkey_NeedModifier"] = "Use with Ctrl / Alt / Shift",

        // InstalledAppsDialog
        ["Str_AppsDialog_Title"] = "Add from Installed Apps",
        ["Str_AppsDialog_All"] = "All Apps",
        ["Str_AppsDialog_StoreOnly"] = "Store Apps Only",
        ["Str_AppsDialog_Scanning"] = "Scanning installed apps...",
        ["Str_AppsDialog_Loading"] = "Reading Windows installed apps...",
        ["Str_AppsDialog_AlreadyAdded"] = "Added",
        ["Str_AppsDialog_AddSelected"] = "Add Selected",
        ["Str_AppsDialog_SelectedCount"] = "{0} app(s) selected",
        ["Str_AppsDialog_CountHint"] = "Showing {0} ({1} total installed, {2} Microsoft Store)",

        // Default initial modes
        ["Str_DefaultMode_Game"] = "Gaming",
        ["Str_DefaultMode_Work"] = "Work"
    };

    public static void ApplyLanguage(string? languageCode, ResourceDictionary resources)
    {
        bool useEnglish = ResolveIsEnglish(languageCode);
        IsEnglish = useEnglish;

        var table = useEnglish ? En : Zh;
        foreach (var kv in table)
        {
            resources[kv.Key] = kv.Value;
        }

        LanguageChanged?.Invoke();
    }

    public static bool ResolveIsEnglish(string? languageCode)
    {
        if (string.Equals(languageCode, "en-US", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(languageCode, "zh-CN", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(languageCode, "zh", StringComparison.OrdinalIgnoreCase))
            return false;

        return !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
    }

    public static string T(string key)
    {
        var table = IsEnglish ? En : Zh;
        if (table.TryGetValue(key, out var val))
            return val;
        return Zh.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }
}
