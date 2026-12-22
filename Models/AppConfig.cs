using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace ModeSwitcher.Models;

public class NotifyBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetField<T>(ref T storage, T value, [CallerMemberName] string? propName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
            return false;

        storage = value;
        OnPropertyChanged(propName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }
}

public enum StartupDisplayMode
{
    MinimizedToTray,
    QuickPanelCenter,
    MainWindowCenter
}

public class AppConfig
{
    public int SchemaVersion { get; set; } = 1;
    public string PanelHotkey { get; set; } = "Alt+M";
    public bool StartWithWindows { get; set; } = false;
    public StartupDisplayMode StartupBehavior { get; set; } = StartupDisplayMode.MainWindowCenter;
    public bool? IsDarkTheme { get; set; } = null;
    public string Language { get; set; } = "auto";
    public int DefaultLaunchDelayMs { get; set; } = 300;
    public List<ModeProfile> Modes { get; set; } = [];
}

public class ModeProfile : NotifyBase
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _name = "新模式";
    private string _accentColor = "#3B82F6";
    private int _launchDelayMs = 300;
    private string _hotkey = "";
    private ObservableCollection<LaunchItem> _items = [];

    public string Id
    {
        get => _id;
        set => SetField(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string AccentColor
    {
        get => _accentColor;
        set => SetField(ref _accentColor, value);
    }

    public int LaunchDelayMs
    {
        get => _launchDelayMs;
        set => SetField(ref _launchDelayMs, Math.Max(0, value));
    }

    public string Hotkey
    {
        get => _hotkey;
        set
        {
            if (SetField(ref _hotkey, value))
                OnPropertyChanged(nameof(HasHotkey));
        }
    }

    [JsonIgnore]
    public bool HasHotkey => !string.IsNullOrWhiteSpace(Hotkey);

    public ObservableCollection<LaunchItem> Items
    {
        get => _items;
        set => SetField(ref _items, value);
    }
}

public enum LaunchItemKind
{
    Executable,
    Shortcut,
    UrlShortcut,
    Script,
    StoreApp
}

public class LaunchItem : NotifyBase
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _displayName = "";
    private string _sourcePath = "";
    private string _targetPath = "";
    private string _arguments = "";
    private string _workingDirectory = "";
    private string _iconLocation = "";
    private int _iconIndex = 0;
    private LaunchItemKind _kind = LaunchItemKind.Executable;
    private bool _isEnabled = true;
    private bool _runAsAdmin = false;
    private ImageSource? _iconImage;
    private bool _isRunning;

    public string Id
    {
        get => _id;
        set => SetField(ref _id, value);
    }

    public string DisplayName
    {
        get => _displayName;
        set => SetField(ref _displayName, value);
    }

    /// <summary>原始拖入的文件路径（如 .lnk / .url / .exe / .bat）</summary>
    public string SourcePath
    {
        get => _sourcePath;
        set => SetField(ref _sourcePath, value);
    }

    /// <summary>解析后的实际执行目标（exe 路径、URL 或脚本路径）</summary>
    public string TargetPath
    {
        get => _targetPath;
        set => SetField(ref _targetPath, value);
    }

    public string Arguments
    {
        get => _arguments;
        set => SetField(ref _arguments, value);
    }

    public string WorkingDirectory
    {
        get => _workingDirectory;
        set => SetField(ref _workingDirectory, value);
    }

    public string IconLocation
    {
        get => _iconLocation;
        set => SetField(ref _iconLocation, value);
    }

    public int IconIndex
    {
        get => _iconIndex;
        set => SetField(ref _iconIndex, value);
    }

    public LaunchItemKind Kind
    {
        get => _kind;
        set => SetField(ref _kind, value);
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetField(ref _isEnabled, value);
    }

    public bool RunAsAdmin
    {
        get => _runAsAdmin;
        set => SetField(ref _runAsAdmin, value);
    }

    [JsonIgnore]
    public ImageSource? IconImage
    {
        get => _iconImage;
        set => SetField(ref _iconImage, value);
    }

    [JsonIgnore]
    public bool IsRunning
    {
        get => _isRunning;
        set => SetField(ref _isRunning, value);
    }
}
