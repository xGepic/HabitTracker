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
    /// The Rows to list. With <see cref="HideDone"/>, without the Build Habits that are Met or Paused: what the bell doesn't
    /// count either. The one the last tap just Met stays until the next tap, so its glow is seen and a slip can be untapped.
    /// </summary>
    public IReadOnlyList<HabitProgress> Shown => HideDone ? Rows.Where(r => !IsDone(r) || firing.Contains(r.Id)).ToList() : Rows;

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

/// <summary>Streak milestones (ticket 44): one rule for every place a Check-in is logged, Today and the bell.</summary>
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

    /// <summary>After a change made elsewhere (the bell, a sync): follow the saved Mood, unless a face is marked here.</summary>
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
