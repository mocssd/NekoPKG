// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using NekoPKG.Models;
using NekoPKG.Services;
using NekoPKG.Views;

namespace NekoPKG;

public partial class MainWindow : Window
{
    private enum BusyMode { None, Scan, Extract }

    private readonly ObservableCollection<WallpaperItem> _items = new();
    private readonly ICollectionView _view;
    private readonly AppSettings _settings;

    private ScanResult? _scan;
    private WallpaperItem? _selected;
    private string _typeFilter = "all";
    private bool _busy;
    private bool _initialized;
    private bool _loadedOnce;
    private bool _syncingOnlyImages;
    private TaskCompletionSource<bool>? _engineCheckCompletion;
    private bool _promptingDownload;

    private string _repkgExe = "";
    private string _lastOutputDir = "";
    private string _toastActionPath = "";
    private string _pkgFilePath = "";
    private string _lastLogLine = "";
    private AppThemeMode _themeMode = AppThemeMode.Auto;
    private string? _lastReleaseUrl;
    private bool _checkingUpdate;
    private bool _checkingEngine;
    private bool _checkingRepkgUpdate;

    private DispatcherTimer? _toastTimer;
    private DispatcherTimer? _busyLogTimer;
    private DispatcherTimer? _pkgLogTimer;
    private DispatcherTimer? _themeTimer;
    private CancellationTokenSource? _extractCts;
    private readonly ConcurrentQueue<string> _pkgLogQueue = new();

