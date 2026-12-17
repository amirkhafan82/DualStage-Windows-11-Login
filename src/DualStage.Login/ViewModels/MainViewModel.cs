using System.Globalization;
using System.Windows.Threading;
using DualStage.Login.Configuration;
using DualStage.Login.Models;
using DualStage.Login.Services;

namespace DualStage.Login.ViewModels;

/// <summary>
/// Owns the prototype state machine and all presentation state of the window.
/// Views bind to it and never call authentication code directly.
/// </summary>
public sealed class MainViewModel : ObservableObject, IDisposable
{
    public const string Stage1Indicator = "STAGE 1 OF 2";
    public const string Stage2Indicator = "STAGE 2 OF 2";
    public const string Stage1Title = "Stage 1 of 2 — First passcode";
    public const string Stage2Title = "Stage 2 of 2 — Second passcode";
    public const string Stage1Hint = "Enter the first demo passcode to continue.";
    public const string Stage2Hint = "Enter the second demo passcode to finish the demonstration.";
    public const string EmptyPasscodeMessage = "Enter your passcode.";
    public const string Stage1ErrorMessage = "Incorrect password, but you're getting close!";
    public const string Stage2ErrorMessage = "Incorrect password. Please check the second passcode and try again.";
    public const string SuccessMessage = "Demonstration complete. You entered both demo passcodes. Windows was not authenticated or unlocked.";

    private static readonly CultureInfo UiCulture = CultureInfo.GetCultureInfo("en-US");

    private readonly IAuthenticationService _auth;
    private readonly IClockService _clock;
    private readonly IAppExitService _exitService;
    private readonly IErrorHandler _errorHandler;
    private readonly ILogService _log;
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly DispatcherTimer _clockTimer;

    private CancellationTokenSource? _verifyCts;
    private LoginState _state = LoginState.Stage1;
    private string _passcode = string.Empty;
    private string _errorMessage = string.Empty;
    private string _clockTime = string.Empty;
    private string _clockDate = string.Empty;
    private bool _isPasscodeRevealed;
    private bool _capsLockOn;
    private bool _suppressErrorClear;
    private bool _disposed;

    public MainViewModel(
        AppOptions options,
        IAuthenticationService auth,
        IClockService clock,
        IAppExitService exitService,
        IErrorHandler errorHandler,
        ILogService log)
    {
        _auth = auth;
        _clock = clock;
        _exitService = exitService;
        _errorHandler = errorHandler;
        _log = log;

        DisplayName = options.Ui.DisplayName;

        SubmitCommand = new AsyncRelayCommand(
            SubmitAsync,
            canExecute: () => IsInputEnabled,
            onError: ex =>
            {
                _errorHandler.Report(ex, "submit command");
                ErrorMessage = ErrorHandler.GenericUserMessage;
            });

        RestartCommand = new RelayCommand(Restart, () => State == LoginState.Success);
        ExitCommand = new RelayCommand(RequestExit);
        ToggleRevealCommand = new RelayCommand(() => IsPasscodeRevealed = !IsPasscodeRevealed);

        _clockTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _clockTimer.Tick += (_, _) => UpdateClock();
        UpdateClock();
        _clockTimer.Start();
    }

    /// <summary>Raised when the window must close and the process must end.</summary>
    public event EventHandler? ExitRequested;

    public string DisplayName { get; }

    public string Disclaimer => "Prototype only — this does not unlock Windows";

    public string ShortcutHint => "Ctrl + Alt + F12 or Esc to exit";

    public AsyncRelayCommand SubmitCommand { get; }

    public RelayCommand RestartCommand { get; }

    public RelayCommand ExitCommand { get; }

    public RelayCommand ToggleRevealCommand { get; }

    public LoginState State
    {
        get => _state;
        private set
        {
            if (_state == value)
            {
                return;
            }

            _state = value;
            OnPropertyChanged();
            RaiseStateDependents();
        }
    }

