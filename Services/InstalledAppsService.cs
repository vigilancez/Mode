using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public class InstalledAppEntry : NotifyBase
{
    private bool _isSelected;
    private ImageSource? _iconImage;

    public required string DisplayName { get; init; }
    public required string AppUserModelId { get; init; }
    public required bool IsStoreApp { get; init; }
    public bool AlreadyInMode { get; init; }

    public string KindLabel => IsStoreApp
        ? LocalizationService.T("Str_Kind_StoreApp")
        : LocalizationService.T("Str_Kind_DesktopApp");

    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    public ImageSource? IconImage
    {
        get => _iconImage;
        set => SetField(ref _iconImage, value);
    }
}

public static class InstalledAppsService
{
    private static readonly Guid FOLDERID_AppsFolder = new("1e87508d-89c2-42f0-8a7e-645a0f50ca58");
    private static readonly Guid BHID_EnumItems = new("94f60519-2850-4924-aa5a-d15e84868039");
    private static readonly Guid IID_IShellItem = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    private static readonly Guid IID_IEnumShellItems = new("70629033-e363-4a28-a567-0db78006e6d7");
    private static readonly Guid IID_IShellItemImageFactory = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");

    private static readonly ConcurrentDictionary<string, ImageSource?> AumidIconCache = new(StringComparer.OrdinalIgnoreCase);

    public static List<InstalledAppEntry> EnumerateInstalledApps(HashSet<string> existingTargets)
    {
        var results = new List<InstalledAppEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        IntPtr appsFolderPtr = IntPtr.Zero;
        IntPtr enumPtr = IntPtr.Zero;

        try
        {
            int hr = SHGetKnownFolderItem(
                FOLDERID_AppsFolder,
                0,
                IntPtr.Zero,
                IID_IShellItem,
                out appsFolderPtr);

            if (hr != 0 || appsFolderPtr == IntPtr.Zero)
                return results;

            var appsFolder = (IShellItem)Marshal.GetObjectForIUnknown(appsFolderPtr);
            hr = appsFolder.BindToHandler(IntPtr.Zero, BHID_EnumItems, IID_IEnumShellItems, out enumPtr);
            if (hr != 0 || enumPtr == IntPtr.Zero)
                return results;

            var enumerator = (IEnumShellItems)Marshal.GetObjectForIUnknown(enumPtr);

            while (true)
            {
                hr = enumerator.Next(1, out var item, out uint fetched);
                if (hr != 0 || fetched == 0 || item is null)
                    break;

                try
                {
                    item.GetDisplayName(SIGDN.SIGDN_NORMALDISPLAY, out var namePtr);
                    item.GetDisplayName(SIGDN.SIGDN_PARENTRELATIVEPARSING, out var aumidPtr);

                    string name = PtrToStringAndFree(namePtr);
                    string aumid = PtrToStringAndFree(aumidPtr);

                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(aumid))
                        continue;

                    if (!seen.Add(aumid))
                        continue;

                    bool isStore = IsStoreAppAumid(aumid);
                    var icon = ExtractIconFromShellItem(item, aumid);

                    results.Add(new InstalledAppEntry
                    {
                        DisplayName = name,
                        AppUserModelId = aumid,
                        IsStoreApp = isStore,
                        AlreadyInMode = existingTargets.Contains(aumid),
                        IconImage = icon
                    });
                }
                catch
                {
                    // Skip problematic shell items
                }
                finally
                {
                    Marshal.ReleaseComObject(item);
                }
            }
        }
        catch
        {
            // Return whatever was enumerated
        }
        finally
        {
            if (enumPtr != IntPtr.Zero) Marshal.Release(enumPtr);
            if (appsFolderPtr != IntPtr.Zero) Marshal.Release(appsFolderPtr);
        }

