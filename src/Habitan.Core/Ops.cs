using System.Text.Json.Serialization;

namespace Habitan.Core;

/// <summary>One recorded change. State is the replay of every Op, so the same log is what sync merges (ADR 0002).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(HabitUpserted), "habit")]
[JsonDerivedType(typeof(GoalVersionAdded), "goal")]
[JsonDerivedType(typeof(CheckInAdded), "checkin+")]
[JsonDerivedType(typeof(CheckInDeleted), "checkin-")]
public abstract record Op(DateTime At);

public sealed record HabitUpserted(DateTime At, Habit Habit) : Op(At);
public sealed record GoalVersionAdded(DateTime At, GoalVersion Version) : Op(At);
public sealed record CheckInAdded(DateTime At, CheckIn CheckIn) : Op(At);
/// <summary>A tombstone: the Check-in stays deleted whatever order Ops arrive in.</summary>
public sealed record CheckInDeleted(DateTime At, Guid CheckInId) : Op(At);

public interface IOpLog
{
    IEnumerable<Op> Load();
    void Append(Op op);
}

/// <summary>Source-generated, so Op serialisation survives trimming on Android.</summary>
[JsonSerializable(typeof(Op))]
internal sealed partial class OpJson : JsonSerializerContext;
