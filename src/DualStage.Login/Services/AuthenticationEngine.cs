using DualStage.Login.Models;

namespace DualStage.Login.Services;

/// <summary>
/// Hidden two-step verification flow. Keeps the internal authentication state and
/// decides which step to verify next. Presentation code never sees step details.
/// </summary>
public interface IAuthenticationEngine
{
    AuthenticationState State { get; }

    /// <summary>True when the engine can accept a new passcode attempt.</summary>
    bool IsAwaitingInput { get; }

    Task<AuthResult> VerifyAsync(string passcode, CancellationToken cancellationToken);

    /// <summary>Moves a running verification to the failed state after an unexpected error.</summary>
    void MarkFailed();

    /// <summary>Returns from a failed attempt to the waiting state for the same step.</summary>
    void AcknowledgeFailure();

    void Reset();

    void BeginExit();
}

public sealed class AuthenticationEngine : IAuthenticationEngine
{
    private readonly IAuthenticationService _auth;
    private LoginStage _activeStage = LoginStage.First;
    private AuthenticationState _state = AuthenticationState.AwaitingFirstVerification;

    public AuthenticationEngine(IAuthenticationService auth)
    {
        _auth = auth;
    }

    public AuthenticationState State => _state;

    public bool IsAwaitingInput => _state is AuthenticationState.AwaitingFirstVerification
        or AuthenticationState.AwaitingSecondVerification
        or AuthenticationState.Failed;

    public async Task<AuthResult> VerifyAsync(string passcode, CancellationToken cancellationToken)
    {
        LoginStage stage = _state switch
        {
            AuthenticationState.AwaitingFirstVerification => LoginStage.First,
            AuthenticationState.AwaitingSecondVerification => LoginStage.Second,
            AuthenticationState.Failed => _activeStage,
            _ => throw new InvalidOperationException("Verification is not expected in the current state."),
        };

        _activeStage = stage;
        _state = stage == LoginStage.First
            ? AuthenticationState.VerifyingFirst
            : AuthenticationState.VerifyingSecond;

        AuthResult result = await _auth.VerifyAsync(stage, passcode, cancellationToken).ConfigureAwait(true);

        if (result.Succeeded)
        {
            if (stage == LoginStage.First)
            {
                _activeStage = LoginStage.Second;
                _state = AuthenticationState.AwaitingSecondVerification;
            }
            else
            {
                _state = AuthenticationState.Authenticated;
            }
        }
        else
        {
            _activeStage = stage;
            _state = AuthenticationState.Failed;
        }

        return result;
    }

    public void MarkFailed()
    {
        if (_state is AuthenticationState.VerifyingFirst or AuthenticationState.VerifyingSecond)
        {
            _state = AuthenticationState.Failed;
        }
    }

    public void AcknowledgeFailure()
    {
        if (_state == AuthenticationState.Failed)
        {
            _state = _activeStage == LoginStage.First
                ? AuthenticationState.AwaitingFirstVerification
                : AuthenticationState.AwaitingSecondVerification;
        }
    }

    public void Reset()
    {
        _activeStage = LoginStage.First;
        _state = AuthenticationState.AwaitingFirstVerification;
    }

    public void BeginExit()
    {
        _state = AuthenticationState.Exiting;
    }
}
