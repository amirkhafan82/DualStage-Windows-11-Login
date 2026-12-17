# 20 — Windows 11 Home Shell and Startup Compatibility

**Status:** documentation research plus read-only host findings. Nothing was changed
or tested on the local machine.
**Host platform:** Windows 11 Home x64.
**Date:** December 17, 2026.
**Related:** `docs/14-host-environment-investigation.md`,
`docs/19-post-logon-gate-architecture.md`, `docs/21-security-and-bypass-analysis.md`.

## 1. Why edition support matters

Many shell and kiosk features are licensed by Windows edition. Microsoft's kiosk
overview and feature docs list supported editions. Windows 11 Home is **not** on the
supported list for Shell Launcher, Assigned Access or kiosk mode. The target machine
runs Windows 11 Home, so those features cannot be used without changing the
edition.

## 2. Feature matrix for Windows 11 Home

| Feature | Official supported editions | Supported on Windows 11 Home? | Method | Use for this project |
| --- | --- | --- | --- | --- |
| Shell Launcher v1/v2 | Enterprise, Enterprise LTSC, Education, IoT Enterprise, IoT Enterprise LTSC | **No** | Assigned Access CSP `ShellLauncher` node (auto-enables the feature), Shell Launcher WMI provider (feature must be enabled first), or Group Policy in supported editions | Cannot replace Explorer on Windows 11 Home. Not used. |
| Assigned Access — single-app kiosk | Pro, Enterprise, Enterprise LTSC, Education, IoT Enterprise, IoT Enterprise LTSC | **No** | Settings, PowerShell `Set-AssignedAccess`, or Assigned Access CSP | Runs a UWP app or Edge above the lock screen, not a WPF app. Not available. |
| Assigned Access — multi-app kiosk (restricted user experience) | Same as single-app kiosk | **No** | Assigned Access CSP `Configuration` XML | Restricts apps; not a gate. Not available. |
| Custom shell through Group Policy "Custom user interface" | Tied to Shell Launcher support; `gpedit.msc` is not included in Home | **No** | Local Group Policy / registry policy | Not a supported path on Home. Not used. |
| Editing `Winlogon\Shell` directly | Not a supported way to create a custom shell | Not supported | Registry edit | Forbidden by project safety rules. Not used. |
| Automatic sign-in (Autologon, `netplwiz`, Sysinternals Autologon) | All editions, including Home | **Yes** (documented convenience feature) | `netplwiz`, Sysinternals Autologon, or Winlogon registry values | Works, but stores the account secret and removes the real Windows prompt. Forbidden in this phase and not recommended. |
| Automatic Restart Sign-On (ARSO) | Windows client, tied to Windows Update restarts | Available on supported builds | Policy `WindowsLogon` | Windows may sign the user in automatically after some restarts and lock the session. Not controlled by this project. |
| Startup folder | All editions | **Yes** | Shortcut in the user's Startup folder or common Startup folder | Supported launch method for the gate. |
| Run registry key | All editions | **Yes** | `HKCU`/`HKLM` `...\CurrentVersion\Run` | Supported launch method, but easy to bypass and common in malware. Needs user approval. Not used. |
| Startup apps in Settings | All editions | **Yes** | Packaged apps / StartupTask, managed in Settings > Apps > Startup | User can disable the app in Settings. |
| Task Scheduler "At log on" task | All editions | **Yes** | Task Scheduler | Supported launch method; more robust than a Startup shortcut but still user-controllable. |
| Windows service | All editions | **Yes** | Service Control Manager | Starts at boot as SYSTEM, before logon; cannot show the user UI on the secure desktop and would need administrator install. Out of scope and high risk. |
| Windows Hello PIN | All editions | Available where hardware and account allow; requires local configuration | Settings > Accounts > Sign-in options | Supported strong sign-in alternative only if offered for this local account. Not a two-passcode gate. |
| Credential Provider tile (from earlier phases) | Provider API is documented for all editions; Home behavior **unverified** | Unverified | COM registration | Not part of this phase. No provider exists or is registered. |

## 3. What Microsoft says about these features

- **Shell Launcher replaces the default shell after sign-in.** It is a kiosk and
  custom-experience feature for Enterprise, Education and IoT Enterprise. Microsoft
  also states that Shell Launcher **does not prevent a user from accessing other
  desktop applications and system components**; other controls such as AppLocker are
  needed for that.
