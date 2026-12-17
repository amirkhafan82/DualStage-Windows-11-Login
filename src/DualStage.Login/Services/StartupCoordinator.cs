namespace DualStage.Login.Services;

/// <summary>Result of a startup attempt.</summary>
public sealed record StartupResult<T>(bool Succeeded, T? Value) where T : class;

/// <summary>
/// Runs startup work and turns any failure into a logged, non-throwing result.
/// The gate is a normal user-mode app; a failed start must never change Windows state.
/// </summary>
public static class StartupCoordinator
{
    public static StartupResult<T> Run<T>(Func<T> factory, ILogService log) where T : class
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(log);

        try
        {
            return new StartupResult<T>(true, factory());
        }
        catch (Exception ex)
        {
            try
            {
                log.Error("Startup failed.", ex);
            }
            catch
            {
                // Logging must never hide the safe startup failure result.
            }

            return new StartupResult<T>(false, null);
        }
    }
}
