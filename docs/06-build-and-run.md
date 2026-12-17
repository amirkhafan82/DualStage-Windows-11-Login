# 06 — Build and Execution Instructions

## Requirements

- Windows 11 x64
- .NET 10 SDK (10.0.x) — Visual Studio 2026 with the ".NET desktop development"
  workload, or the standalone .NET 10 SDK.
- The app has no NuGet packages. The test project uses xUnit packages from NuGet
  (restored on first test run).

## Build (command line)

From the repository root:

```powershell
dotnet build src/DualStage.Login/DualStage.Login.csproj -c Release
```

If `dotnet` is not on PATH after a user-local SDK install, use:

```powershell
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
```

The `DOTNET_ROOT` line is needed only to start the built `.exe` directly. `dotnet run`
works with the `PATH` line alone.

## Run

```powershell
dotnet run --project src/DualStage.Login/DualStage.Login.csproj
```

Or start the built executable:

```
src\DualStage.Login\bin\Release\net10.0-windows\win-x64\DualStage.Login.exe
```

## Tests

Automated tests use demo passcodes only and never touch the real Windows sign-in screen.

```powershell
dotnet test tests/DualStage.Login.Tests/DualStage.Login.Tests.csproj -c Release
```

## Visual Studio

1. Open `DualStage.Login.slnx` (needs a Visual Studio version that supports `.slnx` and .NET 10).
2. Set `DualStage.Login` as the startup project.
3. Select `Release` and `x64`.
4. Press F5.

## Demo credentials

| Internal step | Passcode |
| --- | --- |
| First | `<DEMO_PASSCODE_1>` |
| Second | `<DEMO_PASSCODE_2>` |

The placeholders above are examples. Use the local demo values configured in
`appsettings.json`. They are not Windows credentials.

Change them in `src/DualStage.Login/appsettings.json`. Both wrong passcodes and the
empty-password case show the same generic error message, so the failure path can be
tested without knowing the internal step.

## Local wallpaper (not committed)

The sign-in background `src/DualStage.Login/Assets/Wallpaper.jpg` is a local-only
asset. It is ignored by Git because it is derived from a Microsoft copyrighted
Windows image and must not be redistributed.

- On a Windows 11 machine, generate it locally:
  `python scripts/generate_wallpaper.py` (requires Pillow and numpy).
- Or copy your own `Wallpaper.jpg` (1920 x 1080) into `src/DualStage.Login/Assets/`.
- If the file is absent, the Release build still succeeds and the app uses its
  solid blue fallback background. No code change is needed.
- Local screenshots in `docs/screenshots/` are also ignored for the same reason.

## Exit shortcuts

- `Ctrl + Alt + F12` — global exit while the app runs
- `Esc`, `Alt + F4` — exit while the window is focused

See `docs/04-emergency-shortcuts.md` for scope limits.

## Startup shortcut (later approval only)

The app is **not** added to Startup automatically. The optional per-user Startup
shortcut is created and removed with the scripts in `scripts/`. Both are dry runs
unless `-Apply` is given:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1 -Apply
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1 -Apply
```

See `docs/23-post-logon-gate-implementation.md` for details.

## Notes

- The app runs as a normal desktop program. It does not install a service, driver,
  credential provider, or scheduled task.
- If SmartScreen or your antivirus warns about the unsigned local build, allow the
  local output only after checking the source.
- Logs: `%LOCALAPPDATA%\DualStageLogin\logs\app.log`
