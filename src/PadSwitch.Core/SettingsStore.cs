using System.Text.Json;
using System.Text.Json.Serialization;

namespace PadSwitch.Core;

/// <summary>以原子替换方式保存 JSON 配置，降低异常退出造成半份配置的概率。</summary>
public sealed class SettingsStore
{
    public const string DataMarkerFileName = ".padswitch-data";
    public const string SettingsFileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public SettingsStore(string dataDirectory)
    {
        DataDirectory = Path.GetFullPath(dataDirectory);
        SettingsPath = Path.Combine(DataDirectory, SettingsFileName);
    }

    public string DataDirectory { get; }
    public string SettingsPath { get; }

    public AppSettings Load()
    {
        if (!File.Exists(SettingsPath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // 保留损坏文件便于排查，同时让应用回退到安全默认值继续启动。
            var brokenPath = SettingsPath + $".broken-{DateTime.UtcNow:yyyyMMddHHmmss}";
            File.Move(SettingsPath, brokenPath, true);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(Path.Combine(DataDirectory, DataMarkerFileName), "PadSwitch data directory\n");

        var temporaryPath = SettingsPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporaryPath, SettingsPath, true);
    }
}

