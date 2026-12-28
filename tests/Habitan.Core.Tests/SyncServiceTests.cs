namespace Habitan.Core.Tests;

public class SyncServiceTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly InMemoryRemoteStore cloud = new();
    readonly List<TaskCompletionSource> waits = [];

    /// <summary>The debounce wait, completed by the test instead of by time passing.</summary>
    Task Wait(CancellationToken ct)
    {
        var tcs = new TaskCompletionSource();
        ct.Register(() => tcs.TrySetCanceled());
        waits.Add(tcs);
        return tcs.Task;
    }

    (Tracker T, SyncService S) Device(string id, Func<IRemoteStore?>? remote = null)
    {
        var log = new MemoryOpLog();
        var t = new Tracker(clock, log, id);
        return (t, new SyncService(t, log, id, clock, remote ?? (() => cloud), Wait));
    }

    /// <summary>Wraps the cloud to fail, block, or count on demand.</summary>
    sealed class Flaky(IRemoteStore inner) : IRemoteStore
    {
        public bool Offline;
        public TaskCompletionSource? Gate;
        public int Inside, MaxInside, Writes;

        public async Task<string> WriteAsync(string device, IReadOnlyList<Op> ops)
        {
            if (Offline) throw new HttpRequestException("No connection");
            MaxInside = Math.Max(MaxInside, ++Inside);
            if (Gate != null) await Gate.Task;
            Writes++;
            var version = await inner.WriteAsync(device, ops);
            Inside--;
            return version;
        }
        public Task<IReadOnlyDictionary<string, string>> DevicesAsync() => inner.DevicesAsync();
        public Task<IReadOnlyList<Op>> ReadAsync(string device) => inner.ReadAsync(device);
    }

    [Fact]
    public async Task Changes_from_a_newer_app_version_are_skipped_and_ask_for_an_update_until_the_file_is_readable_again()
    {
        var (phone, phoneSync) = Device("phone");
        var (pc, pcSync) = Device("pc");
        phone.CreateHabit(new NewHabit("Read", 20, "pages"));
        await phoneSync.SyncNowAsync();
        var file = await cloud.ReadAsync("phone");
        await cloud.WriteAsync("phone", [.. file, new UnknownOp()]);

        await pcSync.SyncNowAsync();

        Assert.Equal((SyncState.Idle, true), (pcSync.State, pcSync.UpdateNeeded));
        Assert.Equal("Read", pc.MainList().Single().Name);
        Assert.DoesNotContain(await cloud.ReadAsync("pc"), op => op is UnknownOp);

        await pcSync.SyncNowAsync(); // the unchanged file is not read again, and the hint stays
        Assert.True(pcSync.UpdateNeeded);

        await cloud.WriteAsync("phone", file);
        await pcSync.SyncNowAsync();
        Assert.False(pcSync.UpdateNeeded);
    }

    [Fact]
    public async Task Syncing_sends_this_devices_changes_and_shows_the_other_devices_changes()
    {
        var (phone, phoneSync) = Device("phone");
        var (pc, pcSync) = Device("pc");
        phone.CreateHabit(new NewHabit("Read", 20, "pages"));
        var merged = 0;
        pcSync.Merged += () => merged++;

        await phoneSync.SyncNowAsync();
        await pcSync.SyncNowAsync();

        Assert.Equal("Read", pc.MainList().Single().Name);
        Assert.Equal(1, merged);
        Assert.Equal((SyncState.Idle, clock.Now), (pcSync.State, pcSync.LastSynced));
    }

    [Fact]
    public async Task A_sync_with_nothing_new_transfers_no_file()
    {
        var (phone, phoneSync) = Device("phone");
        var (_, pcSync) = Device("pc");
        phone.CreateHabit(new NewHabit("Read", 20, "pages"));
        await phoneSync.SyncNowAsync();
        await pcSync.SyncNowAsync();
        await phoneSync.SyncNowAsync();
        var before = (cloud.Reads, cloud.Writes);

        await phoneSync.SyncNowAsync();
        await pcSync.SyncNowAsync();

        Assert.Equal(before, (cloud.Reads, cloud.Writes));
        Assert.Equal(SyncState.Idle, pcSync.State);
    }

    [Fact]
    public async Task Signed_out_nothing_syncs()
    {
        var (t, s) = Device("phone", () => null);
        t.CreateHabit(new NewHabit("Read", 20, "pages"));

        await s.SyncNowAsync();

        Assert.Equal(SyncState.SignedOut, s.State);
        Assert.Empty(await cloud.DevicesAsync());
    }

    [Fact]
    public async Task Changes_sync_once_a_few_seconds_after_the_last_one()
    {
        var (t, s) = Device("phone");
        var water = t.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        t.LogCheckIn(water);

        Assert.Empty(await cloud.DevicesAsync()); // nothing yet: still waiting
        Assert.Equal(3, waits.Count);             // each Op restarted the wait: Habit, Goal version, Check-in
        Assert.True(waits[..^1].All(w => w.Task.IsCanceled));

        waits[^1].SetResult();
        await s.Pending;

        Assert.Equal(3, (await cloud.ReadAsync("phone")).Count);
    }

    [Fact]
    public async Task Changes_made_offline_are_sent_by_the_next_sync()
    {
        var flaky = new Flaky(cloud) { Offline = true };
        var (t, s) = Device("phone", () => flaky);
        t.CreateHabit(new NewHabit("Read", 20, "pages"));

        await s.SyncNowAsync();
        Assert.Equal(SyncState.Offline, s.State);
        Assert.Null(s.LastSynced);

        flaky.Offline = false;
        await s.SyncNowAsync();

        Assert.Equal(SyncState.Idle, s.State);
        Assert.Equal(2, (await cloud.ReadAsync("phone")).Count);
    }

    [Fact]
    public async Task A_sync_asked_for_during_another_runs_after_it_never_alongside()
    {
        var flaky = new Flaky(cloud) { Gate = new TaskCompletionSource() };
        var (t, s) = Device("phone", () => flaky);

        var first = s.SyncNowAsync();
        Assert.Equal(SyncState.Syncing, s.State);
        t.CreateHabit(new NewHabit("Read", 20, "pages")); // made while the first sync is uploading
        var second = s.SyncNowAsync();
        flaky.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal((1, 2), (flaky.MaxInside, flaky.Writes));
        Assert.Equal(2, (await cloud.ReadAsync("phone")).Count);
    }
}
