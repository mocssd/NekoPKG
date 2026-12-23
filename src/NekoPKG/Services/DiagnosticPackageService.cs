// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using NekoPKG.Models;

namespace NekoPKG.Services;

public sealed record DiagnosticContext(
    AppSettings Settings,
    ScanResult? Scan,
    ThirdPartyCheckResult? Engine,
    IReadOnlyList<ExtractionJob> Jobs,
    IReadOnlyList<ExtractionFailureInfo> Failures);

/// <summary>
/// 本地诊断包生成服务：把环境、设置、扫描结果、引擎校验、队列与最近提取日志打包为 ZIP。
/// 全程本地执行，不联网、不上传，不收集壁纸文件或用户选择的 PKG 文件本体。
/// </summary>
public static class DiagnosticPackageService
{
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string Create(string zipPath, DiagnosticContext context)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
            throw new ArgumentException("Diagnostic bundle path is empty.", nameof(zipPath));

        string? directory = Path.GetDirectoryName(zipPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        string report = BuildReport(context);
        string settingsJson = BuildSettingsJson(context.Settings);
        string scanLog = BuildScanLog(context.Scan);
        string extractionLog = ExtractionLogBuffer.Dump();
        if (string.IsNullOrWhiteSpace(extractionLog))
            extractionLog = "(no extraction log entries)" + Environment.NewLine;
        string queueText = BuildQueueText(context);
        string readme = LocalizationService.T("Settings.Diag.Hint") + Environment.NewLine;

        string tempPath = zipPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "README.txt", readme);
                WriteEntry(zip, "report.txt", report);
                WriteEntry(zip, "settings.json", settingsJson);
                WriteEntry(zip, "scan.log", scanLog);
                WriteEntry(zip, "queue.txt", queueText);
                WriteEntry(zip, "extraction.log", extractionLog);
            }
            File.Move(tempPath, zipPath, overwrite: true);
            return zipPath;
        }
        finally
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
        }
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        byte[] bytes = Utf8NoBom.GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string BuildSettingsJson(AppSettings settings)
        => JsonSerializer.Serialize(settings, JsonOptions);

    private static string BuildScanLog(ScanResult? scan)
    {
        if (scan == null) return LocalizationService.T("Diag.Report.NoScan") + Environment.NewLine;
        var sb = new StringBuilder();
        foreach (var line in scan.Logs) sb.AppendLine(line);
        return sb.ToString();
    }

    private static string BuildQueueText(DiagnosticContext context)
    {
        var sb = new StringBuilder();
        if (context.Jobs.Count == 0)
        {
            sb.AppendLine(LocalizationService.T("Diag.Report.NoQueue"));
        }
        else
        {
            foreach (var job in context.Jobs)
            {
                string error = string.IsNullOrWhiteSpace(job.ErrorMessage)
                    ? ""
                    : LocalizationService.F("Diag.Report.QueueError", job.ErrorMessage);
                sb.AppendLine(LocalizationService.F(
                    "Diag.Report.QueueItem",
                    job.Status,
                    job.Title,
                    job.InputPath,
                    job.OutputDirectory,
                    error));
            }
        }

        sb.AppendLine();
        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Failures") + "]");
        if (context.Failures.Count == 0)
        {
            sb.AppendLine(LocalizationService.T("Diag.Report.NoFailures"));
        }
        else
        {
            foreach (var failure in context.Failures)
            {
                sb.AppendLine(LocalizationService.F(
                    "Fail.DetailFormat",
                    failure.Title,
                    failure.InputPath,
                    failure.OutputDirectory,
                    failure.ErrorMessage));
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }

    private static string BuildReport(DiagnosticContext context)
    {
        var s = context.Settings;
        var sb = new StringBuilder();
        sb.AppendLine(LocalizationService.T("Diag.Report.Title"));
        sb.AppendLine("=========================");
        sb.AppendLine($"{LocalizationService.T("Diag.Report.GeneratedAt")}: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"{LocalizationService.T("Diag.Report.App")}: NekoPKG v{AppInfo.Version} ({AppInfo.GitHubRepoUrl})");
        sb.AppendLine($"{LocalizationService.T("Diag.Report.OS")}: {RuntimeInformation.OSDescription}");
        sb.AppendLine($"{LocalizationService.T("Diag.Report.Runtime")}: {RuntimeInformation.FrameworkDescription} · {RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($"{LocalizationService.T("Diag.Report.Language")}: {LocalizationService.CurrentLanguage}");
        sb.AppendLine(LocalizationService.T("Diag.Report.Privacy"));
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Settings") + "]");
        sb.AppendLine($"OutputDirectory={s.OutputDirectory}");
        sb.AppendLine($"CustomWallpaperPath={(string.IsNullOrWhiteSpace(s.CustomWallpaperPath) ? "(auto)" : s.CustomWallpaperPath)}");
        sb.AppendLine($"OnlyImages={s.OnlyImages}");
        sb.AppendLine($"ThemeMode={s.ThemeMode}");
        sb.AppendLine($"Language={s.Language}");
        sb.AppendLine($"EnableStartupAnimation={s.EnableStartupAnimation}");
        sb.AppendLine($"EulaAcceptedVersion={s.EulaAcceptedVersion}");
        sb.AppendLine($"EulaAcceptedAt={s.EulaAcceptedAt}");
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Scan") + "]");
        if (context.Scan == null)
        {
            sb.AppendLine(LocalizationService.T("Diag.Report.NoScan"));
        }
        else
        {
            var scan = context.Scan;
            sb.AppendLine(LocalizationService.F("Diag.Summary.Steam",
                scan.SteamRoots.Count > 0 ? scan.ShortSteamRoot : LocalizationService.T("Diag.NotFound"),
                scan.SteamRoots.Count));
            sb.AppendLine(LocalizationService.F("Diag.Summary.Libraries", scan.Libraries.Count));
            sb.AppendLine(LocalizationService.F("Diag.Summary.We", scan.WallpaperEnginePath ?? LocalizationService.T("Diag.NotFound")));
            sb.AppendLine(LocalizationService.F("Diag.Summary.Workshop",
                scan.WorkshopPaths.Count > 0 ? string.Join("; ", scan.WorkshopPaths) : LocalizationService.T("Diag.NotFound")));
            sb.AppendLine(LocalizationService.F("Diag.Summary.Wallpapers",
                scan.Wallpapers.Count,
                scan.SceneCount,
                scan.ManualOverrideUsed ? LocalizationService.T("Diag.ManualSuffix") : ""));
        }
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Engine") + "]");
        if (context.Engine == null)
        {
            sb.AppendLine(LocalizationService.T("Diag.Report.NoEngine"));
        }
        else
        {
            var e = context.Engine;
            sb.AppendLine($"Found={e.Found}");
            sb.AppendLine($"HashMatch={e.HashMatch}");
            sb.AppendLine($"VersionMatch={e.VersionMatch}");
            sb.AppendLine($"Version={e.Version}");
            sb.AppendLine($"ExpectedVersion={e.ExpectedVersion}");
            sb.AppendLine($"Path={e.FilePath}");
            sb.AppendLine($"ActualSha256={e.ActualSha256}");
            sb.AppendLine($"Message={e.Message}");
        }
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Queue") + "]");
        if (context.Jobs.Count == 0)
            sb.AppendLine(LocalizationService.T("Diag.Report.NoQueue"));
        foreach (var job in context.Jobs)
        {
            sb.AppendLine($"{job.Status} · {job.Progress:0}% · {job.Title} · {job.InputPath} · {job.OutputDirectory}");
            if (!string.IsNullOrWhiteSpace(job.ErrorMessage))
                sb.AppendLine("  " + job.ErrorMessage);
        }
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Failures") + "]");
        if (context.Failures.Count == 0)
        {
            sb.AppendLine(LocalizationService.T("Diag.Report.NoFailures"));
        }
        else
        {
            foreach (var failure in context.Failures)
            {
                sb.AppendLine(LocalizationService.F("Fail.DetailFormat",
                    failure.Title, failure.InputPath, failure.OutputDirectory, failure.ErrorMessage));
                sb.AppendLine();
            }
        }
        sb.AppendLine();

        sb.AppendLine("[" + LocalizationService.T("Diag.Report.Files") + "]");
        sb.AppendLine("- README.txt");
        sb.AppendLine("- report.txt");
        sb.AppendLine("- settings.json");
        sb.AppendLine("- scan.log");
        sb.AppendLine("- queue.txt");
        sb.AppendLine("- extraction.log");
        return sb.ToString();
    }
}