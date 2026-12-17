# 12 — Disposable Windows 11 Home VM Test Plan

**Status:** plan only. No VM has been created, no provider built or registered, and
the local machine was not changed.
**Target guest:** Windows 11 Home x64, Microsoft Account, UEFI + Secure Boot + TPM
2.0.
**Date:** December 2026.
**Host update (Dec 17, 2026):** detailed host-specific findings are kept outside
version control. See `docs/14-host-environment-investigation.md` for the sanitized
summary.

## Hard safety rules

- Never experiment on the local machine first. The VM is the first and only test
  target in this phase.
- Never install or register a Credential Provider on the local machine.
- Never modify Winlogon, Windows sign-in policies, BitLocker, Secure Boot, or
  Windows Hello on the local machine.
- Never type the real Microsoft Account password into the VM or any test code.
  Use a dedicated test Microsoft Account for the VM.
- Keep the VM disposable: it must be restorable to a clean snapshot at any time.
- The VM must not share folders, clipboard, drives, USB devices or the network
  with the host during provider tests.
- No native provider test starts until the mandatory checklist at the end of this
  document is complete.

## 1. Virtualization software options

Choose one option based on the host's edition and capabilities. On a Windows 11
Home host, Hyper-V is not available, so use a third-party hypervisor.

| Option | Host requirement | TPM 2.0 / Secure Boot support | Notes |
| --- | --- | --- | --- |
| Oracle VirtualBox 7.2 | Windows 11 Home/Pro x64 host; virtualization enabled in UEFI; free download | Emulated TPM 2.0 (`--tpm-type=2.0`) and UEFI Secure Boot support. Windows 11 64-bit guest is supported by the vendor. | Good default choice for a Windows 11 Home host. Use a current 7.x release. |
| VMware Workstation Pro | Windows 11 Home/Pro x64 host; local host only for Windows 11 guests | Virtual TPM 2.0 and UEFI Secure Boot supported. Requires VM encryption for vTPM in Workstation. | Check current vendor licensing terms before use. |
| Hyper-V | Windows 11 Pro/Enterprise only (not available on Home) | Generation 2 VM with vTPM and Secure Boot; checkpoints | Only use if the host is Pro/Enterprise. |
| Azure / cloud VM | Needs a cloud subscription and network | Trusted launch with vTPM | Possible but unnecessary; adds cost/network dependency. Use local VM for a disposable lab. |

**Official references:** Windows 11 requirements (VM support and Home edition
requirements), Hyper-V system requirements and install page (Hyper-V not on Home),
VirtualBox user manual (Windows 11 guest, TPM 2.0), VMware Workstation Windows 11
guest/vTPM docs.

### Host prerequisites

- Windows 11 x64 host with hardware virtualization (Intel VT-x or AMD-V) enabled in
  UEFI. If it is disabled, enable it only if the host owner accepts the change;
  never change Secure Boot, TPM or BitLocker on the host for this lab.
- Recommended host resources: 16 GB RAM or more (8 GB can work with 4 GB guest, but
  is tight), 100 GB or more free SSD space, 4 logical CPUs.
- Keep the host's real Microsoft Account password out of the VM. Do not sign the
  host browser into the test account.

## 2. Windows 11 Home test environment requirements

- Windows 11 Home x64 ISO from official Microsoft software download media creation.
  The guest must be the Home edition to match the target.
- Guest must meet Windows 11 requirements (Microsoft): 2+ virtual processors, 4 GB+
  memory, 64 GB+ disk, UEFI with Secure Boot, TPM 2.0, DirectX 12/WDDM 2.0
  compatible virtual graphics.
- Windows 11 Home requires an internet connection and a Microsoft Account to finish
  first-use setup (out-of-box experience, OOBE). Plan a dedicated **test** Microsoft
  Account for the VM. Do not use the main personal account where avoidable; if
  testing the exact MSA flow requires an MSA, create a fresh test MSA with a unique
  password and its own recovery methods, and record them offline.
- Install all current Windows updates on the clean snapshot, then create the base
  snapshot. Also keep an unpatched snapshot only if needed for update-behavior
  tests.

