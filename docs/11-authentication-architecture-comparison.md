# 11 — Authentication Architecture Comparison

**Status:** research and comparison only. No native code exists and no Windows
setting was changed.
**Target:** Windows 11 Home, Microsoft Account (MSA), x64.
**Date:** December 2026.
**Host update (Dec 17, 2026):** detailed host-specific findings are kept outside
version control. See `docs/14-host-environment-investigation.md` for the sanitized
summary.

## Requirement under review

The original goal is a genuine Windows 11 sign-in experience with two consecutive
secret verification steps. The user must never be told that two steps exist. The
same UI, wording, field, button and error messages must be used throughout. Both
passcodes are knowledge-based secrets, not independent authentication factors and
not MFA. Windows Hello, the Microsoft Account password sign-in, and recovery options
must stay intact. No custom code may receive or store the real MSA password.

Confidence labels used below:

| Label | Meaning |
| --- | --- |
| **Officially supported** | Microsoft documents this as a public extension point, API, feature or recommended pattern. |
| **Technically possible but unsupported** | Can be made to work in practice, but Microsoft does not document or support this path. |
| **Unverified** | Not confirmed by official documentation found for this report; needs a VM test. |
| **Not feasible under current requirements** | Cannot meet the stated goal with supported APIs while keeping the constraints. |

## Part 1 — Critical architecture questions (A–H)

### A. Can a custom Credential Provider collect two independent passcodes inside one credential tile?

**Classification:** Officially supported interfaces / Unverified on Windows 11 Home.

- Microsoft documents `ICredentialProvider` and `ICredentialProviderCredential` as
  public interfaces. A provider defines its fields with
  `CREDENTIAL_PROVIDER_FIELD_DESCRIPTOR` and can change field state at runtime with
  `CREDENTIAL_PROVIDER_FIELD_STATE`. Fields must be declared before tiles are
  enumerated; they can be shown or hidden later. This is enough to reuse one or two
  fields for a hidden sequence.
- A provider can keep its own state inside the credential object and return
  `CPGSR_NO_CREDENTIAL_NOT_FINISHED` from `GetSerialization` until its own checks
  finish. This makes a two-step interaction technically possible inside one tile.
- However, Microsoft states that credential providers are **not enforcement
  mechanisms**. They gather and serialize credentials; LSA and authentication
  packages enforce security. The provider's own two-passcode check is only a local
  application-level check, not a Windows authentication factor.
- Whether LogonUI on **Windows 11 Home** behaves correctly with such a tile (focus,
  field updates, error display, lock and unlock) is **unverified** and needs the VM
  plan in `docs/12-vm-testing-environment.md`.
- The two passcodes are still both knowledge-based secrets. This does not create two
  independent factors.

**Sources:** ICredentialProvider, ICredentialProviderCredential,
ICredentialProviderEvents, CREDENTIAL_PROVIDER_FIELD_DESCRIPTOR, GetSerialization,
Credential Providers in Windows, Credentials Processes in Windows Authentication.

### B. Can it pass the result into an existing Windows authentication mechanism without receiving or storing the real Microsoft Account password?

**Classification:** Not feasible under current requirements for a Microsoft Account.
Officially supported only for credentials the provider itself legitimately collects
and serializes for an existing package (for example local account or domain
credentials), which does not help here.

- A provider serializes a credential blob (`CREDENTIAL_PROVIDER_CREDENTIAL_SERIALIZATION`)
  and names an authentication package. LSA passes the blob to that package. There is
  no documented "passcode verified" assertion or token that a third-party provider
  can hand to LSA to complete an MSA sign-in.
- Microsoft's guidance says to create a custom provider rather than wrap a system
  provider, and warns that wrapping a system provider can cause "problematic
  behavior" and even prevent users from accessing their device. No supported public
  API was found that lets a custom tile call the Microsoft Account system provider,
  read its result, or reuse its session.
- CloudAP is the modern Windows authentication package for cloud sign-in and has a
  plugin framework. Microsoft documents the Entra ID plugin. No public third-party
  API is documented for a custom tile to run an MSA password check. Third-party
  CloudAP plugins are not a supported path (Microsoft-signed plugins only; that
  detail is outside official docs and should be treated as unsupported).
