namespace Habitan.Core;

/// <summary>The Core facade: every command and query the UI may use.</summary>
public sealed class Tracker
{
    readonly IClock clock;
    readonly IOpLog log;
    readonly string device;
    readonly Dictionary<Guid, Habit> habits = [];
    readonly Dictionary<Guid, Group> groups = [];
    readonly Dictionary<Guid, ScorecardEntry> entries = [];
    readonly List<GoalVersion> goals = [];
    readonly List<CheckIn> checkIns = []; // in recording order, so ties on RecordedAt go to the later one
    readonly HashSet<Guid> live = [];
    readonly Dictionary<Guid, JournalEntry> journal = [];
    readonly HashSet<Guid> tombstones = []; // every deleted id, of any kind: see Op.DiesWith
    readonly Dictionary<DateOnly, Mood> moods = [];
    readonly Dictionary<Guid, Pause> pauses = [];
    readonly HashSet<DateOnly> badDays = [];
    readonly Dictionary<Guid, HabitHistory> histories = []; // per Habit, dropped on any change and at midnight
    DateOnly historiesDay;

    public Tracker(IClock clock, IOpLog log, string device = "local")
    {
        (this.clock, this.log, this.device) = (clock, log, device);
        Reload();
    }

    /// <summary>
    /// Rebuilds the state from the log, e.g. after a sync merged other devices' Ops into it. Ops replay in time order
    /// (then by device), so the latest write wins and every device ends up with the same state.
    /// </summary>
    // shortcut: trusts each device's clock; a device with a clock far off could win or lose edits it shouldn't.
    public void Reload()
    {
        habits.Clear(); groups.Clear(); entries.Clear(); goals.Clear(); checkIns.Clear();
        live.Clear(); journal.Clear(); tombstones.Clear(); moods.Clear(); pauses.Clear(); badDays.Clear();
        (Accent, Language, Theme) = (default, Language.German, Theme.Dark); // the defaults until the user chooses
        var ops = log.Load().OrderBy(o => o.At).ThenBy(o => o.Device, StringComparer.Ordinal).ToList();
        foreach (var op in ops) Apply(op);
        Purge(ops); // also removes deleted data that arrived from another device
    }

    /// <summary>Removes every Op holding data that a tombstone deleted, keeping the tombstones sync needs.</summary>
    void Purge(IEnumerable<Op> ops)
    {
        var gone = ops.Where(Dead).Select(op => op.Id).ToList();
        if (gone.Count > 0) log.Remove(gone);
    }

    /// <summary>The app's accent glaze: Cobalt until the user chooses another.</summary>
    public Accent Accent { get; private set; }

    public void SetAccent(Accent accent) => Record(new AccentSet(clock.Now, accent));

    /// <summary>The app's language: German until the user chooses another. Synced like the accent.</summary>
    public Language Language { get; private set; }

    public void SetLanguage(Language language) => Record(new LanguageSet(clock.Now, language));

    /// <summary>Dark until the user chooses another. Synced like the accent.</summary>
    public Theme Theme { get; private set; }

    public void SetTheme(Theme theme) => Record(new ThemeSet(clock.Now, theme));

    /// <summary>The local date from the injected clock; the UI uses this, never the system clock.</summary>
    public DateOnly Today => DateOnly.FromDateTime(clock.Now);

    public Guid CreateHabit(NewHabit h)
    {
        var habit = Validated(h, Guid.NewGuid(), Today, NextOrder(h.GroupId));
        Record(new HabitUpserted(clock.Now, habit));
        Record(new GoalVersionAdded(clock.Now, new GoalVersion(habit.Id, h.Amount, Periods.Start(h.Period, Today), Stretch(h))));
        return habit.Id;
    }

