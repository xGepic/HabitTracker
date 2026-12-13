namespace Habitan.Core;

/// <summary>A shared folder of per-device operation files (OneDrive's app folder in the app).</summary>
public interface IRemoteStore
{
    Task<IReadOnlyList<string>> DevicesAsync();
    Task<IReadOnlyList<Op>> ReadAsync(string device);
    /// <summary>Replaces this device's file. Only ever called with the caller's own device id.</summary>
    Task WriteAsync(string device, IReadOnlyList<Op> ops);
}

/// <summary>
/// Merges devices through a remote store (ADR 0002): each device writes only its own Ops and appends everyone else's
/// to its local log. Merging is then the Tracker's replay: Check-ins by union minus tombstones, Goal versions by union,
/// everything else by latest write with tombstones for deletes. No conflict ever needs the user.
/// </summary>
public static class SyncEngine
{
    /// <summary>Returns how many Ops from other devices were new. Call <see cref="Tracker.Reload"/> afterwards when it is not 0.</summary>
    public static async Task<int> SyncAsync(IOpLog local, IRemoteStore remote, string device)
    {
        var ops = local.Load().ToList();
        // shortcut: rewrites this device's whole file each sync; fine for years of Check-ins, append or chunk if uploads get slow.
        await remote.WriteAsync(device, ops.Where(o => o.Device is null || o.Device == device).Select(o => o with { Device = device }).ToList());
        var known = ops.Select(o => o.Id).ToHashSet();
        var added = 0;
        foreach (var other in (await remote.DevicesAsync()).Where(d => d != device))
            foreach (var op in await remote.ReadAsync(other))
                if (known.Add(op.Id)) { local.Append(op); added++; }
        return added;
    }
}
