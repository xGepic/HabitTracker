namespace Habitan.Core.Tests;

public class StreakTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0)); // Tuesday
    readonly Tracker tracker;

    public StreakTests() => tracker = new Tracker(clock, new MemoryOpLog());

    void On(int y, int m, int d) => clock.Now = new DateTime(y, m, d, 9, 0, 0);
    void Day(int d) => On(2026, 12, d);

    /// <summary>Walks December day by day from the 1st, logging on the days in <paramref name="done"/>, and ends on <paramref name="today"/>.</summary>
    int DailyStreak(Guid id, int today, params int[] done)
    {
        for (var d = 1; d <= today; d++)
        {
            Day(d);
            if (done.Contains(d)) tracker.LogCheckIn(id);
        }
        return tracker.Streak(id);
    }

    Guid Meditate() => tracker.CreateHabit(new NewHabit("Meditate", 1, "time"));

    [Fact]
    public void Met_days_add_up_and_the_current_day_is_never_a_miss() =>
        Assert.Equal(3, DailyStreak(Meditate(), today: 4, 1, 2, 3));

    [Fact]
    public void The_current_day_counts_once_it_is_met() =>
        Assert.Equal(4, DailyStreak(Meditate(), today: 4, 1, 2, 3, 4));

    [Fact]
    public void One_miss_leaves_the_streak_intact_without_adding_to_it() =>
        Assert.Equal(3, DailyStreak(Meditate(), today: 5, 1, 2, 4));

    [Fact]
    public void Two_misses_in_a_row_reset_the_streak() =>
        Assert.Equal(1, DailyStreak(Meditate(), today: 6, 1, 2, 5));

    [Fact]
    public void Separate_single_misses_never_reset_it() =>
        Assert.Equal(4, DailyStreak(Meditate(), today: 7, 1, 3, 5, 7));

    [Fact]
    public void A_new_habit_has_no_streak() =>
        Assert.Equal(0, DailyStreak(Meditate(), today: 1));

    [Fact]
    public void The_start_period_counts_if_met_but_is_never_a_miss()
    {
        Day(5); // Saturday
        var gym = tracker.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));
        Day(13); Assert.Equal(0, tracker.Streak(gym));              // start week unmet: no miss
        Day(14); tracker.LogCheckIn(gym); tracker.LogCheckIn(gym); tracker.LogCheckIn(gym);
        Day(21); Assert.Equal(1, tracker.Streak(gym));              // week of the 14th Met
        Day(28); Assert.Equal(1, tracker.Streak(gym));              // week of the 21st missed once
        On(2027, 1, 4); Assert.Equal(0, tracker.Streak(gym));       // and again: reset
    }

    static DateOnly Dec2() => new(2026, 12, 2);

    [Theory]
    [InlineData(Period.Week)]
    [InlineData(Period.Month)]
    public void The_current_week_or_month_is_never_a_miss(Period period)
    {
        var id = tracker.CreateHabit(new NewHabit("x", 1, "time", Period: period));
        tracker.LogCheckIn(id);
        clock.Now = Periods.Next(period, Periods.Next(period, Dec2())).ToDateTime(new TimeOnly(9, 0)); // two Periods on: one ended miss, one open
        Assert.Equal(1, tracker.Streak(id));
    }

    [Fact]
    public void An_unmet_start_month_is_not_a_miss()
    {
        On(2026, 1, 30);
        var id = tracker.CreateHabit(new NewHabit("Review finances", 1, "time", Period: Period.Month));
        On(2026, 2, 10); tracker.LogCheckIn(id);       // January unmet (Start), February Met
        On(2026, 4, 1);                                // March missed once
        Assert.Equal(1, tracker.Streak(id));
    }

    [Fact]
    public void Monthly_streaks_count_months()
    {
        On(2026, 1, 15);
        var finances = tracker.CreateHabit(new NewHabit("Review finances", 1, "time", Period: Period.Month));
        tracker.LogCheckIn(finances);                                // January Met
        On(2026, 4, 30); tracker.LogCheckIn(finances);               // February and March missed: reset; April Met
        On(2026, 5, 31); tracker.LogCheckIn(finances);               // May Met
        On(2026, 7, 1);                                              // June missed once
        Assert.Equal(2, tracker.Streak(finances));
    }

    [Fact]
    public void Break_periods_count_when_they_end_within_the_limit()
    {
        var coffee = tracker.CreateHabit(new NewHabit("Coffee", 1, "coffees", Direction: Direction.Break));
        Day(2); tracker.LogCheckIn(coffee); tracker.LogCheckIn(coffee); // over
        Day(4);                                                         // 1st and 3rd Met with no Check-ins
        Assert.Equal(2, tracker.Streak(coffee));
    }

    [Fact]
    public void The_current_break_period_does_not_count_while_on_track()
    {
        var coffee = tracker.CreateHabit(new NewHabit("Coffee", 1, "coffees", Direction: Direction.Break));
        Assert.Equal(0, tracker.Streak(coffee));
        Day(2);
        Assert.Equal(1, tracker.Streak(coffee));
    }

    [Fact]
    public void Two_break_periods_over_the_limit_in_a_row_reset_it()
    {
        var smoke = tracker.CreateHabit(new NewHabit("No cigarettes", 0, "cigarettes", Direction: Direction.Break));
        Day(3); tracker.LogCheckIn(smoke);
        Day(4); tracker.LogCheckIn(smoke);
        Day(6);
        Assert.Equal(1, tracker.Streak(smoke)); // 1st, 2nd Met; 3rd and 4th over: reset; 5th Met
    }
}
