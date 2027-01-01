using System.Globalization;

namespace Habitan.Core;

/// <summary>
/// The Today screen's list: which day it shows, what a tap does, Undo, and which tiles just became Met. The page only
/// renders this and adds the toast, the hold-to-open sheet and the side panel.
/// </summary>
public sealed class TodayList
{
    readonly Tracker tracker;
    readonly HashSet<Guid> firing = [];
    DateOnly? selected; // null means today, so the list follows the date across midnight
    DateOnly loggedOn;

    public TodayList(Tracker tracker)
    {
        this.tracker = tracker;
        Refresh();
    }

    public DateOnly Today { get; private set; }
    public DateOnly Day => selected ?? Today;
    public IReadOnlyList<HabitProgress> Rows { get; private set; } = [];
    public IReadOnlyList<Group> Groups { get; private set; } = [];

    /// <summary>The device's setting: Habits that are done leave <see cref="Shown"/>.</summary>
    public bool HideDone { get; set; }

    /// <summary>
    /// The Rows the Habits page lists. With <see cref="HideDone"/>, without the Build Habits that are Met or Paused. The one
    /// the last tap just Met stays until the next tap, so its glow is seen and a slip can be untapped.
    /// </summary>
    public IReadOnlyList<HabitProgress> Shown => HideDone ? [.. Rows.Where(r => !IsDone(r) || firing.Contains(r.Id))] : Rows;

    /// <summary>
    /// What the Today page lists as still to do: the Build Habits not yet Met in their current Period, daily first. A Break
    /// Habit has nothing to do and a Paused one isn't due. The one the last tap just Met stays, as in <see cref="Shown"/>.
    /// </summary>
    public IReadOnlyList<HabitProgress> Open => [.. Rows.Where(r => !r.IsBreak && (!IsDone(r) || firing.Contains(r.Id))).OrderBy(r => r.Habit.Period)];

    /// <summary>
    /// How far the Today page's to-dos are, 0 to 1: the average fill of the Build Habits that aren't Paused, each capped at
    /// its Goal, so it is 1 exactly when <see cref="Open"/> has nothing left to do. Null when there are none.
    /// </summary>
    public decimal? Done => Rows.Where(r => !r.IsBreak && r.State != PeriodState.Paused).Select(r => Math.Min(r.Progress / r.Amount, 1)).ToList()
        is { Count: > 0 } fills ? fills.Average() : null;

    static bool IsDone(HabitProgress r) => !r.IsBreak && r.State is PeriodState.Met or PeriodState.Paused;

    /// <summary>True for a Build Habit the last log took from not Met to Met, so its tile can glow once.</summary>
    public bool IsFiring(Guid habitId) => firing.Contains(habitId);

    /// <summary>Re-reads the Tracker; a selected day that is no longer in the past snaps back to following today.</summary>
    public void Refresh()
    {
        Today = tracker.Today;
        if (selected >= Today) selected = null;
        Groups = tracker.Groups();
        Rows = tracker.MainList(Day);
    }

    public void Step(int days)
    {
        selected = Day.AddDays(days);
        firing.Clear();
        Refresh();
    }

    public void BackToToday()
    {
        selected = null;
        Refresh();
    }

    /// <summary>
    /// A Met checkbox unchecks, deleting only its Check-in on the shown day (another day's in the same Period stays):
    /// returns false. Anything else logs one Step on the shown day: returns true.
    /// </summary>
    public bool Tap(HabitProgress h)
    {
        if (h.IsCheckbox && h.State == PeriodState.Met && tracker.CheckIns(h.Id, Day).LastOrDefault(c => c.Date == Day) is { } done)
        {
            tracker.DeleteCheckIn(done.Id);
            firing.Clear();
            Refresh();
            return false;
        }
        Log(h, null, null);
        return true;
    }

    /// <summary>The Streak the last log just reached, if it is a milestone; otherwise null (ticket 44).</summary>
    public int? Milestone { get; private set; }

    /// <summary>Logs a Check-in on the shown day: one Step, or <paramref name="amount"/>.</summary>
    public void Log(HabitProgress h, decimal? amount, string? note)
    {
        var wasMet = h.State == PeriodState.Met;
        Milestone = Milestones.Log(tracker, h.Id, amount, note, Day);
        loggedOn = Day;
        Refresh();
        firing.Clear();
        if (!h.IsBreak && !wasMet && Rows.Single(r => r.Id == h.Id).State == PeriodState.Met) firing.Add(h.Id);
    }

