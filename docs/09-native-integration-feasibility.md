# 09 — Native Windows Integration Feasibility Report

**Status:** research only. No native code exists. No Windows setting was changed.
**Target:** Windows 11 Home, Microsoft Account, x64.
**Date:** December 2026.
**Host update (Dec 17, 2026):** detailed host-specific findings are kept outside
version control. See `docs/14-host-environment-investigation.md` for the sanitized
summary. The
Microsoft Account analysis below remains valid for an MSA target.

## Method and confidence labels

This report uses official Microsoft Learn documentation as the primary source.
Links are listed at the end. Every claim below has one of these labels:

| Label | Meaning |
| --- | --- |
| **Supported** | Microsoft documents this as a public extension point or API. |
| **Possible, unsupported** | Technically possible, but not documented as a supported path. |
| **Unverified** | Not confirmed by official documentation found for this report. Needs a test. |
| **Needs VM test** | Verified only by experiment on a disposable Windows 11 Home VM. |

## Executive summary

| Question | Finding | Label |
| --- | --- | --- |
| Can third parties build a Credential Provider? | Yes. It is a documented Windows extension point. | Supported |
| Can a custom provider coexist with the Microsoft Account provider? | Yes in principle. Microsoft recommends keeping at least one system provider for every user and warns that removing all system providers can lock users out. | Supported |
| Can a custom provider hide a two-step UI inside one tile? | The Logon UI draws the tile from the provider. A provider can return custom fields and run its own validation before serialization. Exact LogonUI behaviour on Windows 11 Home must be tested. | Possible, supported APIs / Needs VM test |
| Can a third-party provider complete a real Microsoft Account sign-in without the system provider? | No documented path found. The MSA password must be handled by Microsoft's system authentication path. | Unverified / not demonstrated |
| Can a custom provider call or wrap the Microsoft Account system provider? | No supported public interface for this was found. The Microsoft guidance describes third-party providers as additional providers and recommends keeping system providers. | Possible, unsupported |
| Does Windows Hello keep working? | Hello (PIN, fingerprint, face, iris) is a system credential provider. It stays available if not disabled. Whether a custom provider can require a Hello gesture is not documented. | Supported coexistence / Unverified interaction |
| Is a custom provider allowed on Windows 11 Home? | No official statement says Home blocks the credential provider framework. Some credential-provider management policies list only Pro, Enterprise, Education and IoT Enterprise. That is a policy limit, not proof of a runtime block. | Unverified on Home |
| Do we need a custom LSA authentication package? | No, not for a provider that hands credentials to an existing authentication package. A custom package is a much deeper, riskier step. | Supported existence / Needs design |
| Is a real two-step Windows sign-in with MSA feasible now? | Not proven. It requires VM experiments and a design that never stores the real password. | Unverified |

**Bottom line:** the UI prototype is safe and complete. Real native integration is
research-stage only. A real two-step flow with a Microsoft Account is **not** shown to
be achievable with supported public APIs. Do not promise it.

## A. Windows Credential Provider

### Interfaces (Supported)

| Interface / type | Role |
| --- | --- |
| `ICredentialProvider` | Main entry point. Logon UI asks it how many credential tiles to enumerate and which is default. Also receives `SetSerialization` and usage scenario. |
| `ICredentialProviderCredential` | One tile/credential. Provides field descriptors, field values, submit button text, bitmap, and serializes the credential in `GetSerialization`. |
| `ICredentialProviderEvents` | Callback interface so the provider can tell Logon UI or Credential UI that credentials or fields changed (for example after an async check). |
| `CREDENTIAL_PROVIDER_CREDENTIAL_SERIALIZATION` | Output of `GetSerialization`: `ulAuthenticationPackage` plus the serialized credential bytes. |
| `ICredentialProviderSetUserArray` | Optional interface that gives the provider the list of users. `docs/08` mentioned it earlier; it is optional. |

### Flow in Logon UI (Supported description)

1. Winlogon starts Logon UI after Ctrl+Alt+Delete (secure attention sequence).
2. Logon UI asks every registered credential provider how many tiles it wants.
3. A provider can mark one tile as default.
4. The user picks a tile and enters data. The provider validates or checks its own
   state, then `GetSerialization` is called on submit.
