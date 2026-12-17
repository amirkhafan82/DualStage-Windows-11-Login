# 01 — Technical Architecture

## Goal

Build a safe, standalone visual prototype of a Windows 11 sign-in screen with a
hidden two-step verification flow. The prototype never authenticates Windows, never
unlocks the desktop, and never changes any Windows security setting.

## Technology

| Item | Choice |
| --- | --- |
| Language | C# |
| UI framework | WPF |
| Target framework | `net10.0-windows` |
| Platform | x64 |
| Architecture pattern | MVVM |
| Third-party packages | None in the app. Tests use xUnit only. |

## High-level layers

```
+--------------------------------------------------------------+
|  Presentation (Views + ViewModels + Themes)                  |
|  MainWindow.xaml, MainViewModel, converters, Fluent styles   |
|  Binds only to UiState (Ready, Checking, Error, Completed)   |
+------------------------------+-------------------------------+
                               | uses interfaces only
+------------------------------v-------------------------------+
|  Application services                                        |
|  IAuthenticationEngine   (hidden two-step flow, internal)    |
|  IAuthenticationService  (demo passcodes, async)             |
|  IClockService           (live time and date)                |
|  IShortcutService        (Ctrl+Alt+F12 global hotkey)        |
|  IMonitorService         (multi-monitor placement)           |
|  IAppExitService         (safe shutdown)                     |
|  IErrorHandler           (last-chance error reporting)       |
+------------------------------+-------------------------------+
                               |
+------------------------------v-------------------------------+
|  Domain: state machines + models + configuration             |
|  AuthenticationState, UiState, LoginStage, AuthResult       |
|  AppOptions, ConfigurationLoader                             |
+--------------------------------------------------------------+
```

## Hidden flow separation

| Layer | Owns | Never exposes |
| --- | --- | --- |
| `AuthenticationEngine` | Internal `AuthenticationState` (`AwaitingFirstVerification`, `VerifyingFirst`, `AwaitingSecondVerification`, `VerifyingSecond`, `Authenticated`, `Failed`, `Exiting`) and which step runs next | Nothing to the view |
| `MainViewModel` | Presentation `UiState` (`Ready`, `Checking`, `Error`, `Completed`) and presentation properties | Step names, step numbers, step-specific messages |
| `MainWindow` | XAML, focus, animations, window wiring | Internal state types |

`MainViewModel` maps the internal engine state to `UiState` in one private method.
`AuthResult.Stage` is used only inside the engine to pick the next step. It is never
used to pick wording, layout, animation or log text.

## Folder structure

```
DualStage Windows 11 Login/
├─ docs/                              Phase 1 + Phase 2 documents
├─ src/
│  └─ DualStage.Login/
│     ├─ Assets/                      Wallpaper
│     ├─ Configuration/               AppOptions, ConfigurationLoader
│     ├─ Models/                      AuthenticationState, UiState, LoginStage, AuthResult
│     ├─ Services/                    Interfaces + implementations (incl. AuthenticationEngine)
│     ├─ ViewModels/                  MainViewModel, ObservableObject, commands
│     ├─ Views/                       MainWindow (code-behind = wiring only)
│     ├─ Themes/                      Colors, typography, control styles
│     ├─ Converters/                  XAML value converters
│     ├─ App.xaml(.cs)                Composition root, exception handling
│     ├─ app.manifest                 Per-monitor DPI awareness, x64
│     └─ appsettings.json             Demo passcodes and UI options
├─ tests/
│  └─ DualStage.Login.Tests/          xUnit tests for the hidden flow and UI identity
└─ DualStage.Login.slnx               Solution (Visual Studio / dotnet CLI)
```

## Separation rules

- Views contain XAML and small code-behind for input focus, animations and window wiring.
- Authentication logic lives in `DemoAuthenticationService` only.
- Hidden step transitions live in `AuthenticationEngine` only.
- Configuration is read once at startup by `ConfigurationLoader`.
- Theme values live in `Themes/`, not inline in views.
- Shortcuts are handled by `HotkeyService` (global) and the window (ESC / Alt+F4).
- Errors from async commands are caught by the ViewModel and reported as user-safe messages;
  unhandled UI exceptions are caught in `App.xaml.cs`.

## Threading

- Authentication calls are `async Task<AuthResult>`. A small configurable delay simulates
  verification, and the UI stays responsive because work runs off the UI thread.
- UI updates are awaited back on the UI dispatcher.
- Exit cancels the pending verification token.

## Security position

- Demo passcodes only. They are not connected to any Windows account.
- The success screen says clearly that Windows was **not** authenticated or unlocked.
- No Winlogon, LSA, Credential Provider, registry, or security policy is touched.
- Hiding the two steps in the UI is usability design, not security. It protects nothing
  against a determined attacker who inspects the binary or memory.
- Native Credential Provider work is **not** implemented. Feasibility research is in
  `docs/09-native-integration-feasibility.md`.
