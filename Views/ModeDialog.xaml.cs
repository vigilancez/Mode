using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ModeSwitcher.Models;

namespace ModeSwitcher.Views;

public partial class ModeDialog : Window
{
    private static readonly string[] PresetColors =
    [
        "#8B5CF6", // Purple
        "#3B82F6", // Blue
        "#0EA5E9", // Sky
        "#10B981", // Emerald
        "#F59E0B", // Amber
        "#F97316", // Orange
        "#EF4444", // Red
        "#EC4899"  // Pink
    ];

    public string ModeName { get; private set; } = "";
    public string SelectedColor { get; private set; } = "#3B82F6";
    public int LaunchDelayMs { get; private set; } = 300;
    public string ModeHotkey { get; private set; } = "";

    private readonly List<System.Windows.Controls.Button> _swatchButtons = [];

    public ModeDialog(ModeProfile? existing = null, int defaultDelayMs = 300)
    {
        InitializeComponent();
        Icon = Services.TrayService.CreateAppIconImageSource();

        if (existing is not null)
        {
            Title = Services.LocalizationService.F("Str_ModeDialog_EditTitle", existing.Name);
            NameTextBox.Text = existing.Name;
            SelectedColor = string.IsNullOrWhiteSpace(existing.AccentColor) ? PresetColors[0] : existing.AccentColor;
            DelayTextBox.Text = existing.LaunchDelayMs.ToString();
            HotkeyBox.Hotkey = existing.Hotkey;
        }
        else
        {
            Title = Services.LocalizationService.T("Str_ModeDialog_NewTitle");
            SelectedColor = PresetColors[0];
            DelayTextBox.Text = defaultDelayMs.ToString();
        }

        BuildColorSwatches();
        Loaded += (_, _) =>
        {
            NameTextBox.Focus();
            NameTextBox.SelectAll();
        };
    }

    private void BuildColorSwatches()
    {
        ColorSwatchesPanel.Children.Clear();
        _swatchButtons.Clear();

        foreach (var hex in PresetColors)
        {
            var captured = hex;
            var btn = new System.Windows.Controls.Button
            {
                Width = 30,
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0),
                Tag = captured,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = (SolidColorBrush)new BrushConverter().ConvertFromString(captured)!,
                BorderThickness = new Thickness(2.5),
                BorderBrush = System.Windows.Media.Brushes.Transparent
            };

            btn.Click += (_, _) =>
            {
                SelectedColor = captured;
                UpdateSwatchSelection();
            };

            _swatchButtons.Add(btn);
            ColorSwatchesPanel.Children.Add(btn);
        }

        UpdateSwatchSelection();
    }

    private void UpdateSwatchSelection()
    {
        foreach (var btn in _swatchButtons)
        {
            bool isSelected = string.Equals(btn.Tag as string, SelectedColor, StringComparison.OrdinalIgnoreCase);
            btn.BorderBrush = isSelected
                ? (System.Windows.Media.Brush)FindResource("TextPrimaryBrush")
                : System.Windows.Media.Brushes.Transparent;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            AppDialog.ShowInfo(this, Services.LocalizationService.T("Str_Tip"), Services.LocalizationService.T("Str_ModeDialog_NameRequired"));
            NameTextBox.Focus();
            return;
        }

        if (!int.TryParse(DelayTextBox.Text.Trim(), out var delay) || delay < 0 || delay > 30000)
        {
            AppDialog.ShowInfo(this, Services.LocalizationService.T("Str_Tip"), Services.LocalizationService.T("Str_ModeDialog_DelayInvalid"));
            DelayTextBox.Focus();
            return;
        }

        ModeName = name;
        LaunchDelayMs = delay;
        ModeHotkey = HotkeyBox.Hotkey.Trim();

        DialogResult = true;
        Close();
    }
}
