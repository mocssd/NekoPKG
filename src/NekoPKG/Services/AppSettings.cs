// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.Text.Json;

namespace NekoPKG.Services;

public sealed class AppSettings
{
    public string OutputDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        "NekoPKG-壁纸");

    public bool OnlyImages { get; set; } = true;

    /// <summary>手动指定的 Wallpaper Engine 安装目录 / 创意工坊目录（留空则自动检测）。</summary>
    public string CustomWallpaperPath { get; set; } = "";

    public double WindowWidth { get; set; } = 1240;
    public double WindowHeight { get; set; } = 820;

    /// <summary>已同意的使用许可版本；为空表示尚未同意。</summary>
    public string EulaAcceptedVersion { get; set; } = "";

    /// <summary>同意使用许可的时间（本地时间字符串）。</summary>
    public string EulaAcceptedAt { get; set; } = "";

    /// <summary>主题模式：Auto（按时间自动）/ Light / Dark。</summary>
    public string ThemeMode { get; set; } = "Auto";

    /// <summary>界面语言：zh-CN / en-US。</summary>
    public string Language { get; set; } = LocalizationService.Chinese;

    /// <summary>启动时是否播放开启动画（默认开启）。</summary>
    public bool EnableStartupAnimation { get; set; } = true;

    /// <summary>上一次显示的猫娘气泡台词索引，用于避免每次启动重复。</summary>
    public int LastNekoLineIndex { get; set; } = -1;

    /// <summary>上一次成功提取视频时选择的保存目录（留空则回退到系统视频目录）。</summary>
    public string LastVideoExportDirectory { get; set; } = "";

    public bool HasAcceptedEula(string version)
        => string.Equals(EulaAcceptedVersion, version, StringComparison.OrdinalIgnoreCase);

    public static string SettingsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NekoPKG");

    public static string SettingsFile => Path.Combine(SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded != null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.OutputDirectory))
                        loaded.OutputDirectory = new AppSettings().OutputDirectory;
                    if (loaded.WindowWidth < 1000) loaded.WindowWidth = 1240;
                    if (loaded.WindowHeight < 640) loaded.WindowHeight = 820;
                    loaded.ThemeMode = ThemeManager.ToSettingValue(ThemeManager.ParseMode(loaded.ThemeMode));
                    loaded.Language = LocalizationService.Normalize(loaded.Language);
                    if (loaded.LastNekoLineIndex < -1 || loaded.LastNekoLineIndex >= NekoLines.Count)
                        loaded.LastNekoLineIndex = -1;
                    return loaded;
                }
            }
        }
        catch
        {
            // 配置损坏时回退默认值
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch
        {
            // 保存失败不影响主流程
        }
    }
}