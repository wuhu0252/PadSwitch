using System.IO;
using System.Text;
using PadSwitch.Core;

namespace PadSwitch.App.Services;

/// <summary>
/// 简单的本地滚动日志。它不启动后台上传线程，也不建立任何网络连接；每条日志在写入前
/// 会脱敏当前用户名和用户目录。日志体积很小，按天分文件并受 30 天/20 MB 双重限制。
/// </summary>
public sealed class AppLogger
{
    private static readonly Encoding Utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
    private readonly object _sync = new();
    private readonly string _dataDirectory;
    private string _logDirectory;

    public AppLogger(string dataDirectory, string? customLogRoot)
    {
        _dataDirectory = dataDirectory;
        _logDirectory = LogFilePolicy.GetLogDirectory(dataDirectory, customLogRoot);
        EnsureDirectory();
        Cleanup();
    }

    public string LogDirectory => _logDirectory;

    public void ChangeRoot(string? customLogRoot)
    {
        lock (_sync)
        {
            _logDirectory = LogFilePolicy.GetLogDirectory(_dataDirectory, customLogRoot);
            EnsureDirectory();
            CleanupCore();
        }
    }

    public void Info(string message) => Write("INFO", message);
    public void Warning(string message) => Write("WARN", message);
    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message} | {exception.GetType().Name}: {exception.Message}");

    public string Export(string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);
        var destination = Path.Combine(
            destinationDirectory,
            $"PadSwitch-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.log");

        lock (_sync)
        {
            using var output = new StreamWriter(destination, false, Utf8WithBom);
            output.WriteLine("PadSwitch diagnostics (local, privacy-filtered)");
            output.WriteLine($"Version: {typeof(AppLogger).Assembly.GetName().Version}");
            output.WriteLine($"Windows: {Environment.OSVersion.Version}");
            output.WriteLine($"Process architecture: {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}");
            output.WriteLine();

            foreach (var file in new DirectoryInfo(_logDirectory)
                         .GetFiles("padswitch-*.log")
                         .OrderBy(file => file.Name))
            {
                output.WriteLine($"--- {file.Name} ---");
                output.Write(File.ReadAllText(file.FullName));
            }
        }

        return destination;
    }

    public void Cleanup()
    {
        lock (_sync)
        {
            CleanupCore();
        }
    }

    private void Write(string level, string message)
    {
        var safeMessage = Sanitize(message.ReplaceLineEndings(" "));
        var line = $"{DateTimeOffset.Now:O} [{level}] {safeMessage}{Environment.NewLine}";

        lock (_sync)
        {
            try
            {
                EnsureDirectory();
                var path = Path.Combine(_logDirectory, $"padswitch-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(path, line, Utf8WithBom);
            }
            catch (IOException)
            {
                // 日志失败不能影响触控板安全逻辑，因此这里有意吞掉 I/O 错误。
            }
            catch (UnauthorizedAccessException)
            {
                // 用户自定义目录可能临时不可用，应用仍应继续运行。
            }
        }
    }

    private void EnsureDirectory()
    {
        Directory.CreateDirectory(_logDirectory);
        var marker = Path.Combine(_logDirectory, LogFilePolicy.LogMarkerFileName);
        if (!File.Exists(marker))
        {
            File.WriteAllText(marker, "This folder is managed by PadSwitch.\n");
        }
    }

    private void CleanupCore()
    {
        if (!LogFilePolicy.IsManagedLogDirectory(_logDirectory))
        {
            return;
        }

        var files = new DirectoryInfo(_logDirectory).GetFiles();
        foreach (var path in LogFilePolicy.SelectFilesToDelete(
                     files,
                     DateTime.UtcNow,
                     LogFilePolicy.DefaultRetention,
                     LogFilePolicy.DefaultMaximumTotalBytes))
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // 下次启动再次清理。
            }
            catch (UnauthorizedAccessException)
            {
                // 不提升权限，也不影响主流程。
            }
        }
    }

    private string Sanitize(string value)
    {
        // 先替换更具体的完整路径，再处理用户名；反过来会让路径被部分改写而无法命中。
        var result = value.Replace(_logDirectory, "<log-directory>", StringComparison.OrdinalIgnoreCase);
        result = result.Replace(_dataDirectory, "<data-directory>", StringComparison.OrdinalIgnoreCase);
        var appDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        if (!string.IsNullOrWhiteSpace(appDirectory))
        {
            result = result.Replace(appDirectory, "<app-directory>", StringComparison.OrdinalIgnoreCase);
        }

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(profile))
        {
            result = result.Replace(profile, "<user-profile>", StringComparison.OrdinalIgnoreCase);
        }

        return result.Replace(Environment.UserName, "<user>", StringComparison.OrdinalIgnoreCase);
    }
}
