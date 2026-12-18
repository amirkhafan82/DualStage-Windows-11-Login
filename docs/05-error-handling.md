# 05 — Error-Handling Strategy

## Principles

- Never crash to a raw stack trace over the lock screen.
- Keep the emergency exit paths available: `Alt + F4` and `Ctrl + Alt + F12` (when
  registered). `Esc` does not close the app; it is ignored in every state.
- Show short, user-safe messages; keep technical detail in logs.
- Keep authentication failures as normal states, not exceptions.
- Never reveal which internal verification step failed.

## Layers

| Layer | Handling |
| --- | --- |
| Input validation | Empty passcode gives the inline message `Enter your passcode.`; no exception is thrown. |
| Authentication service | Returns `AuthResult`; expected wrong passcode is a result, not an exception. |
| Authentication engine | Moves to internal `Failed`; the ViewModel maps this to `UiState.Error` and shows `Incorrect password. Please try again.` |
| Async commands | `MainViewModel` catches exceptions, logs them, and shows `Something went wrong. Please try again.` |
| Cancellation | Exit cancels pending verification tokens; `OperationCanceledException` is ignored. |
| Hotkey registration | Failure is logged and ignored; other exit shortcuts still work. |
| Configuration | Missing or invalid `appsettings.json` falls back to built-in demo defaults and logs a warning. Invalid values are clamped to safe ranges. |
| Startup | `App.OnStartup` wraps window creation in try/catch; on failure it shows a simple message box and exits cleanly. |
| Unhandled UI exceptions | `Application.DispatcherUnhandledException` is marked handled, logged, and the app exits safely instead of showing a crash dialog. |
| Logging | Simple `ILogService` writes to `%LOCALAPPDATA%\DualStageLogin\logs\app.log`. No passcodes, step numbers or match results are ever logged. |

## Unified failure message

| Situation | Message shown |
| --- | --- |
| Wrong first demo passcode | `Incorrect password. Please try again.` |
| Wrong second demo passcode | `Incorrect password. Please try again.` |
| Unexpected internal error | `Something went wrong. Please try again.` |

The old step-specific messages are removed. The ViewModel does not read
`AuthResult.Stage` when it chooses a message.

## No-secret rule

- Demo passcodes are configuration data, never written to logs or error text.
- Passcode fields are cleared on exit, after every wrong attempt and after every correct
  attempt.
- Error texts never echo the entered passcode.
- Logs never contain step names, step numbers or match/no-match results.
- Tooltips and accessibility names contain no step information.
