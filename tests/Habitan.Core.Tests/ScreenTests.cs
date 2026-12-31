namespace Habitan.Core.Tests;

public class ScreenTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;
    static readonly DateOnly Sat = new(2026, 12, 12);

    // ---- Today: what is still to do ----

    [Fact]
    public void A_Habit_a_tap_just_Met_stays_open_until_the_next_tap_so_it_can_be_untapped()
    {
        var read = T.CreateHabit(new NewHabit("Read", 1, "time"));
        T.CreateHabit(new NewHabit("Water", 2, "L"));
        var list = new TodayList(T);

        list.Tap(list.Open[0]);
        Assert.Equal(["Read", "Water"], list.Open.Select(r => r.Name)); // Met, and still there
        list.Tap(list.Open[0]);                                         // a checkbox: the second tap unchecks it
        Assert.Equal(0, T.ProgressOn(read, Sat).Progress);

        list.Tap(list.Open[0]);
        list.Tap(list.Open[1]);
        Assert.Equal(["Water"], list.Open.Select(r => r.Name));
    }

    // ---- Habits ----

    [Fact]
    public void A_tap_that_reaches_the_Goal_fires_once_and_Undo_takes_it_back()
    {
        var read = T.CreateHabit(new NewHabit("Read", 1, "time"));
        var list = new TodayList(T);

        Assert.True(list.Tap(list.Rows[0]));
        Assert.True(list.IsFiring(read));
        Assert.Equal(PeriodState.Met, list.Rows[0].State);

        list.Undo();
        Assert.False(list.IsFiring(read));
        Assert.Equal(0, list.Rows[0].Progress);
    }

    [Fact]
    public void Hiding_done_Habits_leaves_the_open_ones_Break_Habits_and_the_one_just_Met()
    {
        var read = T.CreateHabit(new NewHabit("Read", 1, "time"));
        var floss = T.CreateHabit(new NewHabit("Floss", 1, "time"));
        var water = T.CreateHabit(new NewHabit("Water", 2, "L"));
        var coffee = T.CreateHabit(new NewHabit("Coffee", 2, "cups", Direction: Direction.Break));
        var away = T.CreateHabit(new NewHabit("Gym", 1, "time"));
        T.Pause(away, Sat, Sat);
        T.LogCheckIn(read);
        var list = new TodayList(T);
        Assert.Equal(5, list.Shown.Count); // off by default

        list.HideDone = true;
        Assert.Equal([floss, water, coffee], list.Shown.Select(r => r.Id));

        list.Tap(list.Rows.Single(r => r.Id == floss)); // just Met: it stays until the next tap
        Assert.Equal([floss, water, coffee], list.Shown.Select(r => r.Id));
        list.Tap(list.Rows.Single(r => r.Id == water));
        Assert.Equal([water, coffee], list.Shown.Select(r => r.Id));
    }

    [Fact]
    public void A_Met_checkbox_unchecks_only_its_Check_in_on_the_shown_day()
    {
        var gym = T.CreateHabit(new NewHabit("Gym", 1, "time", Period: Period.Week));
        T.LogCheckIn(gym, on: Sat.AddDays(-4)); // Tuesday, same week
        var list = new TodayList(T);

        Assert.True(list.Tap(list.Rows[0])); // nothing on Saturday itself: a tap logs another
        Assert.False(list.Tap(list.Rows[0])); // now it unchecks Saturday's
        Assert.Equal(1, list.Rows[0].Progress); // Tuesday's stays
    }

    [Fact]
    public void A_past_day_logs_there_and_today_follows_the_date_across_midnight()
    {
        var water = T.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        var list = new TodayList(T);
        list.Step(-1);
        list.Tap(list.Rows[0]);
        Assert.Equal(Sat.AddDays(-1), T.CheckIns(water, Sat.AddDays(-1)).Single().Date);

        list.BackToToday();
        clock.Now = clock.Now.AddDays(1);
        list.Refresh();
        Assert.Equal(Sat.AddDays(1), list.Day);
    }

    // ---- Journal ----

    [Fact]
    public void A_marked_face_is_saved_only_by_Save_and_alone_when_there_is_no_text()
    {
        var draft = new JournalDraft(T);
        draft.Toggle(Mood.Great);
        Assert.Null(T.MoodOn(Sat));
        Assert.True(draft.SavesMoodOnly);

        draft.Save();
        Assert.Equal(Mood.Great, T.MoodOn(Sat));
        Assert.Empty(T.Journal());
        Assert.False(draft.MoodChanged);
    }

    [Fact]
    public void Save_writes_the_entry_and_the_Mood_together()
    {
        var draft = new JournalDraft(T) { Text = "Long walk" };
        draft.Toggle(Mood.Good);
        Assert.False(draft.SavesMoodOnly);
        draft.Save();
        Assert.Equal("Long walk", T.Journal().Single().Text);
        Assert.Equal(Mood.Good, T.MoodOn(Sat));
        Assert.Null(draft.Text);
    }

    [Fact]
    public void Nothing_to_save_is_refused()
    {
        var draft = new JournalDraft(T);
        Assert.Throws<ArgumentException>(draft.Save);
    }

    [Fact]
    public void A_Mood_picked_elsewhere_shows_unless_a_face_is_marked_here()
    {
        var draft = new JournalDraft(T);
        T.SetMood(Sat, Mood.Bad); // from the bell
        draft.Refresh();
        Assert.Equal(Mood.Bad, draft.Marked);

        draft.Toggle(Mood.Great);
        T.SetMood(Sat, Mood.Okay);
        draft.Refresh();
        Assert.Equal(Mood.Great, draft.Marked); // the mark survives
    }

    [Fact]
    public void Picking_a_day_shows_its_saved_Mood()
    {
        T.SetMood(Sat.AddDays(-2), Mood.Awful);
        var draft = new JournalDraft(T);
        draft.Toggle(Mood.Great);
        draft.Pick(Sat.AddDays(-2));
        Assert.Equal(Mood.Awful, draft.Marked);
    }

    // ---- Habit editor ----

    HabitEditor Editor(Guid? id = null, string culture = "") =>
        new(T, System.Globalization.CultureInfo.GetCultureInfo(culture), u => u == "time" ? "Mal" : u, id);

    [Fact]
    public void A_new_Habit_starts_from_the_defaults_and_takes_a_comma_as_the_decimal_mark()
    {
        var e = Editor();
        Assert.True(e.IsNew);
        Assert.Equal(("1", "Mal", "1"), (e.Amount, e.Unit, e.Step));

        (e.Name, e.Amount, e.Unit, e.Step) = ("Water", "1,5", "L", "0,25");
        var id = e.Save();

        Assert.False(e.IsNew);
        var p = T.ProgressOn(id, Sat);
        Assert.Equal(("Water", 1.5m, "L", 0.25m), (p.Name, p.Amount, p.Unit, p.Habit.Step));
    }

    [Fact]
    public void What_is_not_a_number_is_said_and_nothing_is_saved()
    {
        var e = Editor();
        (e.Name, e.Amount) = ("Read", "a few");
        Assert.Equal("Goal, Limit and Step must be numbers.", Assert.Throws<ArgumentException>(() => e.Save()).Message);

        (e.Amount, e.Stretch) = ("2", "more");
        Assert.Equal("The two-minute version and stretch goal must be numbers.", Assert.Throws<ArgumentException>(() => e.Save()).Message);

        e.Name = " ";
        e.Stretch = "";
        Assert.Equal("A Habit needs a name.", Assert.Throws<ArgumentException>(() => e.Save()).Message); // the Tracker's own
        Assert.Empty(T.MainList());
        Assert.Equal("2", e.Amount);
    }

    [Fact]
    public void Only_a_Build_Habit_with_a_Goal_of_1_can_be_a_Check()
    {
        var e = Editor();
        Assert.True(e.Checkable);
        e.Amount = "2";
        Assert.False(e.Checkable);
        (e.Amount, e.Direction) = ("1", Direction.Break);
        Assert.False(e.Checkable);
    }

    [Fact]
    public void An_edit_opens_with_the_Goal_in_force_now_even_on_a_Bad_day()
    {
        var water = T.CreateHabit(new NewHabit("Water", 2, "L", 0.125m, Small: 0.25m, Stretch: 3));
        T.SetBadDay(Sat, true);
        Assert.Equal(0.25m, T.ProgressOn(water, Sat).Amount); // eased: what Today shows

        var e = Editor(water, culture: "de-AT");
        Assert.Equal(("2", "0,125", "0,25", "3"), (e.Amount, e.Step, e.Small, e.Stretch)); // every digit, in the language's notation
        e.Name = "Drink water";
        e.Save();

        T.SetBadDay(Sat, false);
        var p = T.ProgressOn(water, Sat);
        Assert.Equal(("Drink water", 2m, 0.125m), (p.Name, p.Amount, p.Habit.Step));
    }

    [Fact]
    public void Retyping_the_Unit_converts_the_amounts_and_the_history()
    {
        var run = T.CreateHabit(new NewHabit("Run", 5000, "m", 500));
        T.LogCheckIn(run, 2000);
        var e = Editor(run);
        Assert.False(e.Converting);

        e.Unit = "km";
        Assert.True(e.Converting);
        Assert.Equal("m", e.UnitWas);
        Assert.Equal("5000", e.Amount); // no answer yet: only the name of the Unit changes

        e.Per = "100";
        e.Per = "1000"; // a corrected answer converts from the amounts as they were
        Assert.Equal(("5", "0.5"), (e.Amount, e.Step));

        e.Unit = "m"; // back to the old Unit: the amounts go back too
        Assert.Equal(("5000", "500", ""), (e.Amount, e.Step, e.Per));

        e.Unit = "km";
        e.Per = "0";
        Assert.Equal("A conversion must be greater than 0.", Assert.Throws<ArgumentException>(() => e.Save()).Message);
        e.Per = "1000";
        e.Save();

        var p = T.ProgressOn(run, Sat);
        Assert.Equal(("km", 5m, 2m, 0.5m), (p.Unit, p.Amount, p.Progress, p.Habit.Step));
    }
}
