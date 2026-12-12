namespace Habitan.Core;

/// <summary>The Core facade: every command and query the UI may use.</summary>
public sealed class Tracker
{
    readonly IClock clock;
    readonly IOpLog log;
    readonly Dictionary<Guid, Habit> habits = [];
    readonly Dictionary<Guid, Group> groups = [];
    readonly HashSet<Guid> deletedGroups = [];
    readonly List<GoalVersion> goals = [];
    readonly List<CheckIn> checkIns = []; // in recording order, so ties on RecordedAt go to the later one
    readonly HashSet<Guid> live = [], deleted = [];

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
        var habit = Validated(h, Guid.NewGuid(), Today, NextOrder(h.GroupId));
        Record(new HabitUpserted(clock.Now, habit));
        Record(new GoalVersionAdded(clock.Now, new GoalVersion(habit.Id, h.Amount, Periods.Start(h.Period, Today))));
        return habit.Id;
    }

    /// <summary>Edits everything but Period and Direction. A changed Goal or Limit applies from the current Period on.</summary>
    public void EditHabit(Guid id, NewHabit h)
    {
        var old = habits[id];
        if (h.Period != old.Period || h.Direction != old.Direction) throw new ArgumentException("A Habit's Period and Direction can't be changed.");
        var habit = Validated(h, id, old.Created, h.GroupId == GroupOf(old) ? old.Order : NextOrder(h.GroupId));
        if (habit != old) Record(new HabitUpserted(clock.Now, habit));
        if (h.Amount != Progress(old, Today).Amount)
            Record(new GoalVersionAdded(clock.Now, new GoalVersion(id, h.Amount, Periods.Start(h.Period, Today))));
    }

    Habit Validated(NewHabit h, Guid id, DateOnly created, int order)
    {
        if (h.GroupId is { } g && !groups.ContainsKey(g)) throw new ArgumentException("That Group doesn't exist.");
        if (string.IsNullOrWhiteSpace(h.Name)) throw new ArgumentException("A Habit needs a name.");
        if (h.Direction == Direction.Build ? h.Amount <= 0 : h.Amount < 0) throw new ArgumentException("A Goal must be greater than 0, and a Limit at least 0.");
        if (h.Step <= 0) throw new ArgumentException("A Step must be greater than 0.");
        if (h.Direction == Direction.Build && !Glazes.Kiln.Contains(h.Glaze)) throw new ArgumentException($"'{h.Glaze}' is not a glaze from the kiln set.");
        var cue = string.IsNullOrWhiteSpace(h.Cue) ? null : h.Cue.Trim();
        var glaze = h.Direction == Direction.Break ? Glazes.Break : h.Glaze;
        return new Habit(id, h.Name.Trim(), h.Direction, h.Period, h.Unit.Trim(), h.Step, created, cue, h.Icon, glaze, h.Style, h.GroupId, order);
    }

    /// <summary>Logs a Check-in on <paramref name="on"/> (default today): one Step, or <paramref name="amount"/> if given.</summary>
    public Guid LogCheckIn(Guid habitId, decimal? amount = null, string? note = null, DateOnly? on = null)
    {
        var habit = habits[habitId];
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "A Check-in amount must be greater than 0.");
        if (on > Today) throw new ArgumentOutOfRangeException(nameof(on), "Check-ins can't be logged in the future.");
        var c = new CheckIn(Guid.NewGuid(), habitId, on ?? Today, amount ?? habit.Step, note, clock.Now);
        Record(new CheckInAdded(clock.Now, c));
        return c.Id;
    }

    /// <summary>Deletes the most recently recorded Check-in, or the latest one dated <paramref name="on"/>. False if there is none.</summary>
    public bool Undo(DateOnly? on = null)
    {
        var last = checkIns.Where(c => on == null || c.Date == on).OrderBy(c => c.RecordedAt).LastOrDefault();
        if (last == null) return false;
        DeleteCheckIn(last.Id);
        return true;
    }

    /// <summary>Check-ins are never edited: a wrong one is deleted, which is kept as a tombstone.</summary>
    public void DeleteCheckIn(Guid checkInId)
    {
        if (live.Contains(checkInId)) Record(new CheckInDeleted(clock.Now, checkInId));
    }

    /// <summary>The Check-ins of the Period containing <paramref name="day"/>, oldest first.</summary>
    public IReadOnlyList<CheckIn> CheckIns(Guid habitId, DateOnly day)
    {
        var p = habits[habitId].Period;
        return InPeriod(habitId, Periods.Start(p, day), Periods.End(p, day)).OrderBy(c => c.RecordedAt).ToList();
    }

    IEnumerable<CheckIn> InPeriod(Guid habitId, DateOnly start, DateOnly end) =>
        checkIns.Where(c => c.HabitId == habitId && c.Date >= start && c.Date <= end);

    /// <summary>
    /// Every Habit with its Progress for the Period containing <paramref name="day"/> (default today):
    /// ungrouped Habits first, then each Group in order, Habits in their own order within it.
    /// </summary>
    public IReadOnlyList<HabitProgress> MainList(DateOnly? day = null) => habits.Values
        .OrderBy(h => GroupOf(h) is { } g ? groups[g].Order : -1).ThenBy(h => h.Order).ThenBy(h => h.Created)
        .Select(h => Progress(h, day ?? Today)).ToList();

    // ---- Groups ----

    public IReadOnlyList<Group> Groups() => groups.Values.OrderBy(g => g.Order).ToList();

    public Guid CreateGroup(string name)
    {
        var g = new Group(Guid.NewGuid(), GroupName(name), groups.Count == 0 ? 0 : groups.Values.Max(x => x.Order) + 1);
        Record(new GroupUpserted(clock.Now, g));
        return g.Id;
    }

    public void RenameGroup(Guid id, string name) => Record(new GroupUpserted(clock.Now, groups[id] with { Name = GroupName(name) }));

    /// <summary>Deletes a Group; its Habits stay, ungrouped.</summary>
    public void DeleteGroup(Guid id)
    {
        if (groups.ContainsKey(id)) Record(new GroupDeleted(clock.Now, id));
    }

    public void MoveGroup(Guid id, int index)
    {
        foreach (var (g, i) in MoveTo(Groups(), groups[id], index, (g, o) => g.Order == o))
            Record(new GroupUpserted(clock.Now, g with { Order = i }));
    }

    /// <summary>Moves a Habit to <paramref name="index"/> within its own Group (or among the ungrouped Habits).</summary>
    public void MoveHabit(Guid id, int index)
    {
        var group = GroupOf(habits[id]);
        var siblings = MainList().Select(p => p.Habit).Where(h => GroupOf(h) == group).ToList();
        foreach (var (h, i) in MoveTo(siblings, habits[id], index, (h, o) => h.Order == o))
            Record(new HabitUpserted(clock.Now, h with { Order = i }));
    }

    /// <summary>Moves <paramref name="item"/> to <paramref name="index"/> and yields each item whose order changes, with its new order.</summary>
    static IEnumerable<(T, int)> MoveTo<T>(IReadOnlyList<T> ordered, T item, int index, Func<T, int, bool> hasOrder)
    {
        var list = ordered.ToList();
        list.Remove(item);
        list.Insert(Math.Clamp(index, 0, list.Count), item);
        return list.Select((x, i) => (x, i)).Where(p => !hasOrder(p.x, p.i)).ToList();
    }

    static string GroupName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A Group needs a name.") : name.Trim();

    /// <summary>The Habit's Group, or null if it has none or its Group was deleted.</summary>
    Guid? GroupOf(Habit h) => h.GroupId is { } g && groups.ContainsKey(g) ? g : null;

    int NextOrder(Guid? group) => habits.Values.Where(h => GroupOf(h) == group).Select(h => h.Order + 1).DefaultIfEmpty(0).Max();

    /// <summary>A Habit's Progress for the Period containing <paramref name="day"/>.</summary>
    public HabitProgress ProgressOn(Guid habitId, DateOnly day) => Progress(habits[habitId], day);

    /// <summary>
    /// Met Periods in a row, in the Habit's own Periods, forgiving a single miss: one unmet Period adds nothing,
    /// a second in a row resets to 0. The current Period and the Start's Period count only if Met and are never a miss.
    /// </summary>
    public int Streak(Guid habitId)
    {
        var history = History(habits[habitId]);
        int streak = 0, misses = 0;
        for (var i = 0; i < history.Count; i++)
        {
            var state = history[i].State;
            if (state == PeriodState.Met) (streak, misses) = (streak + 1, 0);
            else if (state == PeriodState.Unmet && i > 0 && i < history.Count - 1 && ++misses >= 2) streak = 0;
        }
        return streak;
    }

    /// <summary>One cell per Period from the Habit's Start to the current Period.</summary>
    public IReadOnlyList<HeatCell> HeatMap(Guid habitId)
    {
        var current = Periods.Start(habits[habitId].Period, Today);
        return History(habits[habitId]).Select(p => new HeatCell(p.PeriodStart,
            p.IsBreak ? (p.Progress > p.Amount ? 0 : 1) : Math.Min(p.Progress / p.Amount, 1),
            p.IsBreak && p.Progress > p.Amount, p.PeriodStart == current, p.State)).ToList();
    }

    /// <summary>The heat map's 12 most recent Periods.</summary>
    public IReadOnlyList<HeatCell> MiniHeatMap(Guid habitId) => HeatMap(habitId).TakeLast(12).ToList();

    /// <summary>Every Period from the one containing the Start to the current one, oldest first.</summary>
    List<HabitProgress> History(Habit h)
    {
        var sums = SumsByPeriod(h);
        var list = new List<HabitProgress>();
        for (var p = Periods.Start(h.Period, StartOf(h)); p <= Today; p = Periods.Next(h.Period, p))
            list.Add(Evaluate(h, p, sums.GetValueOrDefault(p)));
        return list;
    }

    /// <summary>The first day of a Habit's history: its creation date or its earliest Check-in, whichever is earlier.</summary>
    public DateOnly StartOf(Guid habitId) => StartOf(habits[habitId]);

    DateOnly StartOf(Habit h) =>
        checkIns.Where(c => c.HabitId == h.Id).Select(c => c.Date).Append(h.Created).Min();

    Dictionary<DateOnly, decimal> SumsByPeriod(Habit h) => checkIns.Where(c => c.HabitId == h.Id)
        .GroupBy(c => Periods.Start(h.Period, c.Date)).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));

    HabitProgress Progress(Habit h, DateOnly day)
    {
        h = h with { GroupId = GroupOf(h) };
        var start = Periods.Start(h.Period, day);
        return Evaluate(h, start, InPeriod(h.Id, start, Periods.End(h.Period, day)).Sum(c => c.Amount));
    }

    HabitProgress Evaluate(Habit h, DateOnly start, decimal progress)
    {
        var end = Periods.End(h.Period, start);
        // The version in force: the latest one starting on or before this Period, else the earliest (backfill before creation).
        var versions = goals.Where(g => g.HabitId == h.Id).OrderBy(g => g.From).ToList();
        var amount = (versions.LastOrDefault(g => g.From <= start) ?? versions[0]).Amount;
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
            case GroupUpserted g when !deletedGroups.Contains(g.Group.Id): groups[g.Group.Id] = g.Group; break;
            case GroupDeleted g: deletedGroups.Add(g.GroupId); groups.Remove(g.GroupId); break; // a tombstone: later upserts can't revive it
            case GoalVersionAdded g: goals.Add(g.Version); break;
            case CheckInAdded c when !deleted.Contains(c.CheckIn.Id) && live.Add(c.CheckIn.Id): checkIns.Add(c.CheckIn); break;
            case CheckInDeleted d:
                deleted.Add(d.CheckInId); // kept even if the add hasn't arrived yet, so a delete always wins
                if (live.Remove(d.CheckInId)) checkIns.RemoveAll(c => c.Id == d.CheckInId);
                break;
        }
    }
}
