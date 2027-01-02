using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using IOFile = System.IO.File;

namespace Veilbound.Systems;

public class SavedRunData
{
    public int Version { get; set; } = 1;
    public int ContentVersion { get; set; } = 1;                      // the dungeon the run started in; not in saves of version 1
    public string Timestamp { get; set; } = "";
    public string PlayerClass { get; set; } = "Wanderer";
    public string Difficulty { get; set; } = "Normal";
    public int CurrentFloor { get; set; } = 1;
    public int RoomsCleared { get; set; } = 0;
    public double DurationSeconds { get; set; } = 0.0;

    // Grid coordinates
    public int CurrentRoomX { get; set; } = 4;
    public int CurrentRoomY { get; set; } = 4;
    public int[] GridFlat { get; set; } = new int[81]; // 9x9 flattened
    public List<int[]> VisitedRooms { get; set; } = new();
    public List<int[]> ClearedRooms { get; set; } = new();
    public Dictionary<string, int> RoomThemes { get; set; } = new();

    // Stats
    public int MaxHealth { get; set; } = 6;
    public int CurrentHealth { get; set; } = 6;
    public float Damage { get; set; } = 3.5f;
    public float FireRate { get; set; } = 0.4f;
    public float MoveSpeed { get; set; } = 200.0f;
    public float ProjectileSpeed { get; set; } = 350.0f;
    public float ProjectileRange { get; set; } = 300.0f;
    public int Multishot { get; set; } = 1;
    public int Coins { get; set; } = 0;
    public int Bombs { get; set; } = 1;
    public int Keys { get; set; } = 1;
    public int EnemiesKilled { get; set; } = 0;
    public int ItemsCollected { get; set; } = 0;

    // Loadout (Version 2+). Older saves simply leave these at their defaults.
    public List<string> RelicNames { get; set; } = new();
    public List<string> SynergyIds { get; set; } = new();
    public bool HasPiercing { get; set; } = false;
    public bool HasBouncing { get; set; } = false;
    public int InflictedStatus { get; set; } = 0;
    public string ActiveItemName { get; set; } = "";
    public int ActiveItemCharges { get; set; } = 0;

    // Version 3+: items saved by their permanent ids (renaming an item no longer breaks saves).
    // The name fields above are still written so an older build can read the file.
    public List<string> RelicIds { get; set; } = new();
    public string ActiveItemId { get; set; } = "";

    // Version 3+: seeded run state and item pools
    public ulong Seed { get; set; } = 0;
    public Dictionary<string, ulong> RngStates { get; set; } = new();
    public List<string> PoolRemoved { get; set; } = new();          // items that can't appear again this run
    public Dictionary<string, string> RoomItems { get; set; } = new(); // "x,y" → item id on that room's pedestal
    public Dictionary<string, string> SecondRoomItems { get; set; } = new(); // the other item of a treasure room; missing in saves before version 3 of the dungeon
    public List<int[]> TakenItemRooms { get; set; } = new();          // rooms whose pedestal item was taken
    public Dictionary<string, string> RoomDrops { get; set; } = new(); // "x,y" → "trinket|id" / "omen|id" / "curse|id" waiting in that room
    public List<int[]> TakenDrops { get; set; } = new();              // rooms whose drop was picked up
    public List<string> DroppedItems { get; set; } = new();           // "x,y|kind|id|charges|px|py": items the player swapped out and left
    public List<string> SoldWares { get; set; } = new();              // what was bought in this floor's shop and can come back there
    public int Debt { get; set; }                                     // coins owed to the Broker
    public bool DebtHalf { get; set; }                                // the next coin goes to him
    public int Wards { get; set; } = -1;                              // -1 = not saved (older save)
    public RunTally Tally { get; set; }                               // null in older saves
    public string Mode { get; set; } = "standard";                    // "daily" for the Daily Rite, "seeded" for a chosen seed
    public string HeldTrinketId { get; set; } = "";
    public string TrialId { get; set; } = "";
    public string HeldOmenId { get; set; } = "";
    public string DailyDate { get; set; } = "";
    public List<string> Burdens { get; set; } = new();                // missing in saves before there were any
    public GuestState Guest { get; set; }                             // the choice of this floor's guest room; missing in saves before there were any
    public string BossRelic { get; set; } = "";                       // what this floor's boss leaves; empty in runs older than version 4
    public bool DarkFloor { get; set; }                               // reached by the dark way
    public List<string> DarkRelics { get; set; } = new();             // what its last fight pays; empty when paid
    public List<string> Gifts { get; set; } = new();                  // "x,y|slot|id|other id|taken": what a promise or a dark floor paid
    public string Path { get; set; } = "";                            // an id of HeroPaths; missing in saves before there were any
    public int KillCounter { get; set; } = 0;
    public int AttackCounter { get; set; } = 0;
    public int PowerAttacks { get; set; } = 0;
    public int PowerHits { get; set; } = 0;
    public int BossesBeaten { get; set; } = -1;                       // -1 = not saved (older save)

    public bool? RunWon { get; set; }

