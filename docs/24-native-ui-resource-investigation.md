# 24 — Native Windows 11 UI Resource Investigation

Date: 2026-12-18
Scope: read-only investigation of the installed Windows installation. No registry value,
system file, account, service, Credential Provider, Winlogon setting or startup entry was
changed. All findings come from reading files and registry keys only.

## 1. Environment

| Item | Value |
| --- | --- |
| Operating system | Windows 11 Home x64 (26100 servicing line; generic reference) |
| Default lock-screen provider | Standard Windows 11 default lock-screen provider |
| Other host details | Intentionally omitted from the public repository |


## 2. Original visual assets discovered

### 2.1 Wallpapers (`C:\Windows\Web\`)

| File | Format | Dimensions | Size | Notes |
| --- | --- | --- | --- | --- |
| `C:\Windows\Web\Screen\img100.jpg` | JPEG | 3840 x 2160 | 1,033,330 B | Default Windows 11 lock-screen image (Bloom detail, Six N. Five / Microsoft). SHA-256 `61643221d2f14be9e180e507d98abea29eebfb7472797342ec3e25073b7e4cad`. This is the image behind the sign-in screen. |
| `C:\Windows\Web\Screen\img101.jpg` | JPEG | 3840 x 2400 | 833,851 B | Alternate lock-screen image |
| `C:\Windows\Web\Screen\img102.jpg` | JPEG | 6400 x 4000 | 1,389,605 B | Alternate lock-screen image |
| `C:\Windows\Web\Screen\img103.jpg` | JPEG | 3839 x 2400 | 1,073,197 B | Alternate lock-screen image |
| `C:\Windows\Web\Screen\img104.jpg` | JPEG | 3840 x 2400 | 680,031 B | Alternate lock-screen image |
| `C:\Windows\Web\Screen\img105.jpg` | JPEG | 1920 x 1200 | 36,632 B | Solid blue lock-screen image |
| `C:\Windows\Web\Wallpaper\Windows\img0.jpg` | JPEG | 3840 x 2400 | 1,602,752 B | Bloom, light theme desktop wallpaper |
| `C:\Windows\Web\Wallpaper\Windows\img19.jpg` | JPEG | 3840 x 2400 | 1,383,556 B | Bloom, dark theme desktop wallpaper |
| `C:\Windows\Web\Wallpaper\ThemeA..D\img20..img35.jpg` | JPEG | 3840 x 2400 (some 3841 x 2400) | 760 KB – 1.2 MB | Extra built-in themes |
| `C:\Windows\Web\4K\Wallpaper\Windows\img0_1920x1200.jpg`, `img19_1920x1200.jpg` | JPEG | 1920 x 1200 | 542,091 B / 518,265 B | Pre-sized Bloom copies |
| `C:\Windows\Web\touchkeyboard\TouchKeyboardTheme*.jpg` | JPEG | 2736 x 1539 | 122 KB – 584 KB | Touch keyboard backgrounds |

The installed system uses the default lock-screen provider, so `img100.jpg` is the
source image for the sign-in background. The sign-in screen shows it blurred and
tinted, not sharp. The local asset `src/DualStage.Login/Assets/Wallpaper.jpg`
(1920 x 1080 JPEG) is generated from `img100.jpg` by
`scripts/generate_wallpaper.py` with a Gaussian blur and a fitted tone curve. It is
ignored by Git because the source image is Microsoft copyrighted; a clean checkout
uses the solid blue fallback background.

### 2.2 Account pictures and default user icons

| File | Format | Dimensions | Size | Notes |
| --- | --- | --- | --- | --- |
| `C:\ProgramData\Microsoft\User Account Pictures\user.png` | PNG | 448 x 448 | 1,780 B | Default user picture: grey filled head and shoulders on a light square |
| `C:\ProgramData\Microsoft\User Account Pictures\user.bmp` | BMP | 448 x 448 | 401,464 B | Same image, BMP |
| `C:\ProgramData\Microsoft\User Account Pictures\user-192.png` | PNG | 192 x 192 | 797 B | Scaled default user picture |
| `C:\ProgramData\Microsoft\User Account Pictures\user-48.png` | PNG | 48 x 48 | 224 B | Scaled default user picture |
| `C:\ProgramData\Microsoft\User Account Pictures\user-40.png` | PNG | 40 x 40 | 222 B | Scaled default user picture |
| `C:\ProgramData\Microsoft\User Account Pictures\user-32.png` | PNG | 32 x 32 | 181 B | Scaled default user picture |
| `C:\ProgramData\Microsoft\User Account Pictures\guest.png` / `guest.bmp` | PNG / BMP | 448 x 448 | 1,780 B / 401,464 B | Guest user picture |
| `%PUBLIC%\AccountPictures\<account-SID>\<image-GUID>-Image*.jpg` | JPEG | 32 x 32 … 1080 x 1080 | Size varies | Current account picture cache. The 192 px copy is the same grey default silhouette; no custom photo is set. |