5. For `CPUS_LOGON` and `CPUS_UNLOCK_WORKSTATION`, the serialized data goes to Winlogon
   and then LSA. For `CPUS_CREDUI` it goes to the calling application.
6. LSA passes the serialized credential to the authentication package named by
   `ulAuthenticationPackage`.

### Unlock scenarios (Supported / Needs VM test)

- `CPUS_LOGON` covers sign-in at boot or after sign-out.
- `CPUS_UNLOCK_WORKSTATION` covers unlocking a locked session. The system may ask the
  provider for a different credential tile for unlock.
- A custom provider must handle both scenarios correctly, or return no credentials for
  the unsupported one. Wrong handling can add a broken tile. Testing on a VM is required.

### Two-step inside one tile (Needs VM test)

- A provider can define its own fields and its own In-field validation. A "two-step"
  interaction inside one tile is technically possible by keeping state in the
  credential object and returning `CPGSR_NO_CREDENTIAL_NOT_FINISHED` until both steps
  pass.
- This only hides the second step from the Logon UI drawing. The provider code and its
  configuration still contain the logic. It is not a security boundary.
- A real Microsoft Account password cannot be checked by the provider itself. The
  provider does not have a supported way to verify an MSA password locally. If the tile
  asks for the MSA password, the provider would hold the plaintext password in memory
  and pass it to a system authentication package, which is exactly what this project
  forbids.

### Registration and loading (Supported, but out of scope now)

- Credential Provider COM classes are registered under the credential provider
  registry area (`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\Credential Providers`).
  This needs administrator rights and changes the real sign-in screen.
- **Not authorized in this phase.** No key was read or written.
- Provider DLLs are loaded into Logon UI on the secure desktop. A crash or hang can
  affect sign-in. Microsoft's guidance says to keep system providers available for
  recovery.

## B. Microsoft Account

| Topic | Finding | Label |
| --- | --- | --- |
| Coexistence | Microsoft's "Credential Providers in Windows" article covers MSA, AD and Entra examples and says to keep at least one system credential provider for every user. A custom provider adds a tile; it does not need to remove the MSA tile. | Supported |
| Safe coexistence | Keep the "Microsoft account" password tile and Hello tile active. Never delete or disable them. | Supported recommendation |
| Real password handling | The real Microsoft Account password must be verified through Microsoft's system sign-in path. The exact internal provider and serialization for local MSA on Windows 11 Home is not fully described in the public docs reviewed. | Unverified |
| Wrapping / calling the MSA provider | No documented API lets a third-party provider hand input to the MSA system provider or read its result. Wrapping system providers is not described as a supported pattern. | Possible, unsupported |
| CloudAP | Microsoft documentation describes CloudAP as the cloud authentication provider for Entra ID (Windows Hello for Business). It does not give a public third-party API to run an MSA password check from a custom tile. | Supported for Entra description / Unverified for MSA |
| Password changes | If a provider stored anything about the account password, a later password change would break it. Never store it. | Project rule |

**Conclusion:** a custom tile can add an extra gate before the user reaches the MSA
password tile, but a single tile that collects the MSA password itself is not shown to
be supported. That is a core feasibility gap for the original two-stage vision.

## C. Windows Hello

| Topic | Finding | Label |
| --- | --- | --- |
| Provider type | PIN, fingerprint, face and iris are system credential providers. | Supported |
| Coexistence | A custom provider is an additional tile. Hello stays available if its provider is not disabled. The project rules forbid disabling it. | Supported |
| PIN / biometric data | PIN and biometric templates are protected by the system and TPM. A third-party provider has no supported API to read them or to verify them directly. | Supported architecture / Unverified API detail |
| Triggering Hello from a custom tile | No documented API lets a custom provider start a Hello gesture as a second factor. | Unverified / not demonstrated |
| Entra flow | For Entra ID, a Hello gesture unlocks a key and CloudAP signs a nonce. This is separate from a local Microsoft Account flow. | Supported (Entra) |
| Security effect | Removing or weakening Hello would reduce security. It stays untouched. | Project rule |

## D. Windows Authentication (LSA and authentication packages)

