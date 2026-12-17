# 02 — UI Design Specification

## Design direction

Fluent Design / Windows 11 sign-in language: calm, dark, translucent, rounded and
centered. No web-style form card with a logo and marketing copy.

## One screen for the whole flow (Phase 2)

The sign-in screen is identical for every internal verification step:

- No step label, no "Stage 1 of 2" or "Stage 2 of 2" caption.
- No step-specific title or hint.
- No success, progress or transition message after the first correct passcode.
- No step-specific error message.
- No step-specific layout, button text, animation or focus change.
- The window title is `Windows 11 Sign-In (Prototype)`.

The view binds only to presentation state: `Ready`, `Checking`, `Error`, `Completed`.

## Layout (full-screen, borderless)

```
+----------------------------------------------------------------------+
|                                                                      |
|                        [ user avatar circle ]                        |
|                          DEMO USER                                   |
|                                                                      |
|                            Welcome                                   |
|                  Enter your passcode to continue.                    |
|                    +-----------------------------------+             |
|                    |  Password              [show]     |             |
|                    +-----------------------------------+             |
|                    Incorrect password. Please try again.             |
|                                                                      |
|                    [ Sign in ]  (rounded accent button)              |
|                                                                      |
|                                                                      |
|  15:42                                                    Sun, Dec 17 |
|  Sunday, 17 December 2026                                            |
|  Prototype only — this does not unlock Windows                       |
+----------------------------------------------------------------------+
```

- Entry content is centered horizontally, slightly above the vertical center.
- Clock block sits bottom-left; date under the time; disclaimer line at the bottom.
- A translucent Mica-like panel (rounded, blurred-style fill, subtle border) holds the
  sign-in content. Wallpaper stays visible behind and around it.

## Visual tokens

| Token | Value |
| --- | --- |
| Base text | `#FFFFFFFF` |
| Secondary text | `#B3FFFFFF` |
| Error text | `#FFFF99A8` |
| Accent | `#FF4CC2FF` (Windows 11 light blue) |
| Panel fill | `#3D0E131A` translucent dark |
| Panel border | `#26FFFFFF` |
| Corner radius (panel) | 8 px |
| Corner radius (inputs, buttons) | 4 px |
| Font family | Segoe UI Variable Display / Segoe UI fallback |
| Title size | 24 px semi-bold |
| Subtitle size | 13.5 px |
| Clock size | 64 px light |

## Wallpaper

A Windows 11-inspired abstract bloom image (`Assets/Wallpaper.jpg`), stretched with
`UniformToFill`, with a dark overlay layer so white text stays readable.

## Input field

- Rounded `PasswordBox`, translucent background, bottom accent line that becomes bright
  blue when focused.
- Caps Lock warning text appears under the field when Caps Lock is on.
- Enter submits; button is disabled and shows `Checking…` while checking.
- After a wrong passcode, the field shakes briefly and the message fades in.
- After any submission the field is cleared and the reveal toggle resets.

## Messages

| Case | Message |
| --- | --- |
| Empty passcode | `Enter your passcode.` |
| Any failed verification (first or second internal step) | `Incorrect password. Please try again.` |
| Completed (after the second internal step succeeds) | Short check mark and `Welcome`, then the window closes automatically after about 0.9 seconds. |
| Unexpected internal error | `Something went wrong. Please try again.` |

The old message `Incorrect password, but you're getting close!` was removed.

## Transitions and animation

- Entry start-up: one fade-and-slide-in animation when the window opens (260 ms).
  It never replays between internal verification steps.
- Error message: fade in (160 ms).
- Shake on wrong passcode: 340 ms horizontal wobble.
- Success screen: fade in (320 ms), then a check mark scale-in (380 ms).
- Because both internal steps share the same animations and the same layout, the user
  cannot see which step they are on.

## States shown in the window

1. **Welcome** — click-to-enter screen. Shows the account name and a **Sign in**
   button. No passcode field yet. Clicking **Sign in** (or pressing Enter) opens
   the passcode entry.
2. **Ready** — passcode entry. Used while the app waits for the first internal step and
   while it waits for the second internal step. Looks the same.
3. **Checking** — input disabled, button shows `Checking…`. Looks the same for both steps.
4. **Error** — shake plus the generic message. Looks the same for both steps.
5. **Completed** — a short check mark fades in, then the fullscreen window fades out
   and closes automatically. The normal desktop is visible. Only shown after the
   second internal step succeeds.
6. **Fatal error** — a safe message box if startup fails.

The window is borderless, topmost, not in the taskbar, and covers the full monitor
that contains the mouse cursor (including the taskbar area). The footer text is
`Visual gate only — Windows authentication is unchanged`.

## Accessibility and input

- Keyboard: Tab moves focus, Enter submits, Space toggles "show passcode",
  ESC exits, Alt+F4 closes, Ctrl+Alt+F12 exits globally.
- Focus goes to the password field on start-up and after a failed attempt.
- Tooltips and automation names use neutral text (`Show or hide passcode`). No step
  information appears in accessibility labels.
- High contrast: text has strong contrast over the dark overlay.
- High DPI: Per-Monitor V2 in `app.manifest`.

## Multi-monitor

On startup the window covers the monitor that contains the mouse cursor. It uses that
monitor's full bounds (including the taskbar area) and scales with its DPI.

## Honest limitation

Hiding the two steps is a visual design choice only. It does not make the demo
authentication secure or secret from someone who inspects the app, its configuration
file or the source code.