    /// <summary>The boss of floor 3 is beaten. Older saves don't say it, but count the bosses.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsWon => RunWon ?? BossCount() >= 3;

    /// <summary>A file cut off by a crash or a full disk can still be valid JSON, but not a run.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsUsable => CurrentFloor >= 1 && GridFlat is { Length: 81 } && VisitedRooms is { Count: > 0 };

    /// <summary>Bosses beaten in this run. An older save doesn't say: every floor above had one, this one if its boss room is won.</summary>
    public int BossCount()
    {
        if (BossesBeaten >= 0) return BossesBeaten;
        int n = CurrentFloor - 1;
        foreach (var r in ClearedRooms ?? new()) if (r is { Length: 2 } && r[0] is >= 0 and < 9 && r[1] is >= 0 and < 9 && GridFlat[r[1] * 9 + r[0]] == RoomManager.BossRoomType) n++;
        return n;
    }

    /// <summary>The relics to restore: ids when present (v3+), otherwise the old names.</summary>
    public List<string> RelicKeys() => RelicIds is { Count: > 0 } ? RelicIds : (RelicNames ?? new List<string>());

    /// <summary>The active item to restore: its id when present (v3+), otherwise its old name.</summary>
    public string ActiveItemKey() => !string.IsNullOrEmpty(ActiveItemId) ? ActiveItemId : ActiveItemName;
}

/// <summary>
/// Handles local device persistent run saving and auto-saving (including Alt+F4 / window close).
/// Permadeath removes the saved run when the player dies.
/// </summary>
public static class SaveManager
{
    private static string GetSavePath()
    {
        int? userId = DatabaseManager.Instance?.CurrentUser?.Id;
        return userId.HasValue
            ? $"user://veilbound_run_user_{userId.Value}.json"
            : "user://veilbound_run_guest.json";
    }

    /// <summary>A showcase and a boss fought again never touch the player's saved run: nothing is written, read or deleted.</summary>
    private static bool Off => ProgressionManager.Instance?.DemoMode == true || BossDuels.Active != null;

    public static bool HasSavedRun()
    {
        if (Off) return false;
        FinishWriting();
        return FileAccess.FileExists(GetSavePath()) || FileAccess.FileExists(GetSavePath() + Copy);
    }

    /// <summary>The last good save before the newest one, and the one being written.</summary>
    private const string Copy = ".bak", Unfinished = ".tmp";

    // The disk takes 6 to 9 ms (more on an old one), and the game saves while a room appears: so another thread writes, one save after the other
    private static System.Threading.Tasks.Task _writing = System.Threading.Tasks.Task.CompletedTask;
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Waits until the last save is on the disk: before the file is read or deleted, and before the game closes.</summary>
    public static void FinishWriting() => _writing.Wait();

    /// <summary>Written beside the old file and swapped in when it is complete, so a crash never leaves half a save.</summary>
    private static void WriteSafely(string file, string json)
    {
        string next = file + Unfinished;
        using (var stream = new System.IO.FileStream(next, System.IO.FileMode.Create))
        {
            stream.Write(System.Text.Encoding.UTF8.GetBytes(json));
            stream.Flush(true);
        }
        if (!IOFile.Exists(file)) { IOFile.Move(next, file); return; }
        try { IOFile.Replace(next, file, file + Copy); }
        catch (System.IO.IOException) { IOFile.Copy(next, file, true); IOFile.Delete(next); }   // a virus scanner can hold the copy for a moment
    }