| Topic | Finding | Label |
| --- | --- | --- |
| LSA role | Credential providers collect and serialize credentials. LSA and authentication packages evaluate them and create the logon session. | Supported |
| `LsaLogonUser` | Authenticates logon data using a named authentication package and returns a token on success. | Supported |
| Authentication packages | Packages such as NTLM, Kerberos and CloudAP are LSA components. Credential providers pick the package via `ulAuthenticationPackage` in the serialized credential. | Supported |
| Custom authentication package | A custom security package (SSP/AP) is a documented but advanced extension point. It requires a signed DLL loaded into LSASS, deep protocol knowledge and careful security review. A fault in LSASS can stop the machine. | Supported but high risk |
| Credential serialization | The provider builds the package-specific blob. A custom package would need its own blob format and trust decisions. It cannot replace the Microsoft Account cloud check. | Supported concept / Needs design |
| Recommendation | Do not build a custom LSA package for this project. A UI add-on provider that uses existing packages is the only lower-risk direction, and even that does not remove the MSA password-handling gap. | Recommendation |

## E. Windows 11 Home

| Topic | Finding | Label |
| --- | --- | --- |
| Credential provider framework | The framework is documented as part of Windows and has no documented Home-only block. | Supported platform docs / Unverified on Home |
| Management policies | The ADMX Credential Providers policy CSP (for example `DefaultCredentialProvider`) lists supported editions: Pro, Enterprise, Education, IoT Enterprise. Home is not listed. That limits policy-based control, not necessarily provider loading. | Supported policy doc |
| Microsoft Account | Windows 11 Home is designed around a Microsoft Account and supports Windows Hello. | Supported |
| BitLocker / device encryption | Home may have device encryption and Secure Boot active. Any signed-driver or code-integrity requirement for Logon UI DLLs must be checked before development. Changing these settings is forbidden. | Unverified |
| Registry and admin | Registering a provider needs administrator rights and edits the real sign-in path. Not allowed in this phase. | Supported |
| Test requirement | Every Home-specific question must be tested on a disposable Windows 11 Home VM, never on the daily laptop first. | Project rule |

## Security and recovery strategy

No change was made to the machine in this phase. Before any future test that touches
the real sign-in screen, all of these must be true:

1. **Keep the original sign-in.** The Microsoft Account password provider and Windows
   Hello stay enabled. The custom provider is only added as an extra tile.
2. **Second admin account.** Create and test a separate local administrator account
   before any logon-screen experiment.
3. **Recovery Environment.** Confirm WinRE is reachable (for example through Recovery
   settings or Windows installation media) and that you know how to remove a provider
   registry key offline.
4. **BitLocker key.** Save the BitLocker recovery key before any change if encryption is
   active. Do not modify BitLocker or Secure Boot settings.
5. **VM first.** Test only on a disposable VM with a snapshot first.
6. **Never store the real password.** No configuration file, log, telemetry or memory
   dump should keep it longer than the system sign-in call.

### Risk register

| Risk | Effect | Mitigation |
| --- | --- | --- |
| Failed provider registration | Tile missing; Logon UI may ignore the provider | Keep system providers; keep an offline removal method; test in VM |
| Provider crash or hang | Sign-in for the current user may fail or time out | No blocking calls in Logon UI callbacks; timeout the demo check; keep system providers; remove key via WinRE if needed |
| Windows updates | Provider may stop loading or change behaviour | Re-test after each update; use documented interfaces only; no undocumented hooks |
| Microsoft Account sign-in changes | Provider flow may break if it assumed internal MSA behaviour | Avoid assumptions about the MSA provider; keep it untouched |
| Password change | Stored secrets or cached checks become wrong or stale | Never store the real password; never cache account credentials |
| Recovery Environment access | Needed if the tile breaks; BitLocker may ask for a key | Test WinRE access and key availability before experiments |
| Alternative sign-in methods | Losing Hello or MSA password tile could lock the user out | Never disable other providers; do not set the custom tile as the only default |
| Security review | A custom provider runs on the secure desktop and could weaken security | Threat model first; code review; signed binaries; no hidden checks or bypasses |

## Hard constraints kept during this phase

