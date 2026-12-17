# 10 — Security Threat Model (Phase 3)

**Status:** research and documentation only. No native code exists and no Windows
security setting was changed.
**Target system:** Windows 11 Home, Microsoft Account (MSA), x64.
**Date:** December 2026.
**Host update (Dec 17, 2026):** detailed host-specific findings are kept outside
version control. See `docs/14-host-environment-investigation.md` for the sanitized
summary. The MSA scenarios below remain valid
for an MSA target; these generic conditions increase the bypass and physical-access
risks.

## Purpose and scope

This threat model covers two things:

1. The current standalone WPF prototype (demo passcodes, hidden two-step flow).
2. The proposed future native sign-in integration (custom Windows Credential
   Provider with a hidden two-step gate).

The model answers: what can go wrong, how likely it is, how bad it is, what mitigates
it, and what risk remains. The companion risk scores are in the "Risk assessment
matrix" section of this document.

### Hard scope rule

Both passcodes are **knowledge-based secrets**. They are not two independent
authentication factors. Two secrets that the user knows, typed into the same field,
are not multi-factor authentication (MFA). They do not prove possession of a device
or a biometric trait. This project must never describe the hidden two-passcode flow
as MFA or as cryptographically secure authentication.

### What is out of scope

- Building or registering a Credential Provider in this phase.
- Modifying Winlogon, LSA, system providers, BitLocker, Secure Boot or sign-in policy.
- Protecting against kernel-level or firmware-level attackers. No user-mode UI can
  stop those.
- Legal coercion, "evil maid" hardware implants, and supply-chain attacks on Windows.
- The security of Microsoft's own cloud and MSA service.

## Assets to protect

| Asset | Why it matters |
| --- | --- |
| User's Windows session and data | Unauthorized access exposes files and accounts. |
| Microsoft Account password | Must never be collected, stored or checked by custom code. |
| Demo passcodes (`<DEMO_PASSCODE_1>`, `<DEMO_PASSCODE_2>`) | Demo data only; still used to test the hidden flow. |
| Future custom passcodes and verifier | Would be security-relevant if native code were ever built. |
| System credential providers (MSA password, Windows Hello) | Primary and recovery sign-in paths. |
| Recovery assets (second admin account, WinRE, BitLocker recovery key) | The only way back in if a custom tile breaks. |
| Prototype/installer binaries and configuration | If tampered with, the gate can be bypassed. |

## Trust boundaries

```
+--------------------------------------------------------------+
| Physical attacker / other people (untrusted)                  |
|  shoulder surfing, camera, USB boot, WinRE, hardware implant  |
+-----------------------------+--------------------------------+
                              |
+-----------------------------v--------------------------------+
| Windows security boundary                                     |
|  Secure Boot, TPM, device encryption, Winlogon, LogonUI       |
|  System credential providers (MSA password, Windows Hello)    |
|  +---------------------------------------------------------+  |
|  | Custom Credential Provider DLL (future, untrusted code) |  |
|  |  runs inside LogonUI on the secure desktop              |  |
|  +---------------------------------------------------------+  |
|  LSA + authentication packages (enforce sign-in)              |
+-----------------------------+--------------------------------+
                              |
+-----------------------------v--------------------------------+
| User desktop session                                         |
|  Standalone prototype (normal user app, asInvoker)            |
|  appsettings.json, log file, passcode in managed memory       |
+--------------------------------------------------------------+
```

Key points:

- The current prototype runs as a normal user app. It is **below** the Windows
  security boundary and is not a Windows authentication component.
- A future Credential Provider would run **inside LogonUI** on the secure desktop.
  Microsoft states that credential providers are not enforcement mechanisms: they
  gather and serialize credentials, while LSA and authentication packages enforce
  security. A custom provider's extra checks are only as strong as the decision to
  let LSA log the user on.
- Credential providers cannot be trusted by Windows to protect the machine. Any
  code loaded at sign-in is part of the attack surface.

## Actors and attacker capabilities

| Actor | Capability |
| --- | --- |
| Casual user / shoulder surfer | Sees the screen, types guesses, may know the demo passcodes from the repository. |
| Local user (standard rights) | Can read `appsettings.json`, run the prototype, read its log, inspect its process memory. |
| Local administrator | Can change registry, install providers, replace binaries, dump memory, reset local accounts. |
| Offline attacker with disk access | Can mount the disk, edit offline registry hives or files if disk encryption is absent or unlocked. |
| Malware running as the user | Keylogger, screen capture, process memory read. |
| Microsoft update or service change | Can change LogonUI behavior or MSA sign-in internals at any time. |

