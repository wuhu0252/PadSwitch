using PadSwitch.App.Windows;
using PadSwitch.Core;

namespace PadSwitch.App.Services;

/// <summary>
/// 应用的核心编排器。它把“设备发生变化”与“触控板应执行什么动作”连接起来，但不包含
/// 任何界面代码。特别注意：WM_DEVICECHANGE 也会由 U 盘等设备触发，所以只有外接鼠标
/// 集合的签名真正变化时才执行动作，从而尊重用户在 Windows 设置里的手动修改。
/// </summary>
public sealed class AutomationController : IDisposable
{
    private readonly SettingsStore _settingsStore;
    private readonly WindowsMouseDeviceScanner _mouseScanner;
    private readonly PrecisionTouchpadController _touchpad;
    private readonly AppLogger _logger;
    private CancellationTokenSource? _pendingRefresh;
    private string _mouseSignature = string.Empty;
    private bool _isDisposed;

    public AutomationController(
        AppSettings settings,
        SettingsStore settingsStore,
        WindowsMouseDeviceScanner mouseScanner,
        PrecisionTouchpadController touchpad,
        AppLogger logger)
    {
        Settings = settings;
        _settingsStore = settingsStore;
        _mouseScanner = mouseScanner;
        _touchpad = touchpad;
        _logger = logger;
    }

    public AppSettings Settings { get; }
    public IReadOnlyList<MouseDevice> Mice { get; private set; } = [];
    public bool IsPaused { get; private set; }
    public bool TouchpadSupported => _touchpad.IsSupported;
    public bool TouchpadEnabled => _touchpad.IsSupported && _touchpad.IsEnabled;
    public string? LastError { get; private set; }

    public event EventHandler? StateChanged;
    public event EventHandler<AppNotification>? NotificationRequested;

    public void Initialize()
    {
        if (!TouchpadSupported)
        {
            return;
        }

        // 上次运行若在禁用触控板后崩溃，先恢复可用状态，再根据当前鼠标重新判断。
        if (Settings.TouchpadDisabledByApp)
        {
            _logger.Warning("检测到上次运行未正常恢复触控板，正在执行崩溃恢复");
            _touchpad.SetEnabled(true);
            Settings.TouchpadDisabledByApp = false;
            SaveSettings();
        }

        RefreshNow(AutomationTrigger.Startup, force: true);
    }

    public void OnDeviceChanged() => ScheduleRefresh(AutomationTrigger.MouseDevicesChanged, 750);

    public void OnSystemResumed() => ScheduleRefresh(AutomationTrigger.SystemResume, 1500);

    public void Pause()
    {
        if (IsPaused)
        {
            return;
        }

        IsPaused = true;
        // 只有 PadSwitch 自己曾禁用触控板时才恢复，避免覆盖用户手动禁用的选择。
        if (Settings.TouchpadDisabledByApp)
        {
            ApplyTouchpadAction(TouchpadAction.Enable, notify: true);
        }

        NotificationRequested?.Invoke(this, new AppNotification(AppNotificationKind.AutomationPaused));
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        RefreshNow(AutomationTrigger.ResumeAutomation, force: true);
        NotificationRequested?.Invoke(this, new AppNotification(AppNotificationKind.AutomationResumed));
    }

