# 21 — Security and Bypass Analysis

**Status:** analysis only. No test was run on the local machine.
**Date:** December 17, 2026.
**Rule:** a post-logon application is **not** a pre-logon authentication mechanism.
Never describe it as Windows authentication or as a security boundary.

## 1. The security question in one paragraph

The user signs in to Windows first. Windows then creates the desktop session for
the signed-in user. If that account has administrator rights, the custom
application runs with those same rights. After that point the custom application
is an ordinary program running with the user's own rights. It can cover
the screen and control when it starts Explorer, but it cannot take away rights the
user already has. So the gate gives a **controlled visual experience** only. It
does not protect the account, the files or the device from anyone who has the
account password, the account session, or physical access with recovery tools.

## 2. What Windows protects and what it does not

| Layer | Who controls it | Effect on the custom gate |
| --- | --- | --- |
| Windows sign-in (Winlogon, LSA, Credential Providers) | Windows | Runs **before** the gate. Real authentication happens here. The gate cannot change it. |
| Desktop session (signed-in user, possibly administrator) | Windows, user token | The gate runs inside this session with the same rights as the user. |
| Explorer and normal desktop | Windows shell | Starts automatically on Home. The gate can only cover it or stop it from user mode. |
| Secure desktop (`Ctrl + Alt + Del`) | Windows | Always available. The gate cannot block it. |
| Other accounts and recovery | Windows | Always available at the sign-in screen, Safe Mode and WinRE. |

## 3. Required questions for each architecture

### A. Automatic sign-in + custom startup app

| Question | Answer |
| --- | --- |
| Does Windows authenticate before the app runs? | Yes. Windows signs the account in automatically with stored credentials. |
| Is the normal desktop really inaccessible before X and Y? | **No.** Explorer starts in the same session. The gate is only a window on top. |
| Can Task Manager, Ctrl+Alt+Del, Safe Mode, another session or recovery tools bypass it? | **Yes.** All of them. |
| Can the user terminate the app? | Yes, from Task Manager or by signing out. |
| Genuine security or visual experience? | Visual only, and the automatic sign-in **reduces** security: the Windows password prompt is gone and the account secret is stored on disk; Microsoft warns an administrator can recover it. |
| Does it preserve the existing profile? | Yes. |
| What happens after a crash, reboot, update or failed authentication? | Crash: normal desktop is exposed. Reboot: automatic sign-in again; holding Shift cancels it for that boot. Update: may restart the shell or skip startup apps. Failed passcode: the gate stays, the desktop is still behind it. |

### B. Automatic sign-in + controlled custom shell

| Question | Answer |
| --- | --- |
| Does Windows authenticate before the app runs? | Yes, by automatic sign-in. |
| Is the normal desktop inaccessible before X and Y? | Explorer is not started by Windows, but Microsoft states Shell Launcher does not prevent access to other desktop apps and system components. Not a real barrier. |
| Bypass by Task Manager, Ctrl+Alt+Del, Safe Mode, another session or recovery? | **Yes.** Task Manager can start `explorer.exe`. Ctrl+Alt+Del, Safe Mode, another account and WinRE remain available. |
| Can the user terminate the app? | Yes. Shell Launcher then follows its configured exit action (restart shell, restart device or shut down). |
| Genuine security or visual experience? | Visual/configuration only. Microsoft pairs it with other controls such as AppLocker for real kiosk restrictions. |
| Profile preserved? | Yes, if Explorer is started again correctly. |
| After crash, reboot, update or failed authentication? | A crashing or hanging custom shell can leave the account with no usable desktop until recovery. Updates can break the shell. Failed passcode is handled by the app only. |
| Supported on the local machine? | **No.** Windows 11 Home does not support Shell Launcher. |

### C. Replacing Explorer through supported facilities

Same as B. There is no other supported facility on Home. A registry `Shell` edit is
unsupported, forbidden by the project rules, lacks restart handling, and is still
bypassable. **NO-GO.**

### D. Startup gate launcher (recommended visual design)

| Question | Answer |
| --- | --- |
| Does Windows authenticate before the app runs? | **Yes.** Normal Windows sign-in happens first with the real password. The account is already signed in when the gate appears. |
| Is the normal desktop really inaccessible before X and Y? | D1 (gate covers desktop): **no**, only covered. D2 (launcher stops Explorer until success): during normal flow Explorer is not visible, but this is a user-mode workaround, not a Windows shell replacement. It is not access control. |
| Bypass by Task Manager, Ctrl+Alt+Del, Safe Mode, another session or recovery? | **Yes.** See section 4. |
| Can the user terminate the app? | Yes. Task Manager, sign-out, or the documented exit shortcut. |
| Genuine security or visual experience? | **Visual only.** Windows did the real authentication before the app started. |
| Profile preserved? | Yes. Same account and profile; no account data is touched. |
| After a crash, reboot, update or failed authentication? | Crash: app exits, normal desktop is available; it starts again at next logon. Reboot: app runs again at logon. Update: startup may be delayed, skipped or the app may need a new build; Explorer and Windows sign-in still work. Failed passcode: user stays at the gate; Windows sign-in and recovery are unaffected. |

### E. Other approaches

| Approach | Security result |
| --- | --- |
| Assigned Access kiosk | Not supported on Home. On supported editions it is a UWP/Edge kiosk above the lock screen, still bypassable with recovery and not the requested WPF gate. |
| Upgrade to Pro / Enterprise | Changing edition does not turn this gate into a security boundary. Shell Launcher on Enterprise is still a configuration feature that needs extra controls. |
| Service or driver | Runs as SYSTEM, needs administrator install, wide attack surface, cannot replace the secure desktop UI. High risk; not recommended. |
| Custom Credential Provider (earlier phases) | The only true pre-logon position, but enforcement with supported APIs is NO-GO. See `docs/11-authentication-architecture-comparison.md`. |