## Threat summary (STRIDE)

| STRIDE category | Threat IDs |
| --- | --- |
| Spoofing | T-01, T-02, T-06, T-12, T-13 |
| Tampering | T-05, T-08, T-09, T-10, T-16 |
| Repudiation | Not a primary risk here; logging is intentionally minimal and never records secrets. T-06 and T-07 cover misuse by privileged actors. |
| Information disclosure | T-03, T-04, T-08, T-18 |
| Denial of service | T-02, T-14, T-15, T-16, T-17 |
| Elevation of privilege | T-07, T-08, T-09 |

---

## Threat analysis

Each threat lists: description, attack scenario, potential impact, likelihood,
severity, mitigation, and remaining risk.

### T-01 — Unauthorized access to an unattended session

- **Description:** Someone uses a signed-in Windows session, or observes/guesses a
  passcode at the sign-in screen.
- **Attack scenario:** A colleague walks up to an unlocked laptop. Or a bystander
  watches the user type the passcodes and later repeats them.
- **Potential impact:** Unauthorized access to files, email and saved accounts.
- **Likelihood:** Possible.
- **Severity:** Major.
- **Mitigation:** Keep the normal Windows lock screen and auto-lock policy active.
  Clear the passcode field after every submission and on exit. Show no hints or step
  labels. Never use the prototype as a substitute for locking Windows.
- **Remaining risk:** The prototype cannot lock or protect an unlocked desktop. If
  Windows itself is unlocked, the prototype adds no protection.

### T-02 — Brute-force and repeated guessing

- **Description:** An attacker or the user submits many passcodes in a row.
- **Attack scenario:** Someone types guesses at the sign-in UI. The prototype has no
  rate limit and no lockout. In a future native design, a custom tile could also
  cause repeated calls to a system provider and trigger the MSA account lockout.
- **Potential impact:** Local gate guessed if the passcodes are weak; denial of
  service through account lockout.
- **Likelihood:** Possible.
- **Severity:** Major.
- **Mitigation:** One verification at a time. The same generic error for every
  failure, so the UI gives no hint about which step was wrong or how close the guess
  was. Native design would need a bounded retry delay and must never forward guesses
  to the MSA provider automatically. Choose strong, unique custom passphrases if a
  future gate is ever built. Rely on Windows account lockout policy for the real
  Windows credential.
- **Remaining risk:** The prototype has no lockout and no delay beyond a fixed
  simulated delay. If a native design stored a local verifier, an offline attacker
  could brute-force it at leisure.

### T-03 — Credential theft from configuration, logs or input capture

- **Description:** Secrets are stolen from disk, logs, the screen or the keyboard.
- **Attack scenario:** The demo passcodes are plaintext in `appsettings.json` and in
  the source repository. A keylogger captures typed passcodes. A user reuses a real
  password in the demo fields.
- **Potential impact:** Attacker learns the passcode(s) and can repeat them.
- **Likelihood:** Possible.
- **Severity:** Major.
- **Mitigation:** Treat demo passcodes as public demo data. Never type the real
  Microsoft Account password into the prototype. Logs never contain passcodes, step
  numbers or match results. Clear fields after submit, on error and on exit. A future
  native design must never store or check the MSA password; local secrets would need
  a salted, slow key-derivation verifier in an admin-protected location.
- **Remaining risk:** Anyone who can read the repository or app files learns the demo
  passcodes. User-mode malware can capture input before the app receives it. A
  forgotten custom passcode can lock the user out of the custom gate.

### T-04 — Memory inspection of the running process

- **Description:** Secrets in process memory are read by another process or a dump.
- **Attack scenario:** Malware running as the same user reads the prototype's managed
  memory or takes a process dump. A future credential provider's memory inside
  LogonUI could be dumped by an administrator.
- **Potential impact:** Recovery of the typed passcode while it is in memory.
- **Likelihood:** Possible.
- **Severity:** Major.
- **Mitigation:** Clear the ViewModel field after every submit and on exit. Keep the
  secret lifetime short. Never hold the real MSA password in custom code. In a future
  native provider, minimize copies and avoid paging secrets to disk if that work is
  ever approved.