    /// <summary>
    /// Edits everything but Period and Direction. A changed Goal or Limit applies from the current Period on.
    /// <paramref name="rescale"/> (ticket 57): the Unit changed and one old unit is this many new ones, so the Check-ins and
    /// Goals so far are converted and the history reads the same. <paramref name="h"/> is in the new Unit already.
    /// </summary>
    public void EditHabit(Guid id, NewHabit h, decimal? rescale = null)
    {
        var old = habits[id];
        if (h.Period != old.Period || h.Direction != old.Direction) throw new ArgumentException("A Habit's Period and Direction can't be changed.");
        if (rescale <= 0) throw new ArgumentException("A conversion must be greater than 0.");
        var habit = Validated(h, id, old.Created, h.GroupId == GroupOf(old) ? old.Order : NextOrder(h.GroupId)) with { Archived = old.Archived, Graduated = old.Graduated };
        if (rescale is { } factor && factor != 1) Record(new HabitRescaled(clock.Now, id, factor));
        var version = GoalNow(id);
        if (habit != old) Record(new HabitUpserted(clock.Now, habit));
        if (h.Amount != version.Amount || Stretch(h) != version.Stretch)
            Record(new GoalVersionAdded(clock.Now, new GoalVersion(id, h.Amount, Periods.Start(h.Period, Today), Stretch(h))));
    }

    /// <summary>The Goal or Limit in force in the current Period. Not Progress: a Bad day eases its Amount.</summary>
    internal GoalVersion GoalNow(Guid habitId) => HistoryOf(habits[habitId]).VersionAt(Periods.Start(habits[habitId].Period, Today));

    Habit Validated(NewHabit h, Guid id, DateOnly created, int order)
    {
        if (h.GroupId is { } g && !groups.ContainsKey(g)) throw new ArgumentException("That Group doesn't exist.");
        if (string.IsNullOrWhiteSpace(h.Name)) throw new ArgumentException("A Habit needs a name.");
        if (h.Direction == Direction.Build ? h.Amount <= 0 : h.Amount < 0) throw new ArgumentException("A Goal must be greater than 0, and a Limit at least 0.");
        if (h.Step <= 0) throw new ArgumentException("A Step must be greater than 0.");
        if (h.Direction == Direction.Build && !Glazes.Kiln.Contains(h.Glaze)) throw new ArgumentException($"'{h.Glaze}' is not a glaze from the kiln set.");
        var build = h.Direction == Direction.Build;
        if (build && h.Small is { } small && (small <= 0 || small >= h.Amount)) throw new ArgumentException("The two-minute version must be more than 0 and less than the Goal.");
        if (build && h.Stretch is { } stretch && stretch <= h.Amount) throw new ArgumentException("A stretch goal must be more than the Goal.");
        if (h.Ends < created) throw new ArgumentException("A challenge can't end before the habit began.");
        static string? Text(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var glaze = build ? h.Glaze : Glazes.Break;
        return new Habit(id, h.Name.Trim(), h.Direction, h.Period, h.Unit.Trim(), h.Step, created, Text(h.Cue), h.Icon, glaze, h.Style, h.GroupId, order,
            Place: Text(h.Place), Small: build ? h.Small : null, Ends: h.Ends);
    }

    /// <summary>A Stretch is a Build Habit's only; Validated has checked it.</summary>
    static decimal? Stretch(NewHabit h) => h.Direction == Direction.Build ? h.Stretch : null;

    // ---- Archive ----

    /// <summary>Hides a Habit from the main list; its history stays unchanged.</summary>
    public void Archive(Guid id) => Record(new HabitArchived(clock.Now, id, Today));

    public void Restore(Guid id) => Record(new HabitRestored(clock.Now, id));

    // ---- Challenges and graduation (tickets 55, 56) ----

    /// <summary>Habits whose Challenge has ended and that wait on Today for the user to archive them or keep going.</summary>
    public IReadOnlyList<ChallengeResult> FinishedChallenges() => [.. habits.Values.Where(h => h.Archived == null && h.Ends < Today)
        .OrderBy(h => h.Ends).Select(h => HistoryOf(h).Result())];

    /// <summary>A running Challenge's current Period and its number of Periods, counted from the Start's ("day 12 of 30"); null without an end.</summary>
    public (int Current, int Total)? ChallengeProgress(Guid id)
    {
        var h = habits[id];
        if (h.Ends is not { } end) return null;
        var first = Periods.Start(h.Period, StartOf(id));
        int Count(DateOnly to) { var n = 0; for (var p = first; p <= to; p = Periods.Next(h.Period, p)) n++; return n; }
        return (Count(Today), Count(end));
    }

    /// <summary>Drops a Challenge's end, so the Habit carries on as an ordinary one.</summary>
    public void KeepGoing(Guid id) => Record(new HabitUpserted(clock.Now, habits[id] with { Ends = null }));

    /// <summary>How long a Habit must have run before it can graduate (ticket 56): the average time to automaticity.</summary>
    public const int GraduationDays = 66;

    /// <summary>True once the Habit has run 66 days and was Met in at least 90% of them: it looks automatic.</summary>
    public bool CanGraduate(Guid id) => HistoryOf(habits[id]).CanGraduate();

    /// <summary>Archives the Habit into the Hall of Fame.</summary>
    public void Graduate(Guid id) => Record(new HabitArchived(clock.Now, id, Today, Graduated: true));

    // ---- Bad days (ticket 48) ----

    /// <summary>On a Bad day each daily Build Habit with a two-minute version needs only that.</summary>
    public bool IsBadDay(DateOnly day) => badDays.Contains(day);

    public void SetBadDay(DateOnly day, bool bad)
    {
        if (day > Today) throw new ArgumentException("A future day can't be marked.");
        if (bad != IsBadDay(day)) Record(new BadDaySet(clock.Now, day, bad));
    }

    /// <summary>Removes an Archived Habit, its Goal versions and its Check-ins everywhere.</summary>
    public void DeletePermanently(Guid id)
    {
        if (habits[id].Archived == null) throw new InvalidOperationException("Only an Archived Habit can be deleted permanently.");
        Record(new HabitDeleted(clock.Now, id));
    }

    /// <summary>Archived Habits, most recently archived first.</summary>
    public IReadOnlyList<ArchivedHabit> ArchivedHabits() => [.. habits.Values.Where(h => h.Archived != null)
        .OrderByDescending(h => h.Archived).Select(h => new ArchivedHabit(h, checkIns.Count(c => c.HabitId == h.Id)))];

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
        return [.. InPeriod(habitId, Periods.Start(p, day), Periods.End(p, day)).OrderBy(c => c.RecordedAt)];
    }