- A custom tile that asks for the MSA password would itself receive and hold the
  plaintext password. That directly violates the project rule.

**Sources:** Credential Providers in Windows (custom providers, wrapping guidance),
Credentials Processes in Windows Authentication, LSA and authentication package
overview, CREDENTIAL_PROVIDER_CREDENTIAL_SERIALIZATION, Primary Refresh Token /
CloudAP concept.

### C. Can it add an additional authentication requirement while preserving the original Microsoft Account sign-in?

**Classification:** Not feasible under current requirements as a mandatory hidden
requirement. A separate optional tile can coexist, but that is not an enforcement
mechanism.

- A custom provider is an additional tile. Microsoft explicitly allows multiple
  credential providers on one machine.
- The user can still pick the system Microsoft Account password tile or Windows
  Hello. Nothing in the supported model forces the user through the custom tile
  before using a system tile. Blocking or disabling system providers is forbidden by
  the project rules and Microsoft strongly recommends keeping at least one system
  provider for every user.
- Microsoft's "Scenario B" guidance describes an MSA user with a broken third-party
  provider who must still be able to sign in with a system provider. This assumes
  the system provider remains available.
- Result: you can add an optional extra tile, but you cannot make it a mandatory
  gate for MSA sign-in without removing/ disabling system sign-in paths (not
  allowed) or handling the MSA password in custom code (not allowed).

**Sources:** Credential Providers in Windows (system provider recommendation,
Scenario A/B, custom providers, wrapping guidance), CREDENTIAL_PROVIDER_USAGE_SCENARIO.

### D. Can it enforce the additional requirement for both initial sign-in and unlocking an existing session?

**Classification:** Technically possible to offer a tile in both scenarios
(Officially supported interfaces) / Not feasible to enforce it as mandatory /
Unverified on Windows 11 Home.

- `CREDENTIAL_PROVIDER_USAGE_SCENARIO` includes `CPUS_LOGON` (initial sign-in) and
  `CPUS_UNLOCK_WORKSTATION` (unlock). A provider can support both.
- A provider must handle each scenario correctly, or return no credentials for a
  scenario it does not support. Wrong handling can add a broken or confusing tile.
- Even if the custom tile appears in both scenarios, the user can unlock with
  Windows Hello or the MSA password tile. The same bypass as question C applies.
- Exact Home-edition behavior in both scenarios is unverified and must be tested on
  a disposable VM before any real use.

**Sources:** CREDENTIAL_PROVIDER_USAGE_SCENARIO, ICredentialProvider,
Credential Providers in Windows.

### E. Can Windows Hello or FIDO2 security keys provide a supported alternative?

**Classification:** Officially supported as alternative sign-in methods /
Not feasible as a chained second step inside a custom hidden tile.

- **Windows Hello** (PIN, fingerprint, face, iris) is a set of system credential
  providers and is supported on Windows 11 Home. It is tied to the Microsoft
  Account and uses key-based authentication. Third-party code has no documented API
  to read Hello secrets or trigger a Hello gesture as a second factor inside a
  custom credential provider.
- **FIDO2 security keys / passkeys** are officially supported. Microsoft Support
  describes adding a security key or passkey to a Microsoft account and using it to
  sign in. Windows supports passkeys with Windows Hello, external FIDO2 keys, and
  mobile devices. FIDO2 security key sign-in to Windows devices is documented for
  Microsoft Entra ID accounts. Exact lock-screen behavior for a **local Microsoft
  Account on Windows 11 Home** with a passkey/security key is **unverified** and
  should be tested in the VM.
- These methods are **alternatives** to password sign-in, not an extra consecutive
  step on top of a custom hidden passcode tile. No documented API lets a third-party
  Credential Provider require "custom passcode, then Hello gesture" in one tile.
- Security-wise, Hello or a FIDO2 key is much stronger than a second knowledge
  secret. If the goal is stronger protection, native supported options are better
  than custom code. They still do not meet the "hidden two consecutive passcodes"
  UX requirement.