    /// <summary>Takes back the latest Check-in on the day the last log was for.</summary>
    public void Undo()
    {
        tracker.Undo(loggedOn);
        firing.Clear();
        Refresh();
    }
}

/// <summary>Streak milestones (ticket 44): one rule for every place a Check-in is logged.</summary>
public static class Milestones
{
    public static readonly int[] Streaks = [7, 30, 100, 365];

    /// <summary>Logs a Check-in (see <see cref="Tracker.LogCheckIn"/>) and returns the Streak it reached if that is a milestone, else null.</summary>
    public static int? Log(Tracker tracker, Guid habitId, decimal? amount = null, string? note = null, DateOnly? on = null)
    {
        var before = tracker.Streak(habitId);
        tracker.LogCheckIn(habitId, amount, note, on);
        var after = tracker.Streak(habitId);
        return after > before && Streaks.Contains(after) ? after : null;
    }
}

/// <summary>
/// The Journal's writing row: the text, the day and a marked Mood. A tapped face is only marked; <see cref="Save"/>
/// stores it, together with the entry if there is text (ticket 31).
/// </summary>
public sealed class JournalDraft
{
    readonly Tracker tracker;
    Mood? shown; // the saved Mood when the faces were last set from it

    public JournalDraft(Tracker tracker)
    {
        this.tracker = tracker;
        Pick(tracker.Today);
    }

    public DateOnly Day { get; private set; }
    public string? Text { get; set; }
    public Mood? Marked { get; private set; }

    /// <summary>Switches to another day and shows its saved Mood.</summary>
    public void Pick(DateOnly day)
    {
        Day = day;
        ShowSaved();
    }

    /// <summary>Marks a face, or unmarks it if it is already marked.</summary>
    public void Toggle(Mood mood) => Marked = Marked == mood ? null : mood;

    public bool MoodChanged => Marked != tracker.MoodOn(Day);

    /// <summary>True when the button would save only the Mood: there is no text, but the marked face differs from the saved one.</summary>
    public bool SavesMoodOnly => string.IsNullOrWhiteSpace(Text) && MoodChanged;

    /// <summary>After a change made elsewhere (the Today page, a sync): follow the saved Mood, unless a face is marked here.</summary>
    public void Refresh()
    {
        if (Marked == shown) ShowSaved();
    }

    /// <summary>Writes the entry and/or the changed Mood. With neither, throws the Tracker's "needs some text".</summary>
    public void Save()
    {
        var moodChanged = MoodChanged;
        if (!string.IsNullOrWhiteSpace(Text) || !moodChanged) tracker.WriteJournal(Text ?? "", Day);
        if (moodChanged) tracker.SetMood(Day, Marked);
        Text = null;
        ShowSaved();
    }

    void ShowSaved() => Marked = shown = tracker.MoodOn(Day);
}

/// <summary>Amounts as the user types them.</summary>
public static class Amounts
{
    /// <summary>A typed amount, with a comma or a point as the decimal mark; null when it isn't a number.</summary>
    public static decimal? Parse(string? s) =>
        decimal.TryParse(s?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;
}

/// <summary>
/// The Habit editor, for one new Habit or one edit: the fields as typed, the conversion when an existing Habit's Unit is
/// retyped (ticket 57), and the save. The page only renders this; it makes a new one each time the editor opens.
/// </summary>
public sealed class HabitEditor
{
    readonly Tracker tracker;
    readonly CultureInfo culture;
    Guid? id;
    string unit, per = "";
    (string Amount, string Step, string Small, string Stretch)? unconverted;

    /// <param name="culture">How amounts are written in the fields.</param>
    /// <param name="shown">A Unit as the screens show it: the app's own default units are translated.</param>
    /// <param name="habitId">The Habit to edit; null for a new one.</param>
    public HabitEditor(Tracker tracker, CultureInfo culture, Func<string, string> shown, Guid? habitId = null)
    {
        (this.tracker, this.culture, id) = (tracker, culture, habitId);
        var h = new NewHabit("", 1, "time");
        if (habitId is { } existing)
        {
            // The Goal in force now, not the shown day's: a past day has its own, and a Bad day eases it.
            var (old, goal) = (tracker.ProgressOn(existing, tracker.Today).Habit, tracker.GoalNow(existing));
            h = new NewHabit(old.Name, goal.Amount, old.Unit, old.Step, old.Direction, old.Period, old.Cue, old.Icon,
                old.Direction == Direction.Break ? Glazes.Kiln[0] : old.Glaze, old.Style, old.GroupId, old.Place, old.Small, goal.Stretch, old.Ends);
            UnitWas = shown(old.Unit);
        }
        (Name, Direction, Period, Amount, unit, Step) = (h.Name, h.Direction, h.Period, Show(h.Amount), shown(h.Unit), Show(h.Step));
        (Cue, Place, Small, Stretch, Ends) = (h.Cue, h.Place, h.Small is { } sm ? Show(sm) : "", h.Stretch is { } st ? Show(st) : "", h.Ends);
        (Icon, Glaze, Style, Group) = (h.Icon, h.Glaze, h.Style, h.GroupId?.ToString() ?? "");
    }

