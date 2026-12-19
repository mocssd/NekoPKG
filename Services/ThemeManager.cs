// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Windows;
using System.Windows.Media;

namespace NekoPKG.Services;

public enum AppThemeMode
{
    Auto,
    Light,
    Dark
}

/// <summary>浅色 / 深色主题调色板与按时间自动切换逻辑。</summary>
public static class ThemeManager
{
    public static bool IsDark { get; private set; }
    public static event Action<bool>? ThemeChanged;

    public static AppThemeMode ParseMode(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "light" => AppThemeMode.Light,
            "dark" => AppThemeMode.Dark,
            _ => AppThemeMode.Auto
        };
    }

    public static string ToSettingValue(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Light => "Light",
        AppThemeMode.Dark => "Dark",
        _ => "Auto"
    };

    /// <summary>自动模式：08:00–18:00 为白天浅色，18:00–08:00 为夜晚深色。</summary>
    public static bool ShouldBeDark(AppThemeMode mode, DateTime? now = null)
    {
        if (mode == AppThemeMode.Dark) return true;
        if (mode == AppThemeMode.Light) return false;
        var hour = (now ?? DateTime.Now).Hour;
        return hour >= 18 || hour < 8;
    }

    public static void Apply(AppThemeMode mode, DateTime? now = null)
    {
        ApplyPalette(ShouldBeDark(mode, now));
    }

    public static void ApplyPalette(bool dark)
    {
        var resources = Application.Current?.Resources;
        if (resources != null)
        {
            foreach (var pair in Palette(dark))
                resources[pair.Key] = pair.Value;
        }
        IsDark = dark;
        ThemeChanged?.Invoke(dark);
    }

    public static Brush GetBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush b) return b;
        return Brushes.Transparent;
    }

    private static SolidColorBrush B(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    private static LinearGradientBrush G(string a, string b, string? c = null)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(a), 0));
        if (c != null)
        {
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(b), 0.52));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(c), 1));
        }
        else
        {
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(b), 1));
        }
        brush.Freeze();
        return brush;
    }

    private static Dictionary<string, Brush> Palette(bool dark)
    {
        if (!dark)
        {
            return new Dictionary<string, Brush>
            {
                ["Ink"] = B("#23153F"),
                ["InkSoft"] = B("#5B4B7A"),
                ["Muted"] = B("#8B7AA8"),
                ["Line"] = B("#EFE7FC"),
                ["LineStrong"] = B("#D8C8F5"),
                ["Primary"] = B("#7C3AED"),
                ["PrimaryDark"] = B("#6D28D9"),
                ["Pink"] = B("#DB2777"),
                ["SoftPurple"] = B("#F3ECFF"),
                ["SoftPink"] = B("#FCE7F3"),
                ["PrimaryGradient"] = G("#7C3AED", "#DB2777"),
                ["HeroGradient"] = G("#5B21B6", "#7C3AED", "#DB2777"),
                ["MascotCardGradient"] = G("#EFE3FF", "#FFE4F3"),
                ["WindowBackgroundBrush"] = G("#FBF6FF", "#F5EBFF", "#EBF6FF"),
                ["SidebarBackgroundBrush"] = B("#C9FFFFFF"),
                ["SidebarBorderBrush"] = B("#E9DDF8"),
                ["LogoTextBrush"] = B("#3B1E6E"),
                ["CardBackgroundBrush"] = B("#FFFFFF"),
                ["CardHoverBorderBrush"] = B("#B79CFF"),
                ["SelectedBorderBrush"] = B("#7C3AED"),
                ["InputBackgroundBrush"] = B("#FFFFFF"),
                ["ChipBackgroundBrush"] = B("#FFFFFF"),
                ["ChipBorderBrush"] = B("#E9DDF8"),
                ["CheckBoxBackgroundBrush"] = B("#FFFFFF"),
                ["PlaceholderTextBrush"] = B("#A797C2"),
                ["MascotBubbleBackgroundBrush"] = B("#F2FFFFFF"),
                ["MascotBubbleForegroundBrush"] = B("#6D28D9"),
                ["BusyOverlayBrush"] = B("#D9FAF5FF"),
                ["DropZoneStrokeBrush"] = B("#C4B5FD"),
                ["ToastBackgroundBrush"] = B("#2B1B4A"),
                ["ToastForegroundBrush"] = B("#FFFFFF"),
                ["ToolTipBackgroundBrush"] = B("#2B1B4A"),
                ["NavHoverBackgroundBrush"] = B("#F1E8FF"),
                ["GhostHoverBackgroundBrush"] = B("#F1E8FF"),
                ["WindowCloseHoverBackgroundBrush"] = B("#FEE2E2"),
                ["WindowCloseHoverForegroundBrush"] = B("#DC2626"),
                ["ScrollThumbBrush"] = B("#D5C4F5"),
                ["ProgressTrackBrush"] = B("#EDE4FB"),
                ["DialogBackgroundBrush"] = B("#FBF6FF"),
                ["DialogBorderBrush"] = B("#E9DDF8"),
                ["AgreeRowBrush"] = B("#F3ECFF"),
                ["SuccessBgBrush"] = B("#ECFDF5"),
                ["SuccessBorderBrush"] = B("#A7F3D0"),
                ["SuccessTextBrush"] = B("#047857"),
                ["DangerBgBrush"] = B("#FEF2F2"),
                ["DangerBorderBrush"] = B("#FECACA"),
                ["DangerTextBrush"] = B("#B91C1C"),
                ["DiagSuccessBgBrush"] = B("#DCFCE7"),
                ["DiagSuccessTextBrush"] = B("#15803D"),
                ["DiagErrorBgBrush"] = B("#FEE2E2"),
                ["DiagErrorTextBrush"] = B("#B91C1C"),
                ["StatusSuccessBrush"] = B("#22C55E"),
                ["StatusWarningBrush"] = B("#F59E0B"),
                ["StatusErrorBrush"] = B("#DC2626"),
                ["StatusInfoBrush"] = B("#6D28D9"),
                ["InfoTextBrush"] = B("#6D28D9")
            };
        }

        return new Dictionary<string, Brush>
        {
            ["Ink"] = B("#F4EDFF"),
            ["InkSoft"] = B("#D6C7F0"),
            ["Muted"] = B("#A996C9"),
            ["Line"] = B("#3A2B58"),
            ["LineStrong"] = B("#59457F"),
            ["Primary"] = B("#A78BFA"),
            ["PrimaryDark"] = B("#CDB8FF"),
            ["Pink"] = B("#F472B6"),
            ["SoftPurple"] = B("#2D2048"),
            ["SoftPink"] = B("#3A1F36"),
            ["PrimaryGradient"] = G("#8B5CF6", "#EC4899"),
            ["HeroGradient"] = G("#4C1D95", "#7C3AED", "#BE185D"),
            ["MascotCardGradient"] = G("#3B2A63", "#4A2350"),
            ["WindowBackgroundBrush"] = G("#120B22", "#17102B", "#1B1238"),
            ["SidebarBackgroundBrush"] = B("#E61B1230"),
            ["SidebarBorderBrush"] = B("#49356E"),
            ["LogoTextBrush"] = B("#F4EDFF"),
            ["CardBackgroundBrush"] = B("#211638"),
            ["CardHoverBorderBrush"] = B("#8B6FE0"),
            ["SelectedBorderBrush"] = B("#A78BFA"),
            ["InputBackgroundBrush"] = B("#2A1D45"),
            ["ChipBackgroundBrush"] = B("#2A1D45"),
            ["ChipBorderBrush"] = B("#4A376E"),
            ["CheckBoxBackgroundBrush"] = B("#2A1D45"),
            ["PlaceholderTextBrush"] = B("#9C8BBE"),
            ["MascotBubbleBackgroundBrush"] = B("#E62A1D45"),
            ["MascotBubbleForegroundBrush"] = B("#E9DDFF"),
            ["BusyOverlayBrush"] = B("#D9140C26"),
            ["DropZoneStrokeBrush"] = B("#7C5FC9"),
            ["ToastBackgroundBrush"] = B("#0F0A1E"),
            ["ToastForegroundBrush"] = B("#FFFFFF"),
            ["ToolTipBackgroundBrush"] = B("#0F0A1E"),
            ["NavHoverBackgroundBrush"] = B("#2D2048"),
            ["GhostHoverBackgroundBrush"] = B("#342452"),
            ["WindowCloseHoverBackgroundBrush"] = B("#5A1E2A"),
            ["WindowCloseHoverForegroundBrush"] = B("#FCA5A5"),
            ["ScrollThumbBrush"] = B("#5E4B86"),
            ["ProgressTrackBrush"] = B("#342452"),
            ["DialogBackgroundBrush"] = B("#180F2D"),
            ["DialogBorderBrush"] = B("#49356E"),
            ["AgreeRowBrush"] = B("#2D2048"),
            ["SuccessBgBrush"] = B("#123527"),
            ["SuccessBorderBrush"] = B("#1F6B4A"),
            ["SuccessTextBrush"] = B("#6EE7B7"),
            ["DangerBgBrush"] = B("#3B1722"),
            ["DangerBorderBrush"] = B("#7F2A3D"),
            ["DangerTextBrush"] = B("#FCA5A5"),
            ["DiagSuccessBgBrush"] = B("#123527"),
            ["DiagSuccessTextBrush"] = B("#6EE7B7"),
            ["DiagErrorBgBrush"] = B("#3B1722"),
            ["DiagErrorTextBrush"] = B("#FCA5A5"),
            ["StatusSuccessBrush"] = B("#4ADE80"),
            ["StatusWarningBrush"] = B("#FBBF24"),
            ["StatusErrorBrush"] = B("#F87171"),
            ["StatusInfoBrush"] = B("#C4B5FD"),
            ["InfoTextBrush"] = B("#CDB8FF")
        };
    }
}