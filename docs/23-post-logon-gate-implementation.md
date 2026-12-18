# 23 — Post-Logon Gate Implementation (Phase 7)

**Status:** implemented as a normal user-mode WPF app. Not added to Startup on the
local machine. No Windows sign-in setting, account, Winlogon, Shell, Credential
Provider or policy was changed.
**Date:** December 17, 2026.
**Target:** Windows 11 Home x64, demo display name `Demo User`, .NET 10.
**Related:** `docs/19-post-logon-gate-architecture.md`,
`docs/21-security-and-bypass-analysis.md`, `docs/22-recovery-and-rollback.md`.

## 1. What was built

The existing WPF prototype now runs as a fullscreen post-logon overlay:

1. Windows starts normally and the user signs in with the current Windows method.
2. After logon, the app starts (once the Startup shortcut is added with approval).
3. A fullscreen borderless, topmost window covers the monitor under the mouse cursor.
4. The **Welcome** screen shows the account name and a **Sign in** button.
5. Clicking **Sign in** opens the passcode field. This is the click-to-enter step.
6. Passcode X is checked. The screen stays identical.
7. Passcode Y is checked. The screen stays identical.
8. Every wrong passcode shows `Incorrect password. Please try again.`
9. After the second correct passcode, the screen stays briefly, fades out and
   closes. The normal desktop is visible.

The app never stops, suspends, replaces or starts Explorer. It never disables the
desktop.

## 2. Main changes

| Area | Change |
| --- | --- |
| Presentation states | Added `UiState.Welcome` before `Ready`. `Completed` now closes the window automatically. |
| Click-to-enter | `EnterCommand` moves from Welcome to Ready once. The welcome button and passcode field never show together. |
| Completion | `MainViewModel.CompletionRequested` fires only after the second check succeeds. The window stays briefly (350 ms), fades out (280 ms) and closes. |
| Fullscreen | `MainWindow` is borderless, not resizable, not in the taskbar, topmost, and placed on the full monitor bounds of the cursor monitor (taskbar area included). |
| Focus | Welcome focuses the **Sign in** button. Ready and Error focus the passcode field. Revealed input keeps focus on the text box. |
| Startup safety | `StartupCoordinator` turns any startup failure into a logged result and a safe message, then exits. No exception escapes startup. |
| Config fallback | Missing or invalid `appsettings.json`, empty passcodes and out-of-range delay fall back to demo defaults. |
| Display name | Default changed to the demo display name `Demo User`. |
| Visible text | Removed debugging-style hints and success instructions. Footer says `Visual gate only — Windows authentication is unchanged`. |
| Tests | Updated flow and UI tests for Welcome and auto-close. Added tests for click-to-enter, startup failure, config fallback, fullscreen window setup, placement, and recovery after forced termination. |

## 3. Fullscreen window behavior

- `WindowStyle=None`, `ResizeMode=NoResize`, `WindowState=Normal`,
  `ShowInTaskbar=False`, `Topmost=True`, `WindowStartupLocation=Manual`.
- On `SourceInitialized`, the window is placed with `SetWindowPos` on the full
  physical bounds of the monitor that contains the mouse cursor.
- DPI: the manifest keeps Per-Monitor V2. Child layout scales with the monitor DPI.
- Multi-monitor: the window uses the monitor's full rectangle, including negative
  coordinates for monitors left of or above the primary screen.
- The window is topmost so the taskbar stays covered. It is not a secure desktop and
  cannot block `Ctrl + Alt + Del`.

## 4. Emergency exit and recovery

These are application-level controls only.

| Action | Result |
| --- | --- |
| `Esc` | No effect in every state. |
| `Alt + F4` | Closes the gate. |
| `Ctrl + Alt + F12` | Global exit while the app runs, if the hotkey is not already used by another app. |
| On-screen **Exit** | None. |
| `Ctrl + Alt + Del` | Handled by Windows. Not intercepted, not changed. |
| Task Manager ends the process | Process stops. Explorer and the desktop are unaffected. |
| App crash | The app logs the error and closes safely. Explorer and the desktop are unaffected. |
| Forced reboot | Normal Windows sign-in. The gate starts again only if the Startup shortcut exists. |

There is no on-screen Exit button. Escape is ignored in every state. `Alt + F4`
remains the emergency exit. The app has no code that stops, suspends or starts Explorer. A crash or kill cannot
leave Explorer disabled.