## 3. VM configuration

Recommended settings (adjust up, not below Microsoft minimums):

| Setting | Recommended value |
| --- | --- |
| Firmware | UEFI (Generation 2 in Hyper-V) |
| Secure Boot | Enabled |
| TPM | Virtual TPM 2.0 enabled |
| CPU | 4 virtual processors (minimum 2) |
| RAM | 8 GB (minimum 4 GB) |
| Disk | 80–100 GB dynamically allocated VDI/VMDK/VHDX (minimum 64 GB) |
| Network | NAT or bridged only during installation/updates; disconnected for provider tests |
| Graphics | Default virtual adapter with 3D acceleration off if it causes issues; DirectX 12/WDDM 2.0 virtual adapter |
| Shared folders | Disabled |
| Clipboard / drag-and-drop | Disabled (bidirectional off) |
| USB passthrough | Disabled |
| Audio / camera | Disabled unless needed for Windows Hello biometric tests; use PIN if no virtual biometric device |
| Snapshots | Enabled; stored on a separate lab folder |

Notes:

- **Windows Hello in the VM:** a PIN works in a VM without special hardware.
  Biometric Hello (fingerprint/face) may not be available in the VM; test PIN and
  document that biometric behavior needs physical hardware later. Do not remove
  Hello.
- **Device encryption in a VM:** Windows 11 Home may turn on device encryption if
  the vTPM and Secure Boot are present. Check Settings > Privacy & security >
  Device encryption. Save the recovery key to the test Microsoft Account and also
  offline. Never disable encryption just to simplify testing.

## 4. Installation steps

1. Install the hypervisor. Do not change host Windows sign-in settings.
2. Create a new VM with the settings in section 3. Attach the Windows 11 Home ISO.
3. Install Windows 11 Home. At OOBE, connect to the network only as needed and sign
   in with the dedicated test Microsoft Account. Use a unique test password, not
   the real MSA password.
4. Complete updates until no updates remain. Reboot.
5. Check activation/edition: `winver` should show Windows 11 Home, x64.
6. Disable VM guest integrations that leak host data: shared folders, shared
   clipboard, drag-and-drop, USB redirection.
7. Create test accounts and recovery assets (section 6).
8. Verify WinRE and BitLocker recovery (section 7).
9. Disconnect the network adapter or turn off the VM network for tests.
10. Take the snapshots in section 5.

## 5. Snapshots

Use clear names and notes. Keep snapshots small and purposeful.

| Snapshot name | When to create | Purpose |
| --- | --- | --- |
| `00-clean-install` | Right after Windows 11 Home install + updates, before test accounts | Restore a fresh OS if later setup is corrupted. |
| `01-accounts-recovery-ready` | After test MSA, second admin, Hello PIN, WinRE and BitLocker key verification | Known-good baseline with all recovery layers. |
| `02-pre-provider-test` | Immediately before installing/registering any test provider | Fast rollback for every provider experiment. |
| `99-provider-test-pass` | Only after a specific test passes and is documented | Optional checkpoint for successful test stages. |

Snapshot rules:

- Take snapshots only while the VM is shut down or paused consistently (follow
  hypervisor guidance).
- Before each experiment, restore `02-pre-provider-test` or clone it, so tests
  never run on a dirty state.
- Do not store snapshots on the same physical disk backup as the host's recovery
  media; keep them in a clearly labelled lab folder.
- Test restoring `00` and `01` at least once before any provider test.
- Snapshot restore is the primary recovery for the VM; do not rely on the
  in-guest Windows only.

## 6. Test account preparation

1. **Test Microsoft Account (primary):**
   - Create or use a dedicated test Microsoft Account (for example
     `duallab-<random>@example.com`). Do not use the real personal MSA if
     avoidable.
   - Set a strong unique password, store it offline in a password manager.
   - Configure recovery email/phone that the lab controls. Do not enable
     production security keys or the real phone number as the only recovery.
   - Use this account to sign in to Windows 11 Home.
   - Do not enter this password into the WPF prototype or any experimental auth
     code. The prototype always uses demo passcodes only.

