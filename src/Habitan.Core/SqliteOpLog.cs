using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Habitan.Core;

/// <summary>The local store: an append-only table of Ops, replayed on start.</summary>
// shortcut: replays every Op on start, fine for years of one person's Check-ins; snapshot if start-up ever gets slow.
public sealed class SqliteOpLog : IOpLog
{
    readonly string connectionString;

    public SqliteOpLog(string path)
    {
        connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        Exec("CREATE TABLE IF NOT EXISTS ops (seq INTEGER PRIMARY KEY AUTOINCREMENT, json TEXT NOT NULL)");
        StoreMissingIds();
    }

    // Ops written before sync existed have no stored Id, so each load would give them a new one and every sync
    // would re-send them as new. Store one Id per op, once.
    void StoreMissingIds()
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        var missing = new List<(long Seq, string Json)>();
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "SELECT seq, json FROM ops";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                using var doc = JsonDocument.Parse(r.GetString(1));
                if (!doc.RootElement.TryGetProperty(nameof(Op.Id), out _)) missing.Add((r.GetInt64(0), r.GetString(1)));
            }
        }
        foreach (var (seq, json) in missing)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "UPDATE ops SET json = $json WHERE seq = $seq";
            cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(JsonSerializer.Deserialize(json, OpJson.Default.Op)!, OpJson.Default.Op));
            cmd.Parameters.AddWithValue("$seq", seq);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public IEnumerable<Op> Load()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT json FROM ops ORDER BY seq";
        using var r = cmd.ExecuteReader();
        var ops = new List<Op>();
        while (r.Read()) ops.Add(JsonSerializer.Deserialize(r.GetString(0), OpJson.Default.Op)!);
        return ops;
    }

    public void Append(Op op) => Exec("INSERT INTO ops (json) VALUES ($json)", JsonSerializer.Serialize(op, OpJson.Default.Op));

    public void Remove(IReadOnlyCollection<Guid> ids)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        // secure_delete overwrites the freed space, so deleted text isn't left readable in the file.
        cmd.CommandText = "PRAGMA secure_delete = ON; DELETE FROM ops WHERE json_extract(json, '$.Id') IN (SELECT value FROM json_each($ids))";
        cmd.Parameters.AddWithValue("$ids", JsonSerializer.Serialize(ids.Select(i => i.ToString()).ToList(), OpJson.Default.ListString));
        cmd.ExecuteNonQuery();
    }

    void Exec(string sql, string? json = null)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        if (json != null) cmd.Parameters.AddWithValue("$json", json);
        cmd.ExecuteNonQuery();
    }

    SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }
}
