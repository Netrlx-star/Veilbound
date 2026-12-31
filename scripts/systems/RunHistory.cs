using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>
/// Remembers every run on this PC, for guests too: finished ones and those that gave way to a new one. It draws no random number and sends nothing.
/// Showcases store nothing.
/// </summary>
public static class RunHistory
{
    private static bool _installed;

    /// <summary>The run that ended last, also one that isn't stored (the end page shows it).</summary>
    public static RunRecord Last { get; private set; }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        GameEvents.RunEnded += OnRunEnded;
        GameEvents.HitLanded += (enemy, hit, damage, _) => Player.PlayerController.Instance?.Stats.Tally.Hit(hit.From, damage, enemy.Health);
    }

    private static void OnRunEnded(bool victory, int floor)
    {
        var gm = GameManager.Instance;
        var hero = Player.PlayerController.Instance;
        if (gm == null || !GodotObject.IsInstanceValid(hero)) return;
        Last = RunRecord.OfCurrent(gm, hero, victory, floor);
        if (!gm.DemoMode && !Showcase.Requested && gm.ActiveStation == null) Store(Last);
    }

    /// <summary>
    /// A new run begins while a saved one waits: that one is given up. It counts from its first won room on, or a row of wins could be kept by leaving in time.
    /// If it was won, everything a win brings is counted now.
    /// </summary>
    public static void StoreGivenUp(SavedRunData left)
    {
        if (Showcase.Requested || GameManager.Instance?.DemoMode == true || left is not { RoomsCleared: > 0 }) return;
        Store(RunRecord.GivenUpRun(left));
        if (left.IsWon) ProgressionManager.Instance?.CountLeft(left);
    }

    private static string ProfileKey => ProgressionManager.Instance?.Profile.ProfileKey ?? "guest";

    private static void Store(RunRecord r) => Do("Not stored", (conn, tx) =>
    {
        r.Id = Convert.ToInt64(Command(conn, tx, """
            INSERT INTO RunHistory (ProfileId, EndedAt, Hero, Difficulty, Kind, Seed, ContentVersion, Victory, Floor, Rooms, Kills, Seconds, KilledBy,
                StartHealth, MaxHealth, Health, HealthLost, HealthWon, RallyWon, LowestHealth, LowestFloor,
                Burdens, Synergies, Attack, GivenUp, Partial, Wards, Coins, Path)
            VALUES ($0, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21, $22, $23, $24, $25, $26, $27, $28);
            SELECT last_insert_rowid();
            """, ProgressionStore.ProfileId(conn, ProfileKey, tx), r.EndedAt.ToString("o"), r.Hero, r.Difficulty, r.Kind, r.Seed, r.ContentVersion, r.Victory ? 1 : 0, r.Floor,
            r.Rooms, r.Kills, r.Seconds, r.KilledBy, r.StartHealth, r.MaxHealth, r.Health, r.HealthLost, r.HealthWon, r.RallyWon, r.LowestHealth, r.LowestFloor,
            string.Join(',', r.Burdens), r.Synergies == null ? DBNull.Value : string.Join(',', r.Synergies), r.Attack, r.GivenUp ? 1 : 0, r.Partial ? 1 : 0,
            r.WardsBroken, r.CoinsPaid, r.Path).ExecuteScalar());
        for (int i = 0; i < r.Relics.Count; i++)
            Command(conn, tx, "INSERT INTO RunRelics (RunId, Position, ItemId) VALUES ($0, $1, $2);", r.Id, i, r.Relics[i]).ExecuteNonQuery();
        for (int i = 0; i < (r.Dealt?.Length ?? 0); i++)
            Command(conn, tx, "INSERT INTO RunDamage (RunId, Source, Amount) VALUES ($0, $1, $2);", r.Id, i, r.Dealt[i]).ExecuteNonQuery();
    });

    /// <summary>The runs of the signed-in player, or of the guest, newest first.</summary>
    public static List<RunRecord> Load()
    {
        var all = new List<RunRecord>();
        Do("Not read", (conn, tx) =>
        {
            long profile = ProgressionStore.ProfileId(conn, ProfileKey, tx);
            var byId = new Dictionary<long, RunRecord>();
            using (var row = Command(conn, tx, "SELECT * FROM RunHistory WHERE ProfileId = $0 ORDER BY Id DESC;", profile).ExecuteReader())
                while (row.Read())
                {
                    string Text(string c) => row[c] is string s ? s : "";
                    int Whole(string c) => row[c] is long n ? (int)n : 0;
                    var r = new RunRecord
                    {
                        Id = (long)row["Id"], EndedAt = DateTime.Parse(Text("EndedAt"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                        Hero = Text("Hero"), Difficulty = Text("Difficulty"), Kind = Text("Kind"), Seed = Text("Seed"), KilledBy = Text("KilledBy"),
                        ContentVersion = Whole("ContentVersion"), Floor = Whole("Floor"), Rooms = Whole("Rooms"), Kills = Whole("Kills"),
                        Victory = Whole("Victory") == 1, GivenUp = Whole("GivenUp") == 1, Seconds = Convert.ToDouble(row["Seconds"]),
                        StartHealth = Whole("StartHealth"), MaxHealth = Whole("MaxHealth"), Health = Whole("Health"), HealthLost = Whole("HealthLost"),
                        HealthWon = Whole("HealthWon"), RallyWon = Whole("RallyWon"), LowestHealth = Whole("LowestHealth"), LowestFloor = Whole("LowestFloor"),
                        Partial = Whole("Partial") == 1, Attack = Text("Attack"), WardsBroken = Whole("Wards"), CoinsPaid = Whole("Coins"),
                        Burdens = Ids(Text("Burdens")), Path = Text("Path"), Synergies = row["Synergies"] is string syn ? Ids(syn) : null
                    };
                    all.Add(byId[r.Id] = r);
                }
            using (var row = Command(conn, tx, "SELECT RunId, ItemId FROM RunRelics WHERE RunId IN (SELECT Id FROM RunHistory WHERE ProfileId = $0) ORDER BY RunId, Position;", profile).ExecuteReader())
                while (row.Read()) if (byId.TryGetValue(row.GetInt64(0), out var r)) r.Relics.Add(row.GetString(1));
            using (var row = Command(conn, tx, "SELECT RunId, Source, Amount FROM RunDamage WHERE RunId IN (SELECT Id FROM RunHistory WHERE ProfileId = $0);", profile).ExecuteReader())
                while (row.Read())
                    if (byId.TryGetValue(row.GetInt64(0), out var r) && row.GetInt32(1) is >= 0 and < (int)DamageSource.None and int source)
                        (r.Dealt ??= new float[(int)DamageSource.None])[source] = row.GetFloat(2);
        });
        return all;

        static List<string> Ids(string text) => text.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>Forgets these runs. Scores, achievements and counters stay.</summary>
    public static void Delete(IEnumerable<long> runs) => Do("Not deleted", (conn, tx) =>
    {
        foreach (long id in runs)
            Command(conn, tx, "DELETE FROM RunRelics WHERE RunId = $0; DELETE FROM RunDamage WHERE RunId = $0; DELETE FROM RunHistory WHERE Id = $0;", id).ExecuteNonQuery();
    });

    /// <summary>The guest's progress was merged into an account: the runs go along.</summary>
    public static void MoveGuestRuns(string to) => Do("Not moved", (conn, tx) =>
        Command(conn, tx, "UPDATE RunHistory SET ProfileId = $0 WHERE ProfileId = $1;", ProgressionStore.ProfileId(conn, to, tx), ProgressionStore.ProfileId(conn, "guest", tx)).ExecuteNonQuery());

    /// <summary>One transaction: all of it or nothing.</summary>
    private static void Do(string failed, Action<SqliteConnection, SqliteTransaction> work)
    {
        try
        {
            using var conn = DatabaseManager.Instance?.OpenSharedConnection();
            if (conn == null) return;
            using var tx = conn.BeginTransaction();
            work(conn, tx);
            tx.Commit();
        }
        catch (Exception ex) { GD.PrintErr($"[RunHistory] {failed}: {ex.Message}"); }
    }

    private static SqliteCommand Command(SqliteConnection conn, SqliteTransaction tx, string sql, params object[] values)
    {
        var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue($"${i}", values[i]);
        return cmd;
    }

    /// <summary>Stores made-up runs of every kind, always the same ones (debug/test helper).</summary>
    public static void DebugMakeUp(int count)
    {
        string[] kinds = { "standard", "standard", "daily", "trial:bloodtide", "seeded" }, relics = { "viper_fang", "solar_core", "rubber_core", "splinterglass", "second_hand", "astral_boots" };
        for (int i = 0; i < count; i++)
        {
            bool won = i % 3 == 0 || i % 7 == 1, left = !won && i % 5 == 2;
            Store(new RunRecord
            {
                EndedAt = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).AddHours(i), Hero = CharacterCatalog.All[i % 8].Id, Difficulty = ((DifficultyMode)(i / 2 % 3)).ToString(),
                Kind = kinds[i % 5], Seed = (1000 + i).ToString(), ContentVersion = 3, Victory = won, GivenUp = left, Floor = won ? 3 : 1 + i % 3, KilledBy = won || left ? "" : "a Shooter's tear",
                Seconds = 600 + i * 37 % 900, Relics = relics.Take(i % 7).ToList(), Synergies = i % 7 > 1 ? new() { "caustic_flame" } : new(), Attack = "One attack 4 > 4.4",
                Dealt = new float[] { 100, i, 50, 0, 3 }, StartHealth = 6, MaxHealth = 6, Health = 3, HealthLost = 5, HealthWon = 2, RallyWon = 1, LowestHealth = 1, LowestFloor = 1
            });
        }
    }

    /// <summary>Relics and damage of runs that are gone (debug/test helper).</summary>
    public static long DebugLoose()
    {
        using var conn = DatabaseManager.Instance?.OpenSharedConnection();
        return conn == null ? -1 : Convert.ToInt64(Command(conn, null, """
            SELECT (SELECT COUNT(*) FROM RunRelics WHERE RunId NOT IN (SELECT Id FROM RunHistory)) + (SELECT COUNT(*) FROM RunDamage WHERE RunId NOT IN (SELECT Id FROM RunHistory));
            """).ExecuteScalar());
    }

    /// <summary>All stored runs of this PC, oldest first, each with its profile, relics and damage by source (debug/test helper).</summary>
    public static Godot.Collections.Array<Godot.Collections.Dictionary> DebugAll()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        using var conn = DatabaseManager.Instance?.OpenSharedConnection();
        if (conn == null) return all;
        using var cmd = Command(conn, null, """
            SELECT r.*, p.ProfileKey, (SELECT group_concat(ItemId) FROM (SELECT ItemId FROM RunRelics WHERE RunId = r.Id ORDER BY Position)) AS Relics,
                (SELECT group_concat(Amount) FROM (SELECT Amount FROM RunDamage WHERE RunId = r.Id ORDER BY Source)) AS Damage
            FROM RunHistory r JOIN Profiles p ON p.Id = r.ProfileId ORDER BY r.Id;
            """);
        using var row = cmd.ExecuteReader();
        while (row.Read())
        {
            var d = new Godot.Collections.Dictionary();
            for (int i = 0; i < row.FieldCount; i++) d[row.GetName(i)] = row.IsDBNull(i) ? "" : Convert.ToString(row.GetValue(i), CultureInfo.InvariantCulture);
            all.Add(d);
        }
        return all;
    }
}
