namespace Habitan.Core.Tests;

public class ArchiveTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0));
    readonly MemoryOpLog log = new();
    readonly Tracker tracker;
    readonly Guid journal;

    public ArchiveTests()
    {
        tracker = new Tracker(clock, log);
        journal = tracker.CreateHabit(new NewHabit("Journal", 1, "time"));
    }

    static DateOnly Dec(int d) => new(2026, 12, d);
    void Day(int d) => clock.Now = new DateTime(2026, 12, d, 9, 0, 0);

    [Fact]
    public void Archiving_removes_a_habit_from_the_main_list_and_keeps_its_history()
    {
        tracker.LogCheckIn(journal);
        Day(2); tracker.LogCheckIn(journal);
        Day(3);

        tracker.Archive(journal);

        Assert.Empty(tracker.MainList());
        var a = Assert.Single(tracker.ArchivedHabits());
        Assert.Equal(("Journal", Dec(3), 2), (a.Habit.Name, a.Habit.Archived, a.CheckIns));
        Assert.Equal(PeriodState.Met, tracker.ProgressOn(journal, Dec(2)).State);
        Assert.Equal(3, tracker.HeatMap(journal).Count);
    }

    [Fact]
    public void Restoring_returns_it_with_all_its_history()
    {
        tracker.LogCheckIn(journal);
        tracker.Archive(journal);
        Day(5);

        tracker.Restore(journal);

        Assert.Empty(tracker.ArchivedHabits());
        var h = Assert.Single(tracker.MainList());
        Assert.Null(h.Habit.Archived);
        Assert.Equal(PeriodState.Met, tracker.ProgressOn(journal, Dec(1)).State);
    }

    [Fact]
    public void An_archived_streak_is_walked_only_up_to_the_archive_date()
    {
        tracker.LogCheckIn(journal);
        Day(2); tracker.LogCheckIn(journal);
        Day(3); tracker.LogCheckIn(journal);
        tracker.Archive(journal);
        Day(20);

        Assert.Equal(3, tracker.Streak(journal));
        Assert.Equal(Dec(3), tracker.HeatMap(journal)[^1].PeriodStart);
    }

    [Fact]
    public void Permanent_delete_removes_the_habit_and_its_data_for_good()
    {
        var checkIn = tracker.LogCheckIn(journal);
        var revive = new HabitUpserted(clock.Now, tracker.MainList().Single().Habit); // e.g. a late edit from another device
        tracker.Archive(journal);

        tracker.DeletePermanently(journal);
        log.Append(revive);

        var reloaded = new Tracker(clock, log);
        Assert.Empty(reloaded.ArchivedHabits());
        Assert.Empty(reloaded.MainList());
        Assert.Throws<KeyNotFoundException>(() => reloaded.CheckIns(journal, Dec(1)));
    }

    [Fact]
    public void Only_an_archived_habit_can_be_deleted_permanently() =>
        Assert.Throws<InvalidOperationException>(() => tracker.DeletePermanently(journal));
}
