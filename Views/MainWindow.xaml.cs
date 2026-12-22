using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ModeSwitcher.Helpers;
using ModeSwitcher.Models;
using ModeSwitcher.Services;

namespace ModeSwitcher.Views;

public partial class MainWindow : Window
{
    private readonly App _app;
    private readonly ObservableCollection<ModeProfile> _modes;
    private ModeProfile? _selectedMode;
    private bool _allowClose;

    // Internal drag-to-reorder state (right software list)
    private System.Windows.Point _itemDragStartPoint;
    private LaunchItem? _draggingItem;
    private InsertionAdorner? _itemInsertionAdorner;
    private ListBoxItem? _itemAdornedContainer;

    // Internal drag-to-reorder & file-drop state (left mode list)
    private System.Windows.Point _modeDragStartPoint;
    private ModeProfile? _draggingMode;
    private InsertionAdorner? _modeInsertionAdorner;
    private ListBoxItem? _modeAdornedContainer;
    private DropTargetAdorner? _modeFileDropAdorner;
    private ListBoxItem? _modeFileDropContainer;

    public MainWindow(App app, ObservableCollection<ModeProfile> modes)
    {
        InitializeComponent();
        Icon = TrayService.CreateAppIconImageSource();
        _app = app;
        _modes = modes;

        ModesListBox.ItemsSource = _modes;
        UpdateThemeIcon(_app.IsDarkTheme);
        if (_modes.Count > 0)
        {
            ModesListBox.SelectedIndex = 0;
        }
        else
        {
            UpdateRightPane();
        }
    }

    public void AllowActualClose() => _allowClose = true;

    public void SetStatus(string message)
    {
        Dispatcher.Invoke(() => StatusText.Text = message);
    }

    public void ResetSelectionAfterReload()
    {
        if (_modes.Count > 0)
        {
            ModesListBox.SelectedIndex = 0;
            _selectedMode = ModesListBox.SelectedItem as ModeProfile;
        }
        else
        {
            ModesListBox.SelectedIndex = -1;
            _selectedMode = null;
        }
        UpdateRightPane();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
            return;

        e.Cancel = true;
        Hide();
    }

