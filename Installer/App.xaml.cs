using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ModeSetup;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplyPalette();

        bool isUninstall = e.Args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase));
        var win = new SetupWindow(isUninstall);
        MainWindow = win;
        win.Show();
    }

    private void ApplyPalette()
    {
        bool dark = true;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int v)
                dark = v == 0;
        }
        catch { }

        SetBrush("AppBgBrush", dark ? "#18181B" : "#F3F4F6");
        SetBrush("CardBgBrush", dark ? "#242429" : "#FFFFFF");
        SetBrush("BorderSubtleBrush", dark ? "#383842" : "#D8DDE6");
        SetBrush("TextPrimaryBrush", dark ? "#F4F4F5" : "#111827");
        SetBrush("TextSecondaryBrush", dark ? "#A1A1AA" : "#6B7280");
        SetBrush("AccentBrush", "#3B82F6");
        SetBrush("DangerBrush", "#EF4444");
    }

    private void SetBrush(string key, string hex)
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        Resources[key] = brush;
    }
}
