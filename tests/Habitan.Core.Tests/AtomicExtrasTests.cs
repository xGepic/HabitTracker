namespace Habitan.Core.Tests;

/// <summary>Tickets 48-56: Bad days, Stretch, kintsugi seams, timers, Challenges and graduation.</summary>
public class AtomicExtrasTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0)); // Tuesday
    readonly MemoryOpLog log = new();
    readonly Tracker tracker;

    public AtomicExtrasTests() => tracker = new Tracker(clock, log);

    void Day(int d) => clock.Now = new DateTime(2026, 12, d, 9, 0, 0);

    Guid Water(decimal? small = null, decimal? stretch = null, DateOnly? ends = null) =>
        tracker.CreateHabit(new NewHabit("Water", 2, "L", 0.5m, Small: small, Stretch: stretch, Ends: ends));

    // ---- 48: Bad day ----

    [Fact]
    public void On_a_bad_day_the_two_minute_version_meets_a_daily_goal()
    {
        var water = Water(small: 0.5m);
        tracker.SetBadDay(tracker.Today, true);
        tracker.LogCheckIn(water);
        var p = tracker.ProgressOn(water, tracker.Today);
        Assert.Equal((PeriodState.Met, 0.5m, true), (p.State, p.Amount, p.Eased));
        Assert.True(tracker.HeatMap(water)[^1].Eased);
    }

    [Fact]
    public void A_bad_day_leaves_habits_without_a_two_minute_version_and_ordinary_days_alone()
    {
        var plain = Water();
        var small = Water(small: 0.5m);
        tracker.SetBadDay(tracker.Today, true);
        Assert.Equal(2, tracker.ProgressOn(plain, tracker.Today).Amount);
        Day(2);
        Assert.Equal(2, tracker.ProgressOn(small, tracker.Today).Amount);
        tracker.SetBadDay(new DateOnly(2026, 12, 1), false);
        Assert.False(tracker.IsBadDay(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Editing_on_a_bad_day_adds_no_goal_version()
    {
        var water = Water(small: 0.5m);
        tracker.SetBadDay(tracker.Today, true);
        tracker.EditHabit(water, new NewHabit("Water", 2, "L", 0.5m, Small: 0.5m, Cue: "at 7:00"));
        Assert.Single(log.Load().OfType<GoalVersionAdded>());
    }

    [Fact]
    public void A_two_minute_version_must_be_smaller_than_the_goal() =>
        Assert.Throws<ArgumentException>(() => Water(small: 2));

    // ---- 49: Implementation intention ----

    [Fact]
    public void When_and_where_are_kept_trimmed_and_blank_ones_dropped()
    {
        var id = tracker.CreateHabit(new NewHabit("Read", 1, "time", Cue: " after dinner ", Place: "  "));
        var h = tracker.MainList().Single(p => p.Id == id).Habit;
        Assert.Equal(("after dinner", null), (h.Cue, h.Place));
    }

    // ---- 50: Kintsugi ----

    [Fact]
    public void A_met_day_after_a_single_miss_is_mended_but_not_after_two()
    {
        var read = tracker.CreateHabit(new NewHabit("Read", 1, "time"));
        foreach (var d in new[] { 1, 2, 4, 7 }) { Day(d); tracker.LogCheckIn(read); }
        Day(8);
        var mended = tracker.HeatMap(read).Where(c => c.Mended).Select(c => c.PeriodStart.Day);
        Assert.Equal([4], mended); // the 3rd missed once; the 5th and 6th twice, so the 7th starts afresh
        Day(4);
        Assert.True(tracker.ProgressOn(read, tracker.Today).Mended);
    }

    // ---- 53: Stretch ----

    [Fact]
    public void Reaching_the_stretch_turns_the_period_gold_and_the_goal_still_meets_it()
    {
        var water = Water(stretch: 3);
        tracker.LogCheckIn(water, 2);
        var p = tracker.ProgressOn(water, tracker.Today);
        Assert.Equal((PeriodState.Met, false), (p.State, p.Stretched));
        tracker.LogCheckIn(water, 1);
        Assert.True(tracker.ProgressOn(water, tracker.Today).Stretched);
        Assert.True(tracker.HeatMap(water)[^1].Stretched);
    }

    [Fact]
    public void A_changed_stretch_is_a_new_goal_version_and_must_exceed_the_goal()
    {
        var water = Water(stretch: 3);
        tracker.EditHabit(water, new NewHabit("Water", 2, "L", 0.5m, Stretch: 4));
        Assert.Equal(4, tracker.ProgressOn(water, tracker.Today).Stretch);
        Assert.Throws<ArgumentException>(() => tracker.EditHabit(water, new NewHabit("Water", 2, "L", 0.5m, Stretch: 2)));
    }

    // ---- 54: Timer ----

    [Theory]
    [InlineData(10, 1)]   // under a minute still logs one
    [InlineData(89, 1)]
    [InlineData(90, 2)]
    [InlineData(1500, 25)]
    public void A_timer_logs_whole_minutes(int seconds, int minutes) =>
        Assert.Equal(minutes, TodayList.TimerMinutes(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void A_timer_habit_with_a_goal_of_one_is_not_a_checkbox()
    {
        var id = tracker.CreateHabit(new NewHabit("Meditate", 1, "min", Timer: true));
        Assert.False(tracker.ProgressOn(id, tracker.Today).IsCheckbox);
    }

    // ---- 55: Challenges ----

    [Fact]
    public void A_finished_challenge_leaves_today_with_its_result_and_can_keep_going()
    {
        var water = Water(ends: new DateOnly(2026, 12, 3));
        foreach (var d in new[] { 1, 3 }) { Day(d); tracker.LogCheckIn(water, 2); }
        Day(3);
        Assert.Contains(tracker.MainList(), p => p.Id == water);
        Day(4);
        Assert.DoesNotContain(tracker.MainList(), p => p.Id == water);
        var result = Assert.Single(tracker.FinishedChallenges());
        Assert.Equal((2, 3), (result.Met, result.Judged));
        Day(10); // days after the end are never judged
        Assert.Equal(3, tracker.FinishedChallenges().Single().Judged);
        tracker.KeepGoing(water);
        Assert.Empty(tracker.FinishedChallenges());
        Assert.Contains(tracker.MainList(), p => p.Id == water);
    }

    [Fact]
    public void A_challenge_counts_its_periods_from_the_start()
    {
        var water = Water(ends: new DateOnly(2026, 12, 30));
        Day(12);
        Assert.Equal((12, 30), tracker.ChallengeProgress(water));
        Day(5);
        var gym = tracker.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week, Ends: new DateOnly(2027, 1, 24)));
        Day(16);
        Assert.Equal((3, 8), tracker.ChallengeProgress(gym)); // weeks of 30 Nov, 7 Dec, 14 Dec ... 18 Jan
        Assert.Null(tracker.ChallengeProgress(Water()));
    }

    [Fact]
    public void A_challenge_cannot_end_before_the_habit_began() =>
        Assert.Throws<ArgumentException>(() => Water(ends: new DateOnly(2026, 11, 30)));

    // ---- 56: Graduation ----

    [Fact]
    public void After_66_days_at_90_percent_a_habit_can_graduate_into_the_hall_of_fame()
    {
        var read = tracker.CreateHabit(new NewHabit("Read", 1, "time"));
        var start = new DateOnly(2026, 12, 1);
        for (var d = 0; d < 66; d++)
        {
            clock.Now = start.AddDays(d).ToDateTime(new TimeOnly(9, 0));
            if (d % 15 != 7) tracker.LogCheckIn(read); // 4 single misses in 66 days: 94%
        }
        Assert.False(tracker.CanGraduate(read)); // day 65: not yet 66 days
        clock.Now = clock.Now.AddDays(1);
        Assert.True(tracker.CanGraduate(read));
        tracker.Graduate(read);
        Assert.True(tracker.ArchivedHabits().Single().Habit.Graduated);
        tracker.Restore(read);
        Assert.False(tracker.MainList().Single().Habit.Graduated);
    }

    [Fact]
    public void Below_90_percent_a_habit_does_not_graduate()
    {
        var read = tracker.CreateHabit(new NewHabit("Read", 1, "time"));
        var start = new DateOnly(2026, 12, 1);
        for (var d = 0; d < 70; d++)
        {
            clock.Now = start.AddDays(d).ToDateTime(new TimeOnly(9, 0));
            if (d % 5 != 0) tracker.LogCheckIn(read); // 80%
        }
        Assert.False(tracker.CanGraduate(read));
    }

    [Fact]
    public void New_fields_survive_the_sqlite_log()
    {
        var path = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid():N}.db");
        try
        {
            var stored = new Tracker(clock, new SqliteOpLog(path));
            var id = stored.CreateHabit(new NewHabit("Water", 2, "L", 0.5m, Place: "kitchen", Small: 0.5m, Stretch: 3, Timer: true, Ends: new DateOnly(2026, 12, 31)));
            stored.SetBadDay(stored.Today, true);
            var again = new Tracker(clock, new SqliteOpLog(path)).ProgressOn(id, stored.Today);
            Assert.Equal(("kitchen", 0.5m, true, new DateOnly(2026, 12, 31), 3m, true),
                (again.Habit.Place, again.Habit.Small, again.Habit.Timer, again.Habit.Ends, again.Stretch!.Value, again.Eased));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
    }
}
