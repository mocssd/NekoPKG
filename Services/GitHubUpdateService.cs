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
    string? PublishedAt = null);

/// <summary>
/// 唯一的联网服务：通过 GitHub 官方 Release API 检查更新。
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
                    "尚未发布 Release，或仓库地址尚未更新为最终地址。");
            }
            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                return new UpdateCheckResult(UpdateStatus.Failed,
                    "GitHub API 访问受限（可能触发限流），请稍后再试。");
            }
            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(UpdateStatus.Failed,
                    $"GitHub API 返回错误：{(int)resp.StatusCode} {resp.ReasonPhrase}");
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;
            string tag = ReadString(root, "tag_name");
            string name = ReadString(root, "name");
            string body = ReadString(root, "body");
            string htmlUrl = ReadString(root, "html_url");
            string published = ReadString(root, "published_at");

            if (string.IsNullOrWhiteSpace(tag))
            {
                return new UpdateCheckResult(UpdateStatus.Failed, "GitHub 返回的 Release 数据缺少版本号。");
            }

            string latestVersion = NormalizeVersion(tag);
            string releaseUrl = IsAllowedGitHubUrl(htmlUrl) ? htmlUrl : AppInfo.GitHubReleasesPage;
            bool newer = CompareVersions(latestVersion, AppInfo.Version) > 0;

            if (newer)
            {
                return new UpdateCheckResult(
                    UpdateStatus.UpdateAvailable,
                    $"发现新版本 v{latestVersion}（当前 v{AppInfo.Version}）",
                    tag, latestVersion,
                    string.IsNullOrWhiteSpace(name) ? $"v{latestVersion}" : name,
                    body, releaseUrl, published);
            }

            return new UpdateCheckResult(
                UpdateStatus.UpToDate,
                $"已是最新版本（v{AppInfo.Version}）",
                tag, latestVersion,
                string.IsNullOrWhiteSpace(name) ? $"v{latestVersion}" : name,
                body, releaseUrl, published);
        }
        catch (TaskCanceledException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, "检查更新超时（8 秒），请检查网络后重试。");
        }
        catch (HttpRequestException ex)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, "无法连接 GitHub：" + ex.Message);
        }
        catch (JsonException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, "GitHub 返回的数据格式异常。");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, "检查更新失败：" + ex.Message);
        }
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