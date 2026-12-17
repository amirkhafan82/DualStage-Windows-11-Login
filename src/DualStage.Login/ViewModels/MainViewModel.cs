using System.Globalization;
using System.Windows.Threading;
using DualStage.Login.Configuration;
using DualStage.Login.Models;
using DualStage.Login.Services;

namespace DualStage.Login.ViewModels;

/// <summary>
/// Owns the presentation state of the gate window. Views bind only to <see cref="UiState"/>
/// and presentation properties. Internal authentication states stay inside
/// <see cref="IAuthenticationEngine"/> and are never exposed to the view.
/// </summary>
public sealed class MainViewModel : ObservableObject, IDisposable
{
    public const string EmptyPasscodeMessage = "Enter your passcode.";
    public const string GenericErrorMessage = "Incorrect password. Please try again.";

    private static readonly CultureInfo UiCulture = CultureInfo.GetCultureInfo("en-US");

    private readonly IAuthenticationEngine _engine;
    private readonly IClockService _clock;
    private readonly IAppExitService _exitService;
    private readonly IErrorHandler _errorHandler;
    private readonly ILogService _log;
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly DispatcherTimer _clockTimer;

    private CancellationTokenSource? _verifyCts;
    private UiState _uiState = UiState.Welcome;
    private bool _hasOpenedEntry;
    private bool _isExiting;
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
        IAuthenticationEngine engine,
        IClockService clock,
        IAppExitService exitService,
        IErrorHandler errorHandler,
        ILogService log)
    {
        _engine = engine;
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

        EnterCommand = new RelayCommand(OpenEntry, () => UiState == UiState.Welcome && !_isExiting);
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

    /// <summary>Raised after the second hidden check succeeds and the gate can close.</summary>
    public event EventHandler? CompletionRequested;

    public string DisplayName { get; }

    public string Disclaimer => "Visual gate only — Windows authentication is unchanged";

    public AsyncRelayCommand SubmitCommand { get; }

    public RelayCommand EnterCommand { get; }

    public RelayCommand ExitCommand { get; }

    public RelayCommand ToggleRevealCommand { get; }

    /// <summary>Presentation state. This is the only state the view observes.</summary>
    public UiState UiState
    {
        get => _uiState;
        private set
        {
            if (_uiState == value)
            {
                return;
            }

            _uiState = value;
            OnPropertyChanged();
            RaiseUiDependents();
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

    /// <summary>Click-to-enter screen shown first, before any passcode field.</summary>
    public bool IsWelcomeVisible => !_isExiting && UiState == UiState.Welcome;

    public bool IsEntryVisible => !_isExiting && UiState is UiState.Ready or UiState.Checking or UiState.Error;

    public bool IsSuccessVisible => !_isExiting && UiState == UiState.Completed;

    public bool IsErrorVisible => IsEntryVisible && !string.IsNullOrEmpty(ErrorMessage);

    public bool IsBusy => UiState == UiState.Checking;

    public bool IsInputEnabled => IsEntryVisible && !IsBusy;

    public bool IsRevealEnabled => IsInputEnabled;

    public string SubmitButtonText => UiState == UiState.Checking ? "Checking…" : "Sign in";

    /// <summary>Clears buffers and cancels pending work. Safe to call more than once.</summary>
    public void PrepareExit()
    {
        _isExiting = true;
        _engine.BeginExit();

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
        UpdateUiState();
    }

    public void RequestExit()
    {
        if (_isExiting)
        {
            return;
        }

        _log.Info("Exit requested by user.");
        PrepareExit();
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OpenEntry()
    {
        if (_isExiting || UiState != UiState.Welcome || !_engine.IsAwaitingInput)
        {
            return;
        }

        _hasOpenedEntry = true;
        ErrorMessage = string.Empty;
        UpdateUiState();
        _log.Info("Sign-in action selected.");
    }

    private async Task SubmitAsync()
    {
        if (_isExiting || !_hasOpenedEntry || !_engine.IsAwaitingInput)
        {
            return;
        }

        string code = Passcode;
        if (string.IsNullOrEmpty(code))
        {
            ErrorMessage = EmptyPasscodeMessage;
            return;
        }

        _verifyCts?.Dispose();
        _verifyCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
        CancellationToken token = _verifyCts.Token;

        ErrorMessage = string.Empty;

        Task<AuthResult> verifyTask;
        try
        {
            verifyTask = _engine.VerifyAsync(code, token);
        }
        catch (Exception ex)
        {
            HandleVerificationError(ex);
            return;
        }

        UpdateUiState();

        AuthResult result;
        try
        {
            result = await verifyTask;
        }
        catch (OperationCanceledException)
        {
            UpdateUiState();
            return;
        }
        catch (Exception ex)
        {
            HandleVerificationError(ex);
            return;
        }

        if (_isExiting)
        {
            return;
        }

        // One generic failure message for every failed verification. The result stage is
        // internal only and is never used to choose wording, layout or animation.
        ResetInput();
        ErrorMessage = result.Succeeded ? string.Empty : GenericErrorMessage;

        UpdateUiState();

        if (result.Succeeded && _engine.State == AuthenticationState.Authenticated)
        {
            _log.Info("Sign-in action completed.");
            CompletionRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HandleVerificationError(Exception ex)
    {
        _errorHandler.Report(ex, "authentication service");
        if (_isExiting)
        {
            return;
        }

        IsPasscodeRevealed = false;
        ClearPasscodeSilently();
        _engine.MarkFailed();
        ErrorMessage = ErrorHandler.GenericUserMessage;
        UpdateUiState();
    }

    private void UpdateClock()
    {
        DateTime now = _clock.Now;
        ClockTime = now.ToString("HH:mm", UiCulture);
        ClockDate = now.ToString("dddd, d MMMM yyyy", UiCulture);
    }

    private void ClearErrorOnEdit()
    {
        if (_engine.State == AuthenticationState.Failed)
        {
            ErrorMessage = string.Empty;
            _engine.AcknowledgeFailure();
            UpdateUiState();
        }
    }

    private void UpdateUiState()
    {
        UiState mapped = _isExiting ? UiState.Ready : _engine.State switch
        {
            AuthenticationState.Authenticated => UiState.Completed,
            AuthenticationState.Failed => UiState.Error,
            AuthenticationState.VerifyingFirst or AuthenticationState.VerifyingSecond => UiState.Checking,
            _ => _hasOpenedEntry ? UiState.Ready : UiState.Welcome,
        };

        UiState = mapped;

        // Exit and engine changes can keep the same presentation state but still change
        // the visibility of the entry area, so refresh the dependent properties.
        RaiseUiDependents();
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

    private void RaiseUiDependents()
    {
        OnPropertyChanged(nameof(IsWelcomeVisible));
        OnPropertyChanged(nameof(IsEntryVisible));
        OnPropertyChanged(nameof(IsSuccessVisible));
        OnPropertyChanged(nameof(IsErrorVisible));
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsInputEnabled));
        OnPropertyChanged(nameof(IsRevealEnabled));
        OnPropertyChanged(nameof(SubmitButtonText));
        SubmitCommand.RaiseCanExecuteChanged();
        EnterCommand.RaiseCanExecuteChanged();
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
