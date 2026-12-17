# 02 — UI Design Specification

## Design direction

Fluent Design / Windows 11 sign-in language: calm, dark, translucent, rounded and
centered. No web-style form card with a logo and marketing copy.

## Layout (full-screen, borderless)

```
+----------------------------------------------------------------------+
|                                                                      |
|                        [ user avatar circle ]                        |
|                          DEMO USER                                   |
|                                                                      |
|                    Stage 1 of 2 — First passcode                     |
|                    +-----------------------------------+             |
|                    |  Password              [show]     |             |
|                    +-----------------------------------+             |
|                    Incorrect password, but you're getting close!     |
|                                                                      |
|                    [ Sign in ]  (rounded accent button)              |
|                                                                      |
|                                                                      |
|  15:42                                                    Sun, Dec 17 |
|  Sunday, 17 December 2026                                            |
|  Prototype only — this does not unlock Windows                       |
+----------------------------------------------------------------------+
```

- Stage content is centered horizontally, slightly above the vertical center.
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
| Panel fill | `#26000000` to `#4D000000` translucent black |
| Panel border | `#1FFFFFFF` |
| Corner radius (panel) | 8 px |
| Corner radius (inputs, buttons) | 4 px |
| Font family | Segoe UI Variable Display / Segoe UI fallback |
| Title size | 28 px semi-bold |
| Body size | 14–15 px |
| Clock size | 72 px light |

## Wallpaper

A Windows 11-inspired abstract bloom image (`Assets/Wallpaper.jpg`), stretched with
`UniformToFill`, with a dark overlay layer so white text stays readable.

## Input field

- Rounded `PasswordBox`, translucent background, 1 px bottom accent line that becomes
  bright blue when focused.
- Caps Lock warning text appears under the field when Caps Lock is on.
- Enter submits; button is disabled while checking.
- After a wrong passcode, the field shakes briefly and the message fades in.

## Transitions and animation

- Stage change: slide-and-fade out old stage, fade-and-slide in new stage (~250 ms).
- Error message: fade in (150 ms).
- Shake on wrong passcode: 300 ms horizontal wobble.
- Success screen: gentle fade in, then a check mark scale-in.

## Accessibility and input

- Keyboard: Tab moves focus, Enter submits, Space toggles "show passcode",
  ESC exits, Alt+F4 closes, Ctrl+Alt+F12 exits globally.
- Focus goes to the password field when each stage appears.
- High contrast: text has strong contrast over the dark overlay.
- High DPI: Per-Monitor V2 in `app.manifest`.

## Multi-monitor

On startup the window covers the monitor that contains the mouse cursor. It uses that
monitor's full bounds (including the taskbar area) and scales with its DPI.

## States shown in the window

1. **Stage 1** — first passcode entry.
2. **Checking** — spinner / disabled input while verifying (short async delay).
3. **Stage 2** — second passcode entry; stage 1 error message is specific.
4. **Success** — demonstration confirmation with the note that Windows was not unlocked.
5. **Fatal error** — a safe message if startup fails.
