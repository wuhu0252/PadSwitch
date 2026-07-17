using PadSwitch.App.Windows;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;

namespace PadSwitch.App.Services;

public enum TrayVisualState
{
    Running,
    Paused,
    Error
}

/// <summary>
/// 在内存中绘制托盘图标，避免为三种状态携带多份位图资源。外框代表触控板，右侧小鼠标
/// 与连接线表达自动切换功能，状态点按运行/暂停/错误使用绿、黄、红三色。
/// </summary>
public static class TrayIconFactory
{
    public static Drawing.Icon Create(TrayVisualState state)
    {
        using var bitmap = new Drawing.Bitmap(32, 32, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
        graphics.Clear(Drawing.Color.Transparent);

        using var outline = new Drawing.Pen(Drawing.Color.FromArgb(238, 241, 244), 2.2f);
        using var inner = new Drawing.Pen(Drawing.Color.FromArgb(165, 177, 188), 1.6f);
        using var status = new Drawing.SolidBrush(state switch
        {
            TrayVisualState.Running => Drawing.Color.FromArgb(50, 190, 110),
            TrayVisualState.Paused => Drawing.Color.FromArgb(232, 173, 54),
            _ => Drawing.Color.FromArgb(222, 75, 81)
        });
        using var mouseBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(238, 241, 244));
        using var dividerPen = new Drawing.Pen(Drawing.Color.FromArgb(110, 120, 130), 1f);

        graphics.DrawRoundedRectangle(outline, new Drawing.RectangleF(3.5f, 6.5f, 18f, 20f), 3f);
        graphics.DrawLine(inner, 6.5f, 21f, 18.5f, 21f);
        graphics.DrawBezier(inner, 21f, 13f, 25f, 11f, 27f, 13f, 27f, 16f);
        graphics.FillEllipse(mouseBrush, 23f, 14f, 7f, 11f);
        graphics.DrawLine(dividerPen, 26.5f, 14.5f, 26.5f, 18f);
        graphics.FillEllipse(status, 2f, 2f, 8f, 8f);

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)icon.Clone();
        }
        finally
        {
            _ = NativeMethods.DestroyIcon(handle);
        }
    }

    private static void DrawRoundedRectangle(
        this Drawing.Graphics graphics,
        Drawing.Pen pen,
        Drawing.RectangleF bounds,
        float radius)
    {
        using var path = new Drawing2D.GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        graphics.DrawPath(pen, path);
    }
}
