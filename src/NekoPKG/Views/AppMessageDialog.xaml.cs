// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using NekoPKG.Services;

namespace NekoPKG.Views;

public enum AppMessageTone
{
    Info,
    Success,
    Warning,
    Danger,
    Question
}

/// <summary>主题一致的应用内消息/确认弹窗，替代系统 MessageBox。</summary>
public partial class AppMessageDialog : Window
{
    public bool Confirmed { get; private set; }

    public AppMessageDialog(
        string title,
        string message,
        string primaryText,
        string? secondaryText = null,
        AppMessageTone tone = AppMessageTone.Info,
        string? subtitle = null)
    {
        InitializeComponent();

        Title = title;
        TxtHeaderTitle.Text = title;
        TxtHeaderSubtitle.Text = subtitle ?? LocalizationService.T("Dialog.Subtitle");
        TxtMessage.Text = message;
        BtnPrimary.Content = primaryText;

        if (string.IsNullOrWhiteSpace(secondaryText))
        {
            BtnSecondary.Visibility = Visibility.Collapsed;
        }
        else
        {
            BtnSecondary.Content = secondaryText;
        }

        string imageUri = tone is AppMessageTone.Warning or AppMessageTone.Danger or AppMessageTone.Question
            ? "pack://application:,,,/NekoPKG;component/Assets/neko_box.png"
            : "pack://application:,,,/NekoPKG;component/Assets/neko_mascot.png";
        HeaderImage.Source = new BitmapImage(new Uri(imageUri));
    }

    public static bool Confirm(
        Window? owner,
        string title,
        string message,
        string? primaryText = null,
        string? secondaryText = null,
        AppMessageTone tone = AppMessageTone.Question,
        string? subtitle = null)
    {
        var dialog = new AppMessageDialog(
            title,
            message,
            primaryText ?? LocalizationService.T("Dialog.Continue"),
            secondaryText ?? LocalizationService.T("Common.Cancel"),
            tone,
            subtitle);
        return ShowOwned(owner, dialog);
    }

    public static void ShowMessage(
        Window? owner,
        string title,
        string message,
        string? primaryText = null,
        AppMessageTone tone = AppMessageTone.Info,
        string? subtitle = null)
    {
        var dialog = new AppMessageDialog(
            title,
            message,
            primaryText ?? LocalizationService.T("Dialog.GotIt"),
            secondaryText: null,
            tone,
            subtitle);
        ShowOwned(owner, dialog);
    }

    private static bool ShowOwned(Window? owner, AppMessageDialog dialog)
    {
        if (owner is { IsVisible: true })
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        return dialog.ShowDialog() == true && dialog.Confirmed;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void BtnPrimary_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = true;
        DialogResult = true;
    }

    private void BtnSecondary_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = false;
        Close();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = false;
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        Confirmed = false;
        Close();
        e.Handled = true;
    }
}