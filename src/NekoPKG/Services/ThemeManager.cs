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

    private static RadialGradientBrush R(string inner, string outer)
    {
        var brush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(inner), 0));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(outer), 1));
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
                ["WindowGlowPinkBrush"] = R("#66EC4899", "#00EC4899"),
                ["WindowGlowPurpleBrush"] = R("#557C3AED", "#007C3AED"),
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
            ["Ink"] = B("#F3F5FA"),
            ["InkSoft"] = B("#D2D8E6"),
            ["Muted"] = B("#98A2B8"),
            ["Line"] = B("#2E3342"),
            ["LineStrong"] = B("#424A5E"),
            ["Primary"] = B("#A78BFA"),
            ["PrimaryDark"] = B("#D0C2FF"),
            ["Pink"] = B("#F472B6"),
            ["SoftPurple"] = B("#282D3D"),
            ["SoftPink"] = B("#3A2335"),
            ["PrimaryGradient"] = G("#8B5CF6", "#EC4899"),
            ["HeroGradient"] = G("#35275C", "#584096", "#8A3563"),
            ["MascotCardGradient"] = G("#2B2F40", "#382B3F"),
            ["WindowBackgroundBrush"] = G("#14161D", "#191C25", "#1D2029"),
            ["WindowGlowPinkBrush"] = R("#20EC4899", "#00EC4899"),
            ["WindowGlowPurpleBrush"] = R("#247C3AED", "#007C3AED"),
            ["SidebarBackgroundBrush"] = B("#E61A1D26"),
            ["SidebarBorderBrush"] = B("#2E3342"),
            ["LogoTextBrush"] = B("#F3F5FA"),
            ["CardBackgroundBrush"] = B("#222632"),
            ["CardHoverBorderBrush"] = B("#8B7FD4"),
            ["SelectedBorderBrush"] = B("#A78BFA"),
            ["InputBackgroundBrush"] = B("#292E3B"),
            ["ChipBackgroundBrush"] = B("#292E3B"),
            ["ChipBorderBrush"] = B("#3F4658"),
            ["CheckBoxBackgroundBrush"] = B("#292E3B"),
            ["PlaceholderTextBrush"] = B("#8C95A8"),
            ["MascotBubbleBackgroundBrush"] = B("#E62A2F3D"),
            ["MascotBubbleForegroundBrush"] = B("#F3EEFF"),
            ["BusyOverlayBrush"] = B("#D914161D"),
            ["DropZoneStrokeBrush"] = B("#8A78D6"),
            ["ToastBackgroundBrush"] = B("#12141B"),
            ["ToastForegroundBrush"] = B("#FFFFFF"),
            ["ToolTipBackgroundBrush"] = B("#12141B"),
            ["NavHoverBackgroundBrush"] = B("#2B3040"),
            ["GhostHoverBackgroundBrush"] = B("#303647"),
            ["WindowCloseHoverBackgroundBrush"] = B("#4A2530"),
            ["WindowCloseHoverForegroundBrush"] = B("#FCA5A5"),
            ["ScrollThumbBrush"] = B("#4D556A"),
            ["ProgressTrackBrush"] = B("#2D3342"),
            ["DialogBackgroundBrush"] = B("#181B24"),
            ["DialogBorderBrush"] = B("#353B4D"),
            ["AgreeRowBrush"] = B("#282D3B"),
            ["SuccessBgBrush"] = B("#12332A"),
            ["SuccessBorderBrush"] = B("#1E6A4C"),
            ["SuccessTextBrush"] = B("#6EE7B7"),
            ["DangerBgBrush"] = B("#3A1B25"),
            ["DangerBorderBrush"] = B("#7F2A3D"),
            ["DangerTextBrush"] = B("#FCA5A5"),
            ["DiagSuccessBgBrush"] = B("#12332A"),
            ["DiagSuccessTextBrush"] = B("#6EE7B7"),
            ["DiagErrorBgBrush"] = B("#3A1B25"),
            ["DiagErrorTextBrush"] = B("#FCA5A5"),
            ["StatusSuccessBrush"] = B("#4ADE80"),
            ["StatusWarningBrush"] = B("#FBBF24"),
            ["StatusErrorBrush"] = B("#F87171"),
            ["StatusInfoBrush"] = B("#C4B5FD"),
            ["InfoTextBrush"] = B("#D0C2FF")
        };
    }
}