**Sources:** Windows Hello for Business overview (Hello vs Hello for Business
comparison), How Windows Hello for Business authentication works, Windows 11
requirements, Support for Passkeys in Windows, Create and save a passkey, Sign in to
your account with a security key, FIDO2 security key sign-in to Windows (Entra ID),
Windows passwordless experience.

### F. Can the design work offline?

**Classification:** Mixed — local custom check: Officially supported (if built
locally); MSA offline sign-in: Unverified; Windows Hello: Officially supported for
local unlock after setup; FIDO2/security key offline behavior: Unverified.

- The current prototype is fully offline; it never contacts any network.
- A custom Credential Provider could perform a local passcode check offline. That
  check would only protect a local gate; it still cannot authenticate the MSA
  offline by itself.
- Windows uses cached credentials for domain sign-in when a domain controller is not
  reachable (documented). Microsoft documentation reviewed for this report does not
  clearly describe the offline MSA sign-in window on Windows 11 Home. Treat it as
  unverified and test it in the VM (disconnect the virtual network adapter after
  initial setup and try sign-in/unlock).
- Windows Hello PIN/biometric unlock works locally after setup and should work
  offline for device unlock. First-time setup and MSA recovery need the network.
- A FIDO2 security key is a local cryptographic device, but whether it can complete
  Windows sign-in for a local MSA offline is unverified.

**Sources:** Credentials Processes in Windows Authentication (cached credentials,
credential storage), Windows 11 requirements (Home needs internet + Microsoft
Account for first setup), Windows Hello overview.

### G. Can the custom provider coexist safely with Microsoft's existing providers?

**Classification:** Officially supported, with documented recovery guidance.

- Microsoft states multiple credential providers can be installed on a single
  machine and recommends that at least one system credential provider always remains
  available for every user. Microsoft's Scenario A and B explain that if a
  third-party provider breaks after an update, a system provider is the recovery
  path.
- Custom providers are documented as the preferred extension path. Wrapping a
  system provider is explicitly **not recommended** because it can cause problematic
  behavior or lockout, especially with Windows updates.
- Coexistence is safe only if the custom provider is added as an extra tile, never
  replaces or disables system providers, and is tested against real Windows updates.

**Sources:** Credential Providers in Windows (system providers, custom providers,
wrapping credential providers), Credentials Processes in Windows Authentication.

### H. What happens when the custom provider crashes or fails to initialize?

**Classification:** Supported recovery guidance exists / Exact crash behavior is
Unverified on Windows 11 Home.

- Microsoft's guidance covers the case where a third-party provider stops working
  (for example after an update): keeping a system provider guarantees the user can
  still sign in. It does not promise isolation for a faulty third-party provider.
- Credential provider DLLs are loaded into the LogonUI/credential UI process on the
  secure desktop. A defect in initialization, enumeration, field updates,
  `GetSerialization`, or shutdown can affect sign-in for the current user (for
  example a slow or hanging tile).
- The exact behavior on Windows 11 Home (tile skipped, LogonUI restarted, timeout,
  error shown) is **unverified** and needs VM testing. Never assume the provider
  fails in a harmless way.
- Recovery must not depend on the provider working: keep system providers, keep a
  tested second administrator account, confirm WinRE access, and keep the BitLocker
  recovery key available. See `docs/13-recovery-architecture.md`.

**Sources:** Credential Providers in Windows (Scenario A/B, system providers),
Credentials Processes in Windows Authentication (LogonUI flow), WinRE and BitLocker
recovery docs.

## Part 2 — Architecture options

Each option is judged against the original requirements. Technical interest is not
a reason to recommend an option.

### Option A — Custom Credential Provider with an internal two-passcode flow, then a supported Windows authentication mechanism

How it would work: a C++ Credential Provider adds one tile. The tile collects a
first passcode and a second passcode with the same UI and generic messages. After
both pass, it serializes a credential for an existing Windows authentication
package (for example the MSA password or a local credential path).

