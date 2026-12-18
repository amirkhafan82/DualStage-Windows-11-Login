# 07 — Testing Checklist (Phase 2 Hidden Flow Prototype)

Mark each item on the test machine. All tests use demo passcodes only.
Never run any test against the real Windows sign-in screen in this phase.

## Automated tests

Run:

```powershell
dotnet test tests/DualStage.Login.Tests/DualStage.Login.Tests.csproj -c Release
```

The test project covers:

| # | Scenario | Test |
| --- | --- | --- |
| 1 | Incorrect first passcode | `IncorrectFirstPasscode_ShowsGenericError_ClearsInput_AndKeepsFirstStep` |
| 2 | Correct first passcode | `CorrectFirstPasscode_HidesTransition_ClearsInput_AndAdvancesInternally` |
| 3 | Incorrect second passcode | `IncorrectSecondPasscode_ShowsSameGenericError_AndKeepsSecondStep` |
| 4 | Correct first and second passcodes | `CorrectFirstAndSecondPasscodes_CompletesDemonstration` |
| 5 | Repeated incorrect attempts | `RepeatedIncorrectAttempts_AlwaysShowSameMessage_AndRetrySameStep` |
| 6 | Rapid repeated submissions | `RapidRepeatedSubmissions_RunOnlyOneVerification` |
| 7 | Clearing password fields | `PasscodeFieldsAndRevealState_ClearAfterEverySubmission`, `EmptySubmission_ShowsPrompt_AndDoesNotCallAuthentication` |
| 8 | Exiting during verification | `ExitDuringVerification_CancelsWork_ClearsFields_AndNeverShowsSuccess` |
| 9 | Emergency shortcut path | `EmergencyExitCommand_RaisesExitRequest_ClearsFields_AndStopsInput`, `HotkeyService_DisposeWithoutAttach_IsSafe` |
| 10 | No step information in UI or logs | `NoInternalStageInformation_LeaksIntoMessagesOrLogs`, `ViewModel_PublicSurface_ExposesNoInternalAuthenticationState` |
| 11 | Same visible UI for both internal steps | `WaitingForFirstAndSecondVerification_LookIdentical`, `FailureAfterFirstAndSecondVerification_LookIdentical`, `VerifyingFirstAndSecond_LookIdentical`, `CompletedScreen_IsOnlyShownAfterSecondVerification` |
| 12 | Click-to-enter welcome and auto-close | `Phase7GateTests`: `Startup_ShowsClickToEnterWelcomeScreen_NotThePasscodeField`, `ClickToEnter_OpensThePasscodeField`, `ClickToEnter_IsIgnoredAfterEntryIsOpen`, `CorrectFlow_RaisesCompletionRequestedOnce_AndHidesEntry` |
| 13 | Startup failure and config fallback | `Phase7GateTests`: `StartupFailure_IsLogged_AndDoesNotThrow`, `StartupSuccess_ReturnsTheCreatedValue`, `ConfigurationLoader_*` |
| 14 | Fullscreen startup setup | `WpfFullscreenTests`: `MainWindow_StartsAsBorderlessTopmostFullscreen_WithWelcomeActionAvailable`, `FullscreenPlacement_CoversWholeMonitor_IncludingTaskbarAreaAndNegativeOrigin` |
| 15 | Recovery after forced termination | `Phase7GateTests`: `ForcedTermination_LeavesNoResidualState_AndNewSessionStartsAtWelcome` |

All tests must pass before a release commit.

## Manual: post-logon gate (Phase 10 native-resource UI)

- [ ] App starts in a fullscreen borderless topmost window on the cursor monitor.
- [ ] Welcome screen shows only the avatar, `Demo User`, and a focused enter arrow.
- [ ] Click the arrow (or press Enter). The password field appears with focus.
- [ ] The layout matches your local `docs/screenshots/welcome.png`, `entry.png`
      and `reference-comparison.png` (local-only captures, ignored by Git).
