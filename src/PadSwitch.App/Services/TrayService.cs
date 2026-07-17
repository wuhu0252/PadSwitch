using Forms = System.Windows.Forms;

namespace PadSwitch.App.Services;

/// <summary>封装 WinForms NotifyIcon，使 WPF 主窗口可以真正关闭而托盘仍继续工作。</summary>
public sealed class TrayService : IDisposable
{
    private readonly AutomationController _controller;
    private readonly Localizer _localizer;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _openItem;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _exitItem;
    private System.Drawing.Icon? _currentIcon;

    public TrayService(AutomationController controller, Localizer localizer)
    {
        _controller = controller;
        _localizer = localizer;

        _openItem = new Forms.ToolStripMenuItem();
        _pauseItem = new Forms.ToolStripMenuItem();
        _exitItem = new Forms.ToolStripMenuItem();
        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = new System.Drawing.Font("Segoe UI", 9F)
        };
        menu.Items.AddRange([_openItem, _pauseItem, new Forms.ToolStripSeparator(), _exitItem]);

        _notifyIcon = new Forms.NotifyIcon
        {
            ContextMenuStrip = menu,
            Visible = true,
            Text = "PadSwitch"
        };

        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _openItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _pauseItem.Click += (_, _) =>
        {
            if (_controller.IsPaused)
            {
                _controller.Resume();
            }
            else
            {
                _controller.Pause();
            }
        };
        _exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        Refresh();
    }

    public event EventHandler? OpenRequested;
    public event EventHandler? ExitRequested;

    public void Refresh()
    {
        _openItem.Text = _localizer["OpenDashboard"];
        _pauseItem.Text = _controller.IsPaused ? _localizer["Resume"] : _localizer["Pause"];
        _exitItem.Text = _localizer["TrayExit"];

        var state = _controller.LastError is not null
            ? TrayVisualState.Error
            : _controller.IsPaused ? TrayVisualState.Paused : TrayVisualState.Running;
        var nextIcon = TrayIconFactory.Create(state);
        _notifyIcon.Icon = nextIcon;
        _currentIcon?.Dispose();
        _currentIcon = nextIcon;
        _notifyIcon.Text = state switch
        {
            TrayVisualState.Running => "PadSwitch - " + _localizer["Running"],
            TrayVisualState.Paused => "PadSwitch - " + _localizer["Paused"],
            _ => "PadSwitch - " + _localizer["Error"]
        };
    }

    public void Show(AppNotification notification)
    {
        if (!_controller.Settings.NotificationsEnabled)
        {
            return;
        }

        var (title, body, icon) = notification.Kind switch
        {
            AppNotificationKind.TouchpadEnabled =>
                (_localizer["NotifyEnabledTitle"], _localizer["NotifyEnabledBody"], Forms.ToolTipIcon.Info),
            AppNotificationKind.TouchpadDisabled =>
                (_localizer["NotifyDisabledTitle"],
                    string.Format(_localizer["NotifyDisabledBody"], notification.Detail ?? "-"),
                    Forms.ToolTipIcon.Info),
            AppNotificationKind.AutomationPaused =>
                (_localizer["NotifyPausedTitle"], _localizer["NotifyPausedBody"], Forms.ToolTipIcon.Info),
            AppNotificationKind.AutomationResumed =>
                (_localizer["NotifyResumedTitle"], _localizer["NotifyResumedBody"], Forms.ToolTipIcon.Info),
            _ =>
                (_localizer["NotifyErrorTitle"], notification.Detail ?? _localizer["Error"], Forms.ToolTipIcon.Error)
        };

        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = body;
        _notifyIcon.BalloonTipIcon = icon;
        _notifyIcon.ShowBalloonTip(4000);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _currentIcon?.Dispose();
    }
}
