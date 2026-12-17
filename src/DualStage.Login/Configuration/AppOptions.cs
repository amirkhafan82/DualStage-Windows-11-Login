namespace DualStage.Login.Configuration;

/// <summary>Application settings loaded from appsettings.json.</summary>
public sealed class AppOptions
{
    public AuthenticationOptions Authentication { get; set; } = new();

    public UiOptions Ui { get; set; } = new();

    public static AppOptions CreateDefault() => new();
}

/// <summary>Demonstration credentials only. Never real Windows credentials.</summary>
public sealed class AuthenticationOptions
{
    public const string DefaultStage1Passcode = "Dual-1111";
    public const string DefaultStage2Passcode = "Stage-2222";
    public const int DefaultSimulatedDelayMs = 350;
    public const int MaxSimulatedDelayMs = 5000;

    public string Stage1Passcode { get; set; } = DefaultStage1Passcode;

    public string Stage2Passcode { get; set; } = DefaultStage2Passcode;

    public int SimulatedDelayMs { get; set; } = DefaultSimulatedDelayMs;
}

public sealed class UiOptions
{
    public const string DefaultDisplayName = "Demo User";

    public string DisplayName { get; set; } = DefaultDisplayName;
}
