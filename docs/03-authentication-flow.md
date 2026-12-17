# 03 — Authentication State Flow

## State diagram

```
                 app starts
                     |
                     v
              +--------------+
              |   Stage1     |<-------------------+
              +------+-------+                    |
                     | submit passcode X          | "Try again" / clear
                     v                            |
              +--------------+  wrong X    +------+-------+
              |  Verifying1  |------------>|  Stage1Error |
              +------+-------+             +--------------+
                     | correct X
                     v
              +--------------+
              |   Stage2     |
              +------+-------+
                     | submit passcode Y
                     v
              +--------------+  wrong Y    +--------------+
              |  Verifying2  |------------>|  Stage2Error |
              +------+-------+             +--------------+
                     | correct Y                  ^
                     |                            | retry
                     v                            |
              +--------------+                    |
              |   Success    |--------------------+  (only via Restart)
              +--------------+
```

Any state can go to **Exited**:

- Ctrl+Alt+F12 (global hotkey)
- ESC (while the prototype window has focus)
- Alt+F4 (window close)
- "Exit prototype" link on screen

On exit the ViewModel clears both passcode buffers before the window closes.

## Transition rules

| From | Event | To |
| --- | --- | --- |
| Stage1 | Submit non-empty passcode, correct | Stage2 |
| Stage1 | Submit non-empty passcode, wrong | Stage1Error |
| Stage1Error | User edits input | Stage1 (message cleared) |
| Stage2 | Submit non-empty passcode, correct | Success |
| Stage2 | Submit non-empty passcode, wrong | Stage2Error |
| Stage2Error | User edits input | Stage2 (message cleared) |
| Success | "Restart demo" | Stage1 |
| any | Exit shortcut | Exited |

## Messages

| Case | Message |
| --- | --- |
| Empty passcode | `Enter your passcode.` |
| Wrong stage 1 passcode | `Incorrect password, but you're getting close!` |
| Wrong stage 2 passcode | `Incorrect password. Please check the second passcode and try again.` |
| Correct stage 2 | `Demonstration complete. You entered both demo passcodes. Windows was not authenticated or unlocked.` |

## Demo credentials

Set in `appsettings.json` under `Authentication`:

- Stage 1 passcode: `Dual-1111`
- Stage 2 passcode: `Stage-2222`

These values are demonstration data. They are not linked to any Windows account.

## Verification behavior

`DemoAuthenticationService.VerifyStageAsync(stage, code, token)`:

1. Simulates a short delay (`SimulatedDelayMs`, default 350 ms) off the UI thread.
2. Compares the passcode with the configured demo passcode for that stage using a
   fixed-time comparison.
3. Returns `AuthResult.Success(stage)` or `AuthResult.Failure(stage)`.
4. Honors a cancellation token so exit is instant.
