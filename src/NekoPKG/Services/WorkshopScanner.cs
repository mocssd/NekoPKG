// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NekoPKG.Services;

/// <summary>
/// 扫描 Wallpaper Engine 创意工坊（以及本地 myprojects）目录，读取 project.json 生成壁纸列表。
/// </summary>
public static class WorkshopScanner
{
    private static readonly Lazy<ImageSource?> FallbackPreview = new(() =>
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri("pack://application:,,,/Assets/app_icon.png", UriKind.Absolute);
            bmp.DecodePixelWidth = 256;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    });

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    public static List<Models.WallpaperItem> Scan(
        IEnumerable<string> workshopPaths,
        string? wallpaperEnginePath,
        List<string> logs)
    {
        var items = new List<Models.WallpaperItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in workshopPaths)
        {
            logs.Add(LocalizationService.F("Scan.WorkshopScan", root));
            ScanRoot(root, "workshop", "ws", items, seen, logs);
        }

        if (!string.IsNullOrWhiteSpace(wallpaperEnginePath))
        {
            var myProjects = Path.Combine(wallpaperEnginePath, "projects", "myprojects");
            if (Directory.Exists(myProjects))
            {
                logs.Add(LocalizationService.F("Scan.LocalProjects", myProjects));
                ScanRoot(myProjects, "local", "local", items, seen, logs);
            }
        }

        // 场景优先，其余按类型、标题排序
        var ordered = items
            .OrderBy(i => TypeRank(i.Type))
            .ThenBy(i => i.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        logs.Add(LocalizationService.F("Scan.ReadComplete", ordered.Count, ordered.Count(i => i.Type == "scene")));
        return ordered;
    }

    private static int TypeRank(string type) => type switch
    {
        "scene" => 0,
        "video" => 1,
        "web" => 2,
        "application" => 3,
        "preset" => 4,
        _ => 5
    };

    private static void ScanRoot(
        string root,
        string sourceKey,
        string keyPrefix,
        List<Models.WallpaperItem> items,
        HashSet<string> seen,
        List<string> logs)
    {
        if (!Directory.Exists(root)) return;
        IEnumerable<string> dirs;
        try
        {
            dirs = Directory.EnumerateDirectories(root).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            logs.Add(LocalizationService.F("Scan.DirReadFail", root, ex.Message));
            return;
        }

        foreach (var dir in dirs)
        {
            string id = Path.GetFileName(dir);
            if (string.IsNullOrWhiteSpace(id)) continue;
            if (!seen.Add(keyPrefix + ":" + id)) continue;

            try
            {
                var item = BuildItem(dir, id, sourceKey);
                if (item != null) items.Add(item);
            }
            catch (Exception ex)
            {
                logs.Add(LocalizationService.F("Scan.SkipItem", id, ex.Message));
            }
        }
    }

    private static Models.WallpaperItem? BuildItem(string dir, string id, string sourceKey)
    {
        string projectPath = Path.Combine(dir, "project.json");
        JsonDocument? doc = null;
        JsonElement root = default;

        if (File.Exists(projectPath))
        {
            try
            {
                var text = File.ReadAllText(projectPath);
                doc = JsonDocument.Parse(text, JsonOptions);
                root = doc.RootElement;
            }
            catch
            {
                doc?.Dispose();
                doc = null;
            }
        }

        try
        {
            string? title = doc != null ? GetString(root, "title") : null;
            string? typeRaw = doc != null ? GetString(root, "type") : null;
            string? fileProp = doc != null ? GetString(root, "file") : null;
            string? previewProp = doc != null ? GetString(root, "preview") : null;
            string? description = doc != null ? GetString(root, "description") : null;

            string? pkgPath = FindPkg(dir, fileProp);
            string type = (typeRaw ?? "").Trim().ToLowerInvariant();
            string? videoPath = null;

            if (type == "video")
            {
                videoPath = FindVideoFile(dir, fileProp);
            }
            else if (string.IsNullOrEmpty(type))
            {
                if (pkgPath != null)
                {
                    type = "scene";
                }
                else
                {
                    videoPath = FindVideoFile(dir, fileProp);
                    type = videoPath != null ? "video" : "unknown";
                }
            }

            // 场景没有 pkg、视频暂时没有目标文件时保留展示；三者都没有的目录不展示
            if (doc == null && pkgPath == null && videoPath == null)
                return null;

            string? previewPath = ResolvePreview(dir, previewProp);
            string? targetFile = pkgPath ?? videoPath;
            if (targetFile == null && !string.IsNullOrWhiteSpace(fileProp) &&
                TryResolveInsideDirectory(dir, fileProp, out var candidate) &&
                File.Exists(candidate))
            {
                targetFile = candidate;
            }

            long size = 0;
            if (targetFile != null)
            {
                try { size = new FileInfo(targetFile).Length; } catch { }
            }

            ImageSource? preview = LoadPreview(previewPath);
            if (preview == null) preview = FallbackPreview.Value;

            if (description != null && description.Length > 300)
                description = description[..300];

            return new Models.WallpaperItem
            {
                Id = id,
                Title = string.IsNullOrWhiteSpace(title) ? id : title.Trim(),
                Type = type,
                FolderPath = dir,
                SourceKey = sourceKey,
                PkgPath = pkgPath,
                TargetFile = targetFile,
                PreviewPath = preview == FallbackPreview.Value ? null : previewPath,
                PreviewOriginalPath = ResolvePreview(dir, previewProp),
                Preview = preview,
                SizeBytes = size,
                Description = description
            };
        }
        finally
        {
            doc?.Dispose();
        }
    }

    private static string? FindPkg(string dir, string? fileProp)
    {
        // 1) project.json 的 file 字段指向 .pkg（仅允许条目目录内的安全相对路径）
        if (!string.IsNullOrWhiteSpace(fileProp) && fileProp.EndsWith(".pkg", StringComparison.OrdinalIgnoreCase))
        {
            if (TryResolveInsideDirectory(dir, fileProp, out var p) && File.Exists(p))
                return p;
        }

        // 2) scene.pkg
        var scenePkg = Path.Combine(dir, "scene.pkg");
        if (File.Exists(scenePkg)) return scenePkg;

        // 3) 任意顶层 .pkg（排除 .mpkg？RePKG 支持 mpkg 同样处理）
        try
        {
            return Directory.EnumerateFiles(dir, "*.pkg", SearchOption.TopDirectoryOnly).FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static readonly string[] VideoExtensions =
        [".mp4", ".webm", ".mkv", ".avi", ".mov", ".m4v", ".wmv", ".flv", ".ts", ".m2ts", ".mpg", ".mpeg", ".rmvb", ".vob"];

    private static string? FindVideoFile(string dir, string? fileProp)
    {
        // 1) project.json 的 file 字段指向视频（仅允许条目目录内的安全相对路径）
        if (!string.IsNullOrWhiteSpace(fileProp) &&
            VideoExtensions.Contains(Path.GetExtension(fileProp), StringComparer.OrdinalIgnoreCase) &&
            TryResolveInsideDirectory(dir, fileProp, out var expected) &&
            File.Exists(expected))
            return expected;

        // 2) 顶层视频文件兜底，优先非 preview 开头的文件
        try
        {
            return Directory.EnumerateFiles(dir, "*", SearchOption.TopDirectoryOnly)
                .Where(f => VideoExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .OrderBy(f => Path.GetFileName(f).StartsWith("preview", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static string? ResolvePreview(string dir, string? previewProp)
    {
        if (!string.IsNullOrWhiteSpace(previewProp))
        {
            if (TryResolveInsideDirectory(dir, previewProp, out var candidate) && File.Exists(candidate))
                return candidate;
        }

        string[] preferred = ["preview.png", "preview.jpg", "preview.jpeg", "preview.gif", "preview.webp", "preview.bmp"];
        foreach (var name in preferred)
        {
            var p = Path.Combine(dir, name);
            if (File.Exists(p)) return p;
        }

        try
        {
            return Directory.EnumerateFiles(dir, "preview.*", SearchOption.TopDirectoryOnly).FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    public static ImageSource? LoadPreview(string? path, int decodeWidth = 560)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bmp.DecodePixelWidth = decodeWidth;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static bool TryResolveInsideDirectory(string dir, string? relativePath, out string fullPath)
    {
        fullPath = "";
        if (string.IsNullOrWhiteSpace(relativePath)) return false;

        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (normalized.Length == 0 || normalized.Contains(':') || Path.IsPathRooted(normalized))
            return false;

        try
        {
            var root = Path.GetFullPath(dir);
            var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(Path.Combine(root, normalized));
            if (!candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            fullPath = candidate;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? GetString(JsonElement obj, string name)
    {
        if (obj.ValueKind != JsonValueKind.Object) return null;
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return prop.Value.ValueKind switch
                {
                    JsonValueKind.String => prop.Value.GetString(),
                    JsonValueKind.Number => prop.Value.ToString(),
                    _ => null
                };
            }
        }
        return null;
    }
}