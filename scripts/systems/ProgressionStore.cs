using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;

namespace Veilbound.Systems;

/// <summary>Everything a profile has earned, loaded into memory.</summary>
public class ProfileProgress
{
    public string ProfileKey = "guest";
    public readonly HashSet<string> Unlocks = new();
    public readonly Dictionary<string, string> Achievements = new();   // id → earned at (UTC ISO)
    public readonly Dictionary<string, long> Counters = new();
    public readonly HashSet<string> Codex = new();                     // "relic:id", "active:id", "syn:id"
    public readonly HashSet<string> Marks = new();                     // "heroId:Normal" etc.

    public long Counter(string key) => Counters.TryGetValue(key, out var v) ? v : 0;
}

/// <summary>
/// Saves progression (unlocks, achievements, lifetime counters, codex, completion marks) in the
/// game's SQLite database, per profile: "guest" or "user:&lt;id&gt;", so guests keep progress too.
/// The schema is versioned with PRAGMA user_version and upgraded by numbered migrations; the
/// database file is backed up before any upgrade.
/// </summary>
public static class ProgressionStore
{
    /// <summary>Numbered schema upgrades, applied in order. Never edit a shipped one — add a new one.</summary>
    private static readonly (int Version, string Sql)[] Migrations =
    {
        // v1 (2026-12): progression tables. (v0 = the legacy Users/RunScores tables, made by DatabaseManager.)
        (1, """
            CREATE TABLE IF NOT EXISTS Profiles (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfileKey TEXT NOT NULL UNIQUE,
                CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Unlocks (
                ProfileId INTEGER NOT NULL, UnlockId TEXT NOT NULL, UnlockedAt TEXT NOT NULL,
                PRIMARY KEY (ProfileId, UnlockId),
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS Achievements (
                ProfileId INTEGER NOT NULL, AchievementId TEXT NOT NULL, EarnedAt TEXT NOT NULL,
                PRIMARY KEY (ProfileId, AchievementId),
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS StatCounters (
                ProfileId INTEGER NOT NULL, CounterKey TEXT NOT NULL, Value INTEGER NOT NULL DEFAULT 0,
                PRIMARY KEY (ProfileId, CounterKey),
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS CodexSeen (
                ProfileId INTEGER NOT NULL, EntryId TEXT NOT NULL, FirstSeenAt TEXT NOT NULL,
                PRIMARY KEY (ProfileId, EntryId),
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS CompletionMarks (
                ProfileId INTEGER NOT NULL, MarkId TEXT NOT NULL, EarnedAt TEXT NOT NULL,
                PRIMARY KEY (ProfileId, MarkId),
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            """),
        // v2 (2026-12): run modes for the Daily Rite (legacy RunScores table gains three columns)
        (2, """
            ALTER TABLE RunScores ADD COLUMN Mode TEXT NOT NULL DEFAULT 'standard';
            ALTER TABLE RunScores ADD COLUMN Seed TEXT;
            ALTER TABLE RunScores ADD COLUMN DailyDate TEXT;
            CREATE INDEX IF NOT EXISTS idx_runscores_mode_daily ON RunScores (Mode, DailyDate, Score DESC);
            """),
        // v3 (2026-12): which dungeon a run was played in (every run so far: the first)
        (3, "ALTER TABLE RunScores ADD COLUMN ContentVersion INTEGER NOT NULL DEFAULT 1;"),
        // v4 (2026-12): every finished run, guests too (see RunHistory). Health in half hearts.
        (4, """
            CREATE TABLE IF NOT EXISTS RunHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfileId INTEGER NOT NULL, EndedAt TEXT NOT NULL,
                Hero TEXT NOT NULL, Difficulty TEXT NOT NULL, Kind TEXT NOT NULL, Seed TEXT NOT NULL, ContentVersion INTEGER NOT NULL,
                Victory INTEGER NOT NULL, Floor INTEGER NOT NULL, Rooms INTEGER NOT NULL, Kills INTEGER NOT NULL, Seconds REAL NOT NULL, KilledBy TEXT NOT NULL,
                StartHealth INTEGER NOT NULL, MaxHealth INTEGER NOT NULL, Health INTEGER NOT NULL,
                HealthLost INTEGER NOT NULL, HealthWon INTEGER NOT NULL, RallyWon INTEGER NOT NULL,
                LowestHealth INTEGER NOT NULL, LowestFloor INTEGER NOT NULL,
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS idx_runhistory_profile ON RunHistory (ProfileId, Id DESC);
            CREATE TABLE IF NOT EXISTS RunRelics (
                RunId INTEGER NOT NULL, Position INTEGER NOT NULL, ItemId TEXT NOT NULL,
                PRIMARY KEY (RunId, Position),
                FOREIGN KEY (RunId) REFERENCES RunHistory(Id) ON DELETE CASCADE
            );
            """),
        // v5 (2026-12): burdens, pairs and sets, what relics did to one attack, runs given up, damage by source. Empty: not known.
        (5, """
            ALTER TABLE RunHistory ADD COLUMN Burdens TEXT;
            ALTER TABLE RunHistory ADD COLUMN Synergies TEXT;
            ALTER TABLE RunHistory ADD COLUMN Attack TEXT;
            ALTER TABLE RunHistory ADD COLUMN GivenUp INTEGER;
            ALTER TABLE RunHistory ADD COLUMN Partial INTEGER;
            ALTER TABLE RunHistory ADD COLUMN Wards INTEGER;
            ALTER TABLE RunHistory ADD COLUMN Coins INTEGER;
            CREATE TABLE IF NOT EXISTS RunDamage (
                RunId INTEGER NOT NULL, Source INTEGER NOT NULL, Amount REAL NOT NULL,
                PRIMARY KEY (RunId, Source),
                FOREIGN KEY (RunId) REFERENCES RunHistory(Id) ON DELETE CASCADE
            );
            """),
        // v6 (2026-12): the Path the hero was on. Empty: none.
        (6, "ALTER TABLE RunHistory ADD COLUMN Path TEXT;")
    };

