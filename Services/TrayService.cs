using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly Icon _trayIcon;

    public event Action? ToggleQuickPanelRequested;
    public event Action? OpenMainWindowRequested;
    public event Action? OpenSettingsRequested;
    public event Action<ModeProfile>? LaunchModeRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        _trayIcon = CreateAppIcon();
        _menu = new ContextMenuStrip();

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Mode",
            Visible = true,
            ContextMenuStrip = _menu
        };

        _notifyIcon.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleQuickPanelRequested?.Invoke();
            }
        };

        _notifyIcon.DoubleClick += (_, _) => OpenMainWindowRequested?.Invoke();
    }

    public void RebuildMenu(IEnumerable<ModeProfile> modes)
    {
        _menu.Items.Clear();

        var modeList = modes.ToList();
        if (modeList.Count > 0)
        {
            foreach (var mode in modeList)
            {
                var captured = mode;
                var label = string.IsNullOrWhiteSpace(mode.Hotkey)
                    ? LocalizationService.F("Str_Tray_LaunchPrefix", mode.Name)
                    : $"{LocalizationService.F("Str_Tray_LaunchPrefix", mode.Name)}  ({mode.Hotkey})";

                var item = new ToolStripMenuItem(label);
                item.Click += (_, _) => LaunchModeRequested?.Invoke(captured);
                _menu.Items.Add(item);
            }
            _menu.Items.Add(new ToolStripSeparator());
        }

        var openItem = new ToolStripMenuItem(LocalizationService.T("Str_Tray_OpenMain"));
        openItem.Click += (_, _) => OpenMainWindowRequested?.Invoke();
        _menu.Items.Add(openItem);

        var settingsItem = new ToolStripMenuItem(LocalizationService.T("Str_Tray_Settings"));
        settingsItem.Click += (_, _) => OpenSettingsRequested?.Invoke();
        _menu.Items.Add(settingsItem);

        _menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem(LocalizationService.T("Str_Tray_Exit"));
        exitItem.Click += (_, _) => ExitRequested?.Invoke();
        _menu.Items.Add(exitItem);
    }

    public void ShowBalloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
    {
        _notifyIcon.ShowBalloonTip(2500, title, text, icon);
    }

    public static System.Windows.Media.ImageSource CreateAppIconImageSource()
    {
        using var stream = OpenEmbeddedIconStream();
        if (stream is not null)
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var bestFrame = decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
            bestFrame.Freeze();
            return bestFrame;
        }

        using var icon = CreateAppIcon();
        var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
            icon.Handle,
            System.Windows.Int32Rect.Empty,
            BitmapSizeOptions.FromEmptyOptions());
        src.Freeze();
        return src;
    }

    public static Icon CreateAppIcon()
    {
        using var stream = OpenEmbeddedIconStream();
        if (stream is not null)
        {
            return new Icon(stream, new Size(32, 32));
        }

        return SystemIcons.Application;
    }

    private static Stream? OpenEmbeddedIconStream()
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream("ModeSwitcher.Assets.app.ico");
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _trayIcon.Dispose();
    }
}
