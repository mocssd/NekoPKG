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
            title: "核心解包组件 RePKG.exe",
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
            return $"未在本程序目录找到核心解包组件 RePKG.exe。NekoPKG 的界面、壁纸检测与图片预览可以正常使用，但提取/解包 .pkg、.mpkg 文件必须调用这个第三方组件。\n\nRePKG {AppInfo.RepkgExpectedVersion} 是 NekoPKG 的默认组件，其压缩包与 RePKG.exe 的 SHA-256 基准已内置在 NekoPKG.exe 中。确认免责声明后，程序将从 GitHub 官方 Release 下载 RePKG {AppInfo.RepkgExpectedVersion}，校验内置 SHA-256 后安装到 NekoPKG.exe 所在目录。";
        }

        if (!result.HashMatch)
        {
            return $"检测到本地的 RePKG.exe 与内置 {AppInfo.RepkgExpectedVersion} 基准或本地可信记录的 SHA-256 不一致，文件可能已被修改、替换或损坏。为安全起见，本工具已停止调用该文件。\n\n确认免责声明后，程序将从 GitHub 官方 Release 下载默认组件 RePKG {AppInfo.RepkgExpectedVersion}，核对 NekoPKG.exe 内置的压缩包与 RePKG.exe SHA-256 后进行修复（现有文件会先备份为 RePKG.exe.bak）。";
        }

        if (!result.VersionMatch)
        {
            string actual = string.IsNullOrWhiteSpace(result.ShortVersion) ? "无法读取" : result.ShortVersion;
            string expected = string.IsNullOrWhiteSpace(result.ExpectedVersion) ? AppInfo.RepkgExpectedVersion : result.ExpectedVersion;
            return $"本地 RePKG.exe 的哈希通过，但版本号为 {actual}，与记录版本 {expected} 不一致。\n\n确认免责声明后，程序将从 GitHub 官方 Release 下载默认组件 RePKG {AppInfo.RepkgExpectedVersion}，核对 NekoPKG.exe 内置的压缩包与 RePKG.exe SHA-256 后进行修复（现有文件会先备份为 RePKG.exe.bak）。";
        }

        return "核心解包组件已就绪，无需下载。";
    }

    private static string BuildDefaultComponentDisclaimer() =>
        $"""
请注意：

RePKG.exe 是由 NotScuffed 独立开发的第三方组件，不是 NekoPKG 的官方组件。RePKG {AppInfo.RepkgExpectedVersion} 是 NekoPKG 的默认核心解包组件；其 RePKG.zip 与 RePKG.exe 的 SHA-256 基准已内置在 NekoPKG.exe 中，不读取磁盘校验文件，也不从网络获取校验值。

你即将从第三方 GitHub 官方发布页（notscuffed/repkg 的 {AppInfo.RepkgReleaseTag}）下载默认组件 RePKG {AppInfo.RepkgExpectedVersion}。本工具作者未对该组件进行代码审计、安全性验证或兼容性测试，也无法保证上游账号、发布页、下载链接或文件未被篡改、投毒、下架或存在缺陷。

继续下载即表示你已知晓并同意：

1. 是否下载、安装和使用该第三方组件由你自行决定，并自行承担全部风险；
2. 本工具只会从 GitHub 官方地址下载，并在本机于内存中校验 RePKG.zip 与其中 RePKG.exe 的 SHA-256；两项均与 NekoPKG.exe 内置的 {AppInfo.RepkgExpectedVersion} 基准一致后，才会安装到程序目录；
3. 内置哈希用于核对下载内容是否与 NekoPKG 固定的默认组件一致，不等同于开发者签名、代码审计结论或安全担保；
4. 若程序目录已有 RePKG.exe，会先备份为 RePKG.exe.bak（重名时追加时间戳）；安装失败会回滚，{AppInfo.RepkgExpectedVersion} 作为默认组件不会写入本地新版本可信记录；
5. 因下载、安装或使用该第三方组件导致的任何数据丢失、程序异常、账号风险、法律纠纷或其他损失，均由你自行承担，本工具作者不承担任何责任；
6. 如不需要或不确定，请选择“暂不下载”或关闭本窗口，也可点击“前往 GitHub 发布页”自行核实或手动下载。

点击“我已知晓，继续下载”即表示你已完整阅读、理解并同意上述全部内容。
""";

    private void ConfigurePlanUi()
    {
        TxtTitle.Text = _plan.RecordTrust ? TxtTitle.Text : $"默认组件 RePKG {_plan.Version}";
        TxtSourceInfo.Text = _plan.RecordTrust
            ? $"• 官方来源：GitHub 上的 notscuffed/repkg 发布页（{_plan.Tag}），不经过任何第三方镜像或网盘。"
            : $"• 官方来源：GitHub 上的 notscuffed/repkg 发布页（{_plan.Tag}），默认组件 RePKG {_plan.Version} 只从该官方地址获取，不经过任何第三方镜像或网盘。";
        TxtDownloadInfo.Text = $"• 下载内容：{_plan.AssetName}；仅读取 RePKG.exe，不会执行压缩包中的其他文件。";
        TxtVerifyInfo.Text = _plan.RecordTrust
            ? $"• 安全校验：下载后在本机计算压缩包与 RePKG.exe 的 SHA-256，并将 RePKG {_plan.Version} 的哈希写入本地可信记录；确认记录成功后才会完成安装。"
            : $"• 安全校验：压缩包与 RePKG.exe 均核对 NekoPKG.exe 内置的 SHA-256（默认组件 RePKG {_plan.Version}）；内置基准不读取磁盘校验文件，也不从网络获取，全部通过后才会写入程序目录。";
        TxtBackupInfo.Text = "• 备份策略：若程序目录已有 RePKG.exe，会先备份为 RePKG.exe.bak（重名时追加时间戳），再替换为新文件；失败时回滚。";
        TxtPrivacyHint.Text = "你已阅读并确认第三方组件免责声明；程序只会访问 GitHub 官方地址，不携带账号、Cookie、Steam 信息、本机路径或设置数据。";
    }

    private void ApplyDownloadHeader()
    {
        if (_plan.RecordTrust)
        {
            TxtHeaderTitle.Text = $"正在下载 RePKG {_plan.Version}";
            TxtHeaderSubtitle.Text = "已确认第三方组件免责声明，将自动下载并记录 SHA-256，喵～";
        }
        else
        {
            TxtHeaderTitle.Text = $"正在下载默认组件 RePKG {_plan.Version}";
            TxtHeaderSubtitle.Text = "已确认第三方组件免责声明，将下载并校验 NekoPKG.exe 内置 SHA-256，喵～";
        }
    }

    private void ShowDisclaimerStep()
    {
        TxtHeaderTitle.Text = "请注意……";
        TxtHeaderSubtitle.Text = "下载默认组件前请阅读以下第三方组件免责声明，确认后才会开始下载";
        TxtDisclaimerSummary.Text = $"即将下载：默认组件 RePKG {_plan.Version}（{_plan.AssetName}） · 压缩包与 RePKG.exe 的 SHA-256 已内置于 NekoPKG.exe";
        TxtDisclaimer.Text = BuildDefaultComponentDisclaimer();

        DisclaimerPanel.Visibility = Visibility.Visible;
        DownloadPanel.Visibility = Visibility.Collapsed;
        BtnAgreeDownload.Visibility = Visibility.Visible;
        BtnDownload.Visibility = Visibility.Collapsed;
        BtnSecondary.Content = "暂不下载";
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
        BtnSecondary.Content = "取消下载";
        BtnSecondary.IsEnabled = true;
        BtnSecondary.Visibility = Visibility.Visible;
        BtnClose.IsEnabled = false;
        DownloadProgress.Value = 0;
        TxtDownloadStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
        TxtDownloadStatus.Text = "正在准备自动下载…";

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
                ? $"RePKG {result.Version} 已安装，SHA-256 已记录：{ShortHash(result.ExeSha256)}"
                : $"下载并校验通过，RePKG {result.Version} 已安装到程序目录。";
            BtnDownload.Visibility = Visibility.Collapsed;
            BtnSecondary.Visibility = Visibility.Collapsed;
            BtnClose.IsEnabled = true;
            TxtTitle.Text = result.TrustRecorded ? "第三方组件已更新" : "核心组件已安装完成";
            TxtMessage.Text = result.TrustRecorded
                ? $"RePKG {result.Version} 已安装到 NekoPKG.exe 同目录，压缩包与可执行文件的 SHA-256 已写入本地可信记录。"
                : $"默认组件 RePKG {result.Version} 已通过压缩包与可执行文件双重内置 SHA-256 校验，并安装到 NekoPKG.exe 同目录。";
            try { DialogResult = true; } catch { Close(); }
        }
        catch (OperationCanceledException)
        {
            _downloading = false;
            ResetAfterFailure("已取消下载，程序目录未发生更改。");
        }
        catch (Exception ex)
        {
            _downloading = false;
            ResetAfterFailure("下载或安装失败：" + ex.Message);
        }
    }

    private void ResetAfterFailure(string message)
    {
        DisclaimerPanel.Visibility = Visibility.Collapsed;
        DownloadPanel.Visibility = Visibility.Visible;
        BtnAgreeDownload.Visibility = Visibility.Collapsed;
        BtnDownload.Visibility = Visibility.Visible;
        BtnDownload.IsEnabled = true;
        BtnDownload.Content = "重试下载";
        BtnSecondary.Content = "关闭";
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
            ShowLinkError("发布页地址无效，已取消打开。");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowLinkError("无法打开浏览器：" + ex.Message);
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
            TxtDownloadStatus.Text = "正在取消下载…";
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