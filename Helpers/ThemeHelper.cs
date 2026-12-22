using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ModeSwitcher.Helpers;

public static class ThemeHelper
{
    public static bool IsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            if (val is int intVal)
                return intVal == 0;
        }
        catch
        {
            // Default to dark theme if registry read fails
        }
        return true;
    }

    public static void ApplyPalette(ResourceDictionary resources, bool? overrideDark = null)
    {
        bool dark = overrideDark ?? IsDarkMode();

        SetBrush(resources, "AppBgBrush", dark ? "#18181B" : "#F3F4F6");
        SetBrush(resources, "SidebarBgBrush", dark ? "#202024" : "#EAECEF");
        SetBrush(resources, "CardBgBrush", dark ? "#27272C" : "#FFFFFF");
        SetBrush(resources, "CardHoverBrush", dark ? "#303037" : "#F8FAFC");
        SetBrush(resources, "CardSelectedBrush", dark ? "#323746" : "#E0ECFF");
        SetBrush(resources, "InputBgBrush", dark ? "#1E1E22" : "#FFFFFF");
        SetBrush(resources, "BorderSubtleBrush", dark ? "#383842" : "#D8DDE6");
        SetBrush(resources, "TextPrimaryBrush", dark ? "#F4F4F5" : "#111827");
        SetBrush(resources, "TextSecondaryBrush", dark ? "#A1A1AA" : "#6B7280");
        SetBrush(resources, "AccentBrush", "#3B82F6");
        SetBrush(resources, "AccentHoverBrush", "#2563EB");
        SetBrush(resources, "DangerBrush", "#EF4444");
        SetBrush(resources, "DangerBgBrush", dark ? "#3B181C" : "#FEE2E2");
        SetBrush(resources, "AmberBrush", "#F59E0B");
        SetBrush(resources, "AmberBgBrush", dark ? "#3B2C12" : "#FEF3C7");
        SetBrush(resources, "RunningBgBrush", dark ? "#143524" : "#DCFCE7");
        SetBrush(resources, "RunningFgBrush", dark ? "#4ADE80" : "#15803D");
        SetBrush(resources, "BadgeBgBrush", dark ? "#33333D" : "#E5E7EB");
        SetBrush(resources, "DropZoneBgBrush", dark ? "#1F222A" : "#EFF6FF");
    }

    private static void SetBrush(ResourceDictionary resources, string key, string hex)
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }
}
