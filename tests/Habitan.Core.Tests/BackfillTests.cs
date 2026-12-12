namespace Habitan.Core.Tests;

public class BackfillTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 10, 9, 0, 0));
    readonly Tracker tracker;
    readonly Guid read;

    public BackfillTests()
    {
        tracker = new Tracker(clock, new MemoryOpLog());
        read = tracker.CreateHabit(new NewHabit("Read", 20, "pages", 5));
    }

    static DateOnly Dec(int d) => new(2026, 12, d);

    [Fact]
    public void The_main_list_shows_progress_for_the_period_containing_the_selected_day()
    {
        tracker.LogCheckIn(read, 20, on: Dec(9));

        Assert.Equal((20m, PeriodState.Met), (tracker.MainList(Dec(9)).Single().Progress, tracker.MainList(Dec(9)).Single().State));
        Assert.Equal(0m, tracker.MainList().Single().Progress);
    }

    [Fact]
    public void Check_ins_cannot_be_logged_in_the_future() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => tracker.LogCheckIn(read, on: Dec(11)));

    [Fact]
    public void Backfilling_before_creation_moves_the_start_back()
    {
        Assert.Equal(Dec(10), tracker.StartOf(read));

        tracker.LogCheckIn(read, 20, on: Dec(7));
        tracker.LogCheckIn(read, 20, on: Dec(8));

        Assert.Equal(Dec(7), tracker.StartOf(read));
        Assert.Equal((20m, PeriodState.Met), (tracker.ProgressOn(read, Dec(7)).Amount, tracker.ProgressOn(read, Dec(7)).State));
        Assert.Equal(2, tracker.Streak(read)); // the 9th is a single miss, today is still open
    }

    [Fact]
    public void Undo_on_a_selected_day_deletes_that_days_latest_check_in()
    {
        tracker.LogCheckIn(read, 5, on: Dec(8));
        tracker.LogCheckIn(read, 10, on: Dec(8));
        clock.Now = clock.Now.AddMinutes(1);
        tracker.LogCheckIn(read, 15);

        Assert.True(tracker.Undo(Dec(8)));

        Assert.Equal([5m], tracker.CheckIns(read, Dec(8)).Select(c => c.Amount));
        Assert.Equal(15m, tracker.ProgressOn(read, Dec(10)).Progress);
    }
}
