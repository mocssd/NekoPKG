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

        TxtHeadline.Text = $"检测到新版本，版本号为 {_version} 版本";
        TxtMeta.Text = $"当前版本 v{currentVersion} · 最新版本 v{_version} · 上游仓库 notscuffed/repkg";
        TxtReleaseName.Text = $"发布名称：{release.Name}";
        TxtRepoUrl.Text = $"仓库地址：{AppInfo.RepkgRepoUrl}\nGitHub 发布页：{release.ReleaseUrl}";

        if (string.IsNullOrWhiteSpace(release.AssetUrl))
        {
            TxtPrompt.Text = "是否前往下载？未找到可自动下载的 RePKG 压缩包或可执行文件附件，请点击“前往 GitHub 发布页”手动查看。";
            TxtAssetInfo.Text = "未找到可自动下载的 RePKG 附件。";
            BtnGoDownload.Visibility = Visibility.Collapsed;
            TxtPlanSummary.Text = "请通过 GitHub 发布页手动查看该版本。";
        }
        else
        {
            TxtPrompt.Text = "是否前往下载？点击“前往下载”后，会先显示第三方组件免责声明；你需要阅读并确认后才会开始下载。程序只会从 GitHub 官方地址下载，并在本机计算、记录压缩包与 RePKG.exe 的 SHA-256。";
            TxtAssetInfo.Text = $"可下载附件：{release.AssetName}";
            TxtPlanSummary.Text = $"即将下载：RePKG {_version}（{release.AssetName}） · 安装成功后记录 SHA-256 至本地可信记录";
        }

        TxtDisclaimer.Text = BuildDisclaimer(_version);
    }

    private static string BuildDisclaimer(string version) =>
        $"""
请注意：

RePKG.exe 是由 NotScuffed 独立开发的第三方组件，不是 NekoPKG 的官方组件。你即将下载的 RePKG {version} 来自第三方 GitHub 发布页，本工具作者未对该版本进行代码审计、安全性验证或兼容性测试，也无法保证上游账号、发布页、下载链接或文件未被篡改、投毒、下架或存在缺陷。

继续下载即表示你已知晓并同意：

1. 是否下载、安装和使用该第三方新版本由你自行决定，并自行承担全部风险；
2. 本工具只会从 GitHub 官方地址下载，并在本机计算压缩包与 RePKG.exe 的 SHA-256；安装成功后会将该版本的哈希写入本机可信记录（%LOCALAPPDATA%\NekoPKG\repkg-trusted.json），供后续完整性校验使用；
3. 该哈希是你本次确认下载时在本机计算并记录的值，仅用于检测之后文件是否发生变化，不等同于开发者签名、代码审计结论或安全担保；
4. 因下载、安装或使用该第三方组件及其新版本导致的任何数据丢失、程序异常、账号风险、法律纠纷或其他损失，均由你自行承担，本工具作者不承担任何责任；
5. 如不需要或不确定，请选择“返回”或关闭本窗口，继续使用当前已通过校验的版本，或点击“前往 GitHub 发布页”自行核实。

点击“我已知晓，继续下载”即表示你已完整阅读、理解并同意上述全部内容。
""";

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
            ShowError("未找到可自动下载的附件，请前往 GitHub 发布页查看。");
            return;
        }

        Step1Panel.Visibility = Visibility.Collapsed;
        Step1Buttons.Visibility = Visibility.Collapsed;
        Step2Panel.Visibility = Visibility.Visible;
        Step2Buttons.Visibility = Visibility.Visible;
        TxtHeaderTitle.Text = "请注意……";
        TxtHeaderSubtitle.Text = "继续下载前请阅读以下第三方组件免责声明，确认后才会开始下载";
    }

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        Step2Panel.Visibility = Visibility.Collapsed;
        Step2Buttons.Visibility = Visibility.Collapsed;
        Step1Panel.Visibility = Visibility.Visible;
        Step1Buttons.Visibility = Visibility.Visible;
        TxtHeaderTitle.Text = "发现 RePKG 新版本";
        TxtHeaderSubtitle.Text = "检测到第三方组件的新版本，请确认是否下载，喵～";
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
            ShowError("发布页地址无效，已取消打开。");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowError("无法打开浏览器：" + ex.Message);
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