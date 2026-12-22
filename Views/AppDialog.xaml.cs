using System.Windows;
using System.Windows.Input;

namespace ModeSwitcher.Views;

public partial class AppDialog : Window
{
    private AppDialog(string title, string message, string confirmText, bool showCancel, bool isDanger)
    {
        InitializeComponent();

        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
        CancelButton.Content = Services.LocalizationService.T("Str_Cancel");
        CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;

        ConfirmButton.Background = (System.Windows.Media.Brush)FindResource(isDanger ? "DangerBrush" : "AccentBrush");
    }

    public static bool Confirm(Window? owner, string title, string message, string? confirmText = null, bool isDanger = false)
    {
        var dlg = new AppDialog(title, message, confirmText ?? Services.LocalizationService.T("Str_Ok"), showCancel: true, isDanger: isDanger);
        if (owner is not null && owner.IsVisible)
            dlg.Owner = owner;
        else
            dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        return dlg.ShowDialog() == true;
    }

    public static void ShowInfo(Window? owner, string title, string message, string? okText = null)
    {
        var dlg = new AppDialog(title, message, okText ?? Services.LocalizationService.T("Str_GotIt"), showCancel: false, isDanger: false);
        if (owner is not null && owner.IsVisible)
            dlg.Owner = owner;
        else
            dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        dlg.ShowDialog();
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            e.Handled = true;
        }
    }
}
