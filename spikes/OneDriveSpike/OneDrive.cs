using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Identity.Client;

namespace OneDriveSpike;

/// <summary>Throwaway: MSAL sign-in plus read/write in the app's own OneDrive folder through Graph.</summary>
public sealed class OneDrive
{
    // Fill in from the Entra app registration (see docs/spike-01-onedrive.md). Must stay a const: the Android redirect scheme uses it.
    public const string ClientId = "00000000-0000-0000-0000-000000000000";
    static readonly string[] Scopes = ["Files.ReadWrite.AppFolder"];
    const string Graph = "https://graph.microsoft.com/v1.0/me/drive/special/approot";

    readonly IPublicClientApplication msal;
    readonly HttpClient http = new();
    Task? cacheReady;

    public OneDrive()
    {
        var b = PublicClientApplicationBuilder.Create(ClientId)
            .WithAuthority(AadAuthorityAudience.PersonalMicrosoftAccount); // OneDrive personal; switch to AzureAdAndPersonalMicrosoftAccount if work accounts are needed
#if ANDROID
        b = b.WithRedirectUri($"msal{ClientId}://auth").WithParentActivityOrWindow(() => Platform.CurrentActivity);
#elif WINDOWS
        b = b.WithRedirectUri("http://localhost"); // system browser + loopback
#endif
        msal = b.Build();
#if WINDOWS
        // Android persists MSAL's cache itself; on Windows it is in-memory unless serialised, so persist it to reuse the sign-in after a restart.
        cacheReady = AttachWindowsCache();
#endif
    }

#if WINDOWS
    async Task AttachWindowsCache()
    {
        var props = new Microsoft.Identity.Client.Extensions.Msal.StorageCreationPropertiesBuilder("msal.cache", FileSystem.AppDataDirectory).Build();
        var helper = await Microsoft.Identity.Client.Extensions.Msal.MsalCacheHelper.CreateAsync(props);
        helper.RegisterCache(msal.UserTokenCache);
    }
#endif

    /// <summary>Silent sign-in from the cache. Null if the user must sign in interactively.</summary>
    public async Task<string?> TrySilentAsync()
    {
        if (cacheReady != null) await cacheReady;
        var account = (await msal.GetAccountsAsync()).FirstOrDefault();
        if (account == null) return null;
        try { return (await msal.AcquireTokenSilent(Scopes, account).ExecuteAsync()).Account.Username; }
        catch (MsalUiRequiredException) { return null; }
    }

    public async Task<string> SignInAsync()
    {
        if (cacheReady != null) await cacheReady;
        var r = await msal.AcquireTokenInteractive(Scopes)
#if WINDOWS
            .WithUseEmbeddedWebView(false)
#endif
            .ExecuteAsync();
        return r.Account.Username;
    }

    async Task<HttpRequestMessage> Request(HttpMethod method, string url)
    {
        var account = (await msal.GetAccountsAsync()).FirstOrDefault() ?? throw new InvalidOperationException("Sign in first.");
        var token = (await msal.AcquireTokenSilent(Scopes, account).ExecuteAsync()).AccessToken;
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    /// <summary>Each device writes only its own file, as the real sync will (ADR 0002).</summary>
    public async Task<string> WriteAsync()
    {
        var name = $"spike-{DeviceInfo.Platform}-{DeviceInfo.Name}.txt".Replace(' ', '_');
        var req = await Request(HttpMethod.Put, $"{Graph}:/{Uri.EscapeDataString(name)}:/content");
        req.Content = new StringContent($"Written by {DeviceInfo.Platform} {DeviceInfo.Name} at {DateTime.Now:O}");
        (await http.SendAsync(req)).EnsureSuccessStatusCode();
        return name;
    }

    public async Task<List<string>> ReadAllAsync()
    {
        var list = await http.SendAsync(await Request(HttpMethod.Get, $"{Graph}/children"));
        list.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        var lines = new List<string>();
        foreach (var item in doc.RootElement.GetProperty("value").EnumerateArray())
        {
            var id = item.GetProperty("id").GetString();
            var body = await http.SendAsync(await Request(HttpMethod.Get, $"https://graph.microsoft.com/v1.0/me/drive/items/{id}/content"));
            body.EnsureSuccessStatusCode();
            lines.Add($"{item.GetProperty("name").GetString()}: {await body.Content.ReadAsStringAsync()}");
        }
        return lines;
    }
}
