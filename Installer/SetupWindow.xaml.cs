using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ModeSetup;

public partial class SetupWindow : Window
{
    private const string AppName = "Mode";
    private const string AppVersion = "1.1";
    private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Mode";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static readonly bool IsEn = !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
    private static string L(string zh, string en) => IsEn ? en : zh;

    private bool _installed;
    private string _installedExePath = "";

    public SetupWindow(bool isUninstall)
    {
        InitializeComponent();
        LoadBrandIcon();

        var localPrograms = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            AppName);
        InstallPathBox.Text = localPrograms;

        ApplyLocalizedLabels(isUninstall);
    }

    private void ApplyLocalizedLabels(bool isUninstall)
    {
        if (isUninstall)
        {
            Title = L("卸载 Mode", "Uninstall Mode");
            HeaderTitle.Text = L("卸载 Mode", "Uninstall Mode");
            HeaderSubtitle.Text = L("移除应用程序与系统快捷方式", "Remove application files and shortcuts");
            InstallPanel.Visibility = Visibility.Collapsed;
            UninstallPanel.Visibility = Visibility.Visible;
            RemoveConfigCheck.Content = L("同时删除个人模式配置与备份（%AppData%\\Mode）", "Also delete personal modes & backups (%AppData%\\Mode)");
            UninstallButton.Content = L("确认卸载", "Uninstall");
        }
        else
        {
            Title = L("安装 Mode", "Install Mode");
            HeaderTitle.Text = L("安装 Mode", "Install Mode");
            HeaderSubtitle.Text = L($"轻量级 Windows 软件模式一键启动工具 · v{AppVersion}", $"Lightweight Windows App Mode Launcher · v{AppVersion}");
            DesktopShortcutCheck.Content = L("创建桌面快捷方式", "Create Desktop shortcut");
            StartMenuShortcutCheck.Content = L("创建开始菜单快捷方式", "Create Start Menu shortcut");
            LaunchAfterCheck.Content = L("安装完成后立即启动 Mode", "Launch Mode after installation");
            InstallButton.Content = L("立即安装", "Install");
            CancelButton.Content = L("取消", "Cancel");
        }
    }

    private void LoadBrandIcon()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ModeSetup.app.ico");
            if (stream is null) return;
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
            frame.Freeze();
            Icon = frame;
            BrandIcon.Source = frame;
        }
        catch { }
    }

    private void BrowsePath_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择 Mode 的安装目录",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(InstallPathBox.Text) ? InstallPathBox.Text : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };

        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            var chosen = dlg.SelectedPath;
            if (!chosen.EndsWith(AppName, StringComparison.OrdinalIgnoreCase))
                chosen = Path.Combine(chosen, AppName);
            InstallPathBox.Text = chosen;
        }
    }

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_installed)
        {
            if (LaunchAfterCheck.IsChecked == true && File.Exists(_installedExePath))
            {
                Process.Start(new ProcessStartInfo { FileName = _installedExePath, UseShellExecute = true });
            }
            Close();
            return;
        }

        var installDir = InstallPathBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(installDir))
        {
            ShowStatus("请选择有效的安装路径。");
            return;
        }

        InstallButton.IsEnabled = false;
        try
        {
            ShowStatus("正在关闭运行中的 Mode 进程...");
            StopRunningModeProcesses();

            Directory.CreateDirectory(installDir);
            var targetExe = Path.Combine(installDir, "Mode.exe");
            var uninstallerExe = Path.Combine(installDir, "Uninstall.exe");

            ShowStatus("正在写入程序文件...");
            using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("ModeSetup.payload.Mode.exe"))
            {
                if (payload is null)
                    throw new InvalidOperationException("安装包内缺少 Mode.exe 载荷文件。");

                using var fs = File.Create(targetExe);
                payload.CopyTo(fs);
            }

            var currentSetupPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(currentSetupPath) &&
                !string.Equals(Path.GetFullPath(currentSetupPath), Path.GetFullPath(uninstallerExe), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(currentSetupPath, uninstallerExe, overwrite: true);
            }

            if (DesktopShortcutCheck.IsChecked == true)
            {
                var desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Mode.lnk");
                CreateShortcut(desktopLnk, targetExe, installDir, "Mode - 软件模式切换器");
            }

            if (StartMenuShortcutCheck.IsChecked == true)
            {
                var startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Mode.lnk");
                CreateShortcut(startMenuLnk, targetExe, installDir, "Mode - 软件模式切换器");
            }

            RegisterUninstallEntry(installDir, targetExe, uninstallerExe);

            _installed = true;
            _installedExePath = targetExe;
            ShowStatus(L($"安装完成！已安装到：{installDir}", $"Installation complete! Installed to: {installDir}"));
            InstallButton.Content = L("完成", "Finish");
            CancelButton.Visibility = Visibility.Collapsed;
            InstallPathBox.IsEnabled = false;
            DesktopShortcutCheck.IsEnabled = false;
            StartMenuShortcutCheck.IsEnabled = false;
        }
        catch (Exception ex)
        {
            ShowStatus($"安装失败：{ex.Message}");
        }
        finally
        {
            InstallButton.IsEnabled = true;
        }
    }

    private void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        UninstallButton.IsEnabled = false;
        try
        {
            UninstallStatusText.Visibility = Visibility.Visible;
            UninstallStatusText.Text = "正在卸载 Mode...";

            StopRunningModeProcesses();

            string? installDir = null;
            using (var key = Registry.CurrentUser.OpenSubKey(UninstallKeyPath, writable: false))
            {
                installDir = key?.GetValue("InstallLocation") as string;
            }
            installDir ??= Path.GetDirectoryName(Environment.ProcessPath);

            // Remove shortcuts
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Mode.lnk"));
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Mode.lnk"));

            // Remove autostart entries
            using (var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true))
            {
                runKey?.DeleteValue("Mode", throwOnMissingValue: false);
                runKey?.DeleteValue("ModeSwitcher", throwOnMissingValue: false);
            }

            // Remove uninstall registry key
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, throwOnMissingSubKey: false);

            // Optional config cleanup
            if (RemoveConfigCheck.IsChecked == true)
            {
                var cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mode");
                if (Directory.Exists(cfgDir))
                    Directory.Delete(cfgDir, recursive: true);
            }

            // Delete Mode.exe immediately and schedule cleanup of install folder after Uninstall.exe exits
            if (!string.IsNullOrWhiteSpace(installDir) && Directory.Exists(installDir))
            {
                TryDeleteFile(Path.Combine(installDir, "Mode.exe"));
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c ping 127.0.0.1 -n 2 > nul & rmdir /s /q \"{installDir}\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                });
            }

            System.Windows.MessageBox.Show(this, L("Mode 已成功卸载。", "Mode has been uninstalled."), L("卸载完成", "Uninstall Complete"), MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            UninstallStatusText.Text = $"卸载时发生错误：{ex.Message}";
            UninstallButton.IsEnabled = true;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowStatus(string text)
    {
        StatusText.Text = text;
        StatusText.Visibility = Visibility.Visible;
    }

    private static void StopRunningModeProcesses()
    {
        foreach (var name in new[] { "Mode", "ModeSwitcher" })
        {
            foreach (var proc in Process.GetProcessesByName(name))
            {
                try
                {
                    proc.Kill(entireProcessTree: true);
                    proc.WaitForExit(2000);
                }
                catch { }
                finally
                {
                    proc.Dispose();
                }
            }
        }
    }

    private static void RegisterUninstallEntry(string installDir, string exePath, string uninstallerExe)
    {
        using var key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath);
        long sizeKb = Math.Max(512, (new FileInfo(exePath).Length + new FileInfo(uninstallerExe).Length) / 1024);

        key.SetValue("DisplayName", AppName);
        key.SetValue("DisplayVersion", AppVersion);
        key.SetValue("Publisher", AppName);
        key.SetValue("InstallLocation", installDir);
        key.SetValue("DisplayIcon", exePath);
        key.SetValue("UninstallString", $"\"{uninstallerExe}\" --uninstall");
        key.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void CreateShortcut(string lnkPath, string targetPath, string workingDir, string description)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;
        dynamic? shell = Activator.CreateInstance(shellType);
        if (shell is null) return;
        try
        {
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDir;
            shortcut.IconLocation = targetPath;
            shortcut.Description = description;
            shortcut.Save();
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch { }
    }
}
