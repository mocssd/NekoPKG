// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using NekoPKG.Models;

namespace NekoPKG.Services;

public sealed class ScanResult
{
    public List<string> Logs { get; } = new();
    public List<string> SteamRoots { get; } = new();
    public List<string> Libraries { get; } = new();
    public List<string> WorkshopPaths { get; } = new();
    public string? WallpaperEnginePath { get; set; }
    public string? WallpaperEngineBuild { get; set; }
    public bool ManualOverrideUsed { get; set; }
    public List<WallpaperItem> Wallpapers { get; } = new();

    public int SceneCount => Wallpapers.Count(w => w.Type == "scene");
    public bool SteamFound => SteamRoots.Count > 0;
    public bool WallpaperEngineFound => !string.IsNullOrWhiteSpace(WallpaperEnginePath);
    public bool WorkshopFound => WorkshopPaths.Count > 0;

    public string ShortSteamRoot => SteamRoots.FirstOrDefault() ?? "未找到";
    public string ShortWorkshopPath => WorkshopPaths.FirstOrDefault() ?? "未找到";
}

/// <summary>
/// 现代化环境检测：
/// 1. 从运行中的 Steam 进程、HKCU/HKLM 注册表、常见安装路径与各磁盘候选目录定位 Steam；
/// 2. 解析 libraryfolders.vdf（兼容新旧格式）得到所有 Steam 库；
/// 3. 通过 appmanifest_431960.acf 读取 Wallpaper Engine 安装目录与 build；
/// 4. 从每个库的 steamapps\workshop\content\431960 汇总创意工坊目录；
/// 5. 不依赖已废弃的 "Uninstall\Steam App 431960" 注册表键，仅把它当辅助线索；
/// 6. 额外支持正在运行的 wallpaper64/wallpaper32 进程反推安装位置，以及用户手动指定目录兜底。
/// </summary>
public static class SteamDetector
{
    public const string WallpaperAppId = "431960";

    public static ScanResult Scan(string? customPath)
    {
        var result = new ScanResult();
        var logs = result.Logs;

        logs.Add("开始检测 Wallpaper Engine 环境…");

        // ---- 0. 手动指定优先 ----
        if (!string.IsNullOrWhiteSpace(customPath))
        {
            result.ManualOverrideUsed = true;
            logs.Add($"使用手动指定目录：{customPath}");
            var (ws, we) = ResolveCustomPath(customPath, logs);
            if (ws != null && Directory.Exists(ws) && !result.WorkshopPaths.Contains(ws, StringComparer.OrdinalIgnoreCase))
                result.WorkshopPaths.Add(ws);
            if (we != null && Directory.Exists(we))
            {
                result.WallpaperEnginePath ??= we;
                LogWallpaperEngine(result, we, "手动指定");
            }
            if (ws == null && we == null)
                logs.Add("…手动指定目录无法识别为 Wallpaper Engine / 创意工坊 / Steam 库路径，将继续自动检测");
        }

        // ---- 1. 定位 Steam 根目录 ----
        var roots = new List<string>();
        var rootSources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void AddRoot(string? path, string source)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            var normalized = VdfParser.NormalizePath(path);
            if (string.IsNullOrWhiteSpace(normalized)) return;
            if (!Directory.Exists(normalized)) return;
            if (!Directory.Exists(Path.Combine(normalized, "steamapps")) &&
                !File.Exists(Path.Combine(normalized, "steam.exe")))
                return;
            if (rootSources.ContainsKey(normalized)) return;
            rootSources[normalized] = source;
            roots.Add(normalized);
        }

