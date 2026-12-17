using DualStage.Login.Configuration;
using DualStage.Login.Models;
using DualStage.Login.Services;
using DualStage.Login.ViewModels;

namespace DualStage.Login.Tests;

internal sealed class FakeLogService : ILogService
{
    public List<string> Messages { get; } = new();

    public void Info(string message) => Messages.Add(message);

    public void Warn(string message) => Messages.Add(message);

    public void Error(string message, Exception? exception = null) => Messages.Add(message);
}

internal sealed class FixedClockService : IClockService
{
    public DateTime Now { get; } = new(2026, 12, 17, 15, 42, 0, DateTimeKind.Local);
}

internal sealed class RecordingErrorHandler : IErrorHandler
{
    public List<string> Reports { get; } = new();

    public void Report(Exception exception, string context) => Reports.Add($"{context}: {exception.Message}");
}

internal sealed class FakeExitService : IAppExitService
{
    public bool ExitCalled { get; private set; }

    public void Exit() => ExitCalled = true;
}

/// <summary>Controllable authentication service for deterministic tests.</summary>
internal sealed class FakeAuthenticationService : IAuthenticationService
{
    public const string FirstPasscode = "Dual-1111";
    public const string SecondPasscode = "Stage-2222";

    private TaskCompletionSource<bool>? _gate;
    private TaskCompletionSource<bool> _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int CallCount { get; private set; }

    public Task Started => _started.Task;

    public void UseGate()
    {
        _started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void ReleaseGate() => _gate?.TrySetResult(true);

    public async Task<AuthResult> VerifyAsync(LoginStage stage, string passcode, CancellationToken cancellationToken)
    {
        CallCount++;
        _started.TrySetResult(true);

        TaskCompletionSource<bool>? gate = _gate;
        if (gate is not null)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        string expected = stage == LoginStage.First ? FirstPasscode : SecondPasscode;
        return passcode == expected ? AuthResult.Success(stage) : AuthResult.Failure(stage);
    }
}

internal sealed class FakeMonitorService : IMonitorService
{
    private readonly MonitorBounds _bounds;

    public FakeMonitorService(MonitorBounds bounds)
    {
        _bounds = bounds;
    }

    public MonitorBounds GetBoundsForCursorMonitor() => _bounds;
}

internal sealed class TestHarness : IDisposable
{
    public TestHarness(IAuthenticationService? auth = null)
    {
        Auth = auth ?? new FakeAuthenticationService();
        Engine = new AuthenticationEngine(Auth);
        var options = new AppOptions();
        ViewModel = new MainViewModel(
            options,
            Engine,
            new FixedClockService(),
            new FakeExitService(),
            ErrorHandler,
            Log);
    }

    public IAuthenticationService Auth { get; }

    public AuthenticationEngine Engine { get; }

    public FakeLogService Log { get; } = new();

    public RecordingErrorHandler ErrorHandler { get; } = new();

    public MainViewModel ViewModel { get; }

    public void Enter()
    {
        if (ViewModel.UiState == UiState.Welcome)
        {
            ViewModel.EnterCommand.Execute(null);
        }
    }

    public void Submit(string passcode)
    {
        Enter();
        ViewModel.Passcode = passcode;
        ViewModel.SubmitCommand.Execute(null);
    }

    public static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Condition was not reached in time.");
            }

            await Task.Delay(10);
        }
    }

    public void Dispose() => ViewModel.Dispose();
}
