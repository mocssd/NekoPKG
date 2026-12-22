// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Diagnostics;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

public partial class UpdateDialog : Window
{
    private const int MaxReleaseNotesLength = 2000;

    private readonly string _repoUrl = AppInfo.GitHubRepoUrl;
    private readonly string _releaseUrl;
    private readonly string _downloadUrl;

    public UpdateDialog(UpdateCheckResult result)
    {
        InitializeComponent();
        Height = result.Status == UpdateStatus.UpdateAvailable ? 640 : 520;

        _releaseUrl = GitHubUpdateService.IsAllowedGitHubUrl(result.ReleaseUrl)
            ? result.ReleaseUrl!
            : AppInfo.GitHubReleasesPage;
        _downloadUrl = GitHubUpdateService.IsAllowedGitHubUrl(result.DownloadUrl)
            ? result.DownloadUrl!
            : _releaseUrl;

        LinkRepo.Inlines.Add(new Run(_repoUrl));
        LinkRepo.ToolTip = _repoUrl;
        LinkDownload.Inlines.Add(new Run(_downloadUrl));
        LinkDownload.ToolTip = _downloadUrl;

        Configure(result);
    }

    private void Configure(UpdateCheckResult result)
    {
        TxtMeta.Text = BuildMeta(result);
        TxtMeta.Visibility = string.IsNullOrWhiteSpace(TxtMeta.Text) ? Visibility.Collapsed : Visibility.Visible;

        switch (result.Status)
        {
            case UpdateStatus.UpdateAvailable:
                TxtHeaderTitle.Text = "发现新版本";
                TxtHeaderSubtitle.Text = "检测到新的 GitHub 发布版本，请核对后再更新，喵～";
                TxtHeadline.Text = $"发现新版本，版本号为 v{result.LatestVersion}";
                NotesPanel.Visibility = Visibility.Visible;
                TxtReleaseNotes.Text = BuildNotes(result.ReleaseNotes);
                LinkPanel.Visibility = Visibility.Visible;
                DownloadRow.Visibility = Visibility.Visible;
                BtnOpenRelease.Visibility = Visibility.Visible;
                break;

            case UpdateStatus.UpToDate:
                TxtHeaderTitle.Text = "已是最新版本";
                TxtHeaderSubtitle.Text = "当前版本已经是最新，无需更新，喵～";
                TxtHeadline.Text = result.Message;
                NotesPanel.Visibility = Visibility.Collapsed;
                LinkPanel.Visibility = Visibility.Visible;
                DownloadRow.Visibility = Visibility.Collapsed;
                BtnOpenRelease.Visibility = Visibility.Visible;
                break;

            default:
                bool noRelease = result.Status == UpdateStatus.NoRelease;
                TxtHeaderTitle.Text = noRelease ? "暂无可用版本" : "检查更新失败";
                TxtHeaderSubtitle.Text = noRelease ? "仓库尚未发布 Release。" : "暂时无法获取最新版本信息。";
                TxtHeadline.Text = result.Message;
                NotesPanel.Visibility = Visibility.Collapsed;
                LinkPanel.Visibility = Visibility.Collapsed;
                TxtSecurityHint.Visibility = noRelease ? Visibility.Visible : Visibility.Collapsed;
                BtnOpenRelease.Visibility = noRelease ? Visibility.Visible : Visibility.Collapsed;
                break;
        }
    }

    private static string BuildMeta(UpdateCheckResult result)
    {
        if (result.Status is not (UpdateStatus.UpdateAvailable or UpdateStatus.UpToDate))
            return "";

        var parts = new List<string> { $"当前版本 v{AppInfo.Version}" };
        if (!string.IsNullOrWhiteSpace(result.LatestVersion))
            parts.Add($"最新版本 v{result.LatestVersion}");
        if (DateTimeOffset.TryParse(result.PublishedAt, out var published))
            parts.Add($"发布于 {published.ToLocalTime():yyyy-MM-dd}");
        return string.Join(" · ", parts);
    }

    private static string BuildNotes(string? notes)
    {
        string text = (notes ?? "").Trim();
        if (text.Length == 0)
            return "该版本未填写更新说明，请点击“前往 GitHub 发布页”查看详情。";
        if (text.Length > MaxReleaseNotesLength)
            text = text[..MaxReleaseNotesLength] + "\n\n…（内容较长，完整说明请前往 GitHub 发布页查看）";
        return text;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void Window_Close_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnUnderstand_Click(object sender, RoutedEventArgs e) => Close();

    private void RepoLink_Click(object sender, RoutedEventArgs e) => OpenExternalUrl(_repoUrl);

    private void DownloadLink_Click(object sender, RoutedEventArgs e) => OpenExternalUrl(_downloadUrl);

    private void BtnOpenRelease_Click(object sender, RoutedEventArgs e)
    {
        if (OpenExternalUrl(_releaseUrl))
            Close();
    }

    private bool OpenExternalUrl(string? url)
    {
        if (!GitHubUpdateService.IsAllowedGitHubUrl(url))
        {
            ShowLinkError("链接地址无效，已取消打开。");
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = url!, UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            ShowLinkError("无法打开浏览器：" + ex.Message);
            return false;
        }
    }

    private void ShowLinkError(string message)
    {
        TxtError.Text = message;
        TxtError.Visibility = Visibility.Visible;
    }
}