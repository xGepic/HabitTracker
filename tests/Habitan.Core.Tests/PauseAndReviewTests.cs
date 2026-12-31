namespace Habitan.Core.Tests;

public class PauseAndReviewTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0)); // a Saturday
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;
    static readonly DateOnly Sat = new(2026, 12, 12), Mon = new(2026, 12, 7);

    Guid Daily(string name, int backDays)
    {
        var id = T.CreateHabit(new NewHabit(name, 1, "time"));
        T.LogCheckIn(id, on: Sat.AddDays(-backDays)); // backfilled, so the Start is that day
        return id;
    }

    // ---- Pause ----

    [Fact]
    public void Paused_days_neither_add_to_nor_break_the_Streak()
    {
        var read = Daily("Read", 9);                                   // Thu 3 Dec
        foreach (var d in new[] { 8, 7, 6, 1 }) T.LogCheckIn(read, on: Sat.AddDays(-d)); // Met Thu-Sun 3-6, Fri 11
        Assert.Equal(1, T.Streak(read));                               // Mon-Thu 7-10 missed: reset
        T.Pause(read, Mon, Mon.AddDays(3));
        Assert.Equal(5, T.Streak(read));                               // 4 before + Fri, the paused days skipped
        Assert.Equal(PeriodState.Paused, T.ProgressOn(read, Mon).State);
    }

    [Fact]
    public void A_Met_Period_stays_Met_inside_a_Pause_and_Unpause_restores_the_misses()
    {
        var read = Daily("Read", 1);
        var p = T.Pause(read, Sat.AddDays(-1), Sat);
        Assert.Equal(PeriodState.Met, T.ProgressOn(read, Sat.AddDays(-1)).State);
        Assert.Empty(new TodayList(T).Open);                                   // today is paused: nothing to do

        T.Unpause(p);
        Assert.Equal(PeriodState.InProgress, T.ProgressOn(read, Sat).State);
        Assert.Single(new TodayList(T).Open);
    }

    [Fact]
    public void A_Pause_for_every_Habit_covers_ones_added_later_and_is_listed_for_each()
    {
        T.Pause(null, Sat, Sat.AddDays(7));
        var gym = T.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));
        Assert.Equal(PeriodState.Paused, T.ProgressOn(gym, Sat).State);
        Assert.Single(T.Pauses(gym));
    }

    [Fact]
    public void A_Pause_must_not_end_before_it_starts()
    {
        var read = Daily("Read", 0);
        Assert.Throws<ArgumentException>(() => T.Pause(read, Sat, Sat.AddDays(-1)));
    }

    [Fact]
    public void Deleting_a_Habit_removes_its_Pauses_from_the_log()
    {
        var read = Daily("Read", 0);
        T.Pause(read, Sat, Sat);
        T.Archive(read);
        T.DeletePermanently(read);
        Assert.DoesNotContain(log.Load(), o => o is PauseAdded);
    }

    [Fact]
    public void Paused_Periods_are_left_out_of_the_overall_heat_map()
    {
        Daily("Read", 1);
        var run = Daily("Run", 2);                                     // Thu only, so Fri is a miss
        T.Pause(run, Sat.AddDays(-1), Sat.AddDays(-1));
        var friday = T.OverallHeatMap(Period.Day, Sat.AddDays(-1))[0];
        Assert.Equal(1m, friday.Share);                                // Read Met, Run paused: 1 of 1
    }

    // ---- Review ----

    [Fact]
    public void The_week_counts_judged_Periods_names_the_best_and_weakest_and_averages_the_Mood()
    {
        var read = Daily("Read", 5);                                   // Mon 7
        foreach (var d in new[] { 4, 3, 2, 1 }) T.LogCheckIn(read, on: Sat.AddDays(-d)); // Mon-Fri all Met
        Daily("Run", 5);                                               // Mon only
        T.SetMood(Mon, Mood.Great);
        T.SetMood(Sat, Mood.Okay);

        var r = T.Review(Sat);
        Assert.Equal(Mon, r.Start);
        Assert.Equal((6, 10), (r.Met, r.Judged));                     // Read 5 of 5, Run 1 of 5; Saturday not ended yet
        Assert.Equal("Read", r.Best!.Habit.Name);
        Assert.Equal(("Run", 1, 5), (r.Weakest!.Habit.Name, r.Weakest.Met, r.Weakest.Judged));
        Assert.Equal(4.0, r.Mood);
    }

    [Fact]
    public void A_week_where_everything_was_Met_has_no_weakest()
    {
        Daily("Read", 0);
        Daily("Run", 0);
        var r = T.Review(Sat);
        Assert.Equal((2, 2), (r.Met, r.Judged));
        Assert.Null(r.Weakest);
        Assert.Null(r.Mood);
    }

    [Fact]
    public void Mood_by_weekday_starts_on_Monday_and_averages_each_day()
    {
        T.SetMood(Mon, Mood.Bad);
        T.SetMood(Mon.AddDays(-7), Mood.Okay);
        T.SetMood(Sat, Mood.Great);
        var days = T.MoodByWeekday();
        Assert.Equal(DayOfWeek.Monday, days[0].Day);
        Assert.Equal(DayOfWeek.Sunday, days[6].Day);
        Assert.Equal((2.5, 2), (days[0].Average, days[0].Days));
        Assert.Equal(5.0, days[5].Average);
        Assert.Null(days[1].Average);
    }

    // ---- the per-Habit cache ----

    [Fact]
    public void Cached_histories_follow_changes_and_the_date()
    {
        var read = Daily("Read", 0);
        Assert.Equal(1, T.Streak(read));
        clock.Now = clock.Now.AddDays(2);                              // Sunday unmet, Monday in progress
        Assert.Equal(PeriodState.Unmet, T.ProgressOn(read, Sat.AddDays(1)).State);
        T.LogCheckIn(read);
        Assert.Equal(2, T.Streak(read));                               // one miss is forgiven
    }
}
