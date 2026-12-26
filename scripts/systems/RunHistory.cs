using Godot;
using Microsoft.Data.Sqlite;
using System;

namespace Veilbound.Systems;

/// <summary>
/// Remembers every finished run on this PC, for guests too: hero, seed, result, what killed, health lost and won back, relics in order.
/// It only listens to the end of a run, draws no random number and sends nothing. Showcases store nothing.
/// </summary>
public static class RunHistory
{
    private static bool _installed;

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        GameEvents.RunEnded += Store;
    }

    /// <summary>"standard", "daily", "trial:id" or "seeded" (a seed chosen at the start).</summary>
    private static string Kind(GameManager gm) =>
        gm.ActiveTrial != null ? $"trial:{gm.ActiveTrial.Id}" : gm.IsDailyRun ? "daily" : gm.IsSeededRun ? "seeded" : "standard";

    private static void Store(bool victory, int floor)
    {
        var gm = GameManager.Instance;
        var hero = Player.PlayerController.Instance;
        if (gm == null || gm.DemoMode || Showcase.Requested || gm.ActiveStation != null || !GodotObject.IsInstanceValid(hero)) return;
        var s = hero.Stats;
        try
        {
            using var conn = DatabaseManager.Instance?.OpenSharedConnection();
            if (conn == null) return;
            long profile = ProgressionStore.ProfileId(conn, ProgressionManager.Instance?.Profile.ProfileKey ?? "guest");
            using var tx = conn.BeginTransaction();
            long run = Convert.ToInt64(Command(conn, tx, """
                INSERT INTO RunHistory (ProfileId, EndedAt, Hero, Difficulty, Kind, Seed, ContentVersion, Victory, Floor, Rooms, Kills, Seconds, KilledBy,
                    StartHealth, MaxHealth, Health, HealthLost, HealthWon, RallyWon, LowestHealth, LowestFloor)
                VALUES ($0, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20);
                SELECT last_insert_rowid();
                """, profile, DateTime.UtcNow.ToString("o"), CharacterCatalog.Get(gm.SelectedClass).Id, gm.SelectedDifficulty.ToString(), Kind(gm), RunRng.Seed.ToString(),
                gm.RunContentVersion, victory ? 1 : 0, floor, gm.RoomsCleared, s.EnemiesKilled, gm.RunElapsedSeconds,
                victory ? "" : hero.LastHurtBy?.Name ?? Player.HurtCause.Unknown.Name,
                s.Tally.Start, s.MaxHealth, s.CurrentHealth, s.Tally.Lost, s.Tally.Won, s.Tally.Rally, s.Tally.Lowest, s.Tally.LowestFloor).ExecuteScalar());
            for (int i = 0; i < s.CollectedItems.Count; i++)
                Command(conn, tx, "INSERT INTO RunRelics (RunId, Position, ItemId) VALUES ($0, $1, $2);", run, i, s.CollectedItems[i].Id).ExecuteNonQuery();
            tx.Commit();
        }
        catch (Exception ex) { GD.PrintErr($"[RunHistory] Not stored: {ex.Message}"); }
    }

    private static SqliteCommand Command(SqliteConnection conn, SqliteTransaction tx, string sql, params object[] values)
    {
        var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue($"${i}", values[i]);
        return cmd;
    }

    /// <summary>All stored runs of this PC, oldest first, each with its profile and its relics (debug/test helper).</summary>
    public static Godot.Collections.Array<Godot.Collections.Dictionary> DebugAll()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        using var conn = DatabaseManager.Instance?.OpenSharedConnection();
        if (conn == null) return all;
        using var cmd = Command(conn, null, """
            SELECT r.*, p.ProfileKey, (SELECT group_concat(ItemId) FROM (SELECT ItemId FROM RunRelics WHERE RunId = r.Id ORDER BY Position)) AS Relics
            FROM RunHistory r JOIN Profiles p ON p.Id = r.ProfileId ORDER BY r.Id;
            """);
        using var row = cmd.ExecuteReader();
        while (row.Read())
        {
            var d = new Godot.Collections.Dictionary();
            for (int i = 0; i < row.FieldCount; i++) d[row.GetName(i)] = row.IsDBNull(i) ? "" : row.GetValue(i).ToString();
            all.Add(d);
        }
        return all;
    }
}
