// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace NekoPKG.Services;

public sealed record RepkgReleaseInfo(
    string Tag,
    string Version,
    string Name,
    string ReleaseUrl,
    string? AssetName,
    string? AssetUrl,
    bool AssetIsZip);

/// <summary>
/// 上游第三方组件 RePKG 的 Release 检查服务。
/// 仅在用户主动点击“检测引擎与组件”时发起一次只读匿名 HTTPS GET，不携带任何本机数据。
/// </summary>
public static class RepkgReleaseService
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
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"NekoPKG/{AppInfo.Version}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    public static async Task<RepkgReleaseInfo?> GetLatestAsync(CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, AppInfo.RepkgLatestReleaseApi);
            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode) return null;

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            return ParseLatestRelease(doc.RootElement);
        }
        catch
        {
            return null;
        }
    }

    public static RepkgReleaseInfo? ParseLatestRelease(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;

        string tag = ReadString(root, "tag_name");
        if (string.IsNullOrWhiteSpace(tag)) return null;

        string version = GitHubUpdateService.NormalizeVersion(tag);
        if (string.IsNullOrWhiteSpace(version)) return null;

        string name = ReadString(root, "name");
        string htmlUrl = ReadString(root, "html_url");
        string releaseUrl = GitHubUpdateService.IsAllowedGitHubUrl(htmlUrl)
            ? htmlUrl
            : AppInfo.RepkgReleasesPage;

        var asset = PickAsset(root);
        return new RepkgReleaseInfo(
            tag,
            version,
            string.IsNullOrWhiteSpace(name) ? tag : name,
            releaseUrl,
            asset?.Name,
            asset?.Url,
            asset?.IsZip ?? false);
    }

    private static AssetCandidate? PickAsset(JsonElement root)
    {
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;

        AssetCandidate? best = null;
        int bestScore = -1;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.ValueKind != JsonValueKind.Object) continue;
            string name = ReadString(asset, "name");
            string url = ReadString(asset, "browser_download_url");
            if (!GitHubUpdateService.IsAllowedGitHubUrl(url)) continue;

            int score = ScoreAsset(name, out bool isZip);
            if (score <= bestScore) continue;
            bestScore = score;
            best = new AssetCandidate(name, url, isZip);
        }
        return best;
    }

    private static int ScoreAsset(string name, out bool isZip)
    {
        isZip = false;
        if (string.IsNullOrWhiteSpace(name)) return -1;

        string lower = name.ToLowerInvariant();
        if (lower.EndsWith(".sha256") || lower.EndsWith(".sha512") || lower.EndsWith(".sig") ||
            lower.EndsWith(".asc") || lower.EndsWith(".txt") || lower.EndsWith(".json"))
            return -1;

        int score = lower.Contains("repkg") ? 4 : 0;
        if (lower.EndsWith(".zip"))
        {
            isZip = true;
            score += 3;
        }
        else if (lower.EndsWith(".exe"))
        {
            score += 3;
        }
        else
        {
            return -1;
        }
        return score;
    }

    private static string ReadString(JsonElement root, string name)
        => root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString() ?? ""
            : "";

    private sealed record AssetCandidate(string Name, string Url, bool IsZip);
}