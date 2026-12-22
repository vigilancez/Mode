using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ModeSwitcher.Models;

namespace ModeSwitcher.Views;

public class QuickModeCardVm
{
    public required ModeProfile Mode { get; init; }
    public required string Subtitle { get; init; }
}

public partial class QuickPopupWindow : Window
{
    private readonly Action<ModeProfile> _onLaunchMode;
    private readonly Action _onOpenMainWindow;
    private DateTime _lastClosedUtc = DateTime.MinValue;

    public QuickPopupWindow(Action<ModeProfile> onLaunchMode, Action onOpenMainWindow)
    {
        InitializeComponent();
        _onLaunchMode = onLaunchMode;
        _onOpenMainWindow = onOpenMainWindow;
    }

    public bool WasJustClosed => (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 250;

    public void ShowWithModes(IEnumerable<ModeProfile> modes, string panelHotkey)
    {
        HotkeyHintText.Text = string.IsNullOrWhiteSpace(panelHotkey) ? "" : panelHotkey;

        var cards = modes.Select(m =>
        {
            int enabled = m.Items.Count(i => i.IsEnabled);
            int running = m.Items.Count(i => i.IsEnabled && i.IsRunning);
            string sub = enabled == 0
                ? Services.LocalizationService.T("Str_Quick_EmptySub")
                : running > 0
                    ? Services.LocalizationService.F("Str_Quick_RunningSub", enabled, running)
                    : Services.LocalizationService.F("Str_Quick_ReadySub", enabled);
            return new QuickModeCardVm { Mode = m, Subtitle = sub };
        }).ToList();

        ModesItemsControl.ItemsSource = cards;

        // Auto switch to 2 columns when > 6 modes so all modes display cleanly without scrollbars
        int columns = cards.Count > 6 ? 2 : 1;
        Width = columns == 2 ? 560 : 340;
        ModesItemsControl.ItemsPanel = CreateGridPanelTemplate(columns);

        var workHeight = SystemParameters.WorkArea.Height;
        MaxHeight = Math.Max(420, workHeight * 0.88);
        ModesScrollViewer.MaxHeight = Math.Max(300, workHeight * 0.88 - 110);

        Show();
        UpdateLayout();
        CenterOnActiveScreen();
        Activate();
    }

    private static System.Windows.Controls.ItemsPanelTemplate CreateGridPanelTemplate(int columns)
    {
        var factory = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.UniformGrid));
        factory.SetValue(System.Windows.Controls.Primitives.UniformGrid.ColumnsProperty, columns);
        return new System.Windows.Controls.ItemsPanelTemplate(factory);
    }

    private void CenterOnActiveScreen()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
        var waPx = screen.WorkingArea;

        double waLeft = waPx.Left / scaleX;
        double waTop = waPx.Top / scaleY;
        double waWidth = waPx.Width / scaleX;
        double waHeight = waPx.Height / scaleY;

        Left = waLeft + (waWidth - ActualWidth) / 2.0;
        Top = waTop + (waHeight - ActualHeight) / 2.0;
    }

    private void ModeCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is ModeProfile mode)
        {
            HidePopup();
            _onLaunchMode(mode);
        }
    }

    private void OpenManage_Click(object sender, RoutedEventArgs e)
    {
        HidePopup();
        _onOpenMainWindow();
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        HidePopup();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            HidePopup();
            e.Handled = true;
        }
    }

    public void HidePopup()
    {
        if (IsVisible)
        {
            _lastClosedUtc = DateTime.UtcNow;
            Hide();
        }
    }
}
