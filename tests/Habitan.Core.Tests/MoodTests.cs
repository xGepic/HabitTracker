namespace Habitan.Core.Tests;

public class MoodTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 21, 0, 0));
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;
    static readonly DateOnly Today = new(2026, 12, 12), Tuesday = new(2026, 12, 8);

    [Fact]
    public void A_day_has_no_Mood_until_one_is_picked_and_it_is_kept_after_a_restart()
    {
        Assert.Null(T.MoodOn(Today));

        T.SetMood(Today, Mood.Good);
        T.SetMood(Tuesday, Mood.Awful);

        var restarted = new Tracker(clock, log);
        Assert.Equal(Mood.Good, restarted.MoodOn(Today));
        Assert.Equal(new Dictionary<DateOnly, Mood> { [Tuesday] = Mood.Awful, [Today] = Mood.Good }, restarted.Moods());
    }

    [Fact]
    public void Picking_again_replaces_the_Mood_and_clearing_removes_it()
    {
        T.SetMood(Today, Mood.Bad);
        clock.Now = clock.Now.AddMinutes(1);
        T.SetMood(Today, Mood.Great);
        Assert.Equal(Mood.Great, T.MoodOn(Today));

        clock.Now = clock.Now.AddMinutes(1);
        T.SetMood(Today, null);
        Assert.Null(T.MoodOn(Today));
        Assert.Empty(new Tracker(clock, log).Moods());
    }

    [Fact]
    public void Each_Habit_compares_the_average_Mood_on_days_it_was_logged_with_days_it_was_not()
    {
        clock.Now = new DateTime(2026, 11, 30, 8, 0, 0);
        var walk = T.CreateHabit(new NewHabit("Walk", 1, "time"));
        var coffee = T.CreateHabit(new NewHabit("Coffee", 2, "coffees", Direction: Direction.Break));
        var fresh = T.CreateHabit(new NewHabit("Stretch", 1, "time"));
        clock.Now = new DateTime(2026, 12, 12, 21, 0, 0);
        T.SetMood(new DateOnly(2026, 11, 29), Mood.Awful); // before the Habits existed: not counted
        // Walk on 1-4 Dec (Great, Great, Good, Good); not on 5-7 Dec (Bad, Okay, Bad); 8 Dec has no Mood.
        Mood[] moods = [Mood.Great, Mood.Great, Mood.Good, Mood.Good, Mood.Bad, Mood.Okay, Mood.Bad];
        for (var i = 0; i < moods.Length; i++) T.SetMood(new DateOnly(2026, 12, 1 + i), moods[i]);
        for (var d = 1; d <= 4; d++) T.LogCheckIn(walk, on: new DateOnly(2026, 12, d));
        T.LogCheckIn(walk, on: new DateOnly(2026, 12, 8));
        // Coffee on 5-7 Dec only.
        for (var d = 5; d <= 7; d++) T.LogCheckIn(coffee, on: new DateOnly(2026, 12, d));
        T.LogCheckIn(fresh, on: new DateOnly(2026, 12, 1)); // only 1 day with: left out

        var rows = T.MoodByHabit();

        Assert.Equal(["Walk", "Coffee"], rows.Select(r => r.Habit.Name));
        Assert.Equal([(4.5, 4, 2.333, 3), (2.333, 3, 4.5, 4)],
            rows.Select(r => (Math.Round(r.With, 3), r.DaysWith, Math.Round(r.Without, 3), r.DaysWithout)));
    }

    [Fact]
    public void A_Habit_backfilled_before_it_was_created_counts_from_its_first_Check_in()
    {
        var read = T.CreateHabit(new NewHabit("Read", 1, "time")); // created on 12 Dec
        for (var d = 1; d <= 6; d++) T.SetMood(new DateOnly(2026, 12, d), d <= 3 ? Mood.Good : Mood.Bad);
        for (var d = 1; d <= 3; d++) T.LogCheckIn(read, on: new DateOnly(2026, 12, d));

        var row = Assert.Single(T.MoodByHabit());
        Assert.Equal((4.0, 3, 2.0, 3), (row.With, row.DaysWith, row.Without, row.DaysWithout));
    }

    [Theory]
    [InlineData(3.5, 3.0, true)]   // half a Mood step: clear
    [InlineData(3.0, 3.5, true)]   // lower counts too
    [InlineData(3.4, 3.0, false)]  // less: noise
    public void A_difference_of_at_least_half_a_Mood_step_is_clear(double with, double without, bool clear)
    {
        var row = new HabitMood(null!, with, 10, without, 10);
        Assert.Equal((Math.Round(with - without, 3), clear), (Math.Round(row.Lift, 3), row.Clear));
    }

    [Fact]
    public void A_Mood_for_a_future_day_is_refused()
    {
        Assert.Throws<ArgumentException>(() => T.SetMood(Today.AddDays(1), Mood.Okay));
        Assert.Empty(T.Moods());
    }
}
