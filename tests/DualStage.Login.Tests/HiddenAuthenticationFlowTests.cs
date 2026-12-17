using DualStage.Login.Configuration;
using DualStage.Login.Models;
using DualStage.Login.Services;
using DualStage.Login.ViewModels;
using Xunit;

namespace DualStage.Login.Tests;

public sealed class HiddenAuthenticationFlowTests
{
    private const string First = FakeAuthenticationService.FirstPasscode;
    private const string Second = FakeAuthenticationService.SecondPasscode;

    [Fact]
    public async Task IncorrectFirstPasscode_ShowsGenericError_ClearsInput_AndKeepsFirstStep()
    {
        using var h = new TestHarness();

        h.Submit("wrong-passcode");

        await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Error);

        Assert.Equal("Incorrect password. Please try again.", h.ViewModel.ErrorMessage);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.Equal(AuthenticationState.Failed, h.Engine.State);
        Assert.True(h.ViewModel.IsErrorVisible);
        Assert.False(h.ViewModel.IsSuccessVisible);

        // Editing the field clears the error without changing the screen.
        h.ViewModel.Passcode = "a";
        Assert.Equal(string.Empty, h.ViewModel.ErrorMessage);
        Assert.Equal(UiState.Ready, h.ViewModel.UiState);
        Assert.Equal(AuthenticationState.AwaitingFirstVerification, h.Engine.State);
    }

    [Fact]
    public async Task CorrectFirstPasscode_HidesTransition_ClearsInput_AndAdvancesInternally()
    {
        using var h = new TestHarness();

        h.Submit(First);

        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);

        Assert.Equal(UiState.Ready, h.ViewModel.UiState);
        Assert.Equal(string.Empty, h.ViewModel.ErrorMessage);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.True(h.ViewModel.IsEntryVisible);
        Assert.Equal("Sign in", h.ViewModel.SubmitButtonText);
    }

    [Fact]
    public async Task IncorrectSecondPasscode_ShowsSameGenericError_AndKeepsSecondStep()
    {
        using var h = new TestHarness();

        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);

        h.Submit("wrong-again");
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Failed);

        Assert.Equal("Incorrect password. Please try again.", h.ViewModel.ErrorMessage);
        Assert.Equal(UiState.Error, h.ViewModel.UiState);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.IsSuccessVisible);

        // A retry must still be checked against the second step, not the first.
        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Failed);
        Assert.False(h.ViewModel.IsSuccessVisible);

        h.Submit(Second);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Authenticated);
        Assert.Equal(UiState.Completed, h.ViewModel.UiState);
    }

    [Fact]
    public async Task CorrectFirstAndSecondPasscodes_CompletesAndRequestsClose()
    {
        using var h = new TestHarness();
        int completionRequests = 0;
        h.ViewModel.CompletionRequested += (_, _) => completionRequests++;

        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);
        Assert.Equal(0, completionRequests);

        h.Submit(Second);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Authenticated);

        Assert.Equal(UiState.Completed, h.ViewModel.UiState);
        Assert.True(h.ViewModel.IsSuccessVisible);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsWelcomeVisible);
        Assert.Equal(string.Empty, h.ViewModel.ErrorMessage);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.Equal(1, completionRequests);
    }

    [Fact]
    public async Task RepeatedIncorrectAttempts_AlwaysShowSameMessage_AndRetrySameStep()
    {
        using var h = new TestHarness();

        for (int i = 0; i < 4; i++)
        {
            h.Submit($"wrong-{i}");
            await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Error);
            Assert.Equal("Incorrect password. Please try again.", h.ViewModel.ErrorMessage);
            Assert.Equal(AuthenticationState.Failed, h.Engine.State);

            // Clear the error by editing, then submit again.
            h.ViewModel.Passcode = "x";
            Assert.Equal(AuthenticationState.AwaitingFirstVerification, h.Engine.State);
        }

        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);
        Assert.False(h.ViewModel.IsSuccessVisible);
    }

    [Fact]
    public async Task RapidRepeatedSubmissions_RunOnlyOneVerification()
    {
        var auth = new FakeAuthenticationService();
        auth.UseGate();
        using var h = new TestHarness(auth);
        h.Enter();

        h.ViewModel.Passcode = First;
        h.ViewModel.SubmitCommand.Execute(null);

        await auth.Started;

        Assert.Equal(UiState.Checking, h.ViewModel.UiState);
        Assert.Equal("Checking…", h.ViewModel.SubmitButtonText);
        Assert.False(h.ViewModel.IsInputEnabled);
        Assert.False(h.ViewModel.SubmitCommand.CanExecute(null));

        // Extra attempts while the first check is still running must be ignored.
        h.ViewModel.SubmitCommand.Execute(null);
        h.ViewModel.SubmitCommand.Execute(null);
        Assert.Equal(1, auth.CallCount);

        auth.ReleaseGate();
        await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Ready);
        Assert.Equal(1, auth.CallCount);
        Assert.Equal(AuthenticationState.AwaitingSecondVerification, h.Engine.State);

        // A new submission after completion is allowed.
        h.Submit(Second);
        await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Completed);
        Assert.Equal(2, auth.CallCount);
    }

    [Fact]
    public async Task PasscodeFieldsAndRevealState_ClearAfterEverySubmission()
    {
        using var h = new TestHarness();
        h.Enter();

        h.ViewModel.Passcode = "wrong";
        h.ViewModel.IsPasscodeRevealed = true;
        h.ViewModel.SubmitCommand.Execute(null);
        await TestHarness.WaitUntilAsync(() => h.ViewModel.UiState == UiState.Error);

        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.IsPasscodeRevealed);

        h.ViewModel.Passcode = First;
        h.ViewModel.IsPasscodeRevealed = true;
        h.ViewModel.SubmitCommand.Execute(null);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);

        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.IsPasscodeRevealed);
    }

    [Fact]
    public async Task EmptySubmission_ShowsPrompt_AndDoesNotCallAuthentication()
    {
        using var h = new TestHarness();

        h.Submit(string.Empty);

        Assert.Equal("Enter your passcode.", h.ViewModel.ErrorMessage);
        Assert.Equal(0, ((FakeAuthenticationService)h.Auth).CallCount);
        Assert.Equal(AuthenticationState.AwaitingFirstVerification, h.Engine.State);
    }

    [Fact]
    public async Task ExitDuringVerification_CancelsWork_ClearsFields_AndNeverShowsSuccess()
    {
        var auth = new FakeAuthenticationService();
        auth.UseGate();
        using var h = new TestHarness(auth);
        h.Enter();

        h.ViewModel.Passcode = First;
        h.ViewModel.SubmitCommand.Execute(null);
        await auth.Started;
        Assert.Equal(UiState.Checking, h.ViewModel.UiState);

        h.ViewModel.PrepareExit();

        Assert.Equal(AuthenticationState.Exiting, h.Engine.State);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);

        auth.ReleaseGate();
        await Task.Delay(80);

        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.Equal(AuthenticationState.Exiting, h.Engine.State);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
    }

    [Fact]
    public async Task EmergencyExitCommand_RaisesExitRequest_ClearsFields_AndStopsInput()
    {
        using var h = new TestHarness();
        int exitRequests = 0;
        h.ViewModel.ExitRequested += (_, _) => exitRequests++;

        h.ViewModel.Passcode = "secret";
        h.ViewModel.ExitCommand.Execute(null);

        Assert.Equal(1, exitRequests);
        Assert.Equal(string.Empty, h.ViewModel.Passcode);
        Assert.False(h.ViewModel.IsWelcomeVisible);
        Assert.False(h.ViewModel.IsEntryVisible);
        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.False(h.ViewModel.SubmitCommand.CanExecute(null));

        // Repeated exit requests are ignored.
        h.ViewModel.RequestExit();
        Assert.Equal(1, exitRequests);

        await Task.CompletedTask;
    }

    [Fact]
    public void HotkeyService_DisposeWithoutAttach_IsSafe()
    {
        using var hotkey = new HotkeyService(new FakeLogService());
        hotkey.Dispose();
        hotkey.Dispose();
    }

    [Fact]
    public async Task NoInternalStageInformation_LeaksIntoMessagesOrLogs()
    {
        var log = new FakeLogService();
        var options = new AppOptions();
        options.Authentication.SimulatedDelayMs = 0;
        var service = new DemoAuthenticationService(options.Authentication, log);
        var engine = new AuthenticationEngine(service);
        using var vm = new MainViewModel(
            options,
            engine,
            new FixedClockService(),
            new FakeExitService(),
            new RecordingErrorHandler(),
            log);

        vm.EnterCommand.Execute(null);
        vm.Passcode = "wrong-first";
        vm.SubmitCommand.Execute(null);
        string firstError = vm.ErrorMessage;

        vm.Passcode = options.Authentication.Stage1Passcode;
        vm.SubmitCommand.Execute(null);
        string afterFirstSuccess = vm.ErrorMessage;

        vm.Passcode = "wrong-second";
        vm.SubmitCommand.Execute(null);
        string secondError = vm.ErrorMessage;

        vm.Passcode = options.Authentication.Stage2Passcode;
        vm.SubmitCommand.Execute(null);
        string afterSecondSuccess = vm.ErrorMessage;

        Assert.Equal("Incorrect password. Please try again.", firstError);
        Assert.Equal("Incorrect password. Please try again.", secondError);
        Assert.Equal(firstError, secondError);
        Assert.Equal(afterFirstSuccess, afterSecondSuccess);
        Assert.Equal(UiState.Completed, vm.UiState);

        string[] forbidden = { "stage", "first", "second", "step", "match", "close", "both", "passcode", "passcodes" };
        foreach (string message in log.Messages)
        {
            Assert.DoesNotContain(forbidden, word => message.Contains(word, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(options.Authentication.Stage1Passcode, message);
            Assert.DoesNotContain(options.Authentication.Stage2Passcode, message);
            Assert.DoesNotContain("wrong-first", message);
            Assert.DoesNotContain("wrong-second", message);
        }

        await Task.CompletedTask;
    }

    [Fact]
    public void ViewModel_PublicSurface_ExposesNoInternalAuthenticationState()
    {
        using var h = new TestHarness();

        Type vmType = typeof(MainViewModel);
        string[] forbidden = { "stage", "first", "second", "verify", "verifying", "step" };

        foreach (var property in vmType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            Assert.DoesNotContain(forbidden, word => property.Name.Contains(word, StringComparison.OrdinalIgnoreCase));
            Assert.NotEqual(typeof(AuthenticationState), property.PropertyType);
            Assert.NotEqual(typeof(LoginStage), property.PropertyType);
        }

        // UiState is the only state type the view can observe.
        Assert.Equal(typeof(UiState), vmType.GetProperty("UiState")!.PropertyType);
        Assert.Null(vmType.GetProperty("State"));
    }
}
