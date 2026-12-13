using Habitan.Core;
using Microsoft.Data.Sqlite;

namespace Habitan.Core.Tests;

public class SqliteOpLogTests
{
    [Fact]
    public void Ops_stored_before_sync_existed_keep_one_id_across_loads()
    {
        var path = Path.Combine(Path.GetTempPath(), $"habitan-{Guid.NewGuid():N}.db");
        try
        {
            new SqliteOpLog(path); // creates the table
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
