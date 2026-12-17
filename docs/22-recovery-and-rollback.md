# 22 — Recovery and Rollback for a Post-Logon Gate

**Status:** design only. Nothing was installed, configured or removed on the
local machine.
**Date:** December 17, 2026.
**Scope:** the post-logon visual gate (Option D in
`docs/19-post-logon-gate-architecture.md`) and rollback of any future startup entry,
app configuration or optional host change.
**Related:** `docs/13-recovery-architecture.md`,
`docs/14-host-environment-investigation.md`,
`docs/21-security-and-bypass-analysis.md`.

## 1. Core principle

The post-logon gate is a normal user-mode startup app. Windows sign-in, the
account, the profile and the files do **not** depend on it. Recovery must never
depend on the gate, and the gate must be removable from inside Windows without
touching system providers, Winlogon, shell values or account data.

Because the gate runs **after** Windows sign-in, a broken gate cannot block the
Windows sign-in screen. It can only cover or disturb the desktop session after a
successful sign-in.

## 2. Host risk factors that affect recovery

| Potential finding | Recovery effect | Allowed action now |
| --- | --- | --- |
| The signed-in account may have administrator rights | It can remove or bypass any user-mode gate. | Do not change account rights without approval. |
| An additional administrator account may exist | It can be an independent admin path if credentials are known and tested. | Test on the VM first; do not change accounts without approval. |
| Disk encryption may be off | Offline disk access may be possible without a recovery key. | Enable encryption only with approval and save the key offline first. |
| Windows Hello may not be configured | Only the account password may be available. | Do not change Windows Hello without approval. |
| Secure Boot and TPM state may vary | Required for modern encryption and security features. | Leave unchanged without approval. |
| No project startup entry exists yet | Nothing to remove yet. | Keep it that way in this phase. |

## 3. Emergency access during a running gate

If the gate misbehaves or the passcodes are forgotten:

1. Press `Ctrl + Alt + Del`. The Windows security screen opens above the gate.
2. Choose **Task Manager** (or start `explorer.exe` from Run new task), or choose
   **Sign out** / **Lock** / **Switch user** as appropriate.
3. Sign in again with the real Windows password. Remove the startup entry (section 4).
4. For a documented daily-use path, define one emergency exit shortcut in the app
   and document it in the recovery notes. This is a convenience path, not a security
   feature; anyone who can use the keyboard can use it.

Never make the app ignore `Ctrl + Alt + Del`, Task Manager, sign-out or Safe Mode.

## 4. Rollback: remove the gate

Perform these as the signed-in user unless noted. No administrator
rights are needed for the user's own Startup folder or `HKCU` Run key.

### 4.1 If the gate uses the Startup folder

1. Open `shell:startup` (Run box) for the user's Startup folder, or
   `shell:common startup` for the all-users folder (needs administrator).
2. Delete only the shortcut for `DualStage.Login` (or the planned startup name).
3. Sign out and sign in again. Windows should start with the normal desktop and no
   gate.

### 4.2 If the gate uses the Run registry key

