# DualStage Windows 11 Login

A Windows 11-inspired sign-in prototype with a hidden two-step demo flow for a
personal laptop.

**This repository is still a safe, standalone visual prototype.** It is a normal
WPF desktop app. It does **not** authenticate Windows, does **not** unlock the
desktop, and does **not** change any Windows security setting. Native Windows
authentication is **not** implemented.

## Current phase (Phase 2)

- The two internal passcodes are invisible in the UI: one consistent sign-in screen,
  one generic error message, no step labels, no step transitions.
- Presentation state (`UiState`) is separate from the internal authentication state.
- Automated xUnit tests cover the hidden flow and UI consistency.
- Windows native integration research is documented, not implemented.

## Stack

- C# / WPF
- .NET 10 (`net10.0-windows`)
- x64
- MVVM; no third-party packages in the app. Tests use xUnit.

## Demo credentials (prototype only)

| Internal step | Passcode |
| --- | --- |
| First | `<DEMO_PASSCODE_1>` |
| Second | `<DEMO_PASSCODE_2>` |

The placeholders above are examples. Use the local demo values configured in
`appsettings.json`. They are not Windows credentials.

Never enter your real Microsoft Account password in this prototype.

## Exit shortcuts (while the prototype runs on the desktop)

- `Ctrl + Alt + F12` — exit immediately and clear the fields
- `Esc` — exit when the window has focus
- `Alt + F4` — close the window

These are not pre-logon recovery shortcuts. See `docs/04-emergency-shortcuts.md`.

## Build, run and test

```powershell
dotnet build src/DualStage.Login/DualStage.Login.csproj -c Release
dotnet run --project src/DualStage.Login/DualStage.Login.csproj
dotnet test tests/DualStage.Login.Tests/DualStage.Login.Tests.csproj -c Release
```

Full instructions: `docs/06-build-and-run.md`.

## Documents

| Document | Content |
| --- | --- |
| [01 — Architecture](docs/01-architecture.md) | Layers, folder structure, separation rules |
| [02 — UI specification](docs/02-ui-specification.md) | Layout, visual tokens, animations, input |
| [03 — Authentication flow](docs/03-authentication-flow.md) | Hidden two-step flow, states, messages |
| [04 — Emergency shortcuts](docs/04-emergency-shortcuts.md) | Shortcut behavior and scope limits |
| [05 — Error handling](docs/05-error-handling.md) | Error layers and no-secret rule |
| [06 — Build and run](docs/06-build-and-run.md) | Requirements, commands, demo credentials |
| [07 — Testing checklist](docs/07-testing-checklist.md) | Automated and manual test list |
| [08 — Future integration roadmap](docs/08-future-integration-roadmap.md) | Later Credential Provider roadmap (not implemented) |
| [09 — Native integration feasibility](docs/09-native-integration-feasibility.md) | Windows 11 Home / Microsoft Account research report |
