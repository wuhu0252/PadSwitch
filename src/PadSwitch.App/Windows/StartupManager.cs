using Microsoft.Win32;

namespace PadSwitch.App.Windows;

/// <summary>管理当前 Windows 账户的 HKCU Run 项，不写 HKLM，因此不需要提升权限。</summary>
public sealed class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PadSwitch";

    public string? RegisteredCommand
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
            return key?.GetValue(ValueName) as string;
        }
    }

    public bool IsRegisteredFor(string executablePath) =>
        string.Equals(RegisteredCommand, BuildCommand(executablePath), StringComparison.OrdinalIgnoreCase);

    public void SetEnabled(bool enabled, string executablePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
        if (enabled)
        {
            key.SetValue(ValueName, BuildCommand(executablePath), RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(ValueName, false);
        }
    }

    private static string BuildCommand(string executablePath) => $"\"{executablePath}\" --autostart";
}