- [ ] The avatar uses the open-arc person glyph (Segoe MDL2 Assets `U+E77B`), not a
      closed rounded body.
- [ ] The account name uses Segoe UI Variable Display; field, placeholder and error
      use Segoe UI Variable Text.
- [ ] The submit arrow is hidden while the field is empty and appears when text is
      entered.
- [ ] Wrong passcode shows the generic line under the field; the field clears and
      the placeholder returns.
- [ ] Correct X and then Y show the identical entry screen, then fade and close.
- [ ] After close, the desktop and Explorer are normal.
- [ ] `Esc` does nothing in Welcome, entry, checking and error states.
- [ ] `Alt + F4` closes the app safely. `Ctrl + Alt + F12` works when it is free.
- [ ] There is no on-screen Exit button and no title bar or window frame.
- [ ] `Ctrl + Alt + Del` and Task Manager still work while the gate is open.
- [ ] Ending the app from Task Manager leaves Explorer and the desktop unchanged.
- [ ] Startup shortcut scripts run as dry run only; `-Apply` is not used without approval.

## Manual: startup and window

- [ ] App starts and covers the monitor under the mouse cursor.
- [ ] Second monitor: move mouse to monitor 2, start app, window opens on monitor 2.
- [ ] Window title is `Windows 11 Sign-In`.
- [ ] Full-screen layout with no title bar or borders; taskbar area is covered.
- [ ] Wallpaper fills the screen without stretching; layout proportions hold at
      100%, 125%, 150% and 200% DPI.
- [ ] Alt+Tab away and back keeps state and focus correct.

## Manual: identical sign-in screen (hidden flow)

- [ ] The entry screen has one password field with focus. No step label, step title
      or "1 of 2" text exists.
- [ ] Wrong passcode shows `Incorrect password. Please try again.` and clears.
- [ ] Empty submit shows `Enter your passcode.`
- [ ] Correct first passcode (`<DEMO_PASSCODE_1>`) clears the field and shows NO success text,
      NO transition animation and NO screen change. The screen looks the same as before.
- [ ] After the first correct passcode, a wrong passcode shows the exact same message
      `Incorrect password. Please try again.` and the same layout.
- [ ] The field and arrow are disabled while a passcode is checked.
- [ ] Caps Lock warning appears when Caps Lock is on.
- [ ] There is no show/hide passcode toggle.
- [ ] Only after the second correct passcode (`<DEMO_PASSCODE_2>`) the screen fades out.
- [ ] Accessibility labels and tooltips contain no step information.

## Manual: exit and shortcuts

- [ ] `Alt + F4` exits during Welcome, entry, checking and error states.
- [ ] `Esc` has no effect in every state.
- [ ] `Ctrl + Alt + F12` exits during entry, during checking, during error and on success.
- [ ] `Ctrl + Alt + Delete` is not blocked or changed by the app.
- [ ] After exit, desktop is normal; no Windows setting changed.
- [ ] Re-entering the app does not contain any old passcode text.

## Manual: logs and robustness

- [ ] Missing `appsettings.json` still starts with built-in demo defaults.
- [ ] Invalid JSON in `appsettings.json` still starts with defaults and logs a warning.
- [ ] Rapid double-submit does not run two checks at once.
- [ ] Holding Enter does not break state transitions.
- [ ] Log file exists at `%LOCALAPPDATA%\DualStageLogin\logs\app.log`.
- [ ] Log contains no passcodes, no step names or numbers, and no match/no-match result.
- [ ] Force-killing the app leaves no background process or hotkey hook behind after restart.

## Safety checks

- [ ] App makes no network calls.
- [ ] App never asks for the real Microsoft Account password.
- [ ] App requests no admin rights (manifest is `asInvoker`).
- [ ] App does not write to the registry or Windows security settings.
- [ ] No Windows Credential Provider, service or driver is registered or installed.