- No Credential Provider registered.
- No Winlogon change.
- No change to the real Windows sign-in process.
- No registry authentication setting changed.
- No driver, service or scheduled task installed.
- No existing authentication method disabled.
- No BitLocker or Secure Boot setting touched.
- Nothing deployed to the real logon path.

## Recommended next phase

**Phase 3 — VM-only experiment and design review.**

1. Create a Windows 11 Home VM with a test Microsoft Account (or local account) and a
   snapshot.
2. Build a minimal, unsigned test Credential Provider that only adds a harmless tile and
   logs its callbacks. Measure: does Home load it, how does Logon UI treat it, how does
   unlock behave, and how does it coexist with the MSA and Hello tiles?
3. Confirm or reject the Home-edition questions marked **Needs VM test** and
   **Unverified** above.
4. Write the threat model and decide whether a real two-step experience can be built
   without handling the MSA password in third-party code.
5. Only after this evidence, ask for explicit approval before any change to the daily
   laptop.

## Official Microsoft documentation references

- ICredentialProvider — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialprovider
- ICredentialProviderCredential — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialprovidercredential
- ICredentialProviderEvents — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialproviderevents
- ICredentialProviderCredential::GetSerialization — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nf-credentialprovider-icredentialprovidercredential-getserialization
- CREDENTIAL_PROVIDER_CREDENTIAL_SERIALIZATION — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/ns-credentialprovider-credential_provider_credential_serialization
- Credential Providers in Windows — https://learn.microsoft.com/en-us/windows/win32/secauthn/credential-providers-in-windows
- Credentials Processes in Windows Authentication — https://learn.microsoft.com/en-us/windows-server/security/windows-authentication/credentials-processes-in-windows-authentication
- LsaLogonUser — https://learn.microsoft.com/en-us/windows/win32/api/ntsecapi/nf-ntsecapi-lsalogonuser
- Authentication Packages — https://learn.microsoft.com/en-us/windows/win32/secauthn/authentication-packages
- Windows Authentication Packages — https://learn.microsoft.com/en-us/windows/win32/secauthn/windows-authentication-packages
- Custom Security Packages — https://learn.microsoft.com/en-us/windows/win32/secauthn/custom-security-packages
- ADMX_CredentialProviders Policy CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-credentialproviders
- Windows Hello for Business authentication method (Entra ID) — https://learn.microsoft.com/en-us/entra/identity/authentication/concept-authentication-windows-hello
- How Windows Hello for Business authentication works — https://learn.microsoft.com/en-us/windows/security/identity-protection/hello-for-business/how-it-works-authentication
- Smart Card Architecture (sign-in components table) — https://learn.microsoft.com/en-us/windows/security/identity-protection/smart-cards/smart-card-architecture
---

## Phase 3 repository security audit

Reviewed during Phase 3 (research and documentation only; no code behavior changed):