| Question | Result |
| --- | --- |
| Works on Windows 11 Home? | Unverified. Provider framework is documented; Home-specific loading and UI behavior need VM tests. |
| Supports Microsoft Account? | Only partially. The custom tile cannot securely complete MSA sign-in; the MSA password tile must stay separate. |
| Enforces two independent checks? | No. It can check two local passcodes, but it cannot make the system MSA sign-in require them. Both are knowledge secrets anyway. |
| Hidden two-stage UI? | Technically possible in one tile via field state and `CPGSR_NO_CREDENTIAL_NOT_FINISHED`; Home behavior unverified. |
| Real Windows account password in custom code? | If it collects the MSA password: yes, which is forbidden. If it keeps the system MSA tile: custom code does not need it, but then the extra check is not enforced for MSA. |
| Supports logon and unlock? | Interfaces support `CPUS_LOGON` and `CPUS_UNLOCK_WORKSTATION`; enforcement and Home behavior unverified. |
| Works offline? | The local two-passcode check can work offline. MSA sign-in offline behavior is unverified. |
| Recovery risks? | High if the tile is treated as the main path: provider crash, update breakage, forgotten passcodes, lockout risk. Keeping system providers mitigates but does not remove the risk. |

**Verdict:** Does not meet the core requirement of enforced hidden two-step MSA
sign-in without handling the MSA password. Not recommended.

### Option B — Windows Hello-based authentication with an additional independent authentication requirement

How it would work: use Windows Hello (PIN/biometrics) as the supported sign-in, and
add another check before or after it.

| Question | Result |
| --- | --- |
| Works on Windows 11 Home? | Windows Hello is supported on Home (PIN always; biometrics with compatible hardware). The "additional requirement" part has no supported chaining mechanism. |
| Supports Microsoft Account? | Yes, Windows Hello is tied to the Microsoft Account. |
| Enforces two independent checks? | No supported way to force "custom check then Hello" in one flow. Hello is an alternative tile; a custom tile cannot trigger Hello as a mandatory second step. |
| Hidden two-stage UI? | No. The Hello tile is a separate system UI; a custom tile cannot replace it. |
| Real Windows account password in custom code? | No, if only Hello is used. |
| Supports logon and unlock? | Yes for Hello itself, for supported hardware/configuration on Home (device unlock). |
| Works offline? | Hello PIN/biometric unlock works locally after setup; first-time setup and account recovery need network. |
| Recovery risks? | Low to moderate. Keep the MSA password tile and account recovery methods available. |

**Verdict:** Stronger security than two passcodes, but it does not meet the hidden
two-consecutive-passcodes requirement. Useful as a native security improvement, not
as the original feature.

### Option C — FIDO2 security key or another supported strong authentication method combined with a custom pre-authentication gate

How it would work: keep a supported strong sign-in (passkey/security key) and place
a custom passcode tile before it.

| Question | Result |
| --- | --- |
| Works on Windows 11 Home? | Passkeys/security keys are supported in Windows 11 for Microsoft accounts and supported sign-in flows; exact lock-screen sign-in for a local MSA on Home is unverified and needs a VM test. |
| Supports Microsoft Account? | Yes, Microsoft accounts can register passkeys and security keys for sign-in. |
| Enforces two independent checks? | No supported way to chain a custom tile and the security key tile. The user can choose the key tile directly, or choose another provider. |
| Hidden two-stage UI? | No. The security key/passkey prompt is a separate system UX; a custom tile cannot drive it. |
| Real Windows account password in custom code? | No. |
| Supports logon and unlock? | Passkey/security key sign-in to Windows is documented for Entra ID; local MSA lock-screen behavior unverified. |
| Works offline? | Unverified for local MSA sign-in/unlock. Setup and recovery need network. |
| Recovery risks? | Moderate. A lost key needs a backup key or Microsoft account recovery; keep system providers and recovery methods. |

**Verdict:** Best native security option among the four, but it does not provide a
hidden custom two-step gate and cannot be enforced together with one. Not the
original requirement.

### Option D — Separate local authentication architecture that preserves the Microsoft Account and existing recovery options

How it would work: leave Windows sign-in untouched (MSA password + Windows Hello +
all system providers). Optionally run the hidden two-passcode UI as a clearly
labelled user-mode app after Windows sign-in/unlock (like the current prototype), or
add a local custom Credential Provider tile that is visibly optional. Recovery and
Windows authentication never depend on custom code.