- **Remaining risk:** .NET strings are immutable, so old copies may stay in the
  managed heap until garbage collection. Complete zeroization is not guaranteed.
  Administrators and kernel attackers can always inspect process memory.

### T-05 — Configuration tampering

- **Description:** A local user edits the app configuration or binaries to skip or
  change the check.
- **Attack scenario:** A user replaces `appsettings.json` with known passcodes, or
  (in a future native setup) edits a config file or replaces a DLL that decides
  whether the second step passed.
- **Potential impact:** The hidden gate is bypassed or disabled. The user may think
  the device is protected when it is not.
- **Likelihood:** Likely.
- **Severity:** Moderate for the prototype; Severe if a native gate were treated as a
  security control.
- **Mitigation:** Document that `appsettings.json` is demo data, not a secret store.
  In a future native provider, install binaries and configuration with
  administrator-only write access, sign binaries, validate integrity, and never keep
  the final enforcement decision only in a user-writable file. Real enforcement must
  remain in Windows/LSA.
- **Remaining risk:** A local administrator can change any local control. A standard
  user with write access to app files can still alter the prototype's behavior.
  Hiding the two steps is not tamper protection.

### T-06 — Credential Provider impersonation or malicious tile

- **Description:** A malicious credential provider is registered or a legitimate
  provider is replaced.
- **Attack scenario:** An attacker with administrator rights installs a provider that
  draws a tile almost identical to the Windows or custom tile and collects the typed
  password. Or an attacker replaces the custom provider DLL with a fake version.
- **Potential impact:** Theft of the real Microsoft Account password or other
  credentials; unauthorized access.
- **Likelihood:** Unlikely (requires administrator rights or a compromised
  installer).
- **Severity:** Severe.
- **Mitigation:** Provider registration requires administrator rights. Sign provider
  binaries and protect the signing key. Keep system providers. Never design the
  custom tile to collect the real MSA password. Verify DLL paths and permissions
  during installation. Treat any provider that asks for the MSA password with
  suspicion.
- **Remaining risk:** An administrator-level attacker can register any provider.
  Users cannot reliably tell a copied tile from the real one on the secure desktop.

### T-07 — Malicious local administrator

- **Description:** An attacker with local administrator rights controls the machine.
- **Attack scenario:** The attacker removes the custom provider registry key, resets
  the custom passcodes, installs a keylogger, or reads process memory. They can also
  reset local account passwords.
- **Potential impact:** Complete loss of the protection offered by the custom gate
  and possible full device compromise.
- **Likelihood:** Possible.
- **Severity:** Severe.
- **Mitigation:** Use a separate standard user account for daily work if practical.
  Protect the Microsoft Account with strong credentials and MFA/passkeys. Keep
  Windows updated. Do not rely on a custom credential provider to stop an
  administrator. Keep the independent recovery plan and system providers intact.
- **Remaining risk:** Local administrator is effectively the owner of the device.
  This cannot be mitigated by a custom sign-in UI. Any design that claims to stop a
  local administrator is misleading.

### T-08 — Offline disk attacks

- **Description:** An attacker with physical disk access reads or edits Windows
  offline.
- **Attack scenario:** The drive is removed or the local machine is booted from another OS.
  A tool mounts the volume, reads files, or edits the offline registry to remove the
  custom provider key or add an account. If disk encryption is off, files are
  readable immediately.
- **Potential impact:** Data theft, removal of the custom gate, unauthorized access.
- **Likelihood:** Unlikely (needs physical access; lower if encryption is on).
- **Severity:** Severe.
- **Mitigation:** Keep device encryption / BitLocker with TPM and Secure Boot active.
  Store recovery keys safely away from the local machine. Never store the real MSA password
  on disk. Keep system providers so the OS remains recoverable after offline edits.
- **Remaining risk:** If encryption is off, offline bypass is easy. With encryption
  on, an attacker with the recovery key or a TPM/DMA weakness can still modify the
  disk. The custom provider cannot stop offline edits to the OS.

### T-09 — Windows Recovery Environment (WinRE) access

- **Description:** An attacker boots WinRE or external media to change the installed
  Windows.
- **Attack scenario:** With physical access, the attacker starts WinRE, opens a
  command prompt, edits the offline registry or system files to remove the custom
  provider, then restarts and uses the remaining system sign-in path.
- **Potential impact:** The extra custom gate is removed. Other tampering may be
  possible if the disk is unlocked.
