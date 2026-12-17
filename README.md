# DualStage Windows 11 Login

A Windows 11-inspired, two-stage sign-in experience for a personal laptop.

**Phase 1 (this repository): a safe, standalone visual prototype.** It is a normal
WPF desktop app. It does **not** authenticate Windows, does **not** unlock the
desktop, and does **not** change any Windows security setting.

## Stack

- C# / WPF
- .NET 10 (`net10.0-windows`)
- x64
- MVVM, no third-party packages

## Demo credentials (prototype only)

| Stage | Passcode |
| --- | --- |
| Stage 1 — first passcode | `Dual-1111` |
| Stage 2 — second passcode | `Stage-2222` |

Never enter your real Microsoft Account password in this prototype.

## Exit shortcuts (while the prototype runs on the desktop)

- `Ctrl + Alt + F12` — exit immediately and clear the fields
- `Esc` — exit when the window has focus
- `Alt + F4` — close the window

These are not pre-logon recovery shortcuts. See `docs/04-emergency-shortcuts.md`.

## Build and run

```powershell
dotnet build src/DualStage.Login/DualStage.Login.csproj -c Release
dotnet run --project src/DualStage.Login/DualStage.Login.csproj
```

Full instructions: `docs/06-build-and-run.md`.

## Phase 1 documents

| Document | Content |
| --- | --- |
| [01 — Architecture](docs/01-architecture.md) | Layers, folder structure, separation rules |
| [02 — UI specification](docs/02-ui-specification.md) | Layout, visual tokens, animations, input |
| [03 — Authentication flow](docs/03-authentication-flow.md) | State diagram, transitions, messages |
| [04 — Emergency shortcuts](docs/04-emergency-shortcuts.md) | Shortcut behavior and scope limits |
| [05 — Error handling](docs/05-error-handling.md) | Error layers and no-secret rule |
| [06 — Build and run](docs/06-build-and-run.md) | Requirements, commands, demo credentials |
| [07 — Testing checklist](docs/07-testing-checklist.md) | Manual test list for the prototype |
| [08 — Future integration roadmap](docs/08-future-integration-roadmap.md) | Later Credential Provider research (not implemented) |
