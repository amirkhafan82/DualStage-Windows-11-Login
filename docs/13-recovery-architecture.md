# 13 — Independent Recovery Architecture

**Status:** design only. Nothing in this plan has been executed on the physical
laptop. No provider was registered.
**Target:** Windows 11 Home, Microsoft Account, x64.
**Host update (Dec 17, 2026):** detailed host-specific findings are kept outside
version control. See `docs/14-host-environment-investigation.md` for the sanitized
summary.
**Related documents:** `docs/09-native-integration-feasibility.md`,
`docs/10-threat-model.md`, `docs/12-vm-testing-environment.md`.

## Core principles

1. **Recovery must not depend on the custom authentication application.** If the
   custom app or provider fails, Windows sign-in and recovery must still work.
2. **Never remove or disable Microsoft's original providers.** Keep the Microsoft
   Account password tile and Windows Hello active. They are the primary recovery
   path.
3. **Never create a hidden administrator backdoor.** Every recovery account is
   visible, documented and has a strong unique password stored offline.
4. **Never bypass Windows authentication.** Recovery uses supported Windows
   recovery features: system sign-in, a second local administrator account, WinRE,
   and BitLocker recovery keys.
5. **Recovery is prepared and tested before any native test.** The user must prove
   recovery works on the disposable VM before touching the local machine.
6. **Test on a disposable VM first.** Never change the local machine's sign-in
   path in this phase.
7. **Recovery assets stay offline and separate from the device.** Do not store
   passwords or recovery keys on the same machine or in the same bag as the local machine.
8. **The custom gate is extra and optional.** It must never be the only path to
   sign in, and it must be removable offline without losing the user account or
   data.

## Recovery layers (independent of custom code)

| Layer | Mechanism | Protected by | Recovery use |
| --- | --- | --- | --- |
| 1 | Microsoft Account password provider | Windows, MSA cloud/cached sign-in | Normal sign-in and fallback if custom tile breaks. |
| 2 | Windows Hello (PIN / biometrics) | System provider, TPM | Normal unlock; alternative if password is unavailable. |
| 3 | Second local administrator account | Windows local SAM, strong offline-stored password | Sign in and remove a broken custom provider if the main user is blocked. |
| 4 | Windows Recovery Environment (WinRE) | Windows recovery partition / boot media, BitLocker key if encrypted | Offline removal of the custom provider registration or repair of sign-in. |
| 5 | BitLocker / device encryption recovery key | Saved to the test Microsoft Account and/or offline file/USB | Unlock the OS drive for WinRE or repair. |
| 6 | Reinstall / reset (last resort) | Windows installation media | Disposable VM only; on a real laptop this can cause data loss, so keep backups. |

The custom application appears in **none** of these layers. That is intentional.

## Recovery decision tree

```
Sign-in problem with custom provider
  |
  +-- Can you see and use the Microsoft Account password tile or Windows Hello?
  |     YES -> Sign in with the system provider. Then remove or disable ONLY the
  |            custom provider. Never remove system providers.
  |     NO  -> Can you sign in with the second local administrator account?
  |              YES -> Sign in there and remove ONLY the custom provider.
  |              NO  -> Boot WinRE (see WinRE procedure below).
  |
  +-- WinRE asks for a BitLocker recovery key?
  |     Use the saved recovery key (test MSA recovery key library or offline copy).
  |     If lost -> data recovery may be impossible; stop and do not modify disks.
  |
  +-- In WinRE command prompt:
        Load the offline SOFTWARE hive, inspect the custom provider entry, delete
        ONLY the custom provider key, unload the hive, reboot.
        Then sign in with a system provider / second admin and reinstall the
        provider cleanly later.
```

## Scenario-by-scenario plan

### 1. Custom provider failure

**Symptoms:** tile missing, tile shows an error, or the provider does not respond.

**Recovery:**

1. Select the Microsoft Account password tile or Windows Hello on the sign-in
   screen. These are system providers and must stay enabled.
2. Sign in normally. No Windows setting is changed by the failure itself.
3. As administrator, remove only the custom provider registration (see the
   registry location in the provider design; exact procedure is validated on the
   VM first). Do not touch any other provider key.
4. Reboot and confirm system sign-in works.

