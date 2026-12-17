# 19 — Post-Logon Gate Architecture

**Status:** research and design only. No Windows setting, account, Winlogon value,
Shell value, startup entry or Credential Provider was changed on the local machine.
**Date:** December 17, 2026.
**Target host:** Windows 11 Home x64. Detailed host-specific information is kept
outside version control; see `docs/14-host-environment-investigation.md` for the
sanitized summary.
**Related:** `docs/20-windows-home-shell-compatibility.md`,
`docs/21-security-and-bypass-analysis.md`, `docs/22-recovery-and-rollback.md`,
`docs/11-authentication-architecture-comparison.md`.

## 1. What changed and what did not change

The new idea moves the custom two-passcode experience to a **post-logon** position:
Windows signs the account in first, and the custom application appears after that.

This is a different design from the original pre-logon Credential Provider idea.
It does **not** replace Windows authentication. It does **not** make the two
passcodes a Windows authentication factor. It does **not** change the original
NO-GO decision for a hidden mandatory gate inside genuine Windows sign-in.

The original objective — a Windows 11-style startup experience with hidden
passcodes X and Y, no visible sign of two stages, the same account and profile, and
replacement of the normal password-based sign-in if safe and technically feasible —
is still the goal. This document tests whether the post-logon design can meet each
part of it on Windows 11 Home.

## 2. Exact desired sequence

1. Power on the local machine.
2. Windows performs its initial authentication.
3. Before the normal desktop becomes available, the custom application appears.
4. The application displays a click-to-enter screen.
5. The user enters passcode X.
6. The application silently advances to passcode Y.
7. Neither stage is visibly identified.
8. Only after both passcodes succeed should the intended desktop experience appear.
9. The application then launches or reveals the normal Windows desktop and Explorer.
10. The existing account, profile, files, applications and settings are preserved.

## 3. The central distinction: post-logon is not pre-logon

A post-logon application runs **after** Windows has authenticated the user and
created the desktop session. At that point the account is already signed in.

- Windows authenticates the account **before** the gate runs.
- The gate is a **user-mode program in the user's own session**. It is not part of
  the secure desktop and not part of Winlogon or LSA.
- The gate can **cover the screen** and can choose when to start a program. It
  cannot stop the signed-in user from using other Windows features, because that
  user already has the desktop session and administrator rights.
- Any security claim for this design would be wrong. It is a **controlled visual
  experience**, not a security boundary. See `docs/21-security-and-bypass-analysis.md`.

## 4. Architecture options

### Option A — Windows automatic sign-in, then a custom startup application

**How it works.** Windows stores the account name and password (or an LSA secret
created by a tool such as Sysinternals Autologon) and signs the account in at boot
without a password prompt. A normal startup application then runs in that session
and shows the gate.

| Question | Answer |
| --- | --- |
| Does Windows authenticate the account before the app runs? | Yes. Windows signs the account in automatically. The user does not type a Windows password. |
| Is the normal desktop inaccessible before X and Y? | No. Explorer and the normal shell start in the same session. The gate is only a window above them. |
| Can the gate be bypassed? | Yes: `Ctrl + Alt + Del`, `Ctrl + Shift + Esc` (Task Manager), `Win` key, `Alt + Tab`, `Win + R`, Safe Mode, another account, WinRE. |
| Can the user terminate the app? | Yes, from Task Manager or by signing out. |
| Genuine security or visual experience? | Visual only, and it is **weaker** than today: automatic sign-in removes the real Windows password prompt and stores the account secret on disk. Microsoft states that an administrator can easily retrieve and decrypt the stored automatic-logon secret. |
| Preserves the existing profile? | Yes. |
| After crash, reboot, update or failed sign-in? | After a crash the desktop is simply available. After a reboot Windows signs in again automatically. Holding Shift at boot cancels automatic sign-in for that boot. A Windows Update may replace or restart the shell and startup apps. |

**Verdict:** technically works on Home, but it removes the real Windows sign-in
barrier and does not meet the "desktop unavailable before X and Y" requirement.
The safety rules also forbid enabling automatic sign-in. **Not recommended.**

### Option B — Windows automatic sign-in, then a controlled custom shell

**How it works.** Automatic sign-in starts the account, and Windows starts the
custom application as the shell instead of `explorer.exe`. After both passcodes
succeed, the app starts `explorer.exe`.

| Question | Answer |
| --- | --- |
| Does Windows authenticate the account before the app runs? | Yes, by automatic sign-in. |
| Is the normal desktop inaccessible before X and Y? | Partly. Explorer is not started by Windows. But Microsoft states Shell Launcher does not prevent a user from accessing other desktop applications and system components. |
| Supported on Windows 11 Home? | **No.** Shell Launcher supports only Enterprise, Enterprise LTSC, Education, IoT Enterprise and IoT Enterprise LTSC. |
| Bypasses | `Ctrl + Alt + Del`, Task Manager, keyboard shortcuts, Safe Mode, another account, WinRE. |
| Genuine security? | No. Shell Launcher is a configuration feature, not a security boundary. Microsoft pairs it with other controls such as AppLocker for kiosk use. |
| Profile preserved? | Yes, if Explorer is started again correctly. A broken custom shell makes the desktop hard to reach. |
| After crash or failed authentication? | Shell Launcher can restart or reboot the shell based on exit code. A bad shell can leave the account without a usable desktop. |

