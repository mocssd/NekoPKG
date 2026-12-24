// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using NekoPKG.Services;

namespace NekoPKG.Models;

public sealed class WallpaperItem : INotifyPropertyChanged
{
    private static readonly Brush SceneBrush = Freeze("#6D28D9");
    private static readonly Brush VideoBrush = Freeze("#DB2777");
    private static readonly Brush WebBrush = Freeze("#2563EB");
    private static readonly Brush AppBrush = Freeze("#B45309");
    private static readonly Brush PresetBrush = Freeze("#0F766E");
    private static readonly Brush OtherBrush = Freeze("#64748B");

    private bool _isSelected;
    private bool _isVideoSelected;

    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Type { get; init; }
    public required string FolderPath { get; init; }
    /// <summary>来源标识：workshop / local（显示文案随界面语言切换）。</summary>
    public string SourceKey { get; init; } = "workshop";
    public string Source => string.Equals(SourceKey, "local", StringComparison.OrdinalIgnoreCase)
        ? LocalizationService.T("Source.Local")
        : LocalizationService.T("Source.Workshop");
    public string? PkgPath { get; init; }
    public string? TargetFile { get; init; }
    public string? PreviewPath { get; init; }
    public string? PreviewOriginalPath { get; init; }
    public ImageSource? Preview { get; init; }
    public long SizeBytes { get; init; }
    public string? Description { get; init; }

    public bool CanExtract => !string.IsNullOrWhiteSpace(PkgPath) && File.Exists(PkgPath);

    public string TypeLabel => LocalizationService.TypeLabel(Type);

    public Brush TypeBrush => Type switch
    {
        "scene" => SceneBrush,
        "video" => VideoBrush,
        "web" => WebBrush,
        "application" => AppBrush,
        "preset" => PresetBrush,
        _ => OtherBrush
    };

    public string SizeText => SizeBytes > 0 ? FormatSize(SizeBytes) : "";
    public string Subtitle => string.IsNullOrEmpty(SizeText)
        ? $"{Source} · {Id}"
        : $"{Source} · {Id} · {SizeText}";

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(TypeLabel));
        OnPropertyChanged(nameof(Source));
        OnPropertyChanged(nameof(Subtitle));
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    /// <summary>视频库卡片选择状态，与壁纸库的多选相互独立。</summary>
    public bool IsVideoSelected
    {
        get => _isVideoSelected;
        set
        {
            if (_isVideoSelected == value) return;
            _isVideoSelected = value;
            OnPropertyChanged();
        }
    }

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "";
        string[] units = ["B", "KB", "MB", "GB"];
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0 ? $"{(long)value} B" : $"{value:0.#} {units[unit]}";
    }

    private static Brush Freeze(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}