**Verify:** sign in with MSA password, sign in with Hello, lock and unlock.

### 2. Provider registration failure

**Symptoms:** custom tile does not appear after registration, or a registration
error is reported.

**Recovery:**

1. Do nothing to the system providers. Sign in normally with the MSA password or
   Windows Hello.
2. Check the registration entry and DLL path as administrator on the VM. Fix or
   remove only the custom entry.
3. If removal fails from within Windows, remove the entry offline in WinRE.

**Verify:** system providers still visible and working before reattempting.

### 3. LogonUI crash

**Symptoms:** the sign-in screen disappears, restarts, or becomes unusable after a
custom provider is installed.

**Recovery:**

1. Wait for LogonUI to restart. Windows may restart the sign-in UI automatically.
2. Use Ctrl+Alt+Delete to bring up the secure sign-in screen again.
3. If it still fails, restart the device. On restart, keep system providers and
   remove the custom provider entry before installing it again.
4. If Windows cannot reach the sign-in screen, boot WinRE and remove the custom
   provider key offline.
5. If the boot process is affected, use WinRE Startup Repair or System Restore on
   the VM. Do not change BitLocker/Secure Boot settings to "fix" a crash.

**Verify:** normal boot and sign-in with system providers after removal.

### 4. Windows update incompatibility

**Symptoms:** custom tile or provider stops working after a Windows update.

**Recovery:**

1. Sign in with the Microsoft Account password provider or Windows Hello.
2. Remove the custom provider registration until a compatible version is
   available.
3. On the VM, reinstall the clean snapshot if the update left the system unstable.
4. Re-test the provider on a VM copy with the update before returning it to any
   other machine.
5. Do not block or uninstall Windows security updates to keep the provider working.

**Verify:** after the update, system providers work and the device remains
recoverable.

### 5. Broken sign-in tile

**Symptoms:** the custom tile is shown but cannot be used (typing broken, submit
does nothing, wrong error loop).

**Recovery:**

1. Choose another tile: Microsoft Account password or Windows Hello.
2. Sign in and remove the custom provider entry as administrator.
3. If all tiles are broken, boot WinRE and remove the custom provider key offline.
4. On the VM, restore the pre-test snapshot.

**Verify:** the custom tile is gone; system sign-in works.

### 6. Forgotten custom passcodes

**Symptoms:** the user cannot pass the custom two-passcode gate.

**Recovery:**

1. Sign in with a system provider (MSA password or Windows Hello) if the custom
   gate is an optional app-level gate. If it is an optional native tile, choose the
   system tile instead.
2. Reset the custom passcodes from the app's normal configuration path, or remove
   the custom provider if it is no longer wanted.
3. If the custom gate were ever made mandatory (not allowed by the project rules),
   the account would be at risk of lockout. This is one reason the project does
   not allow a mandatory custom gate.
4. Keep a written record of custom passcodes in a password manager if a future VM
   experiment uses them; never store the real MSA password there.

**Verify:** system sign-in never depended on custom passcodes.

### 7. Microsoft Account password changes

**Symptoms:** the MSA password was changed or reset; an old stored value or custom
assumption fails.

**Recovery:**

1. Use the new MSA password at the Windows sign-in screen. If forgotten, use the
   official Microsoft account password reset flow on another device or through the
   sign-in screen's password reset option.
2. Custom code must never store or check the MSA password. If any custom
   configuration used the old password, delete it; keep custom passcodes
   independent.
3. If the device is offline, reconnect to the network for MSA password recovery.
   Test offline sign-in behavior separately on the VM.
4. A second local administrator account can still sign in to the device if the MSA
   is temporarily unavailable.

**Verify:** new MSA password works; custom gate is not tied to the MSA password.

### 8. Windows Hello availability

**Symptoms:** fingerprint/face sensor fails, PIN is forgotten, or Hello is
unavailable.

**Recovery:**

1. Use the Microsoft Account password tile. It is the supported fallback and must
   stay enabled.
2. Reset the Hello PIN or re-enroll biometrics from Settings after signing in.
3. If the user forgot the MSA password too, use the Microsoft account recovery flow
   or the second local administrator account.
4. Do not disable Windows Hello or remove its provider during troubleshooting.

**Verify:** Hello works again after re-setup and MSA password tile remains visible.

