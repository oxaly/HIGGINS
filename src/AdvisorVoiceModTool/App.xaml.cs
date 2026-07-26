using System.IO;
using System.Windows;
using System.Windows.Threading;
using AdvisorVoiceModTool.Services;
using AdvisorVoiceModTool.ViewModels;
using AdvisorVoiceModTool.Views;

namespace AdvisorVoiceModTool;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e); LogService.Initialize(); ThemeService.Initialize(); LocalizationService.Initialize();
        DispatcherUnhandledException += OnUnhandled;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => LogService.Error(a.ExceptionObject as Exception ?? new Exception(LocalizationService.Text("UnknownError")));
        var vm = new MainWindowViewModel();
        MainWindow = new MainWindow { DataContext = vm }; vm.Owner = MainWindow; MainWindow.Show();
    }
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    { LogService.Error(e.Exception); ThemedMessageBox.Show(LocalizationService.Format("UnexpectedError",e.Exception.Message,LogService.LogDirectory),LocalizationService.Text("Error"),MessageBoxButton.OK,MessageBoxImage.Error); e.Handled = true; }
}
