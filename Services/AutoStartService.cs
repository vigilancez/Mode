using Microsoft.Win32;

namespace ModeSwitcher.Services;

public static class AutoStartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppValueName = "Mode";
    private const string LegacyValueName = "ModeSwitcher";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var val = key?.GetValue(AppValueName) as string;
            if (!string.IsNullOrWhiteSpace(val))
                return true;

            var legacyVal = key?.GetValue(LegacyValueName) as string;
            return !string.IsNullOrWhiteSpace(legacyVal);
        }
        catch
        {
            return false;
        }
    }

    public static void MigrateLegacyEntryIfNeeded()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key is null)
                return;

            var legacyVal = key.GetValue(LegacyValueName) as string;
            if (!string.IsNullOrWhiteSpace(legacyVal))
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                {
                    key.SetValue(AppValueName, $"\"{exePath}\" --autostart");
                }
                key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry migration errors
        }
    }

    public static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key is null)
                return false;

            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);

            if (enabled)
            {
                var exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                    return false;

                key.SetValue(AppValueName, $"\"{exePath}\" --autostart");
            }
            else
            {
                key.DeleteValue(AppValueName, throwOnMissingValue: false);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
