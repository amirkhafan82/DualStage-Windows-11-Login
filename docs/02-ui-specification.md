# 02 — UI Design Specification

## Design reference (Phase 8)

The visual target is the real Windows 11 sign-in screen, taken from the reference
screenshot supplied by the user. The screen is a faithful recreation, not a new
design:

- Full-screen abstract blue bloom wallpaper (`Assets/Wallpaper.jpg`), no dark overlay.
- Large circular account avatar centered in the upper-middle of the screen, with a
  solid white head-and-shoulders silhouette.
- Account name (`Demo User`) directly under the avatar.
- A dark translucent rounded password field below the name, with the placeholder
  `Password` and a white outlined arrow button at its right end.
- No Mica panel, no card, no clock, no date, no footer, no title bar, no window
  controls, no Exit button and no extra decoration.

Rendered screenshots from the real app are in `docs/screenshots/`:
`welcome.png`, `entry.png`, and `error.png`.

## Layout

The whole composition is drawn on a fixed 16:9 design canvas (1600 x 900) inside a
`Viewbox` with `Stretch="UniformToFill"`, so every element keeps its position and
size relative to the screen at any resolution or DPI.

| Element | Design value (1600 x 900) |
| --- | --- |
| Avatar circle | 328 px diameter, centered horizontally, top at 146 px |
| Avatar silhouette | Solid white head circle (90 px) + rounded shoulders (155 x 81 px) |
| Account name | Segoe UI Variable Display, 52 px semi-bold, white, top at 532 px |
| Welcome arrow button | 64 x 64 px, centered, top at 644 px |
| Password field | 533 x 60 px, centered, top at 644 px |
| Password submit arrow | 52 x 52 px, inside the field at the right end |
| Error text | Under the field, 24 px, left aligned, soft white-red |
| Caps Lock text | Under the field, 22 px, soft yellow (only when Caps Lock is on) |

## Visual tokens

| Token | Value |
| --- | --- |
| Base text | `#FFFFFFFF` |
| Placeholder text | `#FFAEB4C2` |
| Error text | `#FFE9E3E3` |
| Caps Lock warning | `#FFFFE3A1` |
| Field fill | `#CC0D1838` |
| Field border | `#80B8C1D9` |
| Focused field border | `#E6FFFFFF` |
| Arrow button border | `#E6FFFFFF` |
| Avatar circle | `#D92A4EB4` |
| Avatar silhouette | `#FFF6F9FF` |
| Font family | Segoe UI Variable Display, Segoe UI fallback |
| Corner radius (field, arrow button) | 4 px / 3 px |

## States shown in the window

1. **Welcome** — only the avatar, account name and a centered outlined arrow button.
   No password field yet. Clicking the arrow (or pressing Enter) opens passcode entry.
   The arrow button has a visible focus/hover highlight.
2. **Ready** — password field with placeholder `Password` and the arrow button at the
   right end. Used while waiting for the first passcode and after the first passcode
   succeeds, so both internal steps look identical.
3. **Checking** — same screen, field and arrow disabled and dimmed while a passcode is
   checked. Same for both internal steps.
4. **Error** — same screen; the field clears, the placeholder returns, and the single
   generic line `Incorrect password. Please try again.` appears under the field.
   Same for both internal steps.
5. **Completed** — only after the second passcode succeeds. The entry field hides, the
   screen stays briefly (350 ms), fades out (280 ms) and closes. The desktop is visible.
6. **Fatal error** — a safe message box if startup fails.

The view binds only to presentation state (`UiState`) and presentation properties.
Internal verification stages are never exposed to the view.

## Messages

| Case | Message |
| --- | --- |
| Empty passcode | `Enter your passcode.` |
| Any failed verification (first or second internal step) | `Incorrect password. Please try again.` |
| Completed (after the second internal step succeeds) | No extra text; the screen fades out and closes. |
| Unexpected internal error | `Something went wrong. Please try again.` |

## Input field

- Hidden `PasswordBox` (no show/hide toggle and no reveal button, matching the
  reference).
- Placeholder `Password` visible while the field is empty and entry is shown.
- Enter submits; the arrow button also submits.
- After every submission the field is cleared.
- Caps Lock warning text appears under the field when Caps Lock is on.

## Keyboard and exit controls

- `Escape` has no effect in every state (no close, no change).
- `Alt + F4` is an application-level emergency exit and uses the safe exit path.
- `Ctrl + Alt + F12` remains the global emergency exit hotkey when it is free.
- There is no on-screen Exit button, icon or menu.
- Windows secure sequences such as `Ctrl + Alt + Del` are not touched.

## Window

- Borderless, topmost, not in the taskbar.
- Covers the full monitor that contains the mouse cursor, including taskbar area.
- Per-Monitor V2 DPI awareness in `app.manifest`.

## Accessibility and input

- Focus goes to the welcome arrow on start-up, and to the password field after entry
  opens or an attempt fails.
- Automation names are neutral: `Sign in` for the arrows, `Password` for the field.
  No step information appears in labels or tooltips.
- Tab moves focus, Enter activates the focused arrow or submits the field.

## Multi-monitor

On startup the window covers the monitor that contains the mouse cursor. It uses that
monitor's full bounds (including the taskbar area) and scales with its DPI.

## Honest limitation

Hiding the two steps is a visual design choice only. It does not make the demo
authentication secure or secret from someone who inspects the app, its configuration
file or the source code. This is a post-logon visual gate, not Windows authentication.
