# Build the Windows EXE without installing developer tools on your PC

This starter includes a GitHub Actions workflow that compiles the WPF project on a temporary GitHub-hosted Windows runner. Your Windows PC does not need Visual Studio or the .NET SDK. A GitHub account and repository are required; GitHub Actions availability/quotas depend on your account and repository settings.

## Important limitation

This produces a **self-contained prototype EXE**, not a finished security product. It does not yet enforce a system-wide browser lock, implement master-password authentication, or implement email/SMS recovery. Do not rely on it to protect private information.

## Steps

1. Sign in to GitHub and create a **private** repository named `UniversalBrowserLock`.
2. Upload the contents of this folder to the repository's default branch (`main`), keeping the `.github/workflows/build-windows.yml` path intact.
3. Open the repository's **Actions** tab and select **Build Windows portable prototype**.
4. Click **Run workflow**. Review the workflow source before running it.
5. When the workflow succeeds, open that run and download the `UniversalBrowserLock-win-x64-prototype` artifact.
6. Extract the artifact on Windows 11 and run `UniversalBrowserLock.exe`.

The artifact is a self-contained Windows x64 build, so the target PC does not need the .NET runtime installed separately. SmartScreen may still show a warning because the build is not code-signed. Do not bypass warnings unless you have inspected the source and trust the build process.

## Before production use

Implement and independently test credential verification, secure recovery, rate limiting, Windows session integration, service hardening, update integrity, and uninstall/recovery procedures. Obtain explicit approval before configuring email/SMS providers, adding secrets, paying for services, installing a service, or enabling automatic lock enforcement.
