using System.Windows;
using System.Windows.Threading;
using DualStage.Login.Configuration;
using DualStage.Login.Services;
using DualStage.Login.ViewModels;
using DualStage.Login.Views;

namespace DualStage.Login;

public partial class App : Application
{
    private ILogService? _log;
    private MainViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var log = new FileLogService();
        _log = log;

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        try
        {
            AppOptions options = new ConfigurationLoader(log).Load();

            var authService = new DemoAuthenticationService(options.Authentication, log);
            var authEngine = new AuthenticationEngine(authService);
            var viewModel = new MainViewModel(
                options,
                authEngine,
                new SystemClockService(),
                new AppExitService(),
                new ErrorHandler(log),
                log);
            _viewModel = viewModel;

            var window = new MainWindow(
                viewModel,
                new HotkeyService(log),
                new MonitorService(),
                log);
            MainWindow = window;
            window.Show();

            log.Info("DualStage Login prototype started (standalone visual prototype).");
        }
        catch (Exception ex)
        {
            log.Error("Startup failed.", ex);
            MessageBox.Show(
                "The DualStage Login prototype could not start.\n\nNo Windows setting was changed. See the log in %LOCALAPPDATA%\\DualStageLogin\\logs for details.",
                "DualStage Windows 11 Login (Prototype)",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _log?.Info("Prototype exited.");
        _viewModel?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log?.Error("Unhandled UI exception. Closing safely.", e.Exception);
        e.Handled = true;

        try
        {
            _viewModel?.PrepareExit();
        }
        catch
        {
            // The app is closing anyway.
        }

        if (e.Exception is not OperationCanceledException)
        {
            MessageBox.Show(
                "Something went wrong. The prototype will close safely.\n\nNo Windows setting was changed.",
                "DualStage Windows 11 Login (Prototype)",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        Shutdown(1);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            _log?.Error("Unhandled domain exception.", exception);
        }
    }
}
