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

## Phase 3 — Design review and threat model (not started)

- Read `docs/09-native-integration-feasibility.md` first.
- Decide what "two-step" should mean on a real machine. Open questions:
  - Is it a custom Credential Provider tile that runs a second demo check and then
    requires the real Microsoft Account password through a supported path?
  - Does any documented, supported API allow that without handling the real password
    inside third-party code? This is **not proven**.
- Threat model: lockout risk, offline access, tampering, recovery, updates.
- Build and test only on a disposable Windows 11 Home VM with a snapshot. Never first
  on the only laptop with the user's Microsoft Account.
- Prepare a recovery plan (second admin account, WinRE access, BitLocker recovery key)
  and verify it before any test.

## Phase 4 — Implementation only after explicit approval

- Native C++ Credential Provider using the Windows SDK, in a separate project.
- Add a provider tile; never disable or replace existing system providers.
- Keep the Microsoft Account password provider and Windows Hello active.
- Never store the real Microsoft Account password.
- Signed binaries, staged rollout, and a documented recovery procedure.
- Re-test after each Windows update.

## Hard rules carried forward

- Never sacrifice access to the original Windows account.
- Never disable existing credential providers or Windows Hello.
- Never modify Winlogon, system files, BitLocker, Secure Boot or sign-in policies
  without a separate, explicit approval and a tested recovery path.
- Never implement an unsupported authentication bypass or a hidden backdoor.
- Never claim the prototype can log in to Windows.
