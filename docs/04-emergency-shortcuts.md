# 04 — Emergency Shortcut Behavior

## Shortcuts

| Shortcut | Scope | Action |
| --- | --- | --- |
| `Ctrl + Alt + F12` | Global hotkey (`RegisterHotKey`) while the app runs | Exit immediately, clear passcode fields, return to desktop |
| `Alt + F4` | Window has keyboard focus | Exit through the same safe exit path |
| `Esc` | Window has keyboard focus | **No effect** in every state |
| On-screen Exit button | — | None. The UI has no exit button, icon or menu. |

`Alt + F4` is handled in `PreviewKeyDown` and calls the same `RequestExit` path as the
hotkey. `Esc` is consumed with `e.Handled = true` so it never closes or changes the
screen.

## What "exit" does

1. Moves the internal authentication engine to `Exiting` and hides the entry area.
2. Clears the passcode string and the input buffer in memory.
3. Cancels any pending verification.
4. Closes the window and ends the process.

It does not:

- perform any authentication,
- lock or unlock Windows,
- disable or enable any Windows security feature,
- block or change `Ctrl + Alt + Delete`.

## Scope limitation (important)

These shortcuts work only while the gate is running **after** you sign in to Windows,
as a normal desktop application. They are application-level controls only. They do not
intercept `Ctrl + Alt + Del` or other Windows secure sequences. They are not pre-logon
shortcuts. If the app ends or crashes, Explorer and the desktop are not affected
because the app never stops, suspends or replaces Explorer.

If `Ctrl + Alt + F12` is already owned by another app, registration fails with a Win32
error (for example 1409). The app logs the failure and keeps working with `Alt + F4`.
On the test machine the hotkey was already taken by another program during Phase 8
testing, so `Alt + F4` was the verified emergency exit path. `Escape` was verified to
do nothing.

## Implementation notes

- `HotkeyService` registers hotkey id `0x4453` with modifier `MOD_CONTROL | MOD_ALT`
  and virtual key `VK_F12` on the window handle, and unregisters it on dispose.
- Key handling in the window uses `PreviewKeyDown`.
- Exit is allowed from every internal state, including during verification.