    public void SaveSettings()
    {
        _settingsStore.Save(Settings);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 记录用户对误识别设备的纠正，并立即重新执行策略。保存的是稳定硬件键，不是当前
    /// USB 端口产生的瞬时实例路径，因此重新插拔或换端口后仍会生效。
    /// </summary>
    public void IgnoreMouseDevice(MouseDevice device)
    {
        Settings.IgnoredMouseDevices ??= [];
        if (!Settings.IgnoredMouseDevices.Any(entry =>
                string.Equals(entry.DeviceKey, device.DeviceKey, StringComparison.OrdinalIgnoreCase)))
        {
            Settings.IgnoredMouseDevices.Add(new IgnoredMouseDevice(device.DeviceKey, device.Name));
            _logger.Info($"用户将设备标记为非鼠标: {device.Name}");
            SaveSettings();
        }

        RefreshNow(AutomationTrigger.MouseDevicesChanged, force: true);
    }

    /// <summary>清除全部用户纠错项，并按当前连接设备重新判断触控板状态。</summary>
    public void RestoreIgnoredMouseDevices()
    {
        Settings.IgnoredMouseDevices ??= [];
        if (Settings.IgnoredMouseDevices.Count == 0)
        {
            return;
        }

        Settings.IgnoredMouseDevices.Clear();
        _logger.Info("用户已恢复全部被忽略设备");
        SaveSettings();
        RefreshNow(AutomationTrigger.MouseDevicesChanged, force: true);
    }

    /// <summary>只恢复用户选中的一个硬件型号，其余纠错项保持不变。</summary>
    public void RestoreIgnoredMouseDevice(IgnoredMouseDevice device)
    {
        Settings.IgnoredMouseDevices ??= [];
        var removed = Settings.IgnoredMouseDevices.RemoveAll(entry =>
            string.Equals(entry.DeviceKey, device.DeviceKey, StringComparison.OrdinalIgnoreCase));
        if (removed == 0)
        {
            return;
        }

        _logger.Info($"用户已恢复被忽略设备: {device.Name}");
        SaveSettings();
        RefreshNow(AutomationTrigger.MouseDevicesChanged, force: true);
    }

    /// <summary>注销、关机或正常退出前尽最大努力恢复由本应用禁用的触控板。</summary>
    public void RestoreForExit()
    {
        // ExitApplication 会先主动恢复并释放后台服务，WPF 随后仍会进入 OnExit。
        // 第二次调用若继续访问已经 Dispose 的 CancellationTokenSource，会在程序退出
        // 过程中抛出 ObjectDisposedException。已释放控制器必然已经执行过恢复，因此
        // 这里直接返回既安全，也能让正常退出保持无异常、无多余提示。
        if (_isDisposed)
        {
            return;
        }

        _pendingRefresh?.Cancel();
        if (TouchpadSupported && Settings.TouchpadDisabledByApp)
        {
            try
            {
                ApplyTouchpadAction(TouchpadAction.Enable, notify: false);
            }
            catch (Exception exception)
            {
                _logger.Error("退出前恢复触控板失败", exception);
            }
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _pendingRefresh?.Cancel();
        _pendingRefresh?.Dispose();
    }

    private void ScheduleRefresh(AutomationTrigger trigger, int delayMilliseconds)
    {
        _pendingRefresh?.Cancel();
        _pendingRefresh?.Dispose();
        var cancellation = new CancellationTokenSource();
        _pendingRefresh = cancellation;
        _ = RefreshAfterDelayAsync(trigger, delayMilliseconds, cancellation.Token);
    }

    private async Task RefreshAfterDelayAsync(
        AutomationTrigger trigger,
        int delayMilliseconds,
        CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delayMilliseconds, cancellationToken);
            if (cancellationToken.IsCancellationRequested || _isDisposed)
            {
                return;
            }

            await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                () => RefreshNow(trigger, force: trigger == AutomationTrigger.SystemResume));
        }
        catch (OperationCanceledException)
        {
            // 短时间内多个设备消息合并为最后一次扫描，避免接收器枚举过程造成状态抖动。
        }
        catch (Exception exception)
        {
            HandleError("延迟刷新设备状态失败", exception);
        }
    }

    private void RefreshNow(AutomationTrigger trigger, bool force)
    {
        try
        {
            Settings.IgnoredMouseDevices ??= [];
            var ignoredKeys = Settings.IgnoredMouseDevices
                .Select(entry => entry.DeviceKey)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var discoveredMice = _mouseScanner.Scan();
            var mice = discoveredMice
                .Where(mouse => !ignoredKeys.Contains(mouse.DeviceKey))
                .ToList();
            foreach (var ignored in discoveredMice.Where(mouse => ignoredKeys.Contains(mouse.DeviceKey)))
            {
                _logger.Info($"按用户纠错忽略设备: {ignored.Name}");
            }

            var signature = string.Join('|', mice
                .Select(mouse => mouse.PhysicalGroupId)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase));
            var changed = !string.Equals(signature, _mouseSignature, StringComparison.OrdinalIgnoreCase);

            Mice = mice;
            LastError = null;
            if (force || changed)
            {
                _mouseSignature = signature;
                var action = AutomationPolicy.Decide(trigger, IsPaused, Mice.Count);
                ApplyTouchpadAction(action, notify: trigger != AutomationTrigger.Startup);
            }
            else
            {
                _logger.Info("设备消息未改变外接鼠标集合，不修改触控板状态");
            }

            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            HandleError("刷新鼠标或触控板状态失败", exception);
        }
    }

    private void ApplyTouchpadAction(TouchpadAction action, bool notify)
    {
        if (action == TouchpadAction.None)
        {
            return;
        }

        var shouldEnable = action == TouchpadAction.Enable;
        var changed = _touchpad.IsEnabled != shouldEnable;
        if (!shouldEnable && changed)
        {
            // 先落盘恢复标记，再执行禁用。即使进程在注册表写入后立刻崩溃，下一次启动
            // 仍知道需要恢复触控板，不会留下一个无法解释的禁用状态。
            Settings.TouchpadDisabledByApp = true;
            SaveSettings();
            _touchpad.SetEnabled(false);
        }
        else if (shouldEnable)
        {
            if (changed)
            {
                _touchpad.SetEnabled(true);
            }

            Settings.TouchpadDisabledByApp = false;
            SaveSettings();
        }

        // 若触控板在 PadSwitch 介入前就已被用户禁用，changed=false，此时不能把它标成
        // “由本应用禁用”，否则暂停或退出会错误地覆盖用户原有选择。

        if (notify && changed)
        {
            NotificationRequested?.Invoke(this, new AppNotification(
                shouldEnable ? AppNotificationKind.TouchpadEnabled : AppNotificationKind.TouchpadDisabled,
                Mice.FirstOrDefault()?.Name));
        }
    }

    private void HandleError(string message, Exception exception)
    {
        LastError = exception.Message;
        _logger.Error(message, exception);
        NotificationRequested?.Invoke(this, new AppNotification(AppNotificationKind.Error, exception.Message));
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
