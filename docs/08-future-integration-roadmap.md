# 08 — Future Integration Roadmap

The current repository is a standalone visual prototype. It does **not** authenticate
or unlock Windows. The notes below are for a later, separately approved phase.

## Phase 1 — Standalone prototype (done)

- WPF / .NET 10 visual sign-in screen, demo passcodes, MVVM services, exit shortcuts.

## Phase 2 — Hidden flow refactor + feasibility research (done, research only)

Done in code and docs:

1. Presentation state (`UiState`) separated from internal authentication state.
2. All step indicators, step labels and step-specific error messages removed.
3. One generic error message for every failed verification.
4. Logs no longer contain step numbers or match results.
5. Automated xUnit tests for the hidden flow and UI identity.
6. Native integration feasibility research written in
   `docs/09-native-integration-feasibility.md`.

No Windows sign-in component, registry key, service, driver or Credential Provider was
registered or changed.

## Phase 3 — Threat model, architecture validation and VM lab preparation (done, research only)

Completed in documentation:

1. STRIDE threat model with 18 threats, likelihood/severity scoring and a 5×5 risk
   matrix — `docs/10-threat-model.md`.
2. Answers to critical questions A–H and comparison of Options A–D —
   `docs/11-authentication-architecture-comparison.md`.
3. Disposable Windows 11 Home x64 VM lab plan and pre-test checklist —
   `docs/12-vm-testing-environment.md`.
4. Independent recovery architecture, scenario procedures and drills —
   `docs/13-recovery-architecture.md`.
5. Repository security audit (tracked artifacts, ignore rules, permissions, logging,
   dependencies) — in `docs/09-native-integration-feasibility.md` and `.gitignore`.

**Decision: NO-GO for the original architecture.** A genuine Windows sign-in flow
with a hidden mandatory two-step passcode gate on Windows 11 Home with a Microsoft
Account is not achievable with officially supported APIs under the project rules
(keep MSA, Windows Hello and recovery intact; never handle the real MSA password in
custom code; never remove, disable or wrap system providers; both passcodes are
knowledge-based secrets and are not MFA).

**Closest secure alternative (recommended):** keep native Windows sign-in as the
only real boundary — Microsoft Account password and Windows Hello, optionally a
Microsoft account passkey or FIDO2 security key — and keep the hidden two-passcode
experience as a clearly labelled standalone/user-mode UX demo (Option D). Recovery
never depends on custom code.

**Unverified items still open (need VM tests only):**

- Windows 11 Home loading a third-party Credential Provider tile in logon/unlock.
- LogonUI crash, hang or invalid-state behavior for a faulty provider.
- Exact MSA offline sign-in behavior and time window on Windows 11 Home.
- Local-MSA lock-screen sign-in/unlock with a passkey or FIDO2 security key.
- Any Home-specific policy restriction on credential providers (policy CSP lists
  Pro/Enterprise/Education/IoT Enterprise only; runtime effect unverified).

**Decision gates before any future native work (all required):**

| Gate | Requirement |
| --- | --- |
| G1 | The user accepts the NO-GO and chooses the Option D path, or explicitly approves a research-only VM tile experiment. |
| G2 | Disposable Windows 11 Home VM (official media, UEFI, Secure Boot, vTPM 2.0, test MSA, snapshots). Hyper-V is unavailable on a Home host; use a third-party hypervisor. |
| G3 | Every item in `docs/12-vm-testing-environment.md` section 10 is checked, including tested second admin account, WinRE access and BitLocker/device encryption recovery key. |
| G4 | Any VM experiment adds only an optional harmless tile; uses documented interfaces only; never disables/wraps system providers or Windows Hello; never collects the real MSA password; no network calls in LogonUI callbacks. |
| G5 | VM results are recorded against the Unverified list in `docs/11-authentication-architecture-comparison.md`, including crash/timeout behavior. |
| G6 | Explicit approval is given before any change to the local machine; system providers, Windows Hello, the real Microsoft Account and all recovery assets stay untouched. |

## Host environment follow-up (Phase 3, read-only)

A read-only host inspection was completed. Detailed host-specific results are kept
outside version control. The architecture uses these generic conclusions: the
sign-in target may be a local account rather than a Microsoft Account; Windows
Hello may be unconfigured; disk encryption and recovery readiness must be verified
before any future native experiment; and no project Credential Provider is
registered. See `docs/14-host-environment-investigation.md`. The NO-GO for the
original architecture is unchanged; Option D remains the closest safe path.


