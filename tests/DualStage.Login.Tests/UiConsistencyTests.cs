using System.Windows.Input;
using DualStage.Login.Models;
using DualStage.Login.ViewModels;
using Xunit;

namespace DualStage.Login.Tests;

public sealed class UiConsistencyTests
{
    private const string First = FakeAuthenticationService.FirstPasscode;
    private const string Second = FakeAuthenticationService.SecondPasscode;

    /// <summary>Snapshot of every public presentation value the view can bind to.</summary>
    private static Dictionary<string, string?> Snapshot(MainViewModel vm)
    {
        var result = new Dictionary<string, string?>();
        foreach (var property in typeof(MainViewModel).GetProperties(
                     System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            if (typeof(ICommand).IsAssignableFrom(property.PropertyType))
            {
                continue;
            }

            object? value = property.GetValue(vm);
            result[property.Name] = value switch
            {
                null => null,
                IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };
        }

        return result;
    }

    private static void AssertSamePresentation(Dictionary<string, string?> expected, Dictionary<string, string?> actual)
    {
        Assert.Equal(expected.Keys.OrderBy(k => k), actual.Keys.OrderBy(k => k));
        foreach (string key in expected.Keys)
        {
            Assert.True(expected[key] == actual[key], $"Presentation value '{key}' differs: '{expected[key]}' vs '{actual[key]}'.");
        }
    }

    [Fact]
    public async Task WaitingForFirstAndSecondVerification_LookIdentical()
    {
        using var first = new TestHarness();
        using var second = new TestHarness();

        first.Enter();
        second.Submit(First);
        await TestHarness.WaitUntilAsync(() => second.Engine.State == AuthenticationState.AwaitingSecondVerification);

        Assert.Equal(AuthenticationState.AwaitingFirstVerification, first.Engine.State);
        Assert.Equal(AuthenticationState.AwaitingSecondVerification, second.Engine.State);

        AssertSamePresentation(Snapshot(first.ViewModel), Snapshot(second.ViewModel));
    }

    [Fact]
    public async Task FailureAfterFirstAndSecondVerification_LookIdentical()
    {
        using var first = new TestHarness();
        using var second = new TestHarness();

        second.Submit(First);
        await TestHarness.WaitUntilAsync(() => second.Engine.State == AuthenticationState.AwaitingSecondVerification);

        first.Submit("wrong");
        await TestHarness.WaitUntilAsync(() => first.ViewModel.UiState == UiState.Error);

        second.Submit("wrong");
        await TestHarness.WaitUntilAsync(() => second.ViewModel.UiState == UiState.Error);

        AssertSamePresentation(Snapshot(first.ViewModel), Snapshot(second.ViewModel));
    }

    [Fact]
    public async Task VerifyingFirstAndSecond_LookIdentical()
    {
        var authA = new FakeAuthenticationService();
        authA.UseGate();
        using var first = new TestHarness(authA);
        first.Enter();

        first.ViewModel.Passcode = "x";
        first.ViewModel.SubmitCommand.Execute(null);
        await authA.Started;
        Assert.Equal(UiState.Checking, first.ViewModel.UiState);
        Assert.Equal(AuthenticationState.VerifyingFirst, first.Engine.State);
        Dictionary<string, string?> firstSnapshot = Snapshot(first.ViewModel);

        authA.ReleaseGate();
        await TestHarness.WaitUntilAsync(() => first.ViewModel.UiState == UiState.Error);

        var authB = new FakeAuthenticationService();
        using var second = new TestHarness(authB);

        second.Submit(First);
        await TestHarness.WaitUntilAsync(() => second.Engine.State == AuthenticationState.AwaitingSecondVerification);

        authB.UseGate();
        second.ViewModel.Passcode = "x";
        second.ViewModel.SubmitCommand.Execute(null);
        await authB.Started;
        Assert.Equal(UiState.Checking, second.ViewModel.UiState);
        Assert.Equal(AuthenticationState.VerifyingSecond, second.Engine.State);
        Dictionary<string, string?> secondSnapshot = Snapshot(second.ViewModel);

        AssertSamePresentation(firstSnapshot, secondSnapshot);

        authB.ReleaseGate();
        await TestHarness.WaitUntilAsync(() => second.ViewModel.UiState == UiState.Error);
    }

    [Fact]
    public async Task CompletedScreen_IsOnlyShownAfterSecondVerification()
    {
        using var h = new TestHarness();

        h.Submit(First);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.AwaitingSecondVerification);
        Assert.False(h.ViewModel.IsSuccessVisible);
        Assert.Equal(UiState.Ready, h.ViewModel.UiState);

        int completionRequests = 0;
        h.ViewModel.CompletionRequested += (_, _) => completionRequests++;

        h.Submit(Second);
        await TestHarness.WaitUntilAsync(() => h.Engine.State == AuthenticationState.Authenticated);
        Assert.True(h.ViewModel.IsSuccessVisible);
        Assert.Equal(UiState.Completed, h.ViewModel.UiState);
        Assert.Equal(1, completionRequests);
    }
}
