# Build the Windows application without installing a local SDK

The GitHub Actions workflow compiles the app on a temporary hosted Windows runner. Your Windows PC does not need Visual Studio or the .NET SDK.

1. Open the repository's [Actions page](https://github.com/ronnie-sr/Universal-Browser-Lock/actions).
2. Select **Build Windows portable prototype**.
3. Select **Run workflow** if no recent build is running.
4. Wait for the run to finish. Open the successful run and download `UniversalBrowserLock-win-x64-prototype`.
5. Extract the ZIP on Windows 11 and run `UniversalBrowserLock.exe`.

The build is self-contained for Windows x64. SmartScreen may warn because it is not code-signed. Inspect the repository and workflow before running it. Build artifacts are retained for 14 days.

## First run and recovery
- Create a unique password of at least 12 characters.
- Save the ten recovery codes offline; each code works once.
- If you lose your password but still have an unused recovery code, redeem it at the unlock screen. Then change your password and rotate recovery codes if needed.
- If you lose both the password and every unused recovery code, the app cannot recover the old password. Do not delete or modify its settings file casually.

## Scope
The app's local authentication and idle lock protect its own UI only. This build does not block browsers from launching directly and does not provide email/SMS recovery. Do not use it as the sole protection for sensitive data.