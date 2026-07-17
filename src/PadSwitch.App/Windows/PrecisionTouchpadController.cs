using Microsoft.Win32;
using PadSwitch.App.Services;

namespace PadSwitch.App.Windows;

/// <summary>
/// 控制 Windows 精确式触控板的当前用户状态。这里没有禁用 PnP 设备，因此不需要管理员
/// 权限；不具备标准 PrecisionTouchPad 注册表标识和 Windows 设置代理的设备会被明确判定
/// 为不受支持。
/// </summary>
public sealed class PrecisionTouchpadController
{
    private const string PrecisionPath = @"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad";
    private const string StatusPath = PrecisionPath + @"\Status";
    private const string EnabledValue = "Enabled";
    private static readonly Version MinimumWindowsVersion = new(10, 0, 14393);
    private readonly AppLogger _logger;
    private readonly WindowsTouchpadSettingsApi _settingsApi = new();

    public PrecisionTouchpadController(AppLogger logger)
    {
        _logger = logger;
    }

    public bool IsSupported
    {
        get
        {
            if (!OperatingSystem.IsWindows() || Environment.OSVersion.Version < MinimumWindowsVersion)
            {
                return false;
            }

            using var precisionKey = Registry.CurrentUser.OpenSubKey(PrecisionPath, false);
            using var statusKey = Registry.CurrentUser.OpenSubKey(StatusPath, false);
            if (precisionKey is null || statusKey?.GetValue(EnabledValue) is null)
            {
                return false;
            }

            try
            {
                // 注册表仅用于确认系统识别到了精确式触控板。真正读取一次 Windows Setting，
                // 可以在启动阶段排除私有代理缺失或 ABI 不兼容的系统，避免界面误报支持。
                _ = _settingsApi.GetEnabled();
                return true;
            }
            catch (Exception exception)
            {
                _logger.Warning($"Windows 触控板设置代理不可用: {exception.Message}");
                return false;
            }
        }
    }

    public bool IsEnabled
    {
        get
        {
            return _settingsApi.GetEnabled();
        }
    }

    public void SetEnabled(bool enabled)
    {
        _settingsApi.SetEnabled(enabled);

        // SetValue 返回成功只代表请求已被代理接受。立即通过同一 Windows Setting 回读，
        // 若状态不一致就抛错，让仪表盘显示真实失败而不是“触控板已禁用”的假状态。
        var actual = _settingsApi.GetEnabled();
        if (actual != enabled)
        {
            throw new InvalidOperationException("Windows 未应用触控板状态变更");
        }

        _logger.Info($"触控板已通过 Windows 设置代理切换为: {(enabled ? "启用" : "禁用")}");
    }
}

