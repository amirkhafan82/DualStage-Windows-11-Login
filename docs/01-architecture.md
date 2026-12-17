# 01 — Technical Architecture

## Goal

Build a safe, standalone visual prototype of a two-stage Windows 11 sign-in screen.
The prototype never authenticates Windows, never unlocks the desktop, and never changes
any Windows security setting.

## Technology

| Item | Choice |
| --- | --- |
| Language | C# |
| UI framework | WPF |
| Target framework | `net10.0-windows` |
| Platform | x64 |
| Architecture pattern | MVVM |
| Third-party packages | None |

## High-level layers

```
+--------------------------------------------------------------+
|  Presentation (Views + ViewModels + Themes)                  |
|  MainWindow.xaml, MainViewModel, converters, Fluent styles   |
+------------------------------+-------------------------------+
                               | uses interfaces only
+------------------------------v-------------------------------+
|  Application services                                        |
|  IAuthenticationService  (demo credentials, async)           |
|  IClockService           (live time and date)                |
|  IShortcutService        (Ctrl+Alt+F12 global hotkey)        |
|  IMonitorService         (multi-monitor placement)           |
|  IAppExitService         (safe shutdown)                     |
|  IErrorHandler           (last-chance error reporting)       |
+------------------------------+-------------------------------+
                               |
+------------------------------v-------------------------------+
|  Domain: state machine + models + configuration              |
|  LoginStage, LoginState, AuthResult, AppOptions              |
+--------------------------------------------------------------+
```

## Folder structure

```
DualStage Windows 11 Login/
├─ docs/                              Phase 1 documents
├─ src/
│  └─ DualStage.Login/
│     ├─ Assets/                      Wallpaper and app icon
│     ├─ Configuration/               AppOptions, ConfigurationLoader
│     ├─ Models/                      LoginStage, LoginState, AuthResult, AppInfo
│     ├─ Services/                    Interfaces + implementations
│     ├─ ViewModels/                  MainViewModel, ObservableObject, commands
│     ├─ Views/                       MainWindow (code-behind = wiring only)
│     ├─ Themes/                      Colors, typography, control styles
│     ├─ Converters/                  XAML value converters
│     ├─ App.xaml(.cs)                Composition root, exception handling
│     ├─ app.manifest                 Per-monitor DPI awareness, x64
│     └─ appsettings.json             Demo credentials and UI options
└─ DualStage.Login.slnx             Solution (Visual Studio / dotnet CLI)
```

## Separation rules

- Views contain XAML and small code-behind for input focus, animations and window wiring.
- Authentication logic lives in `DemoAuthenticationService` only.
- State changes happen in `MainViewModel` through explicit stage transitions.
- Configuration is read once at startup by `ConfigurationLoader`.
- Theme values live in `Themes/`, not inline in views.
- Shortcuts are handled by `HotkeyService` (global) and the window (ESC / Alt+F4).
- Errors from async commands are caught by the ViewModel and reported as user-safe messages;
  unhandled UI exceptions are caught in `App.xaml.cs`.

## Threading

- Authentication calls are `async Task<AuthResult>`. A small configurable delay simulates
  verification, and the UI stays responsive because work runs off the UI thread.
- UI updates are awaited back on the UI dispatcher.

## Security position

- Demo passcodes only. They are not connected to any Windows account.
- The success screen says clearly that Windows was **not** authenticated or unlocked.
- No Winlogon, LSA, Credential Provider, registry, or security policy is touched.
- Phase 2 (native Credential Provider) is out of scope and only described in
  `docs/08-future-integration-roadmap.md`.
