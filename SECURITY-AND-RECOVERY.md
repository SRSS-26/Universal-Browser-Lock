# Security and recovery status

## Implemented in this MVP
- Local password setup with a 12-character minimum.
- PBKDF2-HMAC-SHA-256 password verifier (600,000 iterations), random salt, and constant-time comparison.
- Settings encrypted with Windows DPAPI in the current Windows user's context.
- Ten one-time recovery codes stored as salted verifiers, not plaintext.
- Temporary delay after repeated incorrect password attempts.
- Application-window idle lock, manual lock, password change, and optional per-user Windows startup entry.
- Hosted Windows x64 self-contained build workflow.

## Not implemented / not guaranteed
- Email or SMS delivery, online identity verification, or cloud recovery backend.
- A Windows secure desktop, system-wide browser blocking, or resistance to administrator/process termination.
- Signed releases, independent security audit, or full compatibility testing.
- Browser-profile encryption or protection from other processes running with the same user privileges.

## Threat-model note
This app protects its own UI and local configuration. It is not a substitute for Windows sign-in, a separate standard Windows account, BitLocker, or administrator policy. Someone with access to the same Windows session may launch browsers directly or terminate this app. This MVP cannot make every browser unbypassable.

## Email/SMS recovery
Do not commit provider keys. A production recovery service needs a separately deployed backend, verified email and phone ownership, expiring one-time challenges, strict attempt/rate limits, replay prevention, safe audit logs, notifications after reset, and an owner-approved recovery procedure. Messaging may incur charges. Configure this only after choosing a provider and approving deployment and costs.
