# 03 — Authentication State Flow (Hidden Two-Step Design)

The flow has two internal verification steps. The user sees one sign-in screen.

## Two separate state machines

### Internal: `AuthenticationState` (in `AuthenticationEngine`)

| State | Meaning |
| --- | --- |
| `AwaitingFirstVerification` | Waiting for the first demo passcode |
| `VerifyingFirst` | Checking the first demo passcode |
| `AwaitingSecondVerification` | First passcode was correct; waiting for the second |
| `VerifyingSecond` | Checking the second demo passcode |
| `Authenticated` | Both demo passcodes were correct |
| `Failed` | The last attempt was wrong; the same step is waiting for a retry |
| `Exiting` | The app is closing |

### Presentation: `UiState` (in `MainViewModel`)

| UiState | Mapped from internal state | Visible result |
| --- | --- | --- |
| `Welcome` | `AwaitingFirstVerification` before the Sign in click | Click-to-enter screen with **Sign in** button |
| `Ready` | `AwaitingFirstVerification` after click, `AwaitingSecondVerification` | Same entry screen |
| `Checking` | `VerifyingFirst`, `VerifyingSecond` | Same disabled input + `Checking…` |
| `Error` | `Failed` | Same shake + generic error |
| `Completed` | `Authenticated` | Short check mark, then the window fades out and closes automatically |

`MainViewModel` never exposes `AuthenticationState`, `LoginStage` or step numbers.
The view binds only to `UiState` and presentation properties.

## Internal state diagram

```
                 app starts
                     |
                     v
     +---------------------------------+
     |  AwaitingFirstVerification      |<-----------+
     +---------------+-----------------+            |
                     | submit passcode X            | user edits field
                     v                              | (AcknowledgeFailure)
     +---------------------------------+   wrong    |
     |  VerifyingFirst                 |----------->+---> Failed (step 1)
     +---------------+-----------------+
                     | correct X
                     v
     +---------------------------------+
     |  AwaitingSecondVerification     |<-----------+
     +---------------+-----------------+            |
                     | submit passcode Y            | user edits field
                     v                              | (AcknowledgeFailure)
     +---------------------------------+   wrong    |
     |  VerifyingSecond                |----------->+---> Failed (step 2)
     +---------------+-----------------+
                     | correct Y
                     v
     +---------------------------------+
     |  Authenticated                  |  -- Restart --> AwaitingFirstVerification
     +---------------------------------+
```

Notes:

- A wrong first passcode keeps the engine on step 1. A wrong second passcode keeps it on
  step 2. `Failed` remembers the active step internally.
- A correct first passcode moves the engine to `AwaitingSecondVerification`. The UI stays
  on the same `Ready` screen. There is no success text, no transition and no field change
  other than clearing the input.
- `Exiting` can be reached from any state.

## UI-visible transition rules

| From (UiState) | Event | To (UiState) |
| --- | --- | --- |
| Welcome | Click **Sign in** (or press Enter) | Ready |
| Ready | Submit non-empty passcode (any step) | Checking |
| Checking | Passcode correct (step 1 or 2) | Ready (or Completed if step 2) |
| Checking | Passcode wrong (step 1 or 2) | Error |
| Error | User edits input | Ready |
| Checking / Ready / Error | Exit shortcut or button | hidden (window closes) |
| Completed | Short timer, fade-out | Window closes; desktop is visible |

Visible messages never differ by step:

| Case | Message |
| --- | --- |
| Empty passcode | `Enter your passcode.` |
| Any failed verification | `Incorrect password. Please try again.` |
| Unexpected internal error | `Something went wrong. Please try again.` |

## Exit

Any state can exit:

- Ctrl+Alt+F12 (global hotkey, while the prototype runs on the desktop)
- ESC (while the prototype window has focus)
- Alt+F4 (window close)
- "Exit prototype" link on screen

On exit the ViewModel cancels pending verification, moves the engine to `Exiting`,
clears the passcode buffer and the reveal toggle before the window closes.

## Demo credentials

Set in `appsettings.json` under `Authentication`:

- First passcode: `<DEMO_PASSCODE_1>`
- Second passcode: `<DEMO_PASSCODE_2>`

These values are demonstration data. They are not linked to any Windows account.

## Verification behavior

`DemoAuthenticationService.VerifyAsync(stage, code, token)`:

1. Simulates a short delay (`SimulatedDelayMs`, default 350 ms) off the UI thread.
2. Compares the passcode with the configured demo passcode for that step using a
   fixed-time comparison.
3. Returns `AuthResult.Success(stage)` or `AuthResult.Failure(stage)`.
4. Honors a cancellation token so exit is instant.
5. Logs only `Demo verification completed.` It never logs the passcode, the step number,
   or whether the check matched.

## No-leak rules for logs

- The engine does not log step names or step numbers.
- The ViewModel logs only `Exit requested by user.` and `Demo restarted.`
- The authentication service never logs passcodes or check results.
- Tooltips and automation names use neutral text only.

## Honest security limitation

The hidden flow is not a security control. It hides the two-step sequence from the
normal user interface only. The two passcodes still exist in `appsettings.json`, the
compiled code can be read, and the ViewModel and engine still hold internal state.
Do not describe this design as cryptographically secure or as a real authentication
mechanism.
