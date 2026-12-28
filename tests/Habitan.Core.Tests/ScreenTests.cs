namespace Habitan.Core.Tests;

public class ScreenTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;
    static readonly DateOnly Sat = new(2026, 12, 12);

    // ---- bell ----

    [Fact]
    public void The_bell_counts_open_Habits_and_a_missing_Mood()
    {
        T.CreateHabit(new NewHabit("Read", 1, "time"));
        Assert.Equal(2, T.OpenToday());
        T.SetMood(Sat, Mood.Good);
        Assert.Equal(1, T.OpenToday());
    }

    // ---- Today ----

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
}
