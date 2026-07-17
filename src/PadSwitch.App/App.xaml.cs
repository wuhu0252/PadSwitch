using System.IO;
using System.Windows;
using PadSwitch.App.Dialogs;
using PadSwitch.App.Services;
using PadSwitch.App.Windows;
using PadSwitch.Core;

namespace PadSwitch.App;

/// <summary>
/// 应用组合根：只在这里创建并连接服务。设备识别、自动化策略、日志与界面保持分层，
/// 便于开源贡献者单独阅读和测试某一部分。
/// </summary>
public partial class App : System.Windows.Application
{
    private SingleInstanceManager? _singleInstance;
    private WindowsEventWindow? _eventWindow;
    private TrayService? _tray;
    private StartupManager? _startup;
    private SettingsStore? _settingsStore;
    private CleanupService? _cleanup;
    private MainWindow? _dashboard;
    private bool _isExiting;

    public AutomationController Controller { get; private set; } = null!;
    public AppLogger Logger { get; private set; } = null!;
    public Localizer Localizer { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = SingleInstanceManager.TryAcquire(ShowDashboard);
        if (_singleInstance is null)
        {
            Shutdown();
            return;
        }

        try
        {
            _settingsStore = new SettingsStore(ApplicationPaths.DataDirectory);
            var settings = _settingsStore.Load();
            Logger = new AppLogger(_settingsStore.DataDirectory, settings.CustomLogRoot);
            RegisterKnownLogDirectory(settings, Logger.LogDirectory);
            Localizer = new Localizer(settings.Language);
            ThemeManager.Apply(settings.Theme);

            var touchpad = new PrecisionTouchpadController(Logger);
            var scanner = new WindowsMouseDeviceScanner(Logger);
            Controller = new AutomationController(settings, _settingsStore, scanner, touchpad, Logger);
            _startup = new StartupManager();
            _cleanup = new CleanupService(_settingsStore, _startup, Logger);

            DispatcherUnhandledException += (_, args) =>
            {
                Logger.Error("未处理的界面异常", args.Exception);
                args.Handled = true;
                ShowInformation(args.Exception.Message, _dashboard);
            };

            if (!Controller.TouchpadSupported)
            {
                HandleUnsupportedDevice();
                return;
            }

            ConfigureFirstRunAndMovedPath(settings);
            Controller.Initialize();
            CreateBackgroundServices();

            var startedAutomatically = e.Args.Any(arg =>
                string.Equals(arg, "--autostart", StringComparison.OrdinalIgnoreCase));
            if (!startedAutomatically || !settings.FirstRunCompleted)
            {
                ShowDashboard();
            }

            var wasFirstRun = !settings.FirstRunCompleted;
            settings.FirstRunCompleted = true;
            settings.LastExecutablePath = ApplicationPaths.ExecutablePath;
            Controller.SaveSettings();

            if (!wasFirstRun && settings.StartWithWindows &&
                !_startup.IsRegisteredFor(ApplicationPaths.ExecutablePath))
            {
                ShowDashboard();
                ShowInformation(Localizer["MovedMessage"], _dashboard, Localizer["MovedTitle"]);
            }
        }
        catch (Exception exception)
        {
            Logger?.Error("PadSwitch 启动失败", exception);
            System.Windows.MessageBox.Show(
                exception.Message,
                "PadSwitch",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            ExitApplication();
        }
    }

    public void ShowDashboard()
    {
        if (_isExiting || Controller is null)
        {
            return;
        }

        if (_dashboard is null)
        {
            _dashboard = new MainWindow(this);
        }

        if (!_dashboard.IsVisible)
        {
            _dashboard.Show();
        }

        if (_dashboard.WindowState == WindowState.Minimized)
        {
            _dashboard.WindowState = WindowState.Normal;
        }

        _dashboard.Activate();
        _dashboard.Topmost = true;
        _dashboard.Topmost = false;
        _dashboard.Focus();
    }

    public void DashboardClosed(MainWindow window)
    {
        Logger.Info($"仪表盘 Closed 事件: current={ReferenceEquals(_dashboard, window)}");
        if (ReferenceEquals(_dashboard, window))
        {
            _dashboard = null;
            _ = MemoryManager.TrimAfterDashboardClosedAsync(Logger);
        }
    }

    public void RequestDashboardClose(MainWindow window)
    {
        var behavior = Controller.Settings.CloseBehavior;
        if (behavior == CloseBehavior.Ask)
        {
            var dialog = new CloseChoiceDialog(Localizer) { Owner = window };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            behavior = dialog.SelectedBehavior;
            if (dialog.Remember)
            {
                Controller.Settings.CloseBehavior = behavior;
                Controller.SaveSettings();
            }
        }

        if (behavior == CloseBehavior.HideToTray)
        {
            window.AllowClose();
        }
        else
        {
            ExitApplication();
        }
    }

    public void SetStartupEnabled(bool enabled)
    {
        _startup!.SetEnabled(enabled, ApplicationPaths.ExecutablePath);
        Controller.Settings.StartWithWindows = enabled;
        Controller.Settings.LastExecutablePath = ApplicationPaths.ExecutablePath;
        Controller.SaveSettings();
    }

    public void SetLanguage(AppLanguage language)
    {
        Controller.Settings.Language = language;
        Localizer.Language = language;
        Controller.SaveSettings();
        _dashboard?.ApplyLanguage();
        _tray?.Refresh();
    }

    public void SetTheme(AppTheme theme)
    {
        Controller.Settings.Theme = theme;
        ThemeManager.Apply(theme);
        Controller.SaveSettings();
        _dashboard?.RefreshState();
    }

    public void ChangeLogRoot(string root)
    {
        Controller.Settings.CustomLogRoot = root;
        Logger.ChangeRoot(root);
        RegisterKnownLogDirectory(Controller.Settings, Logger.LogDirectory);
        Controller.SaveSettings();
        _dashboard?.RefreshState();
        ShowInformation(Localizer["LogChanged"], _dashboard);
    }

    public void RequestCleanupAndDelete(Window owner)
    {
        var confirmation = new ActionDialog(
            Localizer["DeleteTitle"],
            Localizer["DeleteMessage"],
            Localizer["Cancel"],
            Localizer["DeleteConfirm"],
            dangerous: true)
        {
            Owner = owner
        };
        if (confirmation.ShowDialog() != true)
        {
            return;
        }

        CleanupAndDelete();
    }

    public void ShowInformation(string message, Window? owner = null, string? title = null)
    {
        var dialog = new ActionDialog(
            title ?? "PadSwitch",
            message,
            string.Empty,
            Localizer["Ok"])
        {
            Owner = owner
        };
        dialog.SecondaryButtonVisibility(false);
        _ = dialog.ShowDialog();
    }

    public void ExitApplication()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        Controller?.RestoreForExit();
        if (_dashboard is not null)
        {
            _dashboard.AllowClose();
        }

        DisposeBackgroundServices();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // 用户主动退出时 ExitApplication 已先恢复触控板。OnExit 还需要覆盖 Windows
        // 直接结束应用的路径，但不能对已释放的控制器重复执行恢复。
        if (!_isExiting)
        {
            Controller?.RestoreForExit();
        }

        DisposeBackgroundServices();
        base.OnExit(e);
    }