        // 1a. 运行中的 Steam 进程（最可靠）
        foreach (var proc in SafeGetProcesses("steam"))
        {
            try
            {
                var exe = proc.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(exe))
                    AddRoot(Path.GetDirectoryName(exe), "运行中的 steam 进程");
            }
            catch { /* 权限不足时忽略 */ }
            finally { proc.Dispose(); }
        }

        // 1b. 注册表（HKCU 用户配置 / HKLM 32 位与 64 位视图）
        AddRoot(ReadRegistryString(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"), "HKCU\\Software\\Valve\\Steam");
        AddRootFromExe(ReadRegistryString(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamExe"), "HKCU\\Software\\Valve\\Steam\\SteamExe", AddRoot);
        AddRoot(ReadRegistryString(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"), "HKLM\\...\\WOW6432Node\\Valve\\Steam");
        AddRoot(ReadRegistryString(RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"), "HKLM\\SOFTWARE\\Valve\\Steam");

        // 1c. 环境变量常见目录
        AddRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"), "Program Files (x86) 默认目录");
        AddRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"), "Program Files 默认目录");

        // 1d. 各固定磁盘的常见候选目录
        foreach (var drive in SafeGetFixedDrives())
        {
            AddRoot(Path.Combine(drive, "Steam"), $"{drive} 候选目录");
            AddRoot(Path.Combine(drive, "Program Files", "Steam"), $"{drive} 候选目录");
            AddRoot(Path.Combine(drive, "Program Files (x86)", "Steam"), $"{drive} 候选目录");
            AddRoot(Path.Combine(drive, "Games", "Steam"), $"{drive} 候选目录");
        }

        result.SteamRoots.AddRange(roots);
        if (roots.Count > 0)
        {
            logs.Add($"已定位 Steam 根目录（{roots.Count} 个）：");
            foreach (var r in roots)
                logs.Add($"  · {r}（来源：{rootSources[r]}）");
        }
        else
        {
            logs.Add("未通过进程 / 注册表 / 常见路径找到 Steam 根目录");
        }

        // ---- 2. 汇总 Steam 库 ----
        var libraries = new List<string>();
        void AddLibrary(string? path, string source)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            var normalized = VdfParser.NormalizePath(path);
            if (string.IsNullOrWhiteSpace(normalized) || !Directory.Exists(normalized)) return;
            if (libraries.Contains(normalized, StringComparer.OrdinalIgnoreCase)) return;
            libraries.Add(normalized);
            logs.Add($"  + 发现 Steam 库：{normalized}（{source}）");
        }

        foreach (var root in roots)
        {
            AddLibrary(root, "Steam 根目录");
            var vdf1 = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            var vdf2 = Path.Combine(root, "config", "libraryfolders.vdf");
            foreach (var vdf in new[] { vdf1, vdf2 })
            {
                if (!File.Exists(vdf)) continue;
                logs.Add($"解析库配置：{vdf}");
                foreach (var lib in VdfParser.ParseLibraryFolders(vdf))
                    AddLibrary(lib, Path.GetFileName(vdf));
            }
        }

        // 2b. 其它磁盘上的 SteamLibrary / Steam 目录兜底（libraryfolders.vdf 可能丢失）
        foreach (var drive in SafeGetFixedDrives())
        {
            foreach (var candidate in new[]
                     {
                         Path.Combine(drive, "SteamLibrary"),
                         Path.Combine(drive, "Steam"),
                         Path.Combine(drive, "Games", "SteamLibrary")
                     })
            {
                if (!Directory.Exists(Path.Combine(candidate, "steamapps"))) continue;
                var vdf = Path.Combine(candidate, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    foreach (var lib in VdfParser.ParseLibraryFolders(vdf))
                        AddLibrary(lib, "磁盘兜底 vdf");
                }
                AddLibrary(candidate, "磁盘兜底目录");
            }
        }

        result.Libraries.AddRange(libraries);
        if (libraries.Count > 0)
        {
            logs.Add($"Steam 库合计：{libraries.Count} 个");
        }
        else
        {
            logs.Add("未发现任何 Steam 库（steamapps 目录）");
        }

        // ---- 3. 定位 Wallpaper Engine（通过 appmanifest_431960.acf，不依赖旧卸载键）----
        foreach (var lib in libraries)
        {
            var manifest = Path.Combine(lib, "steamapps", $"appmanifest_{WallpaperAppId}.acf");
            if (!File.Exists(manifest)) continue;
            try
            {
                var root = VdfParser.ParseFile(manifest);
                var appState = root.RootSection("AppState") ?? root;
                var installDir = appState.GetString("installdir") ?? "wallpaper_engine";
                var build = appState.GetString("buildid");
                var wePath = Path.Combine(lib, "steamapps", "common", installDir);
                logs.Add($"读取应用清单：{manifest}");
                if (Directory.Exists(wePath))
                {
                    if (result.WallpaperEnginePath == null)
                    {
                        result.WallpaperEnginePath = wePath;
                        result.WallpaperEngineBuild = build;
                        LogWallpaperEngine(result, wePath, $"appmanifest_{WallpaperAppId}.acf" + (build != null ? $"，build {build}" : ""));
                    }
                }
                else
                {
                    logs.Add($"  ! 清单指向的目录不存在：{wePath}");
                }
            }
            catch (Exception ex)
            {
                logs.Add($"  ! 解析 {manifest} 失败：{ex.Message}");
            }
        }

        // 3b. 运行中的 wallpaper64 / wallpaper32 进程反推
        if (result.WallpaperEnginePath == null)
        {
            foreach (var name in new[] { "wallpaper64", "wallpaper32", "wallpaper_engine" })
            {
                foreach (var proc in SafeGetProcesses(name))
                {
                    try
                    {
                        var exe = proc.MainModule?.FileName;
                        if (!string.IsNullOrWhiteSpace(exe))
                        {
                            var dir = Path.GetDirectoryName(exe);
                            if (dir != null && Directory.Exists(dir))
                            {
                                result.WallpaperEnginePath = dir;
                                LogWallpaperEngine(result, dir, $"运行中的 {name} 进程");
                                break;
                            }
                        }
                    }
                    catch { }
                    finally { proc.Dispose(); }
                    if (result.WallpaperEnginePath != null) break;
                }
                if (result.WallpaperEnginePath != null) break;
            }
        }

        // 3c. 旧卸载注册表键仅作兜底线索
        if (result.WallpaperEnginePath == null)
        {
            string[] uninstallSubKeys =
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 431960",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 431960"
            };
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                {
                    foreach (var sub in uninstallSubKeys)
                    {
                        var loc = ReadRegistryString(hive, sub, "InstallLocation", view);
                        if (!string.IsNullOrWhiteSpace(loc) && Directory.Exists(loc))
                        {
                            result.WallpaperEnginePath = VdfParser.NormalizePath(loc);
                            LogWallpaperEngine(result, result.WallpaperEnginePath, "卸载注册表线索（兜底）");
                            break;
                        }
                    }
                    if (result.WallpaperEnginePath != null) break;
                }
                if (result.WallpaperEnginePath != null) break;
            }
        }

        if (result.WallpaperEnginePath == null)
        {
            // 辅助线索：Valve 的 Apps\431960 键（新版 Steam 常见），仅记录不参与判定
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\WOW6432Node\Valve\Steam\Apps\" + WallpaperAppId);
                if (key != null)
                    logs.Add("提示：检测到 HKLM\\SOFTWARE\\WOW6432Node\\Valve\\Steam\\Apps\\431960（仅作辅助线索）");
            }
            catch { }
            logs.Add("未找到 Wallpaper Engine 安装目录（appmanifest / 进程 / 手动目录均未命中）");
        }
        else if (result.WallpaperEnginePath != null)
        {
            // 补充探测 build（如果来自进程/手动目录）
            if (result.WallpaperEngineBuild == null)
            {
                try
                {
                    var versionJson = Path.Combine(result.WallpaperEnginePath, "version.json");
                    if (File.Exists(versionJson))
                    {
                        var v = File.ReadAllText(versionJson);
                        if (v.Length > 160) v = v[..160];
                        logs.Add($"Wallpaper Engine version.json：{v.Replace("\r", " ").Replace("\n", " ")}");
                    }
                }
                catch { }
            }
        }

        // ---- 4. 创意工坊目录 ----
        foreach (var lib in libraries)
        {
            var ws = Path.Combine(lib, "steamapps", "workshop", "content", WallpaperAppId);
            if (Directory.Exists(ws) && !result.WorkshopPaths.Contains(ws, StringComparer.OrdinalIgnoreCase))
            {
                result.WorkshopPaths.Add(ws);
                logs.Add($"发现创意工坊目录：{ws}");
            }
        }

        if (result.WallpaperEnginePath != null)
        {
            var derived = DeriveWorkshopFromWe(result.WallpaperEnginePath);
            if (derived != null && Directory.Exists(derived) &&
                !result.WorkshopPaths.Contains(derived, StringComparer.OrdinalIgnoreCase))
            {
                result.WorkshopPaths.Add(derived);
                logs.Add($"从 Wallpaper Engine 目录推导创意工坊目录：{derived}");
            }
        }

        if (result.WorkshopPaths.Count == 0)
        {
            logs.Add("未发现任何创意工坊目录（steamapps\\workshop\\content\\431960）");
        }

        // ---- 5. 扫描壁纸 ----
        if (result.WorkshopPaths.Count > 0 || result.WallpaperEnginePath != null)
        {
            result.Wallpapers.AddRange(WorkshopScanner.Scan(result.WorkshopPaths, result.WallpaperEnginePath, logs));
        }

        logs.Add("环境检测结束。");
        return result;
    }

    private static void LogWallpaperEngine(ScanResult result, string path, string source)
    {
        result.Logs.Add($"已定位 Wallpaper Engine：{path}（来源：{source}）");
    }

    private static void AddRootFromExe(string? exePath, string source, Action<string?, string> addRoot)
    {
        if (string.IsNullOrWhiteSpace(exePath)) return;
        try
        {
            addRoot(Path.GetDirectoryName(exePath), source);
        }
        catch { }
    }

    private static IEnumerable<Process> SafeGetProcesses(string name)
    {
        try
        {
            return Process.GetProcessesByName(name);
        }
        catch
        {
            return Array.Empty<Process>();
        }
    }

    private static IEnumerable<string> SafeGetFixedDrives()
    {
        var result = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (d.DriveType == DriveType.Fixed && d.IsReady)
                    result.Add(d.RootDirectory.FullName.TrimEnd('\\') + "\\");
            }
        }
        catch { }
        return result;
    }

    private static string? ReadRegistryString(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKey);
            return key?.GetValue(valueName) as string;
        }
        catch
        {
            return null;
        }
    }

    private static string? DeriveWorkshopFromWe(string wePath)
    {
        try
        {
            // <lib>\steamapps\common\wallpaper_engine -> <lib>\steamapps\workshop\content\431960
            return Path.GetFullPath(Path.Combine(wePath, "..", "..", "workshop", "content", WallpaperAppId));
        }
        catch
        {
            return null;
        }
    }

    private static string? FindWeFromWorkshop(string ws431960)
    {
        try
        {
            // <lib>\steamapps\workshop\content\431960 -> <lib>\steamapps\common\wallpaper_engine
            var candidate = Path.GetFullPath(Path.Combine(ws431960, "..", "..", "..", "common", "wallpaper_engine"));
            return Directory.Exists(candidate) ? candidate : null;
        }
        catch
        {
            return null;
        }
    }

    private static (string? workshop, string? wePath) ResolveCustomPath(string raw, List<string> logs)
    {
        var p = VdfParser.NormalizePath(raw);
        if (string.IsNullOrWhiteSpace(p) || !Directory.Exists(p))
        {
            logs.Add("…手动指定目录不存在");
            return (null, null);
        }

        string leaf = Path.GetFileName(p.TrimEnd('\\'));

        // 直接选了 431960 创意工坊目录
        if (leaf.Equals(WallpaperAppId, StringComparison.OrdinalIgnoreCase))
        {
            var we = FindWeFromWorkshop(p);
            logs.Add($"…识别为创意工坊目录 431960：{p}");
            return (p, we);
        }

        // 选了 Wallpaper Engine 安装目录
        if (leaf.Equals("wallpaper_engine", StringComparison.OrdinalIgnoreCase) ||
            File.Exists(Path.Combine(p, "wallpaper64.exe")) ||
            File.Exists(Path.Combine(p, "wallpaper32.exe")))
        {
            var ws = DeriveWorkshopFromWe(p);
            logs.Add($"…识别为 Wallpaper Engine 安装目录：{p}");
            return (ws, p);
        }

        // 选了 steamapps\common\wallpaper_engine 的上级 steamapps 或 common
        var commonWe = Path.Combine(p, "common", "wallpaper_engine");
        if (Directory.Exists(commonWe))
            return (DeriveWorkshopFromWe(commonWe), commonWe);

        // 选了 Steam 库或 Steam 根目录
        var wsCandidate = Path.Combine(p, "steamapps", "workshop", "content", WallpaperAppId);
        if (Directory.Exists(wsCandidate))
            return (wsCandidate, Path.Combine(p, "steamapps", "common", "wallpaper_engine"));

        var weCommonCandidate = Path.Combine(p, "steamapps", "common", "wallpaper_engine");
        if (Directory.Exists(weCommonCandidate))
            return (DeriveWorkshopFromWe(weCommonCandidate), weCommonCandidate);

        // 选了 workshop\content 或 workshop
        var direct431960 = Path.Combine(p, WallpaperAppId);
        if (Directory.Exists(direct431960) && leaf.Equals("content", StringComparison.OrdinalIgnoreCase))
            return (direct431960, null);

        // 选了 myprojects（本地工程目录）
        if (leaf.Equals("myprojects", StringComparison.OrdinalIgnoreCase))
            return (null, null);

        logs.Add("…目录存在但未匹配到 Wallpaper Engine 结构");
        return (null, null);
    }
}