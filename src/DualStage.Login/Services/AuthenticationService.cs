using System.Security.Cryptography;
using System.Text;
using DualStage.Login.Configuration;
using DualStage.Login.Models;

namespace DualStage.Login.Services;

/// <summary>
/// Demonstration passcode check. This is NOT Windows authentication and never
/// contacts Windows, LSA or the Microsoft Account service.
/// </summary>
public interface IAuthenticationService
{
    Task<AuthResult> VerifyAsync(LoginStage stage, string passcode, CancellationToken cancellationToken);
}

public sealed class DemoAuthenticationService : IAuthenticationService
{
    private readonly AuthenticationOptions _options;
    private readonly ILogService _log;

    public DemoAuthenticationService(AuthenticationOptions options, ILogService log)
    {
        _options = options;
        _log = log;
    }

    public async Task<AuthResult> VerifyAsync(LoginStage stage, string passcode, CancellationToken cancellationToken)
    {
        if (stage is not (LoginStage.First or LoginStage.Second))
        {
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unsupported login stage.");
        }

        // Simulated verification delay. Keeps the UI responsive because the caller awaits.
        if (_options.SimulatedDelayMs > 0)
        {
            await Task.Delay(_options.SimulatedDelayMs, cancellationToken).ConfigureAwait(false);
        }

        string expected = stage == LoginStage.First ? _options.Stage1Passcode : _options.Stage2Passcode;
        bool match = FixedTimeEquals(passcode, expected);

        // Never log the passcode, the stage, or whether this step matched. Result details
        // must not leak through logs.
        _log.Info("Demo verification completed.");

        return match ? AuthResult.Success(stage) : AuthResult.Failure(stage);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        byte[] leftBytes = Encoding.UTF8.GetBytes(left);
        byte[] rightBytes = Encoding.UTF8.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
