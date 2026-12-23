// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Models;

/// <summary>用于提取失败提示与诊断包的单条失败记录。</summary>
public sealed record ExtractionFailureInfo(
    string Title,
    string InputPath,
    string OutputDirectory,
    string ErrorMessage);