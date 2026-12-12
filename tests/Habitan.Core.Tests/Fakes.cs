namespace Habitan.Core.Tests;

public sealed class FakeClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

public sealed class MemoryOpLog : IOpLog
{
    readonly List<Op> ops = [];
    public IEnumerable<Op> Load() => ops.ToList();
    public void Append(Op op) => ops.Add(op);
}
