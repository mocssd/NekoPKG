// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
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

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public int Flags;
    }

    private const uint MonitorDefaultToNearest = 0x00000002;
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("winmm.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);

    private HwndSource? _hwndSource;
    private byte[]? _clickSoundBytes;
    private GCHandle _clickSoundHandle;

    private readonly ObservableCollection<WallpaperItem> _items = new();
    private readonly ObservableCollection<WallpaperItem> _videos = new();
    private readonly ObservableCollection<ExtractionJob> _jobs = new();
    private readonly ICollectionView _view;
    private readonly AppSettings _settings;

    private ScanResult? _scan;
    private ThirdPartyCheckResult? _lastEngineCheck;
    private UpdateCheckResult? _lastUpdateResult;
    private string _typeFilter = "scene";
    private string _currentPageTag = "library";
    private bool _busy;
    private BusyMode _busyMode = BusyMode.None;
    private string _busyDetail = "";
    private bool _busyCanceling;
    private bool _initialized;
    private bool _loadedOnce;
    private bool _syncingOnlyImages;
    private bool _syncingLanguage;
    private bool _syncingStartupAnimation;
    private bool _syncingNav;
    private TaskCompletionSource<bool>? _engineCheckCompletion;
    private bool _promptingDownload;

    private string _repkgExe = "";
    private string _lastOutputDir = "";
    private string _toastActionPath = "";
    private readonly List<string> _pkgFiles = new();
    private string _lastLogLine = "";
    private AppThemeMode _themeMode = AppThemeMode.Auto;
    private string? _lastReleaseUrl;
    private bool _checkingUpdate;
    private bool _checkingEngine;
    private bool _checkingRepkgUpdate;

    private DispatcherTimer? _toastTimer;
    private DispatcherTimer? _busyLogTimer;
    private DispatcherTimer? _themeTimer;
    private DispatcherTimer? _queuePulseTimer;
    private CancellationTokenSource? _extractCts;
    private CancellationTokenSource? _importCts;
    private CancellationTokenSource? _jobCts;
    private CancellationTokenSource? _videoCopyCts;
    private bool _videoCopying;
    private bool _videoCopyIsBatch;
    private int _videoCopyIndex;
    private int _videoCopyCount;
    private string _videoCopyCurrentTitle = "";
    private long _videoCopyShownCopied;
    private long _videoCopyShownTotal;
    private bool _videoCopyCanceling;
    private string _lastVideoExportDirectory = "";

    private bool _queueRunning;
    private bool _queueStarting;
    private bool _queueCancelRequested;
    private ExtractionJob? _currentJob;
    private IReadOnlyList<ExtractionFailureInfo> _lastFailures = Array.Empty<ExtractionFailureInfo>();

    private bool _startupPlaying;
    private TaskCompletionSource<bool>? _startupSkipTcs;

    private string _pkgStatusKey = "Pkg.Status.Waiting";
    private object?[] _pkgStatusArgs = Array.Empty<object?>();

    private static string T(string key) => LocalizationService.T(key);
    private static string F(string key, params object?[] args) => LocalizationService.F(key, args);

    public MainWindow()
    {
        InitializeComponent();

        _settings = AppSettings.Load();
        _lastVideoExportDirectory = _settings.LastVideoExportDirectory ?? "";
        if (!string.Equals(LocalizationService.CurrentLanguage, LocalizationService.Normalize(_settings.Language), StringComparison.OrdinalIgnoreCase))
            LocalizationService.Apply(_settings.Language);
        LocalizationService.LanguageChanged += OnLanguageChanged;

        double workW = SystemParameters.WorkArea.Width;
        double workH = SystemParameters.WorkArea.Height;
        Width = Math.Min(Math.Max(1020, _settings.WindowWidth), Math.Max(1020, workW));
        Height = Math.Min(Math.Max(680, _settings.WindowHeight), Math.Max(680, workH));

        _view = CollectionViewSource.GetDefaultView(_items);
        _view.Filter = FilterWallpaper;
        WallpaperList.ItemsSource = _view;
        QueueList.ItemsSource = _jobs;
        VideoList.ItemsSource = _videos;

        // 启动动画覆盖层：开关默认开启；关闭时启动直接进入主界面
        if (StartupOverlay != null)
            StartupOverlay.Visibility = _settings.EnableStartupAnimation ? Visibility.Visible : Visibility.Collapsed;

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

        _queuePulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(480) };
        _queuePulseTimer.Tick += (_, _) =>
        {
            if (_currentJob is { Status: ExtractionJobStatus.Running } job && job.Progress < 90)
            {
                job.Progress = Math.Min(90, job.Progress + 1.2);
                UpdateQueueProgressUi();
            }
        };

        // 每次启动随机显示一句猫娘台词（避免与上次重复）
        var nekoLine = NekoLines.Pick(_settings.LastNekoLineIndex, _settings.Language);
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

        _syncingLanguage = true;
        try
        {
            LangZh.IsChecked = !LocalizationService.IsEnglish;
            LangEn.IsChecked = LocalizationService.IsEnglish;
        }
        finally
        {
            _syncingLanguage = false;
        }

        _syncingStartupAnimation = true;
        try { ChkStartupAnimation.IsChecked = _settings.EnableStartupAnimation; }
        finally { _syncingStartupAnimation = false; }

        ChkOnlyImages.IsChecked = _settings.OnlyImages;
        ChkPkgOnlyImages.IsChecked = _settings.OnlyImages;
        TxtCustomPath.Text = _settings.CustomWallpaperPath;
        TxtPkgOut.Text = Path.Combine(_settings.OutputDirectory, "pkg_output");
        TxtCurrentVersion.Text = F("Settings.VersionFormat", AppInfo.Version, AppInfo.Author, AppInfo.LicenseName);

        UpdateOutputPathUi();
        UpdateMaximizeButtonVisual();
        _initialized = true;
        SwitchPage("library");
        UpdateSelectionUi();
        UpdateQueueUi();
        UpdatePkgStatusUi();
        UpdateVideoLibraryUi();
    }

    private void OnLanguageChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(RefreshLocalizedUi));
            return;
        }
        RefreshLocalizedUi();
    }

    private void RefreshLocalizedUi()
    {
        if (!_initialized) return;

        _syncingLanguage = true;
        try
        {
            LangZh.IsChecked = !LocalizationService.IsEnglish;
            LangEn.IsChecked = LocalizationService.IsEnglish;
        }
        finally
        {
            _syncingLanguage = false;
        }

        UpdateMascotBubbleText();
        UpdateThemeHint();
        UpdateMaximizeButtonVisual();
        TxtCurrentVersion.Text = F("Settings.VersionFormat", AppInfo.Version, AppInfo.Author, AppInfo.LicenseName);
        UpdateCountsAndStats();
        UpdateDiagnostics();
        RefreshEngineStatusUi();
        if (_busy) ApplyBusyOverlayLocalizedText();
        if (_scan != null) UpdateSideStatus();
        foreach (var item in _items) item.RefreshLocalization();
        UpdateSelectionUi();
        ApplyFilter();
        foreach (var job in _jobs) job.RefreshLocalization();
        UpdateQueueUi();
        UpdatePkgStatusUi();
        UpdateVideoLibraryUi();
        if (_videoCopying) ApplyVideoCopyLocalizedText();

        if (_checkingUpdate)
        {
            BtnCheckUpdate.Content = T("Settings.Update.Checking");
            TxtUpdateStatus.Text = T("Settings.Update.CheckingStatus");
        }
        else
        {
            BtnCheckUpdate.Content = T("Settings.Update.Check");
            TxtUpdateStatus.Text = _lastUpdateResult == null
                ? T("Settings.Update.InitialStatus")
                : FormatUpdateResult(_lastUpdateResult);
        }

        TxtDiagExportStatus.Text = "";
        if (_queueRunning && !string.IsNullOrWhiteSpace(_lastLogLine))
            TxtQueueCurrentLog.Text = Shorten(_lastLogLine, 110);
        UpdateBreadcrumb();
    }

    private void UpdateMascotBubbleText()
    {
        int index = _settings.LastNekoLineIndex;
        string[] pool = LocalizationService.IsEnglish ? NekoLines.EnglishLines : NekoLines.Lines;
        if (index >= 0 && index < pool.Length)
            TxtMascotBubble.Text = pool[index];
        else
            TxtMascotBubble.Text = NekoLines.Pick(-1, LocalizationService.CurrentLanguage).Text;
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
        string current = T(ThemeManager.IsDark ? "Theme.CurrentDark" : "Theme.CurrentLight");
        TxtThemeHint.Text = F("Theme.HintFormat",
            LocalizationService.ThemeModeLabel(_themeMode),
            current,
            DateTime.Now.ToString("HH:mm"));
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

    private void Language_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized || _syncingLanguage) return;
        if (sender is not RadioButton rb || rb.Tag is not string lang) return;
        string normalized = LocalizationService.Normalize(lang);
        if (string.Equals(_settings.Language, normalized, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(LocalizationService.CurrentLanguage, normalized, StringComparison.OrdinalIgnoreCase))
            return;
        _settings.Language = normalized;
        _settings.Save();
        LocalizationService.Apply(normalized);
    }

    private void ChkStartupAnimation_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initialized || _syncingStartupAnimation) return;
        bool enabled = ChkStartupAnimation.IsChecked == true;
        if (_settings.EnableStartupAnimation == enabled) return;
        _settings.EnableStartupAnimation = enabled;
        _settings.Save();
        ShowToast(T(enabled ? "Toast.StartupOn" : "Toast.StartupOff"), false);
    }

    private void ShowEula_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new EulaDialog(reviewMode: true) { Owner = this };
        dlg.ShowDialog();
    }

    private void ShowDisclaimer_Click(object sender, RoutedEventArgs e)
        => ShowLegalDocument(LegalDocumentKind.Disclaimer);

    private void ShowOpenSource_Click(object sender, RoutedEventArgs e)
        => ShowLegalDocument(LegalDocumentKind.OpenSource);

    private void ShowPrivacy_Click(object sender, RoutedEventArgs e)
        => ShowLegalDocument(LegalDocumentKind.Privacy);

    private void ShowLegalDocument(LegalDocumentKind kind)
    {
        var dlg = new LegalDocumentDialog(kind) { Owner = this };
        dlg.ShowDialog();
    }

    private void MascotBubble_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var next = NekoLines.Next(_settings.LastNekoLineIndex, LocalizationService.CurrentLanguage);
        TxtMascotBubble.Text = next.Text;
        _settings.LastNekoLineIndex = next.Index;
        _settings.Save();
        PlayMascotClickSound();
        e.Handled = true;
    }

    private void PlayMascotClickSound()
    {
        if (_clickSoundBytes == null || !_clickSoundHandle.IsAllocated) return;
        try
        {
            PlaySound(_clickSoundHandle.AddrOfPinnedObject(), IntPtr.Zero, SndAsync | SndMemory | SndNoDefault);
        }
        catch
        {
            // 没有音频设备时静默忽略，不影响气泡切换
        }
    }

    private void UpdateMaximizeButtonVisual()
    {
        if (BtnMaximize == null) return;
        bool maximized = WindowState == WindowState.Maximized;
        BtnMaximize.Content = maximized ? "\uE923" : "\uE922";
        BtnMaximize.ToolTip = T(maximized ? "Common.Restore" : "Common.Maximize");
    }

    // ===================== 窗口生命周期 =====================

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            _hwndSource = source;
            source.AddHook(WndProc);
        }
        LoadMascotClickSound();
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        UpdateMaximizeButtonVisual();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }
        try { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
        if (_clickSoundHandle.IsAllocated) _clickSoundHandle.Free();
        _clickSoundBytes = null;
        base.OnClosed(e);
    }

    /// <summary>最大化时限制在显示器工作区内，避免无边框窗口越过任务栏。</summary>
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmGetMinMaxInfo = 0x0024;
        if (msg == WmGetMinMaxInfo)
        {
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            IntPtr monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero)
            {
                var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfo(monitor, ref monitorInfo))
                {
                    NativeRect work = monitorInfo.Work;
                    NativeRect screen = monitorInfo.Monitor;
                    info.MaxPosition.X = Math.Abs(work.Left - screen.Left);
                    info.MaxPosition.Y = Math.Abs(work.Top - screen.Top);
                    info.MaxSize.X = Math.Abs(work.Right - work.Left);
                    info.MaxSize.Y = Math.Abs(work.Bottom - work.Top);
                    Marshal.StructureToPtr(info, lParam, true);
                    handled = true;
                }
            }
        }
        return IntPtr.Zero;
    }

    private void LoadMascotClickSound()
    {
        try
        {
            using var stream = typeof(MainWindow).Assembly.GetManifestResourceStream("NekoPKG.Assets.mascot_click.wav");
            if (stream == null) return;
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            _clickSoundBytes = ms.ToArray();
            _clickSoundHandle = GCHandle.Alloc(_clickSoundBytes, GCHandleType.Pinned);
        }
        catch
        {
            _clickSoundBytes = null;
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loadedOnce) return;
        _loadedOnce = true;

        if (_settings.EnableStartupAnimation && StartupOverlay != null)
            _ = PlayStartupAnimationAsync();
        else if (StartupOverlay != null)
            StartupOverlay.Visibility = Visibility.Collapsed;

        await ScanLibraryAsync();
        _ = CheckEngineAsync(promptOnFailure: true);
    }

    private async Task PlayStartupAnimationAsync()
    {
        if (StartupOverlay == null) return;
        _startupPlaying = true;
        _startupSkipTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        StartupOverlay.Visibility = Visibility.Visible;
        StartupOverlay.BeginAnimation(OpacityProperty, null);
        StartupOverlay.Opacity = 1;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        StartupHero.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(360)) { EasingFunction = ease });
        var backEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 };
        var heroScale = new DoubleAnimation(0.86, 1, TimeSpan.FromMilliseconds(560)) { EasingFunction = backEase };
        StartupHeroScale.BeginAnimation(ScaleTransform.ScaleXProperty, heroScale);
        StartupHeroScale.BeginAnimation(ScaleTransform.ScaleYProperty, heroScale);
        StartupMascotTranslate.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(22, 0, TimeSpan.FromMilliseconds(640)) { EasingFunction = ease });
        StartupProgressScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1250)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });

        await Task.WhenAny(Task.Delay(1450), _startupSkipTcs.Task);
        _startupSkipTcs = null;

        var fadeOut = new DoubleAnimation(StartupOverlay.Opacity, 0, TimeSpan.FromMilliseconds(250))
        {
            FillBehavior = FillBehavior.Stop,
            EasingFunction = ease
        };
        StartupOverlay.BeginAnimation(OpacityProperty, fadeOut);
        await Task.Delay(260);

        StartupOverlay.BeginAnimation(OpacityProperty, null);
        StartupOverlay.Visibility = Visibility.Collapsed;
        StartupOverlay.Opacity = 1;
        _startupPlaying = false;
    }

    private void SkipStartupAnimation()
    {
        if (!_startupPlaying) return;
        _startupSkipTcs?.TrySetResult(true);
    }

    private void StartupOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        SkipStartupAnimation();
        e.Handled = true;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_startupPlaying) return;
        if (e.Key is Key.Escape or Key.Space or Key.Enter)
        {
            SkipStartupAnimation();
            e.Handled = true;
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        try
        {
            _startupSkipTcs?.TrySetResult(true);
            _extractCts?.Cancel();
            _importCts?.Cancel();
            _jobCts?.Cancel();
            _videoCopyCts?.Cancel();
            _toastTimer?.Stop();
            _busyLogTimer?.Stop();
            _themeTimer?.Stop();
            _queuePulseTimer?.Stop();
            LocalizationService.LanguageChanged -= OnLanguageChanged;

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
        if (!_initialized || _syncingNav) return;
        if (sender is RadioButton rb && rb.Tag is string tag)
            SwitchPage(tag);
    }

    private void SwitchPage(string tag)
    {
        if (LibraryPage == null) return;
        if (tag is not ("library" or "video" or "pkg" or "queue" or "settings")) tag = "library";
        _currentPageTag = tag;

        LibraryPage.Visibility = tag == "library" ? Visibility.Visible : Visibility.Collapsed;
        VideoPage.Visibility = tag == "video" ? Visibility.Visible : Visibility.Collapsed;
        PkgPage.Visibility = tag == "pkg" ? Visibility.Visible : Visibility.Collapsed;
        QueuePage.Visibility = tag == "queue" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;

        _syncingNav = true;
        try
        {
            NavLibrary.IsChecked = tag == "library";
            NavVideo.IsChecked = tag == "video";
            NavPkg.IsChecked = tag == "pkg";
            NavQueue.IsChecked = tag == "queue";
            NavSettings.IsChecked = tag == "settings";
        }
        finally
        {
            _syncingNav = false;
        }

        UpdateBreadcrumb();

        UIElement page = tag switch
        {
            "video" => VideoPage,
            "pkg" => PkgPage,
            "queue" => QueuePage,
            "settings" => SettingsPage,
            _ => LibraryPage
        };
        AnimatePageIn(page);
        if (tag == "queue") UpdateQueueUi();
        if (tag == "video") UpdateVideoLibraryUi();
    }

    private void UpdateBreadcrumb()
    {
        if (TxtBreadcrumb == null) return;
        TxtBreadcrumb.Text = _currentPageTag switch
        {
            "video" => T("Nav.Breadcrumb.Video"),
            "pkg" => T("Nav.Breadcrumb.Pkg"),
            "queue" => T("Nav.Breadcrumb.Queue"),
            "settings" => T("Nav.Breadcrumb.Settings"),
            _ => T("Nav.Breadcrumb.Library")
        };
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
        if (_busy || _queueRunning || _videoCopying) return;
        await ScanLibraryAsync();
        if (!_busy && _scan != null)
            ShowToast(F("Toast.ScanDone", _scan.Wallpapers.Count, _scan.SceneCount), false);
    }

    private async Task ScanLibraryAsync()
    {
        if (_busy) return;

        SetBusy(true, BusyMode.Scan);
        SetSideStatus(T("Side.Status.Scanning"), "StatusWarningBrush");
        TxtSideSteam.Text = T("Side.Steam.Scanning");
        TxtSideStats.Text = T("Side.Stats.Scanning");

        try
        {
            string? custom = string.IsNullOrWhiteSpace(_settings.CustomWallpaperPath) ? null : _settings.CustomWallpaperPath;
            var scan = await Task.Run(() => SteamDetector.Scan(custom));
            _scan = scan;
            ExtractionLogBuffer.Add("scan", F("Toast.ScanDone", scan.Wallpapers.Count, scan.SceneCount));

            foreach (var item in _items)
            {
                item.IsSelected = false;
                item.IsVideoSelected = false;
            }
            _items.Clear();
            foreach (var item in scan.Wallpapers)
                _items.Add(item);

            _videos.Clear();
            foreach (var item in scan.Wallpapers)
            {
                if (item.Type == "video" && !string.IsNullOrWhiteSpace(item.TargetFile) && File.Exists(item.TargetFile))
                    _videos.Add(item);
            }

            UpdateCountsAndStats();
            UpdateDiagnostics();
            UpdateSideStatus();
            UpdateSelectionUi();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            _scan = null;
            TxtEmptyTitle.Text = T("Empty.ScanErrorTitle");
            TxtEmptySub.Text = F("Empty.ScanErrorSub", ex.Message);
            EmptyState.Visibility = Visibility.Visible;
            SetSideStatus(T("Side.Status.Failed"), "StatusErrorBrush");
            TxtSideSteam.Text = T("Side.Steam.Error");
            TxtSideStats.Text = Shorten(ex.Message, 40);
        }
        finally
        {
            SetBusy(false);
            ApplyFilter();
            UpdateActionButtonsEnabled();
            UpdateVideoLibraryUi();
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
            TxtEngineStatus.Text = T("Engine.Status.Checking");
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
            var result = await ThirdPartyGuard.CheckAsync();
            _lastEngineCheck = result;
            RenderEngineStatus(result);
            if (!(result.Found && result.HashMatch && result.VersionMatch))
                failedResult = result;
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

    private void RenderEngineStatus(ThirdPartyCheckResult result)
    {
        bool valid = result.Found && result.HashMatch && result.VersionMatch;
        _repkgExe = valid ? result.FilePath : "";

        if (!result.Found)
        {
            TxtEngineStatus.Text = T("Engine.Status.Missing");
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
            TxtEnginePath.Text = T("Engine.Missing.Detail");
            TxtEnginePath.ToolTip = null;
            TxtThirdPartyMeta.Text = T("Engine.Meta.Missing");
            TxtThirdPartyMeta.ToolTip = null;
            TxtEngineStatus.ToolTip = null;
            return;
        }

        TxtEnginePath.Text = F("Engine.Path.Format", result.FilePath);
        TxtEnginePath.ToolTip = result.FilePath;
        TxtEngineStatus.ToolTip = string.IsNullOrWhiteSpace(result.Version) ? null : result.Version;
        string expectedHash = RepkgTrustStore.GetProfiles()
            .FirstOrDefault(p => string.Equals(p.Version, result.ExpectedVersion, StringComparison.OrdinalIgnoreCase))?.ExeSha256
            ?? AppInfo.RepkgExpectedSha256;
        TxtThirdPartyMeta.ToolTip = F("Engine.HashTip", result.ActualSha256, expectedHash);

        if (!result.HashMatch)
        {
            TxtEngineStatus.Text = T("Engine.Status.HashFail");
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
            TxtThirdPartyMeta.Text = F("Engine.Meta.Format", result.Message);
        }
        else if (!result.VersionMatch)
        {
            TxtEngineStatus.Text = T("Engine.Status.VersionFail");
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
            TxtThirdPartyMeta.Text = F("Engine.Meta.Format", result.Message);
        }
        else
        {
            TxtEngineStatus.Text = F("Engine.Status.Ready", result.ShortVersion);
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "SuccessTextBrush");
            TxtThirdPartyMeta.Text = F("Engine.Meta.Format", result.Message);
        }
    }

    private void RefreshEngineStatusUi()
    {
        if (TxtEngineStatus == null) return;
        if (_checkingEngine)
        {
            TxtEngineStatus.Text = T("Engine.Status.Checking");
            TxtEngineStatus.SetResourceReference(TextBlock.ForegroundProperty, "InfoTextBrush");
            return;
        }
        if (_lastEngineCheck != null)
            RenderEngineStatus(_lastEngineCheck);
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
                    ShowToast(F("Toast.EngineInstalled", installed.Version, ShortHash(installed.ExeSha256)), false);
                else
                    ShowToast(T("Toast.EngineInstalledSimple"), false);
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
            ShowToast(T("Toast.EngineNotReady"), false);
            return;
        }
        if (wasReady)
            ShowToast(T("Toast.EngineRechecked"), false);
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
                ShowToast(T("Toast.RepkgLatestFail"), false);
                return;
            }

            // 以当前实际通过哈希+版本校验的 RePKG 版本为基准，避免旧的可信记录掩盖降级/修复后的实际版本。
            var localCheck = await ThirdPartyGuard.CheckAsync(_repkgExe);
            string currentVersion = localCheck.Found && localCheck.HashMatch && localCheck.VersionMatch
                ? (string.IsNullOrWhiteSpace(localCheck.ExpectedVersion) ? localCheck.ShortVersion : localCheck.ExpectedVersion)
                : RepkgTrustStore.GetHighestTrustedVersion();
            if (GitHubUpdateService.CompareVersions(release.Version, currentVersion) <= 0)
            {
                ShowToast(F("Toast.RepkgUpToDate", currentVersion), false);
                return;
            }

            var prompt = new RepkgUpdateDialog(release, currentVersion) { Owner = this };
            bool? promptResult = prompt.ShowDialog();
            if (promptResult != true || !prompt.Confirmed)
                return;
            if (string.IsNullOrWhiteSpace(release.AssetUrl) || !GitHubUpdateService.IsAllowedGitHubUrl(release.AssetUrl))
            {
                ShowToast(T("Toast.RepkgNoAsset"), false);
                return;
            }

            if (_promptingDownload)
            {
                ShowToast(T("Toast.RepkgDownloadOpen"), false);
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
                    T("Component.Title.Updated"),
                    F("Component.Plan.Download", release.AssetName ?? "RePKG.zip"))
                {
                    Owner = this
                };
                bool? downloadResult = download.ShowDialog();
                if (downloadResult == true && download.Installed && download.InstallResult is { } installed)
                {
                    await CheckEngineAsync(promptOnFailure: false);
                    ShowToast(F("Toast.RepkgInstalled", installed.Version, ShortHash(installed.ExeSha256)), false);
                }
                else
                {
                    ShowToast(T("Toast.RepkgNotInstalled"), false);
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
            SetSideStatus(T(_scan.WallpaperEngineFound ? "Side.Status.Ok" : "Side.Status.Done"), "StatusSuccessBrush");
            TxtSideSteam.Text = F("Side.Steam.Format", _scan.ShortSteamRoot);
            TxtSideSteam.ToolTip = _scan.SteamRoots.Count > 0 ? string.Join("\n", _scan.SteamRoots) : T("Diag.NotFound");
            TxtSideStats.Text = F("Side.Stats.Format", _scan.Libraries.Count, _scan.Wallpapers.Count, _scan.SceneCount);
        }
        else
        {
            SetSideStatus(T("Side.Status.NotFound"), "StatusWarningBrush");
            TxtSideSteam.Text = T("Side.Steam.NotFound");
            TxtSideSteam.ToolTip = null;
            TxtSideStats.Text = T("Side.Stats.NotFound");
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

        LblChipAll.Text = F("Lib.Filter.All", total);
        LblChipScene.Text = F("Lib.Filter.Scene", scene);
        LblChipVideo.Text = F("Lib.Filter.Video", video);
        LblChipWeb.Text = F("Lib.Filter.Web", web);
        LblChipOther.Text = F("Lib.Filter.Other", other);

        TxtHeroScene.Text = F("Hero.SceneFormat", scene);
        TxtHeroAll.Text = F("Hero.AllFormat", total);
        TxtHeroLib.Text = _scan is { Libraries.Count: > 0 }
            ? F("Hero.SteamLibsFormat", _scan.Libraries.Count)
            : (_scan?.ManualOverrideUsed == true ? T("Hero.ManualDir") : F("Hero.SteamLibsFormat", 0));
    }

    private void UpdateDiagnostics()
    {
        if (_scan == null)
        {
            TxtDiagSummary.Text = T("Diag.NotReady");
            TxtDiagLog.Text = "";
            TxtDiagBadge.Text = T("Settings.Env.Badge.Scanning");
            DiagBadge.SetResourceReference(Border.BackgroundProperty, "DiagErrorBgBrush");
            TxtDiagBadge.SetResourceReference(TextBlock.ForegroundProperty, "DiagErrorTextBrush");
            return;
        }

        bool ok = _scan.WallpaperEngineFound || _scan.WorkshopFound || _scan.Wallpapers.Count > 0;
        DiagBadge.SetResourceReference(Border.BackgroundProperty, ok ? "DiagSuccessBgBrush" : "DiagErrorBgBrush");
        TxtDiagBadge.SetResourceReference(TextBlock.ForegroundProperty, ok ? "DiagSuccessTextBrush" : "DiagErrorTextBrush");
        TxtDiagBadge.Text = T(ok ? "Diag.Status.Ok" : "Diag.Status.NotFound");

        var sb = new StringBuilder();
        sb.AppendLine(F("Diag.Summary.Steam",
            _scan.SteamRoots.Count > 0 ? _scan.ShortSteamRoot : T("Diag.NotFound"),
            _scan.SteamRoots.Count));
        sb.AppendLine(F("Diag.Summary.Libraries", _scan.Libraries.Count));
        sb.AppendLine(F("Diag.Summary.We", _scan.WallpaperEnginePath ?? T("Diag.NotFound")));
        sb.AppendLine(F("Diag.Summary.Workshop",
            _scan.WorkshopPaths.Count > 0 ? string.Join("; ", _scan.WorkshopPaths) : T("Diag.NotFound")));
        sb.AppendLine(F("Diag.Summary.Wallpapers",
            _scan.Wallpapers.Count,
            _scan.SceneCount,
            _scan.ManualOverrideUsed ? T("Diag.ManualSuffix") : ""));
        TxtDiagSummary.Text = sb.ToString().TrimEnd();
        TxtDiagLog.Text = string.Join("\n", _scan.Logs);
    }

    private void CopyDiagSummary_Click(object sender, RoutedEventArgs e)
    {
        string text = TxtDiagSummary.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            Clipboard.SetDataObject(text, true);
            ShowToast(T("Toast.DiagCopied"), false);
        }
        catch
        {
            ShowToast(T("Toast.CopyFailed"), false);
        }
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
        TxtCount.Text = visible == _items.Count
            ? F("Lib.CountFormat", _items.Count)
            : F("Lib.CountFilteredFormat", visible, _items.Count);

        if (!_busy && _scan != null && visible == 0)
        {
            EmptyState.Visibility = Visibility.Visible;
            if (_items.Count == 0)
            {
                if (_scan.WallpaperEngineFound || _scan.WorkshopFound)
                {
                    TxtEmptyTitle.Text = T("Empty.NoWallpapersTitle");
                    TxtEmptySub.Text = T("Empty.NoWallpapersSub");
                }
                else
                {
                    TxtEmptyTitle.Text = T("Empty.NoWeTitle");
                    TxtEmptySub.Text = T("Empty.NoWeSub");
                }
            }
            else
            {
                TxtEmptyTitle.Text = T("Empty.NoMatchTitle");
                TxtEmptySub.Text = T("Empty.NoMatchSub");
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
            ToggleItemSelection(item);
    }

    private void ToggleItemSelection(WallpaperItem item)
    {
        item.IsSelected = !item.IsSelected;
        UpdateSelectionUi();
    }

    private List<WallpaperItem> GetSelectedItems()
        => _items.Where(i => i.IsSelected).ToList();

    private List<WallpaperItem> GetSelectedExtractableItems()
        => GetSelectedItems().Where(i => i.CanExtract).ToList();

    private void ClearSelection()
    {
        bool changed = false;
        foreach (var item in _items)
        {
            if (!item.IsSelected) continue;
            item.IsSelected = false;
            changed = true;
        }
        if (changed) UpdateSelectionUi();
    }

    private void UpdateSelectionUi()
    {
        if (NoSelectionPanel == null) return;
        var selected = GetSelectedItems();
        if (selected.Count == 0)
        {
            NoSelectionPanel.Visibility = Visibility.Visible;
            SelectedPanel.Visibility = Visibility.Collapsed;
            UpdateActionButtonsEnabled();
            return;
        }

        NoSelectionPanel.Visibility = Visibility.Collapsed;
        SelectedPanel.Visibility = Visibility.Visible;

        var primary = selected[0];
        SelPreviewBrush.ImageSource = primary.Preview;

        if (selected.Count == 1)
        {
            TxtSelTitle.Text = primary.Title;
            TxtSelTitle.ToolTip = primary.Title;
            TxtSelMeta.Text = $"{primary.TypeLabel} · {primary.Subtitle}";
            string target = GetItemOutputPath(primary);
            TxtActionOut.Text = target;
            TxtActionOut.ToolTip = target;
        }
        else
        {
            int extractableCount = selected.Count(i => i.CanExtract);
            TxtSelTitle.Text = F("Lib.SelectedCountFormat", selected.Count);
            TxtSelTitle.ToolTip = string.Join("\n", selected.Take(10).Select(i => i.Title)) +
                (selected.Count > 10 ? "\n…" : "");
            TxtSelMeta.Text = F("Lib.SelectedMetaFormat", extractableCount);
            TxtActionOut.Text = _settings.OutputDirectory;
            TxtActionOut.ToolTip = _settings.OutputDirectory;
        }

        UpdateActionButtonsEnabled();
    }

    private void UpdateActionButtonsEnabled()
    {
        if (BtnExtractAll == null) return;
        bool hasExtractable = _items.Any(i => i.CanExtract);
        BtnExtractAll.IsEnabled = !_busy && hasExtractable;
        BtnSideRescan.IsEnabled = !_busy && !_queueRunning && !_videoCopying;
        BtnEmptyRescan.IsEnabled = !_busy && !_queueRunning;
        BtnPkgExtract.IsEnabled = !_busy;
        BtnPkgOpenOut.IsEnabled = !_busy;

        var selected = GetSelectedItems();
        if (selected.Count > 0)
        {
            var extractable = selected.Where(i => i.CanExtract).ToList();
            bool canExtractAny = extractable.Count > 0;
            BtnExtract.IsEnabled = !_busy && canExtractAny;
            BtnAddQueue.IsEnabled = !_busy && canExtractAny;
            BtnImport.IsEnabled = !_busy && selected.Count == 1 && canExtractAny && !_queueRunning;
            BtnOpenSource.IsEnabled = !_busy && selected.Count == 1 && Directory.Exists(selected[0].FolderPath);

            if (selected.Count == 1)
            {
                var item = selected[0];
                BtnAddQueue.ToolTip = null;
                BtnExtract.ToolTip = item.CanExtract
                    ? T("Lib.Tip.Extract.Can")
                    : T(item.Type == "scene" ? "Lib.Tip.Extract.NoPkg" : "Lib.Tip.Extract.NotScene");
                BtnImport.ToolTip = item.CanExtract
                    ? T("Lib.Tip.Import.Can")
                    : T("Lib.Tip.Import.Not");
            }
            else
            {
                BtnExtract.ToolTip = F("Lib.Tip.Extract.Multi", extractable.Count);
                BtnAddQueue.ToolTip = F("Lib.Tip.AddQueue.Multi", extractable.Count);
                BtnImport.ToolTip = T("Lib.Tip.Import.Multi");
            }
        }
        else
        {
            BtnExtract.IsEnabled = false;
            BtnAddQueue.IsEnabled = false;
            BtnImport.IsEnabled = false;
            BtnOpenSource.IsEnabled = false;
            BtnAddQueue.ToolTip = null;
            BtnExtract.ToolTip = null;
            BtnImport.ToolTip = null;
        }

        UpdateVideoButtonsEnabled();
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
        var selected = GetSelectedItems();
        if (selected.Count == 1 && Directory.Exists(selected[0].FolderPath))
            OpenFolder(selected[0].FolderPath);
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = T("Settings.OutputDefault"),
            InitialDirectory = Directory.Exists(_settings.OutputDirectory)
                ? _settings.OutputDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dlg.ShowDialog(this) == true)
        {
            _settings.OutputDirectory = dlg.FolderName;
            _settings.Save();
            UpdateOutputPathUi();
            if (GetSelectedItems().Count > 0) UpdateSelectionUi();
            ShowToast(T("Toast.OutputUpdated"), false);
        }
    }

    // ===================== 视频库 =====================

    private void UpdateVideoLibraryUi()
    {
        if (TxtVideoCount == null) return;
        TxtVideoCount.Text = F("Video.CountFormat", _videos.Count);
        VideoEmptyState.Visibility = _videos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateVideoLastDirUi();
        UpdateVideoSelectionUi();
    }

    private void UpdateVideoLastDirUi()
    {
        if (TxtVideoLastDir == null) return;
        string configured = !string.IsNullOrWhiteSpace(_lastVideoExportDirectory)
            ? _lastVideoExportDirectory
            : _settings.LastVideoExportDirectory;
        bool hasLast = !string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured);
        string dir = hasLast ? configured : GetDefaultVideoExportDirectory();
        TxtVideoLastDir.Text = hasLast
            ? F("Video.LastDirFormat", dir)
            : F("Video.DefaultDirFormat", dir);
        TxtVideoLastDir.ToolTip = dir;
    }

    private void UpdateVideoSelectionUi()
    {
        if (NoVideoSelectionPanel == null) return;
        var selected = GetSelectedVideos();
        if (selected.Count == 0)
        {
            NoVideoSelectionPanel.Visibility = Visibility.Visible;
            SelectedVideoPanel.Visibility = Visibility.Collapsed;
            UpdateVideoButtonsEnabled();
            return;
        }

        NoVideoSelectionPanel.Visibility = Visibility.Collapsed;
        SelectedVideoPanel.Visibility = Visibility.Visible;

        var primary = selected[0];
        VideoSelPreviewBrush.ImageSource = primary.Preview;
        if (selected.Count == 1)
        {
            TxtVideoSelTitle.Text = primary.Title;
            TxtVideoSelTitle.ToolTip = primary.TargetFile ?? primary.Title;
            TxtVideoSelMeta.Text = $"{primary.TypeLabel} · {primary.Subtitle}";
            BtnVideoExtract.Content = T("Video.Extract");
        }
        else
        {
            long totalSize = selected.Sum(v => v.SizeBytes);
            TxtVideoSelTitle.Text = F("Video.SelectedCountFormat", selected.Count);
            TxtVideoSelTitle.ToolTip = string.Join("\n", selected.Take(10).Select(v => v.Title)) +
                (selected.Count > 10 ? "\n…" : "");
            TxtVideoSelMeta.Text = totalSize > 0
                ? F("Video.SelectedMetaFormat", selected.Count, WallpaperItem.FormatSize(totalSize))
                : F("Video.SelectedMetaNoSizeFormat", selected.Count);
            BtnVideoExtract.Content = F("Video.ExtractMultiFormat", selected.Count);
        }
        UpdateVideoButtonsEnabled();
    }

    private List<WallpaperItem> GetSelectedVideos()
        => _videos.Where(v => v.IsVideoSelected).ToList();

    private void ClearVideoSelection(IEnumerable<WallpaperItem>? items = null)
    {
        bool changed = false;
        foreach (var item in items ?? _videos)
        {
            if (!item.IsVideoSelected) continue;
            item.IsVideoSelected = false;
            changed = true;
        }
        if (changed) UpdateVideoSelectionUi();
    }

    private void VideoCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_busy || _videoCopying) return;
        if (sender is FrameworkElement fe && fe.DataContext is WallpaperItem item)
        {
            item.IsVideoSelected = !item.IsVideoSelected;
            UpdateVideoSelectionUi();
        }
    }

    private void UpdateVideoButtonsEnabled()
    {
        if (BtnVideoRescan == null) return;
        bool canRescan = !_busy && !_queueRunning && !_videoCopying;
        BtnVideoRescan.IsEnabled = canRescan;
        BtnVideoEmptyRescan.IsEnabled = canRescan;
        if (BtnSideRescan != null) BtnSideRescan.IsEnabled = canRescan;
        bool canInteract = !_busy && !_videoCopying;
        if (VideoList != null) VideoList.IsEnabled = canInteract;
        if (BtnVideoExtract != null)
            BtnVideoExtract.IsEnabled = canInteract && _videos.Any(v => v.IsVideoSelected);
    }

    private string GetDefaultVideoExportDirectory()
    {
        string configured = !string.IsNullOrWhiteSpace(_lastVideoExportDirectory)
            ? _lastVideoExportDirectory
            : _settings.LastVideoExportDirectory;
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
            return configured;
        string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        if (!string.IsNullOrWhiteSpace(videos) && Directory.Exists(videos)) return videos;
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrWhiteSpace(desktop) && Directory.Exists(desktop)) return desktop;
        return _settings.OutputDirectory;
    }

    private void RememberVideoExportDirectory(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir)) return;
        _lastVideoExportDirectory = dir;
        _settings.LastVideoExportDirectory = dir;
        _settings.Save();
    }

    private async void ExtractVideo_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _videoCopying) return;
        var selected = GetSelectedVideos();
        if (selected.Count == 0) return;
        if (selected.Count == 1)
            await ExtractSingleVideoAsync(selected[0]);
        else
            await ExtractMultipleVideosAsync(selected);
    }

    private async Task ExtractSingleVideoAsync(WallpaperItem item)
    {
        string source = item.TargetFile ?? "";
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            ShowToast(T("Video.Toast.NotFound"), false);
            return;
        }

        string ext = Path.GetExtension(source);
        string extLabel = string.IsNullOrWhiteSpace(ext) ? "Video" : ext.TrimStart('.').ToUpperInvariant();
        var dlg = new SaveFileDialog
        {
            Title = T("Video.SaveDialog.Title"),
            FileName = Path.GetFileName(source),
            InitialDirectory = GetDefaultVideoExportDirectory(),
            DefaultExt = ext,
            AddExtension = !string.IsNullOrWhiteSpace(ext),
            OverwritePrompt = true,
            Filter = string.IsNullOrWhiteSpace(ext)
                ? $"{T("Video.Filter.All")}|*.*"
                : $"{extLabel} ({ext})|*{ext}|{T("Video.Filter.All")}|*.*"
        };
        if (dlg.ShowDialog(this) != true || string.IsNullOrWhiteSpace(dlg.FileName)) return;

        string destination = dlg.FileName;
        string sourceFull;
        string destinationFull;
        try
        {
            sourceFull = Path.GetFullPath(source);
            destinationFull = Path.GetFullPath(destination);
        }
        catch (Exception ex)
        {
            ShowToast(F("Video.Toast.Failed", Shorten(ex.Message, 90)), false);
            return;
        }
        if (string.Equals(sourceFull, destinationFull, StringComparison.OrdinalIgnoreCase))
        {
            ShowToast(T("Video.Toast.SamePath"), false);
            return;
        }

        string? destDir = Path.GetDirectoryName(destinationFull);
        if (string.IsNullOrWhiteSpace(destDir))
        {
            ShowToast(T("Video.Toast.InvalidPath"), false);
            return;
        }

        try
        {
            if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir);
        }
        catch (Exception ex)
        {
            ShowToast(F("Video.Toast.Failed", Shorten(ex.Message, 90)), false);
            return;
        }

        await CopyVideosAsync(
            new[] { (item, sourceFull, destinationFull) },
            destDir,
            isBatch: false);
    }

    private async Task ExtractMultipleVideosAsync(List<WallpaperItem> selected)
    {
        var folderDlg = new OpenFolderDialog
        {
            Title = T("Video.FolderDialog.Title"),
            InitialDirectory = GetDefaultVideoExportDirectory(),
            Multiselect = false
        };
        if (folderDlg.ShowDialog(this) != true || string.IsNullOrWhiteSpace(folderDlg.FolderName)) return;

        string destDir;
        try
        {
            destDir = Path.GetFullPath(folderDlg.FolderName);
            if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir);
        }
        catch (Exception ex)
        {
            ShowToast(F("Video.Toast.Failed", Shorten(ex.Message, 90)), false);
            return;
        }

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targets = new List<(WallpaperItem Item, string Source, string Destination)>();
        int missing = 0;
        int skippedSame = 0;
        foreach (var item in selected)
        {
            string source = item.TargetFile ?? "";
            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
            {
                missing++;
                continue;
            }

            string sourceFull;
            try { sourceFull = Path.GetFullPath(source); }
            catch { missing++; continue; }

            string originalName = Path.GetFileName(sourceFull);
            if (string.IsNullOrWhiteSpace(originalName))
                originalName = $"{RepkgRunner.SanitizeFolderName(item.Title)}.mp4";
            string baseName = Path.GetFileNameWithoutExtension(originalName);
            string extension = Path.GetExtension(originalName);
            string candidate = originalName;
            int suffix = 2;
            while (!usedNames.Add(candidate))
                candidate = $"{baseName} ({suffix++}){extension}";

            string destinationFull = Path.Combine(destDir, candidate);
            if (string.Equals(sourceFull, destinationFull, StringComparison.OrdinalIgnoreCase))
            {
                skippedSame++;
                continue;
            }
            targets.Add((item, sourceFull, destinationFull));
        }

        if (targets.Count == 0)
        {
            ShowToast(T(missing > 0 ? "Video.Toast.NotFound" : "Video.Toast.SamePath"), false);
            return;
        }

        int existingCount = 0;
        foreach (var target in targets)
        {
            try
            {
                if (File.Exists(target.Destination)) existingCount++;
            }
            catch { }
        }
        string confirmBody = existingCount > 0
            ? F("Video.Batch.ConfirmBodyOverwrite", targets.Count, destDir, existingCount)
            : F("Video.Batch.ConfirmBody", targets.Count, destDir);
        if (!AppMessageDialog.Confirm(
                this,
                T("Video.Batch.ConfirmTitle"),
                confirmBody,
                T("Dialog.Continue"),
                T("Common.Cancel"),
                AppMessageTone.Question))
            return;

        await CopyVideosAsync(targets, destDir, isBatch: true);
    }

    private async Task CopyVideosAsync(
        IReadOnlyList<(WallpaperItem Item, string Source, string Destination)> targets,
        string destDir,
        bool isBatch)
    {
        if (targets.Count == 0) return;
        var cts = new CancellationTokenSource();
        _videoCopyCts = cts;
        _videoCopying = true;
        _videoCopyIsBatch = isBatch;
        _videoCopyCount = targets.Count;
        _videoCopyIndex = 1;
        _videoCopyCurrentTitle = targets[0].Item.Title;
        _videoCopyShownCopied = 0;
        _videoCopyShownTotal = 0;
        _videoCopyCanceling = false;

        long totalBytes = 0;
        var fileSizes = new long[targets.Count];
        for (int i = 0; i < targets.Count; i++)
        {
            try
            {
                long length = new FileInfo(targets[i].Source).Length;
                fileSizes[i] = length;
                totalBytes += length;
            }
            catch
            {
                fileSizes[i] = 0;
            }
        }
        if (totalBytes <= 0) totalBytes = 1;

        long completedBytes = 0;
        int copiedCount = 0;
        int failedCount = 0;
        string lastError = "";
        bool canceled = false;
        var succeeded = new List<WallpaperItem>();

        try
        {
            VideoCopyPanel.Visibility = Visibility.Visible;
            VideoCopyProgress.Value = 0;
            BtnVideoCopyCancel.IsEnabled = true;
            TxtVideoCopyFile.ToolTip = targets[0].Destination;
            ApplyVideoCopyLocalizedText();
            UpdateVideoCopyProgress(0, totalBytes);
            TxtVideoCopyStatus.Text = T("Video.Copy.Preparing");
            UpdateVideoButtonsEnabled();

            for (int i = 0; i < targets.Count; i++)
            {
                if (cts.Token.IsCancellationRequested)
                {
                    canceled = true;
                    break;
                }

                var target = targets[i];
                string destDirPath = Path.GetDirectoryName(target.Destination) ?? destDir;
                string tempPath = Path.Combine(destDirPath, $".{Path.GetFileName(target.Destination)}.{Guid.NewGuid():N}.part");
                bool moved = false;
                try
                {
                    if (!Directory.Exists(destDirPath)) Directory.CreateDirectory(destDirPath);
                    _videoCopyIndex = i + 1;
                    _videoCopyCurrentTitle = target.Item.Title;
                    _videoCopyCanceling = false;
                    ApplyVideoCopyLocalizedText();
                    TxtVideoCopyFile.ToolTip = target.Destination;
                    long baseBytes = completedBytes;
                    long fileTotal = fileSizes[i];

                    await Task.Run(async () =>
                    {
                        const int bufferSize = 1024 * 1024;
                        var buffer = new byte[bufferSize];
                        long copied = 0;
                        long lastReport = 0;
                        var sw = Stopwatch.StartNew();

                        await using (var input = new FileStream(target.Source, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan))
                        await using (var output = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan))
                        {
                            int read;
                            while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cts.Token).ConfigureAwait(false)) > 0)
                            {
                                await output.WriteAsync(buffer.AsMemory(0, read), cts.Token).ConfigureAwait(false);
                                copied += read;
                                long now = sw.ElapsedMilliseconds;
                                if (now - lastReport >= 120 || (fileTotal > 0 && copied >= fileTotal))
                                {
                                    lastReport = now;
                                    long snapshot = baseBytes + copied;
                                    Dispatcher.Invoke(() => UpdateVideoCopyProgress(snapshot, totalBytes));
                                }
                            }
                            await output.FlushAsync(cts.Token).ConfigureAwait(false);
                        }

                        cts.Token.ThrowIfCancellationRequested();
                        File.Move(tempPath, target.Destination, overwrite: true);
                    }, cts.Token);

                    moved = true;
                    completedBytes = baseBytes + Math.Max(fileTotal, 0);
                    copiedCount++;
                    succeeded.Add(target.Item);
                    UpdateVideoCopyProgress(completedBytes, totalBytes);
                }
                catch (OperationCanceledException)
                {
                    canceled = true;
                    break;
                }
                catch (Exception ex)
                {
                    failedCount++;
                    lastError = ex.Message;
                }
                finally
                {
                    if (!moved) TryDeleteFile(tempPath);
                }
            }
        }
        finally
        {
            if (copiedCount > 0)
                RememberVideoExportDirectory(destDir);
            VideoCopyPanel.Visibility = Visibility.Collapsed;
            _videoCopying = false;
            _videoCopyCanceling = false;
            if (ReferenceEquals(_videoCopyCts, cts)) _videoCopyCts = null;
            cts.Dispose();
            UpdateVideoButtonsEnabled();
            UpdateVideoLastDirUi();
        }

        ClearVideoSelection(succeeded);
        if (canceled)
        {
            ShowToast(T("Video.Toast.Canceled"), false);
            return;
        }
        if (failedCount == 0)
        {
            if (isBatch)
                ShowToast(F("Video.Toast.BatchExtracted", copiedCount, destDir), true, destDir);
            else
                ShowToast(F("Video.Toast.Extracted", targets[0].Destination), true, destDir);
            return;
        }
        if (isBatch)
            ShowToast(F("Video.Toast.BatchFailed", copiedCount, failedCount, Shorten(lastError, 90)), false);
        else
            ShowToast(F("Video.Toast.Failed", Shorten(lastError, 90)), false);
    }

    private void ApplyVideoCopyLocalizedText()
    {
        if (TxtVideoCopyTitle == null || TxtVideoCopyFile == null) return;
        TxtVideoCopyTitle.Text = T(_videoCopyIsBatch ? "Video.Copy.BatchTitle" : "Video.Copy.ProgressTitle");
        if (!_videoCopying) return;
        TxtVideoCopyFile.Text = _videoCopyIsBatch
            ? F("Video.Copy.BatchFileFormat", _videoCopyIndex, _videoCopyCount, _videoCopyCurrentTitle)
            : _videoCopyCurrentTitle;
        RenderVideoCopyProgress();
        if (_videoCopyCanceling)
            TxtVideoCopyStatus.Text = T("Video.Copy.Canceling");
    }

    private void RenderVideoCopyProgress()
    {
        if (VideoCopyProgress == null || TxtVideoCopyStatus == null) return;
        double percent = _videoCopyShownTotal > 0
            ? Math.Clamp(_videoCopyShownCopied * 100.0 / _videoCopyShownTotal, 0, 100)
            : 0;
        VideoCopyProgress.Value = percent;
        string copiedText = _videoCopyShownCopied > 0 ? WallpaperItem.FormatSize(_videoCopyShownCopied) : "0 B";
        string totalText = _videoCopyShownTotal > 0 ? WallpaperItem.FormatSize(_videoCopyShownTotal) : "0 B";
        TxtVideoCopyStatus.Text = _videoCopyIsBatch
            ? F("Video.Copy.BatchProgressFormat", percent, copiedText, totalText)
            : F("Video.Copy.ProgressFormat", percent, copiedText, totalText);
    }

    private void UpdateVideoCopyProgress(long copied, long total)
    {
        _videoCopyShownCopied = copied;
        _videoCopyShownTotal = total;
        if (_videoCopyCanceling)
        {
            if (TxtVideoCopyStatus != null) TxtVideoCopyStatus.Text = T("Video.Copy.Canceling");
            return;
        }
        RenderVideoCopyProgress();
    }

    private void VideoCopyCancel_Click(object sender, RoutedEventArgs e)
    {
        if (!_videoCopying || _videoCopyCts == null) return;
        _videoCopyCanceling = true;
        BtnVideoCopyCancel.IsEnabled = false;
        TxtVideoCopyStatus.Text = T("Video.Copy.Canceling");
        _videoCopyCts.Cancel();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    // ===================== 批处理队列 =====================

    private ExtractionJob CreateLibraryJob(WallpaperItem item) => new()
    {
        Title = item.Title,
        InputPath = item.PkgPath!,
        OutputDirectory = GetItemOutputPath(item),
        Kind = ExtractionJobKind.LibraryScene,
        SourceId = item.Id,
        SourceFolderPath = item.FolderPath,
        OnlyImages = _settings.OnlyImages
    };

    private bool HasActiveLibraryJob(string id)
        => _jobs.Any(j => j.Kind == ExtractionJobKind.LibraryScene &&
                          string.Equals(j.SourceId, id, StringComparison.OrdinalIgnoreCase) &&
                          j.Status is ExtractionJobStatus.Waiting or ExtractionJobStatus.Running);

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

    private void AddToQueue_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var extractable = GetSelectedExtractableItems();
        if (extractable.Count == 0)
        {
            ShowToast(T("Toast.NotScene"), false);
            return;
        }

        var pending = extractable.Where(i => !HasActiveLibraryJob(i.Id)).ToList();
        if (pending.Count == 0)
        {
            ShowToast(T("Queue.Toast.AlreadyQueued"), false);
            return;
        }

        foreach (var item in pending)
            _jobs.Add(CreateLibraryJob(item));
        UpdateQueueUi();
        ClearSelection();
        ShowToast(
            pending.Count == 1
                ? F("Queue.Toast.AddedManualSingle", pending[0].Title)
                : F("Queue.Toast.AddedManual", pending.Count),
            false);
    }

    private async void ExtractSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var extractable = GetSelectedExtractableItems();
        if (extractable.Count == 0)
        {
            ShowToast(T("Toast.NotScene"), false);
            return;
        }

        var pending = extractable.Where(i => !HasActiveLibraryJob(i.Id)).ToList();
        if (pending.Count == 0)
        {
            SwitchPage("queue");
            ShowToast(T("Queue.Toast.AlreadyQueued"), false);
            return;
        }

        if (!AppMessageDialog.Confirm(
                this,
                T("Queue.Confirm.SelectedTitle"),
                F("Queue.Confirm.SelectedBody", pending.Count, _settings.OutputDirectory),
                T("Dialog.Continue"),
                T("Common.Cancel"),
                AppMessageTone.Question))
            return;

        foreach (var item in pending)
            _jobs.Add(CreateLibraryJob(item));
        UpdateQueueUi();
        ClearSelection();
        SwitchPage("queue");
        if (_queueRunning)
        {
            ShowToast(
                pending.Count == 1
                    ? F("Queue.Toast.AddedSingle", pending[0].Title)
                    : F("Queue.Toast.Added", pending.Count),
                false);
            return;
        }
        await StartQueueIfNeededAsync();
    }

    private async void ExtractAll_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var scenes = _items.Where(i => i.CanExtract).ToList();
        if (scenes.Count == 0)
        {
            ShowToast(T("Queue.Toast.NoScenes"), false);
            return;
        }

        if (!AppMessageDialog.Confirm(
                this,
                T("Queue.Confirm.AllTitle"),
                F("Queue.Confirm.AllBody", scenes.Count, _settings.OutputDirectory),
                T("Dialog.Continue"),
                T("Common.Cancel"),
                AppMessageTone.Question))
            return;

        int added = 0;
        foreach (var item in scenes)
        {
            if (HasActiveLibraryJob(item.Id)) continue;
            _jobs.Add(CreateLibraryJob(item));
            added++;
        }
        if (added == 0)
        {
            SwitchPage("queue");
            ShowToast(T("Queue.Toast.AlreadyQueued"), false);
            return;
        }
        ClearSelection();
        UpdateQueueUi();
        SwitchPage("queue");
        if (_queueRunning)
        {
            ShowToast(F("Queue.Toast.Added", added), false);
            return;
        }
        await StartQueueIfNeededAsync();
    }

    private async Task StartQueueIfNeededAsync()
    {
        if (_busy || _queueRunning || _queueStarting) return;
        if (!_jobs.Any(j => j.Status == ExtractionJobStatus.Waiting))
        {
            ShowToast(T("Queue.Toast.NoWaiting"), false);
            return;
        }
        _queueStarting = true;
        UpdateQueueUi();
        try
        {
            if (!await EnsureRepkgAsync()) return;
            if (_queueRunning || _busy) return;
            StartQueueWorker();
        }
        finally
        {
            _queueStarting = false;
            UpdateQueueUi();
        }
    }

    private void StartQueueWorker()
    {
        if (_queueRunning || _busy) return;
        _queueRunning = true;
        _queueCancelRequested = false;
        UpdateQueueUi();
        UpdateActionButtonsEnabled();
        _ = ProcessQueueAsync();
    }

    private async void QueueStart_Click(object sender, RoutedEventArgs e)
    {
        if (_queueRunning || _queueStarting) return;
        if (_busy)
        {
            ShowToast(T("Queue.Toast.BusyBlocked"), false);
            return;
        }
        if (!_jobs.Any(j => j.Status == ExtractionJobStatus.Waiting))
        {
            ShowToast(T("Queue.Toast.NoWaiting"), false);
            return;
        }
        await StartQueueIfNeededAsync();
    }

    private void QueueCancel_Click(object sender, RoutedEventArgs e)
    {
        if (!_queueRunning) return;
        _queueCancelRequested = true;
        try
        {
            _jobCts?.Cancel();
            _extractCts?.Cancel();
            TxtQueueCurrentLog.Text = T("Busy.Canceling");
        }
        catch { }
        UpdateQueueUi();
    }

    private async void QueueRetryFailed_Click(object sender, RoutedEventArgs e)
    {
        await RetryFailedJobsAsync();
    }

    private async Task RetryFailedJobsAsync()
    {
        if (_queueRunning || _queueStarting) return;
        if (_busy)
        {
            ShowToast(T("Queue.Toast.BusyBlocked"), false);
            return;
        }
        bool any = false;
        foreach (var job in _jobs.Where(j => j.Status == ExtractionJobStatus.Failed))
        {
            job.ResetForRetry();
            any = true;
        }
        if (!any)
        {
            ShowToast(T("Queue.Toast.NoWaiting"), false);
            return;
        }
        _lastFailures = Array.Empty<ExtractionFailureInfo>();
        UpdateQueueUi();
        SwitchPage("queue");
        await StartQueueIfNeededAsync();
    }

    private void QueueClear_Click(object sender, RoutedEventArgs e)
    {
        if (_queueRunning) return;
        var toRemove = _jobs.Where(j => j.Status is ExtractionJobStatus.Completed or ExtractionJobStatus.Canceled).ToList();
        foreach (var job in toRemove) _jobs.Remove(job);
        if (toRemove.Count > 0)
        {
            _lastFailures = Array.Empty<ExtractionFailureInfo>();
            UpdateQueueUi();
        }
    }

    private void QueueGoLibrary_Click(object sender, RoutedEventArgs e)
    {
        SwitchPage("library");
    }

    private void OnQueueLog(ExtractionJob job, string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        ExtractionLogBuffer.Add("repkg", line);
        if (line.StartsWith("* Reading:", StringComparison.OrdinalIgnoreCase)) return;

        void Apply()
        {
            if (job.Status != ExtractionJobStatus.Running) return;
            _lastLogLine = line;
            TxtQueueCurrentLog.Text = Shorten(line, 110);
        }
        if (Dispatcher.CheckAccess()) Apply();
        else Dispatcher.BeginInvoke(new Action(Apply));
    }

    private void UpdateJobProgress(ExtractionJob job, double percent)
    {
        if (job.Status != ExtractionJobStatus.Running) return;
        job.Progress = Math.Min(99, Math.Max(job.Progress, percent));
        UpdateQueueProgressUi();
    }

    private async Task ProcessQueueAsync()
    {
        _queueCancelRequested = false;
        using var queueCts = new CancellationTokenSource();
        _extractCts = queueCts;
        var queueCt = queueCts.Token;
        var sw = Stopwatch.StartNew();
        bool canceledByUser = false;
        var runJobs = new List<ExtractionJob>();

        SwitchPage("queue");
        UpdateQueueUi();

        try
        {
            while (!queueCt.IsCancellationRequested)
            {
                var job = _jobs.FirstOrDefault(j => j.Status == ExtractionJobStatus.Waiting);
                if (job == null) break;
                runJobs.Add(job);

                _currentJob = job;
                job.Status = ExtractionJobStatus.Running;
                job.Progress = 0;
                job.ImageCount = 0;
                job.ErrorMessage = "";
                _lastLogLine = "";
                TxtQueueCurrentLog.Text = T("Queue.Progress.Starting");
                UpdateQueueUi();

                if (string.IsNullOrWhiteSpace(_repkgExe) || !File.Exists(_repkgExe))
                {
                    bool ready = await EnsureRepkgAsync();
                    if (!ready)
                    {
                        string reason = T("Queue.Error.EngineNotReady");
                        job.Status = ExtractionJobStatus.Failed;
                        job.ErrorMessage = reason;
                        ExtractionLogBuffer.Add("queue", $"FAILED {job.Title} | engine not ready");
                        foreach (var pending in _jobs.Where(j => j != job && j.Status == ExtractionJobStatus.Waiting).ToList())
                        {
                            pending.Status = ExtractionJobStatus.Failed;
                            pending.ErrorMessage = reason;
                            runJobs.Add(pending);
                            ExtractionLogBuffer.Add("queue", $"FAILED {pending.Title} | engine not ready");
                        }
                        _currentJob = null;
                        UpdateQueueUi();
                        break;
                    }
                }

                ExtractionLogBuffer.Add("queue", $"START {job.Title} | in={job.InputPath} | out={job.OutputDirectory}");
                _jobCts?.Dispose();
                _jobCts = new CancellationTokenSource();
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(queueCt, _jobCts.Token);
                _queuePulseTimer?.Start();

                RepkgResult result;
                try
                {
                    result = await RepkgRunner.ExtractAsync(
                        _repkgExe,
                        job.InputPath,
                        job.OutputDirectory,
                        job.OnlyImages,
                        line => OnQueueLog(job, line),
                        linked.Token,
                        percent =>
                        {
                            if (Dispatcher.CheckAccess()) UpdateJobProgress(job, percent);
                            else Dispatcher.BeginInvoke(new Action(() => UpdateJobProgress(job, percent)));
                        });
                }
                catch (Exception ex)
                {
                    result = new RepkgResult
                    {
                        Success = false,
                        OutputDirectory = job.OutputDirectory,
                        Message = ex.Message
                    };
                }
                finally
                {
                    _queuePulseTimer?.Stop();
                    _jobCts?.Dispose();
                    _jobCts = null;
                }

                if (result.Success)
                {
                    job.Progress = 100;
                    job.ImageCount = result.ImageCount;
                    job.Status = ExtractionJobStatus.Completed;
                    _lastOutputDir = job.OutputDirectory;
                    ExtractionLogBuffer.Add("queue", $"DONE {job.Title} images={result.ImageCount} out={job.OutputDirectory}");
                }
                else if (result.Canceled || queueCt.IsCancellationRequested || _queueCancelRequested)
                {
                    job.Status = ExtractionJobStatus.Canceled;
                    job.Progress = 0;
                    job.ErrorMessage = "";
                    canceledByUser = true;
                    ExtractionLogBuffer.Add("queue", $"CANCELED {job.Title}");
                    _currentJob = null;
                    UpdateQueueUi();
                    break;
                }
                else
                {
                    job.Status = ExtractionJobStatus.Failed;
                    job.ErrorMessage = Shorten(result.Message, 240);
                    ExtractionLogBuffer.Add("queue", $"FAILED {job.Title} | {result.Message}");
                }

                _currentJob = null;
                UpdateQueueUi();
            }
        }
        finally
        {
            _queuePulseTimer?.Stop();
            _jobCts?.Dispose();
            _jobCts = null;
            _currentJob = null;
            _queueRunning = false;
            _queueCancelRequested = false;
            if (ReferenceEquals(_extractCts, queueCts)) _extractCts = null;
            UpdateQueueUi();
            UpdateActionButtonsEnabled();
        }

        if (canceledByUser || queueCt.IsCancellationRequested)
        {
            ShowToast(T("Queue.Toast.Canceled"), false);
            return;
        }

        var runCompleted = runJobs.Where(j => j.Status == ExtractionJobStatus.Completed).ToList();
        var runFailed = runJobs.Where(j => j.Status == ExtractionJobStatus.Failed).ToList();

        if (runFailed.Count == 0)
        {
            if (runCompleted.Count > 0)
            {
                double elapsedSeconds = sw.Elapsed.TotalSeconds;
                string outputRoot = FindCommonOutputDirectory(runCompleted);
                int totalImages = runCompleted.Sum(j => j.ImageCount);
                var doneDialog = new BatchCompletedDialog(runCompleted.Count, totalImages, elapsedSeconds, outputRoot)
                {
                    Owner = this
                };
                doneDialog.ShowDialog();
                if (doneDialog.OpenFolderRequested)
                    OpenFolder(outputRoot);

                string msg = F("Queue.Toast.AllDone", runCompleted.Count, totalImages, elapsedSeconds.ToString("0.#"));
                ShowToast(msg, true, outputRoot);
            }
            return;
        }

        var failures = runFailed
            .Select(j => new ExtractionFailureInfo(j.Title, j.InputPath, j.OutputDirectory, j.ErrorMessage))
            .ToList();
        await ShowFailureDialogAsync(failures, canRetry: true, fromQueue: true);
    }

    private string FindCommonOutputDirectory(IReadOnlyList<ExtractionJob> jobs)
    {
        if (jobs.Count == 0) return _settings.OutputDirectory;
        if (jobs.Count == 1) return jobs[0].OutputDirectory;

        var dirs = new List<string>();
        foreach (var job in jobs)
        {
            try
            {
                dirs.Add(Path.GetFullPath(job.OutputDirectory));
            }
            catch
            {
                return _settings.OutputDirectory;
            }
        }

        string? common = dirs[0];
        foreach (var dir in dirs.Skip(1))
        {
            while (common != null && !IsSameOrAncestorDirectory(common, dir))
                common = Directory.GetParent(common)?.FullName;
            if (common == null) return _settings.OutputDirectory;
        }

        return !string.IsNullOrWhiteSpace(common) && Directory.Exists(common)
            ? common
            : _settings.OutputDirectory;
    }

    private static bool IsSameOrAncestorDirectory(string ancestor, string path)
    {
        if (string.Equals(ancestor, path, StringComparison.OrdinalIgnoreCase)) return true;
        string prefix = ancestor.EndsWith(Path.DirectorySeparatorChar)
            ? ancestor
            : ancestor + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private void UpdateQueueProgressUi()
    {
        if (QueueOverallProgress == null) return;
        int total = _jobs.Count;
        double sum = 0;
        foreach (var job in _jobs)
        {
            sum += job.Status switch
            {
                ExtractionJobStatus.Completed => 100,
                ExtractionJobStatus.Failed => 100,
                ExtractionJobStatus.Running => Math.Clamp(job.Progress, 0, 100),
                _ => 0
            };
        }
        double overall = total == 0 ? 0 : sum / total;
        QueueOverallProgress.Value = overall;
        TxtQueuePercent.Text = $"{overall:0}%";

        int completed = _jobs.Count(j => j.Status == ExtractionJobStatus.Completed);
        int failed = _jobs.Count(j => j.Status == ExtractionJobStatus.Failed);
        int canceled = _jobs.Count(j => j.Status == ExtractionJobStatus.Canceled);
        int waiting = _jobs.Count(j => j.Status == ExtractionJobStatus.Waiting);

        if (total == 0)
            TxtQueueSummary.Text = T("Queue.Summary.Empty");
        else if (_queueRunning)
        {
            int index = _currentJob != null ? _jobs.IndexOf(_currentJob) + 1 : Math.Min(completed + failed + canceled + 1, total);
            TxtQueueSummary.Text = F("Queue.Summary.Running", Math.Clamp(index, 1, total), total, _currentJob?.Title ?? "");
        }
        else if (waiting > 0)
        {
            TxtQueueSummary.Text = canceled > 0
                ? F("Queue.Summary.Canceled", waiting)
                : F("Queue.Summary.Ready", waiting);
        }
        else if (canceled > 0 && failed == 0 && completed == 0)
            TxtQueueSummary.Text = F("Queue.Summary.Canceled", 0);
        else if (canceled > 0)
            TxtQueueSummary.Text = F("Queue.Summary.FinishedWithCanceled", completed, canceled, failed);
        else if (failed > 0 && completed == 0)
            TxtQueueSummary.Text = F("Queue.Summary.Failed", failed);
        else
            TxtQueueSummary.Text = F("Queue.Summary.Completed", completed, failed);
    }

    private void UpdateQueueUi()
    {
        if (QueueOverallProgress == null || TxtQueueSummary == null) return;
        int total = _jobs.Count;
        int waiting = _jobs.Count(j => j.Status == ExtractionJobStatus.Waiting);
        int failed = _jobs.Count(j => j.Status == ExtractionJobStatus.Failed);
        int completedOrCanceled = _jobs.Count(j => j.Status is ExtractionJobStatus.Completed or ExtractionJobStatus.Canceled);

        QueueEmptyState.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;
        QueueList.Visibility = total == 0 ? Visibility.Collapsed : Visibility.Visible;

        BtnQueueStart.IsEnabled = !_busy && !_queueRunning && !_queueStarting && waiting > 0;
        BtnQueueCancel.IsEnabled = _queueRunning && !_queueCancelRequested;
        BtnQueueRetryFailed.IsEnabled = !_busy && !_queueRunning && failed > 0;
        BtnQueueClear.IsEnabled = !_queueRunning && completedOrCanceled > 0;

        int badge = waiting + _jobs.Count(j => j.Status == ExtractionJobStatus.Running);
        if (QueueNavBadge != null)
        {
            QueueNavBadge.Visibility = badge > 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtQueueBadge.Text = badge.ToString();
        }

        UpdateQueueProgressUi();
        UpdateVideoButtonsEnabled();
    }

    // ===================== 提取失败提示与诊断包 =====================

    private async Task ShowFailureDialogAsync(IReadOnlyList<ExtractionFailureInfo> failures, bool canRetry, bool fromQueue)
    {
        if (failures.Count == 0) return;
        _lastFailures = failures.ToList();
        var dlg = new ExtractionFailedDialog(failures, canRetry) { Owner = this };
        dlg.ShowDialog();
        if (dlg.ExportDiagnosticsRequested)
        {
            ExportDiagnosticsInteractive();
            return;
        }
        if (dlg.RetryRequested && canRetry && fromQueue)
            await RetryFailedJobsAsync();
    }

    private List<ExtractionFailureInfo> CollectFailures()
    {
        var list = _jobs
            .Where(j => j.Status == ExtractionJobStatus.Failed)
            .Select(j => new ExtractionFailureInfo(j.Title, j.InputPath, j.OutputDirectory, j.ErrorMessage))
            .ToList();
        foreach (var failure in _lastFailures)
        {
            if (!list.Any(x => string.Equals(x.InputPath, failure.InputPath, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(x.OutputDirectory, failure.OutputDirectory, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(x.ErrorMessage, failure.ErrorMessage, StringComparison.Ordinal)))
                list.Add(failure);
        }
        return list;
    }

    private void ExportDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        ExportDiagnosticsInteractive();
    }

    private void OpenLocalDataFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.SettingsDirectory);
            OpenFolder(AppSettings.SettingsDirectory);
        }
        catch (Exception ex)
        {
            ShowToast(F("Toast.OpenDataFailed", ex.Message), false);
        }
    }

    private void ExportDiagnosticsInteractive()
    {
        var dlg = new SaveFileDialog
        {
            Title = T("Settings.Diag.DialogTitle"),
            Filter = "ZIP (*.zip)|*.zip",
            FileName = $"NekoPKG-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
            DefaultExt = ".zip",
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = Directory.Exists(_settings.OutputDirectory)
                ? _settings.OutputDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dlg.ShowDialog(this) != true) return;

        try
        {
            var context = new DiagnosticContext(
                _settings,
                _scan,
                _lastEngineCheck,
                _jobs.ToList(),
                CollectFailures());
            DiagnosticPackageService.Create(dlg.FileName, context);
            _lastFailures = Array.Empty<ExtractionFailureInfo>();
            TxtDiagExportStatus.Text = F("Settings.Diag.Saved", dlg.FileName);
            ShowToast(F("Settings.Diag.Saved", dlg.FileName), true, Path.GetDirectoryName(dlg.FileName) ?? _settings.OutputDirectory);
        }
        catch (Exception ex)
        {
            TxtDiagExportStatus.Text = F("Settings.Diag.Failed", ex.Message);
            ShowToast(F("Toast.DiagFailed", ex.Message), false);
        }
    }

    // ===================== 导入壁纸编辑器 =====================

    private async void ImportToEditor_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var selected = GetSelectedItems();
        if (selected.Count != 1) return;
        if (_queueRunning)
        {
            ShowToast(T("Toast.ImportQueueBusy"), false);
            return;
        }
        var item = selected[0];
        if (!item.CanExtract)
        {
            ShowToast(T("Toast.ImportOnlyScene"), false);
            return;
        }
        if (!await EnsureRepkgAsync()) return;
        if (_busy) return;
        if (_queueRunning)
        {
            ShowToast(T("Toast.ImportQueueBusy"), false);
            return;
        }

        string? wePath = _scan?.WallpaperEnginePath;
        if (string.IsNullOrWhiteSpace(wePath) || !Directory.Exists(wePath))
        {
            wePath = ResolveWePathFromCustom();
        }
        if (string.IsNullOrWhiteSpace(wePath) || !Directory.Exists(wePath))
        {
            ShowToast(T("Toast.NoWe"), false);
            return;
        }

        string target = Path.Combine(wePath, "projects", "myprojects", RepkgRunner.SanitizeFolderName($"{item.Id}_{item.Title}"));
        try
        {
            Directory.CreateDirectory(target);
        }
        catch (Exception ex)
        {
            ShowToast(F("Toast.ImportCreateFailed", ex.Message), false);
            return;
        }

        using var importCts = new CancellationTokenSource();
        _importCts = importCts;

        SetBusy(true, BusyMode.Extract, item.Title);
        StartBusyLogTimer();
        ExtractProgress.Value = 0;
        _lastLogLine = "";

        // 导入需要完整的 .json / .tex 内容，因此强制 onlyImages: false
        RepkgResult result;
        try
        {
            result = await RepkgRunner.ExtractAsync(_repkgExe, item.PkgPath!, target, false, line => _lastLogLine = line, importCts.Token);
        }
        catch (Exception ex)
        {
            result = new RepkgResult
            {
                Success = false,
                OutputDirectory = target,
                Message = ex.Message
            };
        }
        finally
        {
            if (ReferenceEquals(_importCts, importCts)) _importCts = null;
        }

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
            ShowToast(T("Toast.ImportDone"), true, target);
        }
        else
        {
            StopBusyLogTimer();
            SetBusy(false);
            if (result.Canceled)
            {
                ShowToast(T("Toast.ImportCanceled"), false);
            }
            else
            {
                ShowToast(F("Toast.ImportFailed", Shorten(result.Message, 90)), false);
                await ShowFailureDialogAsync(
                    new[] { new ExtractionFailureInfo(item.Title, item.PkgPath!, target, result.Message) },
                    canRetry: false,
                    fromQueue: false);
            }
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
        if (!_busy || _importCts == null) return;
        try
        {
            _busyCanceling = true;
            _importCts.Cancel();
            TxtBusyTitle.Text = T("Busy.Canceling");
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

    // ===================== PKG / MPKG 手动提取（支持多文件队列） =====================

    private void PkgDropZone_Click(object sender, MouseButtonEventArgs e)
    {
        if (_busy) return;
        var dlg = new OpenFileDialog
        {
            Title = T("Pkg.Dialog.ChooseFile"),
            Filter = T("Pkg.Filter.Pkg"),
            CheckFileExists = true,
            Multiselect = true
        };
        if (dlg.ShowDialog(this) == true && dlg.FileNames.Length > 0)
            SetPkgFiles(dlg.FileNames);
    }

    private void PkgDropZone_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = !_busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void PkgDropZone_Drop(object sender, DragEventArgs e)
    {
        if (_busy) return;
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            var valid = files.Where(IsPkgFile).ToList();
            if (valid.Count > 0)
                SetPkgFiles(valid);
            else if (files.Length > 0)
                SetPkgStatus("Pkg.Status.BadType");
        }
        e.Handled = true;
    }

    private static bool IsPkgFile(string path)
    {
        if (!File.Exists(path)) return false;
        string ext = Path.GetExtension(path);
        return ext.Equals(".pkg", StringComparison.OrdinalIgnoreCase) || ext.Equals(".mpkg", StringComparison.OrdinalIgnoreCase);
    }

    private void SetPkgFiles(IEnumerable<string> paths)
    {
        var valid = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            if (!IsPkgFile(path)) continue;
            string full;
            try { full = Path.GetFullPath(path); } catch { continue; }
            if (seen.Add(full)) valid.Add(full);
        }
        if (valid.Count == 0)
        {
            SetPkgStatus("Pkg.Status.BadType");
            return;
        }

        _pkgFiles.Clear();
        _pkgFiles.AddRange(valid);
        PkgResultCard.Visibility = Visibility.Collapsed;

        if (_pkgFiles.Count == 1)
        {
            string path = _pkgFiles[0];
            TxtPkgFile.Text = path;
            TxtPkgFile.ToolTip = path;
            string outDefault = Path.Combine(_settings.OutputDirectory,
                RepkgRunner.SanitizeFolderName(Path.GetFileNameWithoutExtension(path)) + "_extracted");
            TxtPkgOut.Text = outDefault;
            TxtPkgOut.ToolTip = outDefault;
            SetPkgStatus("Pkg.Status.Selected");
            TxtPkgLog.Text = F("Pkg.Log.SelectedFormat", path, outDefault);
        }
        else
        {
            TxtPkgFile.Text = F("Pkg.Status.SelectedMany", _pkgFiles.Count);
            TxtPkgFile.ToolTip = string.Join("\n", _pkgFiles);
            string outRoot = Path.Combine(_settings.OutputDirectory, "pkg_output");
            TxtPkgOut.Text = outRoot;
            TxtPkgOut.ToolTip = outRoot;
            SetPkgStatus("Pkg.Status.SelectedMany", _pkgFiles.Count);
            string fileList = string.Join("\n", _pkgFiles.Select(f => "  · " + f));
            TxtPkgLog.Text = F("Pkg.Log.SelectedManyFormat", _pkgFiles.Count, fileList);
        }
    }

    private void BrowsePkgOut_Click(object sender, RoutedEventArgs e)
    {
        var current = TxtPkgOut.Text.Trim();
        var dlg = new OpenFolderDialog
        {
            Title = T("Pkg.Dialog.ChooseOutput"),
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
            ShowToast(T("Toast.OutputMissing"), false);
            return;
        }
        OpenFolder(path);
    }

    private async void PkgExtract_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (_pkgFiles.Count == 0)
        {
            SetPkgStatus("Pkg.Status.NeedFile");
            return;
        }
        string outRoot = TxtPkgOut.Text.Trim();
        if (string.IsNullOrWhiteSpace(outRoot))
        {
            SetPkgStatus("Pkg.Status.NeedOutput");
            return;
        }
        bool onlyImages = ChkPkgOnlyImages.IsChecked == true;

        if (_pkgFiles.Count == 1)
        {
            string file = _pkgFiles[0];
            if (!File.Exists(file))
            {
                SetPkgStatus("Pkg.Status.NeedFile");
                return;
            }
            bool outputHasEntries;
            try
            {
                outputHasEntries = Directory.Exists(outRoot) && Directory.EnumerateFileSystemEntries(outRoot).Any();
            }
            catch
            {
                outputHasEntries = true;
            }
            if (outputHasEntries)
            {
                string cleanupNote = onlyImages
                    ? T("Pkg.Confirm.OutputNote.ImagesOnly")
                    : T("Pkg.Confirm.OutputNote.Full");
                var confirm = AppMessageDialog.Confirm(
                    this,
                    T("Pkg.Confirm.OutputTitle"),
                    F("Pkg.Confirm.OutputBody", outRoot, cleanupNote),
                    T("Dialog.Continue"),
                    T("Common.Cancel"),
                    AppMessageTone.Warning);
                if (!confirm) return;
            }
        }
        else
        {
            if (_pkgFiles.Any(f => !File.Exists(f)))
            {
                SetPkgStatus("Pkg.Status.NeedFile");
                return;
            }
            var confirm = AppMessageDialog.Confirm(
                this,
                T("Pkg.Multi.ConfirmTitle"),
                F("Pkg.Multi.ConfirmBody", _pkgFiles.Count),
                T("Dialog.Continue"),
                T("Common.Cancel"),
                AppMessageTone.Question);
            if (!confirm) return;
        }

        var jobs = new List<ExtractionJob>();
        if (_pkgFiles.Count == 1)
        {
            string file = _pkgFiles[0];
            jobs.Add(new ExtractionJob
            {
                Title = Path.GetFileName(file),
                InputPath = file,
                OutputDirectory = outRoot,
                Kind = ExtractionJobKind.ManualPkg,
                OnlyImages = onlyImages
            });
        }
        else
        {
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in _pkgFiles)
            {
                string baseName = RepkgRunner.SanitizeFolderName(Path.GetFileNameWithoutExtension(file));
                string folder = baseName + "_extracted";
                int suffix = 2;
                while (!usedNames.Add(folder))
                    folder = $"{baseName}_{suffix++}_extracted";
                jobs.Add(new ExtractionJob
                {
                    Title = Path.GetFileName(file),
                    InputPath = file,
                    OutputDirectory = Path.Combine(outRoot, folder),
                    Kind = ExtractionJobKind.ManualPkg,
                    OnlyImages = onlyImages
                });
            }
        }

        foreach (var job in jobs) _jobs.Add(job);
        UpdateQueueUi();
        SetPkgStatus("Pkg.Status.Queued");
        AppendPkgLog(F("Pkg.Log.QueuedFormat", jobs.Count));
        SwitchPage("queue");
        if (_queueRunning)
        {
            ShowToast(F("Queue.Toast.Added", jobs.Count), false);
            return;
        }
        await StartQueueIfNeededAsync();
    }

    private void SetPkgStatus(string key, params object?[] args)
    {
        _pkgStatusKey = key;
        _pkgStatusArgs = args ?? Array.Empty<object?>();
        UpdatePkgStatusUi();
    }

    private void UpdatePkgStatusUi()
    {
        if (TxtPkgStatus == null) return;
        TxtPkgStatus.Text = _pkgStatusArgs.Length > 0
            ? F(_pkgStatusKey, _pkgStatusArgs)
            : T(_pkgStatusKey);
    }

    private void AppendPkgLog(string line)
    {
        if (TxtPkgLog == null) return;
        if (TxtPkgLog.Text == T("Pkg.Log.Placeholder"))
            TxtPkgLog.Text = "";
        TxtPkgLog.AppendText((TxtPkgLog.Text.Length > 0 ? "\n" : "") + line);
        if (TxtPkgLog.Text.Length > 50000)
            TxtPkgLog.Text = TxtPkgLog.Text[^30000..];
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
            Title = T("Settings.Custom.Title"),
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
        if (_busy || _queueRunning) return;
        _settings.CustomWallpaperPath = TxtCustomPath.Text.Trim();
        _settings.Save();
        await ScanLibraryAsync();
        ShowToast(string.IsNullOrWhiteSpace(_settings.CustomWallpaperPath)
            ? T("Toast.CustomCleared")
            : T("Toast.CustomApplied"), false);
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

    private static string FormatUpdateResult(UpdateCheckResult result) => result.Status switch
    {
        UpdateStatus.UpdateAvailable => F("Update.Status.Available", result.LatestVersion ?? "", AppInfo.Version),
        UpdateStatus.UpToDate => F("Update.Status.UpToDate", AppInfo.Version),
        UpdateStatus.NoRelease => T("Update.Status.NoRelease"),
        _ => T("Settings.Compare.Status.Failed")
    };

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_checkingUpdate) return;
        _checkingUpdate = true;
        BtnCheckUpdate.IsEnabled = false;
        BtnCheckUpdate.Content = T("Settings.Update.Checking");
        TxtUpdateStatus.SetResourceReference(TextBlock.ForegroundProperty, "InkSoft");
        TxtUpdateStatus.Text = T("Settings.Update.CheckingStatus");

        UpdateCheckResult? result = null;
        try
        {
            result = await GitHubUpdateService.CheckAsync();
            _lastUpdateResult = result;
            _lastReleaseUrl = GitHubUpdateService.IsAllowedGitHubUrl(result.ReleaseUrl) ? result.ReleaseUrl : null;
            TxtUpdateStatus.Text = FormatUpdateResult(result);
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
            BtnCheckUpdate.Content = T("Settings.Update.Check");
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
            ShowToast(T("Toast.LinkInvalid"), false);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowToast(F("Toast.BrowserFailed", ex.Message), false);
        }
    }

    // ===================== 忙碌遮罩 / Toast / 工具方法 =====================

    private void SetBusy(bool busy, BusyMode mode = BusyMode.None, string detail = "")
    {
        _busy = busy;
        _busyMode = busy ? mode : BusyMode.None;
        _busyDetail = busy ? detail : "";
        _busyCanceling = false;
        if (BusyOverlay == null) return;
        BusyOverlay.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

        if (busy)
        {
            if (mode == BusyMode.Scan)
            {
                ScanTrack.Visibility = Visibility.Visible;
                ExtractProgress.Visibility = Visibility.Collapsed;
                TxtBusyLog.Visibility = Visibility.Collapsed;
                BtnCancelExtract.Visibility = Visibility.Collapsed;
                ApplyBusyOverlayLocalizedText();
                StartScanAnimation();
            }
            else
            {
                StopScanAnimation();
                ScanTrack.Visibility = Visibility.Collapsed;
                ExtractProgress.Visibility = Visibility.Visible;
                TxtBusyLog.Visibility = Visibility.Visible;
                BtnCancelExtract.Visibility = Visibility.Visible;
                ApplyBusyOverlayLocalizedText();
            }
        }
        else
        {
            StopScanAnimation();
        }
        UpdateActionButtonsEnabled();
        UpdateQueueUi();
    }

    private void ApplyBusyOverlayLocalizedText()
    {
        if (!_busy || TxtBusyTitle == null || TxtBusySub == null) return;
        if (_busyMode == BusyMode.Scan)
        {
            TxtBusyTitle.Text = _busyCanceling ? T("Busy.Canceling") : T("Busy.Scan.Title");
            TxtBusySub.Text = T("Busy.Scan.Sub");
            return;
        }
        TxtBusyTitle.Text = _busyCanceling ? T("Busy.Canceling") : T("Busy.Import.Title");
        TxtBusySub.Text = _busyDetail;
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