// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.Security.Cryptography;

namespace NekoPKG.Services;

public sealed record ThirdPartyCheckResult(
    bool Found,
    bool HashMatch,
    bool VersionMatch,
    string FilePath,
    string Version,
    string ShortVersion,
    string ActualSha256,
    string Message,
    string ExpectedVersion = "");

/// <summary>本地检测第三方组件 RePKG.exe 的存在性、版本与 SHA-256 完整性（不上传任何数据）。</summary>
public static class ThirdPartyGuard
{
    public static async Task<bool> VerifyHashAsync(string exePath)
    {
        string? hash = await ComputeSha256Async(exePath);
        if (hash == null) return false;

        return RepkgTrustStore.GetProfiles()
            .Any(p => string.Equals(hash, p.ExeSha256, StringComparison.OrdinalIgnoreCase));
    }

    public static async Task<ThirdPartyCheckResult> CheckAsync(string? exePath = null)
    {
        string? exe = string.IsNullOrWhiteSpace(exePath) ? RepkgRunner.FindRepkgExe() : exePath;
        if (exe == null || !File.Exists(exe))
        {
            return new ThirdPartyCheckResult(
                false, false, false, exe ?? "", "", "",
                "",
                LocalizationService.T("Guard.Missing"),
                AppInfo.RepkgExpectedVersion);
        }

        string hash = await ComputeSha256Async(exe) ?? "";
        var profiles = RepkgTrustStore.GetProfiles();
        var matched = hash.Length == 0
            ? null
            : profiles.FirstOrDefault(p =>
                string.Equals(hash, p.ExeSha256, StringComparison.OrdinalIgnoreCase));

        // 关键安全约束：哈希不匹配时绝不执行该文件（包括 --version 版本查询）。
        bool hashMatch = matched != null;
        string expectedVersion = matched?.Version ?? AppInfo.RepkgExpectedVersion;
        string version = hashMatch ? await RepkgRunner.GetVersionAsync(exe) : "";
        string shortVersion = version;
        int plusIndex = shortVersion.IndexOf('+');
        if (plusIndex > 0) shortVersion = shortVersion[..plusIndex].Trim();
        if (shortVersion.StartsWith("RePKG", StringComparison.OrdinalIgnoreCase))
            shortVersion = shortVersion[5..].Trim();
        bool versionMatch = hashMatch &&
            shortVersion.Contains(expectedVersion, StringComparison.OrdinalIgnoreCase);

        string message;
        if (!hashMatch)
        {
            message = LocalizationService.T("Guard.HashMismatch");
        }
        else if (!versionMatch)
        {
            message = string.IsNullOrWhiteSpace(shortVersion)
                ? LocalizationService.T("Guard.VersionUnreadable")
                : LocalizationService.F("Guard.VersionMismatch", shortVersion, expectedVersion);
        }
        else
        {
            string source = LocalizationService.T(matched!.IsBuiltIn ? "Guard.Source.Builtin" : "Guard.Source.Local");
            message = LocalizationService.F("Guard.Ok", shortVersion, source);
        }

        return new ThirdPartyCheckResult(
            true,
            hashMatch,
            versionMatch,
            exe,
            version,
            shortVersion,
            hash,
            message,
            expectedVersion);
    }

    private static async Task<string?> ComputeSha256Async(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return null;
        try
        {
            await using var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var bytes = await SHA256.HashDataAsync(fs);
            return Convert.ToHexString(bytes);
        }
        catch
        {
            return null;
        }
    }
}