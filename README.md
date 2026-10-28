# Universal Browser Lock — implementation starter

**Status: local UI prototype scaffold only.** This repository is not production-ready and does not yet enforce a system-wide browser lock, verify a master password, or implement email/SMS recovery. Do not rely on it to protect sensitive data.

## Goal

A Windows 11 desktop application intended to help protect access to browsers such as Chrome, Edge, Firefox, Brave, and Opera. The project prioritizes open-source components, local privacy, a clear recovery process, and owner approval before enabling paid services or security-sensitive system changes.

## Security model and limitations

A normal desktop app or topmost password overlay cannot guarantee that every browser is inaccessible. It can be bypassed by terminating the process, using another Windows account, booting alternate media, or accessing browser profile files directly. The intended security boundary should rely on Windows account permissions and session locking, not a visual overlay alone.

Recommended baseline:

1. Use a strong Windows sign-in and a separate standard Windows account for daily use.
2. Enable BitLocker where available and keep its recovery key separately.
3. If a background Windows service is added later, separate it from the interactive user-session UI and apply least privilege.
4. Never disable Task Manager, Windows Security, accessibility tools, or Windows recovery options as a lock mechanism.
5. Document administrator-level bypasses honestly; no software can be guaranteed unhackable.

## Technology

- Windows 11, C# / .NET 10, WPF prototype UI.
- Password verifier planned with Argon2id from a maintained library; store salt and parameters with the verifier, never plaintext passwords.
- Local secrets planned to use Windows DPAPI in the appropriate user context.
- Optional remote recovery planned through a backend with independently verified email and phone channels. Provider credentials must never be committed to source control.

## Build without installing developer tools on your PC

The GitHub Actions workflow at `.github/workflows/build-windows.yml` builds a self-contained Windows x64 **prototype** on a hosted Windows runner. Your Windows PC does not need Visual Studio or the .NET SDK.

1. Open the repository's **Actions** tab: https://github.com/ronnie-sr/Universal-Browser-Lock/actions
2. Select **Build Windows portable prototype**.
3. Choose **Run workflow** (or push a commit to `main` to trigger the workflow).
4. When the run succeeds, download the `UniversalBrowserLock-win-x64-prototype` artifact from that run.
5. Extract it on Windows 11 and run `UniversalBrowserLock.exe`.

The artifact is self-contained, so the target PC does not need the .NET runtime installed separately. It is not code-signed, so Windows SmartScreen may show a warning. Review the source and build output before running it. Artifact retention is configured for 14 days.

For detailed instructions, see [`BUILD-WITHOUT-LOCAL-SDK.md`](BUILD-WITHOUT-LOCAL-SDK.md).

## Recovery design — not implemented yet

The intended design is to verify email and phone separately, generate single-use recovery codes, expire OTP challenges quickly, rate-limit attempts, prevent replay, notify both channels after a reset, and avoid storing raw OTPs or recovery codes in logs or the database. A lost-channel fallback must require a documented, owner-approved procedure. SMS may incur costs and is weaker than a hardware security key.

## Production readiness checklist

- [ ] Implement and review password verification, salt handling, and secure local storage.
- [ ] Implement verified recovery with expiry, attempt limits, rate limits, replay prevention, and notifications.
- [ ] Separate user-session UI from any privileged service; enforce narrow permissions.
- [ ] Integrate Windows session locking safely; do not present a topmost window as a secure desktop.
- [ ] Add signed builds, secure update integrity, dependency review, and a software bill of materials.
- [ ] Test crash, forced termination, reboot, sign-out, sleep/wake, fast user switching, offline use, and recovery failure in a disposable Windows VM.
- [ ] Document uninstall and owner recovery procedures.
- [ ] Do not enable service installation, automatic lock enforcement, cloud recovery, or paid messaging without explicit approval.

## Current state

The current code is a UI-only prototype. The password field is cleared after the preview interaction; no password is stored, sent, or checked. The build workflow compiles and packages this prototype; a successful build does **not** mean the security features are implemented or independently tested.
