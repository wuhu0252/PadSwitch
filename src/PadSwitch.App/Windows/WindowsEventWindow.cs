using System.Windows.Interop;

namespace PadSwitch.App.Windows;

/// <summary>
/// 不可见的原生窗口，用于接收设备热插拔、电源恢复和 Windows 注销/关机消息。
/// 仪表盘可以真正关闭并释放，而该极小窗口继续保证后台监测可靠运行。
/// </summary>
public sealed class WindowsEventWindow : IDisposable
{
    private readonly HwndSource _source;

    public WindowsEventWindow()
    {
        var parameters = new HwndSourceParameters("PadSwitch.EventWindow")
        {
            Width = 1,
            Height = 1,
            PositionX = -32000,
            PositionY = -32000,
            WindowStyle = unchecked((int)0x80000000) // WS_POPUP
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WindowProcedure);
    }

    public event EventHandler? DeviceChanged;
    public event EventHandler? SystemResumed;
    public event EventHandler? SessionEnding;

    public void Dispose()
    {
        _source.RemoveHook(WindowProcedure);
        _source.Dispose();
    }

    private IntPtr WindowProcedure(
        IntPtr window,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        _ = window;
        _ = lParam;
        _ = handled;

        if (message == NativeMethods.WmDeviceChange)
        {
            var eventCode = wParam.ToInt32();
            if (eventCode is NativeMethods.DbtDevNodesChanged or
                NativeMethods.DbtDeviceArrival or
                NativeMethods.DbtDeviceRemoveComplete)
            {
                DeviceChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (message == NativeMethods.WmPowerBroadcast)
        {
            var eventCode = wParam.ToInt32();
            if (eventCode is NativeMethods.PbtApmResumeAutomatic or NativeMethods.PbtApmResumeSuspend)
            {
                SystemResumed?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (message == NativeMethods.WmQueryEndSession)
        {
            SessionEnding?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }
}