- **Likelihood:** Possible.
- **Severity:** Severe.
- **Mitigation:** Keep full-disk encryption so WinRE needs the BitLocker recovery key
  for the OS drive. Keep the recovery key offline and secure. Keep Secure Boot and
  firmware protections enabled (do not change them in this phase). Use WinRE only as
  a trusted recovery tool. Never disable system providers, so normal sign-in still
  works after an unwanted change.
- **Remaining risk:** Anyone who can unlock the disk and boot WinRE can modify the OS.
  WinRE must remain accessible for recovery, so it cannot be removed to protect a
  custom gate. Full protection against physical tampering is outside user-mode
  software.

### T-10 — Windows updates and compatibility breakage

- **Description:** A Windows update changes LogonUI or credential provider behavior.
- **Attack scenario:** After a cumulative update, the custom provider fails to load,
  renders a broken tile, or is not called in the expected way. The user expects the
  tile and is confused when it is missing.
- **Potential impact:** Broken sign-in tile, sign-in disruption, or loss of the extra
  custom gate; support burden.
- **Likelihood:** Likely over the lifetime of the machine.
- **Severity:** Major.
- **Mitigation:** Use only documented interfaces. Never wrap or hook system
  providers. Keep system providers and recovery options available. Re-test after
  every Windows update on a disposable VM before relying on the provider. Sign
  binaries and use a staged rollout.
- **Remaining risk:** Microsoft does not guarantee that a third-party provider keeps
  working across updates. The custom tile can break at any time. Ongoing re-testing
  is required.

### T-11 — Microsoft Account password changes or resets

- **Description:** The MSA password changes and assumptions in custom code become
  stale.
- **Attack scenario:** The user resets the MSA password online. If custom code cached
  an old password or derived check, it now fails or exposes old credentials. If the
  custom gate's passcodes were derived from the old password, the user is locked out
  of the extra step.
- **Potential impact:** Denial of access to the custom gate; possible credential
  exposure if a password was stored.
- **Likelihood:** Unlikely.
- **Severity:** Major.
- **Mitigation:** Never store, copy or derive the MSA password in custom code. Keep
  custom passcodes independent from the MSA password. Keep the system MSA provider
  active. Document how to reset the Microsoft account password and how to recover
  from custom-gate lockout. Test a password change on a VM with a test MSA.
- **Remaining risk:** Users can forget custom passcodes. If a fallback path is
  broken or absent, the user is locked out of the custom gate (but not necessarily
  of Windows, because system providers stay).

### T-12 — Windows Hello fallback or bypass

- **Description:** Windows Hello (PIN, fingerprint, face, iris) stays available as a
  separate sign-in option.
- **Attack scenario:** The user sets up a custom two-passcode tile, but at the lock
  screen selects the Hello PIN or biometric option. The custom gate never runs. Or
  Hello becomes unavailable (sensor failure, forgotten PIN), so the user uses the
  MSA password tile instead.
- **Potential impact:** The extra requirement is not enforced. The user may wrongly
  believe every sign-in passed the extra check.
- **Likelihood:** Likely.
- **Severity:** Major (if the custom gate is meant to be mandatory).
- **Mitigation:** Never disable Windows Hello. Do not claim the custom gate is
  mandatory. If stronger security is the goal, use the supported Hello gesture and
  strong account protections instead of an invented gate. Document that Windows
  Hello and the MSA password tile are independent supported sign-in paths.
- **Remaining risk:** A custom tile cannot force the user through its gate while
  Windows Hello and system providers remain enabled. Microsoft documents no
  supported API to make Hello complete a second step inside a custom tile.

### T-13 — Alternative credential providers and recovery paths

- **Description:** Other sign-in paths bypass the custom gate.
- **Attack scenario:** The user or attacker signs in with the MSA password tile,
  Windows Hello, a security key or passkey, smart card, another third-party
  provider, Web sign-in, remote desktop, or a recovery/safe-mode path. The custom
  tile is never used.
- **Potential impact:** The hidden extra step is bypassed; a false sense of security.
- **Likelihood:** Likely.
- **Severity:** Major (if the gate is meant to be mandatory).
- **Mitigation:** Do not disable or block any system provider or recovery path. That
  would violate the project rules and risk lockout. Accept coexistence and document
  that the custom gate is optional. Real authentication remains with Windows.
- **Remaining risk:** No supported way exists under the current constraints to force
  all sign-in paths through one custom tile. Blocking system providers is forbidden
  and unsafe.