2. **Second local administrator account (recovery account):**
   - From an elevated PowerShell/Command Prompt:
     `net user LabAdmin <strong-unique-password> /add` then
     `net localgroup administrators LabAdmin /add` (run in the VM only).
   - Sign out and test signing in with `LabAdmin`. Confirm it has administrator
     rights and can open an elevated command prompt.
   - Store the password offline. Do not use it for daily work. Do not make it a
     hidden account; it is a visible, documented recovery account.

3. **Windows Hello:**
   - Set up a Hello PIN for the test MSA. Test sign-out/sign-in with the PIN.
   - If a biometric device is unavailable in the VM, record that limitation; do not
     disable Hello or remove its provider.

4. **Optional standard user account for daily VM use:**
   - Useful to test behavior when an admin signs in vs a standard user. Document
     which account is used for each test.

5. **Test data isolation:**
   - Do not sign in to personal email, browser sync, OneDrive, Teams, password
     manager browser extensions or other personal services in the VM.
   - Do not mount host drives or shared folders. If test files must enter the VM,
     use a temporary ISO or offline copy method that does not share credentials,
     and remove it afterwards.
   - Keep all lab notes, passwords and recovery keys outside the VM on the host in
     a secure password manager or on paper stored separately.
   - Use a VM-only test data folder; never copy the real user profile into the VM.

## 7. Windows Recovery Environment and encryption preparation

1. **WinRE access test:**
   - Open Settings > System > Recovery > Advanced startup > Restart now (or
     Shift+Restart) and confirm the blue recovery menu opens.
   - Open Troubleshoot > Advanced options > Command Prompt (this may ask for the
     BitLocker recovery key if the OS drive is encrypted). Confirm the command
     prompt works, then exit and reboot normally.
   - Record the exact path so it is repeatable.

2. **BitLocker / device encryption:**
   - Check Settings > Privacy & security > Device encryption. If it is on, find the
     recovery key in the test Microsoft Account's recovery key library and save a
     copy offline (printed or on a separate USB drive kept away from the VM/host).
   - In an elevated command prompt in the VM, check `manage-bde -status` if
     available. On Home, device encryption is managed through Settings; note what
     the VM shows.
   - Do not disable encryption, Secure Boot or TPM to simplify tests.
   - Test that the recovery key actually unlocks the drive during the WinRE drill
     (only on the VM).

3. **Recovery drill (before any provider test):**
   - Create a harmless dummy registry test key or use a snapshot clone, follow the
     offline-removal procedure in `docs/13-recovery-architecture.md` in WinRE,
     reboot, and confirm system sign-in still works.
   - Restore the snapshot and confirm sign-in works again.

## 8. Network isolation

- During installation and Windows Update, the VM can use NAT networking.
- Before provider tests: disconnect the VM network adapter, or set it to a
  host-only/isolated network with no internet. A custom provider must work without
  network calls.
- Do not use bridged networking on a shared or untrusted network.
- Do not enable shared clipboard, drag-and-drop, shared folders or USB passthrough.
- Do not install browser extensions, password managers or sync clients in the VM.
- If an offline MSA sign-in test is needed, disconnect the network after a
  successful online sign-in, then test sign-in/unlock offline. Reconnect only to
  restore updates or test MSA recovery.
- Test with the network disconnected and connected to compare behavior and timeouts.

## 9. Test procedure for a future provider experiment (not started)

Only after the checklist in section 10 is complete, and only in the VM:

1. Restore snapshot `02-pre-provider-test`.
2. Confirm system providers (MSA password, Hello PIN) work.
3. Copy the test provider build into the VM through an isolated method (do not use
   shared folders).
4. Install/register the provider **as a test only** inside the VM.
5. Lock, unlock, sign out, sign in, reboot, and test wrong passcodes, rapid input,
   exit/interrupt, provider crash simulation, and unlock with Hello/password.
6. After each scenario, record the result and whether system providers remained
   available.
7. After the test, remove the provider and verify system sign-in, or restore a
   snapshot.
8. Record findings for the "Unverified" items in
   `docs/11-authentication-architecture-comparison.md`.