**Verdict:** closest to the written sequence in principle, but **not supported on
Windows 11 Home** and still not access control. Not available without a Windows
edition change and different security design. **NO-GO on Home.**

### Option C — Replace Explorer with a custom shell through supported facilities

**How it works.** Same result as Option B, configured through the documented shell
facility (Shell Launcher through the Assigned Access CSP or Shell Launcher WMI
provider).

**Finding:** the only documented, supported facility for replacing the default
shell is Shell Launcher, plus the related Assigned Access configuration. Both
exclude Windows 11 Home. Editing the `Shell` value under the Winlogon key to point
at a custom program is not a supported way to build a custom shell, has no restart
or exit-code handling, and breaks for other users. The safety rules forbid modifying
Winlogon or Shell registry settings. Explorer is also not a security boundary; any
administrator process can start `explorer.exe` directly.

**Verdict:** **NO-GO.** Not supported on Home and not a security control even on
supported editions.

### Option D — Custom desktop launcher that starts Explorer after verification

**How it works.** Keep Windows sign-in unchanged. At logon, a normal user-mode
startup application starts automatically. It shows the full-screen click-to-enter
gate with hidden passcodes X and Y. After both succeed it starts or reveals the
desktop, for example by starting `explorer.exe` when it is not running.

Two variants must be kept separate:

- **D1 — gate above the normal desktop.** Explorer starts as usual. The gate covers
  it with a full-screen topmost window. This is fully supported user-mode behavior.
  It changes nothing in Windows. The desktop and programs still run behind the
  gate, and common shortcuts can leave or replace the window.
- **D2 — launcher holds Explorer back.** The startup app stops `explorer.exe` if it
  is running and starts it only after both passcodes succeed. On Home there is no
  supported setting to stop Winlogon from starting Explorer first, so the app must
  terminate it from user mode. This is a user-mode workaround, not a supported
  shell replacement. Windows or the user can start Explorer again, Task Manager
  works, and timing can vary. It needs careful testing on a VM before use.

| Question | Answer |
| --- | --- |
| Does Windows authenticate the account before the app runs? | Yes. Windows asks for the account password at the normal Windows sign-in screen. Only after that does the gate appear. |
| Is the normal desktop inaccessible before X and Y? | D1: no, only covered. D2: visually mostly, after Explorer is stopped and restarted. Not a security control in either variant. |
| Can the gate be bypassed? | Yes: `Ctrl + Alt + Del`, Task Manager, Safe Mode, another administrator account, WinRE, and starting Explorer directly. |
| Can the user terminate the app? | Yes. It is a normal user process. A defined emergency exit route (for example a documented shortcut) is still needed for daily use. |
| Genuine security or visual experience? | Visual only. Windows already made the authentication decision before the app starts. |
| Preserves the existing profile? | Yes. It runs inside the same user profile and does not touch account data. |
| After crash, reboot, update or failed sign-in? | After a crash the normal desktop is available and startup can be tried again at next logon. A Windows update or changed startup setting may delay or skip the app; Explorer still works. A failed passcode just stays at the gate; Windows sign-in is unaffected. |

**Verdict:** **closest match available on Windows 11 Home.** Reliable for the
visual sequence, not for access control. **CONDITIONAL GO for a visual gate**,
after approval and VM tests. D2 needs extra care because it stops Explorer.

### Option E — Other supported Windows approaches

| Approach | Result |
| --- | --- |
| Assigned Access single-app kiosk | Supported only on Pro, Enterprise, Education and IoT Enterprise, not Home. It also runs a UWP app or Edge above the lock screen, not a Win32 WPF app and not a hidden two-passcode gate. Not available here. |
| Assigned Access multi-app kiosk (restricted user experience) | Same edition list, not Home. Restricts apps; it is not a custom start gate. Not available here. |
| Upgrade Windows 11 Home to Pro | Pro adds Assigned Access but **not** Shell Launcher. The WPF app still cannot be the supported shell. Not a fix for this design. |
| Upgrade to Enterprise or Education | Shell Launcher becomes available, but it still does not provide access control by itself and needs a different security design (AppLocker, policies, recovery plan). Large change, not approved, and not a security boundary for this gate. |
| Scheduled task at logon / startup folder / Run key / startup app | Supported on Home and useful to start the Option D gate. It is only a launch method, not a lockdown. |
| Services or drivers as the gate | Would need administrator-level install, still runs after Windows authentication, and cannot block a console user session securely without supported shell lock features. High risk, out of scope. |
| Windows Hello PIN or stronger sign-in for real security | Supported where available, but it replaces the Windows sign-in UX rather than adding a hidden two-step gate. Windows Hello may not be configured on the target machine. |

