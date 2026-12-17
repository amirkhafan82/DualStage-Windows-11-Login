namespace DualStage.Login.Services;

/// <summary>Last-chance reporting for unexpected errors. Details go to the log only.</summary>
public interface IErrorHandler
{
    void Report(Exception exception, string context);
}

public sealed class ErrorHandler : IErrorHandler
{
    public const string GenericUserMessage = "Something went wrong. Please try again.";

    private readonly ILogService _log;

    public ErrorHandler(ILogService log)
    {
        _log = log;
    }

    public void Report(Exception exception, string context)
    {
        _log.Error($"Unexpected error in {context}: {exception.Message}", exception);
    }
}
