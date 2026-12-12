namespace Habitan.Core.Tests;

public class BreakHabitTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 10, 8, 0, 0));
    readonly Tracker tracker;

    public BreakHabitTests() => tracker = new Tracker(clock, new MemoryOpLog());

    Guid Coffee() => tracker.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break));
    PeriodState StateOn(Guid id, int day) => tracker.ProgressOn(id, new DateOnly(2026, 12, day)).State;
    void Today(int day) => clock.Now = new DateTime(2026, 12, day, 12, 0, 0);

    [Fact]
    public void The_current_period_is_on_track_within_the_limit_and_unmet_once_over_it()
    {
        var coffee = Coffee();
        var now = tracker.MainList().Single();
        Assert.Equal((PeriodState.OnTrack, 2m), (now.State, now.Remaining));

        tracker.LogCheckIn(coffee);
        tracker.LogCheckIn(coffee);
        now = tracker.MainList().Single();
        Assert.Equal((PeriodState.OnTrack, 0m), (now.State, now.Remaining));

        tracker.LogCheckIn(coffee);
        now = tracker.MainList().Single();
        Assert.Equal((PeriodState.Unmet, 0m, 3m), (now.State, now.Remaining, now.Progress));
    }

    [Fact]
    public void An_ended_period_is_met_when_it_stayed_within_the_limit_including_with_no_check_ins()
    {
        var coffee = Coffee();
        tracker.LogCheckIn(coffee); tracker.LogCheckIn(coffee);   // 10th: at the Limit
        Today(12); tracker.LogCheckIn(coffee); tracker.LogCheckIn(coffee); tracker.LogCheckIn(coffee); // 12th: over
        Today(13);

        Assert.Equal(PeriodState.Met, StateOn(coffee, 10));
        Assert.Equal(PeriodState.Met, StateOn(coffee, 11));      // no Check-ins at all
        Assert.Equal(PeriodState.Unmet, StateOn(coffee, 12));
        Assert.Equal(PeriodState.OnTrack, StateOn(coffee, 13));  // still in progress, so not Met yet
    }

    [Fact]
    public void A_limit_of_zero_is_lost_on_the_first_occurrence()
    {
        var smoke = tracker.CreateHabit(new NewHabit("No cigarettes", 0, "cigarettes", Direction: Direction.Break));
        Assert.Equal(PeriodState.OnTrack, tracker.MainList().Single().State);
        tracker.LogCheckIn(smoke);
        Assert.Equal(PeriodState.Unmet, tracker.MainList().Single().State);
    }

    [Fact]
    public void A_weekly_break_period_is_judged_when_the_week_ends()
    {
        var takeaway = tracker.CreateHabit(new NewHabit("Takeaway", 1, "meals", Direction: Direction.Break, Period: Period.Week));
        tracker.LogCheckIn(takeaway);
        Today(13); // Sunday: the week has not ended yet
        Assert.Equal(PeriodState.OnTrack, StateOn(takeaway, 10));
        Today(14);
        Assert.Equal(PeriodState.Met, StateOn(takeaway, 10));
    }

    [Fact]
    public void An_ended_build_period_short_of_the_goal_is_unmet()
    {
        var read = tracker.CreateHabit(new NewHabit("Read", 20, "pages", Step: 5));
        tracker.LogCheckIn(read);
        Assert.Equal(PeriodState.InProgress, StateOn(read, 10));
        Today(11);
        Assert.Equal(PeriodState.Unmet, StateOn(read, 10));
    }
}
