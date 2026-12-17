namespace DualStage.Login.Models;

/// <summary>The two passcode stages of the demonstration flow.</summary>
public enum LoginStage
{
    First = 1,
    Second = 2,
}

/// <summary>Explicit states of the prototype state machine.</summary>
public enum LoginState
{
    Stage1,
    Verifying1,
    Stage1Error,
    Stage2,
    Verifying2,
    Stage2Error,
    Success,
    Exiting,
}

/// <summary>Result of a demonstration passcode check.</summary>
public sealed record AuthResult(bool Succeeded, LoginStage Stage)
{
    public static AuthResult Success(LoginStage stage) => new(true, stage);

    public static AuthResult Failure(LoginStage stage) => new(false, stage);
}