    IEnumerable<CheckIn> InPeriod(Guid habitId, DateOnly start, DateOnly end) =>
        checkIns.Where(c => c.HabitId == habitId && c.Date >= start && c.Date <= end);

    /// <summary>
    /// Every Habit with its Progress for the Period containing <paramref name="day"/> (default today):
    /// ungrouped Habits first, then each Group in order, Habits in their own order within it.
    /// </summary>
    public IReadOnlyList<HabitProgress> MainList(DateOnly? day = null) => [.. habits.Values.Where(h => h.Archived == null && !(h.Ends < Today))
        .OrderBy(h => GroupOf(h) is { } g ? groups[g].Order : -1).ThenBy(h => h.Order).ThenBy(h => h.Created)
        .Select(h => Progress(h, day ?? Today))];

    /// <summary>Today's open work: active Build Habits not yet Met in their current Period, daily first, in main-list order.</summary>
    public IReadOnlyList<HabitProgress> StillToDo() => [.. MainList()
        .Where(p => !p.IsBreak && p.State is not (PeriodState.Met or PeriodState.Paused)).OrderBy(p => p.Habit.Period)];

    /// <summary>The bell's count: <see cref="StillToDo"/>, plus today's Mood until it is picked (ticket 29).</summary>
    public int OpenToday() => StillToDo().Count + (MoodOn(Today) == null ? 1 : 0);

    // ---- Groups ----

    public IReadOnlyList<Group> Groups() => [.. groups.Values.OrderBy(g => g.Order)];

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
    public void MoveHabit(Guid id, int index) => MoveHabit(id, GroupOf(habits[id]), index);

