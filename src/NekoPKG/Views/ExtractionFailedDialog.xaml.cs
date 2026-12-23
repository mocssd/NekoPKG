// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Text;
using System.Windows;
using System.Windows.Input;
using NekoPKG.Models;
using NekoPKG.Services;

namespace NekoPKG.Views;

public partial class ExtractionFailedDialog : Window
{
    public bool RetryRequested { get; private set; }
    public bool ExportDiagnosticsRequested { get; private set; }

    public ExtractionFailedDialog(IReadOnlyList<ExtractionFailureInfo> failures, bool canRetry = true)
    {
        InitializeComponent();

        int count = failures.Count;
        TxtSummary.Text = count == 1
            ? LocalizationService.F("Fail.Summary.Single", failures[0].Title)
            : LocalizationService.F("Fail.Summary.Batch", count);

        var sb = new StringBuilder();
        foreach (var failure in failures)
        {
            if (sb.Length > 0) sb.AppendLine().AppendLine();
            sb.Append(LocalizationService.F(
                "Fail.DetailFormat",
                failure.Title,
                failure.InputPath,
                failure.OutputDirectory,
                failure.ErrorMessage));
        }
        TxtDetails.Text = sb.ToString();
        TxtDetails.CaretIndex = 0;
        TxtDetails.ScrollToHome();

        BtnRetry.Visibility = canRetry ? Visibility.Visible : Visibility.Collapsed;
        BtnRetry.Content = LocalizationService.T(count == 1 ? "Fail.RetrySingle" : "Fail.Retry");
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void BtnRetry_Click(object sender, RoutedEventArgs e)
    {
        RetryRequested = true;
        DialogResult = true;
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        ExportDiagnosticsRequested = true;
        DialogResult = true;
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}