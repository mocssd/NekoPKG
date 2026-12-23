// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.Text;
using System.Text.Json;

namespace NekoPKG.Services;

/// <summary>本地记录的新版本 RePKG 可信信息（在用户确认下载并安装成功后写入）。</summary>
public sealed class TrustedRepkgComponent
{
    public string Version { get; set; } = "";
    public string Tag { get; set; } = "";
    public string ExeSha256 { get; set; } = "";
    public string ArchiveSha256 { get; set; } = "";
    public string AssetName { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string ReleaseUrl { get; set; } = "";
    public string RecordedAt { get; set; } = "";
}

public sealed record RepkgTrustProfile(string Version, string ExeSha256, bool IsBuiltIn);

/// <summary>
/// 第三方组件可信记录。0.4.0 的基准哈希永久内置在 NekoPKG.exe 中；
/// 用户确认下载的新版本在安装成功后，将本机计算的 SHA-256 记录到
/// %LOCALAPPDATA%\NekoPKG\repkg-trusted.json，供后续完整性校验使用。
/// </summary>
public static class RepkgTrustStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string FilePath => Path.Combine(AppSettings.SettingsDirectory, "repkg-trusted.json");

    public static IReadOnlyList<RepkgTrustProfile> GetProfiles()
    {
        var profiles = new List<RepkgTrustProfile>
        {
            new(AppInfo.RepkgExpectedVersion, AppInfo.RepkgExpectedSha256, true)
        };

        var record = Load();
        if (record != null &&
            GitHubUpdateService.CompareVersions(record.Version, AppInfo.RepkgExpectedVersion) > 0)
        {
            profiles.Add(new RepkgTrustProfile(record.Version, record.ExeSha256, false));
        }
        return profiles;
    }

    public static string GetHighestTrustedVersion()
    {
        string best = AppInfo.RepkgExpectedVersion;
        var record = Load();
        if (record != null && GitHubUpdateService.CompareVersions(record.Version, best) > 0)
            best = record.Version;
        return best;
    }

    public static TrustedRepkgComponent? Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            var record = JsonSerializer.Deserialize<TrustedRepkgComponent>(
                File.ReadAllText(FilePath), JsonOptions);
            if (record == null) return null;

            string version = GitHubUpdateService.NormalizeVersion(record.Version);
            if (string.IsNullOrWhiteSpace(version) || !IsSha256(record.ExeSha256))
                return null;
            if (!string.IsNullOrWhiteSpace(record.ArchiveSha256) && !IsSha256(record.ArchiveSha256))
                return null;

            record.Version = version;
            record.ExeSha256 = record.ExeSha256.ToUpperInvariant();
            record.ArchiveSha256 = record.ArchiveSha256.ToUpperInvariant();
            return record;
        }
        catch
        {
            return null;
        }
    }

    public static void Save(TrustedRepkgComponent record)
    {
        string version = GitHubUpdateService.NormalizeVersion(record.Version);
        if (string.IsNullOrWhiteSpace(version) || !IsSha256(record.ExeSha256))
            throw new InvalidOperationException(LocalizationService.T("Trust.InvalidContent"));
        if (!string.IsNullOrWhiteSpace(record.ArchiveSha256) && !IsSha256(record.ArchiveSha256))
            throw new InvalidOperationException(LocalizationService.T("Trust.InvalidArchiveHash"));

        record.Version = version;
        record.ExeSha256 = record.ExeSha256.ToUpperInvariant();
        record.ArchiveSha256 = record.ArchiveSha256.ToUpperInvariant();
        Directory.CreateDirectory(AppSettings.SettingsDirectory);
        string tempPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            string json = JsonSerializer.Serialize(record, JsonOptions);
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            File.Move(tempPath, FilePath, overwrite: true);
        }
        finally
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
        }
    }

    private static bool IsSha256(string? value)
        => !string.IsNullOrWhiteSpace(value) &&
           value.Length == 64 &&
           value.All(Uri.IsHexDigit);
}