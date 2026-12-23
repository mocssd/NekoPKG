// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Windows;
using System.Windows.Threading;
using NekoPKG.Services;
using NekoPKG.Views;

namespace NekoPKG;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 许可弹窗关闭时主窗口尚未创建，必须先禁用“最后一个窗口关闭即退出”的默认行为
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += OnUnhandledException;

        // 先按设置应用主题与界面语言，保证首次许可弹窗也跟随主题/语言
        var settings = AppSettings.Load();
        LocalizationService.Apply(settings.Language);
        ThemeManager.Apply(ThemeManager.ParseMode(settings.ThemeMode));

        // 首次使用（或免责声明版本更新后）必须先同意《使用许可与免责声明》
        if (!settings.HasAcceptedEula(Services.Eula.Version))
        {
            var dialog = new EulaDialog(reviewMode: false);
            bool accepted = dialog.ShowDialog() == true && dialog.Accepted;
            if (!accepted)
            {
                Shutdown(0);
                return;
            }

            settings.EulaAcceptedVersion = Services.Eula.Version;
            settings.EulaAcceptedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            settings.Save();
        }

        var window = new MainWindow();
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try
        {
            var owner = MainWindow is { IsVisible: true } window ? window : null;
            AppMessageDialog.ShowMessage(
                owner,
                LocalizationService.T("Dialog.ErrorTitle"),
                LocalizationService.F("App.UnhandledException", e.Exception.Message),
                LocalizationService.T("Dialog.GotIt"),
                AppMessageTone.Warning,
                LocalizationService.T("Dialog.ErrorSubtitle"));
        }
        catch
        {
            // 弹窗异常时不再抛出新的未处理异常，尽量保持程序运行
        }
    }
}