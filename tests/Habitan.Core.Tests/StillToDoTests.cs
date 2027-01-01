namespace Habitan.Core.Tests;

public class StillToDoTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;

    [Fact]
    public void Lists_Build_Habits_not_yet_Met_in_their_current_Period_daily_first()
    {
        var gym = T.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));
        var water = T.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        var read = T.CreateHabit(new NewHabit("Read", 1, "time"));
        T.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break)); // nothing to do for a Break Habit
        var bed = T.CreateHabit(new NewHabit("Make bed", 1, "time"));
        T.LogCheckIn(read);                         // Met: done
        T.LogCheckIn(water, 0.5m);                  // started, not Met
        T.LogCheckIn(gym);                          // 1 of 3 this week
        T.Archive(bed);                             // archived: not listed

        var open = new TodayList(T).Open;
        Assert.Equal(["Water", "Gym"], open.Select(p => p.Habit.Name));
        Assert.Equal(0.5m, open[0].Progress);
    }

    [Fact]
    public void Done_is_the_average_fill_of_what_is_to_do_and_1_only_when_all_is_Met()
    {
        Assert.Null(new TodayList(T).Done);         // no Habits: nothing to show
        var gym = T.CreateHabit(new NewHabit("Gym", 2, "times", Period: Period.Week));
        var water = T.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        T.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break)); // not a to-do
        var read = T.CreateHabit(new NewHabit("Read", 1, "time"));
        T.Pause(read, T.Today, T.Today);   // not due
        T.LogCheckIn(water, 3);                     // over its Goal: counts as full, not more
        T.LogCheckIn(gym);                          // 1 of 2

        Assert.Equal(0.75m, new TodayList(T).Done);
        T.LogCheckIn(gym);
        Assert.Equal(1, new TodayList(T).Done);
    }
}
