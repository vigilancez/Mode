using System.Diagnostics;
using System.IO;
using System.Windows;
using ModeSwitcher.Models;
using ModeSwitcher.Services;

namespace ModeSwitcher.Views;

public partial class SettingsWindow : Window
{
    private readonly App _app;
    private readonly AppConfig _config;
    private readonly ConfigService _configService;

    public SettingsWindow(App app, AppConfig config, ConfigService configService)
    {
        InitializeComponent();
        Icon = TrayService.CreateAppIconImageSource();
        _app = app;
        _config = config;
        _configService = configService;

        RefreshFields();
    }

    private void RefreshFields()
    {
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

    private void ExportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "导出配置文件",
            Filter = "JSON 配置文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            FileName = $"Mode_配置_{DateTime.Now:yyyyMMdd}.json",
            DefaultExt = ".json"
        };

        if (dlg.ShowDialog(this) != true)
            return;

        try
        {
            _app.SaveConfigOnly();
            _configService.ExportToFile(_config, dlg.FileName);
            AppDialog.ShowInfo(this, "导出成功", $"配置已成功导出至：\n{dlg.FileName}");
        }
        catch (Exception ex)
        {
            AppDialog.ShowInfo(this, "错误", $"导出配置失败：{ex.Message}");
        }
    }

    private void ImportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择要导入的配置文件",
            Filter = "JSON 配置文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            Multiselect = false
        };

        if (dlg.ShowDialog(this) != true)
            return;

        var (imported, error) = _configService.ReadFromFile(dlg.FileName);
        if (imported is null)
        {
            AppDialog.ShowInfo(this, "导入失败", error ?? "无法读取所选配置文件。");
            return;
        }

        int modeCount = imported.Modes.Count;
        int itemCount = imported.Modes.Sum(m => m.Items.Count);

        if (!AppDialog.Confirm(
            this,
            "确认导入配置",
            $"即将导入 {modeCount} 个模式（共 {itemCount} 个软件）并覆盖当前配置。\n覆盖前会自动将当前配置备份到 backups 目录，确定继续吗？",
            confirmText: "导入并覆盖"))
            return;

        try
        {
            var backupPath = _configService.CreateBackup();
            _app.ApplyImportedConfig(imported);
            RefreshFields();

            var backupHint = string.IsNullOrWhiteSpace(backupPath)
                ? ""
                : $"\n\n旧配置已自动备份至：\n{backupPath}";
            AppDialog.ShowInfo(
                this,
                "导入成功",
                $"配置导入成功，已加载 {modeCount} 个模式（共 {itemCount} 个软件）。{backupHint}");
        }
        catch (Exception ex)
        {
            AppDialog.ShowInfo(this, "错误", $"导入配置时发生错误：{ex.Message}");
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
            AppDialog.ShowInfo(this, "错误", $"无法打开目录：{ex.Message}");
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(DefaultDelayBox.Text.Trim(), out var delay) || delay < 0 || delay > 30000)
        {
            AppDialog.ShowInfo(this, "提示", "默认启动间隔请输入 0 到 30000 之间的整数。");
            DefaultDelayBox.Focus();
            return;
        }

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
            AppDialog.ShowInfo(this, "提示", "写入开机自启注册表失败，但其他设置已保存。");
        }

        DialogResult = true;
        Close();
    }
}
