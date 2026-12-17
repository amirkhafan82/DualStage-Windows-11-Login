namespace DualStage.Login.Models;

/// <summary>The two internal passcode stages of the demonstration flow.</summary>
public enum LoginStage
{
    First = 1,
    Second = 2,
}

/// <summary>Result of a demonstration passcode check. Internal use only.</summary>
public sealed record AuthResult(bool Succeeded, LoginStage Stage)
{
    public static AuthResult Success(LoginStage stage) => new(true, stage);

    public static AuthResult Failure(LoginStage stage) => new(false, stage);
}
