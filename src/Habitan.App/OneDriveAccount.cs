using Habitan.Core;
using Microsoft.Identity.Client;

namespace Habitan.App;

/// <summary>
/// The user's Microsoft sign-in for OneDrive sync (ticket 16), proven in spike 01 (docs/spike-01-onedrive.md):
/// MSAL with the <c>Files.ReadWrite.AppFolder</c> scope, the system browser, and a token cache kept across restarts.
/// </summary>
public sealed class OneDriveAccount
{
    // From the Entra app registration (docs/spike-01-onedrive.md, step 1). Must stay a const: the Android redirect scheme uses it.
    public const string ClientId = "00000000-0000-0000-0000-000000000000";
    public static bool Configured => ClientId != "00000000-0000-0000-0000-000000000000";
    static readonly string[] Scopes = ["Files.ReadWrite.AppFolder"];

    readonly IPublicClientApplication msal;
    readonly GraphRemoteStore store;
    readonly Task cacheReady = Task.CompletedTask;

    public OneDriveAccount()
    {
        var b = PublicClientApplicationBuilder.Create(ClientId)
            .WithAuthority(AadAuthorityAudience.PersonalMicrosoftAccount); // OneDrive personal; widen if work accounts are ever needed
#if ANDROID
        b = b.WithRedirectUri($"msal{ClientId}://auth").WithParentActivityOrWindow(() => Platform.CurrentActivity);
#elif WINDOWS
        b = b.WithRedirectUri("http://localhost"); // system browser with a loopback redirect
#endif
        msal = b.Build();
#if WINDOWS
        cacheReady = AttachWindowsCache(); // Android keeps MSAL's cache itself; Windows needs it persisted (encrypted with DPAPI)
#endif
        store = new GraphRemoteStore(new HttpClient(), TokenAsync);
    }

#if WINDOWS
    async Task AttachWindowsCache()
    {
        var props = new Microsoft.Identity.Client.Extensions.Msal.StorageCreationPropertiesBuilder("msal.cache", FileSystem.AppDataDirectory).Build();
        (await Microsoft.Identity.Client.Extensions.Msal.MsalCacheHelper.CreateAsync(props)).RegisterCache(msal.UserTokenCache);
    }
#endif

    /// <summary>The signed-in account, or null.</summary>
    public string? UserName { get; private set; }

    /// <summary>Where sync reads and writes; null while signed out, which pauses sync.</summary>
    public IRemoteStore? Store => UserName == null ? null : store;

    /// <summary>Signs in from the cache without any prompt, on every sync trigger while signed out.</summary>
    public async Task TrySilentAsync()
    {
        if (!Configured || UserName != null) return;
        await cacheReady;
        if ((await msal.GetAccountsAsync()).FirstOrDefault() is not { } account) return;
        try { UserName = (await msal.AcquireTokenSilent(Scopes, account).ExecuteAsync()).Account.Username; }
        catch (MsalUiRequiredException) { }
        catch (Exception e) when (e is MsalException or HttpRequestException) { } // offline or MSAL trouble: stay signed out until the next trigger
    }

    public async Task SignInAsync()
    {
        await cacheReady;
        var r = await msal.AcquireTokenInteractive(Scopes)
#if WINDOWS
            .WithUseEmbeddedWebView(false)
#endif
            .ExecuteAsync();
        UserName = r.Account.Username;
    }

    public async Task SignOutAsync()
    {
        await cacheReady;
        foreach (var a in await msal.GetAccountsAsync()) await msal.RemoveAsync(a);
        UserName = null;
    }

    async Task<string> TokenAsync()
    {
        var account = (await msal.GetAccountsAsync()).FirstOrDefault() ?? throw new InvalidOperationException("Not signed in.");
        try { return (await msal.AcquireTokenSilent(Scopes, account).ExecuteAsync()).AccessToken; }
        catch (MsalUiRequiredException)
        {
            UserName = null; // consent revoked or password changed: settings offers sign-in again
            throw;
        }
        catch (MsalServiceException e) when (e.InnerException is HttpRequestException h) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(h); throw; } // offline, not a failure
    }
}