## Phase 4 — Native work (blocked for the original architecture)

The original custom two-stage sign-in with MSA is **NO-GO**. Do not build or deploy a
custom Credential Provider that claims to enforce it or that collects the real
Microsoft Account password.

If the user chooses the Option D path, the permitted follow-up is UX/prototype work
only: keep the two-passcode screen as an optional user-mode gate, clearly labelled
as not a Windows security boundary, and rely on native Windows Hello/passkey/strong
account protections for real security.

If the user later approves a research-only VM tile experiment:

- Native C++ Credential Provider built from the Windows SDK in a separate project.
- Add an optional tile only; never disable or replace existing system providers.
- Keep the Microsoft Account password provider and Windows Hello active.
- Never store or request the real Microsoft Account password.
- Use only documented interfaces, no wrapping/hooking, no blocking network calls in
  LogonUI callbacks.
- Signed binaries, staged rollout, and a documented recovery procedure.
- Re-test after each Windows update on a disposable VM.

## Phase 6 — Post-logon gate research (done, research only)

Phase 6 reconsiders the architecture without replacing Windows authentication.
Windows signs the account in first; a user-mode app then shows the hidden
two-passcode gate at logon and starts or reveals Explorer after success.

- Option analysis A–E and comparison: `docs/19-post-logon-gate-architecture.md`.
- Edition support check for Windows 11 Home: `docs/20-windows-home-shell-compatibility.md`.
  Shell Launcher and Assigned Access are **not supported on Home**. Automatic
  sign-in and startup apps are supported on Home, but automatic sign-in stores the
  account secret and removes the real Windows prompt.
- Bypass and security analysis: `docs/21-security-and-bypass-analysis.md`. A
  post-logon gate is a visual experience only, not pre-logon authentication and not
  a security boundary.
- Recovery and rollback: `docs/22-recovery-and-rollback.md`.

**Decision for Phase 6:** **CONDITIONAL GO for Option D (post-logon visual gate)**
with normal Windows sign-in kept active and no automatic sign-in. **NO-GO** for
Shell Launcher / custom shell on Windows 11 Home (unsupported) and for automatic
sign-in (security loss). Nothing was configured or changed on the local machine.

Phase 6 gates before any implementation:

| Gate | Requirement |
| --- | --- |
| P6-1 | User approves the post-logon visual-gate design and accepts that it is not a security boundary. |
| P6-2 | User approves the startup method and whether Explorer is covered (D1) or held back from user mode (D2). |
| P6-3 | Disposable Windows 11 Home VM tests pass for startup timing, shortcuts, crash, reboot, update and Safe Mode. |
| P6-4 | Recovery drills in `docs/22-recovery-and-rollback.md` section 8 pass on the VM. |
| P6-5 | Any change to the local machine is explicitly approved; no Winlogon, Shell, account or provider change. |

## Phase 7 — Post-logon gate implementation (done, visual gate only)

Option D is implemented as a normal user-mode WPF app. See
`docs/23-post-logon-gate-implementation.md`.

- Fullscreen borderless topmost window with click-to-enter Welcome screen, hidden
  two-passcode entry, generic error and automatic close after success.
- Per-user Startup folder shortcut scripts in `scripts/` are ready for approval.
  They were not applied on the local machine.
- No Explorer, shell, Winlogon, Credential Provider, account or policy change.
- No automatic Windows sign-in.
- The gate is a visual experience only, not Windows authentication or access
  control. The original pre-logon architecture remains NO-GO.

Remaining gates: explicit user approval to run `Install-Startup.ps1 -Apply`, and VM
or manual checks listed in `docs/23-post-logon-gate-implementation.md` section 6.

## Hard rules carried forward

- Never sacrifice access to the original Windows account.
- Never disable existing credential providers or Windows Hello.
- Never modify Winlogon, system files, BitLocker, Secure Boot or sign-in policies
  without a separate, explicit approval and a tested recovery path.
- Never implement an unsupported authentication bypass or a hidden backdoor.
- Never claim the prototype can log in to Windows.
- Never describe the hidden two-passcode flow as MFA or as cryptographically secure.
- Never store, copy or verify the real Microsoft Account password in custom code.
- Recovery must never depend on the custom application.
