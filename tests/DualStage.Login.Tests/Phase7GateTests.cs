using System.IO;
using System.Text.Json;
using DualStage.Login.Configuration;
using DualStage.Login.Models;
using DualStage.Login.Services;
using DualStage.Login.ViewModels;
using Xunit;

namespace DualStage.Login.Tests;

public sealed class Phase7GateTests
{
    private const string First = FakeAuthenticationService.FirstPasscode;
    private const string Second = FakeAuthenticationService.SecondPasscode;

    [Fact]
    public void Startup_ShowsClickToEnterWelcomeScreen_NotThePasscodeField()
    {
        using var h = new TestHarness();

        Assert.Equal(UiState.Welcome, h.ViewModel.UiState);
        Assert.True(h.ViewModel.IsWelcomeVisible);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.False(h.ViewModel.IsInputEnabled);
        Assert.False(h.ViewModel.SubmitCommand.CanExecute(null));
        Assert.True(h.ViewModel.EnterCommand.CanExecute(null));
        Assert.Equal(AuthenticationState.AwaitingFirstVerification, h.Engine.State);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
    }

    [Fact]
    public void ClickToEnter_OpensThePasscodeField()
    {
        using var h = new TestHarness();

        h.ViewModel.EnterCommand.Execute(null);

        Assert.Equal(UiState.Ready, h.ViewModel.UiState);
        Assert.False(h.ViewModel.IsWelcomeVisible);
        Assert.True(h.ViewModel.IsEntryVisible);
        Assert.True(h.ViewModel.IsInputEnabled);
        Assert.True(h.ViewModel.SubmitCommand.CanExecute(null));
        Assert.False(h.ViewModel.EnterCommand.CanExecute(null));
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.Contains("Sign-in action selected.", h.Log.Messages);
    }

    [Fact]
    public void ClickToEnter_IsIgnoredAfterEntryIsOpen()
    {
        using var h = new TestHarness();

        h.ViewModel.EnterCommand.Execute(null);
        h.ViewModel.EnterCommand.Execute(null);
        h.ViewModel.EnterCommand.Execute(null);

        Assert.Equal(UiState.Ready, h.ViewModel.UiState);
        Assert.Equal(1, h.Log.Messages.Count(m => m == "Sign-in action selected."));
    }

    [Fact]
    public async Task IncorrectPasscodeAfterEntry_StaysOnEntry_AndNeverReturnsToWelcome()
    {
        using var h = new TestHarness();
        h.Enter();

        h.Submit("wrong");
        await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Error);

        Assert.True(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsWelcomeVisible);

