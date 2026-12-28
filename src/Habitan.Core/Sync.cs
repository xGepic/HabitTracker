namespace Habitan.Core;

/// <summary>A shared folder of per-device operation files (OneDrive's app folder in the app).</summary>
public interface IRemoteStore
{
    /// <summary>Each device with a file, and that file's version: a value that changes whenever the file does.</summary>
    Task<IReadOnlyDictionary<string, string>> DevicesAsync();
    /// <summary>The device's Ops, with an <see cref="UnknownOp"/> in place of each one this app version can't read.</summary>
    Task<IReadOnlyList<Op>> ReadAsync(string device);
    /// <summary>Replaces this device's file and returns its new version. Only ever called with the caller's own device id.</summary>
    Task<string> WriteAsync(string device, IReadOnlyList<Op> ops);
}

/// <summary>What a device remembers between syncs, so a file that didn't change is not transferred again.</summary>
// shortcut: kept in memory only, so the first sync after each app start transfers every file once; persist it if that gets slow.
public sealed class SyncMemory
{
    internal (string Version, int Count, Guid Last)? Uploaded;
    internal readonly Dictionary<string, string> Merged = [];
    /// <summary>The devices whose file holds Ops this app version can't read: they run a newer one.</summary>
    internal readonly HashSet<string> Newer = [];
}

/// <summary>
/// Merges devices through a remote store (ADR 0002): each device writes only its own Ops and appends everyone else's
/// to its local log. Merging is then the Tracker's replay: Check-ins by union minus tombstones, Goal versions by union,
/// everything else by latest write with tombstones for deletes. No conflict ever needs the user.
/// </summary>
public static class SyncEngine
{
    /// <summary>Returns how many Ops from other devices were new. Call <see cref="Tracker.Reload"/> afterwards when it is not 0.</summary>
    /// <param name="seen">Pass the same one each time to skip files that didn't change; without it every file is transferred.</param>
    public static async Task<int> SyncAsync(IOpLog local, IRemoteStore remote, string device, SyncMemory? seen = null)
    {
        seen ??= new();
        var ops = local.Load().ToList();
        var files = await remote.DevicesAsync();

        var own = ops.Where(o => o.Device is null || o.Device == device).ToList();
        // The log only appends at the end and removes, so the same count and the same last Op mean the same Ops.
        var (count, last) = (own.Count, own.LastOrDefault()?.Id ?? Guid.Empty);
        // The remote version is checked too: the file may be gone, or the user signed in to another account.
        if (seen.Uploaded is not { } up || (up.Count, up.Last) != (count, last) || files.GetValueOrDefault(device) != up.Version)
        {
            // shortcut: rewrites this device's whole file when it has new Ops; fine for years of Check-ins, append or chunk if uploads get slow.
            seen.Uploaded = (await remote.WriteAsync(device, own.Select(o => o with { Device = device }).ToList()), count, last);
        }

        var known = ops.Select(o => o.Id).ToHashSet();
        var added = new List<Op>();
        var read = new List<(string Device, string Version)>();
        foreach (var (other, version) in files)
        {
            if (other == device || seen.Merged.GetValueOrDefault(other) == version) continue;
            var theirs = await remote.ReadAsync(other);
            if (theirs.Any(op => op is UnknownOp)) seen.Newer.Add(other); else seen.Newer.Remove(other);
            added.AddRange(theirs.Where(op => op is not UnknownOp && known.Add(op.Id)));
            read.Add((other, version));
        }
        local.AppendAll(added);
        // Remembered only once the Ops are stored, so a failed sync reads the files again.
        foreach (var (other, version) in read) seen.Merged[other] = version;
        return added.Count;
    }
}