| Check | Result |
| --- | --- |
| `bin/` and `obj/` tracked by Git | Not tracked. Ignored by `.gitignore` (`bin/`, `obj/`); directories exist only locally and are untracked/ignored. |
| Other build artifacts, logs, binaries, packages tracked | None tracked (`*.dll`, `*.exe`, `*.pdb`, `*.log`, `*.trx`, `TestResults/` are not present in Git). |
| `.gitignore` coverage | Added `.NET` build/test/IDE rules (`*.user`, `*.suo`, `.vs/`, `TestResults/`, `*.trx`, `*.coverage`, `*.nupkg`, `logs/`, `*.log`, `x64/`, `x86/`, etc.) and archive rule `*.zip` so the untracked local `docs.zip` cannot be committed by accident. |
| Plaintext demo credentials | `src/DualStage.Login/appsettings.json` holds `<DEMO_PASSCODE_1>` and `<DEMO_PASSCODE_2>`. These are demo values only, not linked to Windows, and are documented as non-secret. The real Microsoft Account password must never be stored there. |
| Unnecessary permissions | `app.manifest` uses `requestedExecutionLevel level="asInvoker"` with `uiAccess="false"`. No admin rights requested. |
| Logging risks | `DemoAuthenticationService` logs only `Demo verification completed.` No passcodes, step numbers, or match results. ViewModel logs only exit/restart messages. Log file is under `%LOCALAPPDATA%\\DualStageLogin\\logs\\app.log`. |
| Network access | No network code in the app. No third-party packages in the app project. |
| Dependencies | App: no NuGet packages. Test project: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio` only. |
| Registry / system changes | None. No credential provider, service, driver, Winlogon or security policy changes. |
| User data left untouched | The untracked local `docs.zip` was not deleted or modified; it is ignored by the updated `.gitignore`. |
---

## Phase 3 outcome — validation and decision (supersedes the Phase 3 plan above)

Phase 3 research is complete. No native component was built or registered.

**New documents:**

- `docs/10-threat-model.md` — STRIDE threat model, 18 threats, likelihood/severity
  scoring, 5×5 risk matrix and risk register.
- `docs/11-authentication-architecture-comparison.md` — answers A–H to the critical
  questions and comparison of Options A–D.
- `docs/12-vm-testing-environment.md` — disposable Windows 11 Home VM lab plan and
  mandatory pre-test checklist.
- `docs/13-recovery-architecture.md` — independent recovery plan, scenario
  procedures and drills.

**Key validated findings:**

- Custom Credential Provider interfaces are officially supported and multiple
  providers can coexist. Microsoft strongly recommends keeping at least one system
  provider for every user, and does not recommend wrapping system providers.
- Credential providers are not enforcement mechanisms. LSA and authentication
  packages enforce security. There is no documented public API for a custom tile to
  wrap or call the Microsoft Account system provider, to submit a "passcode
  verified" result to LSA, or to trigger Windows Hello/FIDO2 as a second step.
- Windows Hello and passkeys/FIDO2 security keys are officially supported strong
  alternatives, but they are alternatives, not a consecutive hidden second step.
- Windows 11 Home does not include Hyper-V, so the VM lab must use a third-party
  hypervisor (for example VirtualBox with TPM 2.0) or a Pro/Enterprise host.
- Some Home-specific behavior remains **Unverified** and needs VM tests:
  third-party provider loading on Home, LogonUI crash/hang behavior, exact MSA
  offline sign-in window, and local-MSA lock-screen passkey/security key behavior.

**Decision: NO-GO for the original architecture.** A hidden, mandatory two-step
sign-in that is part of genuine Windows sign-in with a Microsoft Account on Windows
11 Home cannot be achieved with officially supported APIs while keeping the
Microsoft Account, Windows Hello and recovery intact and while forbidding custom
code from handling the real MSA password or disabling/wrapping system providers.

**Closest secure alternative:** keep Windows sign-in native (MSA password + Windows
Hello, optionally a Microsoft account passkey/security key), keep all recovery
layers from `docs/13-recovery-architecture.md`, and keep the two-passcode experience
as a clearly labelled standalone/user-mode UX demo (Option D) that does not claim
to protect Windows. Any future VM experiment with an optional harmless test tile is
a separate, explicitly approved research step, not a security feature.

**Decision gates for any future native work (all required):**

| Gate | Requirement |
| --- | --- |
| G1 | The user accepts the NO-GO for the original mandatory hidden gate and chooses the Option D path (or explicitly approves a research-only VM tile experiment). |
| G2 | Disposable Windows 11 Home VM is built from official media with UEFI, Secure Boot, vTPM 2.0, test MSA and snapshots. |
| G3 | All items in `docs/12-vm-testing-environment.md` section 10 are checked, including second admin, WinRE and BitLocker recovery drills. |
| G4 | Any VM provider experiment uses only documented interfaces, adds an optional tile, never disables/wraps system providers or Windows Hello, never requests the real MSA password, and never makes network calls in LogonUI callbacks. |
| G5 | Findings from the VM experiment are recorded against the Unverified items in `docs/11-authentication-architecture-comparison.md`, including crash/timeout behavior. |
| G6 | Explicit approval is given before any change to the local machine; even then, system providers, recovery assets and the real Microsoft Account must remain untouched and protected. |

**The local machine was not changed during Phase 3.** No provider DLL was built or
registered, no Winlogon/registry/security setting was touched, and no VM was created
yet.
