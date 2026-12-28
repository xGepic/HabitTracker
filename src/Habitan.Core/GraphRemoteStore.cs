using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Habitan.Core;

/// <summary>
/// The remote store on the user's own OneDrive (ADR 0002): one file per device, <c>ops-&lt;device&gt;.json</c>, in the
/// app's folder (Apps/Habitan), reached through Microsoft Graph with the <c>Files.ReadWrite.AppFolder</c> scope.
/// </summary>
public sealed class GraphRemoteStore(HttpClient http, Func<Task<string>> accessToken) : IRemoteStore
{
    const string Root = "https://graph.microsoft.com/v1.0/me/drive/special/approot";
    const string Prefix = "ops-", Suffix = ".json";

    public async Task<IReadOnlyDictionary<string, string>> DevicesAsync()
    {
        var devices = new Dictionary<string, string>();
        // Graph pages the listing; follow nextLink until it runs out.
        for (string? url = Root + "/children?$select=name,eTag"; url != null;)
        {
            using var res = await SendAsync(HttpMethod.Get, url);
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            foreach (var item in doc.RootElement.GetProperty("value").EnumerateArray())
                if (item.GetProperty("name").GetString() is { } n && n.StartsWith(Prefix) && n.EndsWith(Suffix))
                    devices[n[Prefix.Length..^Suffix.Length]] = Version(item);
            url = doc.RootElement.TryGetProperty("@odata.nextLink", out var next) ? next.GetString() : null;
        }
        return devices;
    }

    public async Task<IReadOnlyList<Op>> ReadAsync(string device)
    {
        using var res = await SendAsync(HttpMethod.Get, FileUrl(device), notFoundIsEmpty: true);
        if (res.StatusCode == HttpStatusCode.NotFound) return [];
        using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
        var ops = new List<Op>();
        if (doc.RootElement.ValueKind == JsonValueKind.Null) return ops;
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            // Read one by one, so an Op type from a newer app version costs only itself, not the whole file.
            try { ops.Add(item.Deserialize(OpJson.Default.Op)!); }
            catch (Exception e) when (e is JsonException or NotSupportedException) { ops.Add(new UnknownOp()); }
        }
        return ops;
    }

    // shortcut: a simple PUT, which Graph accepts up to 250 MB; years of one person's Ops stay far below that.
    public async Task<string> WriteAsync(string device, IReadOnlyList<Op> ops)
    {
        var json = JsonSerializer.Serialize(ops.ToList(), OpJson.Default.ListOp);
        using var res = await SendAsync(HttpMethod.Put, FileUrl(device), content: new StringContent(json, Encoding.UTF8, "application/json"));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return Version(doc.RootElement);
    }

    // The item's eTag. Should Graph ever leave it out, a value that never repeats makes sync transfer the file every time, as before.
    static string Version(JsonElement item) =>
        item.TryGetProperty("eTag", out var tag) && tag.GetString() is { } t ? t : Guid.NewGuid().ToString();

    static string FileUrl(string device) => $"{Root}:/{Uri.EscapeDataString(Prefix + device + Suffix)}:/content";

    async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content = null, bool notFoundIsEmpty = false)
    {
        using var req = new HttpRequestMessage(method, url) { Content = content };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await accessToken());
        var res = await http.SendAsync(req);
        if (notFoundIsEmpty && res.StatusCode == HttpStatusCode.NotFound) return res;
        try { res.EnsureSuccessStatusCode(); }
        catch { res.Dispose(); throw; }
        return res;
    }
}
