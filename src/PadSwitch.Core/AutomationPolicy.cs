namespace PadSwitch.Core;

/// <summary>会触发一次自动化决策的事件类型。</summary>
public enum AutomationTrigger
{
    Startup,
    MouseDevicesChanged,
    SystemResume,
    ResumeAutomation,
    PauseAutomation,
    ApplicationExit
}

public enum TouchpadAction
{
    None,
    Enable,
    Disable
}

/// <summary>
/// 纯函数形式的自动切换策略。把策略与 Windows API 分开后，可以在没有真实设备的
/// 环境中覆盖所有状态组合，也能避免界面代码偷偷改变核心行为。
/// </summary>
public static class AutomationPolicy
{
    public static TouchpadAction Decide(
        AutomationTrigger trigger,
        bool automationPaused,
        int externalMouseCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(externalMouseCount);

        // 暂停或退出必须主动启用触控板，这是防止用户失去输入能力的安全规则。
        if (trigger is AutomationTrigger.PauseAutomation or AutomationTrigger.ApplicationExit)
        {
            return TouchpadAction.Enable;
        }

        // 暂停期间的设备热插拔不应改变触控板状态。
        if (automationPaused)
        {
            return TouchpadAction.None;
        }

        // 多鼠标场景只关心是否至少存在一只外接鼠标。
        return externalMouseCount > 0
            ? TouchpadAction.Disable
            : TouchpadAction.Enable;
    }
}

