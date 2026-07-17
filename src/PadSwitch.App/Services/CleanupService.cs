using System.Diagnostics;
using System.IO;
using PadSwitch.App.Windows;
using PadSwitch.Core;

namespace PadSwitch.App.Services;

/// <summary>
/// 一键清理严格使用白名单。它从不递归删除用户选择的日志父目录，只会处理带专用标记的
/// “PadSwitch Logs”目录内、名称符合 padswitch-*.log 的文件，以及固定名称的配置文件。
/// </summary>
public sealed class CleanupService
{
    private readonly SettingsStore _settingsStore;
    private readonly StartupManager _startupManager;
    private readonly AppLogger _logger;

    public CleanupService(SettingsStore settingsStore, StartupManager startupManager, AppLogger logger)
    {
        _settingsStore = settingsStore;
        _startupManager = startupManager;
        _logger = logger;
    }

    public void CleanApplicationData(AppSettings settings)
    {
        _startupManager.SetEnabled(false, ApplicationPaths.ExecutablePath);

        var logDirectories = settings.KnownLogDirectories
            .Append(_logger.LogDirectory)
            .Append(LogFilePolicy.GetLogDirectory(_settingsStore.DataDirectory, null))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var directory in logDirectories)
        {
            DeleteManagedLogDirectory(directory);
        }

        DeleteKnownConfigurationFiles();
    }

    /// <summary>
    /// 当前进程退出后由临时批处理删除正在运行的 exe。脚本只包含经验证的当前进程路径，
    /// 最多重试十次；若仍失败则打开资源管理器并选中该文件，便于用户手动删除。
    /// </summary>
    public string StartSelfDeleteAfterExit()
    {
        var executable = ApplicationPaths.ExecutablePath;
        ValidateExecutable(executable);

        var scriptPath = Path.Combine(Path.GetTempPath(), $"PadSwitch-cleanup-{Guid.NewGuid():N}.cmd");
        var escapedExecutable = EscapeForBatchQuotedValue(executable);
        var script = $"""
            @echo off
            setlocal DisableDelayedExpansion
            set attempts=0
            :retry
            if not exist "{escapedExecutable}" goto done
            del /f /q "{escapedExecutable}" >nul 2>&1
            if not exist "{escapedExecutable}" goto done
            timeout /t 1 /nobreak >nul
            set /a attempts+=1
            if %attempts% LSS 10 goto retry
            start "" explorer.exe /select,"{escapedExecutable}"
            :done
            del /f /q "%~f0" >nul 2>&1
            """;
        File.WriteAllText(scriptPath, script);

        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        startInfo.ArgumentList.Add("/d");
        startInfo.ArgumentList.Add("/c");
        startInfo.ArgumentList.Add(scriptPath);
        _ = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动退出后清理程序");
        return executable;
    }

    private static void DeleteManagedLogDirectory(string directory)
    {
        if (!LogFilePolicy.IsManagedLogDirectory(directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(directory))
        {
            if (LogFilePolicy.IsManagedLogFile(file) ||
                string.Equals(Path.GetFileName(file), LogFilePolicy.LogMarkerFileName, StringComparison.Ordinal))
            {
                File.Delete(file);
            }
        }

        // 仅当目录确实已空时删除它；任何未知文件都会使目录保留。
        if (!Directory.EnumerateFileSystemEntries(directory).Any())
        {
            Directory.Delete(directory, false);
        }
    }

    private void DeleteKnownConfigurationFiles()
    {
        if (!File.Exists(Path.Combine(_settingsStore.DataDirectory, SettingsStore.DataMarkerFileName)))
        {
            return;
        }

        var allowedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            SettingsStore.SettingsFileName,
            SettingsStore.SettingsFileName + ".tmp",
            SettingsStore.DataMarkerFileName
        };

        foreach (var file in Directory.EnumerateFiles(_settingsStore.DataDirectory))
        {
            var name = Path.GetFileName(file);
            if (allowedNames.Contains(name) || name.StartsWith("settings.json.broken-", StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(file);
            }
        }

        if (!Directory.EnumerateFileSystemEntries(_settingsStore.DataDirectory).Any())
        {
            Directory.Delete(_settingsStore.DataDirectory, false);
        }
    }

    private static void ValidateExecutable(string executable)
    {
        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
        {
            throw new InvalidOperationException("当前程序文件路径无效，已拒绝自动删除");
        }

        var version = FileVersionInfo.GetVersionInfo(executable);
        if (!string.Equals(version.ProductName, "PadSwitch", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("当前文件未通过 PadSwitch 产品标识校验，已拒绝自动删除");
        }
    }

    private static string EscapeForBatchQuotedValue(string value) => value.Replace("%", "%%", StringComparison.Ordinal);
}