The sign-in screen does not use `user.png` for the large centered avatar. The new
LogonUX host uses a glyph (`DefaultAccountImageGlyph`) inside an ellipse
(`AccountPictureEllipse`). The matching glyph is **Segoe MDL2 Assets `U+E77B`**
("Contact"): its ink box has an aspect ratio of 0.87, which matches the reference
avatar icon (90 x 103 px, ratio 0.874). The glyph has an outline head and an open
shoulder arc with flat ends, exactly as in the reference capture. Note: the same
code point in Segoe Fluent Icons (`SegoeIcons.ttf`) draws a closed rounded body,
which does not match the reference; the MDL2 glyph is the correct one.

### 2.3 Fonts (`C:\Windows\Fonts\`)

| File | Family | Size | Notes |
| --- | --- | --- | --- |
| `SegUIVar.ttf` | Segoe UI Variable | 1,851,000 B | Variable font; WPF exposes `Segoe UI Variable Display`, `Segoe UI Variable Text`, `Segoe UI Variable Small` |
| `SegoeIcons.ttf` | Segoe Fluent Icons | 472,516 B | Windows 11 icon font; contains `U+E72A` (forward arrow). Its `U+E77B` is a closed rounded body and does not match the reference avatar. |
| `segmdl2.ttf` | Segoe MDL2 Assets | 283,820 B | Icon font; its `U+E77B` is the open-arc person glyph that matches the reference avatar. |
| `segoeui.ttf` | Segoe UI | 960,076 B | Base UI font |
| `segoeuib.ttf` | Segoe UI Bold | 947,364 B | Bold weight |
| `segoeuisl.ttf` | Segoe UI Semilight | 848,476 B | Semilight weight |
| `segoeuil.ttf` | Segoe UI Light | 910,408 B | Light weight |
| `segoeuii.ttf` | Segoe UI Italic | 530,916 B | Italic |
| `segoeuiz.ttf` | Segoe UI Bold Italic | 542,460 B | Bold italic |
| `seguisym.ttf` | Segoe UI Symbol | 2,514,056 B | Symbol fallback |

WPF font enumeration on this machine reports: `Segoe Fluent Icons`, `Segoe MDL2 Assets`,
`Segoe UI`, `Segoe UI Variable Display`, `Segoe UI Variable Text`,
`Segoe UI Variable Small`.

### 2.4 Sign-in UI components investigated

