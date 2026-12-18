# DualStage Windows 11 Login

A Windows 11-inspired **post-logon visual gate** for a personal computer. After the
normal Windows sign-in, the app opens a fullscreen click-to-enter screen with a
hidden two-passcode flow. After both passcodes pass, the window closes and the
normal desktop is visible.

**This is a visual gate, not Windows authentication.** Windows signs you in first
with its real sign-in method. The app only covers the desktop after that. It does
not unlock Windows, does not change Windows security, and does not stop Task
Manager, `Ctrl + Alt + Del`, Safe Mode or another account. See
`docs/21-security-and-bypass-analysis.md`.

## Current phase (Phase 10 — native Windows 11 UI resources)

- Fullscreen borderless topmost window on the monitor under the mouse cursor.
- The sign-in screen replicates the real Windows 11 sign-in reference using original
  system resources: a locally generated wallpaper derived from the installed
  Windows 11 lock-screen image (blurred and tinted), Segoe UI Variable fonts, the
  Segoe MDL2 Assets `U+E77B` account glyph, and the Segoe Fluent Icons `U+E72A`
  forward arrow. The local wallpaper is ignored by Git and not redistributed; a
  clean checkout falls back to a solid blue background. See
  `docs/24-native-ui-resource-investigation.md`.
- The wallpaper file is not committed because its source is a Microsoft copyrighted
  image. See `docs/06-build-and-run.md` for local generation and fallback details.
- Welcome screen shows only the avatar, account name and a centered enter arrow.
  Clicking the arrow (or pressing Enter) opens the password field.
- Hidden two-passcode entry flow with one generic error message and identical
  presentation for both steps.
- After the second passcode succeeds, the screen stays briefly, fades out and closes
  so the normal desktop is visible.
- `Escape` has no effect. There is no on-screen Exit button. `Alt + F4` and the
  `Ctrl + Alt + F12` hotkey are the application-level emergency exits.
- No Explorer, shell, Winlogon, Credential Provider or Windows sign-in change.
- **Startup is not enabled on the local machine.** The per-user Startup shortcut scripts
  are ready in `scripts/` for later approval.
- Decision for the original pre-logon architecture remains **NO-GO**. Option D
  (post-logon visual gate) is implemented as a normal user-mode app.
- No native Credential Provider was built or registered. No VM was created yet.

## How the experience works

1. Windows starts normally.
2. You sign in with your normal Windows method.
3. This app starts at logon (only after the Startup shortcut is approved and added).
4. A fullscreen sign-in screen appears with the avatar, the account name and an
   enter arrow.
5. Click the arrow (or press Enter) to open the password field.
6. Enter passcode X. The screen stays the same.
7. Enter passcode Y. The screen stays the same.
8. Any wrong passcode shows the same message: `Incorrect password. Please try again.`
9. After the second correct passcode, the screen fades out and closes. The desktop
   is visible.

## Stack

- C# / WPF
- .NET 10 (`net10.0-windows`)
- x64
- MVVM; no third-party packages in the app. Tests use xUnit.

## Demo credentials (app-level only)

| Internal step | Passcode |
| --- | --- |
| First | `<DEMO_PASSCODE_1>` |
| Second | `<DEMO_PASSCODE_2>` |

The placeholders above are examples. Use the local demo values configured in
`appsettings.json`. They are not Windows credentials.

These are demo values in `appsettings.json`. Never use your Windows password or PIN
as a passcode. The two passcodes are knowledge-based secrets only; they are not MFA.

## Exit and recovery (application-level only)

- `Alt + F4` — close the gate and return to the desktop
- `Ctrl + Alt + F12` — global exit while the gate runs, if the hotkey is free
- `Esc` — no effect (it does not close the gate)
- On-screen Exit button — none

These keys only close this app. The app does not intercept `Ctrl + Alt + Del` or
other Windows secure sequences. Ending the app or a crash never disables Explorer.
See `docs/04-emergency-shortcuts.md` and `docs/22-recovery-and-rollback.md`.

## Startup integration (for later approval — not applied)

The selected mechanism is one **per-user Startup folder shortcut**. It is fully
reversible and needs no administrator rights.

```powershell
# Dry run: show the plan only, change nothing
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1

# Apply: create the shortcut for the current user only
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1 -Apply

# Dry run / apply removal
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1 -Apply
```

The scripts write only to the current user's Startup folder. They do not write to
`HKLM`, the Run key, Task Scheduler, Winlogon, shell values, services or providers.
No automatic Windows sign-in is configured.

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
| [23 — Post-logon gate implementation](docs/23-post-logon-gate-implementation.md) | Phase 7 implementation, startup procedure, manual tests, limits |
| [24 — Native UI resource investigation](docs/24-native-ui-resource-investigation.md) | Read-only Windows 11 asset, font and sign-in component findings |
| Screenshots | Kept locally in `docs/screenshots/` and ignored by Git; they show the local wallpaper |
