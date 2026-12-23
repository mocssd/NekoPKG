// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;

namespace NekoPKG.Services;

/// <summary>
/// 界面本地化服务：从嵌入的 JSON 资源载入中英文文案，生成 WPF ResourceDictionary 供 DynamicResource 使用，
/// 同时保留不可变快照供后台线程安全读取。新增语言只需增加 Localization/xx-YY.json 并注册到 csproj。
/// </summary>
public static class LocalizationService
{
    public const string Chinese = "zh-CN";
    public const string English = "en-US";

    private static readonly object Gate = new();
    private static IReadOnlyDictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.Ordinal);
    private static IReadOnlyDictionary<string, string> _fallbackStrings = new Dictionary<string, string>(StringComparer.Ordinal);
    private static ResourceDictionary? _appliedDictionary;
    private static string _currentLanguage = Chinese;

    public static string CurrentLanguage => Volatile.Read(ref _currentLanguage);
    public static bool IsEnglish => string.Equals(CurrentLanguage, English, StringComparison.OrdinalIgnoreCase);

    public static event Action? LanguageChanged;

    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return Chinese;
        var value = language.Trim().Replace('_', '-');
        if (value.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return English;
        return Chinese;
    }

    /// <summary>切换界面语言并刷新所有 DynamicResource 绑定；须在 UI 线程调用。</summary>
    public static void Apply(string? language)
    {
        string normalized = Normalize(language);
        Dictionary<string, string> loaded = LoadEmbedded(normalized);
        IReadOnlyDictionary<string, string> fallback = LoadEmbedded(Chinese);

        lock (Gate)
        {
            Volatile.Write(ref _fallbackStrings, fallback);
            Volatile.Write(ref _strings, loaded);
            Volatile.Write(ref _currentLanguage, normalized);

            var app = Application.Current;
            if (app != null)
            {
                var dict = new ResourceDictionary();
                foreach (var pair in loaded)
                    dict[pair.Key] = pair.Value;

                var merged = app.Resources.MergedDictionaries;
                if (_appliedDictionary != null)
                {
                    int index = merged.IndexOf(_appliedDictionary);
                    if (index >= 0) merged[index] = dict;
                    else merged.Add(dict);
                }
                else
                {
                    // 如果 XAML 启动时已放入了默认字典，则直接替换它
                    var existing = merged.FirstOrDefault(d => d.Contains("App.WindowTitle"));
                    if (existing != null)
                    {
                        int index = merged.IndexOf(existing);
                        merged[index] = dict;
                    }
                    else
                    {
                        merged.Add(dict);
                    }
                }
                _appliedDictionary = dict;
            }
        }

        LanguageChanged?.Invoke();
    }

    public static void EnsureInitialized()
    {
        if (Volatile.Read(ref _strings).Count > 0) return;
        Apply(Chinese);
    }

    /// <summary>获取当前语言文案；线程安全，可在后台扫描任务中调用。</summary>
    public static string T(string key)
    {
        var current = Volatile.Read(ref _strings);
        if (current.TryGetValue(key, out var value)) return value;
        var fallback = Volatile.Read(ref _fallbackStrings);
        if (fallback.TryGetValue(key, out value)) return value;
        return key;
    }

    public static string F(string key, params object?[] args)
    {
        string format = T(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    public static string TypeLabel(string type) => type switch
    {
        "scene" => T("Type.Scene"),
        "video" => T("Type.Video"),
        "web" => T("Type.Web"),
        "application" => T("Type.Application"),
        "preset" => T("Type.Preset"),
        _ => T("Type.Other")
    };

    public static string ThemeModeLabel(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Light => T("Theme.Light"),
        AppThemeMode.Dark => T("Theme.Dark"),
        _ => T("Theme.Auto")
    };

    private static Dictionary<string, string> LoadEmbedded(string language)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            string? resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith($".Localization.{language}.json", StringComparison.OrdinalIgnoreCase));
            if (resourceName == null) return new Dictionary<string, string>(StringComparer.Ordinal);
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null) return new Dictionary<string, string>(StringComparer.Ordinal);
            var result = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            return result != null
                ? new Dictionary<string, string>(result, StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}