### T-14 — Custom provider crash or hang

- **Description:** The custom credential provider fails to initialize, crashes, or
  hangs.
- **Attack scenario:** On logon or unlock, the provider throws or blocks inside a
  LogonUI callback. LogonUI may hang, restart, or skip the tile. The user cannot use
  the expected tile.
- **Potential impact:** Sign-in denial for the affected user; support and recovery
  effort.
- **Likelihood:** Unlikely with careful code, but possible.
- **Severity:** Severe.
- **Mitigation:** Keep system providers so normal sign-in still works. Never make
  blocking or network calls in LogonUI callbacks. Catch exceptions at the provider
  boundary. Bound any wait with a short timeout. Test startup, logon, unlock, lock,
  and rapid input on a disposable VM. Keep a documented offline removal method.
- **Remaining risk:** Provider DLLs load into a sign-in UI process, so defects can
  affect sign-in. Exact crash and hang behavior on Windows 11 Home is unverified and
  requires a VM test. Recovery may need WinRE.

### T-15 — Authentication timeouts and slow checks

- **Description:** A slow verification or network call causes LogonUI or the user to
  time out.
- **Attack scenario:** A future provider waits for a cloud service or slow local
  check before serializing credentials. The network is offline or slow. The check
  times out, or the user retries repeatedly and triggers account lockout.
- **Potential impact:** Sign-in fails; user frustration; possible lockout.
- **Likelihood:** Possible.
- **Severity:** Major.
- **Mitigation:** Keep custom verification local and fast. Do not call the network
  from LogonUI callbacks. Never auto-retry against the system provider. Show neutral
  status and let the user retry deliberately. Test offline.
- **Remaining risk:** The real MSA sign-in path still depends on its own online or
  cached behavior. A custom tile adds one more place where timing can go wrong.

### T-16 — Interrupted authentication

- **Description:** Sign-in is interrupted between the two passcodes.
- **Attack scenario:** The user enters the first correct passcode, then the power
  fails, the machine restarts, or the app is closed. On restart, the flow begins
  again from the first step. If a future design persisted partial progress, it
  could resume in an unexpected state.
- **Potential impact:** Extra attempts and user confusion; risk of a half-completed
  authentication state if implemented badly.
- **Likelihood:** Possible.
- **Severity:** Moderate.
- **Mitigation:** Keep progress in memory only. Always restart from the first step
  after interruption. Never persist a "first step passed" flag that grants any
  access. Clear buffers on exit. Grant no session or token until the full flow is
  complete.
- **Remaining risk:** Users must repeat both passcodes after an interruption. This
  is intended and safe, but adds friction.

### T-17 — Recovery failure and permanent lockout

- **Description:** Recovery assets are missing or untested when the custom tile
  breaks or passcodes are forgotten.
- **Attack scenario:** The custom provider breaks after an update, the user forgets
  the custom passcodes, the second administrator password is unknown, WinRE is not
  reachable or needs a BitLocker key that was never saved, and there is no
  installation media. The user cannot get back in.
- **Potential impact:** Loss of access to the device and potentially to data.
- **Likelihood:** Unlikely if the recovery plan is followed; possible if skipped.
- **Severity:** Severe.
- **Mitigation:** Follow `docs/13-recovery-architecture.md`. Keep system providers
  and Windows Hello active. Create and test a second local admin account. Confirm
  WinRE access. Save the BitLocker/device encryption recovery key offline. Run
  recovery drills on a disposable VM. Keep the custom provider removable offline.
  Never make the custom gate the only sign-in path.
- **Remaining risk:** If the user loses all recovery credentials and keys, the data
  may be unrecoverable. Recovery depends on assets outside the custom application.
  The custom application must never be required for recovery.

### T-18 — Physical access to the local machine

- **Description:** An attacker has direct physical access to the device.
- **Attack scenario:** Shoulder surfing, a hidden camera, a hardware keylogger, DMA
  attacks through exposed ports, cold-boot memory attacks, USB boot, drive removal,
  or coercion.
- **Potential impact:** Credential theft, data access, gate bypass, full compromise.
- **Likelihood:** Possible.
- **Severity:** Severe.
- **Mitigation:** Keep device encryption/BitLocker with TPM and Secure Boot active.
  Use a strong unique account password or passkey. Lock the screen whenever leaving
  the local machine. Keep firmware and Windows updated. Do not leave the BitLocker recovery
  key with the local machine. Use privacy screens in public places.