1. Open Registry Editor.
2. For the current user: `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
   For all users (administrator): `HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run`.
3. Delete only the value that points to the project executable. Do not delete
   other values or the key itself.
4. Sign out and sign in again.

### 4.3 If the gate uses a Task Scheduler logon task

1. Open Task Scheduler, select **Task Scheduler Library**.
2. Find only the task created for this project (for example `DualStage Post-Logon Gate`).
3. Choose **Disable**, then **Delete** after confirmation.
4. Sign out and sign in again.

### 4.4 If the gate is a startup app entry in Settings

1. Open Settings > Apps > Startup.
2. Turn the project app off.
3. Sign out and sign in again.

### 4.5 Remove the app and its data

1. Close the app if it is running.
2. Delete the application folder (wherever it was copied).
3. Optional: delete `%LOCALAPPDATA%\DualStageLogin` (logs). Logs contain no passcodes.
4. The user profile, documents, apps and Windows settings stay as they are.

## 5. Safe Mode and other accounts

- **Safe Mode** with minimal drivers normally does not start standard startup apps.
  Use it if the normal session cannot be used. Sign in with an administrator
  account and remove the startup entry.
- **An additional administrator account** may exist on the machine. Verify its
  credentials before relying on it as an independent recovery path.
- **Another administrator account** is the planned recovery path. It is not created
  yet in this phase; creating and testing one needs approval.

## 6. WinRE offline rollback (only if Windows cannot reach the desktop)

Use this only when normal sign-in or Safe Mode is not possible. It is the same
approach as `docs/13-recovery-architecture.md`.

1. Enter WinRE: Settings > System > Recovery > Advanced startup, or Shift+Restart,
   or interrupt startup three times, or boot from Windows installation media.
2. Choose **Troubleshoot > Advanced options > Command Prompt**.
3. If disk encryption is enabled later, enter the saved BitLocker recovery key.
   If encryption is off, WinRE opens the volumes without a key.
4. Load the offline SOFTWARE hive (drive letter may differ in WinRE):
   `reg load HKLM\OFFLINE C:\Windows\System32\config\SOFTWARE`.
5. Inspect only the project startup value under
   `HKLM\OFFLINE\Microsoft\Windows\CurrentVersion\Run` (or the all-users Startup
   folder / `SCHEDULED TASKS` folder on disk) and delete **only** the project entry.
6. Unload the hive: `reg unload HKLM\OFFLINE`. Restart.
7. Sign in with the normal Windows password and confirm the desktop starts without
   the gate.

Safety rules: never delete the Run key itself, never delete other startup values,
never edit Winlogon, Shell, credential providers, account password hashes or
BitLocker/Secure Boot settings, and never add accounts from WinRE.

## 7. Rollback of other changes (only if ever approved)

| Change | Rollback | Status today |
| --- | --- | --- |
| Automatic sign-in (not recommended, forbidden in this phase) | Run `netplwiz` and restore the "Users must enter a user name and password" checkbox, or run Sysinternals Autologon and choose **Disable**, or remove only the project's `AutoAdminLogon`/`DefaultUserName`/`DefaultPassword` values. Then test a full reboot and Windows sign-in. | Not enabled in this phase. |
| Device encryption / BitLocker (future, approved separately) | Do not decrypt casually. Keep the recovery key offline. Test key access in WinRE on the VM first. | Not enabled in this phase. |
| Second administrator account (future, approved separately) | Keep it as a recovery account. Remove only if another tested recovery path exists. | Not created in this phase. |
| Windows Hello PIN (future, approved separately) | Manage from Settings > Accounts > Sign-in options. | Not configured in this phase. |
| App configuration changes (passcodes, shortcuts, new startup method) | Revert `appsettings.json` or the source change in Git and redeploy. Keep passcode records offline in a password manager. | No runtime change yet. |

## 8. Recovery drills (do these on a disposable VM first)

- [ ] Gate starts at logon from the chosen startup method.
- [ ] `Ctrl + Alt + Del` opens the Windows security screen over the gate.
- [ ] Task Manager can end the gate; the desktop is available afterwards.
- [ ] Signing out and back in shows normal Windows sign-in, then the gate again.
- [ ] Removing the Startup folder shortcut (or Run value or task) stops the gate
      after the next sign-in.
- [ ] Safe Mode reaches an administrator desktop without the gate.
- [ ] A second administrator account can sign in and remove the startup entry.
- [ ] If D2 stops Explorer: killing the gate leaves Explorer running or startable.
- [ ] A failed passcode leaves Windows sign-in and recovery untouched.
- [ ] VM snapshot restore returns the VM to the pre-test state.
- [ ] Only after all VM drills pass: plan a timed test on the local machine with
      an explicit rollback step prepared and an explicit approval.

## 9. Stop conditions

Stop all work and roll back if any of these occurs:

- Windows sign-in is affected in any way.
- The desktop or Explorer cannot be reached after the gate is closed, killed or
  removed.
- `Ctrl + Alt + Del`, Task Manager, Safe Mode or another account stops working.
- A passcode or password appears in a log, file or screen where it should not be.
- A change needs editing Winlogon, `Shell`, credential providers, account types or
  policies.

## References

- Windows Recovery Environment technical reference — https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/windows-recovery-environment--windows-re--technical-reference?view=windows-11
- Windows recovery options (Microsoft Support) — https://support.microsoft.com/en-us/windows/experience/backup-recovery/recovery-options-in-windows
- Recovery options in Windows — https://support.microsoft.com/en-us/windows/experience/backup-recovery/recovery-options-in-windows
- Autologon — https://learn.microsoft.com/en-us/sysinternals/downloads/autologon
- BitLocker recovery overview — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview
- Back up your BitLocker recovery key — https://support.microsoft.com/en-US/Windows/Security/Encryption/back-up-your-bitlocker-recovery-key
