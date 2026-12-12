namespace Habitan.Core.Tests;

public class EditHabitTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 1, 9, 0, 0)); // Tuesday
    readonly Tracker tracker;

    public EditHabitTests() => tracker = new Tracker(clock, new MemoryOpLog());

    void Today(int day) => clock.Now = new DateTime(2026, 12, day, 9, 0, 0);
    HabitProgress On(Guid id, int day) => tracker.ProgressOn(id, new DateOnly(2026, 12, day));

    [Fact]
    public void Every_editable_field_can_be_changed()
    {
        var id = tracker.CreateHabit(new NewHabit("Water", 2, "L", 0.25m));

        tracker.EditHabit(id, new NewHabit("Drink water", 2, "litres", 0.5m,
            Cue: "After I pour my coffee", Icon: "droplet", Glaze: "teal", Style: DisplayStyle.Ring));

        var h = tracker.MainList().Single().Habit;
        Assert.Equal(("Drink water", "litres", 0.5m, "After I pour my coffee", "droplet", "teal", DisplayStyle.Ring),
            (h.Name, h.Unit, h.Step, h.Cue, h.Icon, h.Glaze, h.Style));
    }

    [Fact]
    public void A_changed_goal_applies_from_the_current_period_and_old_periods_keep_the_old_goal()
    {
        var id = tracker.CreateHabit(new NewHabit("Read", 20, "pages", 5));
        tracker.LogCheckIn(id, 20);
        Today(2); tracker.LogCheckIn(id, 25);
        Today(3);

        tracker.EditHabit(id, new NewHabit("Read", 30, "pages", 5));
        tracker.LogCheckIn(id, 25);

        Assert.Equal((20m, PeriodState.Met), (On(id, 1).Amount, On(id, 1).State));
        Assert.Equal((20m, PeriodState.Met), (On(id, 2).Amount, On(id, 2).State));
        Assert.Equal((30m, PeriodState.InProgress), (On(id, 3).Amount, On(id, 3).State));
    }

    [Fact]
    public void A_changed_weekly_goal_covers_the_whole_current_week()
    {
        var id = tracker.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));
        Today(10); // Thursday of the next week
        tracker.EditHabit(id, new NewHabit("Gym", 2, "times", Period: Period.Week));
        tracker.LogCheckIn(id); tracker.LogCheckIn(id);

        Assert.Equal(3m, On(id, 1).Amount);
        Assert.Equal((2m, PeriodState.Met), (On(id, 7).Amount, On(id, 7).State)); // Monday of the changed week
    }

    [Fact]
    public void Editing_the_limit_twice_in_one_period_keeps_the_latest()
    {
        var id = tracker.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break));
        tracker.EditHabit(id, new NewHabit("Coffee", 1, "coffees", Direction: Direction.Break));
        tracker.EditHabit(id, new NewHabit("Coffee", 3, "coffees", Direction: Direction.Break));
        Assert.Equal(3m, tracker.MainList().Single().Amount);
    }

    [Fact]
    public void Period_and_direction_cannot_be_changed()
    {
        var id = tracker.CreateHabit(new NewHabit("Gym", 3, "times", Period: Period.Week));

        Assert.Throws<ArgumentException>(() => tracker.EditHabit(id, new NewHabit("Gym", 3, "times", Period: Period.Day)));
        Assert.Throws<ArgumentException>(() => tracker.EditHabit(id, new NewHabit("Gym", 3, "times", Direction: Direction.Break, Period: Period.Week)));
        Assert.Equal(Period.Week, tracker.MainList().Single().Habit.Period);
    }

    [Fact]
    public void Break_habits_are_always_oxblood_and_build_habits_take_a_kiln_glaze()
    {
        var coffee = tracker.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break, Glaze: "teal"));
        Assert.Equal("oxblood", tracker.MainList().Single(h => h.Id == coffee).Habit.Glaze);

        Assert.Throws<ArgumentException>(() => tracker.CreateHabit(new NewHabit("Read", 1, "time", Glaze: "oxblood")));
        Assert.Throws<ArgumentException>(() => tracker.CreateHabit(new NewHabit("Read", 1, "time", Glaze: "pink")));
    }
}
