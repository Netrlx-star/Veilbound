using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Veilbound.Systems;

public class SavedRunData
{
    public int Version { get; set; } = 1;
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
    public List<int[]> TakenItemRooms { get; set; } = new();          // rooms whose pedestal item was taken
    public Dictionary<string, string> RoomDrops { get; set; } = new(); // "x,y" → "trinket|id" / "omen|id" / "curse|id" waiting in that room
    public List<int[]> TakenDrops { get; set; } = new();              // rooms whose drop was picked up
    public List<string> DroppedItems { get; set; } = new();           // "x,y|kind|id|charges|px|py": items the player swapped out and left
    public List<string> SoldWares { get; set; } = new();              // what was bought in this floor's shop and can come back there
    public int Debt { get; set; }                                     // coins owed to the Broker
    public bool DebtHalf { get; set; }                                // the next coin goes to him
    public int Wards { get; set; } = -1;                              // -1 = not saved (older save)
    public string Mode { get; set; } = "standard";                    // "daily" for the Daily Rite
    public string HeldTrinketId { get; set; } = "";
    public string TrialId { get; set; } = "";
    public string HeldOmenId { get; set; } = "";
    public string DailyDate { get; set; } = "";
    public int KillCounter { get; set; } = 0;
    public int AttackCounter { get; set; } = 0;
    public int PowerAttacks { get; set; } = 0;
    public int PowerHits { get; set; } = 0;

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

    public static bool HasSavedRun()
    {
        return FileAccess.FileExists(GetSavePath());
    }

    public static void SaveCurrentRun()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsRunActive) return;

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
        data.Mode = gm.IsDailyRun ? "daily" : "standard";
        data.DailyDate = gm.DailyDate;
        data.KillCounter = player.Stats.KillCounter;
        data.AttackCounter = player.Stats.AttackCounter;
        data.PowerAttacks = player.Stats.PowerAttacks;
        data.PowerHits = player.Stats.PowerHits;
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
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            using var file = FileAccess.Open(GetSavePath(), FileAccess.ModeFlags.Write);
            if (file != null)
            {
                file.StoreString(json);
                GD.Print($"[SaveManager] Run auto-saved at Floor {data.CurrentFloor}, Room ({data.CurrentRoomX},{data.CurrentRoomY})");
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[SaveManager] Failed to save run: {ex.Message}");
        }
    }

    public static SavedRunData LoadRun()
    {
        if (!HasSavedRun()) return null;

        try
        {
            using var file = FileAccess.Open(GetSavePath(), FileAccess.ModeFlags.Read);
            if (file == null) return null;
            string json = file.GetAsText();
            return JsonSerializer.Deserialize<SavedRunData>(json);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[SaveManager] Failed to load run: {ex.Message}");
            return null;
        }
    }

    public static void ClearSavedRun()
    {
        string savePath = GetSavePath();
        if (FileAccess.FileExists(savePath))
        {
            DirAccess.RemoveAbsolute(savePath);
            GD.Print("[SaveManager] Saved run cleared (permadeath/completion).");
        }
    }
}
