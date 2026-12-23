// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;

namespace NekoPKG.Services;

public sealed record RepkgDownloadProgress(string Stage, double Percent);

public sealed record RepkgDownloadPlan(
    string Version,
    string Tag,
    string AssetName,
    string AssetUrl,
    bool AssetIsZip,
    string ReleaseUrl,
    string? ExpectedArchiveSha256,
    string? ExpectedExeSha256,
    bool RecordTrust);

public sealed record RepkgInstallResult(
    string ExePath,
    string Version,
    string ArchiveSha256,
    string ExeSha256,
    bool TrustRecorded);

public static class RepkgDownloader
{
    private const long MaxDownloadBytes = 8 * 1024 * 1024;
    private const long MaxExeBytes = 20 * 1024 * 1024;

    /// <summary>内置 RePKG 0.4.0 自动修复方案：压缩包与 exe 均校验 NekoPKG.exe 内置常量。</summary>
    public static RepkgDownloadPlan PinnedPlan => new(
        AppInfo.RepkgExpectedVersion,
        AppInfo.RepkgReleaseTag,
        "RePKG.zip",
        AppInfo.RepkgDownloadUrl,
        true,
        AppInfo.RepkgReleasePage,
        AppInfo.RepkgZipExpectedSha256,
        AppInfo.RepkgExpectedSha256,
        false);