    private void ModesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedMode = ModesListBox.SelectedItem as ModeProfile;
        UpdateRightPane();
    }

    public void RefreshLocalizedText()
    {
        UpdateThemeIcon(_app.IsDarkTheme);
        UpdateRightPane();
        // Force ItemKindLabelConverter re-evaluation on visible items
        if (_selectedMode is not null)
        {
            ItemsListBox.ItemsSource = null;
            ItemsListBox.ItemsSource = _selectedMode.Items;
        }
    }

    private void UpdateRightPane()
    {
        if (_selectedMode is null)
        {
            ModeHeaderCard.Visibility = Visibility.Collapsed;
            ItemsListBox.ItemsSource = null;
            EmptyStateBorder.Visibility = Visibility.Collapsed;
            return;
        }

        ModeHeaderCard.Visibility = Visibility.Visible;
        ModeTitleText.Text = _selectedMode.Name;

        try
        {
            ModeAccentBar.Background = (SolidColorBrush)new BrushConverter().ConvertFromString(_selectedMode.AccentColor)!;
        }
        catch
        {
            ModeAccentBar.Background = (System.Windows.Media.Brush)FindResource("AccentBrush");
        }

        string hotkeyLabel = string.IsNullOrWhiteSpace(_selectedMode.Hotkey)
            ? LocalizationService.T("Str_Meta_NoHotkey")
            : LocalizationService.F("Str_Meta_Hotkey", _selectedMode.Hotkey);
        ModeMetaText.Text = LocalizationService.F("Str_Meta_Format", _selectedMode.Items.Count, _selectedMode.LaunchDelayMs, hotkeyLabel);

        ItemsListBox.ItemsSource = _selectedMode.Items;
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        if (_selectedMode is null)
        {
            EmptyStateBorder.Visibility = Visibility.Collapsed;
            return;
        }

        bool isEmpty = _selectedMode.Items.Count == 0;
        EmptyStateBorder.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        ItemsListBox.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AddMode_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ModeDialog(null, _app.Config.DefaultLaunchDelayMs) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            var newMode = new ModeProfile
            {
                Name = dialog.ModeName,
                AccentColor = dialog.SelectedColor,
                LaunchDelayMs = dialog.LaunchDelayMs,
                Hotkey = dialog.ModeHotkey
            };

            _modes.Add(newMode);
            ModesListBox.SelectedItem = newMode;
            _app.SaveAndRefreshAll();
            SetStatus(LocalizationService.F("Str_Status_ModeCreated", newMode.Name));
        }
    }

    private void EditMode_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
            return;

        var dialog = new ModeDialog(_selectedMode, _app.Config.DefaultLaunchDelayMs) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _selectedMode.Name = dialog.ModeName;
            _selectedMode.AccentColor = dialog.SelectedColor;
            _selectedMode.LaunchDelayMs = dialog.LaunchDelayMs;
            _selectedMode.Hotkey = dialog.ModeHotkey;

            UpdateRightPane();
            _app.SaveAndRefreshAll();
            SetStatus(LocalizationService.F("Str_Status_ModeUpdated", _selectedMode.Name));
        }
    }

    private void DeleteMode_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
            return;

        if (!AppDialog.Confirm(
            this,
            LocalizationService.T("Str_Dialog_DeleteMode_Title"),
            LocalizationService.F("Str_Dialog_DeleteMode_Msg", _selectedMode.Name),
            confirmText: LocalizationService.T("Str_Delete"),
            isDanger: true))
            return;

        var name = _selectedMode.Name;
        int index = _modes.IndexOf(_selectedMode);
        _modes.Remove(_selectedMode);

        if (_modes.Count > 0)
        {
            ModesListBox.SelectedIndex = Math.Min(index, _modes.Count - 1);
        }
        else
        {
            _selectedMode = null;
            UpdateRightPane();
        }

        _app.SaveAndRefreshAll();
        SetStatus(LocalizationService.F("Str_Status_ModeDeleted", name));
    }

    private async void LaunchCurrentMode_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
            return;

        LaunchModeButton.IsEnabled = false;
        try
        {
            await _app.LaunchModeAsync(_selectedMode, showTrayBalloon: false);
            UpdateRightPane();
        }
        finally
        {
            LaunchModeButton.IsEnabled = true;
        }
    }

    private async void LaunchModeFromSidebar_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement fe && fe.Tag is ModeProfile mode)
        {
            fe.IsEnabled = false;
            try
            {
                await _app.LaunchModeAsync(mode, showTrayBalloon: false);
                if (ReferenceEquals(mode, _selectedMode))
                    UpdateRightPane();
            }
            finally
            {
                fe.IsEnabled = true;
            }
        }
    }

    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Tip"), LocalizationService.T("Str_Dialog_SelectModeFirst"));
            return;
        }

        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = LocalizationService.T("Str_FileDialog_AddTitle"),
            Filter = LocalizationService.T("Str_FileDialog_AddFilter"),
            Multiselect = true,
            DereferenceLinks = false
        };

        if (dlg.ShowDialog(this) == true)
        {
            AddFilesToSelectedMode(dlg.FileNames);
        }
    }

    private void AddInstalledApps_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
        {
            AppDialog.ShowInfo(this, LocalizationService.T("Str_Tip"), LocalizationService.T("Str_Dialog_SelectModeFirst"));
            return;
        }

        var existingTargets = new HashSet<string>(
            _selectedMode.Items.Select(i => i.TargetPath),
            StringComparer.OrdinalIgnoreCase);

        var dlg = new InstalledAppsDialog(existingTargets) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.SelectedApps.Count > 0)
        {
            var snapshot = _app.Engine.CaptureRunningProcesses();
            int added = 0;

            foreach (var entry in dlg.SelectedApps)
            {
                if (existingTargets.Contains(entry.AppUserModelId))
                    continue;

                var item = InstalledAppsService.CreateLaunchItem(entry);
                item.IsRunning = _app.Engine.IsItemRunning(item, snapshot);
                _selectedMode.Items.Add(item);
                existingTargets.Add(entry.AppUserModelId);
                added++;
            }

            if (added > 0)
            {
                UpdateRightPane();
                _app.SaveConfigOnly();
                SetStatus(LocalizationService.F("Str_Status_AddedInstalled", _selectedMode.Name, added));
            }
        }
    }

    private void RefreshRunning_Click(object sender, RoutedEventArgs e)
    {
        _app.Engine.RefreshRunningStates(_modes);
        SetStatus(LocalizationService.T("Str_Status_Refreshed"));
    }

    private void ShowQuickPanel_Click(object sender, RoutedEventArgs e)
    {
        _app.ToggleQuickPanel();
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        _app.OpenSettings(this);
    }

    private void ToggleTheme_Click(object sender, RoutedEventArgs e)
    {
        _app.ToggleTheme();
    }

    public void UpdateThemeIcon(bool isDark)
    {
        SunIcon.Visibility = isDark ? Visibility.Visible : Visibility.Collapsed;
        MoonIcon.Visibility = isDark ? Visibility.Collapsed : Visibility.Visible;
        ThemeToggleButton.ToolTip = LocalizationService.T(isDark ? "Str_Tooltip_SwitchToLight" : "Str_Tooltip_SwitchToDark");
    }

    private void ItemOptionChanged_Click(object sender, RoutedEventArgs e)
    {
        _app.SaveConfigOnly();
    }

    private void LaunchSingleItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is LaunchItem item)
        {
            try
            {
                _app.Engine.StartSingleItem(item);
                SetStatus(LocalizationService.F("Str_Status_LaunchedSingle", item.DisplayName));
            }
            catch (Exception ex)
            {
                SetStatus(LocalizationService.F("Str_Status_LaunchSingleFailed", item.DisplayName, ex.Message));
            }
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMode is null)
            return;

        if (sender is FrameworkElement fe && fe.Tag is LaunchItem item)
        {
            _selectedMode.Items.Remove(item);
            UpdateRightPane();
            _app.SaveConfigOnly();
            SetStatus(LocalizationService.F("Str_Status_RemovedItem", item.DisplayName));
        }
    }

    private void AddFilesToSelectedMode(IEnumerable<string> filePaths)
    {
        if (_selectedMode is null)
            return;

        AddFilesToMode(_selectedMode, filePaths);
    }

    private void AddFilesToMode(ModeProfile targetMode, IEnumerable<string> filePaths)
    {
        int added = 0;
        int skippedUnsupported = 0;
        int skippedDuplicate = 0;

        var snapshot = _app.Engine.CaptureRunningProcesses();

        foreach (var path in filePaths)
        {
            if (!ShortcutResolver.IsSupportedFile(path))
            {
                skippedUnsupported++;
                continue;
            }

            var resolved = ShortcutResolver.ResolveFromFile(path);
            if (resolved is null)
            {
                skippedUnsupported++;
                continue;
            }

            bool exists = targetMode.Items.Any(existing =>
                string.Equals(existing.TargetPath, resolved.TargetPath, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.Arguments, resolved.Arguments, StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                skippedDuplicate++;
                continue;
            }

            resolved.IsRunning = _app.Engine.IsItemRunning(resolved, snapshot);
            targetMode.Items.Add(resolved);
            added++;
        }

        if (added > 0)
        {
            if (ReferenceEquals(targetMode, _selectedMode))
            {
                UpdateRightPane();
            }
            _app.SaveConfigOnly();
        }

        var msgs = new List<string>();
        if (added > 0) msgs.Add(LocalizationService.F("Str_Status_AddedToMode", targetMode.Name, added));
        if (skippedDuplicate > 0) msgs.Add(LocalizationService.F("Str_Status_SkippedDup", skippedDuplicate));
        if (skippedUnsupported > 0) msgs.Add(LocalizationService.F("Str_Status_SkippedUnsupported", skippedUnsupported));
        if (msgs.Count > 0) SetStatus(string.Join(LocalizationService.T("Str_Report_Separator"), msgs));
    }

    // --- External File Drag & Drop ---

    private void RightPane_DragEnter(object sender, System.Windows.DragEventArgs e)
    {
        if (_selectedMode is not null && e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
            DragOverlayBorder.Visibility = Visibility.Visible;
        }
        else if (!e.Data.GetDataPresent(typeof(LaunchItem)))
        {
            e.Effects = System.Windows.DragDropEffects.None;
        }
    }

    private void RightPane_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (_selectedMode is not null && e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
            DragOverlayBorder.Visibility = Visibility.Visible;
            e.Handled = true;
        }
    }

    private void RightPane_DragLeave(object sender, System.Windows.DragEventArgs e)
    {
        var pos = e.GetPosition(RightContentGrid);
        if (pos.X <= 0 || pos.Y <= 0 || pos.X >= RightContentGrid.ActualWidth || pos.Y >= RightContentGrid.ActualHeight)
        {
            DragOverlayBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void RightPane_Drop(object sender, System.Windows.DragEventArgs e)
    {
        DragOverlayBorder.Visibility = Visibility.Collapsed;
        if (_selectedMode is null)
            return;

        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files)
            {
                AddFilesToSelectedMode(files);
            }
            e.Handled = true;
        }
    }

    // --- Left Mode List Reorder & External File Drop ---

    private void ModesListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<System.Windows.Controls.Primitives.ButtonBase>(e.OriginalSource as DependencyObject) is not null)
        {
            _draggingMode = null;
            return;
        }

        _modeDragStartPoint = e.GetPosition(ModesListBox);
        var container = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        _draggingMode = container?.DataContext as ModeProfile;
    }

    private void ModesListBox_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggingMode is null)
            return;

        var currentPos = e.GetPosition(ModesListBox);
        var diff = _modeDragStartPoint - currentPos;

        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            var modeToMove = _draggingMode;
            _draggingMode = null;
            try
            {
                DragDrop.DoDragDrop(ModesListBox, new System.Windows.DataObject(typeof(ModeProfile), modeToMove), System.Windows.DragDropEffects.Move);
            }
            finally
            {
                ClearModeAdorners();
            }
        }
    }

    private void ModesListBox_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(ModeProfile)))
        {
            ClearModeFileDropAdorner();
            e.Effects = System.Windows.DragDropEffects.Move;
            e.Handled = true;

            var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
            if (targetContainer is null && _modes.Count > 0)
            {
                targetContainer = ModesListBox.ItemContainerGenerator.ContainerFromIndex(_modes.Count - 1) as ListBoxItem;
                if (targetContainer is not null)
                {
                    ShowModeInsertionAdorner(targetContainer, insertAfter: true);
                }
                return;
            }

            if (targetContainer is not null)
            {
                var pos = e.GetPosition(targetContainer);
                bool insertAfter = pos.Y > targetContainer.ActualHeight / 2.0;
                ShowModeInsertionAdorner(targetContainer, insertAfter);
            }
            return;
        }

        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            ClearModeInsertionAdorner();
            var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
            if (targetContainer is not null)
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
                ShowModeFileDropAdorner(targetContainer);
            }
            else
            {
                e.Effects = System.Windows.DragDropEffects.None;
                ClearModeFileDropAdorner();
            }
            e.Handled = true;
        }
    }

    private void ModesListBox_DragLeave(object sender, System.Windows.DragEventArgs e)
    {
        var pos = e.GetPosition(ModesListBox);
        if (pos.X <= 0 || pos.Y <= 0 || pos.X >= ModesListBox.ActualWidth || pos.Y >= ModesListBox.ActualHeight)
        {
            ClearModeAdorners();
        }
    }

    private void ModesListBox_Drop(object sender, System.Windows.DragEventArgs e)
    {
        try
        {
            if (e.Data.GetDataPresent(typeof(ModeProfile)))
            {
                var dragged = e.Data.GetData(typeof(ModeProfile)) as ModeProfile;
                if (dragged is null || _modes.Count < 2)
                    return;

                int oldIdx = _modes.IndexOf(dragged);
                if (oldIdx < 0)
                    return;

                var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
                int targetIdx;
                if (targetContainer?.DataContext is ModeProfile targetMode)
                {
                    int hoveredIdx = _modes.IndexOf(targetMode);
                    bool insertAfter = e.GetPosition(targetContainer).Y > targetContainer.ActualHeight / 2.0;
                    targetIdx = insertAfter ? hoveredIdx + 1 : hoveredIdx;
                }
                else
                {
                    targetIdx = _modes.Count;
                }

                if (oldIdx < targetIdx)
                    targetIdx--;

                targetIdx = Math.Clamp(targetIdx, 0, _modes.Count - 1);
                if (oldIdx != targetIdx)
                {
                    _modes.Move(oldIdx, targetIdx);
                    ModesListBox.SelectedItem = dragged;
                    _app.SaveAndRefreshAll();
                    SetStatus(LocalizationService.F("Str_Status_ReorderedMode", dragged.Name));
                }
                e.Handled = true;
                return;
            }

            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
                if (targetContainer?.DataContext is ModeProfile targetMode &&
                    e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files)
                {
                    AddFilesToMode(targetMode, files);
                }
                e.Handled = true;
            }
        }
        finally
        {
            ClearModeAdorners();
        }
    }

    private void ShowModeInsertionAdorner(ListBoxItem container, bool insertAfter)
    {
        if (ReferenceEquals(_modeAdornedContainer, container) && _modeInsertionAdorner is not null)
        {
            _modeInsertionAdorner.InsertAfter = insertAfter;
            return;
        }

        ClearModeInsertionAdorner();
        _modeAdornedContainer = container;
        _modeInsertionAdorner = new InsertionAdorner(container, insertAfter);
    }

    private void ShowModeFileDropAdorner(ListBoxItem container)
    {
        if (ReferenceEquals(_modeFileDropContainer, container) && _modeFileDropAdorner is not null)
            return;

        ClearModeFileDropAdorner();
        _modeFileDropContainer = container;
        _modeFileDropAdorner = new DropTargetAdorner(container);
    }

    private void ClearModeInsertionAdorner()
    {
        _modeInsertionAdorner?.Detach();
        _modeInsertionAdorner = null;
        _modeAdornedContainer = null;
    }

    private void ClearModeFileDropAdorner()
    {
        _modeFileDropAdorner?.Detach();
        _modeFileDropAdorner = null;
        _modeFileDropContainer = null;
    }

    private void ClearModeAdorners()
    {
        ClearModeInsertionAdorner();
        ClearModeFileDropAdorner();
    }

    // --- Internal List Reorder Drag & Drop (Right Software List) ---

    private void ItemsListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<System.Windows.Controls.Primitives.ButtonBase>(e.OriginalSource as DependencyObject) is not null)
        {
            _draggingItem = null;
            return;
        }

        _itemDragStartPoint = e.GetPosition(ItemsListBox);
        var container = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        _draggingItem = container?.DataContext as LaunchItem;
    }

    private void ItemsListBox_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggingItem is null)
            return;

        var currentPos = e.GetPosition(ItemsListBox);
        var diff = _itemDragStartPoint - currentPos;

        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            var itemToMove = _draggingItem;
            _draggingItem = null;
            try
            {
                DragDrop.DoDragDrop(ItemsListBox, new System.Windows.DataObject(typeof(LaunchItem), itemToMove), System.Windows.DragDropEffects.Move);
            }
            finally
            {
                ClearItemInsertionAdorner();
            }
        }
    }

    private void ItemsListBox_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(LaunchItem)))
        {
            e.Effects = System.Windows.DragDropEffects.Move;
            e.Handled = true;

            var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
            if (targetContainer is null && _selectedMode is not null && _selectedMode.Items.Count > 0)
            {
                targetContainer = ItemsListBox.ItemContainerGenerator.ContainerFromIndex(_selectedMode.Items.Count - 1) as ListBoxItem;
                if (targetContainer is not null)
                {
                    ShowItemInsertionAdorner(targetContainer, insertAfter: true);
                }
                return;
            }

            if (targetContainer is not null)
            {
                var pos = e.GetPosition(targetContainer);
                bool insertAfter = pos.Y > targetContainer.ActualHeight / 2.0;
                ShowItemInsertionAdorner(targetContainer, insertAfter);
            }
        }
    }

    private void ItemsListBox_DragLeave(object sender, System.Windows.DragEventArgs e)
    {
        var pos = e.GetPosition(ItemsListBox);
        if (pos.X <= 0 || pos.Y <= 0 || pos.X >= ItemsListBox.ActualWidth || pos.Y >= ItemsListBox.ActualHeight)
        {
            ClearItemInsertionAdorner();
        }
    }

    private void ItemsListBox_Drop(object sender, System.Windows.DragEventArgs e)
    {
        try
        {
            if (_selectedMode is null)
                return;

            if (e.Data.GetDataPresent(typeof(LaunchItem)))
            {
                var dragged = e.Data.GetData(typeof(LaunchItem)) as LaunchItem;
                if (dragged is null || _selectedMode.Items.Count < 2)
                    return;

                int oldIdx = _selectedMode.Items.IndexOf(dragged);
                if (oldIdx < 0)
                    return;

                var targetContainer = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
                int targetIdx;
                if (targetContainer?.DataContext is LaunchItem targetItem)
                {
                    int hoveredIdx = _selectedMode.Items.IndexOf(targetItem);
                    bool insertAfter = e.GetPosition(targetContainer).Y > targetContainer.ActualHeight / 2.0;
                    targetIdx = insertAfter ? hoveredIdx + 1 : hoveredIdx;
                }
                else
                {
                    targetIdx = _selectedMode.Items.Count;
                }

                if (oldIdx < targetIdx)
                    targetIdx--;

                targetIdx = Math.Clamp(targetIdx, 0, _selectedMode.Items.Count - 1);
                if (oldIdx != targetIdx)
                {
                    _selectedMode.Items.Move(oldIdx, targetIdx);
                    _app.SaveConfigOnly();
                    SetStatus(LocalizationService.F("Str_Status_ReorderedItem", dragged.DisplayName));
                }
                e.Handled = true;
            }
        }
        finally
        {
            ClearItemInsertionAdorner();
        }
    }

    private void ShowItemInsertionAdorner(ListBoxItem container, bool insertAfter)
    {
        if (ReferenceEquals(_itemAdornedContainer, container) && _itemInsertionAdorner is not null)
        {
            _itemInsertionAdorner.InsertAfter = insertAfter;
            return;
        }

        ClearItemInsertionAdorner();
        _itemAdornedContainer = container;
        _itemInsertionAdorner = new InsertionAdorner(container, insertAfter);
    }

    private void ClearItemInsertionAdorner()
    {
        _itemInsertionAdorner?.Detach();
        _itemInsertionAdorner = null;
        _itemAdornedContainer = null;
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T matched)
                return matched;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
