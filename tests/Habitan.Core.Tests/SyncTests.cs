namespace Habitan.Core.Tests;

public class SyncTests
{
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly InMemoryRemoteStore remote = new();
    readonly Device a, b;

    public SyncTests() => (a, b) = (new Device("A", clock), new Device("B", clock));

    sealed class Device(string id, IClock clock)
    {
        public readonly MemoryOpLog Log = new();
        public readonly string Id = id;
        public Tracker T => tracker ??= new Tracker(clock, Log, Id);
        Tracker? tracker;

        readonly SyncMemory seen = new(); // as in the app: files that didn't change are skipped

        public async Task Sync(IRemoteStore remote)
        {
            await SyncEngine.SyncAsync(Log, remote, Id, seen);
            T.Reload();
        }
    }

    void Later() => clock.Now = clock.Now.AddMinutes(1);

    async Task SyncBoth()
    {
        await a.Sync(remote);
        await b.Sync(remote);
        await a.Sync(remote);
    }

    /// <summary>Everything a user can see, so two devices can be compared.</summary>
    static string Snapshot(Tracker t) => string.Join("\n",
        t.MainList().Select(h => $"{h.Name} {h.Amount} {h.Progress} {h.Habit.GroupId}")
            .Concat(t.ArchivedHabits().Select(h => $"archived {h.Habit.Name}"))
            .Concat(t.Groups().Select(g => $"group {g.Name} {g.Order}"))
            .Concat(t.Journal().Select(j => $"journal {j.Date} {j.Text}"))
            .Concat(t.Moods().OrderBy(m => m.Key).Select(m => $"mood {m.Key} {m.Value}"))
            .Append($"accent {t.Accent}")
            .Append($"language {t.Language}")
            .Append($"theme {t.Theme}"));

    async Task<Guid> SharedHabit()
    {
        var id = a.T.CreateHabit(new NewHabit("Water", 2, "L", 0.5m));
        Later();
        await SyncBoth();
        return id;
    }

