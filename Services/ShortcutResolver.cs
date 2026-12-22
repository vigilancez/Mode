using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public static class ShortcutResolver
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".lnk", ".exe", ".url", ".bat", ".cmd"
    };

    private static readonly ConcurrentDictionary<string, ImageSource?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsSupportedFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        var ext = Path.GetExtension(filePath);
        return SupportedExtensions.Contains(ext);
    }

    public static LaunchItem? ResolveFromFile(string filePath)
    {
        if (!IsSupportedFile(filePath))
            return null;

        var fullPath = Path.GetFullPath(filePath);
        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
        var displayName = Path.GetFileNameWithoutExtension(fullPath);

        var item = new LaunchItem
        {
            DisplayName = displayName,
            SourcePath = fullPath,
            TargetPath = fullPath,
            WorkingDirectory = Path.GetDirectoryName(fullPath) ?? ""
        };

        switch (ext)
        {
            case ".lnk":
                item.Kind = LaunchItemKind.Shortcut;
                PopulateFromLnk(fullPath, item);
                break;

            case ".url":
                item.Kind = LaunchItemKind.UrlShortcut;
                PopulateFromUrl(fullPath, item);
                break;

            case ".bat":
            case ".cmd":
                item.Kind = LaunchItemKind.Script;
                break;

            default:
                item.Kind = LaunchItemKind.Executable;
                break;
        }

        item.IconImage = LoadIcon(item);
        return item;
    }

    public static ImageSource? LoadIcon(LaunchItem item)
    {
        if (item.Kind == LaunchItemKind.StoreApp)
        {
            return InstalledAppsService.LoadIconByAumid(item.TargetPath);
        }

        var cacheKey = $"{item.IconLocation}|{item.IconIndex}|{item.TargetPath}|{item.SourcePath}";
        if (IconCache.TryGetValue(cacheKey, out var cached))
            return cached;

        ImageSource? resolved = null;

        if (!string.IsNullOrWhiteSpace(item.IconLocation) && File.Exists(item.IconLocation))
        {
            resolved = ExtractIconFromPath(item.IconLocation, item.IconIndex);
        }

        if (resolved is null && !string.IsNullOrWhiteSpace(item.TargetPath) && File.Exists(item.TargetPath))
        {
            resolved = GetShellIcon(item.TargetPath);
        }

        if (resolved is null && !string.IsNullOrWhiteSpace(item.SourcePath) && File.Exists(item.SourcePath))
        {
            resolved = GetShellIcon(item.SourcePath);
        }

        IconCache[cacheKey] = resolved;
        return resolved;
    }

    private static void PopulateFromLnk(string lnkPath, LaunchItem item)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
                return;

            dynamic? shell = Activator.CreateInstance(shellType);
            if (shell is null)
                return;

            try
            {
                dynamic shortcut = shell.CreateShortcut(lnkPath);
                string target = shortcut.TargetPath ?? "";
                string args = shortcut.Arguments ?? "";
                string workDir = shortcut.WorkingDirectory ?? "";
                string iconLoc = shortcut.IconLocation ?? "";

                if (!string.IsNullOrWhiteSpace(target))
                {
                    item.TargetPath = target;
                }

                item.Arguments = args;
                item.WorkingDirectory = !string.IsNullOrWhiteSpace(workDir)
                    ? workDir
                    : (Path.GetDirectoryName(item.TargetPath) ?? "");

                ParseIconLocation(iconLoc, item);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
        catch
        {
            // Keep sourcePath as fallback if shortcut resolution fails
        }
    }

    private static void PopulateFromUrl(string urlPath, LaunchItem item)
    {
        try
        {
            var lines = File.ReadAllLines(urlPath, Encoding.UTF8);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                {
                    item.TargetPath = line[4..].Trim();
                }
                else if (line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase))
                {
                    item.IconLocation = line[9..].Trim();
                }
                else if (line.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase) &&
                         int.TryParse(line[10..].Trim(), out var idx))
                {
                    item.IconIndex = idx;
                }
            }
        }
        catch
        {
            // Keep fallback values
        }
    }

    private static void ParseIconLocation(string rawIconLocation, LaunchItem item)
    {
        if (string.IsNullOrWhiteSpace(rawIconLocation))
            return;

        var commaIdx = rawIconLocation.LastIndexOf(',');
        if (commaIdx > 0)
        {
            var pathPart = rawIconLocation[..commaIdx].Trim().Trim('"');
            var indexPart = rawIconLocation[(commaIdx + 1)..].Trim();
            if (!string.IsNullOrWhiteSpace(pathPart))
            {
                item.IconLocation = Environment.ExpandEnvironmentVariables(pathPart);
                if (int.TryParse(indexPart, out var parsedIdx))
                    item.IconIndex = parsedIdx;
            }
        }
        else
        {
            item.IconLocation = Environment.ExpandEnvironmentVariables(rawIconLocation.Trim().Trim('"'));
        }
    }

    private static ImageSource? ExtractIconFromPath(string filePath, int iconIndex)
    {
        IntPtr[] large = new IntPtr[1];
        uint count = ExtractIconEx(filePath, iconIndex, large, null, 1);
        if (count == 0 || large[0] == IntPtr.Zero)
            return GetShellIcon(filePath);

        try
        {
            return HIconToImageSource(large[0]);
        }
        finally
        {
            DestroyIcon(large[0]);
        }
    }

    private static ImageSource? GetShellIcon(string filePath)
    {
        var shfi = new SHFILEINFO();
        const uint flags = SHGFI_ICON | SHGFI_LARGEICON;
        var res = SHGetFileInfo(filePath, 0, ref shfi, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
        if (res == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
            return null;

        try
        {
            return HIconToImageSource(shfi.hIcon);
        }
        finally
        {
            DestroyIcon(shfi.hIcon);
        }
    }

    private static ImageSource? HIconToImageSource(IntPtr hIcon)
    {
        try
        {
            var src = Imaging.CreateBitmapSourceFromHIcon(
                hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch
        {
            return null;
        }
    }

    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_LARGEICON = 0x000000000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(
        string pszPath,
        uint dwFileAttributes,
        ref SHFILEINFO psfi,
        uint cbFileInfo,
        uint uFlags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(
        string lpszFile,
        int nIconIndex,
        IntPtr[]? phiconLarge,
        IntPtr[]? phiconSmall,
        uint nIcons);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
