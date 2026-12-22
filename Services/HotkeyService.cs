using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public class HotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;

    private HwndSource? _hwndSource;
    private readonly Dictionary<int, Action> _callbacks = [];
    private int _nextId = 1000;

    public void Initialize()
    {
        if (_hwndSource is not null)
            return;

        var parameters = new HwndSourceParameters("ModeSwitcherHotkeySink")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };
        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
    }

    public List<string> RegisterFromConfig(AppConfig config, Action onTogglePanel, Action<ModeProfile> onLaunchMode)
    {
        Initialize();
        UnregisterAll();

        var failures = new List<string>();

        if (!string.IsNullOrWhiteSpace(config.PanelHotkey))
        {
            if (!RegisterHotkey(config.PanelHotkey, onTogglePanel))
            {
                failures.Add(LocalizationService.F("Str_Hotkey_PanelFail", config.PanelHotkey));
            }
        }

        foreach (var mode in config.Modes)
        {
            if (string.IsNullOrWhiteSpace(mode.Hotkey))
                continue;

            var capturedMode = mode;
            if (!RegisterHotkey(mode.Hotkey, () => onLaunchMode(capturedMode)))
            {
                failures.Add(LocalizationService.F("Str_Hotkey_ModeFail", mode.Name, mode.Hotkey));
            }
        }

        return failures;
    }

    public bool RegisterHotkey(string hotkeyText, Action callback)
    {
        if (_hwndSource is null || !TryParse(hotkeyText, out var modifiers, out var vk))
            return false;

        int id = _nextId++;
        if (!RegisterHotKey(_hwndSource.Handle, id, modifiers | MOD_NOREPEAT, vk))
            return false;

        _callbacks[id] = callback;
        return true;
    }

    public void UnregisterAll()
    {
        if (_hwndSource is null)
            return;

        foreach (var id in _callbacks.Keys)
        {
            UnregisterHotKey(_hwndSource.Handle, id);
        }
        _callbacks.Clear();
    }

    public static bool TryParse(string? hotkeyText, out uint modifiers, out uint virtualKey)
    {
        modifiers = 0;
        virtualKey = 0;

        if (string.IsNullOrWhiteSpace(hotkeyText))
            return false;

        var parts = hotkeyText.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return false;

        Key? mainKey = null;

        foreach (var part in parts)
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= MOD_CONTROL;
                    break;
                case "ALT":
                    modifiers |= MOD_ALT;
                    break;
                case "SHIFT":
                    modifiers |= MOD_SHIFT;
                    break;
                case "WIN":
                case "WINDOWS":
                    modifiers |= MOD_WIN;
                    break;
                default:
                    if (TryParseKeyToken(part, out var parsedKey))
                    {
                        mainKey = parsedKey;
                    }
                    else
                    {
                        return false;
                    }
                    break;
            }
        }

        if (mainKey is null)
            return false;

        virtualKey = (uint)KeyInterop.VirtualKeyFromKey(mainKey.Value);
        return virtualKey != 0;
    }

    public static string Format(ModifierKeys mods, Key key)
    {
        var tokens = new List<string>();
        if (mods.HasFlag(ModifierKeys.Control)) tokens.Add("Ctrl");
        if (mods.HasFlag(ModifierKeys.Alt)) tokens.Add("Alt");
        if (mods.HasFlag(ModifierKeys.Shift)) tokens.Add("Shift");
        if (mods.HasFlag(ModifierKeys.Windows)) tokens.Add("Win");

        tokens.Add(FormatKeyToken(key));
        return string.Join("+", tokens);
    }

    private static bool TryParseKeyToken(string token, out Key key)
    {
        if (token.Length == 1 && char.IsDigit(token[0]))
        {
            return Enum.TryParse("D" + token, true, out key);
        }

        return Enum.TryParse(token, true, out key);
    }

    private static string FormatKeyToken(Key key)
    {
        if (key >= Key.D0 && key <= Key.D9)
            return ((int)(key - Key.D0)).ToString();

        return key.ToString();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (_callbacks.TryGetValue(id, out var action))
            {
                handled = true;
                action.Invoke();
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource?.Dispose();
        _hwndSource = null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
