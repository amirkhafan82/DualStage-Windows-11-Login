# 07 — Testing Checklist (Phase 1 Prototype)

Mark each item on the test laptop. All tests use demo passcodes only.

## Startup and window

- [ ] App starts and covers the monitor under the mouse cursor.
- [ ] Second monitor: move mouse to monitor 2, start app, window opens on monitor 2.
- [ ] Full-screen layout with no title bar or borders; taskbar area is covered.
- [ ] Wallpaper fills the screen without stretching; text is readable.
- [ ] Clock shows current time and date; it ticks every second.
- [ ] Layout stays centered after resizing at 100%, 125%, 150% and 200% DPI.
- [ ] Alt+Tab away and back keeps state and focus correct.

## Stage 1

- [ ] Password field has focus on start.
- [ ] Empty submit shows "Enter your passcode."
- [ ] Wrong passcode shows "Incorrect password, but you're getting close!" and shakes.
- [ ] Editing the field clears the error message.
- [ ] Correct passcode (`Dual-1111`) moves to Stage 2 with a smooth transition.
- [ ] Input is disabled and button shows busy state during the short check.
- [ ] Caps Lock warning appears when Caps Lock is on.
- [ ] "Show" toggle reveals and hides the typed passcode.

## Stage 2

- [ ] Stage indicator shows stage 2 of 2.
- [ ] Wrong passcode shows the stage 2 error message.
- [ ] Correct passcode (`Stage-2222`) shows the success demonstration screen.
- [ ] Success text clearly says Windows was not authenticated or unlocked.
- [ ] "Restart demo" returns to Stage 1 with empty fields.

## Exit and shortcuts

- [ ] `Ctrl + Alt + F12` exits from Stage 1, Stage 2, error and success states.
- [ ] `Esc` exits when the window has focus.
- [ ] `Alt + F4` closes the app.
- [ ] `Ctrl + Alt + Delete` is not blocked or changed by the app.
- [ ] After exit, desktop is normal; no Windows setting changed.
- [ ] Re-entering the app does not contain any old passcode text.

## Robustness

- [ ] Missing `appsettings.json` still starts with built-in demo defaults.
- [ ] Invalid JSON in `appsettings.json` still starts with defaults and logs a warning.
- [ ] Rapid double-submit does not run two checks at once.
- [ ] Holding Enter does not break state transitions.
- [ ] Log file exists at `%LOCALAPPDATA%\DualStageLogin\logs\app.log` and contains no passcodes.
- [ ] Force-killing the app leaves no background process or hotkey hook behind after restart.

## Safety checks

- [ ] App makes no network calls.
- [ ] App never asks for the real Microsoft Account password.
- [ ] App requests no admin rights (manifest is `asInvoker`).
- [ ] App does not write to registry or Windows security settings.