        h.ViewModel.Passcode = "a";
        Assert.Equal(UiState.Ready, h.ViewModel.UiState);
        Assert.True(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsWelcomeVisible);
    }

    [Fact]
    public async Task CorrectFlow_RaisesCompletionRequestedOnce_AndHidesEntry()
    {
        using var h = new TestHarness();
        int completionRequests = 0;
        h.ViewModel.CompletionRequested += (_, _) => completionRequests++;

        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);
        Assert.Equal(0, completionRequests);
        Assert.True(h.ViewModel.IsEntryVisible);

        h.Submit(Second);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Authenticated);

        Assert.Equal(1, completionRequests);
        Assert.Equal(UiState.Completed, h.ViewModel.UiState);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsWelcomeVisible);
        Assert.True(h.ViewModel.IsSuccessVisible);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.SubmitCommand.CanExecute(null));
    }

    [Fact]
    public void ExitFromWelcome_ClearsState_AndRaisesExitRequest()
    {
        using var h = new TestHarness();
        int exitRequests = 0;
        h.ViewModel.ExitRequested += (_, _) => exitRequests++;

        h.ViewModel.ExitCommand.Execute(null);

        Assert.Equal(1, exitRequests);
        Assert.False(h.ViewModel.IsWelcomeVisible);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsSuccessVisible);
        h.ViewModel.RequestExit();
        Assert.Equal(1, exitRequests);
    }

    [Fact]
    public void StartupFailure_IsLogged_AndDoesNotThrow()
    {
        var log = new FakeLogService();

        StartupResult<MainViewModel> result = StartupCoordinator.Run<MainViewModel>(
            () => throw new InvalidOperationException("startup failure for test"),
            log);

        Assert.False(result.Succeeded);
        Assert.Null(result.Value);
        Assert.Contains(log.Messages, m => m.Contains("Startup failed.", StringComparison.Ordinal));
    }

    [Fact]
    public void StartupSuccess_ReturnsTheCreatedValue()
    {
        var log = new FakeLogService();

        StartupResult<string> result = StartupCoordinator.Run(() => "gate window", log);

        Assert.True(result.Succeeded);
        Assert.Equal("gate window", result.Value);
        Assert.Empty(log.Messages);
    }

    [Fact]
    public void ConfigurationLoader_MissingFile_UsesDemoDefaults()
    {
        using var dir = new TempDirectory();
        var log = new FakeLogService();

        AppOptions options = new ConfigurationLoader(log, dir.Path).Load();

        Assert.Equal(AuthenticationOptions.DefaultStage1Passcode, options.Authentication.Stage1Passcode);
        Assert.Equal(AuthenticationOptions.DefaultStage2Passcode, options.Authentication.Stage2Passcode);
        Assert.Equal(UiOptions.DefaultDisplayName, options.Ui.DisplayName);
        Assert.Contains(log.Messages, m => m.Contains("Configuration file not found", StringComparison.Ordinal));
    }

    [Fact]
    public void ConfigurationLoader_InvalidJson_UsesDemoDefaults()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "appsettings.json"), "{ not valid json");
        var log = new FakeLogService();

        AppOptions options = new ConfigurationLoader(log, dir.Path).Load();

        Assert.Equal(AuthenticationOptions.DefaultStage1Passcode, options.Authentication.Stage1Passcode);
        Assert.Equal(AuthenticationOptions.DefaultStage2Passcode, options.Authentication.Stage2Passcode);
        Assert.Contains(log.Messages, m => m.Contains("Configuration could not be loaded", StringComparison.Ordinal));
    }

    [Fact]
    public void ConfigurationLoader_EmptyValuesAndOutOfRangeDelay_AreNormalized()
    {
        using var dir = new TempDirectory();
        string json = JsonSerializer.Serialize(new
        {
            Authentication = new
            {
                Stage1Passcode = " ",
                Stage2Passcode = "",
                SimulatedDelayMs = 999999,
            },
            Ui = new { DisplayName = "" },
        });
        File.WriteAllText(Path.Combine(dir.Path, "appsettings.json"), json);
        var log = new FakeLogService();

        AppOptions options = new ConfigurationLoader(log, dir.Path).Load();

        Assert.Equal(AuthenticationOptions.DefaultStage1Passcode, options.Authentication.Stage1Passcode);
        Assert.Equal(AuthenticationOptions.DefaultStage2Passcode, options.Authentication.Stage2Passcode);
        Assert.Equal(AuthenticationOptions.MaxSimulatedDelayMs, options.Authentication.SimulatedDelayMs);
        Assert.Equal(UiOptions.DefaultDisplayName, options.Ui.DisplayName);
    }

    [Fact]
    public async Task ForcedTermination_LeavesNoResidualState_AndNewSessionStartsAtWelcome()
    {
        // Simulate a forced termination: the process is ended mid-verification without
        // calling the graceful exit path. Nothing must remain locked or half-open.
        var auth = new FakeAuthenticationService();
        auth.UseGate();
        var first = new TestHarness(auth);
        first.Enter();
        first.ViewModel.Passcode = First;
        first.ViewModel.SubmitCommand.Execute(null);
        await auth.Started;
        Assert.Equal(UiState.Checking, first.ViewModel.UiState);

        first.ViewModel.Dispose();
        auth.ReleaseGate();

        // A new launch (as after Task Manager ends the process) starts cleanly at Welcome.
        using var second = new TestHarness();
        int completionRequests = 0;
        second.ViewModel.CompletionRequested += (_, _) => completionRequests++;

        Assert.Equal(UiState.Welcome, second.ViewModel.UiState);
        Assert.True(second.ViewModel.IsWelcomeVisible);
        Assert.Equal(string.Empty, second.ViewModel.Passcode);
        Assert.False(second.ViewModel.SubmitCommand.CanExecute(null));

        second.Submit(First);
        await TestHarness.WaitUntilAsync(() => second.Engine.State == AuthenticationState.AwaitingSecondVerification);
        second.Submit(Second);
        await TestHarness.WaitUntilAsync(() => second.Engine.State == AuthenticationState.Authenticated);

        Assert.Equal(1, completionRequests);
        Assert.Equal(UiState.Completed, second.ViewModel.UiState);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DualStageTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, recursive: true);
            }
            catch
            {
                // Temp cleanup is best effort.
            }
        }
    }
}
