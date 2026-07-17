namespace PadSwitch.App.Services;

public enum AppNotificationKind
{
    TouchpadEnabled,
    TouchpadDisabled,
    AutomationPaused,
    AutomationResumed,
    Error
}

public sealed record AppNotification(AppNotificationKind Kind, string? Detail = null);

