using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Habitan.Core.Tests;

/// <summary>Stands in for Microsoft Graph's app folder: files by name, the children listing, and the bearer token check.</summary>
sealed class FakeGraph : HttpMessageHandler
{
    const string Root = "https://graph.microsoft.com/v1.0/me/drive/special/approot";
    public readonly Dictionary<string, string> Files = [];
    readonly Dictionary<string, int> versions = [];
    public int Requests;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        Requests++;
        if (req.Headers.Authorization?.ToString() != "Bearer token-1") return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        var url = req.RequestUri!.GetLeftPart(UriPartial.Path);
        if (req.Method == HttpMethod.Get && url == Root + "/children")
        {
            var items = string.Join(",", Files.Keys.Select(n => $$"""{"name":"{{n}}","eTag":"v{{versions.GetValueOrDefault(n)}}"}"""));
            return Json($$"""{"value":[{{items}}]}""");
        }
        var m = Regex.Match(url, "^" + Regex.Escape(Root) + ":/(.+):/content$");
        if (!m.Success) return new HttpResponseMessage(HttpStatusCode.BadRequest);
        var name = Uri.UnescapeDataString(m.Groups[1].Value);
        if (req.Method == HttpMethod.Put)
        {
            Files[name] = await req.Content!.ReadAsStringAsync(ct);
            var created = Json($$"""{"name":"{{name}}","eTag":"v{{versions[name] = versions.GetValueOrDefault(name) + 1}}"}""");
            created.StatusCode = HttpStatusCode.Created;
            return created;
        }
        return Files.TryGetValue(name, out var body) ? Json(body) : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    static HttpResponseMessage Json(string s) => new(HttpStatusCode.OK) { Content = new StringContent(s, Encoding.UTF8, "application/json") };
}

public class GraphRemoteStoreTests
{
    readonly FakeGraph graph = new();
    GraphRemoteStore Store() => new(new HttpClient(graph), () => Task.FromResult("token-1"));

    [Fact]
    public async Task A_written_device_file_is_listed_and_read_back()
    {
        var ops = new List<Op> { new AccentSet(new DateTime(2026, 12, 12), Accent.Jade) { Device = "phone" } };

        await Store().WriteAsync("phone", ops);

        Assert.Equal(["phone"], (await Store().DevicesAsync()).Keys);
        var read = Assert.Single(await Store().ReadAsync("phone"));
        Assert.Equal((ops[0].Id, "phone", Accent.Jade), (read.Id, read.Device, ((AccentSet)read).Accent));
    }

    [Fact]
    public async Task An_Op_type_from_a_newer_app_version_is_read_as_unknown_and_the_rest_of_the_file_is_kept()
    {
        await Store().WriteAsync("phone", [new AccentSet(new DateTime(2026, 12, 12), Accent.Jade)]);
        graph.Files["ops-phone.json"] = graph.Files["ops-phone.json"].Replace("[", """[{"op":"from-the-future","At":"2026-12-12T00:00:00","Id":"6f1f0f7e-0000-0000-0000-000000000001"},""");

        var read = await Store().ReadAsync("phone");

        Assert.IsType<UnknownOp>(read[0]);
        Assert.Equal(Accent.Jade, Assert.IsType<AccentSet>(read[1]).Accent);
    }

    [Fact]
    public async Task Other_files_in_the_app_folder_are_not_devices()
    {
        graph.Files["spike-Android-Pixel.txt"] = "hello";
        graph.Files["ops-pc.json"] = "[]";

        Assert.Equal(["pc"], (await Store().DevicesAsync()).Keys);
    }

    [Fact]
    public async Task A_device_without_a_file_has_no_ops_and_graph_errors_are_raised()
    {
        Assert.Empty(await Store().ReadAsync("nobody"));

        var badToken = new GraphRemoteStore(new HttpClient(graph), () => Task.FromResult("expired"));
        await Assert.ThrowsAsync<HttpRequestException>(badToken.DevicesAsync);
    }

    [Fact]
    public async Task Two_devices_sync_through_graph_and_end_up_identical()
    {
        var clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0));
        var (logA, logB) = (new MemoryOpLog(), new MemoryOpLog());
        var (a, b) = (new Tracker(clock, logA, "a"), new Tracker(clock, logB, "b"));
        var water = a.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        a.WriteJournal("Hello from A");

        await SyncEngine.SyncAsync(logA, Store(), "a");
        await SyncEngine.SyncAsync(logB, Store(), "b");
        b.Reload();
        b.LogCheckIn(water);
        await SyncEngine.SyncAsync(logB, Store(), "b");
        await SyncEngine.SyncAsync(logA, Store(), "a");
        a.Reload();

        Assert.Equal(0.5m, a.MainList().Single().Progress);
        Assert.Equal("Hello from A", b.Journal().Single().Text);
    }

    [Fact]
    public async Task With_nothing_new_a_sync_only_asks_graph_for_the_listing()
    {
        var clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0));
        var (logA, logB) = (new MemoryOpLog(), new MemoryOpLog());
        var (seenA, seenB) = (new SyncMemory(), new SyncMemory());
        var (a, b) = (new Tracker(clock, logA, "a"), new Tracker(clock, logB, "b"));
        a.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        await SyncEngine.SyncAsync(logA, Store(), "a", seenA);
        await SyncEngine.SyncAsync(logB, Store(), "b", seenB);
        await SyncEngine.SyncAsync(logA, Store(), "a", seenA);
        graph.Requests = 0;

        await SyncEngine.SyncAsync(logA, Store(), "a", seenA);
        Assert.Equal(1, graph.Requests);

        b.Reload();
        b.WriteJournal("Hello from B");
        await SyncEngine.SyncAsync(logB, Store(), "b", seenB); // listing + upload
        await SyncEngine.SyncAsync(logA, Store(), "a", seenA); // listing + download of b's file
        a.Reload();

        Assert.Equal(5, graph.Requests);
        Assert.Equal("Hello from B", a.Journal().Single().Text);
    }
}
