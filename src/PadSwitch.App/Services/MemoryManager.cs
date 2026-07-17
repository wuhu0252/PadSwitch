using System.Diagnostics;
using PadSwitch.App.Windows;

namespace PadSwitch.App.Services;

/// <summary>
/// WPF 关闭窗口后会保留已提交页面，直到系统产生内存压力。PadSwitch 的后台只需要设备
/// 事件窗口和托盘图标，因此在仪表盘真正关闭后主动完成一次 GC，并把已释放页面归还给
/// Windows。该操作只发生一次，不使用周期性“刷数字”的方式掩盖真实占用。
/// </summary>
public static class MemoryManager
{
    public static async Task TrimAfterDashboardClosedAsync(AppLogger logger)
    {
        try
        {
            // 让 Closed 事件和本轮布局/绑定工作先彻底退出调用栈，确保窗口可被回收。
            await Task.Delay(500);
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                using var process = Process.GetCurrentProcess();
                var before = process.WorkingSet64;

                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

                var succeeded = NativeMethods.EmptyWorkingSet(process.Handle);
                process.Refresh();
                logger.Info(
                    $"后台内存回收: success={succeeded}, before={before / 1024d / 1024d:F1}MB, " +
                    $"after={process.WorkingSet64 / 1024d / 1024d:F1}MB");
            }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
        catch (Exception exception)
        {
            logger.Error("后台内存回收失败", exception);
        }
    }
}
