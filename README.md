# Universal Browser Lock

**Current status: functional local-authentication MVP under development. Not production-ready.** The app now has password setup and verification, DPAPI-protected local settings, one-time recovery codes, an application-window idle lock, manual lock, password change, and optional per-user startup.

## Download a Windows build
Open [GitHub Actions](https://github.com/SRSS-26/Universal-Browser-Lock/actions), select **Build Windows portable MVP**, and download the artifact from the latest successful run. If no successful run is available, open the workflow and select **Run workflow**.

The build is self-contained for Windows x64; no .NET SDK or Visual Studio is required on your PC. The artifact is not code-signed.

## First launch
1. Extract the ZIP and run `UniversalBrowserLock.exe`.
2. Create a unique password of at least 12 characters.
3. Save the ten recovery codes offline. They are displayed only when created or rotated.
4. Choose an idle lock delay and optionally enable startup with Windows.
5. Unlock using your password or redeem one unused recovery code.

## Security design
- Password verifier: PBKDF2-HMAC-SHA-256, 600,000 iterations, random salt, fixed-time comparison.
- Settings: encrypted with Windows DPAPI for the current Windows user.
- Recovery codes: one-time, salted password verifiers; raw codes are not stored in the settings file.
- Failed sign-ins: temporary delays after repeated failures.
- Settings are stored under the current user's local application data directory.

## Important limitations
This is **not a system-wide or unbypassable browser lock**. It authenticates access to this app and locks the app window after inactivity. It does not stop a user from launching Chrome, Edge, Firefox, Brave, or Opera directly, nor does it prevent a same-user process or administrator from terminating the app. It is not a Windows secure desktop and does not protect browser profiles from other processes running as the same user.

For a meaningful security boundary, use a strong Windows sign-in, a separate standard Windows account for everyday activity, BitLocker where available, and Windows-managed restrictions configured and tested by an administrator. Do not disable Task Manager, Windows Security, accessibility, or recovery features.

## Email and SMS recovery
Email/SMS recovery is **not implemented or configured** in this version. It needs a backend, verified channels, anti-abuse controls, secure provider secrets, and potentially paid messaging. No provider credentials are included in this repository and no messages are sent. Deployment or paid services require owner approval.

See [SECURITY-AND-RECOVERY.md](SECURITY-AND-RECOVERY.md) and [BUILD-WITHOUT-LOCAL-SDK.md](BUILD-WITHOUT-LOCAL-SDK.md).
## License
MIT — see [LICENSE](LICENSE).