| Path | Size | Role |
| --- | --- | --- |
| `C:\Windows\System32\LogonUI.exe` | 81,920 B | Logon UI host process |
| `C:\Windows\System32\authui.dll` | 270,336 B | Credential UI library (legacy path) |
| `C:\Windows\SystemResources\authui.dll.mun` | 9,216 B | Only behavior atoms (`LogonUIBF::TSVHostBehavior`, `ClickThroughBehavior`); no visual assets |
| `C:\Windows\System32\en-US\authui.dll.mui` | 8,192 B | Only power/shutdown strings; no sign-in layout strings |
| `C:\Windows\SystemApps\MicrosoftWindows.Client.LogonUX\OSClient.NET.dll` | 109,748,224 B | New LogonUX implementation (assembly `LogonUX, Version=2610.30002.0.0`). Contains `LogonUX.Pages.SecureLockScreenPage`, `LogonUX.Pages.RootFrame`, credential page and display-message controls. Uses Segoe Fluent Icons, Segoe MDL2 Assets and Segoe UI. No embedded JPEG/PNG sign-in bitmaps were found (3 PNG signatures, 0 JPEG). |
| `C:\Windows\SystemApps\MicrosoftWindows.Client.LogonUX\LogonUX.AOT.dll` | 23,040 B | AOT helper for LogonUX |
| `C:\Windows\SystemApps\MicrosoftWindows.Client.Core_cw5n1h2txyewy\LogonWebHost.dll` | 643,072 B | WinUI 3 logon host. Contains XAML templates `LogonWebHostTemplates.xaml` and `MainPage.xaml`, controls `AccountPictureEllipse`, `DisplayNameTextBlock`, `DefaultAccountImageGlyph`, `FooterButtonsControl`, `PowerMenuOptionGlyphStyle`, `NetworkButton`, `AccessibilityButton`, `PowerButton`. Hosts web sign-in (`login.microsoftonline.com/WebApp/WindowsLogon/1`). |
| `C:\Windows\SystemApps\MicrosoftWindows.Client.Core_cw5n1h2txyewy\resources.pri` | 12,580,080 B | Resource index for LogonWebHost and other Core components; references `Segoe Fluent Icons` |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\LockApp.exe` | 11,431,928 B | Lock screen and sign-in host |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\resources.pri` | 209,000 B | LockApp resources |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\Assets\LockIcons.ttf` | 15,008 B | Lock screen icon font |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\Assets\LockMDL2.ttf` | 14,972 B | Lock screen MDL2 font |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\Assets\Sysbatt.ttf` | 8,148 B | Battery glyph font |
| `C:\Windows\SystemApps\Microsoft.LockApp_cw5n1h2txyewy\Assets\DropShadow.png` | 1,063 B | Shadow asset |
| `C:\Windows\System32\Windows.UI.Xaml.dll` | 17,932,288 B | UWP XAML framework used by system UI |
| `C:\Windows\SystemApps\Microsoft.WindowsAppRuntime.CBS_8wekyb3d8bbwe` | folder | Windows App SDK / WinUI 3 runtime |
| `C:\Windows\SystemResources\imageres.dll.mun` | 24,280,064 B | System icon library (not used for the sign-in avatar) |
| `C:\Windows\SystemResources\shell32.dll.mun` | 18,143,744 B | Shell icon library (not used for the sign-in avatar) |
| `C:\Windows\Resources\Themes\aero\aero.msstyles` | 1,863,824 B | System visual styles |
| `C:\Windows\Resources\Themes\aero\aerolite.msstyles` | 1,020,048 B | Light visual styles |
| `C:\Windows\SystemResources\themeui.dll.mun` | 229,888 B | Theme UI resources |
| `C:\Windows\SystemResources\twinui.dll.mun` | 685,568 B | System UI resources |
| `C:\Windows\SystemResources\twinui.appcore.dll.mun` | 168,448 B | System UI app core resources |

### 2.5 Native sign-in visual characteristics

- Background: blurred and tinted lock-screen image (`img100.jpg`), full screen, no
  window frame or title bar.
- Avatar: white circular disc with a dark outline person glyph (Segoe MDL2 Assets
  `U+E77B`), centered above the account name.
- Account name: white, semibold, centered, Segoe UI Variable Display.
- Credential field: dark translucent navy rectangle with a thin border, a light
  accent line along the bottom edge when focused, white placeholder text, and a
  white forward arrow inside the right edge when text is entered.
- Error message: white text below the field, left-aligned with the field.
- Footer controls in the real system: network, accessibility, power buttons, user
  switcher, "I forgot my PIN" and "Sign-in options" links. These are system UI
  elements outside the scope of this gate.

## 3. What can be reproduced in a normal WPF application

- The exact wallpaper source (`img100.jpg`) with the sign-in blur and tint baked
  into a pre-processed image.
- The exact installed fonts: Segoe UI Variable Display/Text, Segoe Fluent Icons and
  Segoe MDL2 Assets.
- The exact avatar glyph (`U+E77B`) from Segoe MDL2 Assets and the arrow glyph
  (`U+E72A`) from Segoe Fluent Icons.
- Layout, proportions, spacing, colors and the field style measured from the
  reference capture.
- Welcome, password and error states with identical appearance for both hidden
  verification steps.
- Keyboard behavior: Escape ignored, Alt+F4 emergency exit, Ctrl+Alt+F12 when
  registration succeeds.

## 4. What cannot be reproduced without the real Windows LogonUI

- Secure desktop rendering and real credential submission to Windows.
- Windows Hello, PIN, passkey, biometric and Microsoft account flows.
- The real account picture and display name from the Windows account.
- Dynamic Windows Spotlight or user-selected lock-screen images.
- Real-time Acrylic/Mica backdrop blur behind the window (WPF has no system
  backdrop blur; a pre-blurred image is used instead).
- WinUI 3 composition animations and system transitions.
- System footer buttons (network, accessibility, power), user switcher, lock
  screen widgets and notifications.
- "I forgot my PIN" and "Sign-in options" flows.
- Any security guarantee: this application remains a visual gate, not Windows
  authentication.

## 5. Proposed implementation approach

1. Keep the existing WPF architecture and the hidden X/Y authentication flow.
2. Replace the hand-drawn avatar path with the native Segoe MDL2 Assets `U+E77B`
   glyph, sized to the measured 103 px ink height and centered in the white disc.
3. Replace the hand-drawn arrow paths with the native Segoe Fluent Icons `U+E72A`
   glyph on the welcome button and inside the field.
4. Use `Segoe UI Variable Display` for the account name and
   `Segoe UI Variable Text` for the field, placeholder and error text.
5. Generate the wallpaper locally from `C:\Windows\Web\Screen\img100.jpg` with
   `scripts/generate_wallpaper.py`, keep it ignored by Git, and document its source
   and hash. A missing wallpaper uses the solid blue fallback background.
6. Keep the measured layout from the reference capture (avatar, name, field,
   placeholder, error) and verify with fresh screenshots and pixel comparison.
7. Do not add system-only UI elements (footer buttons, user switcher, forgot PIN,
   sign-in options) and do not change Windows settings, files or startup.

## 6. Legal and technical notes

- Windows system images, fonts and icons are Microsoft copyrighted assets. They are
  reused here only from the licensed Windows installation on this computer for a
  local prototype. Do not redistribute them as standalone assets.
- No system file was modified. No executable code was copied from Windows binaries.
- No Credential Provider was registered and no undocumented authentication
  interface was used.
