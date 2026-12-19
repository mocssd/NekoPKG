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
    string Message);

/// <summary>本地检测第三方组件 RePKG.exe 的存在性、版本与 SHA-256 完整性（不上传任何数据）。</summary>
public static class ThirdPartyGuard
{
    public static async Task<ThirdPartyCheckResult> CheckAsync(string? exePath = null)
    {
        string? exe = string.IsNullOrWhiteSpace(exePath) ? RepkgRunner.FindRepkgExe() : exePath;
        if (exe == null || !File.Exists(exe))
        {
            return new ThirdPartyCheckResult(
                false, false, false, exe ?? "", "", "",
                "",
                "未找到核心引擎 RePKG.exe，请把它放到 NekoPKG.exe 同一目录下。");
        }

        string hash = "";
        try
        {
            await using var fs = File.OpenRead(exe);
            var bytes = await SHA256.HashDataAsync(fs);
            hash = Convert.ToHexString(bytes);
        }
        catch
        {
            // 读取失败时留空，下面按哈希不匹配提示
        }

        bool hashMatch = string.Equals(hash, AppInfo.RepkgExpectedSha256, StringComparison.OrdinalIgnoreCase);
        string version = await RepkgRunner.GetVersionAsync(exe);
        string shortVersion = version;
        int plusIndex = shortVersion.IndexOf('+');
        if (plusIndex > 0) shortVersion = shortVersion[..plusIndex].Trim();
        if (shortVersion.StartsWith("RePKG", StringComparison.OrdinalIgnoreCase))
            shortVersion = shortVersion[5..].Trim();
        bool versionMatch = shortVersion.Contains(AppInfo.RepkgExpectedVersion, StringComparison.OrdinalIgnoreCase);

        string message;
        if (!hashMatch)
        {
            message = "RePKG.exe 的 SHA-256 与官方记录不匹配，文件可能被修改或替换，请重新获取原版 RePKG 0.4.0。";
        }
        else if (!versionMatch)
        {
            message = string.IsNullOrWhiteSpace(shortVersion)
                ? "RePKG.exe 存在且哈希通过，但无法读取版本号。"
                : $"RePKG.exe 哈希通过，但版本 {shortVersion} 与预期的 {AppInfo.RepkgExpectedVersion} 不一致。";
        }
        else
        {
            message = $"RePKG {shortVersion} · MIT License · SHA-256 校验通过";
        }

        return new ThirdPartyCheckResult(
            true,
            hashMatch,
            versionMatch,
            exe,
            version,
            shortVersion,
            hash,
            message);
    }
}