| Question | Result |
| --- | --- |
| Works on Windows 11 Home? | Yes. It uses only supported Windows sign-in and a normal desktop app; no native components are needed for the app-level gate. |
| Supports Microsoft Account? | Yes. MSA sign-in stays fully native. |
| Enforces two independent checks? | No for Windows security. The app-level gate is a UX layer after Windows unlock and can be bypassed. A local custom tile is optional. Two knowledge passcodes are not independent MFA factors. |
| Hidden two-stage UI? | Yes inside the custom app (as today). The Windows sign-in UI itself stays native and untouched. |
| Real Windows account password in custom code? | No. Custom code never sees the MSA password. |
| Supports logon and unlock? | Windows logon/unlock is handled by native Windows. The app gate runs only after the user reaches the desktop; it is not part of OS lock. |
| Works offline? | Yes for the app-level gate. MSA sign-in/offline behavior stays Windows' own behavior. |
| Recovery risks? | Low. Windows system providers, Windows Hello, WinRE and BitLocker recovery are untouched. A broken app gate does not block Windows sign-in. |

**Verdict:** Closest safe alternative under the constraints. It preserves the MSA,
Windows Hello, recovery and Windows security. It does **not** deliver a genuine
Windows-native two-step sign-in. It must be described as a user-mode UX layer, not
as a security boundary.

### Option comparison table

| Criterion | A: Custom CP | B: Hello + extra | C: FIDO2/key + gate | D: Separate local app |
| --- | --- | --- | --- | --- |
| Windows 11 Home | Unverified | Supported (Hello); extra step unsupported | Supported (passkeys/keys); MSA lock-screen unverified | Supported |
| Microsoft Account | Separate system tile only | Supported | Supported (account passkeys/keys) | Supported (native, untouched) |
| Two enforced independent checks | No | No | No | No (app-level only) |
| Hidden two-stage UI | Possible in one tile (unverified on Home) | No | No | Yes, in app only |
| MSA password handled by custom code | No if system tile kept; yes if tile collects it (forbidden) | No | No | No |
| Logon and unlock | Interfaces support both; mandatory enforcement no | Hello supports device unlock | Entra documented; MSA unverified | Native Windows for both; app gate after unlock only |
| Offline | Local gate yes; MSA unverified | Yes for Hello unlock | Unverified for MSA | Yes for app gate |
| Recovery risk | High if treated as primary | Low–Medium | Moderate | Low |
| Meets original requirement? | No | No | No | No (closest safe alternative) |

## Recommended authentication architecture

**Recommended:** Option D as the safe baseline, combined with native Windows
hardening. Do not build Option A as a security feature.

1. **Keep Windows sign-in native.** Keep the Microsoft Account password tile and
   Windows Hello enabled at all times. Never remove, disable or wrap system
   providers.
2. **Use supported strong sign-in for real security.** Turn on Windows Hello PIN
   and/or biometrics, and consider a Microsoft account passkey or security key for
   account sign-in. These are officially supported and stronger than hidden
   knowledge-based passcodes.
3. **Keep the two-passcode experience as a clearly labelled prototype/app-level
   gate.** The current WPF app can remain as a visual demo or an optional post-unlock
   user-mode gate. It must say it does not authenticate or unlock Windows. A
   user-mode gate is convenience only; it can be bypassed (Task Manager, safe mode,
   another account) and must not be sold as device protection.
4. **Keep recovery independent.** Follow `docs/13-recovery-architecture.md`: system
   providers, tested second local admin, WinRE access, saved BitLocker/device
   encryption recovery key. Recovery must never depend on custom code.
5. **If a native tile is still desired for research:** limit it to a VM experiment
   that adds a harmless optional tile, measures Home behavior, and validates the
   unverified items in Part 1. Do not deploy it to the local machine.

### Why not GO

The original requirement is a hidden two-step gate that is part of genuine Windows
sign-in and preserves the Microsoft Account, Windows Hello and recovery. Under
officially supported Windows APIs on Windows 11 Home that would require one of:

