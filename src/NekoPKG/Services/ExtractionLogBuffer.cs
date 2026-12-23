// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Collections.Concurrent;
using System.Text;

namespace NekoPKG.Services;

/// <summary>进程内提取日志环形缓冲，仅用于诊断包导出；不上传、不写盘。</summary>
public static class ExtractionLogBuffer
{
    private const int MaxEntries = 2000;
    private static readonly ConcurrentQueue<string> Entries = new();

    public static void Add(string scope, string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        string line = $"[{DateTime.Now:HH:mm:ss}] [{scope}] {message.Trim()}";
        Entries.Enqueue(line);
        while (Entries.Count > MaxEntries && Entries.TryDequeue(out _)) { }
    }

    public static string Dump()
    {
        var sb = new StringBuilder();
        foreach (var line in Entries)
            sb.AppendLine(line);
        return sb.ToString();
    }

    public static void Clear()
    {
        while (Entries.TryDequeue(out _)) { }
    }
}