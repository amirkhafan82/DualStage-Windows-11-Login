using System.IO;
using System.Text;

namespace DualStage.Login.Services;

/// <summary>Simple append-only logger. Never pass secrets (passcodes) to it.</summary>
public interface ILogService
{
    void Info(string message);

    void Warn(string message);

    void Error(string message, Exception? exception = null);
}

public sealed class FileLogService : ILogService
{
    private readonly object _gate = new();
    private readonly string _logFilePath;

    public FileLogService()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DualStageLogin",
            "logs");
        _logFilePath = Path.Combine(directory, "app.log");
    }

    public string LogFilePath => _logFilePath;

    public void Info(string message) => Write("INFO", message, null);

    public void Warn(string message) => Write("WARN", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        try
        {
            var builder = new StringBuilder();
            builder.Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz"));
            builder.Append(" [").Append(level).Append("] ").Append(message);
            if (exception is not null)
            {
                builder.AppendLine();
                builder.Append(exception);
            }

            builder.AppendLine();

            lock (_gate)
            {
                string? directory = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(_logFilePath, builder.ToString());
            }
        }
        catch
        {
            // Logging must never bring down the prototype.
        }
    }
}
