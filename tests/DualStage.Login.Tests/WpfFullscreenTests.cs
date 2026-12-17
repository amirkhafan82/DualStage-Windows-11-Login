using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using DualStage.Login.Converters;
using DualStage.Login.Services;
using DualStage.Login.Views;
using Xunit;

namespace DualStage.Login.Tests;

public sealed class WpfFullscreenTests
{
    [Fact]
    public void FullscreenPlacement_CoversWholeMonitor_IncludingTaskbarAreaAndNegativeOrigin()
    {
        WindowRect secondary = FullscreenPlacement.FromMonitor(new MonitorBounds(-1920, 0, 1920, 1080));
        Assert.Equal(new WindowRect(-1920, 0, 1920, 1080), secondary);

        WindowRect primary = FullscreenPlacement.FromMonitor(new MonitorBounds(0, 0, 2560, 1440));
        Assert.Equal(new WindowRect(0, 0, 2560, 1440), primary);
    }

    [Fact]
    public void MainWindow_StartsAsBorderlessTopmostFullscreen_WithWelcomeActionAvailable()
    {
        RunOnSta(() =>
        {
            using var harness = new TestHarness();
            EnsureApplicationResources();
            var log = new FakeLogService();
            var monitor = new FakeMonitorService(new MonitorBounds(0, 0, 1920, 1080));

            var window = new MainWindow(harness.ViewModel, new HotkeyService(log), monitor, log);
            try
            {
                Assert.Equal(WindowStyle.None, window.WindowStyle);
                Assert.Equal(ResizeMode.NoResize, window.ResizeMode);
                Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
                Assert.Equal(WindowState.Normal, window.WindowState);
                Assert.True(window.Topmost);
                Assert.False(window.ShowInTaskbar);
                Assert.NotNull(window.FindName("WelcomeSignInButton"));
                Assert.NotNull(window.FindName("PasscodeBox"));
                Assert.NotNull(window.FindName("ExitButton"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static Application? _application;

    private static void EnsureApplicationResources()
    {
        if (Application.Current is not null)
        {
            return;
        }

        var application = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown,
        };

        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DualStage.Login;component/Themes/Colors.xaml", UriKind.Absolute),
        });
        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DualStage.Login;component/Themes/Typography.xaml", UriKind.Absolute),
        });
        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DualStage.Login;component/Themes/Controls.xaml", UriKind.Absolute),
        });

        application.Resources["BoolToVis"] = new BooleanToVisibilityConverter();
        application.Resources["InverseBoolToVis"] = new InverseBooleanToVisibilityConverter();
        application.Resources["InverseBool"] = new InverseBooleanConverter();
        _application = application;
    }

    private static void RunOnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "STA test thread timed out.");
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
