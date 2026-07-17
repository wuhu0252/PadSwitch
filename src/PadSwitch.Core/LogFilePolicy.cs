namespace PadSwitch.Core;

/// <summary>日志目录命名、所有权标记及 30 天/20 MB 清理策略。</summary>
public static class LogFilePolicy
{
    public const string LogFolderName = "PadSwitch Logs";
    public const string LogMarkerFileName = ".padswitch-logs";
    public const long DefaultMaximumTotalBytes = 20L * 1024 * 1024;
    public static readonly TimeSpan DefaultRetention = TimeSpan.FromDays(30);

    public static string GetLogDirectory(string dataDirectory, string? customRoot)
    {
        var root = string.IsNullOrWhiteSpace(customRoot) ? dataDirectory : customRoot;
        return Path.Combine(Path.GetFullPath(root), LogFolderName);
    }

    /// <summary>
    /// 只有带 PadSwitch 专用标记的目录才允许自动清理。用户恰好创建的同名文件夹
    /// 不会被当作应用数据删除，这是“一键删除”最重要的安全边界之一。
    /// </summary>
    public static bool IsManagedLogDirectory(string directory) =>
        Directory.Exists(directory) && File.Exists(Path.Combine(directory, LogMarkerFileName));

    public static bool IsManagedLogFile(string filePath)
    {
        var name = Path.GetFileName(filePath);
        return name.StartsWith("padswitch-", StringComparison.OrdinalIgnoreCase) &&
               name.EndsWith(".log", StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> SelectFilesToDelete(
        IEnumerable<FileInfo> files,
        DateTime utcNow,
        TimeSpan retention,
        long maximumTotalBytes)
    {
        var ordered = files
            .Where(file => IsManagedLogFile(file.FullName))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ToList();

        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in ordered.Where(file => utcNow - file.LastWriteTimeUtc > retention))
        {
            result.Add(file.FullName);
        }

        // 从新到旧累计体积，超过上限后只删除更旧的文件。
        long keptBytes = 0;
        foreach (var file in ordered)
        {
            if (result.Contains(file.FullName))
            {
                continue;
            }

            keptBytes += file.Length;
            if (keptBytes > maximumTotalBytes)
            {
                result.Add(file.FullName);
            }
        }

        return result.ToList();
    }
}