**Stop immediately if:** system providers disappear, Hello stops working, the
sign-in screen hangs and cannot be recovered with Ctrl+Alt+Delete, or WinRE/BitLocker
recovery does not work. Restore the snapshot.

## 10. Mandatory checklist before any future native provider test

### Host safety

- [ ] No host Credential Provider registration exists for this project.
- [ ] No host Winlogon, credential provider, registry, Windows Hello, BitLocker or
      Secure Boot setting was changed.
- [ ] The host's real Microsoft Account password was never typed into the VM,
      prototype, scripts or notes.
- [ ] Host virtualization (VT-x/AMD-V) is enabled only if needed and with owner
      approval; host security settings are unchanged.

### VM setup

- [ ] VM uses Windows 11 Home x64 from official media.
- [ ] VM has UEFI, Secure Boot, vTPM 2.0, 4+ GB RAM, 2+ vCPUs, 64+ GB disk.
- [ ] VM is current with Windows updates and activation/edition is confirmed.
- [ ] Dedicated test Microsoft Account is signed in; test password is unique and
      stored offline.
- [ ] Second local administrator account exists, is visible, and its sign-in was
      tested.
- [ ] Windows Hello PIN is set up and tested; biometric limitation is documented if
      no sensor exists.
- [ ] Microsoft Account password tile is visible and works.
- [ ] Device encryption/BitLocker status is recorded; recovery key is saved in the
      test MSA library and offline.
- [ ] WinRE is reachable and command prompt tested (with BitLocker key if prompted).
- [ ] Offline recovery drill (remove a test provider key) passed on a disposable
      clone/snapshot.
- [ ] Snapshots `00`, `01`, `02` exist and restoring them was tested.
- [ ] Network is disconnected for provider tests; shared folders, clipboard,
      drag-and-drop and USB passthrough are off.
- [ ] No personal accounts, browser sync, email, OneDrive or password manager are
      signed in inside the VM.
- [ ] Lab notes, test passwords, BitLocker key and recovery procedure are stored
      offline outside the VM.
- [ ] Recovery plan in `docs/13-recovery-architecture.md` is read and understood,
      including emergency stop steps.

### Go/no-go for the VM experiment

Only proceed when **every** box above is checked. If any box is unchecked, stop and
fix the lab first. The local machine is never the first test target.

## Official references

- Windows 11 requirements (hardware, Home OOBE MSA requirement, VM support) — https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements
- Hyper-V system requirements — https://learn.microsoft.com/en-us/virtualization/hyper-v-on-windows/reference/hyper-v-requirements
- Install Hyper-V (notes Hyper-V is not available on Windows 11 Home) — https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/get-started/Install-Hyper-V?pivots=windows
- Oracle VirtualBox User Manual (Windows 11 guest, TPM 2.0 emulation) — https://www.virtualbox.org/manual/
- VMware Workstation Pro: Install Windows 11 on a virtual machine (vTPM) — https://techdocs.broadcom.com/us/en/vmware-cis/desktop-hypervisors/workstation-pro/26H1/using-vmware-workstation-pro/creating-virtual-machines-in-workstation-user-guide/create-a-new-virtual-machine-on-the-local-host/install-windows-11-on-a-virtual-machine-in-workstation.html
- Windows Recovery Environment technical reference — https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/windows-recovery-environment--windows-re--technical-reference?view=windows-11
- Windows recovery environment (Microsoft Support) — https://support.microsoft.com/en-us/windows/experience/backup-recovery/windows-recovery-environment
- BitLocker device encryption — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker
- Device Encryption in Windows (Microsoft Support) — https://support.microsoft.com/en-us/Windows/Security/encryption/device-encryption-in-windows
- Back up your BitLocker recovery key (Microsoft Support) — https://support.microsoft.com/en-US/Windows/Security/Encryption/back-up-your-bitlocker-recovery-key
- BitLocker recovery overview — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview
- Reset a forgotten Microsoft account password (Microsoft Support) — https://support.microsoft.com/en-us/accounts-billing/manage/reset-a-forgotten-microsoft-account-password
