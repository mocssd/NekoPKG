// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Services;

/// <summary>应用级常量：作者、版本、仓库地址与许可信息统一在此维护。</summary>
public static class AppInfo
{
    public const string Author = "mocssd";
    public const string ProductName = "NekoPKG 猫娘壁纸工坊";
    public const string Version = "1.3.1";

    // 仓库地址占位：确认上传时只需修改这里与 README 中的链接。
    public const string GitHubOwner = "mocssd";
    public const string GitHubRepo = "NekoPKG";

    public static string GitHubRepoUrl => $"https://github.com/{GitHubOwner}/{GitHubRepo}";
    public static string GitHubReleasesPage => $"{GitHubRepoUrl}/releases";
    public static string GitHubReleasesLatestApi => $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";

    public const string LicenseName = "CC BY-NC 4.0";
    public const string LicenseUrl = "https://creativecommons.org/licenses/by-nc/4.0/";
    public const string LicenseSummary = "非商业许可 · 二次开发须保留 mocssd 署名";

    // 内置于 NekoPKG.exe 的 RePKG 0.4.0 可信基准：不读取磁盘上的校验文件，也不从网络获取。
    public const string RepkgExpectedVersion = "0.4.0";
    public const string RepkgExpectedSha256 = "B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1";

    // 官方下载来源：https://github.com/notscuffed/repkg/releases/tag/v0.4.0-alpha
    public const string RepkgRepoUrl = "https://github.com/notscuffed/repkg";
    public const string RepkgReleaseTag = "v0.4.0-alpha";
    public const string RepkgReleasePage = "https://github.com/notscuffed/repkg/releases/tag/v0.4.0-alpha";
    public const string RepkgDownloadUrl = "https://github.com/notscuffed/repkg/releases/download/v0.4.0-alpha/RePKG.zip";
    public const string RepkgZipExpectedSha256 = "ABE653915793C86E6D65DC6B4FDA0563BB396EC2945D91CFD127FE8DDA6B684A";
    public const string RepkgLatestReleaseApi = "https://api.github.com/repos/notscuffed/repkg/releases/latest";
    public static string RepkgReleasesPage => $"{RepkgRepoUrl}/releases";
}