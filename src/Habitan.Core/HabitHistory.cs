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
    readonly IReadOnlySet<DateOnly> badDays;
    readonly DateOnly today;
    List<HabitProgress>? all;
    (int Current, int Best, HashSet<DateOnly> Mended)? walked;

    public HabitHistory(Habit habit, IEnumerable<GoalVersion> goals, IEnumerable<CheckIn> checkIns, IEnumerable<Pause> pauses,
        IReadOnlySet<DateOnly> badDays, DateOnly today)
    {
        this.pauses = pauses.ToList();
        this.badDays = badDays;
        var ins = this.checkIns = checkIns.ToList();
        (Habit, this.today) = (habit, today);
        versions = goals.OrderBy(g => g.From).ToList();
        sums = ins.GroupBy(c => Periods.Start(habit.Period, c.Date)).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));
        Start = ins.Select(c => c.Date).Append(habit.Created).Min();
    }

    public Habit Habit { get; }

    /// <summary>The first day of the history: the creation date or the earliest Check-in, whichever is earlier.</summary>
    public DateOnly Start { get; }

    /// <summary>The Goal version in force: the latest one starting on or before this Period, else the earliest (backfill before creation).</summary>
    public GoalVersion VersionAt(DateOnly start) => versions.LastOrDefault(g => g.From <= start) ?? versions[0];

    /// <summary>The Period starting on <paramref name="start"/>, with its Progress, state and kintsugi seam.</summary>
    public HabitProgress Judge(DateOnly start) => Raw(start) with { Mended = Walked().Mended.Contains(start) };

    HabitProgress Raw(DateOnly start)
    {
        var end = Periods.End(Habit.Period, start);
        var progress = sums.GetValueOrDefault(start);
        var version = VersionAt(start);
        var amount = version.Amount;
        // A Bad day: a daily Build Habit's two-minute version is its Goal (ticket 48).
        var eased = Habit is { Direction: Direction.Build, Period: Period.Day, Small: { } small } && small < amount && badDays.Contains(start);
        if (eased) amount = Habit.Small!.Value;
        var ended = end < today;
        var state = Habit.Direction == Direction.Build
            ? progress >= amount ? PeriodState.Met : ended ? PeriodState.Unmet : PeriodState.InProgress
            : progress > amount ? PeriodState.Unmet : ended ? PeriodState.Met : PeriodState.OnTrack;
        if (state != PeriodState.Met && pauses.Any(p => p.Covers(start, end))) state = PeriodState.Paused;
        return new HabitProgress(Habit, amount, progress, state, start, end, version.Stretch, eased);
    }

    /// <summary>Every Period from the one containing the Start to the current one (or the archive date's or Challenge end's), oldest first.</summary>
    public IReadOnlyList<HabitProgress> All() => all ??= Walk();

    List<HabitProgress> Walk()
    {
        var last = new[] { today, Habit.Archived ?? today, Habit.Ends ?? today }.Min();
        var list = new List<HabitProgress>();
        for (var p = Periods.Start(Habit.Period, Start); p <= last; p = Periods.Next(Habit.Period, p)) list.Add(Raw(p));
        return list;
    }

    /// <inheritdoc cref="Tracker.Streak"/> Paused Periods are skipped: they neither add nor count as a miss.
    public int Streak() => Walked().Current;

    /// <summary>
    /// The Streak now, the longest it has ever been, and the Met Periods that came right after a single miss while a
    /// Streak was running: the Streak survived, so they get a kintsugi seam (ticket 50).
    /// </summary>
    (int Current, int Best, HashSet<DateOnly> Mended) Walked() => walked ??= Walk(All());

    static (int, int, HashSet<DateOnly>) Walk(IReadOnlyList<HabitProgress> history)
    {
        int streak = 0, misses = 0, best = 0;
        var mended = new HashSet<DateOnly>();
        for (var i = 0; i < history.Count; i++)
        {
            var state = history[i].State;
            if (state == PeriodState.Met)
            {
                if (misses == 1 && streak > 0) mended.Add(history[i].PeriodStart);
                (streak, misses) = (streak + 1, 0);
            }
            else if (state == PeriodState.Unmet && i > 0 && i < history.Count - 1 && ++misses >= 2) streak = 0;
            best = Math.Max(best, streak);
        }
        return (streak, best, mended);
    }

    /// <summary>A finished Challenge's Periods Met out of those judged.</summary>
    public ChallengeResult Result()
    {
        var judged = All().Where(p => p.State is PeriodState.Met or PeriodState.Unmet).ToList();
        return new ChallengeResult(Habit, judged.Count(p => p.State == PeriodState.Met), judged.Count);
    }

    /// <summary>Running for <see cref="Tracker.GraduationDays"/> days and Met in at least 90% of the judged Periods that began in them.</summary>
    public bool CanGraduate()
    {
        if (today.DayNumber - Start.DayNumber < Tracker.GraduationDays) return false;
        var from = today.AddDays(-Tracker.GraduationDays);
        var judged = All().Where(p => p.PeriodStart >= from && p.State is PeriodState.Met or PeriodState.Unmet).ToList();
        return judged.Count > 0 && judged.Count(p => p.State == PeriodState.Met) >= 0.9 * judged.Count;
    }

    /// <inheritdoc cref="HabitStats"/>
    public HabitStats Stats()
    {
        var (streak, best, _) = Walked();
        var month = new DateOnly(today.Year, today.Month, 1);
        decimal In(DateOnly from) => checkIns.Where(c => c.Date >= from && c.Date < from.AddMonths(1)).Sum(c => c.Amount);
        return new HabitStats(streak, best, checkIns.Count, checkIns.Sum(c => c.Amount), In(month), In(month.AddMonths(-1)));
    }

    /// <summary>One cell per Period from the Start to the current Period.</summary>
    public IReadOnlyList<HeatCell> HeatMap()
    {
        var current = Periods.Start(Habit.Period, today);
        var mended = Walked().Mended;
        return All().Select(p => new HeatCell(p.PeriodStart,
            p.IsBreak ? (p.Progress > p.Amount ? 0 : 1) : Math.Min(p.Progress / p.Amount, 1),
            p.IsBreak && p.Progress > p.Amount, p.PeriodStart == current, p.State,
            mended.Contains(p.PeriodStart), p.Stretched, p.Eased)).ToList();
    }
}
