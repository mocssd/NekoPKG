// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Diagnostics;
using System.IO;
using System.Text;

namespace NekoPKG.Services;

public sealed class RepkgResult
{
    public bool Success { get; init; }
    public bool Canceled { get; init; }
    public int ExitCode { get; init; }
    public int ImageCount { get; init; }
    public int RemovedCount { get; init; }
    public string OutputDirectory { get; init; } = "";
    public string Message { get; init; } = "";
    public List<string> Errors { get; init; } = new();
}

/// <summary>
/// 调用同目录的第三方核心引擎 RePKG.exe（保持原样，不修改）完成 .pkg/.mpkg 解包。
/// 所有参数组装、日志捕获、中间文件清理均为本项目独立实现。
/// </summary>
public static class RepkgRunner
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".tga", ".tif", ".tiff"
    };

    private static readonly HashSet<string> LeftoverExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".tex", ".tex-json", ".json", ".frag", ".vert", ".glsl", ".shader", ".geom", ".comp"
    };

    public static string? FindRepkgExe()
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new List<string>
        {
            Path.Combine(baseDir, "RePKG.exe"),
            Path.Combine(baseDir, "repkg.exe")
        };

        foreach (var c in candidates)
        {
            if (File.Exists(c)) return c;
        }
        return null;
    }

    public static async Task<string> GetVersionAsync(string exePath)
    {
        Process? proc = null;
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            psi.ArgumentList.Add("--version");
            proc = Process.Start(psi);
            if (proc == null) return "";
            var outputTask = proc.StandardOutput.ReadToEndAsync();
            var errorTask = proc.StandardError.ReadToEndAsync();
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                await proc.WaitForExitAsync(timeoutCts.Token);
            }
            catch (OperationCanceledException)
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
                try { await Task.WhenAll(outputTask, errorTask).WaitAsync(TimeSpan.FromSeconds(1)); } catch { }
                return "";
            }
            string output = await outputTask;
            string err = await errorTask;
            var text = string.IsNullOrWhiteSpace(output) ? err : output;
            return text.Trim().Split('\n').FirstOrDefault()?.Trim() ?? "";
        }
        catch
        {
            return "";
        }
        finally
        {
            if (proc != null)
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
                proc.Dispose();
            }
        }
    }

    public static async Task<RepkgResult> ExtractAsync(
        string repkgExe,
        string pkgPath,
        string outputDirectory,
        bool onlyImages,
        Action<string>? onLog = null,
        CancellationToken ct = default,
        Action<double>? onProgress = null)
    {
        double lastReported = -1;
        void Report(double value)
        {
            value = Math.Clamp(value, 0, 100);
            if (value <= lastReported + 0.5 && value < 100) return;
            lastReported = value;
            try { onProgress?.Invoke(value); } catch { }
        }

        if (!File.Exists(repkgExe))
        {
            return new RepkgResult
            {
                Success = false,
                OutputDirectory = outputDirectory,
                Message = LocalizationService.T("Repkg.EngineMissing")
            };
        }
        if (!File.Exists(pkgPath))
        {
            return new RepkgResult
            {
                Success = false,
                OutputDirectory = outputDirectory,
                Message = LocalizationService.F("Repkg.PkgMissing", pkgPath)
            };
        }
        Report(3);
        if (!await ThirdPartyGuard.VerifyHashAsync(repkgExe))
        {
            return new RepkgResult
            {
                Success = false,
                OutputDirectory = outputDirectory,
                Message = LocalizationService.T("Repkg.HashRejected")
            };
        }

        string inputPath = pkgPath;
        string? tempFile = null;
        try
        {
            // .mpkg 先复制为临时 .pkg 再交给 RePKG（不修改用户原文件）
            if (Path.GetExtension(pkgPath).Equals(".mpkg", StringComparison.OrdinalIgnoreCase))
            {
                Report(4);
                var tempDir = Path.Combine(Path.GetTempPath(), "NekoPKG");
                Directory.CreateDirectory(tempDir);
                tempFile = Path.Combine(tempDir, Guid.NewGuid().ToString("N") + ".pkg");
                File.Copy(pkgPath, tempFile, overwrite: true);
                inputPath = tempFile;
                onLog?.Invoke(LocalizationService.T("Repkg.MpkgTemp"));
            }

            Directory.CreateDirectory(outputDirectory);
            var existingFiles = SnapshotExistingFiles(outputDirectory);
            if (onlyImages && existingFiles == null)
                onLog?.Invoke(LocalizationService.T("Repkg.SnapshotFail"));
            onLog?.Invoke(LocalizationService.F("Repkg.Start", Path.GetFileName(pkgPath)));
            Report(6);

            var psi = new ProcessStartInfo
            {
                FileName = repkgExe,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = Path.GetDirectoryName(repkgExe) ?? AppContext.BaseDirectory
            };
            psi.ArgumentList.Add("extract");
            psi.ArgumentList.Add(inputPath);
            psi.ArgumentList.Add("-o");
            psi.ArgumentList.Add(outputDirectory);
            psi.ArgumentList.Add("-t");
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add("--overwrite");

            var errors = new List<string>();
            var errorGate = new object();
            int readingLines = 0;

            using var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += (_, e) =>
            {
                if (string.IsNullOrEmpty(e.Data)) return;
                if (e.Data.StartsWith("* Reading:", StringComparison.OrdinalIgnoreCase))
                {
                    int count = Interlocked.Increment(ref readingLines);
                    Report(Math.Min(82, 8 + count * 1.4));
                }
                onLog?.Invoke(e.Data);
            };
            proc.ErrorDataReceived += (_, e) =>
            {
                if (string.IsNullOrWhiteSpace(e.Data)) return;
                lock (errorGate)
                {
                    if (errors.Count < 40) errors.Add(e.Data.Trim());
                }
                onLog?.Invoke("[stderr] " + e.Data);
            };

            if (!proc.Start())
            {
                return new RepkgResult
                {
                    Success = false,
                    OutputDirectory = outputDirectory,
                    Message = LocalizationService.T("Repkg.StartProcessFail")
                };
            }
            Report(8);
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            using var reg = ct.Register(() =>
            {
                try
                {
                    if (!proc.HasExited) proc.Kill(entireProcessTree: true);
                }
                catch { }
            });

            try
            {
                await proc.WaitForExitAsync(ct);
                // 等待异步输出流全部刷新
                proc.WaitForExit();
            }
            catch (OperationCanceledException)
            {
                return new RepkgResult
                {
                    Success = false,
                    Canceled = true,
                    OutputDirectory = outputDirectory,
                    Message = LocalizationService.T("Repkg.Canceled")
                };
            }

            int exitCode = proc.ExitCode;
            if (exitCode != 0)
            {
                var msg = errors.Count > 0 ? errors[^1] : LocalizationService.F("Repkg.ExitCode", exitCode);
                onLog?.Invoke(LocalizationService.F("Repkg.LogFailed", msg));
                return new RepkgResult
                {
                    Success = false,
                    ExitCode = exitCode,
                    OutputDirectory = outputDirectory,
                    Message = msg,
                    Errors = errors
                };
            }

            Report(88);
            int removed = 0;
            if (onlyImages && existingFiles != null)
            {
                removed = CleanupNonImages(outputDirectory, existingFiles, onLog);
            }
            Report(95);

            int imageCount = CountImages(outputDirectory, existingFiles);
            string cleanedSuffix = onlyImages && removed > 0
                ? LocalizationService.F("Repkg.DoneCleaned", removed)
                : "";
            onLog?.Invoke(LocalizationService.F("Repkg.DoneImages", imageCount, cleanedSuffix));
            Report(100);

            return new RepkgResult
            {
                Success = true,
                ExitCode = exitCode,
                ImageCount = imageCount,
                RemovedCount = removed,
                OutputDirectory = outputDirectory,
                Message = imageCount > 0
                    ? LocalizationService.F("Repkg.SuccessWithImages", imageCount)
                    : LocalizationService.T("Repkg.SuccessNoImages")
            };
        }
        catch (Exception ex)
        {
            onLog?.Invoke(LocalizationService.F("Repkg.Exception", ex.Message));
            return new RepkgResult
            {
                Success = false,
                OutputDirectory = outputDirectory,
                Message = ex.Message
            };
        }
        finally
        {
            if (tempFile != null)
            {
                try { File.Delete(tempFile); } catch { }
            }
        }
    }

    private readonly record struct FileStamp(long Length, DateTime LastWriteTimeUtc);

    private static Dictionary<string, FileStamp>? SnapshotExistingFiles(string outputDirectory)
    {
        try
        {
            var files = new Dictionary<string, FileStamp>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories))
            {
                var fullPath = Path.GetFullPath(file);
                var info = new FileInfo(fullPath);
                if (!info.Exists) continue;
                files[fullPath] = new FileStamp(info.Length, info.LastWriteTimeUtc);
            }
            return files;
        }
        catch
        {
            return null;
        }
    }

    private static int CleanupNonImages(string outputDirectory, Dictionary<string, FileStamp> protectedFiles, Action<string>? onLog)
    {
        int removed = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories).ToList())
            {
                var ext = Path.GetExtension(file);
                if (!LeftoverExtensions.Contains(ext)) continue;
                string fullPath;
                try { fullPath = Path.GetFullPath(file); } catch { continue; }
                if (protectedFiles.ContainsKey(fullPath)) continue;
                try
                {
                    File.Delete(file);
                    removed++;
                }
                catch { }
            }
            if (removed > 0)
                onLog?.Invoke(LocalizationService.F("Repkg.Cleanup", removed));
        }
        catch { }
        return removed;
    }

    private static int CountImages(string outputDirectory, Dictionary<string, FileStamp>? existingFiles = null)
    {
        try
        {
            int count = 0;
            foreach (var file in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories))
            {
                if (!ImageExtensions.Contains(Path.GetExtension(file))) continue;
                if (existingFiles != null)
                {
                    try
                    {
                        var fullPath = Path.GetFullPath(file);
                        if (existingFiles.TryGetValue(fullPath, out var before))
                        {
                            var info = new FileInfo(fullPath);
                            if (info.Exists && info.Length == before.Length && info.LastWriteTimeUtc == before.LastWriteTimeUtc)
                                continue;
                        }
                    }
                    catch { }
                }
                count++;
            }
            return count;
        }
        catch
        {
            return 0;
        }
    }

    public static string SanitizeFolderName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "wallpaper";
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (char c in name.Trim())
        {
            if (c < 32 || invalid.Contains(c)) sb.Append('_');
            else sb.Append(c);
        }
        var result = sb.ToString().Trim().TrimEnd('.');
        if (string.IsNullOrWhiteSpace(result)) result = "wallpaper";
        if (result.Length > 72) result = result[..72].Trim();
        return result;
    }
}