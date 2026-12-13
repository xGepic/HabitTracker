namespace Habitan.Core.Tests;

public class CheckInTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 7, 40, 0));
    readonly MemoryOpLog log = new();
    readonly Tracker tracker;
    readonly Guid water;

    public CheckInTests()
    {
        tracker = new Tracker(clock, log);
        water = tracker.CreateHabit(new NewHabit("Drink water", 2, "L", Step: 0.25m));
    }

    decimal Progress => tracker.MainList().Single().Progress;
    void At(int h, int m) => clock.Now = new DateTime(2026, 12, 12, h, m, 0);

    [Fact]
    public void Several_check_ins_with_any_amount_add_up_in_one_period()
    {
        tracker.LogCheckIn(water, 1m, "with breakfast");
        At(10, 15); tracker.LogCheckIn(water, 0.5m);
        At(13, 2); tracker.LogCheckIn(water);

        Assert.Equal(1.75m, Progress);
        var list = tracker.CheckIns(water, new DateOnly(2026, 12, 12));
        Assert.Equal([1m, 0.5m, 0.25m], list.Select(c => c.Amount));
        Assert.Equal("with breakfast", list[0].Note);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void An_amount_must_be_greater_than_zero(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => tracker.LogCheckIn(water, amount));
        Assert.Equal(0m, Progress);
    }

    [Fact]
    public void Undo_deletes_the_most_recent_check_in()
    {
        var read = tracker.CreateHabit(new NewHabit("Read", 20, "pages", Step: 5));
        tracker.LogCheckIn(water, 1m);
        At(8, 0); tracker.LogCheckIn(read);
        At(9, 0); tracker.LogCheckIn(water, 0.5m);

        Assert.True(tracker.Undo());
        Assert.Equal(1m, tracker.ProgressOn(water, new DateOnly(2026, 12, 12)).Progress);
        Assert.True(tracker.Undo());
        Assert.Equal(0m, tracker.ProgressOn(read, new DateOnly(2026, 12, 12)).Progress);
        Assert.True(tracker.Undo());
        Assert.False(tracker.Undo());
        Assert.Equal(0m, tracker.ProgressOn(water, new DateOnly(2026, 12, 12)).Progress);
    }

    [Fact]
    public void Any_check_in_can_be_deleted_and_the_delete_is_kept_as_a_tombstone()
    {
        var first = tracker.LogCheckIn(water, 1m);
        At(9, 0); tracker.LogCheckIn(water, 0.5m);

        tracker.DeleteCheckIn(first);

        Assert.Equal(0.5m, Progress);
        Assert.Contains(log.Load(), op => op is CheckInDeleted d && d.CheckInId == first);
        Assert.DoesNotContain(log.Load(), op => op is CheckInAdded a && a.CheckIn.Id == first); // its data is gone, only the tombstone stays
        Assert.Equal(0.5m, new Tracker(clock, log).MainList().Single().Progress); // replay keeps it deleted
    }
}
