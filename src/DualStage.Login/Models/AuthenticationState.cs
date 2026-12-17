namespace DualStage.Login.Models;

/// <summary>
/// Internal authentication flow states. These values describe hidden verification
/// progress and must never be exposed to the view, logs, tooltips or accessibility text.
/// </summary>
public enum AuthenticationState
{
    AwaitingFirstVerification,
    VerifyingFirst,
    AwaitingSecondVerification,
    VerifyingSecond,
    Authenticated,
    Failed,
    Exiting,
}

/// <summary>Presentation states. The view binds only to these values.</summary>
public enum UiState
{
    Welcome,
    Ready,
    Checking,
    Error,
    Completed,
}
