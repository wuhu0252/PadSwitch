using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using PadSwitch.App.Dialogs;
using PadSwitch.App.Services;
using PadSwitch.Core;
using Forms = System.Windows.Forms;

namespace PadSwitch.App;

public partial class MainWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _memoryTimer;
    private bool _updatingControls;
    private bool _allowClose;
    private bool _closeRequestPending;

    // 由设备列表 DataTemplate 绑定；刷新列表时会自动使用当前语言。
    public string NotMouseText => _app.Localizer["NotMouse"];
    public string RestoreDeviceText => _app.Localizer["RestoreDevice"];

    public MainWindow(App app)
    {
        _app = app;
        InitializeComponent();

        _memoryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _memoryTimer.Tick += (_, _) => UpdateMemory();
        _memoryTimer.Start();

        ApplyLanguage();
        RefreshState();
    }

    public void RefreshState()
    {
        if (!IsInitialized)
        {
            return;
        }

        _updatingControls = true;
        try
        {
            var controller = _app.Controller;
            var localizer = _app.Localizer;
            var hasError = controller.LastError is not null;

            StatusText.Text = localizer[hasError ? "Error" : controller.IsPaused ? "Paused" : "Running"];
            StatusDot.Fill = (System.Windows.Media.Brush)FindResource(
                hasError ? "DangerBrush" : controller.IsPaused ? "WarningBrush" : "SuccessBrush");
            PauseButtonText.Text = localizer[controller.IsPaused ? "Resume" : "Pause"];
            PauseGlyph.Text = controller.IsPaused ? "\uE768" : "\uE769";

            TouchpadValue.Text = localizer[controller.TouchpadEnabled ? "Enabled" : "Disabled"];
            TouchpadValue.Foreground = (System.Windows.Media.Brush)FindResource(
                controller.TouchpadEnabled ? "SuccessBrush" : "WarningBrush");
            MouseCountValue.Text = string.Format(localizer["MouseCountFormat"], controller.Mice.Count);
            MouseList.ItemsSource = controller.Mice;
            NoMouseText.Visibility = controller.Mice.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            ErrorPanel.Visibility = hasError ? Visibility.Visible : Visibility.Collapsed;
            ErrorText.Text = controller.LastError ?? string.Empty;

            StartupCheckBox.IsChecked = controller.Settings.StartWithWindows;
            NotificationsCheckBox.IsChecked = controller.Settings.NotificationsEnabled;
            var ignoredDevices = controller.Settings.IgnoredMouseDevices ?? [];
            IgnoredDevicesValue.Text = ignoredDevices.Count == 0
                ? localizer["NoIgnoredDevices"]
                : string.Format(
                    localizer["IgnoredDevicesCount"],
                    ignoredDevices.Count,
                    string.Join("、", ignoredDevices.Select(device => device.Name)));
            IgnoredDevicesList.ItemsSource = ignoredDevices.ToList();
            RestoreIgnoredButton.IsEnabled = ignoredDevices.Count > 0;
            SelectByTag(LanguageComboBox, controller.Settings.Language);
            SelectByTag(ThemeComboBox, controller.Settings.Theme);
            SelectByTag(CloseBehaviorComboBox, controller.Settings.CloseBehavior);
            LogLocationValue.Text = _app.Logger.LogDirectory;
            UpdateMemory();
        }
        finally
        {
            _updatingControls = false;
        }
    }

    public void ApplyLanguage()
    {
        var wasUpdating = _updatingControls;
        _updatingControls = true;
        try
        {
            var text = _app.Localizer;
            AppNameText.Text = text["AppName"];
            SubtitleText.Text = text["Subtitle"];
            OverviewTab.Header = text["Overview"];
            SettingsTab.Header = text["Settings"];
            AboutTab.Header = text["About"];
            TouchpadLabel.Text = text["Touchpad"];
            MouseCountLabel.Text = text["ExternalMice"];
            MemoryLabel.Text = text["Memory"];
            ConnectedDevicesHeading.Text = text["ConnectedDevices"];
            NoMouseText.Text = text["NoMouse"];
            StartupLabel.Text = text["Startup"];
            StartupHint.Text = text["StartupHint"];
            NotificationsLabel.Text = text["Notifications"];
            NotificationsHint.Text = text["NotificationsHint"];
            LanguageLabel.Text = text["Language"];
            ThemeLabel.Text = text["Theme"];
            CloseActionLabel.Text = text["CloseAction"];
            IgnoredDevicesLabel.Text = text["IgnoredDevices"];
            RestoreIgnoredButton.Content = text["RestoreAll"];
            LogLocationLabel.Text = text["LogLocation"];
            ChangeLogButton.Content = text["Change"];
            ExportLogButton.Content = text["Export"];
            VersionText.Text = text["Version"];
            AuthorText.Text = text["Author"];
            LicenseText.Text = text["License"];
            SourceText.Text = text["SourcePending"];
            PrivacyText.Text = text["Privacy"];
            UninstallButton.Content = text["Uninstall"];

            ResetComboBox(LanguageComboBox,
                (AppLanguage.Chinese, text["Chinese"]),
                (AppLanguage.English, text["English"]));
            ResetComboBox(ThemeComboBox,
                (AppTheme.System, text["SystemTheme"]),
                (AppTheme.Light, text["LightTheme"]),
                (AppTheme.Dark, text["DarkTheme"]));
            ResetComboBox(CloseBehaviorComboBox,
                (CloseBehavior.Ask, text["Ask"]),
                (CloseBehavior.HideToTray, text["HideToTray"]),
                (CloseBehavior.Exit, text["Exit"]));
        }
        finally
        {
            _updatingControls = wasUpdating;
        }

        RefreshState();
        MouseList.Items.Refresh();
        IgnoredDevicesList.Items.Refresh();
    }

    public void AllowClose()
    {
        _allowClose = true;
        Close();
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (_app.Controller.IsPaused)
        {
            _app.Controller.Resume();
        }
        else
        {
            _app.Controller.Pause();
        }
    }

    private void StartupCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (!_updatingControls)
        {
            _app.SetStartupEnabled(StartupCheckBox.IsChecked == true);
        }
    }

    private void NotificationsCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (!_updatingControls)
        {
            _app.Controller.Settings.NotificationsEnabled = NotificationsCheckBox.IsChecked == true;
            _app.Controller.SaveSettings();
        }
    }

    private void NotMouseButton_Click(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (sender is not System.Windows.Controls.Button { DataContext: MouseDevice device })
        {
            return;
        }

        var dialog = new ActionDialog(
            _app.Localizer["NotMouseTitle"],
            string.Format(_app.Localizer["NotMouseMessage"], device.Name),
            _app.Localizer["Cancel"],
            _app.Localizer["IgnoreDevice"])
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true)
        {
            _app.Controller.IgnoreMouseDevice(device);
        }
    }

    private void RestoreIgnoredButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        var dialog = new ActionDialog(
            _app.Localizer["RestoreIgnoredTitle"],
            _app.Localizer["RestoreIgnoredMessage"],
            _app.Localizer["Cancel"],
            _app.Localizer["RestoreAll"])
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true)
        {
            _app.Controller.RestoreIgnoredMouseDevices();
        }
    }

    private void RestoreOneIgnoredButton_Click(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (sender is not System.Windows.Controls.Button { DataContext: IgnoredMouseDevice device })
        {
            return;
        }

        var dialog = new ActionDialog(
            _app.Localizer["RestoreIgnoredTitle"],
            string.Format(_app.Localizer["RestoreOneIgnoredMessage"], device.Name),
            _app.Localizer["Cancel"],
            _app.Localizer["RestoreDevice"])
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true)
        {
            _app.Controller.RestoreIgnoredMouseDevice(device);
        }
    }

    private void LanguageComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (!_updatingControls && LanguageComboBox.SelectedValue is AppLanguage language)
        {
            _app.SetLanguage(language);
        }
    }

    private void ThemeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (!_updatingControls && ThemeComboBox.SelectedValue is AppTheme theme)
        {
            _app.SetTheme(theme);
        }
    }

    private void CloseBehaviorComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (!_updatingControls && CloseBehaviorComboBox.SelectedValue is CloseBehavior behavior)
        {
            _app.Controller.Settings.CloseBehavior = behavior;
            _app.Controller.SaveSettings();
        }
    }

    private void ChangeLogButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = _app.Localizer["LogLocation"],
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };
        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            _app.ChangeLogRoot(dialog.SelectedPath);
        }
    }

    private void ExportLogButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = _app.Localizer["Export"],
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };
        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            var path = _app.Logger.Export(dialog.SelectedPath);
            _app.ShowInformation(string.Format(_app.Localizer["LogExported"], path), this);
        }
    }

    private void UninstallButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        _app.RequestCleanupAndDelete(this);
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _ = sender;
        if (_allowClose)
        {
            return;
        }

        // WPF 不允许在 Closing 事件尚未返回时再次 ShowDialog 或 Close 当前窗口。
        // 先取消原始关闭，再把用户选择流程排到 Dispatcher 下一轮；确认后 AllowClose
        // 会发起一次新的、不会重入的 Close。
        e.Cancel = true;
        if (_closeRequestPending)
        {
            return;
        }

        _closeRequestPending = true;
        _ = Dispatcher.BeginInvoke(() =>
        {
            _closeRequestPending = false;
            if (!_allowClose && IsVisible)
            {
                _app.RequestDashboardClose(this);
            }
        }, DispatcherPriority.Normal);
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        _memoryTimer.Stop();
        _app.DashboardClosed(this);
    }

    private void UpdateMemory()
    {
        using var process = Process.GetCurrentProcess();
        MemoryValue.Text = $"{process.WorkingSet64 / 1024d / 1024d:F1} MB";
    }

    private static void ResetComboBox<T>(System.Windows.Controls.ComboBox comboBox, params (T Value, string Text)[] entries)
        where T : struct, Enum
    {
        var selected = comboBox.SelectedValue;
        comboBox.DisplayMemberPath = "Text";
        comboBox.SelectedValuePath = "Value";
        comboBox.ItemsSource = entries.Select(entry => new { entry.Value, entry.Text }).ToList();
        comboBox.SelectedValue = selected;
    }

    private static void SelectByTag<T>(System.Windows.Controls.ComboBox comboBox, T value)
        where T : struct, Enum => comboBox.SelectedValue = value;
}