### 9. WinRE access

**Symptoms:** Windows cannot be repaired or the custom provider must be removed
offline.

**How to reach WinRE (per Microsoft docs):**

- Settings > System > Recovery > Advanced startup > Restart now; or
- Hold Shift while selecting Power > Restart; or
- Start the device and interrupt startup three times to trigger Automatic Repair;
  or
- Boot from Windows installation media and choose Repair your computer.

**Procedure (VM only, and never on the local machine in this phase):**

1. Enter WinRE, choose **Troubleshoot > Advanced options > Command Prompt**.
2. If the OS drive is encrypted, provide the BitLocker recovery key when asked.
3. Identify the Windows drive (for example `C:` or `D:` in WinRE; drive letters
   can differ).
4. Load the offline registry hive for the installed Windows (for example
   `reg load HKLM\OFFLINE C:\Windows\System32\config\SOFTWARE`).
5. Inspect only the custom provider entry under the credential provider
   registration path
   (`HKLM\OFFLINE\Microsoft\Windows\CurrentVersion\Authentication\Credential Providers`).
   Confirm the entry belongs to this project before deleting it.
6. Delete only the custom provider key (and its CLSID entry if applicable),
   unload the hive (`reg unload HKLM\OFFLINE`), and restart.
7. Sign in with a system provider or the second administrator account. Confirm the
   custom tile is gone and all system tiles remain.

**Safety rules:** never delete the credential provider framework key itself, never
delete Microsoft provider keys, never add accounts from WinRE unless following a
tested lab procedure, and never change BitLocker/Secure Boot settings to bypass
recovery.

**Verify:** WinRE reachable, BitLocker key accepted, custom key removed, normal
sign-in restored.

### 10. BitLocker / device encryption recovery

**Symptoms:** BitLocker recovery screen appears after hardware, firmware, boot, or
recovery changes; or WinRE needs the key to access the OS drive.

**Preparation on the VM:**

1. Check Settings > Privacy & security > Device encryption and, in an elevated
   command prompt, `manage-bde -status` (availability of the command may vary on
   Home; use the Settings page if the command is not present).
2. Device encryption is backed up to the Microsoft account. Use the test Microsoft
   Account in the VM and verify the recovery key is visible there. Also save a copy
   offline for the lab (for example printed or on a separate USB drive kept away
   from the VM).
3. Do not disable device encryption or Secure Boot to make testing easier.

**Recovery:**

1. Enter the 48-digit recovery key when prompted (or insert the USB key file).
2. After the OS drive unlocks, sign in with a system provider or fix the custom
   provider entry.
3. If the key is lost, the encrypted drive cannot be recovered. Keep the offline
   copy safe.
4. On a real laptop, never run experiments that change boot configuration, TPM or
   Secure Boot without a verified recovery key.

**Verify:** recovery key unlocks the VM; the key is stored away from the VM.

## Mandatory recovery checklist (complete before any native provider test)

### On the disposable VM

- [ ] Windows 11 Home x64 is installed from official media in a VM (not on the
      local machine).
- [ ] Dedicated test Microsoft Account is used; the real Microsoft Account password
      was never typed into the VM or any experimental code.
- [ ] Second local administrator account exists with a strong unique password.
- [ ] Signing in with the second local administrator account is tested and works.
- [ ] Windows Hello (PIN and/or biometrics if available) is set up and tested.
- [ ] Microsoft Account password sign-in tile is visible and works.
- [ ] WinRE is reachable (Settings > System > Recovery > Advanced startup, or
      Shift+Restart) and the command prompt is tested.
- [ ] Device encryption/BitLocker status is checked and the recovery key is saved
      both in the test Microsoft Account and offline.
- [ ] A clean snapshot exists (for example `00-clean-install`).
- [ ] A post-setup snapshot exists (for example `01-accounts-and-recovery-ready`).
- [ ] Restoring both snapshots is tested.
- [ ] A pre-provider-test snapshot exists (for example `02-pre-provider-test`).
- [ ] Recovery drill: offline registry removal of a harmless test provider key on a
      disposable clone works, and system sign-in still works afterwards.
- [ ] Recovery drill: restore snapshot and confirm sign-in works.
- [ ] Network is disconnected for tests; guest isolation (no shared folders, no
      clipboard drag-and-drop, no USB passthrough) is on.
