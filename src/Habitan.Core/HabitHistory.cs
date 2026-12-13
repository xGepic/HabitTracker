namespace Habitan.Core;

/// <summary>
/// One Habit's record over time: each Period judged against the Goal or Limit in force then, its Streak and its heat map.
/// Pure: built from the Habit's own Goal versions, Check-ins and Pauses, so it knows nothing about the log or other Habits.
/// Tracker keeps one per Habit until the next change or the next day, so the full history is walked once, not per render.
/// </summary>
sealed class HabitHistory
{
    readonly List<GoalVersion> versions;
    readonly Dictionary<DateOnly, decimal> sums;
    readonly List<Pause> pauses;
    readonly List<CheckIn> checkIns;
    readonly DateOnly today;
    List<HabitProgress>? all;

    public HabitHistory(Habit habit, IEnumerable<GoalVersion> goals, IEnumerable<CheckIn> checkIns, IEnumerable<Pause> pauses, DateOnly today)
    {
        this.pauses = pauses.ToList();
        var ins = this.checkIns = checkIns.ToList();
        (Habit, this.today) = (habit, today);
        versions = goals.OrderBy(g => g.From).ToList();
        sums = ins.GroupBy(c => Periods.Start(habit.Period, c.Date)).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));
        Start = ins.Select(c => c.Date).Append(habit.Created).Min();
    }

    public Habit Habit { get; }

    /// <summary>The first day of the history: the creation date or the earliest Check-in, whichever is earlier.</summary>
    public DateOnly Start { get; }

    /// <summary>The Period starting on <paramref name="start"/>, with its Progress and state.</summary>
    public HabitProgress Judge(DateOnly start)
    {
        var end = Periods.End(Habit.Period, start);
        var progress = sums.GetValueOrDefault(start);
        // The version in force: the latest one starting on or before this Period, else the earliest (backfill before creation).
        var amount = (versions.LastOrDefault(g => g.From <= start) ?? versions[0]).Amount;
        var ended = end < today;
        var state = Habit.Direction == Direction.Build
            ? progress >= amount ? PeriodState.Met : ended ? PeriodState.Unmet : PeriodState.InProgress
            : progress > amount ? PeriodState.Unmet : ended ? PeriodState.Met : PeriodState.OnTrack;
        if (state != PeriodState.Met && pauses.Any(p => p.Covers(start, end))) state = PeriodState.Paused;
        return new HabitProgress(Habit, amount, progress, state, start, end);
    }

    /// <summary>Every Period from the one containing the Start to the current one (or the archive date's), oldest first.</summary>
    public IReadOnlyList<HabitProgress> All() => all ??= Walk();

    List<HabitProgress> Walk()
    {
        var last = Habit.Archived is { } a && a < today ? a : today;
        var list = new List<HabitProgress>();
        for (var p = Periods.Start(Habit.Period, Start); p <= last; p = Periods.Next(Habit.Period, p)) list.Add(Judge(p));
        return list;
    }

    /// <inheritdoc cref="Tracker.Streak"/> Paused Periods are skipped: they neither add nor count as a miss.
    public int Streak() => Streaks().Current;

    /// <summary>The Streak now and the longest it has ever been, by the same rule.</summary>
    (int Current, int Best) Streaks()
    {
        var history = All();
        int streak = 0, misses = 0, best = 0;
        for (var i = 0; i < history.Count; i++)
        {
            var state = history[i].State;
            if (state == PeriodState.Met) (streak, misses) = (streak + 1, 0);
            else if (state == PeriodState.Unmet && i > 0 && i < history.Count - 1 && ++misses >= 2) streak = 0;
            best = Math.Max(best, streak);
        }
        return (streak, best);
    }

    /// <inheritdoc cref="HabitStats"/>
    public HabitStats Stats()
    {
        var (streak, best) = Streaks();
        var month = new DateOnly(today.Year, today.Month, 1);
        decimal In(DateOnly from) => checkIns.Where(c => c.Date >= from && c.Date < from.AddMonths(1)).Sum(c => c.Amount);
        return new HabitStats(streak, best, checkIns.Count, checkIns.Sum(c => c.Amount), In(month), In(month.AddMonths(-1)));
    }

    /// <summary>One cell per Period from the Start to the current Period.</summary>
    public IReadOnlyList<HeatCell> HeatMap()
    {
        var current = Periods.Start(Habit.Period, today);
        return All().Select(p => new HeatCell(p.PeriodStart,
            p.IsBreak ? (p.Progress > p.Amount ? 0 : 1) : Math.Min(p.Progress / p.Amount, 1),
            p.IsBreak && p.Progress > p.Amount, p.PeriodStart == current, p.State)).ToList();
    }
}
