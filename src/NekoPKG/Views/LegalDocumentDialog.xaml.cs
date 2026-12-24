// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Windows;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

/// <summary>设置页协议与法律声明文档的内部主题弹窗（只读、可复制）。</summary>
public partial class LegalDocumentDialog : Window
{
    public LegalDocumentDialog(LegalDocumentKind kind)
    {
        InitializeComponent();

        TxtTitle.Text = LocalizationService.T(LegalDocuments.GetTitleKey(kind));
        TxtSubtitle.Text = LocalizationService.T(LegalDocuments.GetSubtitleKey(kind));
        TxtDocument.Text = LegalDocuments.GetText(kind, LocalizationService.CurrentLanguage);
        TxtDocument.CaretIndex = 0;
        TxtDocument.ScrollToHome();
        TxtVersion.Text = LocalizationService.F("Legal.VersionFormat", LegalDocuments.Version, AppInfo.Version, AppInfo.Author);
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}