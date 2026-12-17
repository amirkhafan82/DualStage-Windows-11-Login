# DualStage Windows 11 Login

A Windows 11-inspired sign-in prototype with a hidden two-step demo flow for a
personal laptop.

**This repository is still a safe, standalone visual prototype.** It is a normal
WPF desktop app. It does **not** authenticate Windows, does **not** unlock the
desktop, and does **not** change any Windows security setting. Native Windows
authentication is **not** implemented.

## Current phase (Phase 6 — post-logon gate research only)

- Threat model, risk matrix and architecture comparison are complete.
- Disposable Windows 11 Home VM lab plan and independent recovery plan are written.
- Read-only host inspection is summarized in generic terms in
  `docs/14-host-environment-investigation.md`. Detailed host data is kept outside
  version control.
- **Decision for the original architecture: NO-GO.** A hidden mandatory two-step
  gate inside genuine Windows sign-in cannot be built with officially supported
  APIs while keeping native sign-in, Windows Hello and recovery intact, and while
  forbidding custom code from handling the real password or disabling/wrapping
  system providers. See `docs/11-authentication-architecture-comparison.md`.
- The hidden two-passcode flow remains a visual prototype only. Both passcodes are
  knowledge-based secrets; this is not MFA.
- No native Credential Provider was built or registered. No VM was created yet.
- Phase 6 studies a **post-logon** design: Windows signs the account in first, and
  the custom app runs at logon and shows the hidden two-passcode gate before
  starting or revealing Explorer. On Windows 11 Home this can give the visual
  experience only, not access control. Shell Launcher and Assigned Access are not
  supported on Home. See `docs/19-post-logon-gate-architecture.md`. Nothing was
  configured on the local machine.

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
| [08 — Future integration roadmap](docs/08-future-integration-roadmap.md) | Phases, decision gates, NO-GO outcome |
| [09 — Native integration feasibility](docs/09-native-integration-feasibility.md) | Windows 11 Home / Microsoft Account research report and repository audit |
| [10 — Threat model](docs/10-threat-model.md) | STRIDE threats and risk assessment matrix |
| [11 — Architecture comparison](docs/11-authentication-architecture-comparison.md) | Critical questions A–H and Options A–D |
| [12 — VM testing environment](docs/12-vm-testing-environment.md) | Disposable Windows 11 Home VM lab plan |
| [13 — Recovery architecture](docs/13-recovery-architecture.md) | Independent recovery procedures and drills |
| [14 — Host environment investigation](docs/14-host-environment-investigation.md) | Sanitized summary of generic host findings |
| [19 — Post-logon gate architecture](docs/19-post-logon-gate-architecture.md) | Phase 6 options A–E, comparison, recommendation |
| [20 — Windows Home shell compatibility](docs/20-windows-home-shell-compatibility.md) | Edition support for Shell Launcher, Assigned Access, automatic sign-in and startup apps |
| [21 — Security and bypass analysis](docs/21-security-and-bypass-analysis.md) | Post-logon gate bypasses, crash behavior, real controls |
| [22 — Recovery and rollback](docs/22-recovery-and-rollback.md) | Remove the gate, Safe Mode, WinRE, drills, stop conditions |
