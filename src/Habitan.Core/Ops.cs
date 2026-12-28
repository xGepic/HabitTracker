using System.Text.Json.Serialization;

namespace Habitan.Core;

/// <summary>One recorded change. State is the replay of every Op, so the same log is what sync merges (ADR 0002).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(HabitUpserted), "habit")]
[JsonDerivedType(typeof(HabitDeleted), "habit-")]
[JsonDerivedType(typeof(HabitArchived), "habit-archive")]
[JsonDerivedType(typeof(HabitRestored), "habit-restore")]
[JsonDerivedType(typeof(HabitRescaled), "habit-rescale")]
[JsonDerivedType(typeof(GoalVersionAdded), "goal")]
[JsonDerivedType(typeof(CheckInAdded), "checkin+")]
[JsonDerivedType(typeof(CheckInDeleted), "checkin-")]
[JsonDerivedType(typeof(GroupUpserted), "group")]
[JsonDerivedType(typeof(GroupDeleted), "group-")]
[JsonDerivedType(typeof(EntryUpserted), "entry")]
[JsonDerivedType(typeof(EntryDeleted), "entry-")]
[JsonDerivedType(typeof(AccentSet), "accent")]
[JsonDerivedType(typeof(LanguageSet), "language")]
[JsonDerivedType(typeof(ThemeSet), "theme")]
[JsonDerivedType(typeof(JournalUpserted), "journal")]
[JsonDerivedType(typeof(JournalDeleted), "journal-")]
[JsonDerivedType(typeof(MoodSet), "mood")]
[JsonDerivedType(typeof(PauseAdded), "pause")]
[JsonDerivedType(typeof(PauseDeleted), "pause-")]
[JsonDerivedType(typeof(BadDaySet), "badday")]
public abstract record Op(DateTime At)
{
    /// <summary>Unique, so a merged Op is never applied twice.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();
    /// <summary>The device that made the change.</summary>
    public string? Device { get; init; }

    /// <summary>
    /// The ids whose deletion kills this Op's data: once one of them is a tombstone, replay skips the Op and the log purges
    /// it (ADR 0002). Abstract, so every new Op has to decide.
    /// </summary>
    public abstract Guid[] DiesWith();

    /// <summary>The id this Op deletes for good, kept as a tombstone; null for every Op that isn't a delete.</summary>
    public virtual Guid? Tombstone() => null;
}

/// <summary>
/// Stands in for an Op from a newer app version that this one can't read. Never stored or sent: sync drops it and
/// the app asks for an update; once updated, the next app start reads the real Op.
/// </summary>
public sealed record UnknownOp() : Op(default(DateTime)) { public override Guid[] DiesWith() => []; }

public sealed record HabitUpserted(DateTime At, Habit Habit) : Op(At) { public override Guid[] DiesWith() => [Habit.Id]; }
/// <summary>Permanent removal: a tombstone, so the Habit and everything of it stay gone whatever arrives later.</summary>
public sealed record HabitDeleted(DateTime At, Guid HabitId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => HabitId; }
/// <summary>Archives a Habit, changing nothing else about it, so an edit made earlier on another device still applies. <paramref name="Graduated"/>: into the Hall of Fame.</summary>
public sealed record HabitArchived(DateTime At, Guid HabitId, DateOnly On, bool Graduated = false) : Op(At) { public override Guid[] DiesWith() => [HabitId]; }
/// <summary>Brings an Archived Habit back. The only way out of the archive, so an edit made offline elsewhere can't.</summary>
public sealed record HabitRestored(DateTime At, Guid HabitId) : Op(At) { public override Guid[] DiesWith() => [HabitId]; }
/// <summary>
/// The Habit's Unit changed (ticket 57): every Check-in and Goal it has so far is multiplied by <paramref name="Factor"/>.
/// The Habit itself (Unit, Step, two-minute version) comes with the <see cref="HabitUpserted"/> recorded right after.
/// </summary>
public sealed record HabitRescaled(DateTime At, Guid HabitId, decimal Factor) : Op(At) { public override Guid[] DiesWith() => [HabitId]; }
public sealed record GoalVersionAdded(DateTime At, GoalVersion Version) : Op(At) { public override Guid[] DiesWith() => [Version.HabitId]; }
public sealed record CheckInAdded(DateTime At, CheckIn CheckIn) : Op(At) { public override Guid[] DiesWith() => [CheckIn.Id, CheckIn.HabitId]; }
/// <summary>A tombstone: the Check-in stays deleted whatever order Ops arrive in.</summary>
public sealed record CheckInDeleted(DateTime At, Guid CheckInId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => CheckInId; }

public sealed record GroupUpserted(DateTime At, Group Group) : Op(At) { public override Guid[] DiesWith() => [Group.Id]; }
/// <summary>Its Habits become ungrouped when read; they are not rewritten.</summary>
public sealed record GroupDeleted(DateTime At, Guid GroupId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => GroupId; }

public sealed record EntryUpserted(DateTime At, ScorecardEntry Entry) : Op(At) { public override Guid[] DiesWith() => [Entry.Id]; }
public sealed record EntryDeleted(DateTime At, Guid EntryId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => EntryId; }

public sealed record AccentSet(DateTime At, Accent Accent) : Op(At) { public override Guid[] DiesWith() => []; }
public sealed record LanguageSet(DateTime At, Language Language) : Op(At) { public override Guid[] DiesWith() => []; }
public sealed record ThemeSet(DateTime At, Theme Theme) : Op(At) { public override Guid[] DiesWith() => []; }

public sealed record JournalUpserted(DateTime At, JournalEntry Entry) : Op(At) { public override Guid[] DiesWith() => [Entry.Id]; }
/// <summary>A tombstone, so a delete wins over an edit made offline elsewhere.</summary>
public sealed record JournalDeleted(DateTime At, Guid EntryId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => EntryId; }
/// <summary>The day's Mood, latest write wins; null clears it.</summary>
public sealed record MoodSet(DateTime At, DateOnly Date, Mood? Mood) : Op(At) { public override Guid[] DiesWith() => []; }

public sealed record PauseAdded(DateTime At, Pause Pause) : Op(At)
{
    public override Guid[] DiesWith() => Pause.HabitId is { } h ? [Pause.Id, h] : [Pause.Id];
}
/// <summary>Marks a day as a Bad day (or not), latest write wins.</summary>
public sealed record BadDaySet(DateTime At, DateOnly Date, bool Bad) : Op(At) { public override Guid[] DiesWith() => []; }
public sealed record PauseDeleted(DateTime At, Guid PauseId) : Op(At) { public override Guid[] DiesWith() => []; public override Guid? Tombstone() => PauseId; }

public interface IOpLog
{
    /// <summary>Every Op, in the order it was appended (sync relies on that order to see whether the log changed).</summary>
    IEnumerable<Op> Load();
    void Append(Op op);
    /// <summary>Appends many Ops in one go, e.g. everything a sync merged: one transaction, not one per Op.</summary>
    void AppendAll(IReadOnlyCollection<Op> ops);
    /// <summary>Deletes Ops for good, e.g. the data behind a tombstone.</summary>
    void Remove(IReadOnlyCollection<Guid> ids);
}

/// <summary>Source-generated, so Op serialisation survives trimming on Android.</summary>
[JsonSerializable(typeof(Op))]
[JsonSerializable(typeof(List<Op>))]
[JsonSerializable(typeof(List<string>))]
internal sealed partial class OpJson : JsonSerializerContext;
