namespace Habitan.Core;

/// <summary>The Core facade: every command and query the UI may use.</summary>
public sealed class Tracker
{
    readonly IClock clock;
    readonly IOpLog log;
    readonly Dictionary<Guid, Habit> habits = [];
    readonly List<GoalVersion> goals = [];
    readonly Dictionary<Guid, CheckIn> checkIns = [];
    readonly HashSet<Guid> deleted = [];

    public Tracker(IClock clock, IOpLog log)
    {
        this.clock = clock;
        this.log = log;
        foreach (var op in log.Load()) Apply(op);
    }

    /// <summary>The local date from the injected clock; the UI uses this, never the system clock.</summary>
    public DateOnly Today => DateOnly.FromDateTime(clock.Now);

    public Guid CreateHabit(NewHabit h)
    {
        if (string.IsNullOrWhiteSpace(h.Name)) throw new ArgumentException("A Habit needs a name.");
        if (h.Direction == Direction.Build ? h.Amount <= 0 : h.Amount < 0) throw new ArgumentException("A Goal must be greater than 0, and a Limit at least 0.");
        if (h.Step <= 0) throw new ArgumentException("A Step must be greater than 0.");
        var habit = new Habit(Guid.NewGuid(), h.Name.Trim(), h.Direction, h.Period, h.Unit.Trim(), h.Step, Today);
        Record(new HabitUpserted(clock.Now, habit));
        Record(new GoalVersionAdded(clock.Now, new GoalVersion(habit.Id, h.Amount, Today)));
        return habit.Id;
    }

    /// <summary>Logs a Check-in for today: one Step, or <paramref name="amount"/> if given.</summary>
    public Guid LogCheckIn(Guid habitId, decimal? amount = null, string? note = null)
    {
        var habit = habits[habitId];
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "A Check-in amount must be greater than 0.");
        var c = new CheckIn(Guid.NewGuid(), habitId, Today, amount ?? habit.Step, note, clock.Now);
        Record(new CheckInAdded(clock.Now, c));
        return c.Id;
    }

    /// <summary>Deletes the most recent Check-in. False if there is none.</summary>
    public bool Undo()
    {
        var last = checkIns.Values.MaxBy(c => c.RecordedAt);
        if (last == null) return false;
        DeleteCheckIn(last.Id);
        return true;
    }

    /// <summary>Check-ins are never edited: a wrong one is deleted, which is kept as a tombstone.</summary>
    public void DeleteCheckIn(Guid checkInId)
    {
        if (checkIns.ContainsKey(checkInId)) Record(new CheckInDeleted(clock.Now, checkInId));
    }

    /// <summary>The Check-ins of the Period containing <paramref name="day"/>, oldest first.</summary>
    public IReadOnlyList<CheckIn> CheckIns(Guid habitId, DateOnly day)
    {
        var p = habits[habitId].Period;
        return InPeriod(habitId, Periods.Start(p, day), Periods.End(p, day)).OrderBy(c => c.RecordedAt).ToList();
    }

    IEnumerable<CheckIn> InPeriod(Guid habitId, DateOnly start, DateOnly end) =>
        checkIns.Values.Where(c => c.HabitId == habitId && c.Date >= start && c.Date <= end);

    /// <summary>Every Habit with its Progress for the current Period.</summary>
    public IReadOnlyList<HabitProgress> MainList() => habits.Values.Select(h => Progress(h, Today)).ToList();

    /// <summary>A Habit's Progress for the Period containing <paramref name="day"/>.</summary>
    public HabitProgress ProgressOn(Guid habitId, DateOnly day) => Progress(habits[habitId], day);

    HabitProgress Progress(Habit h, DateOnly day)
    {
        var (start, end) = (Periods.Start(h.Period, day), Periods.End(h.Period, day));
        // The version in force: the latest one starting on or before this Period, else the earliest (backfill before creation).
        var versions = goals.Where(g => g.HabitId == h.Id).OrderBy(g => g.From).ToList();
        var amount = (versions.LastOrDefault(g => g.From <= start) ?? versions[0]).Amount;
        var progress = InPeriod(h.Id, start, end).Sum(c => c.Amount);
        var ended = end < Today;
        var state = h.Direction == Direction.Build
            ? progress >= amount ? PeriodState.Met : ended ? PeriodState.Unmet : PeriodState.InProgress
            : progress > amount ? PeriodState.Unmet : ended ? PeriodState.Met : PeriodState.OnTrack;
        return new HabitProgress(h, amount, progress, state, start, end);
    }

    void Record(Op op)
    {
        log.Append(op);
        Apply(op);
    }

    void Apply(Op op)
    {
        switch (op)
        {
            case HabitUpserted u: habits[u.Habit.Id] = u.Habit; break;
            case GoalVersionAdded g: goals.Add(g.Version); break;
            case CheckInAdded c when !deleted.Contains(c.CheckIn.Id): checkIns[c.CheckIn.Id] = c.CheckIn; break;
            case CheckInDeleted d: deleted.Add(d.CheckInId); checkIns.Remove(d.CheckInId); break;
        }
    }
}
