using PadSwitch.Core;

namespace PadSwitch.App.Services;

/// <summary>无外部资源包的轻量双语字典。键缺失时返回键名，避免界面出现空白。</summary>
public sealed class Localizer
{
    private static readonly IReadOnlyDictionary<string, (string Chinese, string English)> Texts =
        new Dictionary<string, (string, string)>(StringComparer.Ordinal)
        {
            ["AppName"] = ("PadSwitch 触板切换", "PadSwitch"),
            ["Subtitle"] = ("外接鼠标连接时自动管理精确式触控板", "Automatic precision touchpad control"),
            ["Overview"] = ("概览", "Overview"),
            ["Settings"] = ("设置", "Settings"),
            ["About"] = ("关于", "About"),
            ["Running"] = ("自动切换运行中", "Automation is active"),
            ["Paused"] = ("自动切换已暂停", "Automation is paused"),
            ["Error"] = ("需要处理", "Needs attention"),
            ["Pause"] = ("暂停", "Pause"),
            ["Resume"] = ("恢复", "Resume"),
            ["Touchpad"] = ("触控板", "Touchpad"),
            ["Enabled"] = ("已启用", "Enabled"),
            ["Disabled"] = ("已禁用", "Disabled"),
            ["ExternalMice"] = ("外接鼠标", "External mice"),
            ["MouseCountFormat"] = ("{0} 个", "{0}"),
            ["Memory"] = ("内存占用", "Memory"),
            ["ConnectedDevices"] = ("已连接设备", "Connected devices"),
            ["NoMouse"] = ("当前没有外接鼠标", "No external mouse is connected"),
            ["NotMouse"] = ("不是鼠标", "Not a mouse"),
            ["NotMouseTitle"] = ("将设备标记为非鼠标", "Mark device as not a mouse"),
            ["NotMouseMessage"] = ("PadSwitch 将在本机忽略硬件型号“{0}”。此操作只修正 PadSwitch 的识别结果，不会卸载或禁用设备；可随时在设置中恢复。", "PadSwitch will ignore the hardware model “{0}” on this PC. This only corrects PadSwitch detection and will not uninstall or disable the device. You can restore it in Settings."),
            ["IgnoreDevice"] = ("忽略设备", "Ignore device"),
            ["Startup"] = ("开机自启动", "Start with Windows"),
            ["StartupHint"] = ("登录后静默进入系统托盘", "Start silently in the system tray after sign-in"),
            ["Notifications"] = ("桌面通知", "Desktop notifications"),
            ["NotificationsHint"] = ("触控板状态变化时显示通知", "Notify when touchpad state changes"),
            ["Language"] = ("界面语言", "Language"),
            ["Theme"] = ("界面主题", "Theme"),
            ["CloseAction"] = ("关闭按钮行为", "Close button behavior"),
            ["IgnoredDevices"] = ("已忽略设备", "Ignored devices"),
            ["IgnoredDevicesCount"] = ("{0} 个：{1}", "{0}: {1}"),
            ["NoIgnoredDevices"] = ("暂无；误识别时可在概览中选择“不是鼠标”", "None. Use “Not a mouse” in Overview to correct a misidentified device."),
            ["RestoreAll"] = ("恢复全部", "Restore all"),
            ["RestoreDevice"] = ("恢复", "Restore"),
            ["RestoreIgnoredTitle"] = ("恢复被忽略设备", "Restore ignored devices"),
            ["RestoreIgnoredMessage"] = ("恢复后，当前连接的这些设备会重新参与鼠标识别，并可能立即改变触控板状态。是否继续？", "Restored devices will be detected again and may immediately change the touchpad state. Continue?"),
            ["RestoreOneIgnoredMessage"] = ("恢复“{0}”后，该设备会重新参与鼠标识别，并可能立即改变触控板状态。其他已忽略设备不会受到影响。是否继续？", "After restoring “{0}”, it will be detected again and may immediately change the touchpad state. Other ignored devices are unaffected. Continue?"),
            ["LogLocation"] = ("日志位置", "Log location"),
            ["Change"] = ("更改", "Change"),
            ["Export"] = ("导出日志", "Export logs"),
            ["SystemTheme"] = ("跟随系统", "Use system setting"),
            ["LightTheme"] = ("浅色", "Light"),
            ["DarkTheme"] = ("深色", "Dark"),
            ["Ask"] = ("每次询问", "Ask every time"),
            ["HideToTray"] = ("隐藏到托盘", "Hide to tray"),
            ["Exit"] = ("直接退出", "Exit"),
            ["Chinese"] = ("简体中文", "Simplified Chinese"),
            ["English"] = ("English", "English"),
            ["Privacy"] = ("完全离线运行，不上传任何数据。诊断日志默认脱敏。", "Works fully offline. No data is uploaded; diagnostics are privacy-filtered."),
            ["Version"] = ("版本 1.0.0", "Version 1.0.0"),
            ["Author"] = ("作者 CongNing-Shi", "Author: CongNing-Shi"),
            ["License"] = ("Apache License 2.0", "Apache License 2.0"),
            ["SourcePending"] = (
                "GitHub：https://github.com/wuhu0252/PadSwitch\nGitee：地址待发布",
                "GitHub: https://github.com/wuhu0252/PadSwitch\nGitee: link pending"),
            ["Uninstall"] = ("清理并删除 PadSwitch", "Clean up and delete PadSwitch"),
            ["OpenDashboard"] = ("打开仪表盘", "Open dashboard"),
            ["TrayExit"] = ("退出 PadSwitch", "Exit PadSwitch"),
            ["NotifyEnabledTitle"] = ("触控板已启用", "Touchpad enabled"),
            ["NotifyEnabledBody"] = ("外接鼠标已移除。", "The external mouse was removed."),
            ["NotifyDisabledTitle"] = ("触控板已禁用", "Touchpad disabled"),
            ["NotifyDisabledBody"] = ("检测到外接鼠标：{0}", "External mouse detected: {0}"),
            ["NotifyPausedTitle"] = ("自动切换已暂停", "Automation paused"),
            ["NotifyPausedBody"] = ("触控板已恢复启用。", "The touchpad has been enabled."),
            ["NotifyResumedTitle"] = ("自动切换已恢复", "Automation resumed"),
            ["NotifyResumedBody"] = ("已按当前鼠标连接状态重新设置。", "The current mouse state has been applied."),
            ["NotifyErrorTitle"] = ("PadSwitch 操作失败", "PadSwitch action failed"),
            ["UnsupportedTitle"] = ("当前触控板不受支持", "Touchpad not supported"),
            ["UnsupportedMessage"] = ("PadSwitch 仅支持 Windows 精确式触控板。程序将退出，建议删除本软件以避免占用空间。", "PadSwitch only supports Windows Precision Touchpads. The app will exit; you may remove it to avoid using storage."),
            ["ExitOnly"] = ("退出", "Exit"),
            ["ExitAndDelete"] = ("退出并清理和删除 PadSwitch", "Exit, clean up and delete PadSwitch"),
            ["MovedTitle"] = ("检测到文件位置已变化", "PadSwitch was moved"),
            ["MovedMessage"] = ("开机自启动仍指向旧位置。请在设置中先关闭、再重新开启“开机自启动”。", "Startup still points to the old location. Turn Start with Windows off and on again in Settings."),
            ["CloseTitle"] = ("关闭 PadSwitch", "Close PadSwitch"),
            ["CloseMessage"] = ("关闭仪表盘后要继续在后台运行，还是退出软件？", "Keep running in the tray or exit PadSwitch?"),
            ["Remember"] = ("记住我的选择", "Remember my choice"),
            ["Cancel"] = ("取消", "Cancel"),
            ["Confirm"] = ("确认", "Confirm"),
            ["DeleteTitle"] = ("确认清理并删除", "Confirm clean up and deletion"),
            ["DeleteMessage"] = ("将关闭开机自启动，删除 PadSwitch 配置和专用日志，然后尝试删除当前程序文件。不会删除日志父目录中的其他文件。此操作无法撤销。", "This removes startup, PadSwitch settings and managed logs, then attempts to delete the current executable. Other files in the log parent folder are never removed. This cannot be undone."),
            ["DeleteConfirm"] = ("清理并删除", "Clean up and delete"),
            ["LogChanged"] = ("日志目录已更改", "Log location changed"),
            ["LogExported"] = ("日志已导出到：{0}", "Logs exported to: {0}"),
            ["Ok"] = ("确定", "OK")
        };

    public Localizer(AppLanguage language)
    {
        Language = language;
    }

    public AppLanguage Language { get; set; }

    public string this[string key]
    {
        get
        {
            if (!Texts.TryGetValue(key, out var value))
            {
                return key;
            }

            return Language == AppLanguage.Chinese ? value.Chinese : value.English;
        }
    }
}