    private void CreateBackgroundServices()
    {
        _eventWindow = new WindowsEventWindow();
        _eventWindow.DeviceChanged += (_, _) => Controller.OnDeviceChanged();
        _eventWindow.SystemResumed += (_, _) => Controller.OnSystemResumed();
        _eventWindow.SessionEnding += (_, _) => ExitApplication();

        _tray = new TrayService(Controller, Localizer);
        _tray.OpenRequested += (_, _) => ShowDashboard();
        _tray.ExitRequested += (_, _) => ExitApplication();
        Controller.StateChanged += Controller_StateChanged;
        Controller.NotificationRequested += (_, notification) => _tray?.Show(notification);
    }

    private void Controller_StateChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        _dashboard?.RefreshState();
        _tray?.Refresh();
    }

    private void ConfigureFirstRunAndMovedPath(AppSettings settings)
    {
        if (!settings.FirstRunCompleted)
        {
            settings.StartWithWindows = true;
            _startup!.SetEnabled(true, ApplicationPaths.ExecutablePath);
        }
    }

    private void HandleUnsupportedDevice()
    {
        ThemeManager.Apply(Controller.Settings.Theme);
        var dialog = new ActionDialog(
            Localizer["UnsupportedTitle"],
            Localizer["UnsupportedMessage"],
            Localizer["ExitOnly"],
            Localizer["ExitAndDelete"],
            dangerous: true);
        var delete = dialog.ShowDialog() == true;
        if (delete)
        {
            var confirm = new ActionDialog(
                Localizer["DeleteTitle"],
                Localizer["DeleteMessage"],
                Localizer["Cancel"],
                Localizer["DeleteConfirm"],
                dangerous: true);
            if (confirm.ShowDialog() == true)
            {
                CleanupAndDelete();
                return;
            }
        }

        ExitApplication();
    }

    private void CleanupAndDelete()
    {
        try
        {
            Controller.RestoreForExit();
            _cleanup!.CleanApplicationData(Controller.Settings);
            _ = _cleanup.StartSelfDeleteAfterExit();
            ExitApplication();
        }
        catch (Exception exception)
        {
            Logger.Error("自动清理或删除失败", exception);
            ShowInformation(
                $"{exception.Message}\n\n{ApplicationPaths.ExecutablePath}",
                _dashboard,
                Localizer["DeleteTitle"]);
        }
    }

    private static void RegisterKnownLogDirectory(AppSettings settings, string directory)
    {
        if (!settings.KnownLogDirectories.Contains(directory, StringComparer.OrdinalIgnoreCase))
        {
            settings.KnownLogDirectories.Add(directory);
        }
    }

    private void DisposeBackgroundServices()
    {
        if (Controller is not null)
        {
            Controller.StateChanged -= Controller_StateChanged;
            Controller.Dispose();
        }

        _tray?.Dispose();
        _tray = null;
        _eventWindow?.Dispose();
        _eventWindow = null;
        _singleInstance?.Dispose();
        _singleInstance = null;
    }
}
