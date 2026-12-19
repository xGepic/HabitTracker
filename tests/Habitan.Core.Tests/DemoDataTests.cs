namespace Habitan.Core.Tests;

public class DemoDataTests
{
    [Fact]
    public void Seeds_a_lived_in_tracker()
    {
        var log = new MemoryOpLog();
        var now = new DateTime(2026, 12, 19, 10, 0, 0);
        DemoData.Seed(log, "demo", now);

        var t = new Tracker(new FakeClock(now), log, "demo");
        Assert.Equal(6, t.MainList().Count);
        Assert.True(t.Streak(t.MainList().First(h => h.Habit.Name == "Meditieren").Habit.Id) >= 0);
        Assert.NotEmpty(t.Journal());
        Assert.NotEmpty(t.Moods());
        Assert.Equal(Language.German, t.Language);
    }
}
