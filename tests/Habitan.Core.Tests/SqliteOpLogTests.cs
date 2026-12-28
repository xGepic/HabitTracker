using Habitan.Core;
using Microsoft.Data.Sqlite;

namespace Habitan.Core.Tests;

public class SqliteOpLogTests(Xunit.Abstractions.ITestOutputHelper output)
{
    [Fact]
    public void Ops_stored_before_sync_existed_keep_one_id_across_loads()
    {
        var path = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid():N}.db");
        try
        {
            _ = new SqliteOpLog(path); // creates the table
            using (var db = new SqliteConnection($"Data Source={path};Pooling=False"))
            {
                db.Open();
                using var cmd = db.CreateCommand();
                // A Habit Op as tickets 02-14 stored it: no Id of its own (only the Habit's), no Device.
                const string legacy = """{"op":"habit","Habit":{"Id":"5f0c1d2e-0000-4000-8000-000000000001","Name":"Read","Direction":0,"Period":0,"Unit":"pages","Step":5,"Created":"2026-12-01","Cue":null,"Icon":"book-open","Glaze":"teal","Style":0,"GroupId":null,"Order":0,"Archived":null},"At":"2026-12-01T08:00:00"}""";
                cmd.CommandText = "INSERT INTO ops (json) VALUES ($json)";
                cmd.Parameters.AddWithValue("$json", legacy);
                cmd.ExecuteNonQuery();
            }

            var first = new SqliteOpLog(path).Load().Single().Id;
            Assert.Equal("Read", Assert.IsType<HabitUpserted>(new SqliteOpLog(path).Load().Single()).Habit.Name);
            var again = new SqliteOpLog(path).Load().Single().Id;

            Assert.Equal(first, again);
        }
        finally { SqliteConnection.ClearAllPools(); File.Delete(path); }
    }

    [Fact]
    public async Task A_first_sync_merges_years_of_another_devices_ops_in_one_go()
    {
        var path = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid():N}.db");
        try
        {
            var (remote, habit, at) = (new InMemoryRemoteStore(), Guid.NewGuid(), new DateTime(2024, 1, 1, 8, 0, 0));
            var theirs = Enumerable.Range(0, 20_000).Select(Op (i) => new CheckInAdded(at.AddHours(i),
                new CheckIn(Guid.NewGuid(), habit, DateOnly.FromDateTime(at.AddHours(i)), 0.5m, "after lunch", at.AddHours(i))) { Device = "phone" }).ToList();
            await remote.WriteAsync("phone", theirs);
            var log = new SqliteOpLog(path);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var added = await SyncEngine.SyncAsync(log, remote, "pc");
            watch.Stop();
            output.WriteLine($"Merged {added} Ops into SQLite in {watch.ElapsedMilliseconds} ms");

            Assert.Equal(20_000, added);
            Assert.Equal(theirs.Select(o => o.Id), log.Load().Select(o => o.Id));
            Assert.Equal(0, await SyncEngine.SyncAsync(log, remote, "pc"));
            // A commit per Op took about 98 s for this many. The bound is loose so that a slow machine still passes.
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"Merging took {watch.Elapsed}");
        }
        finally { SqliteConnection.ClearAllPools(); File.Delete(path); }
    }

    [Fact]
    public void Removed_ops_are_gone_from_the_log_and_their_text_from_the_file()
    {
        var path = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid():N}.db");
        try
        {
            var log = new SqliteOpLog(path);
            var secret = new JournalUpserted(new DateTime(2026, 12, 12), new JournalEntry(Guid.NewGuid(), new DateOnly(2026, 12, 12), "zebra-secret-42", new DateTime(2026, 12, 12)));
            var kept = new AccentSet(new DateTime(2026, 12, 12), Accent.Jade);
            log.Append(secret);
            log.Append(kept);

            log.Remove([secret.Id]);

            Assert.Equal([kept.Id], new SqliteOpLog(path).Load().Select(o => o.Id));
            SqliteConnection.ClearAllPools();
            Assert.DoesNotContain("zebra-secret-42", System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(path)));
        }
        finally { SqliteConnection.ClearAllPools(); File.Delete(path); }
    }
}