    /// <summary>Moves a Habit into <paramref name="group"/> (null: ungrouped), to <paramref name="index"/> among the Habits already there.</summary>
    public void MoveHabit(Guid id, Guid? group, int index)
    {
        if (group is { } g && !groups.ContainsKey(g)) throw new ArgumentException("That Group doesn't exist.");
        var others = MainList().Select(p => p.Habit).Where(h => h.GroupId == group && h.Id != id).ToList();
        foreach (var (h, i) in MoveTo(others, habits[id] with { GroupId = group }, index, (h, o) => habits[h.Id] == h with { Order = o }))
            Record(new HabitUpserted(clock.Now, h with { Order = i }));
    }

    /// <summary>Moves <paramref name="item"/> to <paramref name="index"/> and yields each item whose order changes, with its new order.</summary>
    static List<(T, int)> MoveTo<T>(IReadOnlyList<T> ordered, T item, int index, Func<T, int, bool> hasOrder)
    {
        var list = ordered.ToList();
        list.Remove(item);
        list.Insert(Math.Clamp(index, 0, list.Count), item);
        return [.. list.Select((x, i) => (x, i)).Where(p => !hasOrder(p.x, p.i))];
    }

    static string GroupName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A Group needs a name.") : name.Trim();

    // ---- Scorecard ----

    public IReadOnlyList<ScorecardEntry> Scorecard() => [.. entries.Values.OrderBy(e => e.Order)];

    public Guid AddEntry(string text, Rating rating = Rating.Neutral)
    {
        var e = new ScorecardEntry(Guid.NewGuid(), EntryText(text), rating, entries.Count == 0 ? 0 : entries.Values.Max(x => x.Order) + 1);
        Record(new EntryUpserted(clock.Now, e));
        return e.Id;
    }

    public void EditEntry(Guid id, string text, Rating rating) =>
        Record(new EntryUpserted(clock.Now, entries[id] with { Text = EntryText(text), Rating = rating }));

    public void MoveEntry(Guid id, int index)
    {
        foreach (var (e, i) in MoveTo(Scorecard(), entries[id], index, (e, o) => e.Order == o))
            Record(new EntryUpserted(clock.Now, e with { Order = i }));
    }

    public void DeleteEntry(Guid id)
    {
        if (entries.ContainsKey(id)) Record(new EntryDeleted(clock.Now, id));
    }

    /// <summary>A new Habit for the editor to finish: a negative entry becomes a Break Habit, the others Build. The entry stays.</summary>
    public NewHabit DraftHabitFrom(Guid entryId)
    {
        var e = entries[entryId];
        return e.Rating == Rating.Negative
            ? new NewHabit(e.Text, 0, "times", Direction: Direction.Break)
            : new NewHabit(e.Text, 1, "time");
    }

    // ---- Journal ----

    /// <summary>Newest day first; within a day, the latest written first. A search keeps entries containing it, ignoring case.</summary>
    public IReadOnlyList<JournalEntry> Journal(string? search = null) =>
        [.. journal.Values.Where(e => string.IsNullOrWhiteSpace(search) || e.Text.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.Written)];

    public Guid WriteJournal(string text, DateOnly? on = null)
    {
        var day = on ?? Today;
        if (day > Today) throw new ArgumentException("A Journal entry can't be written for a future day.");
        var e = new JournalEntry(Guid.NewGuid(), day, JournalText(text), clock.Now);
        Record(new JournalUpserted(clock.Now, e));
        return e.Id;
    }

    public void EditJournal(Guid id, string text) => Record(new JournalUpserted(clock.Now, journal[id] with { Text = JournalText(text) }));

    public void DeleteJournal(Guid id)
    {
        if (journal.ContainsKey(id)) Record(new JournalDeleted(clock.Now, id));
    }

