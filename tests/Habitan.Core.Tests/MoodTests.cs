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
    public void A_Mood_for_a_future_day_is_refused()
    {
        Assert.Throws<ArgumentException>(() => T.SetMood(Today.AddDays(1), Mood.Okay));
        Assert.Empty(T.Moods());
    }
}
