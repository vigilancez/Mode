using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ModeSwitcher.Models;
using ModeSwitcher.Services;

namespace ModeSwitcher.Views;

public partial class SettingsWindow : Window
{
    private readonly App _app;
    private readonly AppConfig _config;
    private readonly ConfigService _configService;
    private readonly string _originalLanguage;
    private bool _initializing = true;

    public SettingsWindow(App app, AppConfig config, ConfigService configService)
    {
        InitializeComponent();
        Icon = TrayService.CreateAppIconImageSource();
        _app = app;
        _config = config;
        _configService = configService;
        _originalLanguage = config.Language;

        RefreshFields();
        _initializing = false;
    }

    private void RefreshFields()
    {
        LanguageCombo.SelectedIndex = _config.Language switch
        {
            "zh-CN" => 1,
            "en-US" => 2,
            _ => 0
        };
        PanelHotkeyBox.Hotkey = _config.PanelHotkey;
        DefaultDelayBox.Text = _config.DefaultLaunchDelayMs.ToString();
        AutoStartCheckBox.IsChecked = AutoStartService.IsEnabled() || _config.StartWithWindows;
        StartupBehaviorCombo.SelectedIndex = _config.StartupBehavior switch
        {
            StartupDisplayMode.MinimizedToTray => 0,
            StartupDisplayMode.QuickPanelCenter => 1,
            _ => 2
        };
        ConfigPathText.Text = _configService.ConfigFilePath;
        ConfigPathText.ToolTip = _configService.ConfigFilePath;
    }

    private string GetSelectedLanguageCode()
    {
        return LanguageCombo.SelectedIndex switch
        {
            1 => "zh-CN",
            2 => "en-US",
            _ => "auto"
        };
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing)
            return;

        // Live preview immediately across the whole app!
        _app.ApplyLanguage(GetSelectedLanguageCode());
    }

    private void ExportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = LocalizationService.T("Str_Settings_ExportTitle"),
            Filter = LocalizationService.T("Str_Settings_JsonFilter"),
            FileName = LocalizationService.IsEnglish
                ? $"Mode_Config_{DateTime.Now:yyyyMMdd}.json"
                : $"Mode_配置_{DateTime.Now:yyyyMMdd}.json",
            DefaultExt = ".json"
        };

        if (dlg.ShowDialog(this) != true)
            return;

        try
        {
            _app.SaveConfigOnly();
            _configService.ExportToFile(_config, dlg.FileName);
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Settings_ExportSuccessTitle"), LocalizationService.F("Str_Settings_ExportSuccessMsg", dlg.FileName));
        }
        catch (Exception ex)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Error"), LocalizationService.F("Str_Settings_ExportFailMsg", ex.Message));
        }
    }

    private void ImportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = LocalizationService.T("Str_Settings_ImportTitle"),
            Filter = LocalizationService.T("Str_Settings_JsonFilter"),
            Multiselect = false
        };

        if (dlg.ShowDialog(this) != true)
            return;

        var (imported, error) = _configService.ReadFromFile(dlg.FileName);
        if (imported is null)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Settings_ImportFailTitle"), error ?? LocalizationService.T("Str_Settings_ImportFailDefault"));
            return;
        }

        int modeCount = imported.Modes.Count;
        int itemCount = imported.Modes.Sum(m => m.Items.Count);

        if (!AppDialog.Confirm(
            this,
            LocalizationService.T("Str_Settings_ImportConfirmTitle"),
            LocalizationService.F("Str_Settings_ImportConfirmMsg", modeCount, itemCount),
            confirmText: LocalizationService.T("Str_Settings_ImportConfirmBtn")))
            return;

        try
        {
            var backupPath = _configService.CreateBackup();
            _app.ApplyImportedConfig(imported);
            _initializing = true;
            RefreshFields();
            _initializing = false;

            var backupHint = string.IsNullOrWhiteSpace(backupPath)
                ? ""
                : LocalizationService.F("Str_Settings_ImportBackupHint", backupPath);
            AppDialog.ShowInfo(
                this,
                LocalizationService.T("Str_Settings_ImportSuccessTitle"),
                LocalizationService.F("Str_Settings_ImportSuccessMsg", modeCount, itemCount) + backupHint);
        }
        catch (Exception ex)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Error"), LocalizationService.F("Str_Settings_ImportErrorMsg", ex.Message));
        }
    }

    private void OpenConfigFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_configService.ConfigDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = _configService.ConfigDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Error"), LocalizationService.F("Str_Settings_OpenDirFail", ex.Message));
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        // Revert live language preview if user cancels
        _app.ApplyLanguage(_originalLanguage);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(DefaultDelayBox.Text.Trim(), out var delay) || delay < 0 || delay > 30000)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Tip"), LocalizationService.T("Str_Settings_DelayInvalid"));
            DefaultDelayBox.Focus();
            return;
        }

        _config.Language = GetSelectedLanguageCode();
        _config.PanelHotkey = PanelHotkeyBox.Hotkey.Trim();
        _config.DefaultLaunchDelayMs = delay;
        _config.StartupBehavior = StartupBehaviorCombo.SelectedIndex switch
        {
            0 => StartupDisplayMode.MinimizedToTray,
            1 => StartupDisplayMode.QuickPanelCenter,
            _ => StartupDisplayMode.MainWindowCenter
        };
        bool wantAutoStart = AutoStartCheckBox.IsChecked == true;
        _config.StartWithWindows = wantAutoStart;

        if (!AutoStartService.SetEnabled(wantAutoStart))
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Tip"), LocalizationService.T("Str_Settings_AutoStartFail"));
        }

        DialogResult = true;
        Close();
    }
}
