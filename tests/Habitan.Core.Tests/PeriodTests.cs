namespace Habitan.Core.Tests;

public class PeriodTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 9, 8, 0, 0)); // Wednesday
    readonly Tracker tracker;

    public PeriodTests() => tracker = new Tracker(clock, new MemoryOpLog());

    void On(int y, int m, int d) => clock.Now = new DateTime(y, m, d, 12, 0, 0);

    [Fact]
    public void Weeks_start_on_monday_and_progress_sums_any_days_in_the_week()
    {
        var gym = tracker.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));
        tracker.LogCheckIn(gym);
        On(2026, 12, 12); tracker.LogCheckIn(gym);         // Saturday
        On(2026, 12, 13);                                   // Sunday, still the same week
        var week = tracker.MainList().Single();
        Assert.Equal((2m, PeriodState.InProgress), (week.Progress, week.State));
        Assert.Equal((new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13)), (week.PeriodStart, week.PeriodEnd));

        tracker.LogCheckIn(gym);
        Assert.Equal(PeriodState.Met, tracker.MainList().Single().State);

        On(2026, 12, 14);                                   // Monday: a new week
        var next = tracker.MainList().Single();
        Assert.Equal((0m, new DateOnly(2026, 12, 14)), (next.Progress, next.PeriodStart));
    }

    [Theory]
    [InlineData(2026, 2, 28, 2026, 2, 1)]
    [InlineData(2028, 2, 29, 2028, 2, 1)]  // leap year
    [InlineData(2026, 12, 31, 2026, 12, 1)]
    [InlineData(2026, 3, 1, 2026, 3, 1)]
    public void Months_are_calendar_months(int y, int m, int d, int sy, int sm, int sd)
    {
        On(y, m, d);
        var id = tracker.CreateHabit(new NewHabit("Review finances", 1, "time", Period: Period.Month));
        var p = tracker.ProgressOn(id, new DateOnly(y, m, d));
        Assert.Equal(new DateOnly(sy, sm, sd), p.PeriodStart);
        Assert.Equal(new DateOnly(sy, sm, 1).AddMonths(1).AddDays(-1), p.PeriodEnd);
    }

    [Fact]
    public void A_monthly_habit_counts_whenever_it_is_done_in_the_month()
    {
        On(2026, 1, 31);
        var id = tracker.CreateHabit(new NewHabit("Review finances", 1, "time", Period: Period.Month));
        tracker.LogCheckIn(id);
        On(2026, 2, 1);
        Assert.Equal(0m, tracker.MainList().Single().Progress);

        var january = tracker.ProgressOn(id, new DateOnly(2026, 1, 15));
        Assert.Equal((1m, PeriodState.Met), (january.Progress, january.State));
    }

    [Theory]
    [InlineData(Period.Day, "2026-03-01", "2026-02-28", "2026-02-28")]
    [InlineData(Period.Week, "2026-12-07", "2026-11-30", "2026-12-06")]
    [InlineData(Period.Week, "2026-01-01", "2025-12-22", "2025-12-28")] // across a year end
    [InlineData(Period.Month, "2026-03-31", "2026-02-01", "2026-02-28")]
    [InlineData(Period.Month, "2026-01-01", "2025-12-01", "2025-12-31")]
    public void The_period_before_a_period(Period period, string day, string prevStart, string prevEnd)
    {
        var id = tracker.CreateHabit(new NewHabit("x", 1, "time", Period: period));
        var p = tracker.ProgressOn(id, DateOnly.Parse(day));

        var before = tracker.ProgressOn(id, Periods.Previous(period, p.PeriodStart));

        Assert.Equal((DateOnly.Parse(prevStart), DateOnly.Parse(prevEnd)), (before.PeriodStart, before.PeriodEnd));
    }
}