    public static int LatestVersion => Migrations[^1].Version;

    private static SqliteConnection Open() => DatabaseManager.Instance?.OpenSharedConnection();

    /// <summary>Brings the schema up to date. Safe to call every start.</summary>
    public static void Migrate()
    {
        try
        {
            using var conn = Open();
            if (conn == null) return;
            int version = GetVersion(conn);
            if (version >= LatestVersion) return;

            BackupDatabase(version);
            foreach (var (v, sql) in Migrations)
            {
                if (v <= version) continue;
                using var tx = conn.BeginTransaction();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                }
                using (var set = conn.CreateCommand())
                {
                    set.Transaction = tx;
                    set.CommandText = $"PRAGMA user_version = {v};"; // can't be a bound parameter
                    set.ExecuteNonQuery();
                }
                tx.Commit();
                GD.Print($"[ProgressionStore] Database upgraded to schema v{v}.");
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[ProgressionStore] Migration failed: {ex.Message}");
        }
    }

    public static int GetVersion(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>Current schema version (for tests and the debug overlay).</summary>
    public static int CurrentVersion()
    {
        try { using var c = Open(); return c == null ? -1 : GetVersion(c); }
        catch { return -1; }
    }

    private static void BackupDatabase(int fromVersion)
    {
        try
        {
            string path = DatabaseManager.Instance?.DbPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            File.Copy(path, $"{path}.bak-v{fromVersion}", overwrite: true);
        }
        catch (Exception ex) { GD.PrintErr($"[ProgressionStore] Backup skipped: {ex.Message}"); }
    }

    private static string Now => DateTime.UtcNow.ToString("o");

    internal static long ProfileId(SqliteConnection conn, string key, SqliteTransaction tx = null)
    {
        using (var ins = conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = "INSERT OR IGNORE INTO Profiles (ProfileKey, CreatedAt) VALUES ($k, $t);";
            ins.Parameters.AddWithValue("$k", key);
            ins.Parameters.AddWithValue("$t", Now);
            ins.ExecuteNonQuery();
        }
        using var sel = conn.CreateCommand();
        sel.Transaction = tx;
        sel.CommandText = "SELECT Id FROM Profiles WHERE ProfileKey = $k;";
        sel.Parameters.AddWithValue("$k", key);
        return Convert.ToInt64(sel.ExecuteScalar());
    }

    /// <summary>Loads (creating if needed) a profile's progress.</summary>
    public static ProfileProgress Load(string profileKey)
    {
        var p = new ProfileProgress { ProfileKey = profileKey };
        try
        {
            using var conn = Open();
            if (conn == null) return p;
            long id = ProfileId(conn, profileKey);
            void Read(string sql, Action<SqliteDataReader> row)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("$p", id);
                using var r = cmd.ExecuteReader();
                while (r.Read()) row(r);
            }
            Read("SELECT UnlockId FROM Unlocks WHERE ProfileId = $p;", r => p.Unlocks.Add(r.GetString(0)));
            Read("SELECT AchievementId, EarnedAt FROM Achievements WHERE ProfileId = $p;", r => p.Achievements[r.GetString(0)] = r.GetString(1));
            Read("SELECT CounterKey, Value FROM StatCounters WHERE ProfileId = $p;", r => p.Counters[r.GetString(0)] = r.GetInt64(1));
            Read("SELECT EntryId FROM CodexSeen WHERE ProfileId = $p;", r => p.Codex.Add(r.GetString(0)));
            Read("SELECT MarkId FROM CompletionMarks WHERE ProfileId = $p;", r => p.Marks.Add(r.GetString(0)));
        }
        catch (Exception ex) { GD.PrintErr($"[ProgressionStore] Load failed: {ex.Message}"); }
        return p;
    }