## 5. Side-by-side comparison

| Criterion | A: Auto sign-in + startup app | B: Auto sign-in + custom shell | C: Shell replacement | D: Startup gate launcher | E: Other |
| --- | --- | --- | --- | --- | --- |
| Windows authenticates first | Yes, automatic | Yes, automatic | Yes, automatic | Yes, at normal sign-in screen | Yes |
| Supported on Windows 11 Home | Yes, but not recommended | **No** | **No** | Yes | Kiosk: **No**; upgrade: separate cost/scope |
| Desktop blocked before X and Y | No | Partly | Partly | Visual only (D2 stops Explorer from user mode) | No |
| Removes real Windows password prompt | **Yes — security loss** | **Yes — security loss** | **Yes — security loss** | No | No |
| Secrets stored for autologon | Yes (administrator can recover) | Yes | Yes | No | No |
| Profile preserved | Yes | Yes | Yes | Yes | Yes |
| Crash recovery | Desktop available | Custom shell fails | Custom shell fails | Desktop or next logon available | Varies |
| Genuine security boundary | No | No | No | No | No |
| Matches written sequence | Partly | Closely | Closely | Closely (D2); visually (D1) | No |

## 6. Recommended post-logon architecture

**Recommended:** Option D, with **normal Windows sign-in kept active** — do not
enable automatic sign-in.

- Windows stays the only real authentication. The user signs in with the normal
  Windows password at the real Windows sign-in screen. Windows Hello or a stronger
  sign-in option can be added later with approval.
- A user-mode startup app runs in the user session after logon and shows the
  full-screen click-to-enter hidden two-passcode experience.
- After both passcodes succeed, the app starts or reveals the normal desktop and
  `explorer.exe`.
- The app is clearly described as a **visual gate**, not as Windows authentication.
  It must have a documented exit path and must never block recovery or Windows
  sign-in.
- D1 (gate covers the desktop) is the safe, supported baseline. D2 (stop Explorer
  until passcodes pass) is the version that most closely matches "desktop not
  available before X and Y", but it is a user-mode workaround on Home and needs
  dedicated VM testing before any use on the local machine.
- Do not use automatic sign-in to hide the Windows sign-in screen. It stores the
  account password on disk and lets anyone with the local machine reach the signed-in
  session without a Windows password.

**What this achieves:** the visual sequence — Windows sign-in, then the custom
click-to-enter gate with hidden X and Y, then the normal desktop with the same
profile, files and apps.

**What this does not achieve:** a pre-logon gate, a mandatory security barrier, or
protection against a local administrator. See `docs/21-security-and-bypass-analysis.md`.

## 7. What must be true before any implementation

1. The user approves the post-logon visual-gate design and accepts that it is not a
   security boundary.
2. The user approves the specific startup method and the D1 or D2 behavior.
3. A disposable Windows 11 Home VM is used first, with the checklist in
   `docs/12-vm-testing-environment.md` and `docs/22-recovery-and-rollback.md`.
4. Every bypass and failure case in `docs/21-security-and-bypass-analysis.md` is
   recorded on the VM before a change to the local machine.
5. Any change to the local machine (startup entry, app configuration, optional
   Windows hardening) is approved separately.

## 8. No changes made in this phase

- No automatic sign-in was enabled.
- No account, password, account type or policy was changed.
- No Winlogon, `Shell`, startup or Shell Launcher setting was changed.
- Explorer was not replaced and no shell configuration was applied.
- No Credential Provider was installed or registered.
- No file was added to the Startup folder or Run key on the local machine.

## References

- Shell Launcher overview (editions; "doesn't prevent access to other desktop applications and system components") — https://learn.microsoft.com/en-us/windows/configuration/shell-launcher/
- Shell Launcher overview (Assigned Access docs) — https://learn.microsoft.com/en-us/windows/configuration/assigned-access/shell-launcher
- Assigned Access CSP (ShellLauncher supported editions) — https://learn.microsoft.com/en-us/windows/client-management/mdm/assignedaccess-csp
- Assigned Access overview — https://learn.microsoft.com/en-us/windows/configuration/assigned-access/overview
- Windows kiosk configuration options — https://learn.microsoft.com/en-us/windows/configuration/kiosk
- Autologon (Sysinternals; LSA secret warning) — https://learn.microsoft.com/en-us/sysinternals/downloads/autologon
- Protecting the Automatic Logon Password — https://learn.microsoft.com/en-us/windows/win32/secauthn/protecting-the-automatic-logon-password
- Configure Windows to automate logon — https://support.microsoft.com/en-us/help/324737/how-to-turn-on-automatic-logon-in-windows
- Winlogon Automatic Restart Sign-On (ARSO) — https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/manage/component-updates/winlogon-automatic-restart-sign-on--arso-
- WindowsLogon Policy CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-windowslogon