To remove the gate permanently, see `docs/22-recovery-and-rollback.md` section 4.
For the Startup shortcut specifically:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1 -Apply
```

## 5. Startup mechanism (selected: per-user Startup folder shortcut)

The selected mechanism is one shortcut in the current user's Startup folder:

```
%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\DualStage Post-Logon Gate.lnk
```

Why this mechanism:

- User-level only. No administrator rights are needed to create or remove it.
- Easy to inspect, disable and delete. Visible in the user's Startup folder.
- No registry, task, service, driver or policy entry.
- Reversible by deleting one shortcut.
- Supported on Windows 11 Home.

The scripts are in `scripts/`:

- `scripts/Install-Startup.ps1` — dry run by default. With `-Apply`, creates the
  shortcut pointing at the Release executable (or `-ExecutablePath`).
- `scripts/Uninstall-Startup.ps1` — dry run by default. With `-Apply`, deletes only
  that shortcut.

**Do not run `-Apply` until the manual checks in section 6 pass and the user
approves.** The startup entry is not in place on the local machine.

## 6. Manual test procedure (after explicit approval)

1. Build Release: `dotnet build src/DualStage.Login/DualStage.Login.csproj -c Release`.
2. Run the app manually from the Release folder. The desktop is already visible
   behind it; the app only covers it.
3. Check the window covers the taskbar and the full monitor at 100%, 125%, 150% and
   200% DPI. On a multi-monitor setup, move the mouse to the second monitor first.
4. Check the Welcome screen shows the name and a focused **Sign in** button. Press
   Enter and check it also opens the passcode field.
5. Enter a wrong passcode. Check the generic message and shake. Edit the field and
   check the message clears but the screen stays on passcode entry.
6. Enter `<DEMO_PASSCODE_1>`. Check the screen looks the same. Enter a wrong passcode. Check
   the same message. Enter `<DEMO_PASSCODE_2>`. Check the brief stay, fade and automatic
   close.
7. Check `Esc` does nothing in every state. Check there is no **Exit** button. Check
   `Alt + F4` closes the app safely and leaves the desktop normal. Check
   `Ctrl + Alt + F12` exits when it is free.
8. Check `Ctrl + Alt + Del` and Task Manager still work while the gate is open.
9. End the app from Task Manager while the gate is open. Check the desktop stays
   normal and Explorer is not affected.
10. Check the log at `%LOCALAPPDATA%\DualStageLogin\logs\app.log` has no passcode,
    no step information and no match result.
11. Only after all checks pass: approve and apply the Startup shortcut, then reboot
    and test the full boot flow. Keep the uninstall command ready.

## 7. Authentication handling review

- Passcodes are app-level demo values in `appsettings.json` (`<DEMO_PASSCODE_1>`,
  `<DEMO_PASSCODE_2>`). They are not Windows credentials and never touch Windows sign-in.
- The app never asks for, reads, stores or compares the Windows account password.
- The app stores no Windows credentials and makes no network calls.
- Failed attempts: one generic message for both steps; no lockout; the same step
  waits for retry (internal only).
- Cancellation: exit during verification cancels the pending task and clears the
  passcode buffer.
- Logging: messages never include passcodes, step numbers or match results. New
  startup and completion log lines contain no secrets.
- Storage limit: passcodes are plain values in `appsettings.json` next to the app.
  Anyone who can read the app folder can read them. They are task-gate demo values,
  not a security secret. Do not reuse a real password.

## 8. Known security limitations

- Windows authenticates the account **before** the gate runs. The gate is a visual
  experience, not authentication and not access control.
- `Ctrl + Alt + Del`, Task Manager, `Win` key shortcuts, Safe Mode, the built-in
  `Administrator` account, another user session and WinRE bypass or remove the gate.
- Anyone with the Windows password can remove the Startup shortcut or end the app.
- The overlay is topmost but not a secure desktop. It does not stop other apps,
  notifications or processes behind it.
- The two passcodes are knowledge-based demo secrets, not MFA and not protected by
  Windows Hello or TPM.
- Disk encryption is an independent host protection. The gate does not change it.
- See `docs/21-security-and-bypass-analysis.md` for the full bypass table and real
  controls that protect the device.

## 9. Files touched in Phase 7

- `src/DualStage.Login/Models/AuthenticationState.cs` — added `UiState.Welcome`.
- `src/DualStage.Login/ViewModels/MainViewModel.cs` — welcome state, click-to-enter
  command, completion event, removal of restart flow.
- `src/DualStage.Login/Views/MainWindow.xaml` — welcome screen, cleaner entry and
  success states, topmost borderless fullscreen setup.
- `src/DualStage.Login/Views/MainWindow.xaml.cs` — welcome/entry focus and animation,
  auto fade and close on completion.
- `src/DualStage.Login/App.xaml.cs` — startup through `StartupCoordinator`.
- `src/DualStage.Login/Services/StartupCoordinator.cs` — new safe startup wrapper.
- `src/DualStage.Login/Configuration/ConfigurationLoader.cs` — testable base folder.
- `src/DualStage.Login/Services/MonitorService.cs` — full-monitor placement helper.
- `src/DualStage.Login/Configuration/AppOptions.cs` and `appsettings.json` — default
  display name `Demo User`.
- `tests/DualStage.Login.Tests/` — updated flow/UI tests, new `Phase7GateTests.cs`
  and `WpfFullscreenTests.cs`.
- `scripts/Install-Startup.ps1`, `scripts/Uninstall-Startup.ps1` — reversible
  per-user Startup shortcut procedure (not run with `-Apply`).
- Documentation updates in README, `docs/02`, `docs/03`, `docs/04`, `docs/06`,
  `docs/07`, `docs/08`, and this file.

## 10. Phase 8 — reference-based visual redesign

The sign-in UI was rebuilt to match the user-supplied Windows 11 sign-in reference
screenshot:

- Local-only wallpaper (`Assets/Wallpaper.jpg`, 1920 x 1080; ignored by Git).
- Removed the glass panel, dark overlay, clock, date, disclaimer, success check mark,
  reveal toggle and on-screen Exit button.
- Added a fixed 1600 x 900 design canvas inside a `Viewbox` (UniformToFill) with
  avatar, account name, password field and outlined arrow button placed to match the
  reference proportions.
- Welcome screen now shows only the avatar, `Demo User` and a centered arrow button.
- `Escape` is now consumed and does nothing. `Alt + F4` is handled explicitly as a
  safe emergency exit. `Ctrl + Alt + F12` registration is unchanged.
- `WpfFullscreenTests` now checks that no Exit button or extra screens exist.

Live verification in the normal user session on the test machine:

- Rendered window captured at 1920 x 1080 (screenshots in `docs/screenshots/`).
- Clicked the welcome arrow; clicked the submit arrow; pressed Enter on Welcome.
- Confirmed Escape has no effect; wrong passcode on both steps shows the same generic
  line; correct `<DEMO_PASSCODE_1>` then `<DEMO_PASSCODE_2>` fades and closes to the desktop.
- Confirmed `Alt + F4` exits through the safe path, and forced termination leaves
  Explorer and the desktop unchanged.
- `Ctrl + Alt + F12` registration still returned Win32 error 1409 (already owned by
  another program on the test machine). It remains implemented.
- Startup scripts were not run with `-Apply`; no Startup shortcut or Windows setting
  was changed.

## 11. Phase 9–10 — measured replica and native Windows resources

Phase 9 refined the layout from pixel measurements of the reference capture. Phase 10
investigated the installed Windows 11 resources read-only (see
`docs/24-native-ui-resource-investigation.md`) and reused the original assets:

- Wallpaper: derived locally from the installed lock-screen image
  `C:\Windows\Web\Screen\img100.jpg` (3840 x 2160) with the sign-in blur and tint,
  generated by `scripts/generate_wallpaper.py` into `Assets/Wallpaper.jpg`
  (1920 x 1080). The file is ignored by Git and not redistributed; a clean checkout
  uses the solid blue fallback background.
- Avatar: native open-arc person glyph from Segoe MDL2 Assets `U+E77B` inside the
  white disc (replaces the hand-drawn path).
- Arrows: native forward arrow glyph from Segoe Fluent Icons `U+E72A` on the welcome
  button and inside the field when text is entered.
- Typography: Segoe UI Variable Display for the account name; Segoe UI Variable Text
  for the field, placeholder and error text.
- Layout: avatar 204.4 px, account name 32 px, field 308 x 35 px, placeholder 17 px,
  error 17 px, all placed from reference measurements on the 1600 x 900 canvas.
- The submit arrow is hidden while the field is empty, matching the reference.
- No Windows setting, registry value, system file, account, service, Credential
  Provider or startup entry was changed. No system executable code was copied.

Validation on the test machine:

- Release build: 0 warnings, 0 errors. Tests: 32 passed.
- Real app run at 1920 x 1080; local-only screenshots captured for Welcome,
  Password entry and Incorrect password in `docs/screenshots/` (ignored by Git).
- Measured comparison against the reference (scaled to 1600 x 899): avatar glyph
  90 x 102 px vs 90 x 103 px, account name top y 439 vs 439, field 306 x 32 px vs
  309 x 34 px, masked background RMSE 5.96 / 255.
- `Escape` did nothing; wrong passcode showed the generic error; `<DEMO_PASSCODE_1>` then
  `<DEMO_PASSCODE_2>` faded and closed the gate.
- Remaining differences: the reference shows system-only elements (user switcher,
  footer buttons, "I forgot my PIN", "Sign-in options") that are not reproduced; the
  placeholder text is `Password` instead of `PIN`; the account name is `Demo User`
  instead of `I.T. Admin`; the reference is a camera capture with moiré and exposure
  differences, so pixel values cannot match exactly.