- **Assigned Access single-app kiosk** runs a UWP app or Microsoft Edge above the
  lock screen and restarts it if it closes. Its supported edition list starts at
  Pro; Home is not included.
- **The Assigned Access CSP `ShellLauncher` node** lists Enterprise, Education and
  IoT Enterprise/LTSC, and states that Shell Launcher is not supported in Pro. Home
  is not listed at all.
- **Autologon** is a documented convenience feature for all client editions. The
  password is stored as an LSA secret (or, with the legacy registry values, as
  plain text) and Microsoft warns that an administrator can easily retrieve and
  decrypt it. Holding Shift at boot cancels automatic sign-in for that boot.
- **ARSO** is different from user-configured automatic sign-in: Windows saves
  credentials for a Windows Update restart, signs the user in and often locks the
  session. It may affect the boot experience regardless of this project.

## 4. Windows 11 Home: what this means in practice

1. There is **no supported way on Home to make the WPF app the Windows shell**.
   Explorer starts as usual at sign-in.
2. A normal user-mode startup app **can** start automatically at logon. This is
   supported on Home through the Startup folder, a Run key, a startup app entry or a
   Task Scheduler logon task.
3. That app can cover the screen and can choose when to start or reveal Explorer.
   It cannot change what Windows itself starts.
4. Home cannot use Shell Launcher or Assigned Access. Upgrading to Pro adds Assigned
   Access but **not** Shell Launcher. Only Enterprise or Education add Shell Launcher,
   and even then it is a configuration feature, not an access-control boundary.
5. Group Policy editor is not included in Home. Some policy settings can be applied
   by direct registry writes, but the project forbids modifying Winlogon, Shell and
   security policies in this phase, and an unsupported registry shell edit is not an
   acceptable design.

## 5. Items to verify on a disposable Windows 11 Home VM before any local machine change

- [ ] Exact Windows 11 Home edition/build matches the target machine (`winver`, edition ID).
- [ ] Startup folder shortcut starts the WPF app at logon in the user session.
- [ ] Task Scheduler logon task starts the WPF app at logon.
- [ ] Startup app entry is visible in Settings > Apps > Startup and can be disabled.
- [ ] Order and timing: Explorer starts before the startup app; measure the visible
      delay between desktop appearance and gate window.
- [ ] Whether the gate can reliably cover the taskbar, Start and secondary monitors.
- [ ] Behavior of `Ctrl + Alt + Del`, `Ctrl + Shift + Esc`, `Win` key, `Alt + Tab`,
      `Win + R` while the gate is shown.
- [ ] Behavior when the app crashes or is ended from Task Manager.
- [ ] Behavior after a reboot, a sign-out/sign-in, a Windows Update and Safe Mode.
- [ ] Confirm Shell Launcher and Assigned Access are absent or not configurable on
      Home (expected: not supported).
- [ ] Confirm Explorer restart behavior if a D2 launcher stops `explorer.exe`.

## 6. No changes made

The edition check and Feature lists above come from the official Microsoft
documentation and the earlier read-only host inspection. No feature, edition,
policy, shell value, startup entry or account was changed.

## References

- Shell Launcher overview — https://learn.microsoft.com/en-us/windows/configuration/shell-launcher/
- Shell Launcher overview (Assigned Access) — https://learn.microsoft.com/en-us/windows/configuration/assigned-access/shell-launcher
- Configure Shell Launcher — https://learn.microsoft.com/en-us/windows/configuration/shell-launcher/configure
- Assigned Access CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/assignedaccess-csp
- Assigned Access overview — https://learn.microsoft.com/en-us/windows/configuration/assigned-access/overview
- Windows kiosk options — https://learn.microsoft.com/en-us/windows/configuration/kiosk
- Autologon — https://learn.microsoft.com/en-us/sysinternals/downloads/autologon
- Protecting the Automatic Logon Password — https://learn.microsoft.com/en-us/windows/win32/secauthn/protecting-the-automatic-logon-password
- Winlogon Automatic Restart Sign-On (ARSO) — https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/manage/component-updates/winlogon-automatic-restart-sign-on--arso-
- WindowsLogon Policy CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-windowslogon
