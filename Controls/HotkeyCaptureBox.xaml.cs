using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ModeSwitcher.Services;

namespace ModeSwitcher.Controls;

public partial class HotkeyCaptureBox : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty HotkeyProperty =
        DependencyProperty.Register(
            nameof(Hotkey),
            typeof(string),
            typeof(HotkeyCaptureBox),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnHotkeyChanged));

    public string Hotkey
    {
        get => (string)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    public HotkeyCaptureBox()
    {
        InitializeComponent();
        RefreshDisplay();
    }

    private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyCaptureBox box)
            box.RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        InputBox.Text = string.IsNullOrWhiteSpace(Hotkey) ? HotkeyServiceUnbound() : Hotkey;
    }

    private static string HotkeyServiceUnbound() => LocalizationService.T("Str_Hotkey_Unbound");

    private void InputBox_GotFocus(object sender, RoutedEventArgs e)
    {
        InputBox.Text = string.IsNullOrWhiteSpace(Hotkey) ? LocalizationService.T("Str_Hotkey_Listening") : Hotkey;
    }

    private void InputBox_LostFocus(object sender, RoutedEventArgs e)
    {
        RefreshDisplay();
    }

    private void InputBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            Keyboard.ClearFocus();
            return;
        }

        if (key == Key.Back || key == Key.Delete)
        {
            Hotkey = "";
            RefreshDisplay();
            return;
        }

        if (key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin)
        {
            return;
        }

        var mods = Keyboard.Modifiers;
        bool isFunctionKey = key >= Key.F1 && key <= Key.F24;
        if (mods == ModifierKeys.None && !isFunctionKey)
        {
            InputBox.Text = LocalizationService.T("Str_Hotkey_NeedModifier");
            return;
        }

        Hotkey = HotkeyService.Format(mods, key);
        RefreshDisplay();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        Hotkey = "";
        RefreshDisplay();
    }
}
