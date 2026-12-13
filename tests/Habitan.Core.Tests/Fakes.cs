namespace Habitan.Core.Tests;

public sealed class FakeClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

/// <summary>A shared folder of per-device operation files, as OneDrive will be.</summary>
public sealed class InMemoryRemoteStore : IRemoteStore
{
    readonly Dictionary<string, List<Op>> files = [];
    public Task<IReadOnlyList<string>> DevicesAsync() => Task.FromResult<IReadOnlyList<string>>(files.Keys.ToList());
    public Task<IReadOnlyList<Op>> ReadAsync(string device) => Task.FromResult<IReadOnlyList<Op>>(files.GetValueOrDefault(device, []).ToList());
    public Task WriteAsync(string device, IReadOnlyList<Op> ops) { files[device] = ops.ToList(); return Task.CompletedTask; }
}

public sealed class MemoryOpLog : IOpLog
{
    readonly List<Op> ops = [];
    public IEnumerable<Op> Load() => ops.ToList();
    public void Append(Op op) => ops.Add(op);
    public void Remove(IReadOnlyCollection<Guid> ids) => ops.RemoveAll(o => ids.Contains(o.Id));
}
