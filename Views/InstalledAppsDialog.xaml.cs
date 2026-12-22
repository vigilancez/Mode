using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ModeSwitcher.Services;

namespace ModeSwitcher.Views;

public partial class InstalledAppsDialog : Window
{
    private readonly HashSet<string> _existingTargets;
    private List<InstalledAppEntry> _allApps = [];

    public List<InstalledAppEntry> SelectedApps { get; private set; } = [];

    public InstalledAppsDialog(HashSet<string> existingTargets)
    {
        InitializeComponent();
        Icon = TrayService.CreateAppIconImageSource();
        _existingTargets = existingTargets;

        Loaded += InstalledAppsDialog_Loaded;
    }

    private void InstalledAppsDialog_Loaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();

        var worker = new Thread(() =>
        {
            var list = InstalledAppsService.EnumerateInstalledApps(_existingTargets);
            Dispatcher.Invoke(() =>
            {
                _allApps = list;
                LoadingText.Visibility = Visibility.Collapsed;
                ApplyFilter();
            });
        });
        worker.SetApartmentState(ApartmentState.STA);
        worker.IsBackground = true;
        worker.Start();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
            ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (_allApps.Count == 0)
            return;

        string query = SearchBox.Text.Trim();
        bool storeOnly = StoreOnlyFilterRadio.IsChecked == true;

        var filtered = _allApps.Where(app =>
        {
            if (storeOnly && !app.IsStoreApp)
                return false;

            if (!string.IsNullOrWhiteSpace(query))
            {
                return app.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || app.AppUserModelId.Contains(query, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        }).ToList();

        AppsListBox.ItemsSource = filtered;
        int storeCount = _allApps.Count(a => a.IsStoreApp);
        CountHintText.Text = $"显示 {filtered.Count} 项（共 {_allApps.Count} 个已安装应用，其中 {storeCount} 个微软商店应用）";
        UpdateSelectionSummary();
    }

    private void AppRow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is System.Windows.Controls.CheckBox)
            return;

        if (sender is FrameworkElement fe && fe.DataContext is InstalledAppEntry entry && !entry.AlreadyInMode)
        {
            entry.IsSelected = !entry.IsSelected;
            UpdateSelectionSummary();
        }
    }

    private void CheckBox_Click(object sender, RoutedEventArgs e)
    {
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        int count = _allApps.Count(a => a.IsSelected && !a.AlreadyInMode);
        SelectedCountText.Text = $"已选择 {count} 个应用";
        ConfirmButton.IsEnabled = count > 0;
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedApps = _allApps.Where(a => a.IsSelected && !a.AlreadyInMode).ToList();
        DialogResult = true;
        Close();
    }
}