    public string Passcode
    {
        get => _passcode;
        set
        {
            value ??= string.Empty;
            if (_passcode == value)
            {
                return;
            }

            _passcode = value;
            OnPropertyChanged();

            if (!_suppressErrorClear)
            {
                ClearErrorOnEdit();
            }
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(IsErrorVisible));
            }
        }
    }

    public string ClockTime
    {
        get => _clockTime;
        private set => SetProperty(ref _clockTime, value);
    }

    public string ClockDate
    {
        get => _clockDate;
        private set => SetProperty(ref _clockDate, value);
    }

    public bool IsPasscodeRevealed
    {
        get => _isPasscodeRevealed;
        set => SetProperty(ref _isPasscodeRevealed, value);
    }

    public bool CapsLockOn
    {
        get => _capsLockOn;
        set => SetProperty(ref _capsLockOn, value);
    }

    public bool IsEntryVisible => State is LoginState.Stage1 or LoginState.Verifying1 or LoginState.Stage1Error
        or LoginState.Stage2 or LoginState.Verifying2 or LoginState.Stage2Error;

    public bool IsSuccessVisible => State == LoginState.Success;

    public bool IsErrorVisible => !string.IsNullOrEmpty(ErrorMessage);

    public bool IsBusy => State is LoginState.Verifying1 or LoginState.Verifying2;

    public bool IsInputEnabled => IsEntryVisible && !IsBusy;

    public bool IsRevealEnabled => IsInputEnabled;

    public string StageIndicator => State is LoginState.Stage2 or LoginState.Verifying2 or LoginState.Stage2Error
        ? Stage2Indicator
        : Stage1Indicator;

    public string StageTitle => State is LoginState.Stage2 or LoginState.Verifying2 or LoginState.Stage2Error
        ? Stage2Title
        : Stage1Title;

    public string StageHint => State is LoginState.Stage2 or LoginState.Verifying2 or LoginState.Stage2Error
        ? Stage2Hint
        : Stage1Hint;

    public string SubmitButtonText => IsBusy ? "Checking…" : "Sign in";

    /// <summary>Clears buffers and cancels pending work. Safe to call more than once.</summary>
    public void PrepareExit()
    {
        if (State != LoginState.Exiting)
        {
            State = LoginState.Exiting;
        }

        try
        {
            _lifetimeCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed; nothing to cancel.
        }

        _verifyCts?.Cancel();
        ErrorMessage = string.Empty;
        IsPasscodeRevealed = false;
        ClearPasscodeSilently();
    }

    public void RequestExit()
    {
        if (State == LoginState.Exiting)
        {
            return;
        }

        _log.Info("Exit requested by user.");
        PrepareExit();
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private async Task SubmitAsync()
    {
        if (State is not (LoginState.Stage1 or LoginState.Stage1Error or LoginState.Stage2 or LoginState.Stage2Error))
        {
            return;
        }

        string code = Passcode;
        if (string.IsNullOrEmpty(code))
        {
            ErrorMessage = EmptyPasscodeMessage;
            return;
        }

        LoginStage stage = State is LoginState.Stage2 or LoginState.Stage2Error ? LoginStage.Second : LoginStage.First;

        _verifyCts?.Dispose();
        _verifyCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
        CancellationToken token = _verifyCts.Token;

        ErrorMessage = string.Empty;
        State = stage == LoginStage.First ? LoginState.Verifying1 : LoginState.Verifying2;

        AuthResult result;
        try
        {
            result = await _auth.VerifyAsync(stage, code, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            _errorHandler.Report(ex, "authentication service");
            if (State == LoginState.Exiting)
            {
                return;
            }

            IsPasscodeRevealed = false;
            ClearPasscodeSilently();
            ErrorMessage = ErrorHandler.GenericUserMessage;
            State = stage == LoginStage.First ? LoginState.Stage1Error : LoginState.Stage2Error;
            return;
        }

        if (State == LoginState.Exiting)
        {
            return;
        }

        if (result.Succeeded)
        {
            ResetInput();
            State = stage == LoginStage.First ? LoginState.Stage2 : LoginState.Success;
        }
        else
        {
            ResetInput();
            ErrorMessage = stage == LoginStage.First ? Stage1ErrorMessage : Stage2ErrorMessage;
            State = stage == LoginStage.First ? LoginState.Stage1Error : LoginState.Stage2Error;
        }
    }

    private void Restart()
    {
        if (State != LoginState.Success)
        {
            return;
        }

        ErrorMessage = string.Empty;
        ResetInput();
        State = LoginState.Stage1;
        _log.Info("Demo restarted.");
    }

    private void UpdateClock()
    {
        DateTime now = _clock.Now;
        ClockTime = now.ToString("HH:mm", UiCulture);
        ClockDate = now.ToString("dddd, d MMMM yyyy", UiCulture);
    }

    private void ClearErrorOnEdit()
    {
        if (State == LoginState.Stage1Error)
        {
            ErrorMessage = string.Empty;
            State = LoginState.Stage1;
        }
        else if (State == LoginState.Stage2Error)
        {
            ErrorMessage = string.Empty;
            State = LoginState.Stage2;
        }
    }

    private void ResetInput()
    {
        IsPasscodeRevealed = false;
        ClearPasscodeSilently();
    }

    private void ClearPasscodeSilently()
    {
        _suppressErrorClear = true;
        try
        {
            Passcode = string.Empty;
        }
        finally
        {
            _suppressErrorClear = false;
        }
    }

    private void RaiseStateDependents()
    {
        OnPropertyChanged(nameof(IsEntryVisible));
        OnPropertyChanged(nameof(IsSuccessVisible));
        OnPropertyChanged(nameof(IsErrorVisible));
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsInputEnabled));
        OnPropertyChanged(nameof(IsRevealEnabled));
        OnPropertyChanged(nameof(StageIndicator));
        OnPropertyChanged(nameof(StageTitle));
        OnPropertyChanged(nameof(StageHint));
        OnPropertyChanged(nameof(SubmitButtonText));
        SubmitCommand.RaiseCanExecuteChanged();
        RestartCommand.RaiseCanExecuteChanged();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _clockTimer.Stop();
        _verifyCts?.Cancel();
        _verifyCts?.Dispose();
        _lifetimeCts.Dispose();
    }
}
