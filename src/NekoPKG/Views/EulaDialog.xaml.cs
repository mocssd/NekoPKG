// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using NekoPKG.Services;

namespace NekoPKG.Views;

public partial class EulaDialog : Window
{
    private readonly bool _reviewMode;

    public bool Accepted { get; private set; }

    public EulaDialog(bool reviewMode = false)
    {
        InitializeComponent();
        _reviewMode = reviewMode;

        TxtTerms.Text = Eula.TermsText;
        TxtTerms.CaretIndex = 0;
        TxtTerms.ScrollToHome();
        TxtEulaVersion.Text = $"许可版本 v{Eula.Version} · © 2026 {AppInfo.Author} · {AppInfo.LicenseName}";

        if (_reviewMode)
        {
            Title = "NekoPKG 使用许可与免责声明";
            TxtSubtitle.Text = "你可以随时在这里重新查看许可与免责声明全文";
            AgreeRow.Visibility = Visibility.Collapsed;
            BtnDecline.Visibility = Visibility.Collapsed;
            BtnAgree.Content = "关闭";
            BtnAgree.IsEnabled = true;
            BtnAgree.Padding = new Thickness(30, 10, 30, 10);
        }
        else
        {
            BtnAgree.IsEnabled = false;
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void ChkAgree_Changed(object sender, RoutedEventArgs e)
    {
        if (BtnAgree == null) return;
        BtnAgree.IsEnabled = _reviewMode || ChkAgree.IsChecked == true;
    }

    private void BtnAgree_Click(object sender, RoutedEventArgs e)
    {
        if (_reviewMode)
        {
            Close();
            return;
        }
        if (ChkAgree.IsChecked != true) return;
        Accepted = true;
        DialogResult = true;
    }

    private void BtnDecline_Click(object sender, RoutedEventArgs e)
    {
        if (_reviewMode)
        {
            Close();
            return;
        }
        Accepted = false;
        DialogResult = false;
    }

    private void Window_Close_Click(object sender, RoutedEventArgs e)
    {
        if (_reviewMode)
        {
            Close();
            return;
        }
        Accepted = false;
        DialogResult = false;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_reviewMode && !Accepted)
        {
            // 通过 Alt+F4 或系统关闭时同样视为不同意
            Accepted = false;
        }
        base.OnClosing(e);
    }
}