    public static void SaveCurrentRun()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsRunActive || Off) return;

        var roomMgr = RoomManager.Instance;
        var tree = (SceneTree)Engine.GetMainLoop();
        var player = tree?.GetFirstNodeInGroup("player") as Player.PlayerController;

        if (roomMgr == null || player == null || roomMgr.Grid == null) return;

        var data = new SavedRunData
        {
            Timestamp = DateTime.UtcNow.ToString("o"),
            PlayerClass = gm.SelectedClass.ToString(),
            Difficulty = gm.SelectedDifficulty.ToString(),
            CurrentFloor = gm.CurrentFloor,
            RoomsCleared = gm.RoomsCleared,
            DurationSeconds = gm.RunElapsedSeconds,
            CurrentRoomX = roomMgr.CurrentRoomPos.X,
            CurrentRoomY = roomMgr.CurrentRoomPos.Y,
            MaxHealth = player.Stats.MaxHealth,
            CurrentHealth = player.Stats.CurrentHealth,
            Damage = player.Stats.Damage,
            FireRate = player.Stats.FireRate,
            MoveSpeed = player.Stats.MoveSpeed,
            ProjectileSpeed = player.Stats.ProjectileSpeed,
            ProjectileRange = player.Stats.ProjectileRange,
            Multishot = player.Stats.Multishot,
            Coins = player.Stats.Coins,
            Debt = player.Stats.Debt,
            DebtHalf = player.Stats.DebtHalf,
            Bombs = player.Stats.Bombs,
            Keys = player.Stats.Keys,
            EnemiesKilled = player.Stats.EnemiesKilled,
            ItemsCollected = player.Stats.ItemsCollected,
            Version = 3,
            ContentVersion = gm.RunContentVersion,
            HasPiercing = player.Stats.HasPiercing,
            HasBouncing = player.Stats.HasBouncing,
            InflictedStatus = (int)player.Stats.InflictedStatus,
            ActiveItemName = player.Stats.HeldActiveItem?.Name ?? "",
            ActiveItemId = player.Stats.HeldActiveItem?.Id ?? "",
            ActiveItemCharges = player.Stats.ActiveItemCharges
        };
        foreach (var relic in player.Stats.CollectedItems)
        {
            data.RelicIds.Add(relic.Id);
            data.RelicNames.Add(relic.Name);
        }
        data.SynergyIds.AddRange(player.Stats.ActiveSynergies);

        // Seeded run state, item pools and this floor's pedestals
        data.Wards = player.Stats.Wards;
        data.HeldTrinketId = player.Stats.HeldTrinket?.Id ?? "";
        data.TrialId = gm.ActiveTrial?.Id ?? "";
        data.HeldOmenId = player.Stats.HeldOmen?.Id ?? "";
        data.Mode = gm.IsDailyRun ? "daily" : gm.IsSeededRun ? "seeded" : "standard";
        data.Tally = player.Stats.Tally;
        data.DailyDate = gm.DailyDate;
        data.Burdens.AddRange(gm.RunBurdens);
        data.Path = gm.RunPath;
        data.DarkFloor = gm.DarkFloor;
        data.RunWon = gm.RunWon;
        data.KillCounter = player.Stats.KillCounter;
        data.AttackCounter = player.Stats.AttackCounter;
        data.PowerAttacks = player.Stats.PowerAttacks;
        data.PowerHits = player.Stats.PowerHits;
        data.BossesBeaten = ProgressionManager.Instance?.BossesThisRun ?? -1;
        data.Seed = RunRng.Seed;
        data.RngStates = RunRng.CaptureStates();
        data.PoolRemoved.AddRange(gm.ItemPool.Removed);
        roomMgr.WriteItemState(data);

        // Flatten grid
        var grid = roomMgr.Grid;
        for (int y = 0; y < 9; y++)
        {
            for (int x = 0; x < 9; x++)
            {
                data.GridFlat[y * 9 + x] = grid[x, y];
            }
        }

        // Visited
        foreach (var pos in roomMgr.VisitedRooms)
        {
            data.VisitedRooms.Add(new int[] { pos.X, pos.Y });
        }

        // Cleared
        foreach (var pos in roomMgr.ClearedRooms)
        {
            data.ClearedRooms.Add(new int[] { pos.X, pos.Y });
        }

        // Themes
        foreach (var kvp in roomMgr.RoomThemes)
        {
            data.RoomThemes[$"{kvp.Key.X},{kvp.Key.Y}"] = (int)kvp.Value;
        }

        try
        {
            string json = JsonSerializer.Serialize(data, Indented), file = ProjectSettings.GlobalizePath(GetSavePath());
            _writing = _writing.ContinueWith(_ =>
            {
                try
                {
                    WriteSafely(file, json);
                    GD.Print($"[SaveManager] Run auto-saved at Floor {data.CurrentFloor}, Room ({data.CurrentRoomX},{data.CurrentRoomY})");
                }
                catch (Exception ex) { GD.PrintErr($"[SaveManager] Failed to save run: {ex.Message}"); }
            }, System.Threading.Tasks.TaskScheduler.Default);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[SaveManager] Failed to save run: {ex.Message}");
        }
    }

    /// <summary>The saved run, or the last good copy when the newest file is broken. Null when there is none or neither can be read.</summary>
    public static SavedRunData LoadRun()
    {
        if (Off) return null;
        FinishWriting();
        string path = GetSavePath();
        if (Read(path) is { } run) return run;
        if (Read(path + Copy) is not { } older) return null;
        GD.Print("[SaveManager] The newest save can't be read; using the copy before it.");
        try { IOFile.Copy(ProjectSettings.GlobalizePath(path + Copy), ProjectSettings.GlobalizePath(path), true); }   // or the next save would replace the good copy with the broken file
        catch (Exception ex) { GD.PrintErr($"[SaveManager] Could not repair the save: {ex.Message}"); }
        return older;
    }

    private static SavedRunData Read(string path)
    {
        if (!FileAccess.FileExists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<SavedRunData>(IOFile.ReadAllText(ProjectSettings.GlobalizePath(path))) is { IsUsable: true } run ? run : null;
        }
        catch (Exception ex)
        {
            GD.Print($"[SaveManager] {path} can't be read: {ex.Message}");
            return null;
        }
    }

    public static void ClearSavedRun()
    {
        if (Off) return;
        FinishWriting();
        bool any = false;
        foreach (string end in new[] { Copy, Unfinished, "" })
            if (FileAccess.FileExists(GetSavePath() + end)) { DirAccess.RemoveAbsolute(GetSavePath() + end); any = true; }
        if (any) GD.Print("[SaveManager] Saved run cleared (permadeath/completion).");
    }
}
