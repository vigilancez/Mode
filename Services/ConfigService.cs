using System.IO;
using System.Text.Json;
using ModeSwitcher.Models;

namespace ModeSwitcher.Services;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string ConfigDirectory { get; }
    public string ConfigFilePath { get; }
    public string BackupDirectory { get; }

    public ConfigService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        ConfigDirectory = Path.Combine(appData, "Mode");
        ConfigFilePath = Path.Combine(ConfigDirectory, "config.json");
        BackupDirectory = Path.Combine(ConfigDirectory, "backups");

        MigrateLegacyConfigIfNeeded(appData);
    }

    private void MigrateLegacyConfigIfNeeded(string appData)
    {
        try
        {
            if (File.Exists(ConfigFilePath))
                return;

            var legacyDir = Path.Combine(appData, "ModeSwitcher");
            var legacyFile = Path.Combine(legacyDir, "config.json");
            if (!File.Exists(legacyFile))
                return;

            Directory.CreateDirectory(ConfigDirectory);
            File.Copy(legacyFile, ConfigFilePath, overwrite: false);

            var legacyBackups = Path.Combine(legacyDir, "backups");
            if (Directory.Exists(legacyBackups))
            {
                Directory.CreateDirectory(BackupDirectory);
                foreach (var file in Directory.GetFiles(legacyBackups, "*.json"))
                {
                    var dst = Path.Combine(BackupDirectory, Path.GetFileName(file));
                    if (!File.Exists(dst))
                        File.Copy(file, dst);
                }
            }
        }
        catch
        {
            // Ignore migration errors and fall back cleanly
        }
    }

    public AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                var raw = File.ReadAllText(ConfigFilePath);
                var loaded = JsonSerializer.Deserialize<AppConfig>(raw, JsonOptions);
                if (loaded is not null)
                {
                    NormalizeConfig(loaded);
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall through to default config if file is corrupted
        }

        var initial = CreateInitialConfig();
        Save(initial);
        return initial;
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(ConfigDirectory);
        var tempPath = ConfigFilePath + ".tmp";
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, ConfigFilePath, overwrite: true);
    }

    public void ExportToFile(AppConfig config, string destinationPath)
    {
        var dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(destinationPath, json);
    }

    public (AppConfig? Config, string? Error) ReadFromFile(string sourcePath)
    {
        try
        {
            if (!File.Exists(sourcePath))
                return (null, "所选文件不存在。");

            var raw = File.ReadAllText(sourcePath);
            var parsed = JsonSerializer.Deserialize<AppConfig>(raw, JsonOptions);
            if (parsed is null || parsed.Modes is null)
                return (null, "配置文件格式不正确，缺少有效的配置内容。");

            NormalizeConfig(parsed);
            return (parsed, null);
        }
        catch (JsonException ex)
        {
            return (null, $"JSON 格式解析失败：{ex.Message}");
        }
        catch (Exception ex)
        {
            return (null, $"读取文件失败：{ex.Message}");
        }
    }

    public string? CreateBackup()
    {
        if (!File.Exists(ConfigFilePath))
            return null;

        Directory.CreateDirectory(BackupDirectory);
        var fileName = $"config_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        var backupPath = Path.Combine(BackupDirectory, fileName);
        File.Copy(ConfigFilePath, backupPath, overwrite: true);
        return backupPath;
    }

    private static void NormalizeConfig(AppConfig config)
    {
        config.Modes ??= [];
        config.DefaultLaunchDelayMs = Math.Clamp(config.DefaultLaunchDelayMs, 0, 30000);
        config.PanelHotkey ??= "";

        foreach (var mode in config.Modes)
        {
            if (string.IsNullOrWhiteSpace(mode.Id))
                mode.Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(mode.Name))
                mode.Name = "未命名模式";
            if (string.IsNullOrWhiteSpace(mode.AccentColor))
                mode.AccentColor = "#3B82F6";
            mode.Items ??= [];

            foreach (var item in mode.Items)
            {
                if (string.IsNullOrWhiteSpace(item.Id))
                    item.Id = Guid.NewGuid().ToString("N");
            }
        }
    }

    private static AppConfig CreateInitialConfig()
    {
        return new AppConfig
        {
            PanelHotkey = "Alt+M",
            StartWithWindows = false,
            DefaultLaunchDelayMs = 300,
            Modes =
            [
                new ModeProfile
                {
                    Name = "游戏模式",
                    AccentColor = "#8B5CF6",
                    LaunchDelayMs = 300
                },
                new ModeProfile
                {
                    Name = "工作模式",
                    AccentColor = "#0EA5E9",
                    LaunchDelayMs = 300
                }
            ]
        };
    }
}