    /// <summary>True until the Habit is saved for the first time. An existing Habit keeps its Direction and Period.</summary>
    public bool IsNew => id == null;

    public string Name { get; set; }
    public Direction Direction { get; set; }
    public Period Period { get; set; }
    /// <summary>The Goal or Limit.</summary>
    public string Amount { get; set; }
    public string Step { get; set; }
    public string? Cue { get; set; }
    public string? Place { get; set; }
    public string Small { get; set; }
    public string Stretch { get; set; }
    public DateOnly? Ends { get; set; }
    public string Icon { get; set; }
    public string Glaze { get; set; }
    public DisplayStyle Style { get; set; }
    /// <summary>The Group's id as text, as a select holds it; empty for none.</summary>
    public string Group { get; set; }

    public string Unit
    {
        get => unit;
        set
        {
            unit = value ?? "";
            if (!Converting) Per = ""; // back to the old Unit: the amounts go back too
        }
    }

    /// <summary>The Unit the Habit had when the editor opened; empty for a new Habit.</summary>
    public string UnitWas { get; } = "";

    /// <summary>An existing Habit whose Unit was retyped: the editor asks for <see cref="Per"/>.</summary>
    public bool Converting => id != null && !string.IsNullOrWhiteSpace(unit) && unit.Trim() != UnitWas;

    /// <summary>
    /// The answer to "1 new unit is how many old ones?". The amount fields follow it, so what is saved is what is shown.
    /// Empty or unusable: only the name of the Unit changes.
    /// </summary>
    public string Per
    {
        get => per;
        set
        {
            per = value ?? "";
            var from = unconverted ??= (Amount, Step, Small, Stretch); // always from the amounts as they were, so retyping doesn't add up rounding
            var factor = Factor ?? 1;
            string To(string s) => Amounts.Parse(s) is { } v ? Show(v * factor) : s;
            (Amount, Step, Small, Stretch) = (To(from.Amount), To(from.Step), To(from.Small), To(from.Stretch));
            if (Factor == null) unconverted = null;
        }
    }

    /// <summary>What one old unit is in new ones; null without a usable answer.</summary>
    decimal? Factor => Converting && Amounts.Parse(per) is { } n and > 0 ? 1 / n : null;

    /// <summary>What a tap can tick off: the same rule as <see cref="HabitProgress.IsCheckbox"/>, on the fields.</summary>
    public bool Checkable => Direction == Direction.Build && Amounts.Parse(Amount) == 1;

    /// <summary>
    /// Creates the Habit, or edits it, and returns its id. Throws an ArgumentException that says what is wrong, its own
    /// or the Tracker's; the fields stay as they are.
    /// </summary>
    public Guid Save()
    {
        var (amount, step) = (Amounts.Parse(Amount), Amounts.Parse(Step));
        if (amount == null || step == null) throw new ArgumentException("Goal, Limit and Step must be numbers.");
        var build = Direction == Direction.Build;
        var (small, stretch) = (build && Period == Period.Day ? Optional(Small) : null, build ? Optional(Stretch) : null);
        if (small < 0 || stretch < 0) throw new ArgumentException("The two-minute version and stretch goal must be numbers.");
        if (Converting && Factor == null && !string.IsNullOrWhiteSpace(per)) throw new ArgumentException("A conversion must be greater than 0.");
        var h = new NewHabit(Name, amount.Value, unit, step.Value, Direction, Period, Cue, Icon, Glaze, Style,
            Guid.TryParse(Group, out var g) ? g : null, Place, small, stretch, Ends);
        if (id is { } existing) tracker.EditHabit(existing, h, Factor);
        else id = tracker.CreateHabit(h);
        return id.Value;
    }

    /// <summary>An optional amount: null when blank, -1 when it isn't a number.</summary>
    static decimal? Optional(string s) => string.IsNullOrWhiteSpace(s) ? null : Amounts.Parse(s) is { } v and >= 0 ? v : -1;

    // Every digit, not rounded for display: a save must not change an amount the user didn't touch.
    string Show(decimal n) => n.ToString("0.############################", culture);
}
