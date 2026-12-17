# 05 — Error-Handling Strategy

## Principles

- Never crash to a raw stack trace over the lock screen.
- Never block the user from exiting with ESC / Alt+F4 / Ctrl+Alt+F12.
- Show short, user-safe messages; keep technical detail in logs.
- Keep authentication failures as normal states, not exceptions.

## Layers

| Layer | Handling |
| --- | --- |
| Input validation | Empty passcode gives an inline message; no exception is thrown. |
| Authentication service | Returns `AuthResult`; expected wrong-passcode is a result, not an exception. |
| Async commands | `MainViewModel` catches exceptions, logs them, and shows "Something went wrong. Please try again." |
| Cancellation | Exit cancels pending verification tokens; `OperationCanceledException` is ignored. |
| Hotkey registration | Failure is logged and ignored; other exit shortcuts still work. |
| Configuration | Missing or invalid `appsettings.json` falls back to built-in demo defaults and logs a warning. Invalid values are clamped to safe ranges. |
| Startup | `App.OnStartup` wraps window creation in try/catch; on failure it shows a simple message box and exits cleanly. |
| Unhandled UI exceptions | `Application.DispatcherUnhandledException` is marked handled, logged, and the app exits safely instead of showing a crash dialog. |
| Logging | Simple `ILogService` writes to `%LOCALAPPDATA%\DualStageLogin\logs\app.log`. No passcodes are ever logged. |

## No-secret rule

- Demo passcodes are configuration data, never written to logs or error text.
- Passcode fields are cleared on exit and between stage resets.
- Error texts never echo the entered passcode.