        results.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.CurrentCultureIgnoreCase));
        return results;
    }

    public static ImageSource? LoadIconByAumid(string aumid)
    {
        if (string.IsNullOrWhiteSpace(aumid))
            return null;

        if (AumidIconCache.TryGetValue(aumid, out var cached))
            return cached;

        IntPtr factoryPtr = IntPtr.Zero;
        try
        {
            string parsingName = $@"shell:AppsFolder\{aumid}";
            int hr = SHCreateItemFromParsingName(parsingName, IntPtr.Zero, IID_IShellItemImageFactory, out factoryPtr);
            if (hr != 0 || factoryPtr == IntPtr.Zero)
                return null;

            var factory = (IShellItemImageFactory)Marshal.GetObjectForIUnknown(factoryPtr);
            var icon = ExtractBitmapFromFactory(factory);
            AumidIconCache[aumid] = icon;
            return icon;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (factoryPtr != IntPtr.Zero) Marshal.Release(factoryPtr);
        }
    }

    public static LaunchItem CreateLaunchItem(InstalledAppEntry entry)
    {
        return new LaunchItem
        {
            DisplayName = entry.DisplayName,
            SourcePath = $@"shell:AppsFolder\{entry.AppUserModelId}",
            TargetPath = entry.AppUserModelId,
            Kind = LaunchItemKind.StoreApp,
            IsEnabled = true,
            RunAsAdmin = false,
            IconImage = entry.IconImage ?? LoadIconByAumid(entry.AppUserModelId)
        };
    }

    public static bool IsStoreAppAumid(string aumid)
    {
        int bang = aumid.IndexOf('!');
        if (bang <= 0)
            return false;

        string pkgPart = aumid[..bang];
        int underscore = pkgPart.LastIndexOf('_');
        return underscore > 0 && pkgPart.Length - underscore - 1 >= 10;
    }

    public static string? TryGetPackageFamilyName(string aumid)
    {
        int bang = aumid.IndexOf('!');
        if (bang <= 0)
            return null;

        string pkgPart = aumid[..bang];
        int underscore = pkgPart.LastIndexOf('_');
        return underscore > 0 ? pkgPart : null;
    }

    private static ImageSource? ExtractIconFromShellItem(IShellItem item, string aumid)
    {
        if (AumidIconCache.TryGetValue(aumid, out var cached))
            return cached;

        if (item is IShellItemImageFactory factory)
        {
            var icon = ExtractBitmapFromFactory(factory);
            AumidIconCache[aumid] = icon;
            return icon;
        }

        return null;
    }

    private static ImageSource? ExtractBitmapFromFactory(IShellItemImageFactory factory)
    {
        IntPtr hBitmap = IntPtr.Zero;
        try
        {
            var size = new SIZE { cx = 48, cy = 48 };
            int hr = factory.GetImage(size, SIIGBF.SIIGBF_BIGGERSIZEOK, out hBitmap);
            if (hr != 0 || hBitmap == IntPtr.Zero)
                return null;

            var src = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (hBitmap != IntPtr.Zero)
                DeleteObject(hBitmap);
        }
    }

    private static string PtrToStringAndFree(IntPtr ptr)
    {
        if (ptr == IntPtr.Zero)
            return "";
        try
        {
            return Marshal.PtrToStringUni(ptr) ?? "";
        }
        finally
        {
            Marshal.FreeCoTaskMem(ptr);
        }
    }

    private enum SIGDN : uint
    {
        SIGDN_NORMALDISPLAY = 0x00000000,
        SIGDN_PARENTRELATIVEPARSING = 0x80018001
    }

    [Flags]
    private enum SIIGBF : uint
    {
        SIIGBF_BIGGERSIZEOK = 0x00000001
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int cx;
        public int cy;
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    private interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(IntPtr pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid bhid, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
        [PreserveSig]
        int GetParent(out IShellItem ppsi);
        [PreserveSig]
        int GetDisplayName(SIGDN sigdnName, out IntPtr ppszName);
        [PreserveSig]
        int GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
        [PreserveSig]
        int Compare(IShellItem psi, uint hint, out int piOrder);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("70629033-e363-4a28-a567-0db78006e6d7")]
    private interface IEnumShellItems
    {
        [PreserveSig]
        int Next(uint celt, out IShellItem rgelt, out uint pceltFetched);
        [PreserveSig]
        int Skip(uint celt);
        [PreserveSig]
        int Reset();
        [PreserveSig]
        int Clone(out IEnumShellItems ppenum);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", PreserveSig = true)]
    private static extern int SHGetKnownFolderItem(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
        uint dwFlags,
        IntPtr hToken,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        out IntPtr ppv);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(
        string pszPath,
        IntPtr pbc,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        out IntPtr ppv);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);
}
