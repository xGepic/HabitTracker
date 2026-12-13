namespace Habitan.Core.Tests;

public class SettingsTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly MemoryOpLog log = new();

    [Fact]
    public void The_accent_defaults_to_cobalt_and_a_choice_survives_a_restart()
    {
        var tracker = new Tracker(clock, log);
        Assert.Equal(Accent.Cobalt, tracker.Accent);

        tracker.SetAccent(Accent.Jade);

        Assert.Equal(Accent.Jade, tracker.Accent);
        Assert.Equal(Accent.Jade, new Tracker(clock, log).Accent);
    }
}