    public MainWindow()
    {
        InitializeComponent();

        _settings = AppSettings.Load();

        double workW = SystemParameters.WorkArea.Width;
        double workH = SystemParameters.WorkArea.Height;
        Width = Math.Min(Math.Max(1020, _settings.WindowWidth), Math.Max(1020, workW));
        Height = Math.Min(Math.Max(680, _settings.WindowHeight), Math.Max(680, workH));

        _view = CollectionViewSource.GetDefaultView(_items);
        _view.Filter = FilterWallpaper;
        WallpaperList.ItemsSource = _view;

        // 初始化控件状态（这些赋值会触发事件，因此先初始化计时器与标志）
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6.5) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer?.Stop();
            ToastBar.Visibility = Visibility.Collapsed;
        };

        _busyLogTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _busyLogTimer.Tick += (_, _) =>
        {
            if (TxtBusyLog.Visibility == Visibility.Visible)
            {
                var line = _lastLogLine;
                if (!string.IsNullOrWhiteSpace(line))
                    TxtBusyLog.Text = line.Length > 86 ? line[..86] + "…" : line;
            }
        };

        _pkgLogTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        _pkgLogTimer.Tick += (_, _) => FlushPkgLog();

        // 每次启动随机显示一句猫娘台词（避免与上次重复）
        var nekoLine = NekoLines.Pick(_settings.LastNekoLineIndex);
        TxtMascotBubble.Text = nekoLine.Text;
        _settings.LastNekoLineIndex = nekoLine.Index;
        _settings.Save();

        // 深色模式：初始化主题选项与自动切换计时器
        _themeMode = ThemeManager.ParseMode(_settings.ThemeMode);
        ThemeAuto.IsChecked = _themeMode == AppThemeMode.Auto;
        ThemeLight.IsChecked = _themeMode == AppThemeMode.Light;
        ThemeDark.IsChecked = _themeMode == AppThemeMode.Dark;
        ThemeManager.Apply(_themeMode);
        UpdateThemeHint();

        _themeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _themeTimer.Tick += (_, _) => RefreshAutoTheme();
        _themeTimer.Start();
        Activated += (_, _) => RefreshAutoTheme();

        ChkOnlyImages.IsChecked = _settings.OnlyImages;
        ChkPkgOnlyImages.IsChecked = _settings.OnlyImages;
        TxtCustomPath.Text = _settings.CustomWallpaperPath;
        TxtPkgOut.Text = Path.Combine(_settings.OutputDirectory, "pkg_output");
        TxtCurrentVersion.Text = $"当前版本 v{AppInfo.Version} · 作者 {AppInfo.Author} · 许可 {AppInfo.LicenseName} · 永久免费，仅在 GitHub 发布";

        UpdateOutputPathUi();
        UpdateEulaStateUi();
        _initialized = true;
        SwitchPage("library");
        UpdateSelectionUi();
    }

    private void RefreshAutoTheme()
    {
        if (_themeMode != AppThemeMode.Auto) return;
        bool dark = ThemeManager.ShouldBeDark(AppThemeMode.Auto);
        if (dark != ThemeManager.IsDark)
            ThemeManager.Apply(AppThemeMode.Auto);
        UpdateThemeHint();
    }

    private void UpdateThemeHint()
    {
        if (TxtThemeHint == null) return;
        string modeText = _themeMode switch
        {
            AppThemeMode.Light => "始终浅色",
            AppThemeMode.Dark => "始终深色",
            _ => "自动（跟随本机时间）"
        };
        TxtThemeHint.Text = $"当前：{modeText} · 正在使用{(ThemeManager.IsDark ? "深色" : "浅色")}主题 · 本机时间 {DateTime.Now:HH:mm}（自动规则：08:00–18:00 浅色，18:00–08:00 深色）";
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized || sender is not RadioButton rb) return;
        _themeMode = rb.Name switch
        {
            "ThemeLight" => AppThemeMode.Light,
            "ThemeDark" => AppThemeMode.Dark,
            _ => AppThemeMode.Auto
        };
        _settings.ThemeMode = ThemeManager.ToSettingValue(_themeMode);
        _settings.Save();
        ThemeManager.Apply(_themeMode);
        UpdateThemeHint();
    }

    private void UpdateEulaStateUi()
    {
        if (TxtEulaState == null) return;
        TxtEulaState.Text = string.IsNullOrWhiteSpace(_settings.EulaAcceptedVersion)
            ? "尚未同意使用许可"
            : $"已同意使用许可 v{_settings.EulaAcceptedVersion}" +
              (string.IsNullOrWhiteSpace(_settings.EulaAcceptedAt) ? "" : $"（{_settings.EulaAcceptedAt}）");
    }

    private void ShowEula_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new EulaDialog(reviewMode: true) { Owner = this };
        dlg.ShowDialog();
    }

    // ===================== 窗口生命周期 =====================

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loadedOnce) return;
        _loadedOnce = true;

        await ScanLibraryAsync();
        _ = CheckEngineAsync(promptOnFailure: true);
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        try
        {
            _extractCts?.Cancel();
            _toastTimer?.Stop();
            _busyLogTimer?.Stop();
            _pkgLogTimer?.Stop();
            _themeTimer?.Stop();

            if (WindowState == WindowState.Normal)
            {
                _settings.WindowWidth = ActualWidth;
                _settings.WindowHeight = ActualHeight;
            }
            else
            {
                _settings.WindowWidth = RestoreBounds.Width;
                _settings.WindowHeight = RestoreBounds.Height;
            }
            _settings.CustomWallpaperPath = TxtCustomPath.Text.Trim();
            _settings.Save();
        }
        catch { }
    }

    private void Window_Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Window_Maximize(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Window_Close(object sender, RoutedEventArgs e) => Close();

    // ===================== 页面切换 =====================

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        if (sender is RadioButton rb && rb.Tag is string tag)
            SwitchPage(tag);
    }

    private void SwitchPage(string tag)
    {
        if (LibraryPage == null) return;
        LibraryPage.Visibility = tag == "library" ? Visibility.Visible : Visibility.Collapsed;
        PkgPage.Visibility = tag == "pkg" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;

        TxtBreadcrumb.Text = tag switch
        {
            "pkg" => "NekoPKG  /  PKG 手动提取",
            "settings" => "NekoPKG  /  设置与诊断",
            _ => "NekoPKG  /  壁纸库"
        };

        UIElement page = tag switch
        {
            "pkg" => PkgPage,
            "settings" => SettingsPage,
            _ => LibraryPage
        };
        AnimatePageIn(page);
    }

    private static void AnimatePageIn(UIElement page)
    {
        page.BeginAnimation(OpacityProperty, null);
        page.Opacity = 1;
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
        {
            FillBehavior = FillBehavior.Stop
        };
        page.BeginAnimation(OpacityProperty, anim);
    }

    // ===================== 环境检测与扫描 =====================

    private async void Rescan_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        await ScanLibraryAsync();
        if (!_busy && _scan != null)
        {
            ShowToast($"扫描完成：{_scan.Wallpapers.Count} 张壁纸，其中场景 {_scan.SceneCount} 张", false);
        }
    }

    private async Task ScanLibraryAsync()
    {
        if (_busy) return;

        SetBusy(true, BusyMode.Scan);
        SetSideStatus("检测中…", "StatusWarningBrush");
        TxtSideSteam.Text = "Steam：正在定位…";
        TxtSideStats.Text = "正在读取创意工坊…";

        try
        {
            string? custom = string.IsNullOrWhiteSpace(_settings.CustomWallpaperPath) ? null : _settings.CustomWallpaperPath;
            var scan = await Task.Run(() => SteamDetector.Scan(custom));
            _scan = scan;

            _selected = null;
            _items.Clear();
            foreach (var item in scan.Wallpapers)
                _items.Add(item);

            UpdateCountsAndStats();
            UpdateDiagnostics();
            UpdateSideStatus();
            UpdateSelectionUi();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            _scan = null;
            TxtEmptyTitle.Text = "扫描出错了";
            TxtEmptySub.Text = "喵…扫描时遇到问题：" + ex.Message + "\n可以到「设置与诊断」查看详情，或手动指定目录。";
            EmptyState.Visibility = Visibility.Visible;
            SetSideStatus("检测失败", "StatusErrorBrush");
            TxtSideSteam.Text = "Steam：检测异常";
            TxtSideStats.Text = ex.Message.Length > 40 ? ex.Message[..40] + "…" : ex.Message;
        }
        finally
        {
            SetBusy(false);
            ApplyFilter();
            UpdateActionButtonsEnabled();
        }
    }

    private async Task CheckEngineAsync(bool promptOnFailure = false)
    {
        if (_checkingEngine)
        {
            var running = _engineCheckCompletion;
            if (running != null) await running.Task;
            return;
        }

        _checkingEngine = true;
        _engineCheckCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (BtnRecheckEngine != null) BtnRecheckEngine.IsEnabled = false;
        ThirdPartyCheckResult? failedResult = null;

        try
        {
            TxtEngineStatus.Text = "正在检查 RePKG.exe…";
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
            var result = await ThirdPartyGuard.CheckAsync();
            bool valid = result.Found && result.HashMatch && result.VersionMatch;
            _repkgExe = valid ? result.FilePath : "";

            if (!result.Found)
            {
                TxtEngineStatus.Text = "未找到核心引擎 RePKG.exe";
                TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
                TxtEnginePath.Text = "将先显示第三方组件免责声明，确认后从 GitHub 官方 Release 下载并校验默认组件 RePKG 0.4.0（压缩包与 SHA-256 已内置于 NekoPKG.exe）；也可把 RePKG.exe 放到本程序（NekoPKG.exe）同一目录后点击“检测引擎与组件”。";
                TxtThirdPartyMeta.Text = "第三方组件：RePKG.exe（缺失）· 默认组件 RePKG 0.4.0（内置 SHA-256，MIT License）";
                TxtThirdPartyMeta.ToolTip = null;
                TxtEngineStatus.ToolTip = null;
                failedResult = result;
            }
            else
            {
                TxtEnginePath.Text = $"路径：{result.FilePath}";
                TxtEnginePath.ToolTip = result.FilePath;
                TxtEngineStatus.ToolTip = string.IsNullOrWhiteSpace(result.Version) ? null : result.Version;
                string expectedHash = RepkgTrustStore.GetProfiles()
                    .FirstOrDefault(p => string.Equals(p.Version, result.ExpectedVersion, StringComparison.OrdinalIgnoreCase))?.ExeSha256
                    ?? AppInfo.RepkgExpectedSha256;
                TxtThirdPartyMeta.ToolTip = "实际 SHA-256：" + result.ActualSha256 + "\n当前预期 SHA-256：" + expectedHash;

                if (!result.HashMatch)
                {
                    TxtEngineStatus.Text = "RePKG.exe 校验未通过（SHA-256 不匹配）";
                    TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
                    TxtThirdPartyMeta.Text = "第三方组件：" + result.Message;
                    failedResult = result;
                }
                else if (!result.VersionMatch)
                {
                    TxtEngineStatus.Text = "核心引擎哈希通过，但版本与预期不一致";
                    TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
                    TxtThirdPartyMeta.Text = "第三方组件：" + result.Message;
                    failedResult = result;
                }
                else
                {
                    TxtEngineStatus.Text = $"核心引擎已就绪 · RePKG {result.ShortVersion}";
                    TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "SuccessTextBrush");
                    TxtThirdPartyMeta.Text = "第三方组件：" + result.Message;
                }
            }
        }
        finally
        {
            _checkingEngine = false;
            _engineCheckCompletion?.TrySetResult(true);
            _engineCheckCompletion = null;
            if (BtnRecheckEngine != null) BtnRecheckEngine.IsEnabled = true;
        }

        if (promptOnFailure && failedResult != null)
            await PromptDownloadComponentAsync(failedResult);
    }

    private async Task PromptDownloadComponentAsync(ThirdPartyCheckResult failed)
    {
        if (_promptingDownload) return;
        _promptingDownload = true;
        try
        {
            var dlg = new ComponentDownloadDialog(failed) { Owner = this };
            bool? result = dlg.ShowDialog();
            if (result == true && dlg.Installed)
            {
                var installed = dlg.InstallResult;
                await CheckEngineAsync(promptOnFailure: false);
                if (installed != null)
                    ShowToast($"RePKG {installed.Version} 已安装并通过 SHA-256 校验（{ShortHash(installed.ExeSha256)}）", false);
                else
                    ShowToast("RePKG 已安装并通过双重 SHA-256 校验", false);
            }
        }
        finally
        {
            _promptingDownload = false;
        }
    }

    private async void RecheckEngine_Click(object sender, RoutedEventArgs e)
    {
        bool wasReady = !string.IsNullOrWhiteSpace(_repkgExe);
        await CheckEngineAsync(promptOnFailure: true);
        if (string.IsNullOrWhiteSpace(_repkgExe))
        {
            ShowToast("核心引擎仍未就绪，请按提示下载或手动放置 RePKG.exe。", false);
            return;
        }
        if (wasReady)
            ShowToast("已重新检测核心引擎与第三方组件", false);
        await CheckRepkgUpdateAsync();
    }

    private async Task CheckRepkgUpdateAsync()
    {
        if (_checkingRepkgUpdate) return;
        _checkingRepkgUpdate = true;
        if (BtnRecheckEngine != null) BtnRecheckEngine.IsEnabled = false;
        try
        {
            var release = await RepkgReleaseService.GetLatestAsync();
            if (release == null)
            {
                ShowToast("无法从 GitHub 获取 RePKG 最新版本信息，请稍后重试或前往发布页查看。", false);
                return;
            }

            // 以当前实际通过哈希+版本校验的 RePKG 版本为基准，避免旧的可信记录掩盖降级/修复后的实际版本。
            var localCheck = await ThirdPartyGuard.CheckAsync(_repkgExe);
            string currentVersion = localCheck.Found && localCheck.HashMatch && localCheck.VersionMatch
                ? (string.IsNullOrWhiteSpace(localCheck.ExpectedVersion) ? localCheck.ShortVersion : localCheck.ExpectedVersion)
                : RepkgTrustStore.GetHighestTrustedVersion();
            if (GitHubUpdateService.CompareVersions(release.Version, currentVersion) <= 0)
            {
                ShowToast($"当前 RePKG {currentVersion} 已是最新版本", false);
                return;
            }

            var prompt = new RepkgUpdateDialog(release, currentVersion) { Owner = this };
            bool? promptResult = prompt.ShowDialog();
            if (promptResult != true || !prompt.Confirmed)
                return;
            if (string.IsNullOrWhiteSpace(release.AssetUrl) || !GitHubUpdateService.IsAllowedGitHubUrl(release.AssetUrl))
            {
                ShowToast("未找到可自动下载的 RePKG 附件，请前往 GitHub 发布页手动查看。", false);
                return;
            }

            if (_promptingDownload)
            {
                ShowToast("组件下载窗口已打开，请先完成当前操作。", false);
                return;
            }

            _promptingDownload = true;
            try
            {
                var plan = new RepkgDownloadPlan(
                    release.Version,
                    release.Tag,
                    string.IsNullOrWhiteSpace(release.AssetName) ? "RePKG.zip" : release.AssetName,
                    release.AssetUrl,
                    release.AssetIsZip,
                    release.ReleaseUrl,
                    null,
                    null,
                    RecordTrust: true);
                var download = new ComponentDownloadDialog(
                    plan,
                    $"RePKG {release.Version} 新版本",
                    $"你已阅读并确认第三方组件免责声明。程序将自动从 GitHub 官方地址下载 RePKG {release.Version}，在本机计算并记录 SHA-256 后安装到 NekoPKG.exe 同目录。")
                {
                    Owner = this
                };
                bool? downloadResult = download.ShowDialog();
                if (downloadResult == true && download.Installed && download.InstallResult is { } installed)
                {
                    await CheckEngineAsync(promptOnFailure: false);
                    ShowToast($"RePKG {installed.Version} 已安装，SHA-256 已记录（{ShortHash(installed.ExeSha256)}）", false);
                }
                else
                {
                    ShowToast("未安装新版本 RePKG，本地可信记录未更改。", false);
                }
            }
            finally
            {
                _promptingDownload = false;
            }
        }
        finally
        {
            _checkingRepkgUpdate = false;
            if (BtnRecheckEngine != null) BtnRecheckEngine.IsEnabled = true;
        }
    }

    private static string ShortHash(string hash)
        => string.IsNullOrWhiteSpace(hash) ? "" : (hash.Length <= 20 ? hash : hash[..16] + "…");

    private void UpdateSideStatus()
    {
        if (_scan == null) return;
        bool ok = _scan.WallpaperEngineFound || _scan.WorkshopFound || _scan.Wallpapers.Count > 0;
        if (ok)
        {
            SetSideStatus(_scan.WallpaperEngineFound ? "检测正常" : "检测完成", "StatusSuccessBrush");
            TxtSideSteam.Text = $"Steam：{_scan.ShortSteamRoot}";
            TxtSideSteam.ToolTip = _scan.SteamRoots.Count > 0 ? string.Join("\n", _scan.SteamRoots) : "未找到 Steam 根目录";
            TxtSideStats.Text = $"{_scan.Libraries.Count} 个库 · {_scan.Wallpapers.Count} 张壁纸（场景 {_scan.SceneCount}）";
        }
        else
        {
            SetSideStatus("未找到壁纸", "StatusWarningBrush");
            TxtSideSteam.Text = "Steam：未找到";
            TxtSideSteam.ToolTip = null;
            TxtSideStats.Text = "可到「设置与诊断」手动指定目录";
        }
    }

    private void SetSideStatus(string text, string brushKey)
    {
        TxtSideStatus.Text = text;
        SideStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brushKey);
    }

    private void UpdateCountsAndStats()
    {
        int total = _items.Count;
        int scene = _items.Count(i => i.Type == "scene");
        int video = _items.Count(i => i.Type == "video");
        int web = _items.Count(i => i.Type == "web");
        int other = total - scene - video - web;

        LblChipAll.Text = $"全部 {total}";
        LblChipScene.Text = $"场景 {scene}";
        LblChipVideo.Text = $"视频 {video}";
        LblChipWeb.Text = $"网页 {web}";
        LblChipOther.Text = $"其他 {other}";

        TxtHeroScene.Text = $"场景 {scene}";
        TxtHeroAll.Text = $"壁纸 {total}";
        TxtHeroLib.Text = _scan is { Libraries.Count: > 0 }
            ? $"Steam 库 {_scan.Libraries.Count}"
            : (_scan?.ManualOverrideUsed == true ? "手动目录" : "Steam 库 0");
    }

    private void UpdateDiagnostics()
    {
        if (_scan == null)
        {
            TxtDiagSummary.Text = "尚未完成检测。";
            TxtDiagLog.Text = "";
            return;
        }

        bool ok = _scan.WallpaperEngineFound || _scan.WorkshopFound || _scan.Wallpapers.Count > 0;
        DiagBadge.SetResourceReference(Border.BackgroundProperty, ok ? "DiagSuccessBgBrush" : "DiagErrorBgBrush");
        TxtDiagBadge.SetResourceReference(TextBlock.ForegroundProperty, ok ? "DiagSuccessTextBrush" : "DiagErrorTextBrush");
        TxtDiagBadge.Text = ok ? "检测正常" : "未找到";

        var sb = new StringBuilder();
        sb.AppendLine($"Steam：{(_scan.SteamRoots.Count > 0 ? _scan.ShortSteamRoot : "未找到")}（{_scan.SteamRoots.Count} 个根目录）");
        sb.AppendLine($"Steam 库：{_scan.Libraries.Count} 个");
        sb.AppendLine($"Wallpaper Engine：{_scan.WallpaperEnginePath ?? "未找到"}");
        sb.AppendLine($"创意工坊 431960：{(_scan.WorkshopPaths.Count > 0 ? string.Join("；", _scan.WorkshopPaths) : "未找到")}");
        sb.AppendLine($"壁纸：{_scan.Wallpapers.Count} 张，其中场景 {_scan.SceneCount} 张" + (_scan.ManualOverrideUsed ? "（已应用手动目录）" : ""));
        TxtDiagSummary.Text = sb.ToString().TrimEnd();

        var detail = new StringBuilder();
        detail.AppendLine("Steam 根目录：");
        if (_scan.SteamRoots.Count == 0) detail.AppendLine("  （无）");
        foreach (var r in _scan.SteamRoots) detail.AppendLine("  · " + r);
        detail.AppendLine("Steam 库：");
        if (_scan.Libraries.Count == 0) detail.AppendLine("  （无）");
        foreach (var l in _scan.Libraries) detail.AppendLine("  · " + l);
        detail.AppendLine("创意工坊目录：");
        if (_scan.WorkshopPaths.Count == 0) detail.AppendLine("  （无）");
        foreach (var w in _scan.WorkshopPaths) detail.AppendLine("  · " + w);
        TxtDiagDetail.Text = detail.ToString().TrimEnd();

        TxtDiagLog.Text = string.Join("\n", _scan.Logs);
    }

    // ===================== 筛选与搜索 =====================

    private bool FilterWallpaper(object obj)
    {
        if (obj is not WallpaperItem item) return false;

        if (_typeFilter != "all")
        {
            if (_typeFilter == "other")
            {
                if (item.Type is "scene" or "video" or "web") return false;
            }
            else if (!string.Equals(item.Type, _typeFilter, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        string q = TxtSearch?.Text?.Trim() ?? "";
        if (q.Length == 0) return true;

        return item.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
               || item.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
               || item.Source.Contains(q, StringComparison.OrdinalIgnoreCase)
               || item.TypeLabel.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyFilter()
    {
        if (_view == null || TxtCount == null) return;
        _view.Refresh();

        int visible = 0;
        foreach (var _ in _view) visible++;
        TxtCount.Text = visible == _items.Count ? $"{_items.Count} 张" : $"{visible} / {_items.Count} 张";

        if (!_busy && _scan != null && visible == 0)
        {
            EmptyState.Visibility = Visibility.Visible;
            if (_items.Count == 0)
            {
                if (_scan.WallpaperEngineFound || _scan.WorkshopFound)
                {
                    TxtEmptyTitle.Text = "没有发现壁纸";
                    TxtEmptySub.Text = "创意工坊里暂时没有可读取的壁纸。订阅一些场景壁纸后再刷新试试～";
                }
                else
                {
                    TxtEmptyTitle.Text = "没找到 Wallpaper Engine";
                    TxtEmptySub.Text = "自动检测没有找到安装目录或创意工坊目录。可以在「设置与诊断」里手动指定 wallpaper_engine 或 431960 目录，喵～";
                }
            }
            else
            {
                TxtEmptyTitle.Text = "没有符合条件的壁纸";
                TxtEmptySub.Text = "换个关键词或筛选标签试试看吧，喵～";
            }
        }
        else
        {
            EmptyState.Visibility = Visibility.Collapsed;
        }
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchPlaceholder == null || TxtSearch == null) return;
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(TxtSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
        if (_initialized) ApplyFilter();
    }

    private void Filter_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        if (sender is RadioButton rb && rb.Tag is string tag)
        {
            _typeFilter = tag;
            ApplyFilter();
        }
    }

    // ===================== 选中与操作栏 =====================

    private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_busy) return;
        if (sender is FrameworkElement fe && fe.DataContext is WallpaperItem item)
            SelectItem(item);
    }

    private void SelectItem(WallpaperItem item)
    {
        if (_selected != null) _selected.IsSelected = false;
        _selected = item;
        _selected.IsSelected = true;
        UpdateSelectionUi();
    }

    private void UpdateSelectionUi()
    {
        if (NoSelectionPanel == null) return;
        if (_selected == null)
        {
            NoSelectionPanel.Visibility = Visibility.Visible;
            SelectedPanel.Visibility = Visibility.Collapsed;
            return;
        }

        NoSelectionPanel.Visibility = Visibility.Collapsed;
        SelectedPanel.Visibility = Visibility.Visible;

        var item = _selected;
        TxtSelTitle.Text = item.Title;
        TxtSelTitle.ToolTip = item.Title;
        TxtSelMeta.Text = $"{item.TypeLabel} · {item.Subtitle}";
        SelPreviewBrush.ImageSource = item.Preview;

        string target = GetItemOutputPath(item);
        TxtActionOut.Text = target;
        TxtActionOut.ToolTip = target;

        bool can = item.CanExtract;
        BtnExtract.ToolTip = can
            ? "把这张场景壁纸解包为图片"
            : (item.Type == "scene" ? "该场景没有找到 .pkg 文件" : "仅场景（scene）类型支持用 RePKG 提取");
        BtnImport.ToolTip = can
            ? "把解包结果复制到 Wallpaper Engine 的 projects\\myprojects"
            : "仅场景类型支持导入壁纸编辑器";

        UpdateActionButtonsEnabled();
    }

    private void UpdateActionButtonsEnabled()
    {
        if (BtnExtractAll == null) return;
        bool hasExtractable = _items.Any(i => i.CanExtract);
        BtnExtractAll.IsEnabled = !_busy && hasExtractable;
        BtnSideRescan.IsEnabled = !_busy;
        BtnEmptyRescan.IsEnabled = !_busy;
        BtnPkgExtract.IsEnabled = !_busy;
        BtnPkgOpenOut.IsEnabled = !_busy;

        if (_selected != null)
        {
            bool can = _selected.CanExtract;
            BtnExtract.IsEnabled = !_busy && can;
            BtnImport.IsEnabled = !_busy && can;
            BtnOpenSource.IsEnabled = !_busy && Directory.Exists(_selected.FolderPath);
        }
    }

    private string GetItemOutputPath(WallpaperItem item)
        => Path.Combine(_settings.OutputDirectory, RepkgRunner.SanitizeFolderName($"{item.Title}_{item.Id}"));

    private void UpdateOutputPathUi()
    {
        TxtOutDirSetting.Text = _settings.OutputDirectory;
        TxtOutDirSetting.ToolTip = _settings.OutputDirectory;
        TxtActionOut.Text = _settings.OutputDirectory;
        TxtActionOut.ToolTip = _settings.OutputDirectory;
    }

    private void OpenSource_Click(object sender, RoutedEventArgs e)
    {
        if (_selected != null && Directory.Exists(_selected.FolderPath))
            OpenFolder(_selected.FolderPath);
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "选择默认输出目录",
            InitialDirectory = Directory.Exists(_settings.OutputDirectory)
                ? _settings.OutputDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dlg.ShowDialog(this) == true)
        {
            _settings.OutputDirectory = dlg.FolderName;
            _settings.Save();
            UpdateOutputPathUi();
            if (_selected != null) UpdateSelectionUi();
            ShowToast("默认输出目录已更新", false);
        }
    }

    // ===================== 提取（单张 / 全部 / 导入） =====================

    private async Task<bool> EnsureRepkgAsync()
    {
        if (!string.IsNullOrWhiteSpace(_repkgExe) && File.Exists(_repkgExe))
        {
            if (await ThirdPartyGuard.VerifyHashAsync(_repkgExe)) return true;
            _repkgExe = "";
        }

        if (_checkingEngine)
        {
            var running = _engineCheckCompletion;
            if (running != null) await running.Task;
            if (!string.IsNullOrWhiteSpace(_repkgExe) && File.Exists(_repkgExe) &&
                await ThirdPartyGuard.VerifyHashAsync(_repkgExe))
                return true;
            if (_promptingDownload) return false;
        }

        await CheckEngineAsync(promptOnFailure: true);
        return !string.IsNullOrWhiteSpace(_repkgExe) && File.Exists(_repkgExe);
    }

    private async void ExtractSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _selected == null) return;
        if (!_selected.CanExtract)
        {
            ShowToast("这张壁纸不是场景类型，无法用 RePKG 提取图片。", false);
            return;
        }
        await RunExtractionAsync(new List<WallpaperItem> { _selected }, batch: false);
    }

    private async void ExtractAll_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var scenes = _items.Where(i => i.CanExtract).ToList();
        if (scenes.Count == 0)
        {
            ShowToast("没有可提取的场景壁纸（需要包含 .pkg 文件）。", false);
            return;
        }
        var confirm = MessageBox.Show(
            this,
            $"将依次提取 {scenes.Count} 张场景壁纸到：\n{_settings.OutputDirectory}\n（每张壁纸会建立独立子文件夹）\n\n已存在的同名文件会被覆盖，继续吗？",
            "全部提取",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;
        await RunExtractionAsync(scenes, batch: true);
    }

    private async Task RunExtractionAsync(List<WallpaperItem> list, bool batch)
    {
        if (_busy || list.Count == 0) return;
        if (!await EnsureRepkgAsync()) return;
        if (_busy) return;

        string exe = _repkgExe;
        bool onlyImages = _settings.OnlyImages;
        string outRoot = _settings.OutputDirectory;

        try
        {
            Directory.CreateDirectory(outRoot);
        }
        catch (Exception ex)
        {
            ShowToast("无法创建输出目录：" + ex.Message, false);
            return;
        }

        _extractCts?.Dispose();
        _extractCts = new CancellationTokenSource();
        var ct = _extractCts.Token;

        SetBusy(true, BusyMode.Extract);
        StartBusyLogTimer();
        ExtractProgress.Value = 0;
        TxtBusyTitle.Text = batch ? "正在批量提取场景壁纸…" : "正在解包壁纸…";
        TxtBusySub.Text = "";

        int ok = 0, failed = 0, totalImages = 0;
        string lastError = "";
        var sw = Stopwatch.StartNew();

        for (int i = 0; i < list.Count; i++)
        {
            if (ct.IsCancellationRequested) break;
            var item = list[i];
            string outDir = GetItemOutputPath(item);
            TxtBusySub.Text = batch ? $"({i + 1}/{list.Count}) {item.Title}" : item.Title;
            ExtractProgress.Value = (double)i / list.Count * 100;
            _lastLogLine = "正在启动 RePKG.exe…";

            var result = await RepkgRunner.ExtractAsync(
                exe,
                item.PkgPath!,
                outDir,
                onlyImages,
                line => _lastLogLine = line,
                ct);

            if (result.Success)
            {
                ok++;
                totalImages += result.ImageCount;
                _lastOutputDir = outDir;
            }
            else
            {
                failed++;
                lastError = result.Message;
                if (result.Canceled) break;
            }
        }

        ExtractProgress.Value = 100;
        StopBusyLogTimer();
        SetBusy(false);

        if (ct.IsCancellationRequested)
        {
            ShowToast("已取消提取", false);
        }
        else if (failed == 0)
        {
            string msg = batch
                ? $"全部完成！{ok} 张壁纸，共 {totalImages} 张图片（{sw.Elapsed.TotalSeconds:0.#}s）"
                : $"完成！共提取 {totalImages} 张图片（{sw.Elapsed.TotalSeconds:0.#}s）";
            ShowToast(msg, true, outRoot);
        }
        else if (ok > 0)
        {
            ShowToast($"完成 {ok} 张，失败 {failed} 张：{Shorten(lastError, 60)}", true, outRoot);
        }
        else
        {
            ShowToast("提取失败：" + Shorten(lastError, 90), false);
        }
    }

    private async void ImportToEditor_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _selected == null) return;
        var item = _selected;
        if (!item.CanExtract)
        {
            ShowToast("仅场景类型壁纸可以导入壁纸编辑器。", false);
            return;
        }
        if (!await EnsureRepkgAsync()) return;
        if (_busy) return;

        string? wePath = _scan?.WallpaperEnginePath;
        if (string.IsNullOrWhiteSpace(wePath) || !Directory.Exists(wePath))
        {
            wePath = ResolveWePathFromCustom();
        }
        if (string.IsNullOrWhiteSpace(wePath) || !Directory.Exists(wePath))
        {
            ShowToast("没有找到 Wallpaper Engine，请先到「设置与诊断」手动指定安装目录。", false);
            return;
        }

        string target = Path.Combine(wePath, "projects", "myprojects", RepkgRunner.SanitizeFolderName($"{item.Id}_{item.Title}"));
        try
        {
            Directory.CreateDirectory(target);
        }
        catch (Exception ex)
        {
            ShowToast("无法创建导入目录：" + ex.Message, false);
            return;
        }

        _extractCts?.Dispose();
        _extractCts = new CancellationTokenSource();
        var ct = _extractCts.Token;

        SetBusy(true, BusyMode.Extract);
        StartBusyLogTimer();
        TxtBusyTitle.Text = "正在导入壁纸编辑器…";
        TxtBusySub.Text = item.Title;
        ExtractProgress.Value = 0;
        _lastLogLine = "正在解包（保留完整工程文件）…";

        // 导入需要完整的 .json / .tex 内容，因此强制 onlyImages: false
        var result = await RepkgRunner.ExtractAsync(_repkgExe, item.PkgPath!, target, false, line => _lastLogLine = line, ct);

        if (result.Success)
        {
            try
            {
                var projectJson = Path.Combine(item.FolderPath, "project.json");
                if (File.Exists(projectJson))
                    File.Copy(projectJson, Path.Combine(target, "project.json"), overwrite: true);

                if (!string.IsNullOrWhiteSpace(item.PreviewOriginalPath) && File.Exists(item.PreviewOriginalPath))
                    File.Copy(item.PreviewOriginalPath, Path.Combine(target, Path.GetFileName(item.PreviewOriginalPath)), overwrite: true);
            }
            catch { /* 拷贝工程附属文件失败不影响解包结果 */ }

            ExtractProgress.Value = 100;
            _lastOutputDir = target;
            StopBusyLogTimer();
            SetBusy(false);
            ShowToast("已导入到 Wallpaper Engine 的 projects\\myprojects，打开壁纸编辑器即可看到～", true, target);
        }
        else
        {
            StopBusyLogTimer();
            SetBusy(false);
            ShowToast(result.Canceled ? "已取消导入" : "导入失败：" + Shorten(result.Message, 90), false);
        }
    }

    private string? ResolveWePathFromCustom()
    {
        var raw = TxtCustomPath.Text.Trim();
        if (string.IsNullOrWhiteSpace(raw) || !Directory.Exists(raw)) return null;
        var p = VdfParser.NormalizePath(raw);
        if (Path.GetFileName(p).Equals("wallpaper_engine", StringComparison.OrdinalIgnoreCase) ||
            File.Exists(Path.Combine(p, "wallpaper64.exe")))
            return p;
        var common = Path.Combine(p, "steamapps", "common", "wallpaper_engine");
        if (Directory.Exists(common)) return common;
        var common2 = Path.Combine(p, "common", "wallpaper_engine");
        if (Directory.Exists(common2)) return common2;
        if (Path.GetFileName(p).Equals("431960", StringComparison.OrdinalIgnoreCase))
        {
            var cand = Path.GetFullPath(Path.Combine(p, "..", "..", "..", "common", "wallpaper_engine"));
            if (Directory.Exists(cand)) return cand;
        }
        return null;
    }

    private void CancelExtract_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _extractCts?.Cancel();
            TxtBusyTitle.Text = "正在取消…";
            BtnCancelExtract.IsEnabled = false;
        }
        catch { }
    }

    private void StartBusyLogTimer()
    {
        _lastLogLine = "";
        TxtBusyLog.Text = "";
        BtnCancelExtract.IsEnabled = true;
        _busyLogTimer?.Start();
    }

    private void StopBusyLogTimer()
    {
        _busyLogTimer?.Stop();
    }

    // ===================== PKG / MPKG 手动提取 =====================

    private void PkgDropZone_Click(object sender, MouseButtonEventArgs e)
    {
        if (_busy) return;
        var dlg = new OpenFileDialog
        {
            Title = "选择 PKG / MPKG 文件",
            Filter = "PKG / MPKG 文件|*.pkg;*.mpkg|所有文件|*.*",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) == true)
            SetPkgFile(dlg.FileName);
    }

    private void PkgDropZone_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void PkgDropZone_Drop(object sender, DragEventArgs e)
    {
        if (_busy) return;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            var file = files.FirstOrDefault(f =>
                Path.GetExtension(f).Equals(".pkg", StringComparison.OrdinalIgnoreCase) ||
                Path.GetExtension(f).Equals(".mpkg", StringComparison.OrdinalIgnoreCase));
            if (file != null)
                SetPkgFile(file);
            else if (files.Length > 0)
                TxtPkgStatus.Text = "请选择 .pkg / .mpkg 文件";
        }
        e.Handled = true;
    }

    private void SetPkgFile(string path)
    {
        if (!File.Exists(path)) return;
        string ext = Path.GetExtension(path);
        if (!ext.Equals(".pkg", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".mpkg", StringComparison.OrdinalIgnoreCase))
        {
            TxtPkgStatus.Text = "文件类型不支持";
            return;
        }

        _pkgFilePath = path;
        TxtPkgFile.Text = path;
        TxtPkgFile.ToolTip = path;

        string outDefault = Path.Combine(_settings.OutputDirectory, RepkgRunner.SanitizeFolderName(Path.GetFileNameWithoutExtension(path)) + "_extracted");
        TxtPkgOut.Text = outDefault;
        TxtPkgOut.ToolTip = outDefault;
        TxtPkgStatus.Text = "已选择文件";
        PkgResultCard.Visibility = Visibility.Collapsed;
        TxtPkgLog.Text = $"已选择：{path}\n默认输出目录：{outDefault}\n点击「开始提取」即可解包～";
    }

    private void BrowsePkgOut_Click(object sender, RoutedEventArgs e)
    {
        var current = TxtPkgOut.Text.Trim();
        var dlg = new OpenFolderDialog
        {
            Title = "选择输出目录",
            InitialDirectory = Directory.Exists(current)
                ? current
                : (Directory.Exists(_settings.OutputDirectory)
                    ? _settings.OutputDirectory
                    : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
        };
        if (dlg.ShowDialog(this) == true)
        {
            TxtPkgOut.Text = dlg.FolderName;
            TxtPkgOut.ToolTip = dlg.FolderName;
        }
    }

    private void OpenPkgOut_Click(object sender, RoutedEventArgs e)
    {
        var path = TxtPkgOut.Text.Trim();
        if (string.IsNullOrWhiteSpace(path)) return;
        if (!Directory.Exists(path))
        {
            ShowToast("输出目录还不存在，提取一次后就会创建啦～", false);
            return;
        }
        OpenFolder(path);
    }

    private async void PkgExtract_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (string.IsNullOrWhiteSpace(_pkgFilePath) || !File.Exists(_pkgFilePath))
        {
            TxtPkgStatus.Text = "请先选择文件";
            return;
        }
        string outDir = TxtPkgOut.Text.Trim();
        if (string.IsNullOrWhiteSpace(outDir))
        {
            TxtPkgStatus.Text = "请选择输出目录";
            return;
        }
        if (!await EnsureRepkgAsync()) return;
        if (_busy) return;
        if (string.IsNullOrWhiteSpace(_pkgFilePath) || !File.Exists(_pkgFilePath))
        {
            TxtPkgStatus.Text = "请先选择文件";
            return;
        }

        bool onlyImages = ChkPkgOnlyImages.IsChecked == true;

        bool outputHasEntries;
        try
        {
            outputHasEntries = Directory.Exists(outDir) && Directory.EnumerateFileSystemEntries(outDir).Any();
        }
        catch
        {
            outputHasEntries = true;
        }
        if (outputHasEntries)
        {
            string cleanupNote = onlyImages
                ? "本次新生成的 .tex / .json 等中间文件会被清理，目录中原有文件不会被主动删除。"
                : "本次解包生成的文件会保留在目录中。";
            var confirm = MessageBox.Show(
                this,
                $"输出目录已存在且不为空：\n{outDir}\n\n同名文件会被覆盖；{cleanupNote}\n\n继续吗？",
                "输出目录非空",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;
        }

        _busy = true;
        UpdateActionButtonsEnabled();
        BtnPkgExtract.Content = "提取中…";
        TxtPkgStatus.Text = "正在提取…";
        PkgResultCard.Visibility = Visibility.Collapsed;
        TxtPkgLog.Text = "";
        while (_pkgLogQueue.TryDequeue(out _)) { }
        _pkgLogTimer?.Start();

        _extractCts?.Dispose();
        _extractCts = new CancellationTokenSource();
        var ct = _extractCts.Token;

        var result = await RepkgRunner.ExtractAsync(
            _repkgExe,
            _pkgFilePath,
            outDir,
            onlyImages,
            line =>
            {
                // 过滤掉冗长的逐条 Reading 行，保留关键输出
                if (line.StartsWith("* Reading:", StringComparison.OrdinalIgnoreCase)) return;
                if (_pkgLogQueue.Count < 4000) _pkgLogQueue.Enqueue(line);
            },
            ct);

        _pkgLogTimer?.Stop();
        FlushPkgLog();
        _busy = false;
        BtnPkgExtract.Content = "开始提取";
        UpdateActionButtonsEnabled();

        if (result.Success)
        {
            TxtPkgStatus.Text = "提取完成";
            PkgResultCard.Visibility = Visibility.Visible;
            PkgResultCard.SetResourceReference(Border.BackgroundProperty, "SuccessBgBrush");
            PkgResultCard.SetResourceReference(Border.BorderBrushProperty, "SuccessBorderBrush");
            TxtPkgResult.SetResourceReference(TextBlock.ForegroundProperty, "SuccessTextBrush");
            TxtPkgResult.Text = $"{result.Message}\n输出目录：{outDir}";
            _lastOutputDir = outDir;
            AppendPkgLog($">>> {result.Message} 输出目录：{outDir}");
            ShowToast($"PKG 提取完成，共 {result.ImageCount} 张图片", true, outDir);
        }
        else
        {
            TxtPkgStatus.Text = result.Canceled ? "已取消" : "提取失败";
            PkgResultCard.Visibility = Visibility.Visible;
            PkgResultCard.SetResourceReference(Border.BackgroundProperty, "DangerBgBrush");
            PkgResultCard.SetResourceReference(Border.BorderBrushProperty, "DangerBorderBrush");
            TxtPkgResult.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
            TxtPkgResult.Text = "提取失败：" + result.Message;
            AppendPkgLog(">>> 提取失败：" + result.Message);
        }
    }

    private void FlushPkgLog()
    {
        if (TxtPkgLog == null) return;
        var sb = new StringBuilder();
        while (_pkgLogQueue.TryDequeue(out var line))
            sb.AppendLine(line);
        if (sb.Length == 0) return;

        TxtPkgLog.AppendText(sb.ToString());
        if (TxtPkgLog.Text.Length > 50000)
        {
            TxtPkgLog.Text = TxtPkgLog.Text[^30000..];
        }
        TxtPkgLog.ScrollToEnd();
    }

    private void AppendPkgLog(string line)
    {
        if (TxtPkgLog == null) return;
        TxtPkgLog.AppendText((TxtPkgLog.Text.Length > 0 ? "\n" : "") + line);
        TxtPkgLog.ScrollToEnd();
    }

    // ===================== 设置与诊断 =====================

    private void BrowseCustom_Click(object sender, RoutedEventArgs e)
    {
        var current = TxtCustomPath.Text.Trim();
        string initial = Directory.Exists(current)
            ? current
            : (_scan?.WallpaperEnginePath ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        var dlg = new OpenFolderDialog
        {
            Title = "选择 Wallpaper Engine / 创意工坊 / Steam 库目录",
            InitialDirectory = Directory.Exists(initial) ? initial : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dlg.ShowDialog(this) == true)
        {
            TxtCustomPath.Text = dlg.FolderName;
            TxtCustomPath.ToolTip = dlg.FolderName;
        }
    }

    private async void ApplyCustom_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _settings.CustomWallpaperPath = TxtCustomPath.Text.Trim();
        _settings.Save();
        await ScanLibraryAsync();
        ShowToast(string.IsNullOrWhiteSpace(_settings.CustomWallpaperPath)
            ? "已清空手动目录并重新自动检测"
            : "已应用手动指定目录并重新扫描", false);
    }

    private void ChkOnlyImages_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initialized || _syncingOnlyImages) return;
        SyncOnlyImages(ChkOnlyImages.IsChecked == true);
    }

    private void ChkPkgOnlyImages_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initialized || _syncingOnlyImages) return;
        SyncOnlyImages(ChkPkgOnlyImages.IsChecked == true);
    }

    private void SyncOnlyImages(bool onlyImages)
    {
        _settings.OnlyImages = onlyImages;
        _settings.Save();
        _syncingOnlyImages = true;
        try
        {
            if (ChkOnlyImages != null) ChkOnlyImages.IsChecked = onlyImages;
            if (ChkPkgOnlyImages != null) ChkPkgOnlyImages.IsChecked = onlyImages;
        }
        finally
        {
            _syncingOnlyImages = false;
        }
    }

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_checkingUpdate) return;
        _checkingUpdate = true;
        BtnCheckUpdate.IsEnabled = false;
        BtnCheckUpdate.Content = "检查中…";
        TxtUpdateStatus.SetResourceReference(TextBlock.ForegroundProperty, "InkSoft");
        TxtUpdateStatus.Text = "正在通过 GitHub 官方接口检查更新…";

        UpdateCheckResult? result = null;
        try
        {
            result = await GitHubUpdateService.CheckAsync();
            _lastReleaseUrl = GitHubUpdateService.IsAllowedGitHubUrl(result.ReleaseUrl) ? result.ReleaseUrl : null;
            TxtUpdateStatus.Text = result.Message;
            string brushKey = result.Status switch
            {
                UpdateStatus.UpdateAvailable => "SuccessTextBrush",
                UpdateStatus.UpToDate => "SuccessTextBrush",
                UpdateStatus.NoRelease => "InfoTextBrush",
                _ => "DangerTextBrush"
            };
            TxtUpdateStatus.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        }
        finally
        {
            _checkingUpdate = false;
            BtnCheckUpdate.IsEnabled = true;
            BtnCheckUpdate.Content = "检查更新";
        }

        if (result != null && IsLoaded)
        {
            var dialog = new UpdateDialog(result) { Owner = this };
            dialog.ShowDialog();
        }
    }

    private void OpenReleases_Click(object sender, RoutedEventArgs e)
    {
        string url = GitHubUpdateService.IsAllowedGitHubUrl(_lastReleaseUrl)
            ? _lastReleaseUrl!
            : AppInfo.GitHubReleasesPage;
        if (!GitHubUpdateService.IsAllowedGitHubUrl(url))
        {
            ShowToast("发布页地址无效，已取消打开", false);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowToast("无法打开浏览器：" + ex.Message, false);
        }
    }

    // ===================== 忙碌遮罩 / Toast / 工具方法 =====================

    private void SetBusy(bool busy, BusyMode mode = BusyMode.None)
    {
        _busy = busy;
        if (BusyOverlay == null) return;
        BusyOverlay.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

        if (busy)
        {
            if (mode == BusyMode.Scan)
            {
                TxtBusyTitle.Text = "正在扫描壁纸库…";
                TxtBusySub.Text = "自动识别 Steam 库与 Wallpaper Engine 创意工坊";
                ScanTrack.Visibility = Visibility.Visible;
                ExtractProgress.Visibility = Visibility.Collapsed;
                TxtBusyLog.Visibility = Visibility.Collapsed;
                BtnCancelExtract.Visibility = Visibility.Collapsed;
                StartScanAnimation();
            }
            else
            {
                StopScanAnimation();
                ScanTrack.Visibility = Visibility.Collapsed;
                ExtractProgress.Visibility = Visibility.Visible;
                TxtBusyLog.Visibility = Visibility.Visible;
                BtnCancelExtract.Visibility = Visibility.Visible;
            }
        }
        else
        {
            StopScanAnimation();
        }
        UpdateActionButtonsEnabled();
    }

    private void StartScanAnimation()
    {
        var anim = new DoubleAnimation(-100, 250, TimeSpan.FromMilliseconds(1150))
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        ScanIndicatorTransform.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    private void StopScanAnimation()
    {
        ScanIndicatorTransform.BeginAnimation(TranslateTransform.XProperty, null);
        ScanIndicatorTransform.X = -100;
    }

    private void ShowToast(string text, bool withAction, string actionPath = "")
    {
        if (ToastBar == null) return;
        TxtToast.Text = text;
        _toastActionPath = actionPath;
        BtnToastAction.Visibility = withAction && !string.IsNullOrWhiteSpace(actionPath)
            ? Visibility.Visible
            : Visibility.Collapsed;
        ToastBar.Visibility = Visibility.Visible;
        ToastBar.BeginAnimation(OpacityProperty, null);
        ToastBar.Opacity = 1;
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
        {
            FillBehavior = FillBehavior.Stop
        };
        ToastBar.BeginAnimation(OpacityProperty, anim);
        _toastTimer?.Stop();
        _toastTimer?.Start();
    }

    private void ToastAction_Click(object sender, RoutedEventArgs e)
    {
        _toastTimer?.Stop();
        ToastBar.Visibility = Visibility.Collapsed;
        if (!string.IsNullOrWhiteSpace(_toastActionPath))
            OpenFolder(_toastActionPath);
    }

    private static void OpenFolder(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{path}\"",
                UseShellExecute = true
            });
        }
        catch { }
    }

    private static string Shorten(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        text = text.Replace("\r", " ").Replace("\n", " ").Trim();
        return text.Length > max ? text[..max] + "…" : text;
    }
}