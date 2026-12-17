using System.Windows;

namespace DualStage.Login.Services;

/// <summary>Single exit point for the prototype process.</summary>
public interface IAppExitService
{
    void Exit();
}

public sealed class AppExitService : IAppExitService
{
    public void Exit()
    {
        Application.Current?.Shutdown(0);
    }
}
