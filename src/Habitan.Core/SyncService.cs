namespace Habitan.Core;

public enum SyncState { SignedOut, Idle, Syncing, Offline, Failed }

/// <summary>
/// When to sync (ticket 16): on demand (app open, pull-to-refresh, back online) and a few seconds after the last
/// change. Syncs never overlap; one asked for during another runs after it, so changes made meanwhile are sent too.
/// Offline is normal: every change stays in the local log and the next sync that gets through sends it.
/// </summary>
/// <remarks>
/// Not thread-safe, like <see cref="Tracker"/>: call it from the UI thread. Its awaits resume there, so
/// <see cref="Tracker.Reload"/> and the events run on the UI thread too.
/// </remarks>
public sealed class SyncService
{
    public static readonly TimeSpan Debounce = TimeSpan.FromSeconds(5);

    readonly Tracker tracker;
    readonly IOpLog log;
    readonly string device;
    readonly IClock clock;
    readonly Func<IRemoteStore?> remote;
    readonly Func<CancellationToken, Task> wait;
    readonly SemaphoreSlim gate = new(1, 1);
    readonly SyncMemory seen = new();
    CancellationTokenSource? debounce;

    /// <param name="remote">The signed-in remote store, or null while signed out.</param>
    /// <param name="wait">The debounce wait; tests replace it, the app uses <see cref="Debounce"/>.</param>
    public SyncService(Tracker tracker, IOpLog log, string device, IClock clock, Func<IRemoteStore?> remote, Func<CancellationToken, Task>? wait = null)
    {
        (this.tracker, this.log, this.device, this.clock, this.remote) = (tracker, log, device, clock, remote);
        this.wait = wait ?? (ct => Task.Delay(Debounce, ct));
        tracker.Changed += Nudge;
    }

    public SyncState State { get; private set; } = SyncState.SignedOut;
    public DateTime? LastSynced { get; private set; }
    /// <summary>Why the last sync didn't get through, for the settings screen.</summary>
    public string? Error { get; private set; }
    /// <summary>Another device sent changes only a newer app version can read: they are skipped here until this one is updated.</summary>
    public bool UpdateNeeded => seen.Newer.Count > 0;
    /// <summary>The debounced sync in flight, if any (tests await it).</summary>
    public Task Pending { get; private set; } = Task.CompletedTask;

    public event Action? StatusChanged;
    /// <summary>Another device's changes arrived and the Tracker was reloaded: screens should re-read it.</summary>
    public event Action? Merged;

    /// <summary>Sync a few seconds from now, restarting the wait if it is already running.</summary>
    public void Nudge() => Pending = NudgeAsync();

    async Task NudgeAsync()
    {
        var old = debounce;
        var cts = debounce = new CancellationTokenSource();
        old?.Cancel();
        old?.Dispose();
        try { await wait(cts.Token); }
        catch (OperationCanceledException) { return; }
        await SyncNowAsync();
    }

    public async Task SyncNowAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (remote() is not { } store) { Set(SyncState.SignedOut, null); return; }
            Set(SyncState.Syncing, null);
            var added = await SyncEngine.SyncAsync(log, store, device, seen);
            LastSynced = clock.Now;
            if (added > 0)
            {
                tracker.Reload();
                Merged?.Invoke();
            }
            Set(SyncState.Idle, null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { Set(SyncState.Offline, e.Message); }
        // A background sync must never take the app down; the message shows in settings and the next sync retries.
        catch (Exception e) { Set(SyncState.Failed, e.Message); }
        finally { gate.Release(); }
    }

    void Set(SyncState state, string? error)
    {
        (State, Error) = (state, error);
        StatusChanged?.Invoke();
    }
}
