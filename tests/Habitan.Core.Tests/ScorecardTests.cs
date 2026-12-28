namespace Habitan.Core.Tests;

public class ScorecardTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly MemoryOpLog log = new();
    readonly Tracker tracker;

    public ScorecardTests() => tracker = new Tracker(clock, log);

    static IEnumerable<(string, Rating)> Entries(Tracker t) => t.Scorecard().Select(e => (e.Text, e.Rating));

    [Fact]
    public void Entries_can_be_added_rated_edited_reordered_and_deleted()
    {
        var phone = tracker.AddEntry("Check phone on waking", Rating.Negative);
        var bed = tracker.AddEntry("Make the bed");
        var walk = tracker.AddEntry("Evening walk", Rating.Positive);

        tracker.EditEntry(bed, "Make the bed straight away", Rating.Positive);
        tracker.MoveEntry(walk, 0);
        tracker.DeleteEntry(phone);

        (string, Rating)[] expected = [("Evening walk", Rating.Positive), ("Make the bed straight away", Rating.Positive)];
        Assert.Equal(expected, Entries(tracker));
        Assert.Equal(expected, Entries(new Tracker(clock, log)));
    }

    [Fact]
    public void An_entry_needs_text() =>
        Assert.Throws<ArgumentException>(() => tracker.AddEntry("  "));

    [Theory]
    [InlineData(Rating.Positive, Direction.Build)]
    [InlineData(Rating.Neutral, Direction.Build)]
    [InlineData(Rating.Negative, Direction.Break)]
    public void Converting_drafts_a_habit_named_after_the_entry_and_keeps_the_entry(Rating rating, Direction direction)
    {
        var id = tracker.AddEntry("Coffee after lunch", rating);

        var draft = tracker.DraftHabitFrom(id);

        Assert.Equal(("Coffee after lunch", direction), (draft.Name, draft.Direction));
        Assert.Single(tracker.Scorecard());
        Assert.Empty(tracker.MainList()); // the editor finishes it; nothing is created yet
    }

    [Fact]
    public void A_drafted_break_habit_starts_with_a_limit_of_zero()
    {
        var id = tracker.AddEntry("Scroll in bed", Rating.Negative);
        var habit = tracker.CreateHabit(tracker.DraftHabitFrom(id));
        Assert.Equal((0m, PeriodState.OnTrack), (tracker.MainList().Single().Amount, tracker.MainList().Single().State));
        Assert.Equal(habit, tracker.MainList().Single().Id);
    }
}
