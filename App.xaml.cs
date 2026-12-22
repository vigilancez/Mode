using System.Collections.ObjectModel;
using System.Threading;
using System.Windows;
using ModeSwitcher.Helpers;
using ModeSwitcher.Models;
using ModeSwitcher.Services;
using ModeSwitcher.Views;

namespace ModeSwitcher;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "Local\\ModeSwitcher_SingleInstance_Mutex";
    private const string ActivateEventName = "Local\\ModeSwitcher_Activate_Event";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _registeredWait;

    public ConfigService ConfigService { get; } = new();
    public LaunchEngine Engine { get; } = new();
    public HotkeyService Hotkeys { get; } = new();
    public TrayService Tray { get; private set; } = null!;
    public AppConfig Config { get; private set; } = null!;
    public ObservableCollection<ModeProfile> Modes { get; private set; } = null!;

    private MainWindow? _mainWindow;
    private QuickPopupWindow? _quickPopup;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ActivateEventName);
                evt.Set();
            }
            catch
            {
                // Ignore if event isn't ready
            }
            Shutdown();
            return;
        }

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            _activateEvent,
            (_, _) => Dispatcher.Invoke(ShowMainWindow),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        AutoStartService.MigrateLegacyEntryIfNeeded();

        Config = ConfigService.Load();
        ApplyLanguage(Config.Language);
        bool initialDark = Config.IsDarkTheme ?? ThemeHelper.IsDarkMode();
        Config.IsDarkTheme = initialDark;
        ApplyTheme(initialDark);

        Modes = new ObservableCollection<ModeProfile>(Config.Modes);

        // Preload native icons for all persisted items
        foreach (var mode in Modes)
        {
            foreach (var item in mode.Items)
            {
                item.IconImage = ShortcutResolver.LoadIcon(item);
            }
        }

        Engine.RefreshRunningStates(Modes);

        Tray = new TrayService();
        Tray.ToggleQuickPanelRequested += () => Dispatcher.Invoke(ToggleQuickPanel);
        Tray.OpenMainWindowRequested += () => Dispatcher.Invoke(ShowMainWindow);
        Tray.OpenSettingsRequested += () => Dispatcher.Invoke(() => OpenSettings(_mainWindow));
        Tray.LaunchModeRequested += mode => Dispatcher.Invoke(() => _ = LaunchModeAsync(mode, showTrayBalloon: true));
        Tray.ExitRequested += () => Dispatcher.Invoke(ExitApplication);

        _quickPopup = new QuickPopupWindow(
            mode => _ = LaunchModeAsync(mode, showTrayBalloon: true),
            ShowMainWindow);

        _mainWindow = new MainWindow(this, Modes);

        RefreshTrayAndHotkeys(notifyFailures: false);

        bool forceMinimized = e.Args.Any(a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
        if (forceMinimized || Config.StartupBehavior == StartupDisplayMode.MinimizedToTray)
        {
            // Stay silently in system tray
        }
        else if (Config.StartupBehavior == StartupDisplayMode.QuickPanelCenter)
        {
            ShowQuickPanelCentered();
        }
        else
        {
            ShowMainWindow();
        }
    }

    public bool IsDarkTheme => Config?.IsDarkTheme ?? ThemeHelper.IsDarkMode();

    public void ApplyLanguage(string? languageCode)
    {
        LocalizationService.ApplyLanguage(languageCode, Resources);
        if (Tray is not null && Modes is not null)
        {
            Tray.RebuildMenu(Modes);
        }
        _mainWindow?.RefreshLocalizedText();
    }

    public void ApplyTheme(bool isDark)
    {
#pragma warning disable WPF0001
        ThemeMode = isDark ? ThemeMode.Dark : ThemeMode.Light;
#pragma warning restore WPF0001
        ThemeHelper.ApplyPalette(Resources, isDark);
    }

    public void ToggleTheme()
    {
        bool nextDark = !IsDarkTheme;
        Config.IsDarkTheme = nextDark;
        ApplyTheme(nextDark);
        SaveConfigOnly();
        _mainWindow?.UpdateThemeIcon(nextDark);
        _mainWindow?.SetStatus(LocalizationService.T(nextDark ? "Str_Status_SwitchedDark" : "Str_Status_SwitchedLight"));
    }

    public void SaveConfigOnly()
    {
        Config.Modes = [.. Modes];
        ConfigService.Save(Config);
    }

    public void SaveAndRefreshAll()
    {
        SaveConfigOnly();
        RefreshTrayAndHotkeys(notifyFailures: true);
    }

    public void RefreshTrayAndHotkeys(bool notifyFailures)
    {
        Tray.RebuildMenu(Modes);
        var failures = Hotkeys.RegisterFromConfig(
            Config,
            onTogglePanel: () => Dispatcher.Invoke(ToggleQuickPanel),
            onLaunchMode: mode => Dispatcher.Invoke(() => _ = LaunchModeAsync(mode, showTrayBalloon: true)));

        if (notifyFailures && failures.Count > 0)
        {
            var msg = string.Join("\n", failures);
            _mainWindow?.SetStatus(failures[0]);
            Tray.ShowBalloon(LocalizationService.T("Str_Tray_HotkeyConflictTitle"), msg, System.Windows.Forms.ToolTipIcon.Warning);
        }
    }

    public void ToggleQuickPanel()
    {
        if (_quickPopup is null)
            return;

        if (_quickPopup.IsVisible || _quickPopup.WasJustClosed)
        {
            _quickPopup.HidePopup();
            return;
        }

        Engine.RefreshRunningStates(Modes);
        _quickPopup.ShowWithModes(Modes, Config.PanelHotkey);
    }

    public void ShowQuickPanelCentered()
    {
        if (_quickPopup is null)
            return;

        Engine.RefreshRunningStates(Modes);
        _quickPopup.ShowWithModes(Modes, Config.PanelHotkey);
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null)
            return;

        Engine.RefreshRunningStates(Modes);
        if (!_mainWindow.IsVisible)
            _mainWindow.Show();

        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;

        _mainWindow.Activate();
    }

    public void OpenSettings(Window? owner)
    {
        var win = new SettingsWindow(this, Config, ConfigService);
        if (owner is not null && owner.IsVisible)
        {
            win.Owner = owner;
        }

        if (win.ShowDialog() == true)
        {
            ApplyLanguage(Config.Language);
            SaveAndRefreshAll();
            _mainWindow?.SetStatus(LocalizationService.T("Str_Status_SettingsSaved"));
        }
    }

    public void ApplyImportedConfig(AppConfig imported)
    {
        Config.PanelHotkey = imported.PanelHotkey;
        Config.DefaultLaunchDelayMs = imported.DefaultLaunchDelayMs;
        Config.StartupBehavior = imported.StartupBehavior;
        if (!string.IsNullOrWhiteSpace(imported.Language))
        {
            Config.Language = imported.Language;
            ApplyLanguage(Config.Language);
        }
        if (imported.IsDarkTheme.HasValue)
        {
            Config.IsDarkTheme = imported.IsDarkTheme;
            ApplyTheme(imported.IsDarkTheme.Value);
            _mainWindow?.UpdateThemeIcon(imported.IsDarkTheme.Value);
        }

        Modes.Clear();
        foreach (var mode in imported.Modes)
        {
            foreach (var item in mode.Items)
            {
                item.IconImage = ShortcutResolver.LoadIcon(item);
            }
            Modes.Add(mode);
        }

        Engine.RefreshRunningStates(Modes);
        SaveAndRefreshAll();
        _mainWindow?.ResetSelectionAfterReload();
        _mainWindow?.SetStatus(LocalizationService.F("Str_Status_Imported", Modes.Count));
    }

    public async Task LaunchModeAsync(ModeProfile mode, bool showTrayBalloon)
    {
        _mainWindow?.SetStatus(LocalizationService.F("Str_Status_LaunchingMode", mode.Name));
        var report = await Engine.LaunchModeAsync(mode);
        var summary = $"{report.ModeName}: {report.ToSummary()}";

        _mainWindow?.SetStatus(summary);

        if (showTrayBalloon)
        {
            var icon = report.FailedItems.Count > 0
                ? System.Windows.Forms.ToolTipIcon.Warning
                : System.Windows.Forms.ToolTipIcon.Info;
            Tray.ShowBalloon(LocalizationService.F("Str_Tray_SwitchedTitle", report.ModeName), report.ToSummary(), icon);
        }
    }

    private void ExitApplication()
    {
        SaveConfigOnly();
        Hotkeys.Dispose();
        Tray.Dispose();
        _quickPopup?.Close();
        if (_mainWindow is not null)
        {
            _mainWindow.AllowActualClose();
            _mainWindow.Close();
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _registeredWait?.Unregister(null);
        _activateEvent?.Dispose();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
