# 02 — UI Design Specification

## Design reference (Phase 10 — native Windows 11 resources)

The visual target is the real Windows 11 sign-in screen, measured from the reference
capture and rebuilt from the original resources found on this Windows installation
(see `docs/24-native-ui-resource-investigation.md`):

- Full-screen sign-in background derived from the local Windows 11 lock-screen
  image `C:\Windows\Web\Screen\img100.jpg` (3840 x 2160), blurred and tinted as on
  the real sign-in screen. The processed `Assets/Wallpaper.jpg` (1920 x 1080) is generated locally by `scripts/generate_wallpaper.py`, ignored by Git, and not redistributed. If the file is absent, the app still builds and uses a solid blue fallback background.
- Centered white circular account avatar with the native open-arc person glyph from
  **Segoe MDL2 Assets `U+E77B`**.
- Account name (`Demo User`) directly under the avatar in
  **Segoe UI Variable Display**, semibold, white.
- Dark translucent password field with a thin border, a light accent line along the
  bottom edge when focused, the placeholder `Password`, and a white forward arrow
  from **Segoe Fluent Icons `U+E72A`** inside the right edge when text is entered.
- Error message below the field in **Segoe UI Variable Text**, white, left-aligned.
- No Mica panel, no card, no clock, no date, no footer, no title bar, no window
  controls, no Exit button and no extra decoration.

Rendered screenshots from the real app are kept locally in `docs/screenshots/`:
`welcome.png`, `entry.png`, `error.png`, and `reference-comparison.png`. They are
ignored by Git because they show the local wallpaper and are not redistributed.

## Layout

The whole composition is drawn on a fixed 16:9 design canvas (1600 x 900) inside a
`Viewbox` with `Stretch="UniformToFill"`, so every element keeps its position and
size relative to the screen at any resolution or DPI.

| Element | Design value (1600 x 900) | Reference measurement (scaled to 1600 x 899) |
| --- | --- | --- |
| Avatar circle | 204.4 px diameter, centered, top at 211.8 px | 205 x 205 px at (699, 212) |
| Avatar glyph | Segoe MDL2 Assets `U+E77B`, 102 px, `#FF3C4E55` | 90 x 103 px at (757, 263) |
| Account name | Segoe UI Variable Display, 32 px semibold, white, top margin 428 px | cap top at y 439 px |
| Welcome arrow button | 44 x 44 px, centered, top at 496 px, Segoe Fluent Icons `U+E72A` 20 px | no reference state |
| Password field | 308 x 35 px, centered, top at 500 px, corner radius 3 px | 309 x 34 px at (649, 500) |
| Field placeholder | Segoe UI Variable Text, 17 px, left margin 11 px | `PIN` at (657, 509) |
| Password submit arrow | 30 x 30 px inside the field at the right end, Segoe Fluent Icons `U+E72A` 18 px, shown only when text is entered | hidden when empty |
| Error text | Under the field, 17 px, left aligned, margin top 11 px | no reference error state |
| Caps Lock text | Under the field, 17 px, soft yellow (only when Caps Lock is on) | not in reference |

## Visual tokens

| Token | Value |
| --- | --- |
| Base text | `#FFFFFFFF` |
| Placeholder text | `#FFEBF2FF` |
| Error text | `#FFF2F4FF` |
| Caps Lock warning | `#FFFFE3A1` |
| Field fill | `#C2011C4A` |
| Field border | `#33FFFFFF` |
| Field focus accent line | `#FFB4C3FF` |
| Arrow button border | `#CCFFFFFF` |
| Avatar circle | `#FFEFFAFE` |
| Avatar glyph | `#FF3C4E55` |
| Body font family | Segoe UI Variable Text, Segoe UI fallback |
| Display font family | Segoe UI Variable Display, Segoe UI fallback |
| Icon font family | Segoe Fluent Icons, Segoe MDL2 Assets fallback |
| Avatar glyph font | Segoe MDL2 Assets |
| Corner radius (field, arrow button) | 3 px |

## States shown in the window

1. **Welcome** — only the avatar, account name and a centered outlined arrow button.
   No password field yet. Clicking the arrow (or pressing Enter) opens passcode entry.
   The arrow button has a visible focus/hover highlight.
2. **Ready** — password field with placeholder `Password`. The submit arrow is hidden
   while the field is empty and appears inside the right edge when text is entered.
   Used while waiting for the first passcode and after the first passcode succeeds, so
   both internal steps look identical.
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
The real sign-in screen also contains system-only elements (user switcher, footer
buttons, "I forgot my PIN", "Sign-in options") that are intentionally not reproduced.