    [Fact]
    public async Task Check_ins_added_offline_on_both_devices_are_both_kept()
    {
        var water = await SharedHabit();
        a.T.LogCheckIn(water); Later();
        b.T.LogCheckIn(water, 1m); Later();

        await SyncBoth();

        Assert.Equal(1.5m, a.T.MainList().Single().Progress);
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task A_delete_on_one_device_wins_over_the_other()
    {
        var water = await SharedHabit();
        var checkIn = a.T.LogCheckIn(water); Later();
        await SyncBoth();

        b.T.DeleteCheckIn(checkIn); Later();
        a.T.LogCheckIn(water, 1m); Later();   // A is offline and keeps logging
        await SyncBoth();

        Assert.Equal(1m, a.T.MainList().Single().Progress);
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task The_later_habit_edit_wins_whichever_device_syncs_first()
    {
        var water = await SharedHabit();
        a.T.EditHabit(water, new NewHabit("Water (A)", 2, "L", 0.5m)); Later();
        b.T.EditHabit(water, new NewHabit("Water (B)", 2, "L", 0.5m)); Later();

        await b.Sync(remote);
        await a.Sync(remote);
        await b.Sync(remote);

        Assert.Equal("Water (B)", a.T.MainList().Single().Name);
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task Goal_versions_from_both_devices_are_merged_by_union()
    {
        var water = await SharedHabit();
        a.T.EditHabit(water, new NewHabit("Water", 3, "L", 0.5m)); Later();
        clock.Now = clock.Now.AddDays(1);
        b.T.EditHabit(water, new NewHabit("Water", 4, "L", 0.5m)); Later();

        await SyncBoth();

        var (yesterday, today) = (a.T.Today.AddDays(-1), a.T.Today);
        Assert.Equal((3m, 4m), (a.T.ProgressOn(water, yesterday).Amount, a.T.ProgressOn(water, today).Amount));
        Assert.Equal((3m, 4m), (b.T.ProgressOn(water, yesterday).Amount, b.T.ProgressOn(water, today).Amount));
    }

    [Fact]
    public async Task Groups_and_settings_take_the_latest_write_and_deletes_stick()
    {
        var water = await SharedHabit();
        var morning = a.T.CreateGroup("Morning"); Later();
        await SyncBoth();

        a.T.SetAccent(Accent.Jade); Later();
        b.T.SetAccent(Accent.Amber); Later();
        b.T.RenameGroup(morning, "Mornings"); Later();
        a.T.DeleteGroup(morning); Later();               // a delete beats a later-synced rename
        a.T.Archive(water); Later();
        await SyncBoth();

        Assert.Equal(Accent.Amber, a.T.Accent);
        Assert.Empty(a.T.Groups());
        Assert.Single(b.T.ArchivedHabits());
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task Scorecard_entries_from_before_it_was_removed_are_deleted_for_good_on_every_device()
    {
        // As a version that still had the Scorecard left it.
        a.Log.Append(new EntryUpserted(clock.Now, new ScorecardEntry(Guid.NewGuid(), "Phone in bed", Rating.Negative, 0)) { Device = "A" }); Later();
        await SyncBoth();
        await SyncBoth();

        Assert.DoesNotContain(a.Log.Load(), o => o is EntryUpserted);
        Assert.DoesNotContain(b.Log.Load(), o => o is EntryUpserted);
        Assert.Contains(a.Log.Load(), o => o is EntryDeleted); // the tombstone stays, so it can't come back
    }

    [Fact]
    public async Task A_permanent_delete_beats_an_edit_made_offline()
    {
        var water = await SharedHabit();
        a.T.Archive(water); Later();
        await SyncBoth();

        b.T.EditHabit(water, new NewHabit("Water!", 2, "L", 0.5m)); Later();
        a.T.DeletePermanently(water); Later();
        await SyncBoth();

        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
        Assert.Empty(b.T.ArchivedHabits());
    }

    [Fact]
    public async Task Each_device_writes_only_its_own_operations_and_syncing_twice_changes_nothing()
    {
        var water = await SharedHabit();
        b.T.LogCheckIn(water); Later();
        await SyncBoth();

        Assert.All(await remote.ReadAsync("A"), op => Assert.Equal("A", op.Device));
        Assert.All(await remote.ReadAsync("B"), op => Assert.Equal("B", op.Device));
        var (countA, countB, snapshot) = (a.Log.Load().Count(), b.Log.Load().Count(), Snapshot(a.T));

        Assert.Equal(0, await SyncEngine.SyncAsync(a.Log, remote, "A"));
        await SyncBoth();

        Assert.Equal((countA, countB, snapshot), (a.Log.Load().Count(), b.Log.Load().Count(), Snapshot(b.T)));
    }

    [Fact]
    public async Task Only_files_that_changed_are_transferred()
    {
        var water = await SharedHabit();
        var before = (remote.Reads, remote.Writes);

        await SyncBoth();
        Assert.Equal(before, (remote.Reads, remote.Writes));

        b.T.LogCheckIn(water); Later();
        await SyncBoth(); // B uploads its file once, A downloads it once

        Assert.Equal((before.Reads + 1, before.Writes + 1), (remote.Reads, remote.Writes));
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task Deleting_a_Check_in_rewrites_the_file_although_it_holds_as_many_Ops_as_before()
    {
        var water = await SharedHabit();
        var checkIn = a.T.LogCheckIn(water); Later();
        await a.Sync(remote);
        var count = (await remote.ReadAsync("A")).Count;

        a.T.DeleteCheckIn(checkIn); Later(); // one Op added (the tombstone), one purged (the Check-in)
        await a.Sync(remote);

        var file = await remote.ReadAsync("A");
        Assert.Equal(count, file.Count);
        Assert.DoesNotContain(file, o => o is CheckInAdded);
    }

    [Fact]
    public async Task A_file_missing_from_the_remote_store_is_written_again()
    {
        await SharedHabit();
        var otherAccount = new InMemoryRemoteStore();

        await a.Sync(otherAccount);
        await b.Sync(otherAccount);

        Assert.Equal(a.Log.Load().Count(), (await otherAccount.ReadAsync("A")).Count);
        Assert.Equal(["A", "B"], (await otherAccount.DevicesAsync()).Keys.Order());
    }

    [Fact]
    public async Task Journal_entries_from_both_devices_are_kept_a_delete_wins_and_the_later_edit_wins()
    {
        var shared = a.T.WriteJournal("Shared"); Later();
        var doomed = a.T.WriteJournal("Doomed"); Later();
        await SyncBoth();

        a.T.WriteJournal("From A"); Later();
        b.T.WriteJournal("From B"); Later();
        b.T.DeleteJournal(doomed); Later();
        a.T.EditJournal(doomed, "Edited offline"); Later();   // the delete still wins
        a.T.EditJournal(shared, "Shared (A)"); Later();
        b.T.EditJournal(shared, "Shared (B)"); Later();
        await SyncBoth();

        Assert.Equal(["From B", "From A", "Shared (B)"], a.T.Journal().Select(j => j.Text));
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task The_later_Mood_for_a_day_wins_and_other_days_are_kept()
    {
        var today = a.T.Today;
        a.T.SetMood(today, Mood.Bad); Later();
        b.T.SetMood(today.AddDays(-1), Mood.Okay); Later();
        b.T.SetMood(today, Mood.Great); Later();

        await SyncBoth();

        Assert.Equal(Mood.Great, a.T.MoodOn(today));
        Assert.Equal(Mood.Okay, a.T.MoodOn(today.AddDays(-1)));
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task An_edit_made_offline_after_the_Habit_was_archived_elsewhere_changes_nothing()
    {
        var water = await SharedHabit();
        a.T.Archive(water); Later();
        b.T.EditHabit(water, new NewHabit("Water renamed", 3, "L", 0.5m)); Later();
        await SyncBoth();

        var archived = Assert.Single(b.T.ArchivedHabits()).Habit;
        Assert.Equal("Water", archived.Name);
        Assert.Empty(b.T.MainList());
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));

        b.T.Restore(water); Later();
        await SyncBoth();
        var restored = Assert.Single(a.T.MainList());
        Assert.Equal(("Water", 2m), (restored.Habit.Name, restored.Amount)); // the offline rename and Goal change stay ignored
    }

    [Fact]
    public async Task An_edit_made_before_the_archive_still_applies()
    {
        var water = await SharedHabit();
        b.T.EditHabit(water, new NewHabit("Water renamed", 2, "L", 0.5m)); Later();
        a.T.Archive(water); Later();
        await SyncBoth();

        Assert.Equal("Water renamed", Assert.Single(a.T.ArchivedHabits()).Habit.Name);
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task Data_deleted_on_one_device_is_removed_from_both_logs_leaving_only_tombstones()
    {
        var water = await SharedHabit();
        b.T.LogCheckIn(water, note: "secret note"); Later();
        var entry = b.T.WriteJournal("Private thoughts"); Later();
        await SyncBoth();

        a.T.Archive(water); Later();
        a.T.DeletePermanently(water); Later();
        a.T.DeleteJournal(entry); Later();
        await SyncBoth();
        await b.Sync(remote); // B's own file now without the deleted data; A merges nothing back
        await a.Sync(remote);

        foreach (var log in new[] { a.Log, b.Log })
        {
            var ops = log.Load().ToList();
            Assert.DoesNotContain(ops, o => o is HabitUpserted or GoalVersionAdded or CheckInAdded or JournalUpserted);
            Assert.Contains(ops, o => o is HabitDeleted);
            Assert.Contains(ops, o => o is JournalDeleted);
        }
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }

    [Fact]
    public async Task The_later_language_choice_wins()
    {
        a.T.SetLanguage(Language.German); Later();
        b.T.SetLanguage(Language.English); Later();
        a.T.SetLanguage(Language.German); Later();

        await SyncBoth();

        Assert.Equal(Language.German, b.T.Language);
        Assert.Equal(Snapshot(a.T), Snapshot(b.T));
    }
}