## 4. Bypass methods that work against a post-logon gate

These methods apply to Options A, B (if available), C and D. They are expected
behavior of Windows, not defects to patch with unsafe hooks.

| Method | What happens | Can the gate stop it? | Notes |
| --- | --- | --- | --- |
| `Ctrl + Alt + Del` | Windows security screen appears (Lock, Switch user, Sign out, Task Manager). | No. | The app cannot block the secure desktop; keyboard hooks are not acceptable. |
| Task Manager (`Ctrl + Shift + Esc` or from the security screen) | Starting a new task such as `explorer.exe` shows the desktop; the app can be ended. | No. | If the user is a local administrator, the desktop can be exposed. |
| `Win` key, Task View, `Alt + Tab`, `Win + R`, `Win + E` | Start menu, other windows, Run box and File Explorer appear over or beside the gate. | Only partly, by hiding keys inside the app. Other input paths remain. | Full keyboard blocking is unreliable and not a security control. |
| Start Explorer directly | `explorer.exe` starts the normal desktop. | D2 can stop it again while the gate runs, but cannot prevent an administrator from using it. | Stopping Explorer repeatedly can break shell behavior. |
| Safe Mode | Startup apps may not run; desktop is available with administrator account. | No. | Safe Mode is a recovery path and must stay available. |
| Another administrator account | An additional administrator account may exist; it is a separate session. | No. | This is a legitimate recovery path. Never remove it without a replacement. |
| Another user session / Switch user | Second session gets its own desktop and gate (or none). | No. | Fast user switching is normal Windows behavior. |
| Remote Desktop or remote management | A signed-in administrator can access the machine remotely. | No. | Not controlled by the gate. |
| Sign out or restart | Ends the process and returns to Windows sign-in. | No. | At next logon the gate starts again if startup still points to it. |
| WinRE or bootable media | Offline changes to startup entries, files, accounts and (if disk encryption is off) the disk itself. | No. | If disk encryption is off, offline access is easier. |
| Edit or delete the startup entry | User can disable the app in Settings, Startup folder or Task Scheduler. | No. | A user with the password can always remove the gate. |
| Edit `appsettings.json` or the app files | Passcodes are stored in a plain configuration file. | No. | The hidden two-step flow is a visual choice, not secret protection. |
| Read the disk or copy the profile | If disk encryption is off, files are readable offline. | No. | Independent of the gate. See host-hardening recommendation. |

## 5. Crash, reboot, update and failure behavior

| Event | Expected result with Option D | Risk |
| --- | --- | --- |
| App crashes | Gate closes; desktop is available. | Gate skipped for this session. Windows sign-in unaffected. |
| App hangs | Desktop is covered but unresponsive; Task Manager or `Ctrl + Alt + Del` is needed. | User confusion; keep an emergency exit route and a timeout design. |
| Failed passcode | Generic error, stay at the gate. No Windows lockout. | None to Windows; the gate itself can be bypassed. |
| Reboot / sign-out | Normal Windows sign-in, then gate again at logon. | None if startup entry is correct. |
| Windows Update | Startup app may be delayed, or shortcuts/settings may need re-check. | Gate may appear late or not at all; Explorer still works. |
| Explorer restart by Windows | D2 cannot stop a restarted Explorer cleanly without re-applying. | Visual glitch only; D1 is unaffected. |
| User forgets X or Y | Windows sign-in is not affected. Startup entry can be removed (see doc 22). | Gate is removable, not a lockout. |
| App update breaks it | Desktop is available; remove or fix startup entry. | Only visual. |

## 6. Genuine controls available on the local machine

Since the post-logon gate is not a security control, real protection must come from
Windows features:

- **Disk encryption with an offline-saved recovery key.** If BitLocker/device
  encryption is off, enable it and save the recovery key offline.
- **A tested second administrator and WinRE access.** Create and test a deliberate
  recovery account with a strong password stored offline.
- **Windows Hello PIN or supported strong sign-in** where the edition and account
  offer it. Configure Hello where supported.
- **Keep the real Windows password on the account.** Do not enable automatic
  sign-in to remove that barrier.
- **Backups of important files** separate from the machine.
- **Least privilege**: use a standard account for daily work if practical. If the
  daily account is an administrator, every bypass is easier.

## 7. Rules for any future implementation

- Never call the post-logon gate "Windows authentication", "login", "secure", or
  "access control". Use "visual gate" or "prototype".
- Never block `Ctrl + Alt + Del`, Task Manager, Safe Mode, WinRE or another account.
  Blocking them would create lockout risk and is not supported.
- Never enable automatic sign-in to make the gate look stronger.
- Never remove or change the Windows password, account type or system providers.
- Always keep a documented exit route and a removal procedure.
- Never write passcodes or real passwords to logs.

## References

- Shell Launcher overview — https://learn.microsoft.com/en-us/windows/configuration/shell-launcher/
- Assigned Access overview — https://learn.microsoft.com/en-us/windows/configuration/assigned-access/overview
- Autologon (LSA secret warning) — https://learn.microsoft.com/en-us/sysinternals/downloads/autologon
- Protecting the Automatic Logon Password — https://learn.microsoft.com/en-us/windows/win32/secauthn/protecting-the-automatic-logon-password
- Credentials Processes in Windows Authentication — https://learn.microsoft.com/en-us/windows-server/security/windows-authentication/credentials-processes-in-windows-authentication
- Windows Recovery Environment technical reference — https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/windows-recovery-environment--windows-re--technical-reference?view=windows-11
- BitLocker recovery overview — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview
