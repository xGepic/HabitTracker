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
