namespace Habitan.Core.Tests;

public class OverallHeatMapTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0));
    readonly Tracker tracker;

    public OverallHeatMapTests() => tracker = new Tracker(clock, new MemoryOpLog());

    static DateOnly Dec(int d) => new(2026, 12, d);
    void Day(int d) => clock.Now = new DateTime(2026, 12, d, 9, 0, 0);
    Guid Daily(string name) => tracker.CreateHabit(new NewHabit(name, 1, "time"));
    decimal?[] Shares(Period p = Period.Day, int from = 1) => tracker.OverallHeatMap(p, Dec(from)).Select(c => c.Share).ToArray();

    [Fact]
    public void A_cell_is_the_share_of_eligible_habits_with_that_period_that_were_met()
    {
        var a = Daily("A"); var b = Daily("B");
        tracker.CreateHabit(new NewHabit("Weekly", 1, "time", Period: Period.Week)); // not on the daily map
        tracker.LogCheckIn(a); tracker.LogCheckIn(b);
        Day(2); tracker.LogCheckIn(a);
        Day(3);

        Assert.Equal([1m, 0.5m, 0m], Shares());
        Assert.Equal([false, false, true], tracker.OverallHeatMap(Period.Day, Dec(1)).Select(c => c.Current));
    }

    [Fact]
    public void A_habit_is_eligible_from_its_start_including_backfill()
    {
        Daily("A");
        Day(3);
        var late = Daily("Late");
        tracker.LogCheckIn(late);

        Assert.Equal([0m, 0m, 0.5m], Shares());

        tracker.LogCheckIn(late, on: Dec(2)); // backfill moves its Start to the 2nd
        Assert.Equal([0m, 0.5m, 0.5m], Shares());
    }

    [Fact]
    public void Archived_habits_count_before_they_were_archived_and_not_after()
    {
        var a = Daily("A"); Daily("B");
        tracker.LogCheckIn(a);
        Day(2); tracker.LogCheckIn(a); tracker.Archive(a);
        Day(4);

        Assert.Equal([0.5m, 0.5m, 0m, 0m], Shares()); // A counts up to the 2nd, the day it was archived
    }

    [Fact]
    public void Permanently_deleted_habits_are_excluded_everywhere()
    {
        var a = Daily("A"); Daily("B");
        tracker.LogCheckIn(a);
        tracker.Archive(a);
        tracker.DeletePermanently(a);
        Day(2);

        Assert.Equal([0m, 0m], Shares());
    }

    [Fact]
    public void In_the_current_period_break_habits_on_track_count_as_met()
    {
        tracker.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break));
        Daily("Read");

        Assert.Equal([0.5m], Shares());
    }

    [Fact]
    public void A_period_with_no_eligible_habits_is_empty_not_zero()
    {
        Day(10);
        tracker.CreateHabit(new NewHabit("Gym", 1, "time", Period: Period.Week));

        var weeks = tracker.OverallHeatMap(Period.Week, new DateOnly(2026, 11, 30));
        Assert.Equal([null, 0m], weeks.Select(c => c.Share));
        Assert.Equal([new DateOnly(2026, 11, 30), Dec(7)], weeks.Select(c => c.PeriodStart));
    }
}
