using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DualStage.Login.Models;
using DualStage.Login.Services;
using DualStage.Login.ViewModels;

namespace DualStage.Login.Views;

/// <summary>
/// View layer: binds to <see cref="MainViewModel"/>, wires input events, exit shortcuts,
/// fullscreen monitor placement and visual transitions. Authentication logic is not
/// handled here. The window never changes the Windows shell or Explorer.
/// </summary>
public partial class MainWindow : Window
{
    private const int SuccessCloseDelayMs = 650;
    private const int SuccessFadeOutMs = 220;

    private readonly MainViewModel _vm;
    private readonly IShortcutService _shortcuts;
    private readonly IMonitorService _monitor;
    private readonly ILogService _log;
    private bool _syncingPasscode;
    private bool _entryAnimationPlayed;
    private bool _closeAfterSuccessStarted;
    private DispatcherTimer? _completionTimer;

    public MainWindow(MainViewModel vm, IShortcutService shortcuts, IMonitorService monitor, ILogService log)
    {
        InitializeComponent();
        LoadWallpaperSafely();

        _vm = vm;
        _shortcuts = shortcuts;
        _monitor = monitor;
        _log = log;

        DataContext = vm;

        vm.ExitRequested += OnExitRequested;
        vm.CompletionRequested += OnCompletionRequested;
        vm.PropertyChanged += OnViewModelPropertyChanged;
        _shortcuts.ExitRequested += OnExitRequested;

        Closing += OnWindowClosing;
        Closed += OnWindowClosed;
    }

    private void OnExitRequested(object? sender, EventArgs e)
    {
        if (IsVisible)
        {
            Close();
        }
    }