    /// <summary>
    /// For each active Habit with at least 3 days on each side: the average Mood on days with a Check-in and on days
    /// without, counting only days with a Mood since the Habit began: its creation or its first Check-in, if backfilled earlier.
    /// Biggest lift first.
    /// </summary>
    public IReadOnlyList<HabitMood> MoodByHabit()
    {
        var rows = new List<HabitMood>();
        foreach (var h in habits.Values.Where(h => h.Archived == null))
        {
            var logged = checkIns.Where(c => c.HabitId == h.Id).Select(c => c.Date).ToHashSet();
            var began = logged.Append(h.Created).Min();
            var days = moods.Where(m => m.Key >= began).ToLookup(m => logged.Contains(m.Key), m => (double)m.Value);
            if (days[true].Count() >= 3 && days[false].Count() >= 3)
                rows.Add(new HabitMood(h, days[true].Average(), days[true].Count(), days[false].Average(), days[false].Count()));
        }
        return [.. rows.OrderByDescending(r => r.With - r.Without)];
    }

    public Mood? MoodOn(DateOnly day) => moods.TryGetValue(day, out var m) ? m : null;

    /// <summary>Every day that has a Mood.</summary>
    public IReadOnlyDictionary<DateOnly, Mood> Moods() => new Dictionary<DateOnly, Mood>(moods);

    /// <summary>Picks the day's Mood; null clears it.</summary>
    public void SetMood(DateOnly day, Mood? mood)
    {
        if (day > Today) throw new ArgumentException("A Mood can't be picked for a future day.");
        Record(new MoodSet(clock.Now, day, mood));
    }

    static string JournalText(string text) =>
        string.IsNullOrWhiteSpace(text) ? throw new ArgumentException("A Journal entry needs some text.") : text.Trim();

    static string EntryText(string text) =>
        string.IsNullOrWhiteSpace(text) ? throw new ArgumentException("A Scorecard entry needs some text.") : text.Trim();

    /// <summary>The Habit's Group, or null if it has none or its Group was deleted.</summary>
    Guid? GroupOf(Habit h) => h.GroupId is { } g && groups.ContainsKey(g) ? g : null;

    int NextOrder(Guid? group) => habits.Values.Where(h => GroupOf(h) == group).Select(h => h.Order + 1).DefaultIfEmpty(0).Max();

    /// <summary>A Habit's Progress for the Period containing <paramref name="day"/>.</summary>
    public HabitProgress ProgressOn(Guid habitId, DateOnly day) => Progress(habits[habitId], day);

    /// <summary>
    /// Met Periods in a row, in the Habit's own Periods, forgiving a single miss: one unmet Period adds nothing,
    /// a second in a row resets to 0. The current Period and the Start's Period count only if Met and are never a miss.
    /// </summary>
    public int Streak(Guid habitId) => HistoryOf(habits[habitId]).Streak();

    public HabitStats Stats(Guid habitId) => HistoryOf(habits[habitId]).Stats();

    /// <summary>One cell per Period from the Habit's Start to the current Period.</summary>
    public IReadOnlyList<HeatCell> HeatMap(Guid habitId) => HistoryOf(habits[habitId]).HeatMap();

    /// <summary>
    /// One cell per Period of <paramref name="period"/> from the one containing <paramref name="from"/> to the current one:
    /// the share of eligible Habits with that Period that were Met. Eligible: Start on or before the Period's end, and not
    /// archived before it began. In the current Period, Break Habits on track count as Met.
    /// </summary>
    public IReadOnlyList<OverallCell> OverallHeatMap(Period period, DateOnly from)
    {
        var current = Periods.Start(period, Today);
        var candidates = habits.Values.Where(h => h.Period == period).Select(HistoryOf).ToList();
        var cells = new List<OverallCell>();
        for (var p = Periods.Start(period, from); p <= current; p = Periods.Next(period, p))
        {
            var states = candidates.Where(c => c.Start <= Periods.End(period, p) && !(c.Habit.Archived < p) && !(c.Habit.Ends < p))
                .Select(c => c.Judge(p).State).Where(s => s != PeriodState.Paused).ToList();
            var met = states.Count(s => s == PeriodState.Met || (p == current && s == PeriodState.OnTrack));
            cells.Add(new OverallCell(p, states.Count == 0 ? null : (decimal)met / states.Count, p == current));
        }
        return cells;
    }

