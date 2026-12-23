// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace NekoPKG.Services;

public enum UpdateStatus
{
    UpToDate,
    UpdateAvailable,
    NoRelease,
    Failed
}

public sealed record UpdateCheckResult(
    UpdateStatus Status,
    string Message,
    string? LatestTag = null,
    string? LatestVersion = null,
    string? ReleaseName = null,
    string? ReleaseNotes = null,
    string? ReleaseUrl = null,
    string? PublishedAt = null,
    string? DownloadUrl = null);

/// <summary>
/// 联网服务之一：通过 GitHub 官方 Release API 检查更新。
/// 只在用户点击“检查更新”时调用；仅发送只读 GET，不携带任何本机或账号数据。
/// </summary>
public static class GitHubUpdateService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All
        };
        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(8)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"NekoPKG/{AppInfo.Version}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    public static bool IsAllowedGitHubUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttps &&
               (uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase));
    }

    public static async Task<UpdateCheckResult> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, AppInfo.GitHubReleasesLatestApi);
            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(UpdateStatus.NoRelease,
                    LocalizationService.T("Update.Service.NoRelease"));
            }
            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                return new UpdateCheckResult(UpdateStatus.Failed,
                    LocalizationService.T("Update.Service.Forbidden"));
            }
            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(UpdateStatus.Failed,
                    LocalizationService.F("Update.Service.HttpError", (int)resp.StatusCode, resp.ReasonPhrase ?? ""));
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            return ParseLatestRelease(doc.RootElement);
        }
        catch (TaskCanceledException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.T("Update.Service.Timeout"));
        }
        catch (HttpRequestException ex)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.F("Update.Service.Unreachable", ex.Message));
        }
        catch (JsonException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.T("Update.Service.BadJson"));
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.F("Update.Service.Failed", ex.Message));
        }
    }

    /// <summary>解析 GitHub Release API 返回的 JSON（同时便于离线测试）。</summary>
    public static UpdateCheckResult ParseLatestRelease(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.T("Update.Service.BadRelease"));
        }

        string tag = ReadString(root, "tag_name");
        string name = ReadString(root, "name");
        string body = ReadString(root, "body");
        string htmlUrl = ReadString(root, "html_url");
        string published = ReadString(root, "published_at");

        if (string.IsNullOrWhiteSpace(tag))
        {
            return new UpdateCheckResult(UpdateStatus.Failed, LocalizationService.T("Update.Service.MissingTag"));
        }

        string latestVersion = NormalizeVersion(tag);
        string releaseUrl = IsAllowedGitHubUrl(htmlUrl) ? htmlUrl : AppInfo.GitHubReleasesPage;
        string? downloadUrl = ReadPreferredDownloadUrl(root);
        bool newer = CompareVersions(latestVersion, AppInfo.Version) > 0;
        string effectiveName = string.IsNullOrWhiteSpace(name) ? $"v{latestVersion}" : name;

        if (newer)
        {
            return new UpdateCheckResult(
                UpdateStatus.UpdateAvailable,
                LocalizationService.F("Update.Service.Found", latestVersion, AppInfo.Version),
                tag, latestVersion, effectiveName, body, releaseUrl, published, downloadUrl);
        }

        return new UpdateCheckResult(
            UpdateStatus.UpToDate,
            LocalizationService.F("Update.Status.UpToDate", AppInfo.Version),
            tag, latestVersion, effectiveName, body, releaseUrl, published, downloadUrl);
    }

    private static string? ReadPreferredDownloadUrl(JsonElement root)
    {
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;

        string? bestUrl = null;
        int bestScore = -1;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.ValueKind != JsonValueKind.Object) continue;
            string url = ReadString(asset, "browser_download_url");
            if (!IsAllowedGitHubUrl(url)) continue;

            string name = ReadString(asset, "name");
            int score = ScoreReleaseAsset(name);
            if (score > bestScore)
            {
                bestScore = score;
                bestUrl = url;
            }
        }
        return bestUrl;
    }

    private static int ScoreReleaseAsset(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return -1;
        string lower = name.ToLowerInvariant();
        if (lower.EndsWith(".sha256") || lower.EndsWith(".sha512") || lower.EndsWith(".sig") ||
            lower.EndsWith(".asc") || lower.EndsWith(".txt") || lower.EndsWith(".json"))
            return -1;

        int score = lower.Contains("nekopkg") ? 2 : 0;
        if (lower.EndsWith(".exe") || lower.EndsWith(".msi")) score += 4;
        else if (lower.EndsWith(".msix") || lower.EndsWith(".zip") || lower.EndsWith(".7z")) score += 3;
        return score;
    }

    private static string ReadString(JsonElement root, string name)
        => root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString() ?? ""
            : "";

    public static string NormalizeVersion(string version)
    {
        var v = version.Trim();
        if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = v[1..];
        int cut = v.IndexOfAny(['-', '+']);
        return cut > 0 ? v[..cut] : v;
    }

    public static int CompareVersions(string left, string right)
    {
        static int[] Parts(string v)
        {
            var core = NormalizeVersion(v);
            var arr = core.Split('.');
            var nums = new int[3];
            for (int i = 0; i < 3 && i < arr.Length; i++)
            {
                int.TryParse(arr[i], out nums[i]);
            }
            return nums;
        }
        var a = Parts(left);
        var b = Parts(right);
        for (int i = 0; i < 3; i++)
        {
            if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        }
        return 0;
    }
}