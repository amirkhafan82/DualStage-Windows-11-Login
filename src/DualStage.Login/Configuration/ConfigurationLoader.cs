using System.IO;
using System.Text.Json;
using DualStage.Login.Services;

namespace DualStage.Login.Configuration;

/// <summary>
/// Loads <see cref="AppOptions"/> from appsettings.json next to the executable.
/// Missing or invalid files fall back to safe demo defaults.
/// </summary>
public sealed class ConfigurationLoader
{
    private const string FileName = "appsettings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly ILogService _log;
    private readonly string _baseDirectory;

    public ConfigurationLoader(ILogService log, string? baseDirectory = null)
    {
        _log = log;
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
    }

    public AppOptions Load()
    {
        string path = Path.Combine(_baseDirectory, FileName);

        AppOptions options;
        try
        {
            if (!File.Exists(path))
            {
                _log.Warn($"Configuration file not found: {path}. Using built-in demo defaults.");
                options = AppOptions.CreateDefault();
            }
            else
            {
                string json = File.ReadAllText(path);
                options = JsonSerializer.Deserialize<AppOptions>(json, JsonOptions) ?? AppOptions.CreateDefault();
            }
        }
        catch (Exception ex)
        {
            _log.Error("Configuration could not be loaded. Using built-in demo defaults.", ex);
            options = AppOptions.CreateDefault();
        }

        return Normalize(options);
    }

    private AppOptions Normalize(AppOptions options)
    {
        options.Authentication ??= new AuthenticationOptions();
        options.Ui ??= new UiOptions();

        var auth = options.Authentication;
        if (string.IsNullOrWhiteSpace(auth.Stage1Passcode))
        {
            _log.Warn("Stage1Passcode is empty. Using the built-in demo value.");
            auth.Stage1Passcode = AuthenticationOptions.DefaultStage1Passcode;
        }

        if (string.IsNullOrWhiteSpace(auth.Stage2Passcode))
        {
            _log.Warn("Stage2Passcode is empty. Using the built-in demo value.");
            auth.Stage2Passcode = AuthenticationOptions.DefaultStage2Passcode;
        }

        if (auth.SimulatedDelayMs < 0)
        {
            auth.SimulatedDelayMs = 0;
        }
        else if (auth.SimulatedDelayMs > AuthenticationOptions.MaxSimulatedDelayMs)
        {
            auth.SimulatedDelayMs = AuthenticationOptions.MaxSimulatedDelayMs;
        }

        if (string.IsNullOrWhiteSpace(options.Ui.DisplayName))
        {
            options.Ui.DisplayName = UiOptions.DefaultDisplayName;
        }

        return options;
    }
}
