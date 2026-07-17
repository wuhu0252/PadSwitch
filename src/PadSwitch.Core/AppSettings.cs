namespace PadSwitch.Core;

/// <summary>界面支持的语言。默认中文，用户选择后持久化到本机配置。</summary>
public enum AppLanguage
{
    Chinese,
    English
}

/// <summary>应用主题。System 会跟随 Windows 的应用主题设置。</summary>
public enum AppTheme
{
    System,
    Light,
    Dark
}

/// <summary>点击仪表盘关闭按钮时应执行的行为。</summary>
public enum CloseBehavior
{
    Ask,
    HideToTray,
    Exit
}

/// <summary>
/// PadSwitch 的持久化配置。暂停状态有意不放在这里，因为暂停只对本次运行有效，
/// 下次启动必须恢复自动监测，避免用户忘记重新开启。
/// </summary>
public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public AppLanguage Language { get; set; } = AppLanguage.Chinese;
    public AppTheme Theme { get; set; } = AppTheme.System;
    public CloseBehavior CloseBehavior { get; set; } = CloseBehavior.Ask;
    public bool NotificationsEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;
    public bool FirstRunCompleted { get; set; }

    // 该标记用于崩溃恢复。只有 PadSwitch 自己禁用触控板时才会设置它。
    public bool TouchpadDisabledByApp { get; set; }
    // 用户在仪表盘中明确标记为“不是鼠标”的硬件型号。只影响 PadSwitch 分类，
    // 不会卸载、禁用或修改该设备的 Windows 驱动。
    public List<IgnoredMouseDevice> IgnoredMouseDevices { get; set; } = [];
    public string? CustomLogRoot { get; set; }
    public string? LastExecutablePath { get; set; }
    public List<string> KnownLogDirectories { get; set; } = [];
}

/// <summary>用户纠正过的误识别设备；DeviceKey 用于匹配，Name 只用于设置页展示。</summary>
public sealed record IgnoredMouseDevice(string DeviceKey, string Name);
