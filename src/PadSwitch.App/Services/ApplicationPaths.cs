using System.IO;

namespace PadSwitch.App.Services;

public static class ApplicationPaths
{
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PadSwitch");

    public static string ExecutablePath => Environment.ProcessPath
        ?? throw new InvalidOperationException("无法确定 PadSwitch 当前可执行文件路径");
}

