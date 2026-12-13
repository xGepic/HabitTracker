namespace Habitan.Core.Tests;

public class JournalTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 21, 0, 0));
    readonly MemoryOpLog log = new();
    Tracker T => tracker ??= new Tracker(clock, log);
    Tracker? tracker;

    [Fact]
    public void An_entry_is_written_for_today_and_kept_after_a_restart()
    {
        T.WriteJournal("  Long walk by the river.\nSlept well.  ");

        var entry = Assert.Single(new Tracker(clock, log).Journal());
        Assert.Equal(new DateOnly(2026, 12, 12), entry.Date);
        Assert.Equal("Long walk by the river.\nSlept well.", entry.Text);
        Assert.Equal(clock.Now, entry.Written);
    }

    [Fact]
    public void Entries_are_listed_newest_day_first_then_latest_written_first()
    {
        T.WriteJournal("Morning");
        clock.Now = clock.Now.AddHours(1);
        T.WriteJournal("Evening");
        T.WriteJournal("Catching up on Tuesday", new DateOnly(2026, 12, 8));

        Assert.Equal(["Evening", "Morning", "Catching up on Tuesday"], T.Journal().Select(e => e.Text));
    }

    [Fact]
    public void Search_keeps_entries_containing_the_text_ignoring_case_and_an_empty_search_keeps_all()
    {
        T.WriteJournal("Long walk by the river.");
        clock.Now = clock.Now.AddMinutes(1);
        T.WriteJournal("Rainy day, stayed in.");
        clock.Now = clock.Now.AddMinutes(1);
        T.WriteJournal("Walked to work");

        Assert.Equal(["Walked to work", "Long walk by the river."], T.Journal(" WALK ").Select(e => e.Text));
        Assert.Empty(T.Journal("snow"));
        Assert.Equal(3, T.Journal("  ").Count);
    }

    [Fact]
    public void An_empty_entry_or_a_future_date_is_refused()
    {
        Assert.Throws<ArgumentException>(() => T.WriteJournal("   "));
        Assert.Throws<ArgumentException>(() => T.WriteJournal("Tomorrow", new DateOnly(2026, 12, 13)));
        Assert.Empty(T.Journal());
    }

    [Fact]
    public void Editing_changes_the_text_and_keeps_the_date()
    {
        var id = T.WriteJournal("Draft", new DateOnly(2026, 12, 10));

        T.EditJournal(id, "Final");

        var entry = Assert.Single(T.Journal());
        Assert.Equal(("Final", new DateOnly(2026, 12, 10)), (entry.Text, entry.Date));
        Assert.Throws<ArgumentException>(() => T.EditJournal(id, ""));
    }

    [Fact]
    public void A_deleted_entry_is_gone()
    {
        var id = T.WriteJournal("Oops");
        T.WriteJournal("Keep");

        T.DeleteJournal(id);

        Assert.Equal(["Keep"], new Tracker(clock, log).Journal().Select(e => e.Text));
    }
}
