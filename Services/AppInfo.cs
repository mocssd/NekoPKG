// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Services;

/// <summary>应用级常量：作者、版本、仓库地址与许可信息统一在此维护。</summary>
public static class AppInfo
{
    public const string Author = "mocssd";
    public const string ProductName = "NekoPKG 猫娘壁纸工坊";
    public const string Version = "1.1.0";

    // 仓库地址占位：确认上传时只需修改这里与 README 中的链接。
    public const string GitHubOwner = "mocssd";
    public const string GitHubRepo = "NekoPKG";

    public static string GitHubRepoUrl => $"https://github.com/{GitHubOwner}/{GitHubRepo}";
    public static string GitHubReleasesPage => $"{GitHubRepoUrl}/releases";
    public static string GitHubReleasesLatestApi => $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";

    public const string LicenseName = "CC BY-NC 4.0";
    public const string LicenseUrl = "https://creativecommons.org/licenses/by-nc/4.0/";
    public const string LicenseSummary = "非商业许可 · 二次开发须保留 mocssd 署名";

    public const string RepkgExpectedVersion = "0.4.0";
    public const string RepkgExpectedSha256 = "B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1";
}