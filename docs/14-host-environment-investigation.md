# 14 — Host Environment Investigation (Sanitized Summary)

**Status:** The detailed read-only host inspection is kept outside version control.
This public document keeps only the generic findings that affect the architecture.
**Date:** December 2026.

## 1. Why this summary is generic

Machine-specific details are not published. Host identifiers, account names and
profile paths, security configuration, encryption and firmware state, password
metadata, local account inventory and storage details are intentionally omitted.
Detailed lab notes stay on the local machine.

## 2. Generic conclusions retained

| Topic | Generic finding | Effect on the architecture |
| --- | --- | --- |
| Account type | The target account may be a local account or a Microsoft Account. | Analysis covers both; the NO-GO for replacing Windows sign-in is unchanged. |
| Windows Hello | Hello may be unconfigured on the machine. | Do not rely on Hello until it is verified as available and enrolled. |
| Disk encryption | Encryption may be off on some volumes. | Enable device encryption and save the recovery key offline before any native security experiment (separate approval). |
| Administrator rights | The signed-in account may have administrator rights. | Local administrator rights bypass any user-mode gate. |
| Recovery account | A second tested administrator account is not guaranteed to exist. | Create and verify one on the disposable VM or with explicit approval. |
| VM lab storage | Free disk space may be below the recommended size. | Free space or use external storage before creating a VM. |
| Virtualization | A third-party hypervisor may be needed on Home. | Choose a supported VM platform; keep host security settings unchanged. |

## 3. What this changes for the Phase 3 analysis

1. The account target may be local rather than a Microsoft Account. The analysis
   for both targets remains valid.
2. A custom Credential Provider plus LSA package is technically possible but
   unsupported and is not acceptable under the project rules.
3. Windows Hello is not an option until it is configured on the target device.
4. Disk encryption and a saved recovery key are recommended as a separate,
   user-approved security task.
5. Local administrator rights bypass any custom sign-in gate.
6. Ensure enough free disk space before creating the VM lab.
7. A third-party hypervisor is the practical virtualization option on Home.

## 4. Decision impact

- **NO-GO for the original architecture is unchanged.** A hidden mandatory
  two-step gate inside real Windows sign-in cannot be enforced with supported APIs
  while keeping system providers, Windows Hello, recovery and the no-secret rule.
- **Closest safe path remains Option D:** keep native Windows sign-in, keep the
  hidden two-passcode flow as a clearly labelled user-mode UX demo, and never let
  recovery depend on custom code.
- Recommended hardening before any future native work (separate approval):
  1. Enable device encryption/BitLocker and save the recovery key offline.
  2. Create or verify a visible second local administrator account and test it.
  3. Test WinRE access.
  4. Set up Windows Hello if supported, or document that only password sign-in is
     available.
  5. Ensure enough free space for the disposable VM.

## 5. Hard boundaries kept

- No account type, password, PIN, Hello or sign-in option was changed.
- No Credential Provider was built, registered or unregistered.
- No Winlogon, LSA, authentication package, registry authentication key, policy,
  BitLocker, Secure Boot or TPM setting was changed.
- No secret was retrieved, displayed, logged or stored.
