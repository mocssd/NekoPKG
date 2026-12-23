// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

public partial class ComponentDownloadDialog : Window
{
    private readonly RepkgDownloadPlan _plan;
    private readonly bool _autoStart;
    private readonly bool _requireDisclaimer;
    private CancellationTokenSource? _cts;
    private bool _downloading;

    public bool Installed { get; private set; }
    public RepkgInstallResult? InstallResult { get; private set; }

    public ComponentDownloadDialog(ThirdPartyCheckResult checkResult)
        : this(
            RepkgDownloader.PinnedPlan,
            title: LocalizationService.T("Component.Title.Default"),
            message: BuildMessage(checkResult),
            autoStart: !(checkResult.Found && checkResult.HashMatch && checkResult.VersionMatch),
            requireDisclaimer: !(checkResult.Found && checkResult.HashMatch && checkResult.VersionMatch))
    {
    }

    public ComponentDownloadDialog(RepkgDownloadPlan plan, string title, string message, bool autoStart = true, bool requireDisclaimer = false)
    {
        _plan = plan;
        _autoStart = autoStart;
        _requireDisclaimer = requireDisclaimer;
        InitializeComponent();

        TxtTitle.Text = title;
        TxtMessage.Text = message;
        ConfigurePlanUi();

        if (_requireDisclaimer)
        {
            ShowDisclaimerStep();
        }
        else
        {
            ApplyDownloadHeader();
            if (_autoStart)
                Loaded += (_, _) => _ = StartDownloadAsync();
        }
    }

    private static string BuildMessage(ThirdPartyCheckResult result)
    {
        if (!result.Found)
        {
            return LocalizationService.F("Component.Msg.Missing", AppInfo.RepkgExpectedVersion);
        }

        if (!result.HashMatch)
        {
            return LocalizationService.F("Component.Msg.HashMismatch", AppInfo.RepkgExpectedVersion);
        }

        if (!result.VersionMatch)
        {
            string actual = string.IsNullOrWhiteSpace(result.ShortVersion)
                ? LocalizationService.T("Diag.NotFound")
                : result.ShortVersion;
            string expected = string.IsNullOrWhiteSpace(result.ExpectedVersion) ? AppInfo.RepkgExpectedVersion : result.ExpectedVersion;
            return LocalizationService.F("Component.Msg.VersionMismatch", actual, expected, AppInfo.RepkgExpectedVersion);
        }

        return LocalizationService.T("Component.Msg.Ready");
    }

    private static string BuildDefaultComponentDisclaimer()
        => LocalizationService.F("Component.Disclaimer", AppInfo.RepkgExpectedVersion, AppInfo.RepkgReleaseTag);

    private void ConfigurePlanUi()
    {
        TxtTitle.Text = _plan.RecordTrust ? TxtTitle.Text : LocalizationService.F("Component.Plan.DefaultTitle", _plan.Version);
        TxtSourceInfo.Text = _plan.RecordTrust
            ? LocalizationService.F("Component.Plan.Source.New", _plan.Tag)
            : LocalizationService.F("Component.Plan.Source.Default", _plan.Tag, _plan.Version);
        TxtDownloadInfo.Text = LocalizationService.F("Component.Plan.Download", _plan.AssetName);
        TxtVerifyInfo.Text = _plan.RecordTrust
            ? LocalizationService.F("Component.Plan.Verify.New", _plan.Version)
            : LocalizationService.F("Component.Plan.Verify.Default", _plan.Version);
        TxtBackupInfo.Text = LocalizationService.T("Component.Plan.Backup");
        TxtPrivacyHint.Text = LocalizationService.T("Component.Plan.PrivacyHint");
    }

    private void ApplyDownloadHeader()
    {
        if (_plan.RecordTrust)
        {
            TxtHeaderTitle.Text = LocalizationService.F("Component.Header.DownloadingNew", _plan.Version);
            TxtHeaderSubtitle.Text = LocalizationService.T("Component.Header.DownloadingNewSub");
        }
        else
        {
            TxtHeaderTitle.Text = LocalizationService.F("Component.Header.DownloadingDefault", _plan.Version);
            TxtHeaderSubtitle.Text = LocalizationService.T("Component.Header.DownloadingDefaultSub");
        }
    }