- [ ] Test passwords and passcodes are recorded offline in a password manager, not
      on the VM.
- [ ] Stop conditions are written down: if system providers do not work, restore
      the snapshot immediately and do not continue.

### On the local machine (must stay true in this phase)

- [ ] No Credential Provider DLL is registered.
- [ ] No Winlogon, registry, credential provider, Windows Hello, BitLocker or
      Secure Boot setting was changed.
- [ ] No custom sign-in component was copied or installed.
- [ ] Recovery key and account access for the real Microsoft Account were not
      touched.
- [ ] The real Microsoft Account password was never entered into the prototype,
      test scripts or experimental code.

### Emergency stop

If anything affects the ability to sign in with a system provider:

1. Stop all testing.
2. Restore the last known-good VM snapshot.
3. If on a real machine (should not happen in this phase), use the Microsoft
   Account password provider, Windows Hello, the second local administrator
   account, WinRE, and the BitLocker recovery key in that order.
4. Do not install or register anything else until recovery is verified.

## Recovery drills and targets

| Drill | Frequency | Target result |
| --- | --- | --- |
| Sign in with MSA password provider | Every VM experiment | Works without custom provider |
| Sign in with Windows Hello | Every VM experiment | Works without custom provider |
| Sign in with second local admin | Before each provider test | Works; can remove provider entry |
| Remove custom provider offline in WinRE | Before first provider test and after each update | System sign-in restored without data loss |
| Restore snapshot | Every experiment | VM returns to known-good state quickly |
| BitLocker recovery key unlock | Before enabling any provider | Key accepted and offline copy exists |

**Recovery time targets for the VM lab:** snapshot restore in minutes; WinRE
offline removal in under 30 minutes with a tested checklist; data loss none for
successful snapshot restores. On a real machine, never proceed without these
drills completed on the VM.

## Rules that must never be broken

- Never remove or disable Microsoft's original credential providers or Windows
  Hello.
- Never create a hidden administrator account or backdoor.
- Never bypass Windows authentication.
- Never make the custom app or provider required for recovery.
- Never store or request the real Microsoft Account password in custom code.
- Never deploy to the real sign-in screen before the VM checklist and recovery
  drills pass.
- Never change BitLocker, Secure Boot or firmware security settings during this
  phase.

## Official Microsoft documentation references

- Credential Providers in Windows (system provider and recovery guidance) — https://learn.microsoft.com/en-us/windows/win32/secauthn/credential-providers-in-windows
- Credentials Processes in Windows Authentication — https://learn.microsoft.com/en-us/windows-server/security/windows-authentication/credentials-processes-in-windows-authentication
- Windows Recovery Environment (Windows RE) technical reference — https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/windows-recovery-environment--windows-re--technical-reference?view=windows-11
- Windows recovery environment (Microsoft Support) — https://support.microsoft.com/en-us/windows/experience/backup-recovery/windows-recovery-environment
- Recovery options in Windows (Microsoft Support) — https://support.microsoft.com/en-us/windows/experience/backup-recovery/recovery-options-in-windows
- BitLocker recovery overview — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview
- BitLocker recovery process — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-process
- BitLocker FAQ (startup PIN, recovery key storage) — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/faq
- Back up your BitLocker recovery key (Microsoft Support) — https://support.microsoft.com/en-US/Windows/Security/Encryption/back-up-your-bitlocker-recovery-key
- Device Encryption in Windows (Microsoft Support) — https://support.microsoft.com/en-us/Windows/Security/encryption/device-encryption-in-windows
- BitLocker device encryption (Microsoft Learn) — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker
- Reset a forgotten Microsoft account password (Microsoft Support) — https://support.microsoft.com/en-us/accounts-billing/manage/reset-a-forgotten-microsoft-account-password
- Change or reset your Microsoft account password in Windows (Microsoft Support) — https://support.microsoft.com/en-us/windows/change-or-reset-your-microsoft-account-password-in-windows-8271d17c-9f9e-443f-835a-8318c8f68b9c
- Help with the Microsoft account recovery form (Microsoft Support) — https://support.microsoft.com/en-us/accounts-billing/manage/help-with-the-microsoft-account-recovery-form
