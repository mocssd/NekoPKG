// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.Windows;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

/// <summary>批处理队列全部成功结束后的主题完成弹窗。</summary>
public partial class BatchCompletedDialog : Window
{
    public bool OpenFolderRequested { get; private set; }

    public BatchCompletedDialog(int completedCount, int imageCount, double elapsedSeconds, string outputDirectory)
    {
        InitializeComponent();

        TxtHeadline.Text = LocalizationService.T("QueueCompleted.Headline");
        TxtCompleted.Text = LocalizationService.F("QueueCompleted.Value.Jobs", completedCount);
        TxtImages.Text = LocalizationService.F("QueueCompleted.Value.Images", imageCount);
        TxtElapsed.Text = LocalizationService.F("QueueCompleted.Value.Time", elapsedSeconds.ToString("0.#"));
        TxtOutputDir.Text = outputDirectory;
        TxtOutputDir.ToolTip = outputDirectory;
        BtnOpenFolder.IsEnabled = !string.IsNullOrWhiteSpace(outputDirectory) && Directory.Exists(outputDirectory);
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        OpenFolderRequested = true;
        DialogResult = true;
    }

    private void BtnDone_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        DialogResult = false;
        e.Handled = true;
    }
}