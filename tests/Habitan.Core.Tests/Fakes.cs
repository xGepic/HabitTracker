namespace Habitan.Core.Tests;

public sealed class FakeClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

/// <summary>A shared folder of per-device operation files, as OneDrive will be. Each write gives the file a new version.</summary>
public sealed class InMemoryRemoteStore : IRemoteStore
{
    readonly Dictionary<string, (List<Op> Ops, int Version)> files = [];
    /// <summary>How many files were transferred, to show what a sync skipped.</summary>
    public int Reads, Writes;

    public Task<IReadOnlyDictionary<string, string>> DevicesAsync() =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(files.ToDictionary(f => f.Key, f => f.Value.Version.ToString()));

    public Task<IReadOnlyList<Op>> ReadAsync(string device)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<Op>>(files.TryGetValue(device, out var f) ? f.Ops.ToList() : []);
    }

    public Task<string> WriteAsync(string device, IReadOnlyList<Op> ops)
    {
        Writes++;
        var version = files.GetValueOrDefault(device).Version + 1;
        files[device] = (ops.ToList(), version);
        return Task.FromResult(version.ToString());
    }
}

public sealed class MemoryOpLog : IOpLog
{
    readonly List<Op> ops = [];
    public IEnumerable<Op> Load() => ops.ToList();
    public void Append(Op op) => ops.Add(op);
    public void AppendAll(IReadOnlyCollection<Op> added) => ops.AddRange(added);
    public void Remove(IReadOnlyCollection<Guid> ids) => ops.RemoveAll(o => ids.Contains(o.Id));
}
