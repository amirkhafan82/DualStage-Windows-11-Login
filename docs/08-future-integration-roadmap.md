# 08 — Future Integration Roadmap (Not Implemented in Phase 1)

Phase 1 is a standalone visual prototype. It does **not** authenticate or unlock
Windows. The notes below are research topics for a later, separately approved phase.

## Phase 2 — Research and feasibility (no code on the real sign-in path)

Investigate, without changing the machine:

1. **Windows 11 Home compatibility** — confirm which credential provider and
   sign-in extensibility interfaces are usable on Home edition.
2. **Microsoft Account authentication** — understand how the MSA provider works and
   whether a custom provider can wrap it or must coexist with it.
3. **Windows Hello compatibility** — how Hello (PIN, biometrics) interacts with a
   custom provider and how it can remain available.
4. **Windows Credential Provider interfaces** — `ICredentialProvider`,
   `ICredentialProviderCredential`, `ICredentialProviderSetUserArray`, serialization
   and logon UI behavior.
5. **LSA authentication requirements** — package registration, trust, and
   `LsaLogonUser` requirements for a real logon package.
6. **Alternative sign-in providers** — supported extension points versus unsupported
   hooks; prefer documented, supported APIs.
7. **Secure recovery architecture** — a tested, offline recovery path (for example a
   second admin account plus WinRE) before any change to the sign-in screen.

## Phase 3 — Design review and threat model

- Decide whether "second passcode" is a wrapper that calls the real Windows
  credential after stage 1, or a separate factor. Never store real Windows passwords.
- Threat model: lockout risk, offline access, tampering, recovery, updates.
- Test plan on a disposable VM or spare machine first — never first on the only
  laptop with the user's account.

## Phase 4 — Implementation only after explicit approval

- Native C++ Credential Provider using the Windows SDK, built in a separate project.
- No changes to existing providers, no disabling of Windows Hello or MSA.
- Signed binaries, staged rollout, and a documented recovery procedure.

## Hard rules carried forward

- Never sacrifice access to the original Windows account.
- Never implement an unsupported authentication bypass.
- Never claim the Phase 1 prototype can log in to Windows.
