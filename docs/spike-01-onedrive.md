# Spike 01: OneDrive sign-in and app-folder read/write

Throwaway app: [spikes/OneDriveSpike](../spikes/OneDriveSpike). It signs in with MSAL, then writes and reads files in the app's own OneDrive folder (`Files.ReadWrite.AppFolder`) through Microsoft Graph over plain `HttpClient`. All the code is in [OneDrive.cs](../spikes/OneDriveSpike/OneDrive.cs).

## Status

The code builds for Android and Windows. On Windows the app starts and the WebView check runs. **Sign-in, write and read have not been run yet**, because they need a real app registration and a real phone. Everything still unchecked below needs you.

## 1. Register the app (once)

1. Go to the [Entra admin centre](https://entra.microsoft.com) and open App registrations, then New registration.
2. Name: `Habitan`. Supported account types: **Personal Microsoft accounts only** (OneDrive personal). If that is ever widened, change `AadAuthorityAudience` in `OneDrive.cs` to match.
3. Under Authentication, add the platform **Mobile and desktop applications** with these redirect URIs:
   - `http://localhost` (Windows: system browser with a loopback redirect)
   - `msal<client-id>://auth` (Android)
4. Under API permissions, add Microsoft Graph, delegated, `Files.ReadWrite.AppFolder`. No admin consent is needed for personal accounts.
5. Copy the Application (client) ID into `OneDrive.ClientId` in `spikes/OneDriveSpike/OneDrive.cs`. It must stay a `const`, because the Android redirect activity's URL scheme is built from it.
6. Copy the same ID into `OneDriveAccount.ClientId` in `src/Habitan.App/OneDriveAccount.cs`. That turns on sync in the real app (ticket 16): until then Settings says sync is off.

## 2. Run the checks

Windows: `dotnet build spikes/OneDriveSpike -f net11.0-windows10.0.19041.0 -t:Run`
Android (with the phone connected over USB debugging): `dotnet build spikes/OneDriveSpike -f net11.0-android -t:Run`

On each device:
1. **Sign in**. The browser opens, you sign in and consent, and the app shows your account.
2. **Write my file** writes `spike-<platform>-<device>.txt` to `OneDrive/Apps/Habitan/`.
3. **Read all files** lists every device's file, so after writing on both devices each one should show both files.
4. Close and reopen the app. The first log line should say "reused token for …" without a sign-in prompt.
5. The **WebView** line must show Chrome 111 or later, with `color-mix: true, @property: true`.

## Findings

| Check | Windows | Android |
|---|---|---|
| WebView engine and version | Edge WebView2, Chrome 158: `color-mix` and `@property` supported (checked 2026-12-12) | _not run yet_ |
| Interactive sign-in | _not run yet_ | _not run yet_ |
| Token reused after restart | _not run yet_ | _not run yet_ |
| Write own file / read the other device's | _not run yet_ | _not run yet_ |

Already settled while building it (for ticket 16):
- **Windows token cache.** MSAL keeps tokens in memory only, so without persistence every launch would prompt again. The spike persists the cache with `Microsoft.Identity.Client.Extensions.Msal` (`MsalCacheHelper`) in `FileSystem.AppDataDirectory`. Android persists MSAL's cache by itself.
- **Android sign-in plumbing.** Three pieces are needed:
  - a `BrowserTabActivity` subclass with an intent filter for `msal<client-id>://auth`, exported
  - `MainActivity.OnActivityResult` forwarding to `AuthenticationContinuationHelper`
  - a `<queries>` entry for Custom Tabs and https browsers (needed on Android 11 and later)
- **Graph paths.** Use `me/drive/special/approot:/<name>:/content` (PUT to write, GET to read) and `me/drive/special/approot/children` to list. The app folder shows up in OneDrive as `Apps/<app name>`.
- **Trimming.** Reflection-based `System.Text.Json` is disabled in trimmed builds, so the real app's op log already uses a source-generated `JsonSerializerContext`. The sync files in ticket 16 should do the same.

Fill in the table and anything surprising (consent screens, redirect errors, Android browser quirks), then tick ticket 01.
