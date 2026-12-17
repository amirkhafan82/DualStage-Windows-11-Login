# 04 — Emergency Shortcut Behavior

## Shortcuts

| Shortcut | Scope | Action |
| --- | --- | --- |
| `Ctrl + Alt + F12` | Global hotkey (`RegisterHotKey`) while the prototype runs | Exit immediately, clear passcode fields, return to desktop |
| `Esc` | Window has keyboard focus | Exit immediately, clear passcode fields |
| `Alt + F4` | Window has keyboard focus | Standard window close (same safe exit path) |
| On-screen `Exit prototype` | Window | Same safe exit path |

## What "exit" does

1. Sets state to `Exiting`.
2. Clears both passcode strings and the input buffer in memory.
3. Cancels any pending verification.
4. Closes the prototype window and ends the process.

It does not:

- perform any authentication,
- lock or unlock Windows,
- disable or enable any Windows security feature,
- block or change `Ctrl + Alt + Delete`.

## Scope limitation (important)

These shortcuts work only while the prototype is running **after** you sign in to
Windows, as a normal desktop application. They are not pre-logon shortcuts and are not
guaranteed recovery keys in a Windows sign-in or Credential Provider scenario. If a
future phase ever touches the real sign-in screen, a separate, approved recovery plan
is required before any test.

## Implementation notes

- `HotkeyService` registers hotkey id `0x4453` with modifier `MOD_CONTROL | MOD_ALT`
  and virtual key `VK_F12` on the window handle, and unregisters it on dispose.
- If registration fails (for example another app owns the hotkey), the app still
  works and logs the failure; ESC and Alt+F4 remain available.
- Key handling in the window uses `PreviewKeyDown` so ESC is caught before controls.
