// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.ComponentModel;
using System.Runtime.CompilerServices;
using NekoPKG.Services;

namespace NekoPKG.Models;

public enum ExtractionJobStatus
{
    Waiting,
    Running,
    Completed,
    Failed,
    Canceled
}

public enum ExtractionJobKind
{
    LibraryScene,
    ManualPkg
}

/// <summary>批处理队列中的单个提取任务；所有可变属性均通知 UI，进度范围为 0–100。</summary>
public sealed class ExtractionJob : INotifyPropertyChanged
{
    private ExtractionJobStatus _status = ExtractionJobStatus.Waiting;
    private double _progress;
    private int _imageCount;
    private string _errorMessage = "";

    public Guid Id { get; } = Guid.NewGuid();
    public required string Title { get; init; }
    public required string InputPath { get; init; }
    public required string OutputDirectory { get; init; }
    public ExtractionJobKind Kind { get; init; }
    public string? SourceId { get; init; }
    public string? SourceFolderPath { get; init; }
    public bool OnlyImages { get; init; } = true;

    public ExtractionJobStatus Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusLabel));
            OnPropertyChanged(nameof(IsRetryable));
        }
    }

    public double Progress
    {
        get => _progress;
        set
        {
            double clamped = Math.Clamp(value, 0, 100);
            if (Math.Abs(_progress - clamped) < 0.01) return;
            _progress = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ProgressText));
        }
    }

    public int ImageCount
    {
        get => _imageCount;
        set
        {
            if (_imageCount == value) return;
            _imageCount = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusLabel));
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value) return;
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public bool IsRetryable => Status == ExtractionJobStatus.Failed;

    public string StatusLabel => Status switch
    {
        ExtractionJobStatus.Waiting => LocalizationService.T("Queue.Job.Status.Waiting"),
        ExtractionJobStatus.Running => LocalizationService.T("Queue.Job.Status.Running"),
        ExtractionJobStatus.Completed => LocalizationService.F("Queue.Job.Status.Completed", ImageCount),
        ExtractionJobStatus.Failed => LocalizationService.T("Queue.Job.Status.Failed"),
        _ => LocalizationService.T("Queue.Job.Status.Canceled")
    };

    public string ProgressText => $"{Progress:0}%";

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(StatusLabel));
    }

    public void ResetForRetry()
    {
        Status = ExtractionJobStatus.Waiting;
        Progress = 0;
        ImageCount = 0;
        ErrorMessage = "";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}