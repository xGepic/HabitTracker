namespace Habitan.Core.Tests;

public class StatsAndMilestoneTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0)); // a Saturday
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;
    static readonly DateOnly Sat = new(2026, 12, 12);

    Guid Daily(string name, params int[] metDaysBack)
    {
        var id = T.CreateHabit(new NewHabit(name, 1, "time", GroupId: null));
        foreach (var d in metDaysBack) T.LogCheckIn(id, on: Sat.AddDays(-d));
        return id;
    }

    // ---- ticket 42 ----

    [Fact]
    public void The_best_Streak_remembers_the_longest_run_after_a_reset()
    {
        var read = Daily("Read", 9, 8, 7, 6, 2, 1); // 4 Met, 3 missed (reset), 2 Met
        var stats = T.Stats(read);
        Assert.Equal(2, stats.Streak);
        Assert.Equal(4, stats.BestStreak);
    }

    [Fact]
    public void Totals_count_every_Check_in_and_compare_this_month_with_last()
    {
        var water = T.CreateHabit(new NewHabit("Water", 8, "glasses"));
        T.LogCheckIn(water, 2, on: new DateOnly(2026, 11, 30));
        T.LogCheckIn(water, 1, on: new DateOnly(2026, 12, 1));
        T.LogCheckIn(water, 3);
        T.LogCheckIn(water, 5, on: new DateOnly(2026, 10, 31));

        var stats = T.Stats(water);
        Assert.Equal(4, stats.CheckIns);
        Assert.Equal(11, stats.Total);
        Assert.Equal(4, stats.ThisMonth);
        Assert.Equal(2, stats.LastMonth);
    }

    // ---- ticket 44 ----

    [Fact]
    public void Logging_the_seventh_Period_in_a_row_is_a_milestone_once()
    {
        var read = Daily("Read", 6, 5, 4, 3, 2, 1);
        var list = new TodayList(T);

        list.Log(list.Rows.Single(r => r.Id == read), null, null);
        Assert.Equal(7, list.Milestone);

        list.Log(list.Rows.Single(r => r.Id == read), null, null); // already Met: the Streak stays 7
        Assert.Null(list.Milestone);
    }

    [Fact]
    public void Checking_off_from_the_bell_reaches_a_milestone_too()
    {
        var read = Daily("Read", 6, 5, 4, 3, 2, 1);
        Assert.Equal(7, Milestones.Log(T, read));
        Assert.Null(Milestones.Log(T, read));
    }

    [Fact]
    public void An_ordinary_log_is_no_milestone()
    {
        var read = Daily("Read", 2, 1);
        var list = new TodayList(T);
        list.Log(list.Rows.Single(r => r.Id == read), null, null);
        Assert.Null(list.Milestone);
    }

    // ---- ticket 45 ----

    [Fact]
    public void A_Habit_can_be_moved_into_another_Group_at_a_place()
    {
        var morning = T.CreateGroup("Morning");
        var evening = T.CreateGroup("Evening");
        var water = T.CreateHabit(new NewHabit("Water", 1, "time", GroupId: morning));
        T.CreateHabit(new NewHabit("Stretch", 1, "time", GroupId: morning));
        T.CreateHabit(new NewHabit("Read", 1, "time", GroupId: evening));
        T.CreateHabit(new NewHabit("Floss", 1, "time", GroupId: evening));

        T.MoveHabit(water, evening, 1);
        Assert.Equal(["Stretch", "Read", "Water", "Floss"], T.MainList().Select(p => p.Name));
        Assert.Equal(evening, T.MainList()[2].Habit.GroupId);

        T.MoveHabit(water, null, 0);
        Assert.Equal(["Water", "Stretch", "Read", "Floss"], T.MainList().Select(p => p.Name));
        Assert.Throws<ArgumentException>(() => T.MoveHabit(water, Guid.NewGuid(), 0));
    }
}
