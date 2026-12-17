namespace DualStage.Login.Services;

/// <summary>Source of the current local time. Kept behind an interface for testability.</summary>
public interface IClockService
{
    DateTime Now { get; }
}

public sealed class SystemClockService : IClockService
{
    public DateTime Now => DateTime.Now;
}