    private void ShowDisclaimerStep()
    {
        TxtHeaderTitle.Text = LocalizationService.T("Component.Header.Disclaimer");
        TxtHeaderSubtitle.Text = LocalizationService.T("Component.Header.DisclaimerSub");
        TxtDisclaimerSummary.Text = LocalizationService.F("Component.DisclaimerSummary", _plan.Version, _plan.AssetName);
        TxtDisclaimer.Text = BuildDefaultComponentDisclaimer();

        DisclaimerPanel.Visibility = Visibility.Visible;
        DownloadPanel.Visibility = Visibility.Collapsed;
        BtnAgreeDownload.Visibility = Visibility.Visible;
        BtnDownload.Visibility = Visibility.Collapsed;
        BtnSecondary.Content = LocalizationService.T("Component.Button.NotNow");
        BtnSecondary.IsEnabled = true;
        BtnSecondary.Visibility = Visibility.Visible;
        BtnOpenRelease.Visibility = Visibility.Visible;
        BtnClose.IsEnabled = true;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void BtnAgreeDownload_Click(object sender, RoutedEventArgs e)
    {
        if (_downloading || Installed) return;

        DisclaimerPanel.Visibility = Visibility.Collapsed;
        DownloadPanel.Visibility = Visibility.Visible;
        BtnAgreeDownload.Visibility = Visibility.Collapsed;
        ApplyDownloadHeader();
        _ = StartDownloadAsync();
    }

    private void BtnDownload_Click(object sender, RoutedEventArgs e)
    {
        if (Installed)
        {
            DialogResult = true;
            return;
        }
        _ = StartDownloadAsync();
    }

    private async Task StartDownloadAsync()
    {
        if (_downloading || Installed) return;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        _downloading = true;
        BtnAgreeDownload.Visibility = Visibility.Collapsed;
        BtnDownload.Visibility = Visibility.Collapsed;
        BtnDownload.IsEnabled = false;
        BtnSecondary.Content = LocalizationService.T("Component.Button.CancelDownload");
        BtnSecondary.IsEnabled = true;
        BtnSecondary.Visibility = Visibility.Visible;
        BtnClose.IsEnabled = false;
        DownloadProgress.Value = 0;
        TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
        TxtDownloadStatus.Text = LocalizationService.T("Component.DownloadStatus.Preparing");

        var progress = new Progress<RepkgDownloadProgress>(p =>
        {
            if (!_downloading) return;
            DownloadProgress.Value = Math.Clamp(p.Percent, 0, 100);
            TxtDownloadStatus.Text = p.Stage;
        });

        try
        {
            var result = await RepkgDownloader.DownloadAndInstallAsync(_plan, progress, ct);
            _downloading = false;
            Installed = true;
            InstallResult = result;
            DownloadProgress.Value = 100;
            TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "SuccessTextBrush");
            TxtDownloadStatus.Text = result.TrustRecorded
                ? LocalizationService.F("Component.Status.InstalledTrust", result.Version, ShortHash(result.ExeSha256))
                : LocalizationService.F("Component.Status.InstalledDefault", result.Version);
            BtnDownload.Visibility = Visibility.Collapsed;
            BtnSecondary.Visibility = Visibility.Collapsed;
            BtnClose.IsEnabled = true;
            TxtTitle.Text = LocalizationService.T(result.TrustRecorded ? "Component.Title.Updated" : "Component.Title.Installed");
            TxtMessage.Text = result.TrustRecorded
                ? LocalizationService.F("Component.Msg.InstalledTrust", result.Version)
                : LocalizationService.F("Component.Msg.InstalledDefault", result.Version);
            try { DialogResult = true; } catch { Close(); }
        }
        catch (OperationCanceledException)
        {
            _downloading = false;
            ResetAfterFailure(LocalizationService.T("Component.Status.Canceled"));
        }
        catch (Exception ex)
        {
            _downloading = false;
            ResetAfterFailure(LocalizationService.F("Component.Status.Failed", ex.Message));
        }
    }

    private void ResetAfterFailure(string message)
    {
        DisclaimerPanel.Visibility = Visibility.Collapsed;
        DownloadPanel.Visibility = Visibility.Visible;
        BtnAgreeDownload.Visibility = Visibility.Collapsed;
        BtnDownload.Visibility = Visibility.Visible;
        BtnDownload.IsEnabled = true;
        BtnDownload.Content = LocalizationService.T("Component.Button.RetryDownload");
        BtnSecondary.Content = LocalizationService.T("Component.Button.Close");
        BtnSecondary.IsEnabled = true;
        BtnSecondary.Visibility = Visibility.Visible;
        BtnClose.IsEnabled = true;
        DownloadProgress.Value = 0;
        TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
        TxtDownloadStatus.Text = message;
    }

    private void BtnOpenRelease_Click(object sender, RoutedEventArgs e)
    {
        string url = GitHubUpdateService.IsAllowedGitHubUrl(_plan.ReleaseUrl)
            ? _plan.ReleaseUrl
            : AppInfo.RepkgReleasesPage;
        if (!GitHubUpdateService.IsAllowedGitHubUrl(url))
        {
            ShowLinkError(LocalizationService.T("Component.Link.Invalid"));
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowLinkError(LocalizationService.F("Component.Link.OpenFailed", ex.Message));
        }
    }

    private void ShowLinkError(string message)
    {
        TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
        TxtDownloadStatus.Text = message;
    }

    private void BtnSecondary_Click(object sender, RoutedEventArgs e)
    {
        if (_downloading)
        {
            CancelDownload();
            return;
        }
        Close();
    }

    private void Window_Close_Click(object sender, RoutedEventArgs e)
    {
        if (_downloading)
        {
            CancelDownload();
            return;
        }
        Close();
    }

    private void CancelDownload()
    {
        try
        {
            _cts?.Cancel();
            BtnSecondary.IsEnabled = false;
            TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
            TxtDownloadStatus.Text = LocalizationService.T("Component.Status.Canceling");
        }
        catch { }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_downloading)
        {
            e.Cancel = true;
            CancelDownload();
        }
        base.OnClosing(e);
    }

    private static string ShortHash(string hash)
        => hash.Length <= 20 ? hash : hash[..16] + "…";
}