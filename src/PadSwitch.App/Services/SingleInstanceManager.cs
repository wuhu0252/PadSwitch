namespace PadSwitch.App.Services;

/// <summary>
/// 使用当前登录会话内的命名 Mutex 保证单实例；第二次启动时通过命名事件唤醒首个实例，
/// 让它打开仪表盘，而不是创建第二套设备监听器。
/// </summary>
public sealed class SingleInstanceManager : IDisposable
{
    private const string MutexName = @"Local\PadSwitch.SingleInstance.1";
    private const string ShowEventName = @"Local\PadSwitch.ShowDashboard.1";
    private readonly Mutex? _mutex;
    private readonly EventWaitHandle? _showEvent;
    private readonly RegisteredWaitHandle? _registeredWait;

    private SingleInstanceManager(Mutex mutex, EventWaitHandle showEvent, Action showAction)
    {
        _mutex = mutex;
        _showEvent = showEvent;
        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            showEvent,
            (_, _) => System.Windows.Application.Current.Dispatcher.BeginInvoke(showAction),
            null,
            Timeout.Infinite,
            false);
    }

    public static SingleInstanceManager? TryAcquire(Action showAction)
    {
        var mutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            SignalExistingInstance();
            return null;
        }

        var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        return new SingleInstanceManager(mutex, showEvent, showAction);
    }

    public void Dispose()
    {
        _registeredWait?.Unregister(null);
        _showEvent?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
    }

    private static void SignalExistingInstance()
    {
        // 第一个实例在 Mutex 创建后立刻创建命名事件。极短竞态下重试几次即可。
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                using var showEvent = EventWaitHandle.OpenExisting(ShowEventName);
                _ = showEvent.Set();
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                Thread.Sleep(50);
            }
        }
    }
}

