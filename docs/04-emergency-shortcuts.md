# 04 — Emergency Shortcut Behavior

## Shortcuts

| Shortcut | Scope | Action |
| --- | --- | --- |
| `Ctrl + Alt + F12` | Global hotkey (`RegisterHotKey`) while the prototype runs | Exit immediately, clear passcode fields, return to desktop |
| `Esc` | Window has keyboard focus | Exit immediately, clear passcode fields |
| `Alt + F4` | Window has keyboard focus | Standard window close (same safe exit path) |
| On-screen `Exit prototype` | Window | Same safe exit path |

## What "exit" does

1. Moves the internal authentication engine to `Exiting` and hides the entry area.
2. Clears the passcode string and the input buffer in memory, resets the reveal toggle.
3. Cancels any pending verification.
4. Closes the prototype window and ends the process.

It does not:

- perform any authentication,
- lock or unlock Windows,
- disable or enable any Windows security feature,
- block or change `Ctrl + Alt + Delete`.

## Scope limitation (important)

These shortcuts work only while the gate is running **after** you sign in to
Windows, as a normal desktop application. They are application-level controls only.
They do not intercept `Ctrl + Alt + Del` or other Windows secure sequences. They are
not pre-logon shortcuts. If the app ends or crashes, Explorer and the desktop are not
affected because the app never stops, suspends or replaces Explorer.

If `Ctrl + Alt + F12` is already owned by another app, registration fails with a Win32
error (for example 1409). The app logs the failure and keeps working with ESC and Alt+F4.

## Implementation notes

- `HotkeyService` registers hotkey id `0x4453` with modifier `MOD_CONTROL | MOD_ALT`
  and virtual key `VK_F12` on the window handle, and unregisters it on dispose.
- Key handling in the window uses `PreviewKeyDown` so ESC is caught before controls.
- Exit is allowed from every internal state, including during verification.