    private void OnCompletionRequested(object? sender, EventArgs e)
    {
        if (_completionTimer is not null)
        {
            return;
        }

        // Let the short success mark show, then fade out and close on the UI thread.
        _completionTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(SuccessCloseDelayMs),
        };
        _completionTimer.Tick += (_, _) =>
        {
            _completionTimer?.Stop();
            _completionTimer = null;
            BeginCloseAfterSuccess();
        };
        _completionTimer.Start();
    }

    private void BeginCloseAfterSuccess()
    {
        if (_closeAfterSuccessStarted)
        {
            return;
        }

        _closeAfterSuccessStarted = true;

        var fade = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromMilliseconds(SuccessFadeOutMs)))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
        };
        fade.Completed += (_, _) =>
        {
            if (IsVisible)
            {
                Close();
            }
        };
        BeginAnimation(OpacityProperty, fade);
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;

            MonitorBounds bounds = _monitor.GetBoundsForCursorMonitor();
            WindowPlacementService.PlaceOnBounds(this, bounds);

            Topmost = true;
            _shortcuts.Attach(handle);
        }
        catch (Exception ex)
        {
            _log.Error("Window initialization failed.", ex);
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        SyncPasswordBoxFromViewModel();
        PlayWelcomeAnimation();
        FocusWelcomeAction();
    }

    private void Window_Activated(object? sender, EventArgs e)
    {
        UpdateCapsLock();
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        UpdateCapsLock();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        UpdateCapsLock();

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _vm.RequestExit();
            return;
        }

        if (e.Key == Key.Enter)
        {
            // Keep Enter working normally on buttons and the reveal toggle.
            IInputElement? focused = Keyboard.FocusedElement;
            if (focused is not ButtonBase)
            {
                if (_vm.IsEntryVisible && _vm.SubmitCommand.CanExecute(null))
                {
                    e.Handled = true;
                    _vm.SubmitCommand.Execute(null);
                }
                else if (_vm.IsWelcomeVisible && _vm.EnterCommand.CanExecute(null))
                {
                    e.Handled = true;
                    _vm.EnterCommand.Execute(null);
                }
            }
        }
    }

    private void UpdateCapsLock()
    {
        try
        {
            _vm.CapsLockOn = Keyboard.IsKeyDown(Key.CapsLock);
        }
        catch
        {
            // Ignore: Caps Lock indicator is optional.
        }
    }

    private void PasscodeBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingPasscode)
        {
            return;
        }

        _vm.Passcode = PasscodeBox.Password;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.Passcode):
                SyncPasswordBoxFromViewModel();
                break;

            case nameof(MainViewModel.IsPasscodeRevealed):
                SyncPasswordBoxFromViewModel();
                FocusPasscodeInput();
                break;

            case nameof(MainViewModel.UiState):
                OnUiStateChanged();
                break;

            case nameof(MainViewModel.ErrorMessage):
                AnimateError();
                break;
        }
    }

    private void SyncPasswordBoxFromViewModel()
    {
        if (PasscodeBox.Password == _vm.Passcode)
        {
            return;
        }

        _syncingPasscode = true;
        try
        {
            PasscodeBox.Password = _vm.Passcode;
        }
        finally
        {
            _syncingPasscode = false;
        }
    }

    private void OnUiStateChanged()
    {
        switch (_vm.UiState)
        {
            case UiState.Welcome:
                FocusWelcomeAction();
                break;

            case UiState.Ready:
                if (!_entryAnimationPlayed)
                {
                    _entryAnimationPlayed = true;
                    PlayEntryAnimation();
                }

                FocusPasscodeInput();
                break;

            case UiState.Error:
                PlayShake();
                FocusPasscodeInput();
                break;

            case UiState.Completed:
                PlaySuccess();
                break;
        }
    }

    private void FocusWelcomeAction()
    {
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (_vm.IsWelcomeVisible)
                {
                    WelcomeSignInButton.Focus();
                }
            }));
    }

    private void FocusPasscodeInput()
    {
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (!_vm.IsInputEnabled)
                {
                    return;
                }

                if (_vm.IsPasscodeRevealed)
                {
                    PasscodeText.Focus();
                    PasscodeText.CaretIndex = PasscodeText.Text.Length;
                }
                else
                {
                    PasscodeBox.Focus();
                }
            }));
    }

    private void PlayWelcomeAnimation()
    {
        WelcomeContent.Opacity = 0;
        WelcomeSlide.Y = 14;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = new Duration(TimeSpan.FromMilliseconds(260));

        WelcomeContent.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        WelcomeSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, duration) { EasingFunction = ease });
    }

    private void PlayEntryAnimation()
    {
        // Runs once when the passcode field is first shown. It never replays between the
        // internal verification states, so the entry screen looks identical throughout.
        EntryContent.Opacity = 0;
        EntrySlide.Y = 14;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = new Duration(TimeSpan.FromMilliseconds(220));

        EntryContent.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        EntrySlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, duration) { EasingFunction = ease });
    }

    private void PlayShake()
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = new Duration(TimeSpan.FromMilliseconds(340)),
        };
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0.00)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(-9, KeyTime.FromPercent(0.14), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(9, KeyTime.FromPercent(0.32), new QuadraticEase { EasingMode = EasingMode.EaseInOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromPercent(0.50), new QuadraticEase { EasingMode = EasingMode.EaseInOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(4, KeyTime.FromPercent(0.68), new QuadraticEase { EasingMode = EasingMode.EaseInOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0.86), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
        FieldShake.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private void AnimateError()
    {
        if (!_vm.IsErrorVisible)
        {
            ErrorText.Opacity = 0;
            return;
        }

        ErrorText.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(160)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private void PlaySuccess()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        SuccessContent.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(260))) { EasingFunction = ease });

        var scaleAnimation = new DoubleAnimation(0.7, 1, new Duration(TimeSpan.FromMilliseconds(360)))
        {
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 },
        };
        SuccessScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnimation);
        SuccessScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnimation);
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        // Clear both passcode buffers before the window closes (Esc, Alt+F4, hotkey, command).
        _completionTimer?.Stop();
        _completionTimer = null;
        _vm.PrepareExit();
        _shortcuts.Dispose();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _vm.ExitRequested -= OnExitRequested;
        _vm.CompletionRequested -= OnCompletionRequested;
        _vm.PropertyChanged -= OnViewModelPropertyChanged;
        _shortcuts.ExitRequested -= OnExitRequested;
        _vm.Dispose();
    }

    private void LoadWallpaperSafely()
    {
        try
        {
            Uri uri = new Uri("pack://application:,,,/DualStage.Login;component/Assets/Wallpaper.jpg", UriKind.Absolute);
            if (Application.GetResourceStream(uri) is null)
            {
                WallpaperImage.Visibility = Visibility.Collapsed;
                return;
            }

            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = uri;
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            WallpaperImage.Source = bitmap;
        }
        catch
        {
            WallpaperImage.Visibility = Visibility.Collapsed;
        }
    }
}
