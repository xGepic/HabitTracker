namespace Habitan.Core.Tests;

public class TrackerTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly Tracker tracker;

    public TrackerTests() => tracker = new Tracker(clock, new MemoryOpLog());

    [Fact]
    public void New_daily_build_habit_appears_on_the_main_list_with_no_progress()
    {
        tracker.CreateHabit(new NewHabit("Drink water", 2, "L", Step: 0.25m));

        var h = Assert.Single(tracker.MainList());
        Assert.Equal("Drink water", h.Name);
        Assert.Equal(2, h.Amount);
        Assert.Equal("L", h.Unit);
        Assert.Equal(0, h.Progress);
        Assert.Equal(PeriodState.InProgress, h.State);
    }

    [Fact]
    public void Tapping_adds_one_step_and_the_period_is_met_once_progress_reaches_the_goal()
    {
        var id = tracker.CreateHabit(new NewHabit("Drink water", 0.5m, "L", Step: 0.25m));

        tracker.LogCheckIn(id);
        Assert.Equal((0.25m, PeriodState.InProgress), State(id));

        tracker.LogCheckIn(id);
        Assert.Equal((0.5m, PeriodState.Met), State(id));

        tracker.LogCheckIn(id);
        Assert.Equal((0.75m, PeriodState.Met), State(id));
    }

    [Fact]
    public void A_check_in_at_00_30_counts_for_the_new_day()
    {
        clock.Now = new DateTime(2026, 12, 12, 23, 50, 0);
        var id = tracker.CreateHabit(new NewHabit("Meditate", 1, "time"));
        tracker.LogCheckIn(id);
        Assert.Equal((1m, PeriodState.Met), State(id));

        clock.Now = new DateTime(2026, 12, 13, 0, 30, 0);
        Assert.Equal((0m, PeriodState.InProgress), State(id));
        tracker.LogCheckIn(id);
        Assert.Equal((1m, PeriodState.Met), State(id));
        Assert.Equal(new DateOnly(2026, 12, 13), tracker.MainList().Single().PeriodStart);
    }

    [Fact]
    public void Data_and_operations_survive_a_restart_through_sqlite()
    {
        var file = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid()}.db");
        try
        {
            var first = new Tracker(clock, new SqliteOpLog(file));
            var id = first.CreateHabit(new NewHabit("Read", 20, "pages", Step: 5));
            first.LogCheckIn(id);
            first.LogCheckIn(id, 3, "on the bus");

            var log = new SqliteOpLog(file);
            Assert.Equal(4, log.Load().Count()); // habit, goal, two Check-ins
            var h = Assert.Single(new Tracker(clock, log).MainList());
            Assert.Equal(("Read", 8m), (h.Name, h.Progress));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData(" ", 1, 1, Direction.Build)]
    [InlineData("Read", 0, 1, Direction.Build)]   // a Goal of 0 is always Met
    [InlineData("Coffee", -1, 1, Direction.Break)]
    [InlineData("Read", 1, 0, Direction.Build)]
    public void A_habit_needs_a_name_a_sensible_goal_or_limit_and_a_positive_step(string name, decimal amount, decimal step, Direction dir)
    {
        Assert.Throws<ArgumentException>(() => tracker.CreateHabit(new NewHabit(name, amount, "x", step, dir)));
        Assert.Empty(tracker.MainList());
    }

    [Fact]
    public void A_break_habit_may_have_a_limit_of_zero()
    {
        tracker.CreateHabit(new NewHabit("No cigarettes", 0, "cigarettes", Direction: Direction.Break));
        Assert.Single(tracker.MainList());
    }

    (decimal, PeriodState) State(Guid id)
    {
        var h = tracker.MainList().Single(x => x.Id == id);
        return (h.Progress, h.State);
    }
}