    /// <summary>Writes changed rows in one transaction. Rows only ever grow (unlocks/achievements/codex/
    /// marks are inserted once; counters keep the larger value), so saving twice is harmless.</summary>
    public static void Save(ProfileProgress p, IEnumerable<string> unlocks, IEnumerable<string> achievements,
                            IEnumerable<string> counters, IEnumerable<string> codex, IEnumerable<string> marks)
    {
        try
        {
            using var conn = Open();
            if (conn == null) return;
            long id = ProfileId(conn, p.ProfileKey);
            using var tx = conn.BeginTransaction();
            void Exec(string sql, string key, string extraName = null, object extra = null)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("$p", id);
                cmd.Parameters.AddWithValue("$k", key);
                cmd.Parameters.AddWithValue("$t", Now);
                if (extraName != null) cmd.Parameters.AddWithValue(extraName, extra);
                cmd.ExecuteNonQuery();
            }
            foreach (var u in unlocks) Exec("INSERT OR IGNORE INTO Unlocks (ProfileId, UnlockId, UnlockedAt) VALUES ($p, $k, $t);", u);
            foreach (var a in achievements) Exec("INSERT OR IGNORE INTO Achievements (ProfileId, AchievementId, EarnedAt) VALUES ($p, $k, $t);", a);
            foreach (var c in codex) Exec("INSERT OR IGNORE INTO CodexSeen (ProfileId, EntryId, FirstSeenAt) VALUES ($p, $k, $t);", c);
            foreach (var m in marks) Exec("INSERT OR IGNORE INTO CompletionMarks (ProfileId, MarkId, EarnedAt) VALUES ($p, $k, $t);", m);
            foreach (var key in counters)
                if (key.StartsWith("pref_"))
                    // Preferences (chosen vestment, skin, seals) can go down as well as up
                    Exec("""
                        INSERT INTO StatCounters (ProfileId, CounterKey, Value) VALUES ($p, $k, $v)
                        ON CONFLICT(ProfileId, CounterKey) DO UPDATE SET Value = excluded.Value;
                        """, key, "$v", p.Counter(key));
                else
                Exec("""
                    INSERT INTO StatCounters (ProfileId, CounterKey, Value) VALUES ($p, $k, $v)
                    ON CONFLICT(ProfileId, CounterKey) DO UPDATE SET Value = MAX(Value, excluded.Value);
                    """, key, "$v", p.Counter(key));
            tx.Commit();
        }
        catch (Exception ex) { GD.PrintErr($"[ProgressionStore] Save failed: {ex.Message}"); }
    }
}