    /// <summary>The first day of a Habit's history: its creation date or its earliest Check-in, whichever is earlier.</summary>
    public DateOnly StartOf(Guid habitId) => HistoryOf(habits[habitId]).Start;

    HabitHistory HistoryOf(Habit h)
    {
        if (historiesDay != Today)
        {
            histories.Clear(); // yesterday's in-progress Periods have ended
            historiesDay = Today;
        }
        if (!histories.TryGetValue(h.Id, out var history) || history.Habit != h) // e.g. EditHabit judging the old version
            histories[h.Id] = history = new(h, goals.Where(g => g.HabitId == h.Id), checkIns.Where(c => c.HabitId == h.Id),
                pauses.Values.Where(p => p.HabitId == null || p.HabitId == h.Id), badDays, Today);
        return history;
    }

    HabitProgress Progress(Habit h, DateOnly day)
    {
        var p = HistoryOf(h).Judge(Periods.Start(h.Period, day));
        return GroupOf(h) == h.GroupId ? p : p with { Habit = h with { GroupId = GroupOf(h) } }; // a deleted Group reads as none
    }

    // ---- Pauses ----

    /// <summary>Pauses <paramref name="habitId"/>, or every Habit when null, from <paramref name="from"/> to <paramref name="to"/>, both included.</summary>
    public Guid Pause(Guid? habitId, DateOnly from, DateOnly to)
    {
        if (habitId is { } h && !habits.ContainsKey(h)) throw new ArgumentException("That Habit doesn't exist.");
        if (to < from) throw new ArgumentException("A Pause must end on or after the day it starts.");
        var p = new Pause(Guid.NewGuid(), habitId, from, to);
        Record(new PauseAdded(clock.Now, p));
        return p.Id;
    }

    public void Unpause(Guid pauseId)
    {
        if (pauses.ContainsKey(pauseId)) Record(new PauseDeleted(clock.Now, pauseId));
    }

    /// <summary>The Pauses that apply to a Habit, its own and those for every Habit, earliest first.</summary>
    public IReadOnlyList<Pause> Pauses(Guid habitId) =>
        [.. pauses.Values.Where(p => p.HabitId == null || p.HabitId == habitId).OrderBy(p => p.From)];

    // ---- Review ----

    /// <summary>
    /// The week starting on the Monday of <paramref name="day"/>'s week, over daily and weekly Habits. A Period is judged once
    /// it has ended or is already Met, so a week in progress isn't marked down for days still to come.
    /// </summary>
    public WeekReview Review(DateOnly day)
    {
        var start = Periods.Start(Period.Week, day);
        var end = start.AddDays(6);
        var scores = habits.Values.Where(h => h.Period != Period.Month).Select(h =>
        {
            var judged = HistoryOf(h).All().Where(p => p.PeriodStart >= start && p.PeriodStart <= end && p.State is PeriodState.Met or PeriodState.Unmet).ToList();
            return new HabitScore(h, judged.Count(p => p.State == PeriodState.Met), judged.Count);
        }).Where(s => s.Judged > 0).OrderByDescending(s => s.Rate).ThenByDescending(s => s.Judged).ThenBy(s => s.Habit.Name).ToList();
        var week = moods.Where(m => m.Key >= start && m.Key <= end).Select(m => (double)m.Value).ToList();
        var weakest = scores.Count > 1 && scores[^1].Rate < 1 ? scores[^1] : null;
        return new WeekReview(start, scores.Sum(s => s.Met), scores.Sum(s => s.Judged), week.Count == 0 ? null : week.Average(), week.Count,
            scores.FirstOrDefault(), weakest);
    }

