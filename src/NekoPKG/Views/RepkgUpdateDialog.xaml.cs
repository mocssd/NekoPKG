// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

public partial class RepkgUpdateDialog : Window
{
    private readonly RepkgReleaseInfo _release;
    private readonly string _version;

    public bool Confirmed { get; private set; }
    public RepkgReleaseInfo Release => _release;

    public RepkgUpdateDialog(RepkgReleaseInfo release, string currentVersion)
    {
        _release = release;
        _version = string.IsNullOrWhiteSpace(release.Version) ? release.Tag : release.Version;

        InitializeComponent();

        TxtHeadline.Text = LocalizationService.F("RepkgUpdate.Headline", _version);
        TxtMeta.Text = LocalizationService.F("RepkgUpdate.Meta", currentVersion, _version);
        TxtReleaseName.Text = LocalizationService.F("RepkgUpdate.ReleaseName", release.Name ?? "");
        TxtRepoUrl.Text = LocalizationService.F("RepkgUpdate.RepoInfo", AppInfo.RepkgRepoUrl, release.ReleaseUrl ?? "");

        if (string.IsNullOrWhiteSpace(release.AssetUrl))
        {
            TxtPrompt.Text = LocalizationService.T("RepkgUpdate.Prompt.Manual");
            TxtAssetInfo.Text = LocalizationService.T("RepkgUpdate.Asset.None");
            BtnGoDownload.Visibility = Visibility.Collapsed;
            TxtPlanSummary.Text = LocalizationService.T("RepkgUpdate.Plan.Manual");
        }
        else
        {
            TxtPrompt.Text = LocalizationService.T("RepkgUpdate.Prompt.Download");
            TxtAssetInfo.Text = LocalizationService.F("RepkgUpdate.Asset.Download", release.AssetName ?? "");
            TxtPlanSummary.Text = LocalizationService.F("RepkgUpdate.Plan.Download", _version, release.AssetName ?? "");
        }

        TxtDisclaimer.Text = BuildDisclaimer(_version);
    }

    private static string BuildDisclaimer(string version)
        => LocalizationService.F("RepkgUpdate.Disclaimer", version);

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void Window_Close_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnLater_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnGoDownload_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_release.AssetUrl))
        {
            ShowError(LocalizationService.T("RepkgUpdate.Error.NoAsset"));
            return;
        }

        Step1Panel.Visibility = Visibility.Collapsed;
        Step1Buttons.Visibility = Visibility.Collapsed;
        Step2Panel.Visibility = Visibility.Visible;
        Step2Buttons.Visibility = Visibility.Visible;
        TxtHeaderTitle.Text = LocalizationService.T("RepkgUpdate.Header.Disclaimer");
        TxtHeaderSubtitle.Text = LocalizationService.T("RepkgUpdate.Header.DisclaimerSub");
    }

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        Step2Panel.Visibility = Visibility.Collapsed;
        Step2Buttons.Visibility = Visibility.Collapsed;
        Step1Panel.Visibility = Visibility.Visible;
        Step1Buttons.Visibility = Visibility.Visible;
        TxtHeaderTitle.Text = LocalizationService.T("RepkgUpdate.Header");
        TxtHeaderSubtitle.Text = LocalizationService.T("RepkgUpdate.HeaderSubtitle");
    }

    private void BtnAgreeDownload_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = true;
        DialogResult = true;
    }

    private void BtnOpenRelease_Click(object sender, RoutedEventArgs e)
    {
        string url = GitHubUpdateService.IsAllowedGitHubUrl(_release.ReleaseUrl)
            ? _release.ReleaseUrl
            : AppInfo.RepkgReleasesPage;
        if (!GitHubUpdateService.IsAllowedGitHubUrl(url))
        {
            ShowError(LocalizationService.T("RepkgUpdate.Link.Invalid"));
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowError(LocalizationService.F("RepkgUpdate.Link.OpenFailed", ex.Message));
        }
    }

    private void ShowError(string message)
    {
        bool onStep2 = Step2Panel.Visibility == Visibility.Visible;
        var target = onStep2 ? TxtStep2Error : TxtStep1Error;
        target.Text = message;
        target.Visibility = Visibility.Visible;
    }
}