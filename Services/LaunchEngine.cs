using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public record LaunchReport(
    string ModeName,
    int LaunchedCount,
    int SkippedCount,
    List<(string Name, string Error)> FailedItems)
{
    public string ToSummary()
    {
        var parts = new List<string>();
        if (LaunchedCount > 0) parts.Add(LocalizationService.F("Str_Report_Launched", LaunchedCount));
        if (SkippedCount > 0) parts.Add(LocalizationService.F("Str_Report_Skipped", SkippedCount));
        if (FailedItems.Count > 0) parts.Add(LocalizationService.F("Str_Report_Failed", FailedItems.Count));
        return parts.Count == 0
            ? LocalizationService.T("Str_Report_Empty")
            : string.Join(LocalizationService.T("Str_Report_Separator"), parts);
    }
}

public class RunningProcessSnapshot
{
    public HashSet<string> FullPaths { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ProcessNames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> PackageFamilyNames { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public class LaunchEngine
{
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    public RunningProcessSnapshot CaptureRunningProcesses()
    {
        var snapshot = new RunningProcessSnapshot();

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(proc.ProcessName))
                {
                    snapshot.ProcessNames.Add(proc.ProcessName);
                }

                var (path, pkgFamily) = TryGetProcessInfo(proc.Id);
                if (!string.IsNullOrWhiteSpace(path))
                {
                    snapshot.FullPaths.Add(path);
                }
                if (!string.IsNullOrWhiteSpace(pkgFamily))
                {
                    snapshot.PackageFamilyNames.Add(pkgFamily);
                }
            }
            catch
            {
                // Ignore system/inaccessible processes
            }
            finally
            {
                proc.Dispose();
            }
        }

        return snapshot;
    }

    public bool IsItemRunning(LaunchItem item, RunningProcessSnapshot snapshot)
    {
        if (item.Kind is LaunchItemKind.UrlShortcut or LaunchItemKind.Script)
            return false;

        if (item.Kind == LaunchItemKind.StoreApp)
        {
            var pkgFamily = InstalledAppsService.TryGetPackageFamilyName(item.TargetPath);
            if (!string.IsNullOrWhiteSpace(pkgFamily))
            {
                return snapshot.PackageFamilyNames.Contains(pkgFamily);
            }
            // Fallback for desktop apps added from AppsFolder whose AUMID ends with .exe
            if (item.TargetPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                var exeName = Path.GetFileNameWithoutExtension(item.TargetPath);
                return !string.IsNullOrWhiteSpace(exeName) && snapshot.ProcessNames.Contains(exeName);
            }
            return false;
        }

        var candidate = !string.IsNullOrWhiteSpace(item.TargetPath) ? item.TargetPath : item.SourcePath;
        if (string.IsNullOrWhiteSpace(candidate))
            return false;

        if (!candidate.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            var normalized = Path.GetFullPath(candidate);
            if (snapshot.FullPaths.Contains(normalized))
                return true;
        }
        catch
        {
            // Ignore invalid path characters
        }

        var procName = Path.GetFileNameWithoutExtension(candidate);
        if (!string.IsNullOrWhiteSpace(procName) && snapshot.ProcessNames.Contains(procName))
            return true;

        return false;
    }

    public void RefreshRunningStates(IEnumerable<ModeProfile> modes)
    {
        var snapshot = CaptureRunningProcesses();
        foreach (var mode in modes)
        {
            foreach (var item in mode.Items)
            {
                item.IsRunning = IsItemRunning(item, snapshot);
            }
        }
    }

    public async Task<LaunchReport> LaunchModeAsync(ModeProfile mode, CancellationToken ct = default)
    {
        var snapshot = CaptureRunningProcesses();
        int launched = 0;
        int skipped = 0;
        var failed = new List<(string Name, string Error)>();

        var enabledItems = mode.Items.Where(i => i.IsEnabled).ToList();

        for (int idx = 0; idx < enabledItems.Count; idx++)
        {
            ct.ThrowIfCancellationRequested();
            var item = enabledItems[idx];

            if (IsItemRunning(item, snapshot))
            {
                skipped++;
                item.IsRunning = true;
                continue;
            }

            try
            {
                StartSingleItem(item);
                launched++;
                item.IsRunning = item.Kind is LaunchItemKind.Executable or LaunchItemKind.Shortcut or LaunchItemKind.StoreApp;

                if (mode.LaunchDelayMs > 0 && idx < enabledItems.Count - 1)
                {
                    await Task.Delay(mode.LaunchDelayMs, ct);
                }
            }
            catch (Exception ex)
            {
                failed.Add((item.DisplayName, ex.Message));
            }
        }

        return new LaunchReport(mode.Name, launched, skipped, failed);
    }

    public void StartSingleItem(LaunchItem item)
    {
        if (item.Kind == LaunchItemKind.StoreApp && !string.IsNullOrWhiteSpace(item.TargetPath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $@"shell:AppsFolder\{item.TargetPath}",
                UseShellExecute = true
            });
            return;
        }

        var fileToStart = !string.IsNullOrWhiteSpace(item.TargetPath) ? item.TargetPath : item.SourcePath;

        if (item.Kind == LaunchItemKind.UrlShortcut && !string.IsNullOrWhiteSpace(item.TargetPath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = item.TargetPath,
                UseShellExecute = true
            });
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName = fileToStart,
            Arguments = item.Arguments ?? "",
            UseShellExecute = true
        };

        if (!string.IsNullOrWhiteSpace(item.WorkingDirectory) && Directory.Exists(item.WorkingDirectory))
        {
            psi.WorkingDirectory = item.WorkingDirectory;
        }
        else if (File.Exists(fileToStart))
        {
            psi.WorkingDirectory = Path.GetDirectoryName(fileToStart) ?? "";
        }

        if (item.RunAsAdmin)
        {
            psi.Verb = "runas";
        }

        Process.Start(psi);
    }

    private static (string? Path, string? PackageFamilyName) TryGetProcessInfo(int processId)
    {
        IntPtr handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (handle == IntPtr.Zero)
            return (null, null);

        try
        {
            string? exePath = null;
            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            if (QueryFullProcessImageName(handle, 0, sb, ref size))
            {
                exePath = sb.ToString(0, size);
            }

            string? pkgFamily = null;
            uint pkgLen = 256;
            var pkgSb = new StringBuilder((int)pkgLen);
            if (GetPackageFamilyName(handle, ref pkgLen, pkgSb) == 0 && pkgLen > 1)
            {
                pkgFamily = pkgSb.ToString();
            }

            return (exePath, pkgFamily);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPackageFamilyName(IntPtr hProcess, ref uint packageFamilyNameLength, StringBuilder packageFamilyName);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);
}