- collecting and checking the real MSA password in custom code (forbidden), or
- calling/wrapping Microsoft's MSA system provider (no supported API found;
  Microsoft advises against wrapping), or
- blocking other providers/Hello (forbidden and unsafe), or
- an unsupported custom authentication package/CloudAP plugin path (unsupported,
  high risk, not acceptable).

None is allowed. The decision is **NO-GO** for the original architecture. The
closest secure alternative is Option D with native strong sign-in. See
`docs/08-future-integration-roadmap.md` for decision gates.

## Unresolved technical questions

- Windows 11 Home: does it load a registered third-party Credential Provider in
  logon and unlock? Does any Home-specific policy limit it?
- Windows 11 Home: LogonUI behavior when a provider crashes, hangs, or returns
  invalid field state.
- Exact MSA offline sign-in behavior and time window on Windows 11 Home.
- Whether a local Microsoft Account on Windows 11 Home can sign in or unlock from
  the lock screen with a passkey or FIDO2 security key.
- Whether Microsoft provides any future supported API for a custom tile to hand off
  to a system provider or Windows Hello. None is documented today.

## Official Microsoft documentation references

- Credential Providers in Windows — https://learn.microsoft.com/en-us/windows/win32/secauthn/credential-providers-in-windows
- Credentials Processes in Windows Authentication — https://learn.microsoft.com/en-us/windows-server/security/windows-authentication/credentials-processes-in-windows-authentication
- ICredentialProvider — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialprovider
- ICredentialProviderCredential — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialprovidercredential
- ICredentialProviderEvents — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nn-credentialprovider-icredentialproviderevents
- ICredentialProviderCredential::GetSerialization — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/nf-credentialprovider-icredentialprovidercredential-getserialization
- CREDENTIAL_PROVIDER_CREDENTIAL_SERIALIZATION — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/ns-credentialprovider-credential_provider_credential_serialization
- CREDENTIAL_PROVIDER_USAGE_SCENARIO — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/ne-credentialprovider-credential_provider_usage_scenario
- CREDENTIAL_PROVIDER_FIELD_DESCRIPTOR — https://learn.microsoft.com/en-us/windows/win32/api/credentialprovider/ns-credentialprovider-credential_provider_field_descriptor
- Windows Hello for Business overview (Windows Hello vs Windows Hello for Business) — https://learn.microsoft.com/en-us/windows/security/identity-protection/hello-for-business/
- How Windows Hello for Business authentication works — https://learn.microsoft.com/en-us/windows/security/identity-protection/hello-for-business/how-it-works-authentication
- Windows Hello for Business authentication method (Entra ID) — https://learn.microsoft.com/en-us/entra/identity/authentication/concept-authentication-windows-hello
- Understanding Primary Refresh Token / CloudAP — https://learn.microsoft.com/en-us/entra/identity/devices/concept-primary-refresh-token
- Support for Passkeys in Windows — https://learn.microsoft.com/en-us/windows/security/identity-protection/passkeys/
- Configure Windows Passwordless Experience — https://learn.microsoft.com/en-us/windows/security/identity-protection/passwordless-experience
- FIDO2 Security Key Sign-in to Windows (Entra ID) — https://learn.microsoft.com/en-us/entra/identity/authentication/howto-authentication-passwordless-security-key-windows
- Sign in to your account with a security key (Microsoft Support) — https://support.microsoft.com/en-us/security/sign-in-to-your-account-with-a-security-key
- Create and save a passkey (Microsoft Support) — https://support.microsoft.com/en-us/windows/security/identity-signin/create-and-save-a-passkey
- Windows 11 requirements — https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements
- ADMX_CredentialProviders Policy CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-credentialproviders
- CredentialProviders Policy CSP — https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-credentialproviders
- Windows Recovery Environment (Windows RE) technical reference — https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/windows-recovery-environment--windows-re--technical-reference?view=windows-11
- BitLocker recovery overview — https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview
- Recovery options in Windows (Microsoft Support) — https://support.microsoft.com/en-us/windows/experience/backup-recovery/recovery-options-in-windows