    /// <summary>The average Mood per weekday, Monday first.</summary>
    public IReadOnlyList<WeekdayMood> MoodByWeekday() => [.. Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7)).Select(d =>
    {
        var days = moods.Where(m => m.Key.DayOfWeek == d).Select(m => (double)m.Value).ToList();
        return new WeekdayMood(d, days.Count == 0 ? null : days.Average(), days.Count);
    })];

    /// <summary>Raised after each change made on this device (not on <see cref="Reload"/>), so sync can follow it.</summary>
    public event Action? Changed;

    void Record(Op op)
    {
        op = op with { Device = device };
        log.Append(op);
        Apply(op);
        if (op.Tombstone() != null) Purge(log.Load());
        Changed?.Invoke();
    }

    bool IsArchived(Guid habitId) => habits.TryGetValue(habitId, out var h) && h.Archived != null;

    bool Dead(Op op) => op.DiesWith().Any(tombstones.Contains);

    void Apply(Op op)
    {
        if (op.Tombstone() is { } id) tombstones.Add(id); // kept even if the data hasn't arrived yet, so a delete always wins
        else if (Dead(op)) return;
        histories.Clear();
        switch (op)
        {
            case HabitUpserted u when !(IsArchived(u.Habit.Id) && u.Habit.Archived == null):
                habits[u.Habit.Id] = u.Habit; break; // an edit made without knowing of the archive changes nothing
            case HabitArchived a when habits.TryGetValue(a.HabitId, out var h): habits[h.Id] = h with { Archived = a.On, Graduated = a.Graduated }; break;
            case HabitRestored r when habits.TryGetValue(r.HabitId, out var h): habits[h.Id] = h with { Archived = null, Graduated = false }; break;
            case HabitDeleted d:
                habits.Remove(d.HabitId);
                goals.RemoveAll(g => g.HabitId == d.HabitId);
                foreach (var c in checkIns.Where(c => c.HabitId == d.HabitId)) live.Remove(c.Id);
                checkIns.RemoveAll(c => c.HabitId == d.HabitId);
                foreach (var p in pauses.Values.Where(p => p.HabitId == d.HabitId).ToList()) pauses.Remove(p.Id);
                break;
            case GroupUpserted g: groups[g.Group.Id] = g.Group; break;
            case GroupDeleted g: groups.Remove(g.GroupId); break;
            case EntryUpserted e: entries[e.Entry.Id] = e.Entry; break;
            case EntryDeleted e: entries.Remove(e.EntryId); break;
            case AccentSet a: Accent = a.Accent; break;
            case LanguageSet l: Language = l.Language; break;
            case ThemeSet t: Theme = t.Theme; break;
            case JournalUpserted j: journal[j.Entry.Id] = j.Entry; break;
            case JournalDeleted j: journal.Remove(j.EntryId); break;
            case MoodSet { Mood: { } m } s: moods[s.Date] = m; break;
            case MoodSet s: moods.Remove(s.Date); break;
            case PauseAdded p: pauses[p.Pause.Id] = p.Pause; break;
            case PauseDeleted p: pauses.Remove(p.PauseId); break;
            case BadDaySet { Bad: true } b: badDays.Add(b.Date); break;
            case BadDaySet b: badDays.Remove(b.Date); break;
            // Replay is in time order, so this converts what the Habit holds so far; whatever follows is in the new Unit.
            // Only multiplied, never rounded: sums stay exact, so a Period that was Met stays Met.
            // shortcut: a Check-in logged in the old Unit on a device that hadn't synced the conversion yet is read in the new Unit; correct it by hand.
            case HabitRescaled r:
                for (var i = 0; i < goals.Count; i++)
                    if (goals[i] is var g && g.HabitId == r.HabitId) goals[i] = g with { Amount = g.Amount * r.Factor, Stretch = g.Stretch * r.Factor };
                for (var i = 0; i < checkIns.Count; i++)
                    if (checkIns[i] is var c && c.HabitId == r.HabitId) checkIns[i] = c with { Amount = c.Amount * r.Factor };
                break;
            case GoalVersionAdded g when !IsArchived(g.Version.HabitId): goals.Add(g.Version); break;
            case CheckInAdded c when live.Add(c.CheckIn.Id): checkIns.Add(c.CheckIn); break;
            case CheckInDeleted d when live.Remove(d.CheckInId): checkIns.RemoveAll(c => c.Id == d.CheckInId); break;
        }
    }
}
