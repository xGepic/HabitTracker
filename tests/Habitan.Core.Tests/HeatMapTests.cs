namespace Habitan.Core.Tests;

public class HeatMapTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0));
    readonly Tracker tracker;

    public HeatMapTests() => tracker = new Tracker(clock, new MemoryOpLog());

    static DateOnly Dec(int d) => new(2026, 12, d);
    void Today(int d) => clock.Now = new DateTime(2026, 12, d, 9, 0, 0);

    [Fact]
    public void Build_cells_are_progress_over_the_goal_capped_at_one_from_the_start_to_today()
    {
        var water = tracker.CreateHabit(new NewHabit("Water", 2, "L"));
        tracker.LogCheckIn(water, 1);
        Today(2); tracker.LogCheckIn(water, 3);
        Today(4); tracker.LogCheckIn(water, 0.5m);

        var cells = tracker.HeatMap(water);

        Assert.Equal([Dec(1), Dec(2), Dec(3), Dec(4)], cells.Select(c => c.PeriodStart));
        Assert.Equal([0.5m, 1m, 0m, 0.25m], cells.Select(c => c.Intensity));
        Assert.Equal([false, false, false, true], cells.Select(c => c.Current));
    }

    [Fact]
    public void Each_cell_uses_the_goal_in_force_for_its_period()
    {
        var water = tracker.CreateHabit(new NewHabit("Water", 4, "L"));
        tracker.LogCheckIn(water, 2);
        Today(2);
        tracker.EditHabit(water, new NewHabit("Water", 2, "L"));
        tracker.LogCheckIn(water, 2);

        Assert.Equal([0.5m, 1m], tracker.HeatMap(water).Select(c => c.Intensity));
    }

    [Fact]
    public void Break_cells_show_within_or_over_the_limit()
    {
        var coffee = tracker.CreateHabit(new NewHabit("Coffee", 1, "coffees", Direction: Direction.Break));
        Today(2); tracker.LogCheckIn(coffee); tracker.LogCheckIn(coffee);
        Today(3); tracker.LogCheckIn(coffee);

        Assert.Equal([false, true, false], tracker.HeatMap(coffee).Select(c => c.Over));
    }

    [Fact]
    public void Weekly_cells_start_at_the_week_of_the_start_including_backfill()
    {
        Today(10);
        var gym = tracker.CreateHabit(new NewHabit("Gym", 2, "times", Period: Period.Week));
        tracker.LogCheckIn(gym, on: Dec(2));

        var cells = tracker.HeatMap(gym);

        Assert.Equal([new DateOnly(2026, 11, 30), Dec(7)], cells.Select(c => c.PeriodStart));
        Assert.Equal([0.5m, 0m], cells.Select(c => c.Intensity));
    }

    [Fact]
    public void The_mini_heat_map_is_the_12_most_recent_periods()
    {
        var water = tracker.CreateHabit(new NewHabit("Water", 1, "L"));
        Today(20);

        var mini = tracker.MiniHeatMap(water);

        Assert.Equal(12, mini.Count);
        Assert.Equal((Dec(9), Dec(20)), (mini[0].PeriodStart, mini[^1].PeriodStart));
    }

    [Fact]
    public void A_monthly_mini_heat_map_stays_within_12_weeks()
    {
        clock.Now = new DateTime(2026, 1, 5, 9, 0, 0);
        var save = tracker.CreateHabit(new NewHabit("Save", 100, "€", Period: Period.Month));
        clock.Now = new DateTime(2026, 12, 20, 9, 0, 0);

        Assert.Equal([10, 11, 12], tracker.MiniHeatMap(save).Select(c => c.PeriodStart.Month));
    }
}
