using System.Windows.Media;
using Microsoft.Win32;
using PadSwitch.Core;

namespace PadSwitch.App.Services;

public static class ThemeManager
{
    public static void Apply(AppTheme theme)
    {
        var dark = theme == AppTheme.Dark || theme == AppTheme.System && SystemUsesDarkTheme();
        var resources = System.Windows.Application.Current.Resources;

        resources["BackgroundBrush"] = Brush(dark ? "#17191C" : "#F4F6F8");
        resources["SurfaceBrush"] = Brush(dark ? "#24272B" : "#FFFFFF");
        resources["SurfaceAltBrush"] = Brush(dark ? "#2E3237" : "#EDF1F4");
        resources["TextBrush"] = Brush(dark ? "#F4F5F6" : "#20252A");
        resources["MutedTextBrush"] = Brush(dark ? "#ADB5BD" : "#63707C");
        resources["BorderBrush"] = Brush(dark ? "#3B4147" : "#D8DEE4");
        resources["AccentBrush"] = Brush(dark ? "#55A7E8" : "#1378BE");
        resources["SuccessBrush"] = Brush(dark ? "#55C98A" : "#168252");
        resources["WarningBrush"] = Brush(dark ? "#E7B95D" : "#A8650B");
        resources["DangerBrush"] = Brush(dark ? "#F07878" : "#C33F45");
        resources["ControlHoverBrush"] = Brush(dark ? "#34393F" : "#E7EDF2");
    }

    private static bool SystemUsesDarkTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            false);
        return Convert.ToInt32(key?.GetValue("AppsUseLightTheme", 1)) == 0;
    }

    private static SolidColorBrush Brush(string value)
    {
        var brush = new SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value));
        brush.Freeze();
        return brush;
    }
}