- **Remaining risk:** Physical access enables attacks that user-mode software cannot
  stop. DMA and firmware attacks need hardware/firmware defenses. Coercion is out of
  scope for this project.

---

## Threat model conclusions

1. The current standalone prototype has **no Windows security effect**. Its main
   risks are demo-only secrets in plaintext, user-mode memory inspection, and a
   possible false sense of security. All are acceptable only while the prototype is
   clearly labelled as a visual demo that does not unlock Windows.
2. A future custom Credential Provider cannot enforce a hidden two-step gate while
   system providers and Windows Hello stay enabled. The user can always choose
   another tile or fall back to the MSA password. The "extra security" claim would
   therefore be misleading.
3. The biggest native risks are **lockout, sign-in crashes, Windows update breakage,
   and physical/WinRE access**. These are the reasons for the VM-only test plan
   (`docs/12-vm-testing-environment.md`) and the independent recovery plan
   (`docs/13-recovery-architecture.md`).
4. The hidden two-passcode flow is a UX design. Both passcodes are knowledge-based
   secrets. It is not MFA and must not be presented as one.

## Open questions

- Does Windows 11 Home load and display an added third-party Credential Provider
  tile in logon and unlock scenarios? (Unverified; needs a VM test.)
- How does LogonUI behave when a third-party provider crashes, hangs, or returns an
  invalid field state on Windows 11 Home? (Unverified; needs a VM test.)
- Does a Microsoft Account sign-in work offline on Windows 11 Home after the first
  successful sign-in, and for how long? (Unverified; exact behavior and time window
  are not documented in the reviewed sources.)
- Does the `DefaultCredentialProvider` policy or any Home-specific restriction affect
  provider loading on Windows 11 Home? (Unverified; policy CSP editions omit Home.)
- Can a supported API trigger Windows Hello or a FIDO2 gesture from inside a custom
  credential tile? (No documented API found; treated as not feasible under the
  current requirements.)
---

## Risk assessment matrix

### Scoring method

**Likelihood (L):**

| Score | Label | Meaning |
| --- | --- | --- |
| 1 | Rare | Needs special conditions or a skilled, equipped attacker. |
| 2 | Unlikely | Could happen, but not expected in normal use. |
| 3 | Possible | Could happen at some point; some conditions are common. |
| 4 | Likely | Expected to happen during the lifetime of the device or flow. |
| 5 | Almost certain | Happens regularly or is inherent to the design. |

**Severity (S):** impact on the user, device or data if the threat occurs.

| Score | Label | Meaning |
| --- | --- | --- |
| 1 | Negligible | No meaningful effect; cosmetic only. |
| 2 | Minor | Small disruption; easy to correct. |
| 3 | Moderate | Local gate bypassed or limited data impact; recoverable. |
| 4 | Major | Account/session access, gate bypass, or significant disruption. |
| 5 | Severe | Full device/account compromise or permanent lockout/data loss. |

**Risk score = Likelihood × Severity.**

| Score range | Rating | Action |
| --- | --- | --- |
| 1–5 | Low | Accept or monitor. |
| 6–12 | Medium | Mitigate; document the remaining risk. |
| 15–16 | High | Mitigate or block; requires explicit decision and VM validation. |
| 20–25 | Critical | Do not proceed. |

### 5×5 risk matrix

Rows: Likelihood (5 highest to 1 lowest). Columns: Severity (1 to 5). Cells list
threat IDs; the cell rating is shown in brackets.

| L \ S | 1 Negligible | 2 Minor | 3 Moderate | 4 Major | 5 Severe |
| --- | --- | --- | --- | --- | --- |
| **5 Almost certain** | – | – | – | – | – |
| **4 Likely** | – | – | T-05 (Medium) | T-10, T-12, T-13 (High) | – |
| **3 Possible** | – | – | T-16 (Medium) | T-01, T-02, T-03, T-04, T-15 (Medium) | T-07, T-09, T-18 (High) |
| **2 Unlikely** | – | – | – | T-11 (Medium) | T-06, T-08, T-14, T-17 (Medium) |
| **1 Rare** | – | – | – | – | – |

Note on T-05: scored for the current prototype (L4 × S3 = 12 Medium). If a future
native provider used a user-writable config or unsigned replaceable DLL as the only
enforcement point, T-05 would become L4 × S5 = 20 Critical and must be redesigned.