    /// <summary>
    /// 下载并安装 RePKG.exe。内置 0.4.0 方案会同时校验内置的压缩包与 exe SHA-256；
    /// 用户确认的新版本方案会在本机计算 SHA-256，安装成功后将版本哈希写入本地可信记录。
    /// 只读取压缩包中的 RePKG.exe，不执行其他文件；旧文件会先备份为 .bak，失败时回滚。
    /// </summary>
    public static async Task<RepkgInstallResult> DownloadAndInstallAsync(
        RepkgDownloadPlan plan,
        IProgress<RepkgDownloadProgress>? progress = null,
        CancellationToken ct = default)
    {
        if (!GitHubUpdateService.IsAllowedGitHubUrl(plan.AssetUrl))
            throw new InvalidOperationException(LocalizationService.T("Downloader.BadUrl"));

        string targetDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string targetPath = Path.Combine(targetDir, "RePKG.exe");
        string assetName = string.IsNullOrWhiteSpace(plan.AssetName) ? "RePKG.zip" : plan.AssetName;

        // 1. 从 GitHub 官方地址下载
        progress?.Report(new RepkgDownloadProgress(LocalizationService.T("Downloader.Connecting"), 0));
        byte[] archiveBytes;
        using (var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = true,
            AutomaticDecompression = DecompressionMethods.All
        })
        using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) })
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"NekoPKG/{AppInfo.Version}");
            using var response = await client.GetAsync(plan.AssetUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(LocalizationService.F("Downloader.HttpError", (int)response.StatusCode, response.ReasonPhrase ?? ""));

            Uri? finalUri = response.RequestMessage?.RequestUri;
            if (finalUri == null || finalUri.Scheme != Uri.UriSchemeHttps || !IsAllowedDownloadHost(finalUri.Host))
                throw new InvalidOperationException(LocalizationService.T("Downloader.BadHost"));

            long? total = response.Content.Headers.ContentLength;
            if (total is > MaxDownloadBytes)
                throw new InvalidOperationException(LocalizationService.T("Downloader.BadSize"));

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var ms = new MemoryStream();
            byte[] buffer = new byte[81920];
            long received = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer, ct)) > 0)
            {
                received += read;
                if (received > MaxDownloadBytes)
                    throw new InvalidOperationException(LocalizationService.T("Downloader.TooLarge"));
                ms.Write(buffer, 0, read);
                double percent = total is > 0 ? Math.Min(68, received * 68.0 / total.Value) : 18;
                progress?.Report(new RepkgDownloadProgress(LocalizationService.F("Downloader.Downloading", assetName), percent));
            }
            archiveBytes = ms.ToArray();
        }

        // 2. 计算/校验压缩包 SHA-256
        string archiveHash = Convert.ToHexString(SHA256.HashData(archiveBytes));
        progress?.Report(new RepkgDownloadProgress(
            plan.ExpectedArchiveSha256 == null
                ? LocalizationService.T("Downloader.HashArchive")
                : LocalizationService.T("Downloader.VerifyArchive"), 72));
        if (!string.IsNullOrWhiteSpace(plan.ExpectedArchiveSha256) &&
            !archiveHash.Equals(plan.ExpectedArchiveSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(LocalizationService.F("Downloader.ArchiveHashFail", assetName));

        // 3. 仅在内存中读取 RePKG.exe，避免解压出其他文件
        progress?.Report(new RepkgDownloadProgress(LocalizationService.T("Downloader.ReadingExe"), 78));
        byte[] exeBytes;
        if (plan.AssetIsZip)
        {
            using var zipStream = new MemoryStream(archiveBytes);
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);
            var entry = archive.Entries
                .Where(e => string.Equals(
                    Path.GetFileName(e.FullName.Replace('\\', '/')),
                    "RePKG.exe",
                    StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.FullName.Replace('\\', '/').Count(c => c == '/'))
                .FirstOrDefault();
            if (entry == null || entry.Length <= 0 || entry.Length > MaxExeBytes)
                throw new InvalidOperationException(LocalizationService.T("Downloader.ZipNoExe"));

            using var entryStream = entry.Open();
            using var exeStream = new MemoryStream();
            byte[] buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = await entryStream.ReadAsync(buffer, ct)) > 0)
            {
                total += read;
                if (total > MaxExeBytes)
                    throw new InvalidOperationException(LocalizationService.T("Downloader.ZipExeBadSize"));
                exeStream.Write(buffer, 0, read);
            }
            exeBytes = exeStream.ToArray();
            if (exeBytes.Length == 0)
                throw new InvalidOperationException(LocalizationService.T("Downloader.ZipExeEmpty"));
        }
        else
        {
            if (archiveBytes.Length == 0 || archiveBytes.Length > MaxExeBytes)
                throw new InvalidOperationException(LocalizationService.T("Downloader.ExeBadSize"));
            exeBytes = archiveBytes;
        }

        // 4. 计算/校验 RePKG.exe SHA-256
        string exeHash = Convert.ToHexString(SHA256.HashData(exeBytes));
        progress?.Report(new RepkgDownloadProgress(
            plan.ExpectedExeSha256 == null
                ? LocalizationService.T("Downloader.HashExe")
                : LocalizationService.T("Downloader.VerifyExe"), 86));
        if (!string.IsNullOrWhiteSpace(plan.ExpectedExeSha256) &&
            !exeHash.Equals(plan.ExpectedExeSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(LocalizationService.T("Downloader.ExeHashFail"));

        // 5. 安装到程序目录：先备份已有文件，再用临时文件原子替换；失败则回滚
        progress?.Report(new RepkgDownloadProgress(LocalizationService.T("Downloader.Installing"), 92));
        string? backupPath = null;
        bool targetInstalled = false;
        string tempPath = Path.Combine(targetDir, $".RePKG.exe.{Guid.NewGuid():N}.tmp");
        try
        {
            if (File.Exists(targetPath))
            {
                backupPath = BuildBackupPath(targetPath);
                File.Move(targetPath, backupPath, overwrite: false);
            }

            await File.WriteAllBytesAsync(tempPath, exeBytes, ct);
            File.Move(tempPath, targetPath, overwrite: true);
            targetInstalled = true;

            if (plan.RecordTrust)
            {
                try
                {
                    RepkgTrustStore.Save(new TrustedRepkgComponent
                    {
                        Version = plan.Version,
                        Tag = plan.Tag,
                        ExeSha256 = exeHash,
                        ArchiveSha256 = archiveHash,
                        AssetName = assetName,
                        SourceUrl = plan.AssetUrl,
                        ReleaseUrl = plan.ReleaseUrl,
                        RecordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(LocalizationService.F("Downloader.TrustSaveFail", ex.Message), ex);
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            RollbackInstall(targetPath, backupPath, targetInstalled);
            throw new InvalidOperationException(LocalizationService.T("Downloader.NoWritePermission"));
        }
        catch
        {
            RollbackInstall(targetPath, backupPath, targetInstalled);
            throw;
        }
        finally
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
        }

        progress?.Report(new RepkgDownloadProgress(
            plan.RecordTrust
                ? LocalizationService.T("Downloader.DoneTrust")
                : LocalizationService.T("Downloader.DoneDefault"), 100));
        return new RepkgInstallResult(targetPath, plan.Version, archiveHash, exeHash, plan.RecordTrust);
    }

    public static Task<RepkgInstallResult> DownloadAndInstallAsync(
        IProgress<RepkgDownloadProgress>? progress = null,
        CancellationToken ct = default)
        => DownloadAndInstallAsync(PinnedPlan, progress, ct);

    private static bool IsAllowedDownloadHost(string host)
        => host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
           || host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);

    private static string BuildBackupPath(string targetPath)
    {
        string candidate = targetPath + ".bak";
        if (!File.Exists(candidate)) return candidate;

        candidate = targetPath + ".bak." + DateTime.Now.ToString("yyyyMMddHHmmss");
        string baseCandidate = candidate;
        int index = 1;
        while (File.Exists(candidate))
            candidate = baseCandidate + "." + index++;
        return candidate;
    }

    private static void RollbackInstall(string targetPath, string? backupPath, bool targetInstalled)
    {
        try
        {
            if (targetInstalled && File.Exists(targetPath))
                File.Delete(targetPath);
            if (!string.IsNullOrEmpty(backupPath) && File.Exists(backupPath))
                File.Move(backupPath, targetPath, overwrite: true);
        }
        catch { }
    }
}