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
                TxtHeaderTitle.Text = LocalizationService.T("Update.Header.Found");
                TxtHeaderSubtitle.Text = LocalizationService.T("Update.Header.FoundSub");
                TxtHeadline.Text = LocalizationService.F("Update.Headline.New", result.LatestVersion);
                NotesPanel.Visibility = Visibility.Visible;
                TxtReleaseNotes.Text = BuildNotes(result.ReleaseNotes);
                LinkPanel.Visibility = Visibility.Visible;
                DownloadRow.Visibility = Visibility.Visible;
                BtnOpenRelease.Visibility = Visibility.Visible;
                break;

            case UpdateStatus.UpToDate:
                TxtHeaderTitle.Text = LocalizationService.T("Update.UpToDateHeader");
                TxtHeaderSubtitle.Text = LocalizationService.T("Update.UpToDateSub");
                TxtHeadline.Text = LocalizationService.F("Update.Status.UpToDate", AppInfo.Version);
                NotesPanel.Visibility = Visibility.Collapsed;
                LinkPanel.Visibility = Visibility.Visible;
                DownloadRow.Visibility = Visibility.Collapsed;
                BtnOpenRelease.Visibility = Visibility.Visible;
                break;

            default:
                bool noRelease = result.Status == UpdateStatus.NoRelease;
                TxtHeaderTitle.Text = LocalizationService.T(noRelease ? "Update.NoReleaseHeader" : "Update.FailedHeader");
                TxtHeaderSubtitle.Text = LocalizationService.T(noRelease ? "Update.NoReleaseSub" : "Update.FailedSub");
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

        var parts = new List<string> { LocalizationService.F("Update.Meta.Current", AppInfo.Version) };
        if (!string.IsNullOrWhiteSpace(result.LatestVersion))
            parts.Add(LocalizationService.F("Update.Meta.Latest", result.LatestVersion));
        if (DateTimeOffset.TryParse(result.PublishedAt, out var published))
            parts.Add(LocalizationService.F("Update.Meta.Published", published.ToLocalTime().ToString("yyyy-MM-dd")));
        return string.Join(" · ", parts);
    }

    private static string BuildNotes(string? notes)
    {
        string text = (notes ?? "").Trim();
        if (text.Length == 0)
            return LocalizationService.T("Update.NotesEmpty");
        if (text.Length > MaxReleaseNotesLength)
            text = text[..MaxReleaseNotesLength] + LocalizationService.T("Update.NotesTruncated");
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
            ShowLinkError(LocalizationService.T("Update.Link.Invalid"));
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = url!, UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            ShowLinkError(LocalizationService.F("Update.Link.OpenFailed", ex.Message));
            return false;
        }
    }

    private void ShowLinkError(string message)
    {
        TxtError.Text = message;
        TxtError.Visibility = Visibility.Visible;
    }
}