### Threat register

| ID | Threat | STRIDE | L | S | Score | Rating | Treatment |
| --- | --- | --- | --- | --- | --- | --- | --- |
| T-10 | Windows updates break provider | Tampering / DoS | 4 | 4 | 16 | High | Mitigate: VM re-test after every update, documented interfaces only, keep system providers |
| T-12 | Windows Hello fallback bypass | Spoofing | 4 | 4 | 16 | High | Accept and document: never disable Hello; custom gate cannot be mandatory |
| T-13 | Alternative providers bypass | Spoofing | 4 | 4 | 16 | High | Accept and document: never block system providers or recovery paths |
| T-07 | Malicious local administrator | Elevation | 3 | 5 | 15 | High | Accept: cannot be mitigated by custom UI; use standard user + Microsoft account protections |
| T-09 | WinRE access removes gate | Tampering / Elevation | 3 | 5 | 15 | High | Mitigate: disk encryption, recovery key offline, keep system providers; residual risk remains |
| T-18 | Physical access to laptop | Info disclosure / all | 3 | 5 | 15 | High | Mitigate: encryption, TPM, Secure Boot, screen lock, privacy; residual risk remains |
| T-01 | Unauthorized unattended access | Spoofing | 3 | 4 | 12 | Medium | Mitigate: lock screen, auto-lock, clear fields; prototype is not a lock |
| T-02 | Brute force / repeated guessing | Spoofing / DoS | 3 | 4 | 12 | Medium | Mitigate: generic error, no step oracle, one check at a time; add retry delay in native design |
| T-03 | Credential theft from config/logs/input | Info disclosure | 3 | 4 | 12 | Medium | Mitigate: demo-only secrets, no logging of secrets, never type real MSA password |
| T-04 | Memory inspection | Info disclosure | 3 | 4 | 12 | Medium | Mitigate: clear fields, short lifetime, no MSA password in custom code; residual risk remains |
| T-05 | Configuration tampering | Tampering | 4 | 3 | 12 | Medium | Mitigate: demo-only config; native design needs admin ACL + signed/validated binaries (or becomes Critical) |
| T-15 | Authentication timeouts | DoS | 3 | 4 | 12 | Medium | Mitigate: local, fast checks only; no network calls in LogonUI callbacks |
| T-11 | MSA password changes/resets | Tampering / DoS | 2 | 4 | 8 | Medium | Mitigate: never store/derive MSA password; independent custom passcodes; recovery docs |
| T-06 | Provider impersonation | Spoofing | 2 | 5 | 10 | Medium | Mitigate: admin-only registration, signed DLLs, protected keys; residual admin risk |
| T-08 | Offline disk attacks | Info disclosure / Tampering | 2 | 5 | 10 | Medium | Mitigate: device encryption/BitLocker, Secure Boot, offline recovery key storage |
| T-14 | Provider crash or hang | DoS | 2 | 5 | 10 | Medium | Mitigate: no blocking calls, timeouts, exception safety, VM testing, offline removal method |
| T-17 | Recovery failure / lockout | DoS | 2 | 5 | 10 | Medium | Mitigate: documented recovery plan, tested second admin, WinRE and BitLocker key drills |
| T-16 | Interrupted authentication | Tampering / DoS | 3 | 3 | 9 | Medium | Mitigate: in-memory state only, restart from first step, no partial access |

### Risk profile summary

| Rating | Count | Threat IDs |
| --- | --- | --- |
| Critical | 0 | – |
| High | 6 | T-07, T-09, T-10, T-12, T-13, T-18 |
| Medium | 12 | T-01 to T-06, T-08, T-11, T-14, T-15, T-16, T-17 |
| Low | 0 | – |

### Interpretation for the architecture decision

- All **High** threats are either inherent to Windows client security (physical
  access, local admin, WinRE, updates) or direct consequences of keeping system
  providers and Windows Hello enabled (T-12, T-13). The project rules forbid
  removing system providers or Hello to "fix" T-12 and T-13.
- Therefore a mandatory hidden two-step gate cannot be delivered with an acceptable
  residual risk profile on Windows 11 Home with a Microsoft Account. This supports
  the **NO-GO** decision for the original architecture in
  `docs/11-authentication-architecture-comparison.md`.
- The standalone prototype remains acceptable as a clearly labelled visual demo.
- Any future native experiment must stay on a disposable VM and must not be
  described as security enforcement.
