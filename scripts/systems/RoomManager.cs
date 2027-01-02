using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Manages the dungeon floor layout. Generates a grid of rooms,
/// handles transitions between rooms, and tracks which rooms
/// have been visited/cleared.
/// 
/// Floor layout uses a simple grid-based generation:
/// - Start room at center
/// - Rooms branch out in cardinal directions
/// - Special rooms placed at dead ends
/// </summary>
public partial class RoomManager : Node2D
{
    // ── Floor layout ──
    private const int GridSize = 9;           // 9x9 possible positions
    private const int GridCenter = 4;         // Center of the grid
    private const int MinRooms = 6;
    private const int MaxRooms = 10;

    private int[,] _grid;                     // 0 = empty, 1 = normal, 2 = boss, 3 = treasure, 4 = shop, 5 = secret, 6 = guest (GuestRooms)
    public const int SecretRoomType = 5;
    public const int BossRoomType = 2;
    private Vector2I? _secretRoomPos = null;
    private bool _secretRevealed = false;
    private Dictionary<Vector2I, Room> _rooms = new();
    private Vector2I _currentRoomPos;
    private Room _currentRoom;

    // ── Persistent Floor State ──
    private HashSet<Vector2I> _visitedRooms = new();
    private HashSet<Vector2I> _clearedRooms = new();

    public static RoomManager Instance { get; private set; }
    public int[,] Grid => _grid;

    /// <summary>The grid as the minimap and the full map may show it: the secret room stays hidden until it is found.</summary>
    public int[,] MapGrid
    {
        get
        {
            if (_grid == null) return null;
            var copy = (int[,])_grid.Clone();
            // Gravedigger's Spade marks the secret room on the map before it is found
            bool marked = Player.PlayerController.Instance?.Stats.HasRelic("gravediggers_spade") == true;
            if (_secretRoomPos is Vector2I s && !_secretRevealed && !marked) copy[s.X, s.Y] = 0;
            return copy;
        }
    }

    /// <summary>The room node the player is currently in.</summary>
    public Room CurrentRoom => _currentRoom;

    /// <summary>The plan of the fight in this room, or null (start, treasure, shop, secret and boss room).</summary>
    public RoomPlan PlanHere => _grid != null && Plan.TryGetValue(_currentRoomPos, out var p) ? p : null;
    /// <summary>The drawn room's id, or what kind of room this is.</summary>
    public string RoomName => PlanHere?.Layout.Id ?? _grid[_currentRoomPos.X, _currentRoomPos.Y] switch
    {
        BossRoomType => "boss", 3 => "treasure", 4 => "shop", SecretRoomType => "secret", GuestRooms.Type => "guest " + GuestRooms.Kind, _ => "start"
    };

    public bool IsSecretRevealed => _secretRevealed;
    public Vector2I? SecretRoomPos => _secretRoomPos;

    /// <summary>Secret room cell, or (-1, -1) when this floor has none (debug/test helper).</summary>
    public Vector2I SecretRoomCell => _secretRoomPos ?? new Vector2I(-1, -1);

    /// <summary>True if any room (including a hidden secret one) occupies the cell.</summary>
    public bool IsRoomAt(Vector2I pos) => HasRoomAt(pos);

    /// <summary>Boss room cell, or (-1, -1) if the floor has none (debug/test helper).</summary>
    public Vector2I BossRoomCell
    {
        get
        {
            if (_grid == null) return new Vector2I(-1, -1);
            for (int x = 0; x < GridSize; x++)
                for (int y = 0; y < GridSize; y++)
                    if (_grid[x, y] == 2) return new Vector2I(x, y);
            return new Vector2I(-1, -1);
        }
    }
    public HashSet<Vector2I> VisitedRooms => _visitedRooms;
    public HashSet<Vector2I> ClearedRooms => _clearedRooms;
    public Dictionary<Vector2I, RoomThemeType> RoomThemes => _roomThemes;
    public Vector2I CurrentRoomPos => _currentRoomPos;

    [Signal] public delegate void RoomEnteredEventHandler(Vector2I currentPos);
    [Signal] public delegate void BossHealthChangedEventHandler(string name, float current, float max);
    [Signal] public delegate void BossDefeatedEventHandler();

    // ── Enemy scenes ──
    private PackedScene _slimeEnemyScene;
    private PackedScene _flyEnemyScene;
    private PackedScene _chaserEnemyScene;
    private PackedScene _shooterEnemyScene;
    private PackedScene _chargerEnemyScene;
    private PackedScene _turretEnemyScene;
    private PackedScene _guardEnemyScene;
    private PackedScene _bossScene;
    private PackedScene _shadowWeaverScene;
    private PackedScene _veilSovereignScene;
    private PackedScene _trapdoorScene;

    private readonly GuestRooms _guests;
    public RoomManager() => _guests = new GuestRooms(this);

    // ── Themes ──
    private Dictionary<Vector2I, RoomThemeType> _roomThemes = new();

    // ── Player reference ──
    private Node2D _player;

    public override void _ExitTree() => GameEvents.HeroHit -= _guests.HeroHit;

    public override void _Ready()
    {
        Instance = this;
        GameEvents.HeroHit += _guests.HeroHit;

        _slimeEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/SlimeEnemy.tscn");
        _flyEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/FlyEnemy.tscn");
        _chaserEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/ChaserEnemy.tscn");
        _shooterEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/ShooterEnemy.tscn");
        _chargerEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/ChargerEnemy.tscn");
        _guardEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/GuardEnemy.tscn");
        _turretEnemyScene = GD.Load<PackedScene>("res://scenes/enemies/TurretEnemy.tscn");
        _bossScene = GD.Load<PackedScene>("res://scenes/bosses/BossEnemy.tscn");
        _shadowWeaverScene = GD.Load<PackedScene>("res://scenes/bosses/ShadowWeaverBoss.tscn");
        _veilSovereignScene = GD.Load<PackedScene>("res://scenes/bosses/VeilSovereignBoss.tscn");
        _trapdoorScene = GD.Load<PackedScene>("res://scenes/rooms/Trapdoor.tscn");

        var gm = GameManager.Instance;
        if (gm != null && gm.ShouldLoadSavedRun && gm.CachedSavedRun != null)
        {
            LoadSavedFloor(gm.CachedSavedRun);
            gm.ShouldLoadSavedRun = false;
        }
        else
        {
            // The run's seed decides this floor's layout and its pedestal items
            uint floorSeed = RunRng.Stream("floors").Randi();
            using (var rng = new RandomNumberGenerator { Seed = floorSeed }) GenerateFloor(rng, floorSeed);
            GD.Seed(floorSeed);   // only for looks and moment-to-moment behaviour; what is in a room has its own seed
            var station = gm?.ActiveStation;
            if (station != null) PlanPedestals(station);
            PreDrawRoomItems();
            // The boss's relic now too, or what the hero sees at the Swap Altar first would change it
            if (GuestRooms.Open) _bossRelic = DrawItem(BossRoomType);
            if (gm?.DarkFloor == true) DrawDarkRelics();
            if (BossDuels.Active != null) EnterDuel();
            else if (station?.AtBoss == true) EnterBeforeBoss();
            else EnterRoom(_currentRoomPos, "center");
        }
    }

    /// <summary>A showcase station's planned items, before the seed draws the rest.</summary>
    private void PlanPedestals(Station station)
    {
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
            {
                var cell = new Vector2I(x, y);
                bool start = cell == new Vector2I(GridCenter, GridCenter);
                if (_grid[x, y] == 0 || _grid[x, y] == 1 && !start || !station.Pedestals.TryGetValue(_grid[x, y], out var id)) continue;
                GameManager.Instance.ItemPool.Remove(id);
                _offers[cell] = id;
                _planned.Add(cell);
                if (start) _offers.SetPlace(cell, new Vector2(Room.RoomWidth / 2f + 170f, Room.RoomHeight / 2f - 90f));
            }
    }

    /// <summary>What a dark floor pays when its last fight is won: two relics to choose from that don't raise the hero's attacks. Drawn after everything else.</summary>
    private void DrawDarkRelics()
    {
        using var rng = RunRng.ForRoom("darkgift", DifficultyScaler.CurrentFloor, FloorPlan.Start);
        for (int i = 0; i < 2; i++)
            if (GameManager.Instance.ItemPool.DrawRelic(Items.ItemRole.Rest, DifficultyScaler.CurrentFloor, rng) is { } relic) _darkRelics.Add(relic.Id);
    }
    private readonly List<string> _darkRelics = new();
    private string _bossRelic = "";

    /// <summary>A showcase station at a boss: the room before it counts as won, and the hero stands in front of the boss's door.</summary>
    private void EnterBeforeBoss()
    {
        var boss = BossRoomCell;
        foreach (var (way, from) in new[] { (Vector2I.Up, "bottom"), (Vector2I.Down, "top"), (Vector2I.Left, "right"), (Vector2I.Right, "left") })
        {
            var before = boss - way;
            if (!HasRoomAt(before) || _grid[before.X, before.Y] == SecretRoomType) continue;
            _clearedRooms.Add(before);
            EnterRoom(before, from);
            return;
        }
        EnterRoom(_currentRoomPos, "center");
    }

    /// <summary>A boss fought again from the menu: the hero stands at a door of its room, and it comes when the screen is there.</summary>
    private void EnterDuel()
    {
        foreach (var (way, door) in new[] { (Vector2I.Down, "bottom"), (Vector2I.Up, "top"), (Vector2I.Left, "left"), (Vector2I.Right, "right") })
        {
            if (!HasRoomAt(BossRoomCell + way) || IsHiddenSecret(BossRoomCell + way)) continue;
            EnterRoom(BossRoomCell, GetOppositeDirection(door));
            return;
        }
    }

    private bool _bossWaits;

    public override void _PhysicsProcess(double delta)
    {
        if (!_bossWaits || UI.ScreenFader.Busy) return;
        _bossWaits = false;
        SpawnBoss(_currentRoom, _currentRoomPos);
    }

    private void LoadSavedFloor(SavedRunData data)
    {
        _grid = new int[GridSize, GridSize];
        for (int y = 0; y < 9; y++)
        {
            for (int x = 0; x < 9; x++)
            {
                _grid[x, y] = data.GridFlat[y * 9 + x];
            }
        }

        _visitedRooms.Clear();
        foreach (var v in data.VisitedRooms)
        {
            if (v.Length >= 2) _visitedRooms.Add(new Vector2I(v[0], v[1]));
        }

        _clearedRooms.Clear();
        foreach (var c in data.ClearedRooms)
        {
            if (c.Length >= 2) _clearedRooms.Add(new Vector2I(c[0], c[1]));
        }

        _roomThemes.Clear();
        foreach (var kvp in data.RoomThemes)
        {
            var parts = kvp.Key.Split(',');
            if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
            {
                _roomThemes[new Vector2I(x, y)] = (RoomThemeType)kvp.Value;
            }
        }

        _currentRoomPos = new Vector2I(data.CurrentRoomX, data.CurrentRoomY);
        ReadItemState(data);
        _guests.Read(data);

        // Restore the secret room: it counts as found once the player has been inside it
        _secretRoomPos = null;
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                if (_grid[x, y] == SecretRoomType) _secretRoomPos = new Vector2I(x, y);
        _secretRevealed = _secretRoomPos is Vector2I sp && _visitedRooms.Contains(sp);

        _restoring = true;
        EnterRoom(_currentRoomPos, "center");
        _restoring = false;

        // Restore loaded player stats
        _player = GetTree().GetFirstNodeInGroup("player") as Node2D;
        if (_player is Player.PlayerController pc)
        {
            pc.Stats.Coins = data.Coins;
            pc.Stats.Debt = data.Debt;
            pc.Stats.DebtHalf = data.DebtHalf;
            pc.Stats.Bombs = data.Bombs;
            pc.Stats.Keys = data.Keys;
            pc.Stats.EnemiesKilled = data.EnemiesKilled;
            pc.Stats.ItemsCollected = data.ItemsCollected;

            if (data.Version >= 2)
            {
                // Rebuild stats from the hero's base stats (already applied in the player's _Ready)
                // plus every relic and synergy, so saves follow balance changes and rename-proof ids.
                var relics = data.RelicKeys().ConvertAll(Items.ItemData.Find);   // ids (v3+) or names (v2)
                relics.RemoveAll(r => r == null);
                pc.Stats.SetLoadout(relics, data.SynergyIds ?? new List<string>(), pc.Hero);   // the HUD's tray is synced by Game once the HUD exists
                pc.Stats.CurrentHealth = Mathf.Clamp(data.CurrentHealth, 1, pc.Stats.MaxHealth);
                pc.Stats.KillCounter = data.KillCounter;
                pc.Stats.AttackCounter = data.AttackCounter;
                pc.Stats.PowerAttacks = data.PowerAttacks;
                pc.Stats.PowerHits = data.PowerHits;
            }
            else
            {
                // Version 1 saves had no loadout: their stored numbers become the new base stats
                var b = pc.Stats.Block;
                b.SetBase(Player.Stat.MaxHealth, data.MaxHealth);
                b.SetBase(Player.Stat.Damage, data.Damage);
                b.SetBase(Player.Stat.FireDelay, data.FireRate);
                b.SetBase(Player.Stat.MoveSpeed, data.MoveSpeed);
                b.SetBase(Player.Stat.ProjectileSpeed, data.ProjectileSpeed);
                b.SetBase(Player.Stat.Range, data.ProjectileRange);
                b.SetBase(Player.Stat.Multishot, data.Multishot);
                pc.Stats.Recalculate();
                pc.Stats.CurrentHealth = Mathf.Clamp(data.CurrentHealth, 1, pc.Stats.MaxHealth);
            }

            pc.Stats.Tally = data.Tally ?? new RunTally { Start = pc.Stats.CurrentHealth, Partial = true };

            // Familiars, auras and Wards follow the restored loadout
            Items.ItemEffects.SyncCompanions(pc);
            if (data.Wards >= 0) pc.Stats.Wards = data.Wards;
            pc.Stats.HeldTrinket = Items.TrinketData.FindById(data.HeldTrinketId);
            pc.Stats.HeldOmen = Items.OmenData.FindById(data.HeldOmenId);

            var active = Items.ActiveItemData.Find(data.ActiveItemKey());
            if (active != null)
            {
                pc.Stats.HeldActiveItem = active;
                pc.Stats.ActiveItemCharges = Mathf.Clamp(data.ActiveItemCharges, 0, active.MaxCharges);
            }

            pc.NotifyStatsChanged();
        }
        SpawnShopWares(_currentRoom, _currentRoomPos);
        if (_currentRoom.RoomType == GuestRooms.Type) _guests.Furnish(_currentRoom);
        SaveManager.SaveCurrentRun();
    }

    // ══════════════════════════════════════════════
    //  FLOOR GENERATION
    // ══════════════════════════════════════════════

    /// <summary>A new map. A boss right behind the start is no floor: with fewer than two fights on the way it is drawn again.</summary>
    private void GenerateFloor(RandomNumberGenerator rng, ulong seed)
    {
        for (int i = 0; i <= MostRedraws; i++)
        {
            DrawFloor(rng);
            if (FloorPlan.FightsBeforeBoss(_grid) >= FightsBeforeBoss) break;
        }
        _plan = null;
        if (!GuestRooms.Open) return;
        var guest = GuestRooms.PlaceOn(_grid, seed);
        if (guest.X < 0) return;
        _grid[guest.X, guest.Y] = GuestRooms.Type;
        _roomThemes[guest] = ChapterAccentTheme(DifficultyScaler.CurrentFloor);
    }
    private const int FightsBeforeBoss = 2, MostRedraws = 20;

    private void DrawFloor(RandomNumberGenerator rng)
    {
        _grid = new int[GridSize, GridSize];
        _roomThemes.Clear();
        var roomPositions = new List<Vector2I>();

        // Start room at center
        var start = new Vector2I(GridCenter, GridCenter);
        _grid[start.X, start.Y] = 1;
        _roomThemes[start] = RoomThemeType.Dungeon;
        roomPositions.Add(start);
        _currentRoomPos = start;

        int targetRooms = rng.RandiRange(MinRooms, MaxRooms);
        var candidates = new List<Vector2I>();
        AddNeighborCandidates(start, candidates, roomPositions);

        // Grow rooms from candidates
        while (roomPositions.Count < targetRooms && candidates.Count > 0)
        {
            int idx = rng.RandiRange(0, candidates.Count - 1);
            var pos = candidates[idx];
            candidates.RemoveAt(idx);

            // Allow natural branch connections (up to 3 neighbors) without dense 2x2 blocks
            if (CountAdjacentRooms(pos, roomPositions) <= 3 && !WouldCreate2x2(pos, roomPositions))
            {
                _grid[pos.X, pos.Y] = 1;

                // Each chapter is its own place: mostly its own areas, with the odd room from the
                // previous chapter. (Theme ids are historical: DesertTomb = Ossuary,
                // Spaceship = Astral Sanctum, SweetDessert = Blood Chapel.)
                int currentFloor = LookOf(DifficultyScaler.CurrentFloor);
                RoomThemeType[] floorWeightedThemes = currentFloor switch
                {
                    // Chapter II · Astral Sanctum
                    2 => new[] { RoomThemeType.Spaceship, RoomThemeType.Spaceship, RoomThemeType.Dungeon, RoomThemeType.Spaceship, RoomThemeType.Spaceship },
                    // Chapter III · The Veil Core
                    >= 3 => new[] { RoomThemeType.SweetDessert, RoomThemeType.SweetDessert, RoomThemeType.Spaceship, RoomThemeType.SweetDessert, RoomThemeType.SweetDessert },
                    // Chapter I · The Sunken Crypt
                    _ => new[] { RoomThemeType.Dungeon, RoomThemeType.Dungeon, RoomThemeType.DesertTomb, RoomThemeType.Dungeon, RoomThemeType.DesertTomb }
                };
                int themeIdx = (roomPositions.Count <= floorWeightedThemes.Length)
                    ? roomPositions.Count - 1
                    : rng.RandiRange(0, floorWeightedThemes.Length - 1);
                _roomThemes[pos] = floorWeightedThemes[themeIdx];

                roomPositions.Add(pos);
                AddNeighborCandidates(pos, candidates, roomPositions);
            }
        }

        // Place boss room at the farthest dead end from start
        Vector2I farthest = start;
        int maxDist = 0;
        foreach (var pos in roomPositions)
        {
            int dist = Mathf.Abs(pos.X - start.X) + Mathf.Abs(pos.Y - start.Y);
            int neighbors = CountAdjacentRooms(pos, roomPositions);
            if (dist > maxDist && neighbors == 1 && pos != start)
            {
                maxDist = dist;
                farthest = pos;
            }
        }
        // Rooms in a ring have no dead end: a floor without a boss could never be finished
        if (farthest == start) farthest = LongestWalk(roomPositions, start);
        if (farthest != start)
        {
            _grid[farthest.X, farthest.Y] = 2; // Boss room
            _roomThemes[farthest] = RoomThemeType.Dungeon;
        }

        // Treasure room, then shop (key-locked): each at another dead end. A small floor can run out
        // of dead ends, so fall back to the ordinary room with the fewest neighbours (never the
        // start room or a room next to the boss) — every floor has both.
        if (PickSpecialRoom(roomPositions, start) is { } treasurePos)
        {
            _grid[treasurePos.X, treasurePos.Y] = 3; // Treasure room
            _roomThemes[treasurePos] = ChapterAccentTheme(DifficultyScaler.CurrentFloor);
        }
        if (PickSpecialRoom(roomPositions, start) is { } shopPos)
        {
            _grid[shopPos.X, shopPos.Y] = 4; // Shop room
            _roomThemes[shopPos] = RoomThemeType.Dungeon;
        }

        PlaceSecretRoom(roomPositions, rng);

        GD.Print($"Floor generated with {roomPositions.Count} rooms" + (_secretRoomPos.HasValue ? " + 1 secret room" : ""));
    }

    /// <summary>
    /// Hides one secret room per floor in an empty cell next to ordinary rooms
    /// (never next to the boss room or the locked shop), preferring cells with the most neighbours.
    /// </summary>
    private void PlaceSecretRoom(List<Vector2I> roomPositions, RandomNumberGenerator rng)
    {
        _secretRoomPos = null;
        _secretRevealed = false;

        // Prefer cells touching the most rooms; a dead-end cell touching just one ordinary room
        // (not the start room) is the fallback so every floor still gets its secret
        var best = new List<Vector2I>();
        int bestNeighbors = 0;
        var start = new Vector2I(GridCenter, GridCenter);
        Vector2I[] dirs = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };

        for (int x = 0; x < GridSize; x++)
        {
            for (int y = 0; y < GridSize; y++)
            {
                if (_grid[x, y] != 0) continue;

                int neighbors = 0;
                bool forbidden = false;
                bool touchesStart = false;
                foreach (var d in dirs)
                {
                    var n = new Vector2I(x, y) + d;
                    if (!HasRoomAt(n)) continue;
                    int t = _grid[n.X, n.Y];
                    if (t == 2 || t == 4) { forbidden = true; break; }
                    if (n == start) touchesStart = true;
                    neighbors++;
                }
                if (forbidden || neighbors == 0) continue;
                if (neighbors == 1 && touchesStart) continue; // don't put a lone crack right in the first room

                if (neighbors > bestNeighbors)
                {
                    bestNeighbors = neighbors;
                    best.Clear();
                }
                if (neighbors == bestNeighbors) best.Add(new Vector2I(x, y));
            }
        }

        if (best.Count == 0) return;

        var pos = best[rng.RandiRange(0, best.Count - 1)];
        _grid[pos.X, pos.Y] = SecretRoomType;
        _roomThemes[pos] = ChapterAccentTheme(DifficultyScaler.CurrentFloor);
        _secretRoomPos = pos;
    }

    /// <summary>From floor 4 on the looks of the first three floors take turns.</summary>
    private static int LookOf(int floor) => (Mathf.Max(1, floor) - 1) % 3 + 1;

    /// <summary>
    /// The look for a chapter's special rooms (treasure, secret): Ossuary in the Sunken Crypt,
    /// Astral Sanctum on floor 2, Blood Chapel in the Veil Core.
    /// </summary>
    private static RoomThemeType ChapterAccentTheme(int floor) => LookOf(floor) switch
    {
        2 => RoomThemeType.Spaceship,
        >= 3 => RoomThemeType.SweetDessert,
        _ => RoomThemeType.DesertTomb
    };

    private bool IsHiddenSecret(Vector2I pos) =>
        _secretRoomPos is Vector2I s && s == pos && !_secretRevealed;

    /// <summary>
    /// Called by bombs when they explode. If the blast reaches a cracked secret wall in the
    /// current room, the wall is blown open and the secret room appears on the maps.
    /// </summary>
    public void OnBombExploded(Vector2 globalPos, float radius)
    {
        if (_currentRoom == null || !GodotObject.IsInstanceValid(_currentRoom)) return;
        if (!_currentRoom.TryRevealSecretNear(globalPos, radius)) return;

        _secretRevealed = true;
        GameEvents.RaiseSecretRoomRevealed();
        AudioManager.Instance?.PlaySfx(SfxType.DoorUnlock, 0.0f, 2.0f);
        AudioManager.Instance?.PlaySfx(SfxType.ItemFanfare, 0.0f, -4.0f);
        CameraShaker.Shake(0.35f);
        UI.HUD.Instance?.ShowEscalationBanner("SECRET CHAMBER REVEALED", "The veil cracks open · Hidden riches await", new Color(0.78f, 0.55f, 1.0f));

        // Refresh the minimap / full map so the "?" room appears
        EmitSignal(SignalName.RoomEntered, _currentRoomPos);
    }

    private bool WouldCreate2x2(Vector2I pos, List<Vector2I> rooms)
    {
        if (rooms.Contains(pos + Vector2I.Right) && rooms.Contains(pos + Vector2I.Up) && rooms.Contains(pos + Vector2I.Right + Vector2I.Up)) return true;
        if (rooms.Contains(pos + Vector2I.Left) && rooms.Contains(pos + Vector2I.Up) && rooms.Contains(pos + Vector2I.Left + Vector2I.Up)) return true;
        if (rooms.Contains(pos + Vector2I.Right) && rooms.Contains(pos + Vector2I.Down) && rooms.Contains(pos + Vector2I.Right + Vector2I.Down)) return true;
        if (rooms.Contains(pos + Vector2I.Left) && rooms.Contains(pos + Vector2I.Down) && rooms.Contains(pos + Vector2I.Left + Vector2I.Down)) return true;

        return false;
    }

    private void AddNeighborCandidates(Vector2I pos, List<Vector2I> candidates, List<Vector2I> existing)
    {
        Vector2I[] dirs = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };
        foreach (var dir in dirs)
        {
            var neighbor = pos + dir;
            if (neighbor.X >= 0 && neighbor.X < GridSize &&
                neighbor.Y >= 0 && neighbor.Y < GridSize &&
                !existing.Contains(neighbor) && !candidates.Contains(neighbor))
            {
                candidates.Add(neighbor);
            }
        }
    }

    private int CountAdjacentRooms(Vector2I pos, List<Vector2I> rooms)
    {
        int count = 0;
        Vector2I[] dirs = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };
        foreach (var dir in dirs)
        {
            if (rooms.Contains(pos + dir)) count++;
        }
        return count;
    }

    // ══════════════════════════════════════════════
    //  ROOM TRANSITIONS
    // ══════════════════════════════════════════════

    public void EnterRoom(Vector2I gridPos, string fromDirection)
    {
        // Remove old room
        if (_currentRoom != null)
        {
            _currentRoom.Leave();
            _currentRoom.QueueFree();
        }
        UI.RoomVeil.Drop();
        Player.PlayerController.Instance?.Stars?.Clear();
        Enemies.EnemyProjectile.ClearAll(GetTree());   // a bullet or a wave from the old room would hit without warning
        Bosses.GoliathShockwave.ClearAll(GetTree());

        _currentRoomPos = gridPos;

        // Create new room with assigned theme
        var room = new Room();
        room.Theme = _roomThemes.TryGetValue(gridPos, out var theme) ? theme : RoomThemeType.Dungeon;
        room.RoomType = _grid[gridPos.X, gridPos.Y];

        // Determine which doors exist based on neighboring rooms (an unfound secret room shows a cracked wall instead)
        room.HasTopDoor    = HasRoomAt(gridPos + Vector2I.Up) && !IsHiddenSecret(gridPos + Vector2I.Up);
        room.HasBottomDoor = HasRoomAt(gridPos + Vector2I.Down) && !IsHiddenSecret(gridPos + Vector2I.Down);
        room.HasLeftDoor   = HasRoomAt(gridPos + Vector2I.Left) && !IsHiddenSecret(gridPos + Vector2I.Left);
        room.HasRightDoor  = HasRoomAt(gridPos + Vector2I.Right) && !IsHiddenSecret(gridPos + Vector2I.Right);
        if (IsHiddenSecret(gridPos + Vector2I.Up))    room.SecretWalls.Add("top");
        if (IsHiddenSecret(gridPos + Vector2I.Down))  room.SecretWalls.Add("bottom");
        if (IsHiddenSecret(gridPos + Vector2I.Left))  room.SecretWalls.Add("left");
        if (IsHiddenSecret(gridPos + Vector2I.Right)) room.SecretWalls.Add("right");

        // Determine door target room types for doorway heraldry (Boss, Treasure, Shop)
        SetDoorTargetType(room, "top", gridPos + Vector2I.Up);
        SetDoorTargetType(room, "bottom", gridPos + Vector2I.Down);
        SetDoorTargetType(room, "left", gridPos + Vector2I.Left);
        SetDoorTargetType(room, "right", gridPos + Vector2I.Right);

        // Check door lock state (Shop room 4 requires a key to enter)
        CheckDoorLockState(room, gridPos, "top", gridPos + Vector2I.Up);
        CheckDoorLockState(room, gridPos, "bottom", gridPos + Vector2I.Down);
        CheckDoorLockState(room, gridPos, "left", gridPos + Vector2I.Left);
        CheckDoorLockState(room, gridPos, "right", gridPos + Vector2I.Right);

        AddChild(room);
        _currentRoom = room;

        // Connect door signals
        room.DoorEntered += OnDoorEntered;

        // Move player to correct spawn position
        _player = GetTree().GetFirstNodeInGroup("player") as Node2D;
        if (_player != null)
        {
            string oppositeDir = GetOppositeDirection(fromDirection);
            // Continue in an open fight: at a door, because stones or the boss can stand in the middle of the room
            if (_restoring && _grid[gridPos.X, gridPos.Y] is 1 or 2 && !_clearedRooms.Contains(gridPos) && gridPos != new Vector2I(GridCenter, GridCenter))
                oppositeDir = room.HasBottomDoor ? "bottom" : room.HasTopDoor ? "top" : room.HasLeftDoor ? "left" : "right";
            _player.GlobalPosition = room.GetPlayerSpawnPosition(oppositeDir);
        }

        _visitedRooms.Add(gridPos);
        _offers.NewVisit();

        // Check if room was previously cleared
        if (_clearedRooms.Contains(gridPos) || gridPos == new Vector2I(GridCenter, GridCenter))
        {
            room.SetCleared();
        }
        else
        {
            room.RoomCleared += () =>
            {
                if (_grid[gridPos.X, gridPos.Y] == 1) PayHero(room, room.LastFoeAt, RoomShare());
                _clearedRooms.Add(gridPos);
                // Award 1 Active Item charge pip upon clearing a room!
                if (_player is Player.PlayerController pc)
                {
                    pc.AddActiveItemCharge(1);
                }
                RollRoomDrop(room, gridPos);
                if (_grid[gridPos.X, gridPos.Y] != 1) return;
                _guests.FightWon(room, gridPos);
                if (_darkRelics.Count == 0 || FightLeft) return;
                Give(room, new Gift(gridPos, FloorPlan.DarkGift, _darkRelics[0], _darkRelics.Count > 1 ? _darkRelics[1] : ""));
                _darkRelics.Clear();
            };
            int roomType = _grid[gridPos.X, gridPos.Y];
            SpawnRoomContent(room, roomType);
        }

        // If treasure room and item wasn't taken yet, spawn pedestal
        if (_grid[gridPos.X, gridPos.Y] == 3)
        {
            SpawnTreasurePedestal(room, gridPos);
        }

        // The keys, worn into the floor of the very first room
        if (gridPos == new Vector2I(GridCenter, GridCenter) && DifficultyScaler.CurrentFloor == 1 && UI.FloorKeys.Wanted)
            room.AddChild(new UI.FloorKeys { Position = new Vector2(Room.RoomWidth / 2f, Room.RoomHeight / 2f + 80f) });

        // The way down stays open in a beaten boss's room
        if (_grid[gridPos.X, gridPos.Y] == 2 && _clearedRooms.Contains(gridPos)) OpenWayDown(room);

        // A pedestal item left behind (secret room, boss reward) waits where it was until taken
        if (_grid[gridPos.X, gridPos.Y] != 4 && _offers.Has(gridPos))
            SpawnTreasurePedestal(room, gridPos, _offers.PlaceOf(gridPos) ?? DefaultPedestalPos(_grid[gridPos.X, gridPos.Y]));

        // Active items the player swapped out here lie where they were dropped
        if (_droppedActives.TryGetValue(gridPos, out var dropped))
        {
            foreach (var d in dropped.ToArray()) SpawnDroppedActive(room, gridPos, d.Id, d.Charges, d.Pos);
        }

        // Rooms cleared earlier may still hold a trinket/Omen drop that wasn't picked up
        // (the shop puts its own on the counter, with a price)
        if (_grid[gridPos.X, gridPos.Y] != 4 && _roomDrops.TryGetValue(gridPos, out var drop) && !_takenDrops.Contains(gridPos))
        {
            SpawnRoomDrop(room, gridPos, drop);
        }

        foreach (var gift in _gifts) if (gift.Cell == gridPos && !gift.Taken) SpawnGift(room, gift);

        if (!_restoring) SpawnShopWares(room, gridPos);
        if (!_restoring && room.RoomType == GuestRooms.Type) _guests.Furnish(room);

        EmitSignal(SignalName.RoomEntered, gridPos);
        GameEvents.RaiseRoomEntered(gridPos.X, gridPos.Y, _grid[gridPos.X, gridPos.Y]);
        if (!_restoring) SaveManager.SaveCurrentRun();
    }

    private bool _restoring;   // a saved run is being read: the hero has no relics yet, so nothing may be priced or saved

    // ── Pedestal items (seeded pools) ──
    private readonly RoomOffers _offers = new();
    private readonly HashSet<Vector2I> _planned = new();   // a showcase chose these: nothing beside them
    /// <summary>Where a treasure room's two pedestals stand, seen from its middle: no straight way from a door touches one.</summary>
    private static readonly Vector2[] PairPlaces = { new(-90f, -60f), new(90f, -60f) };
    private readonly Dictionary<Vector2I, int> _heartsDropped = new();
    public const int MostHearts = 2;

    /// <summary>An ordinary foe wants to leave a heart: false when this room has given all of its own. Leaving the room doesn't change that.</summary>
    public bool TakeHeartDrop()
    {
        int given = _heartsDropped.GetValueOrDefault(_currentRoomPos);
        if (given >= MostHearts) return false;
        _heartsDropped[_currentRoomPos] = given + 1;
        return true;
    }
    private readonly Dictionary<Vector2I, List<(string Id, int Charges, Vector2 Pos)>> _droppedActives = new(); // id prefixed "kind|"

    /// <summary>"visited/total rooms | current room type" (debug/test helper).</summary>
    /// <summary>"drops=N taken=N left=N": waiting room drops, picked-up drops, items left behind (debug/test helper).</summary>
    public string DebugDropState()
    {
        int left = 0;
        foreach (var kv in _droppedActives) left += kv.Value.Count;
        return $"drops={_roomDrops.Count} taken={_takenDrops.Count} left={left}";
    }

    /// <summary>Room counts by type, [rooms, boss, treasure, shop] (debug/test helper).</summary>
    public int[] DebugRoomTypeCounts()
    {
        var c = new int[4];
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
            {
                int type = _grid[x, y];
                if (type != 0) c[0]++;
                if (type is 2 or 3 or 4) c[type - 1]++;
            }
        return c;
    }

    /// <summary>Grid position of the first room of a type (2 boss, 3 treasure, 4 shop), or (-1, -1) (debug/test helper).</summary>
    public Vector2I DebugFindRoom(int type)
    {
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                if (_grid[x, y] == type) return new Vector2I(x, y);
        return new Vector2I(-1, -1);
    }

    /// <summary>Draws a new floor from a seed without entering it, and returns its grid (debug/test helper).</summary>
    public string DebugGenerateFloor(int seed)
    {
        using var rng = new RandomNumberGenerator { Seed = (ulong)seed };
        GenerateFloor(rng, (ulong)seed);
        return DebugLayout();
    }

    /// <summary>The floor's grid, secret room included, one digit per cell (debug/test helper).</summary>
    public string DebugLayout()
    {
        var sb = new System.Text.StringBuilder();
        for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++) sb.Append(_grid[x, y]);
        return sb.ToString();
    }

    /// <summary>The plan of every fight, one line each: "x,y layout group foes" (debug/test helper).</summary>
    public string DebugPlan() => string.Join("\n", System.Linq.Enumerable.Select(Plan, p => $"{p.Key.X},{p.Key.Y} {p.Value}"));

    /// <summary>The map and the plan a seed gives on a floor, without entering it: the map on the first line (debug/test helper).</summary>
    public string DebugPlanFor(int seed, int floor, int mode)
    {
        string map = DebugGenerateFloor(seed * 100 + floor);
        _plan = FloorPlan.Make((ulong)seed, floor, _grid, (DifficultyMode)mode);
        return $"{map} {FloorPlan.FightsBeforeBoss(_grid)}\n{DebugPlan()}";
    }

    public string[] DebugLayoutIds() => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(Environments.RoomLayoutCatalog.All, l => l.Id));

    /// <summary>Puts a layout and a group into a room before it is entered; no group: only the stones (debug/test helper).</summary>
    public void DebugPlanRoom(Vector2I cell, string layout, string group, bool flipX, bool flipY)
    {
        using var rng = RunRng.ForRoom("debug", DifficultyScaler.CurrentFloor, cell);
        var found = Environments.RoomLayoutCatalog.Find(layout);
        Plan[cell] = EncounterCatalog.Find(group) is { } e
            ? FloorPlan.Room(found, flipX, flipY, e, false, DifficultyScaler.CurrentFloor, DifficultyScaler.CurrentMode, rng)
            : new RoomPlan(found, flipX, flipY, EncounterCatalog.All[0], false, System.Array.Empty<(FoeKind, Vector2)>());
        _clearedRooms.Remove(cell);
    }

    /// <summary>Where foes may stand in the room of the plan (debug/test helper).</summary>
    public Vector2[] DebugFoePlaces(Vector2I cell) => Plan[cell].Layout.FoePlaces(Plan[cell].FlipX, Plan[cell].FlipY).ToArray();
    public Vector2 DebugRewardPlace(Vector2I cell) => Plan[cell].RewardPlace;

    /// <summary>Enemies and obstacles of the current room (debug/test helper).</summary>
    public string DebugRoomContent() => _currentRoom?.DebugContent() ?? "";

    /// <summary>The trinket, Omen or bargain rolled for a room, "" if none (debug/test helper).</summary>
    public string DebugRoomDrop(int x, int y) => _roomDrops.TryGetValue(new Vector2I(x, y), out var d) ? d : "";

    public string DebugMapState()
    {
        int total = 0;
        for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++) if (_grid[x, y] != 0) total++;
        return $"{_visitedRooms.Count}/{total}|{_grid[_currentRoomPos.X, _currentRoomPos.Y]}";
    }

    /// <summary>The item id waiting in a room ("" if none) — debug/test helper.</summary>
    public string RoomItemAt(int x, int y) => _offers[new Vector2I(x, y)];

    public int DebugFightsBeforeBoss() => FloorPlan.FightsBeforeBoss(_grid);

    /// <summary>All of this floor's pedestal items as "x,y=id", or "x,y=id+id" where the hero chooses (debug/test helper).</summary>
    public string DebugRoomItems() => _offers.Text((cell, id) => $"{cell.X},{cell.Y}={id}{(_offers.Second(cell) is { Length: > 0 } other ? "+" + other : "")}");

    /// <summary>Where a room type's pedestal stands (used when a saved run doesn't know).</summary>
    private static Vector2 DefaultPedestalPos(int roomType)
    {
        float cx = Room.RoomWidth / 2.0f, cy = Room.RoomHeight / 2.0f;
        return roomType == SecretRoomType ? new Vector2(cx, cy - 20.0f)
             : roomType == 3 ? new Vector2(cx, cy)
             : new Vector2(cx, cy + 75.0f); // boss reward
    }

    /// <summary>This floor's pedestal items with their room type, "type:id;..." (3 treasure, 4 shop,
    /// 5 secret) — debug/test helper used by the showcase seed search.</summary>
    public string DebugRoomItemsTyped() => _offers.Text((cell, id) => $"{_grid[cell.X, cell.Y]}:{id}");

    // ── Trinket and Omen drops from cleared rooms (seeded per room) ──
    public const float TrinketDropChance = 0.07f, OmenDropChance = 0.10f;
    private readonly Dictionary<Vector2I, string> _roomDrops = new();   // "trinket|id" / "omen|id" / "curse|id"; in the shop, the trinket for sale
    private readonly HashSet<Vector2I> _takenDrops = new();
    private readonly HashSet<string> _soldWares = new();                   // this floor's shop: "Heart", "Bomb", "Key", "omen"

    private void RollRoomDrop(Room room, Vector2I gridPos)
    {
        int type = _grid[gridPos.X, gridPos.Y];
        if (type != 1 || _roomDrops.ContainsKey(gridPos)) return; // ordinary combat rooms only
        using var rng = RunRng.ForRoom("drop", DifficultyScaler.CurrentFloor, gridPos);
        float r = rng.Randf();
        string drop = null;
        if (r < TrinketDropChance) { var t = DrawTrinket(rng); if (t != null) drop = "trinket|" + t.Id; }
        else if (r < TrinketDropChance + OmenDropChance) { var o = DrawOmen(rng); if (o != null) drop = "omen|" + o.Id; }
        if (drop == null) return;
        _roomDrops[gridPos] = drop;
        SpawnRoomDrop(room, gridPos, drop);
    }

    /// <summary>A trinket that isn't held, unlocked and not yet seen this run (null if none left).</summary>
    public static Items.TrinketData DrawTrinket(RandomNumberGenerator rng)
    {
        var list = Items.TrinketData.Catalog.FindAll(t => ItemUnlocks.IsAvailable(t.Id));
        if (!list.Exists(IsFree)) return null;
        // Drawn from the whole list until one is free, so a trinket found earlier only changes this draw
        // when it is the very one that would have come up
        Items.TrinketData pick;
        do pick = list[rng.RandiRange(0, list.Count - 1)]; while (!IsFree(pick));
        GameManager.Instance?.ItemPool?.Remove(pick.Id);
        return pick;
    }
    private static bool IsFree(Items.TrinketData t) => t.Id != Player.PlayerController.Instance?.Stats.HeldTrinket?.Id && GameManager.Instance?.ItemPool?.IsRemoved(t.Id) != true;
    /// <summary>How many trinkets this run could still find.</summary>
    public static int TrinketsLeft() => Items.TrinketData.Catalog.FindAll(t => ItemUnlocks.IsAvailable(t.Id) && IsFree(t)).Count;
    public static bool HasOmens => Items.OmenData.Catalog.Exists(o => ItemUnlocks.IsAvailable(o.Id));

    /// <summary>Any unlocked Omen (they may repeat).</summary>
    public static Items.OmenData DrawOmen(RandomNumberGenerator rng)
    {
        var list = Items.OmenData.Catalog.FindAll(o => ItemUnlocks.IsAvailable(o.Id));
        return list.Count == 0 ? null : list[rng.RandiRange(0, list.Count - 1)];
    }

    private void SpawnRoomDrop(Room room, Vector2I gridPos, string drop)
    {
        var scene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        if (scene == null) return;
        var parts = drop.Split('|');
        var ped = scene.Instantiate<Items.ItemPedestal>();
        if (parts[0] == "trinket") ped.Trinket = Items.TrinketData.FindById(parts[1]);
        else if (parts[0] == "curse") ped.Item = Items.ItemData.FindById(parts[1]);
        else ped.Omen = Items.OmenData.FindById(parts[1]);
        if (ped.ItemId == "") { ped.QueueFree(); return; }
        ped.Position = parts[0] == "curse"
            ? new Vector2(Room.RoomWidth / 2.0f + 150.0f, Room.RoomHeight / 2.0f - 20.0f)   // beside the secret room's relic
            : Plan.TryGetValue(gridPos, out var plan) ? plan.RewardPlace   // stones can stand in the middle
            : new Vector2(Room.RoomWidth / 2.0f, Room.RoomHeight / 2.0f);
        ped.Collected += () => _takenDrops.Add(gridPos);
        room.CallDeferred(Node.MethodName.AddChild, ped);
    }

    /// <summary>Asks the minimap and the full map to redraw (e.g. after the secret room got marked).</summary>
    public void RefreshMaps() => EmitSignal(SignalName.RoomEntered, _currentRoomPos);

    /// <summary>Rite Candle: every free item pedestal in this room gets a new item from the room's pool.</summary>
    public int RerollPedestals()
    {
        if (_currentRoom == null) return 0;
        var pool = GameManager.Instance?.ItemPool ?? new Items.ItemPool();
        var rng = RunRng.Stream("items");
        float luck = (GetTree().GetFirstNodeInGroup("player") as Player.PlayerController)?.Stats.Luck ?? 0f;
        int n = 0;
        foreach (Node child in _currentRoom.GetChildren())
        {
            if (child is not Items.ItemPedestal ped || !ped.CanReroll) continue;
            // A reroll always changes the item (a few tries; plain stat relics can come back as filler)
            Items.ItemData relic = null; Items.ActiveItemData active = null;
            var role = ped.HasOther ? ped.Role : Items.ItemRole.None;   // two to choose from stay of one kind
            for (int attempt = 0; attempt < 4; attempt++)
            {
                pool.Draw(PoolForRoom(_grid[_currentRoomPos.X, _currentRoomPos.Y]), DifficultyScaler.CurrentFloor, luck, rng, out relic, out active, role);
                if ((relic?.Id ?? active?.Id) != ped.ItemId) break;
            }
            if (relic == null && active == null) continue;   // that role has run out: it stays
            ped.ReplaceItem(relic, active);
            if (ped.Slot >= 0) _offers.Put(_currentRoomPos, ped.Slot, ped.ItemId);
            n++;
        }
        return n;
    }

    // ── What a promise or a dark floor paid: beside the room's own drop, and it waits like one ──
    public sealed class Gift(Vector2I cell, int slot, string id, string other)
    {
        public readonly Vector2I Cell = cell;
        public readonly int Slot = slot;
        public string Id = id, Other = other;   // two to choose from, or "" for one alone
        public bool Taken;
    }
    private readonly List<Gift> _gifts = new();

    /// <summary>An ordinary fight that isn't won is left on this floor.</summary>
    public bool FightLeft => System.Linq.Enumerable.Any(Plan.Keys, c => !_clearedRooms.Contains(c));

    public void Give(Room room, Gift gift)
    {
        _gifts.Add(gift);
        SpawnGift(room, gift);
    }

    private void SpawnGift(Room room, Gift gift)
    {
        var scene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        Items.ItemPedestal Put(string id, int place, System.Action<string> replaced)
        {
            var ped = scene.Instantiate<Items.ItemPedestal>();
            ped.Trinket = Items.TrinketData.FindById(id);
            ped.Omen = Items.OmenData.FindById(id);
            if (ped.Trinket == null && ped.Omen == null) AssignItem(ped, id);
            ped.Position = Plan[gift.Cell].GiftPlace(place);
            ped.HasOther = gift.Other != "";
            ped.Collected += () => gift.Taken = true;
            ped.Replaced += replaced;
            room.CallDeferred(Node.MethodName.AddChild, ped);
            return ped;
        }
        var first = Put(gift.Id, gift.Slot, id => gift.Id = id);
        if (gift.Other == "") return;
        var second = Put(gift.Other, gift.Slot + 1, id => gift.Other = id);
        first.Collected += second.Crumble;
        second.Collected += first.Crumble;
    }

    /// <summary>"guest kind|cell|used|rings|fight left" and every gift (debug/test helper).</summary>
    public string DebugGuest() => $"{GuestRooms.Kind}|{DebugFindRoom(GuestRooms.Type)}|{_guests.State.Used}|{_guests.State.Rings}|{FightLeft}|{_guests.State.Stake}|{_guests.State.Hits}|{string.Join(",", _guests.State.Swaps)}|{_guests.State.Seen}";
    /// <summary>What this floor's boss will leave (debug/test helper).</summary>
    public string DebugBossRelic() => _bossRelic;
    /// <summary>What the last fight of a dark floor will pay (debug/test helper).</summary>
    public string DebugDarkRelics() => string.Join("+", _darkRelics);
    /// <summary>The plan of another seed's floor as it would be on the dark way (debug/test helper).</summary>
    public string DebugDarkPlanFor(int seed, int floor, int mode)
    {
        DebugPlanFor(seed, floor, mode);
        FloorPlan.Darken(_plan, (ulong)seed, floor);
        return DebugPlan();
    }
    public string DebugGuestKind(string seed, int floor) => GuestRooms.KindOn(ulong.Parse(seed), floor);
    public int DebugHitsAllowed(int hero, int floor) => GuestRooms.HitsAllowed(CharacterCatalog.Get((PlayerClass)hero), floor);
    public string[] DebugAnswers(string relic, bool heartsFixed) => System.Linq.Enumerable.ToArray(GuestRooms.DebugAnswers(relic, heartsFixed));
    /// <summary>"id|rarity|tags" of every relic.</summary>
    public string[] DebugRelics() => Items.ItemData.ItemCatalog.ConvertAll(r => $"{r.Id}|{(int)r.Quality}|{(int)r.Tags}").ToArray();
    public string DebugGifts() => string.Join(";", _gifts.ConvertAll(g => $"{g.Cell.X},{g.Cell.Y}={g.Id}{(g.Other != "" ? "+" + g.Other : "")}{(g.Taken ? " taken" : "")}"));
    public Vector2[] DebugGiftPlaces(string layout, bool flipX, bool flipY) => Environments.RoomLayoutCatalog.Find(layout).GiftPlaces(flipX, flipY).ToArray();
    public Vector2 DebugRewardPlaceOf(string layout, bool flipX, bool flipY) => Environments.RoomLayoutCatalog.Find(layout).RewardPlace(flipX, flipY);

    /// <summary>Omen of the Lantern: every room of this floor (secret included) appears on the maps.</summary>
    public void RevealWholeMap()
    {
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                if (_grid[x, y] != 0) _visitedRooms.Add(new Vector2I(x, y));
        _secretRevealed = _secretRoomPos.HasValue;
        EmitSignal(SignalName.RoomEntered, _currentRoomPos);
    }

    /// <summary>Omen of the Gate: walk into the first room of a type (3 treasure); false if none.</summary>
    public bool TeleportToRoomType(int roomType)
    {
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                if (_grid[x, y] == roomType && new Vector2I(x, y) != _currentRoomPos)
                {
                    CallDeferred(MethodName.EnterRoom, new Vector2I(x, y), "center");
                    return true;
                }
        return false;
    }

    /// <summary>Spawns a pedestal (Treasure pool) in the current room — Omen of Plenty.</summary>
    public void SpawnBonusPedestal(Vector2 globalPos)
    {
        var scene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        if (scene == null || _currentRoom == null) return;
        var ped = scene.Instantiate<Items.ItemPedestal>();
        ped.RequiresPlayerExit = true;
        _currentRoom.CallDeferred(Node.MethodName.AddChild, ped);
        ped.Position = globalPos - _currentRoom.GlobalPosition;
    }

    private static Items.ItemPools PoolForRoom(int roomType) =>
        roomType == 4 ? Items.ItemPools.Shop : roomType == SecretRoomType ? Items.ItemPools.Secret : Items.ItemPools.Treasure;

    /// <summary>The item for a room's pedestal: drawn from the run's pools the first time, then remembered.</summary>
    private string ItemForRoom(Vector2I gridPos)
    {
        if (_offers.Has(gridPos)) return _offers[gridPos];
        var gm = GameManager.Instance;
        var pool = gm?.ItemPool ?? new Items.ItemPool();

        // Showcase demo: floor 1's pedestals hold the planned items (so the synergies happen on cue)
        int roomType = _grid[gridPos.X, gridPos.Y];
        if (gm?.DemoMode == true && gm.ActiveStation == null && DifficultyScaler.CurrentFloor == 1
            && GameManager.ShowcaseItems.TryGetValue(roomType, out var planned) && !pool.IsRemoved(planned))
        {
            pool.Remove(planned);
            _planned.Add(gridPos);
            return _offers[gridPos] = planned;
        }
        return _offers[gridPos] = DrawItem(roomType);
    }

    private string DrawItem(int roomType)
    {
        float luck = (GetTree().GetFirstNodeInGroup("player") as Player.PlayerController)?.Stats.Luck ?? 0f;
        (GameManager.Instance?.ItemPool ?? new Items.ItemPool()).Draw(PoolForRoom(roomType), DifficultyScaler.CurrentFloor, luck, RunRng.Stream("items"), out var relic, out var active);
        return active?.Id ?? relic?.Id ?? "";
    }

    /// <summary>Draws every item room's pedestal item right after the floor is generated, in grid
    /// order, so a seed decides the items no matter which way the player walks.</summary>
    private void PreDrawRoomItems()
    {
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
            {
                int t = _grid[x, y];
                if (t == 3 || t == 4 || t == SecretRoomType) ItemForRoom(new Vector2I(x, y));
            }

        // Then the other item of each treasure room, of the same role. After all first ones, so it takes none of theirs
        var pool = GameManager.Instance?.ItemPool;
        if (pool == null) return;
        int floor = DifficultyScaler.CurrentFloor;
        float luck = (GetTree().GetFirstNodeInGroup("player") as Player.PlayerController)?.Stats.Luck ?? 0f;
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
            {
                var cell = new Vector2I(x, y);
                if (_grid[x, y] != 3 || _planned.Contains(cell)) continue;
                using var rng = RunRng.ForRoom("second", floor, cell);
                pool.Draw(Items.ItemPools.Treasure, floor, luck, rng, out var relic, out var active, RoleOf(_offers[cell]));
                if ((active?.Id ?? relic?.Id) is { } id) _offers.Put(cell, 1, id);
            }
    }

    private static Items.ItemRole RoleOf(string id) => Items.ActiveItemData.FindById(id)?.Role ?? Items.ItemData.FindById(id)?.Role ?? Items.ItemRole.Attack;

    /// <summary>Puts a room's item on a pedestal (relic or active, chosen by id).</summary>
    private static void AssignItem(Items.ItemPedestal pedestal, string id)
    {
        var active = Items.ActiveItemData.FindById(id);
        if (active != null) pedestal.ActiveItem = active;
        else pedestal.Item = Items.ItemData.FindById(id);
    }

    private void SpawnTreasurePedestal(Room room, Vector2I gridPos, Vector2? customPosition = null)
    {
        if (!_offers.Show(gridPos)) return;
        var pedestalScene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        if (pedestalScene == null) return;

        Vector2 at = customPosition ?? new Vector2(Room.RoomWidth / 2.0f, Room.RoomHeight / 2.0f);
        _offers.SetPlace(gridPos, at);
        Items.ItemPedestal Pedestal(int slot, string id, Vector2 place)
        {
            var pedestal = pedestalScene.Instantiate<Items.ItemPedestal>();
            pedestal.Position = place;
            pedestal.Slot = slot;
            AssignItem(pedestal, id);
            // Once taken it never comes back; until then it waits in the room
            pedestal.Collected += () => _offers.Take(gridPos);
            room.CallDeferred(Node.MethodName.AddChild, pedestal);
            return pedestal;
        }

        string own = ItemForRoom(gridPos), other = _offers.Second(gridPos);
        if (other == "") { Pedestal(0, own, at); return; }
        var left = Pedestal(0, own, at + PairPlaces[0]);
        var right = Pedestal(1, other, at + PairPlaces[1]);
        left.HasOther = right.HasOther = true;
        left.Collected += right.Crumble;
        right.Collected += left.Crumble;
    }

    /// <summary>Called by a pedestal when the player swaps an active item: the old one stays here.</summary>
    public void RegisterDroppedActive(string id, int charges, Vector2 localPos) => RegisterDropped("active", id, charges, localPos);

    /// <summary>Called when the player swaps an active item, trinket or Omen: the old one stays here.</summary>
    public void RegisterDropped(string kind, string id, int charges, Vector2 localPos)
    {
        string key = kind + "|" + id;
        if (!_droppedActives.TryGetValue(_currentRoomPos, out var list)) _droppedActives[_currentRoomPos] = list = new();
        list.Add((key, charges, localPos));
        if (_currentRoom != null) SpawnDroppedActive(_currentRoom, _currentRoomPos, key, charges, localPos, playerStandingOnIt: true);
    }

    private void SpawnDroppedActive(Room room, Vector2I gridPos, string key, int charges, Vector2 pos, bool playerStandingOnIt = false)
    {
        var parts = key.Split('|');
        string kind = parts.Length == 2 ? parts[0] : "active", itemId = parts.Length == 2 ? parts[1] : key;
        string id = key;
        var pedestalScene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        if (pedestalScene == null) return;
        var pedestal = pedestalScene.Instantiate<Items.ItemPedestal>();
        switch (kind)
        {
            case "trinket": pedestal.Trinket = Items.TrinketData.FindById(itemId); break;
            case "omen": pedestal.Omen = Items.OmenData.FindById(itemId); break;
            default: pedestal.ActiveItem = Items.ActiveItemData.FindById(itemId); break;
        }
        if (pedestal.ItemId == "") { pedestal.QueueFree(); return; }
        pedestal.DroppedCharges = charges;
        pedestal.RequiresPlayerExit = playerStandingOnIt; // don't snap it straight back up
        pedestal.Position = pos;
        pedestal.Collected += () =>
        {
            if (_droppedActives.TryGetValue(gridPos, out var list))
                list.RemoveAll(d => d.Id == id && d.Pos == pos);
        };
        room.CallDeferred(Node.MethodName.AddChild, pedestal);
    }

    /// <summary>Writes this floor's pedestal state into a save.</summary>
    public void WriteItemState(SavedRunData data)
    {
        _offers.Write(data);
        // Room drops (trinkets, Omens, the secret room's bargain) and items swapped out and left behind
        foreach (var kv in _roomDrops) data.RoomDrops[$"{kv.Key.X},{kv.Key.Y}"] = kv.Value;
        foreach (var p in _takenDrops) data.TakenDrops.Add(new[] { p.X, p.Y });
        data.SoldWares.AddRange(_soldWares);
        _guests.Write(data);
        data.DarkRelics.AddRange(_darkRelics);
        data.BossRelic = _bossRelic;
        foreach (var g in _gifts) data.Gifts.Add($"{g.Cell.X},{g.Cell.Y}|{g.Slot}|{g.Id}|{g.Other}|{g.Taken}");
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var kv in _droppedActives)
            foreach (var d in kv.Value)
                data.DroppedItems.Add(string.Join("|", $"{kv.Key.X},{kv.Key.Y}", d.Id, d.Charges.ToString(inv), d.Pos.X.ToString(inv), d.Pos.Y.ToString(inv)));
    }

    internal static bool TryParseCell(string key, out Vector2I cell)
    {
        cell = default;
        var parts = key.Split(',');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y)) return false;
        cell = new Vector2I(x, y);
        return true;
    }

    private void ReadItemState(SavedRunData data)
    {
        _offers.Read(data);

        _roomDrops.Clear();
        _takenDrops.Clear();
        _soldWares.Clear();
        _soldWares.UnionWith(data.SoldWares ?? new List<string>());
        _droppedActives.Clear();
        _gifts.Clear();
        _bossRelic = data.BossRelic ?? "";
        _darkRelics.Clear();
        _darkRelics.AddRange(data.DarkRelics ?? new List<string>());
        foreach (var s in data.Gifts ?? new List<string>())
            if (s.Split('|') is { Length: 5 } g && TryParseCell(g[0], out var at) && int.TryParse(g[1], out int slot) && slot is >= 0 and < Environments.RoomLayout.Gifts && Plan.ContainsKey(at))
                _gifts.Add(new Gift(at, slot, g[2], g[3]) { Taken = g[4] == "True" });
        foreach (var kv in data.RoomDrops ?? new Dictionary<string, string>())
            if (TryParseCell(kv.Key, out var cell)) _roomDrops[cell] = kv.Value;
        foreach (var t in data.TakenDrops ?? new List<int[]>())
            if (t.Length >= 2) _takenDrops.Add(new Vector2I(t[0], t[1]));
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var s in data.DroppedItems ?? new List<string>())
        {
            // "x,y|kind|id|charges|px|py"
            var p = s.Split('|');
            if (p.Length != 6 || !TryParseCell(p[0], out var cell)) continue;
            if (!int.TryParse(p[3], System.Globalization.NumberStyles.Integer, inv, out int charges)
                || !float.TryParse(p[4], System.Globalization.NumberStyles.Float, inv, out float px)
                || !float.TryParse(p[5], System.Globalization.NumberStyles.Float, inv, out float py)) continue;
            if (!_droppedActives.TryGetValue(cell, out var list)) _droppedActives[cell] = list = new();
            list.Add((p[1] + "|" + p[2], charges, new Vector2(px, py)));
        }
    }

    /// <summary>The room with the longest walk from the start. No other room can lie behind it.</summary>
    private static Vector2I LongestWalk(List<Vector2I> rooms, Vector2I start)
    {
        var seen = new List<Vector2I> { start };
        for (int i = 0; i < seen.Count; i++)
            foreach (var d in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
                if (rooms.Contains(seen[i] + d) && !seen.Contains(seen[i] + d)) seen.Add(seen[i] + d);
        return seen[^1];
    }

    /// <summary>A dead end for a special room, else the ordinary room with the fewest neighbours that
    /// isn't the start room or next to the boss room. Null only if no ordinary room is left.</summary>
    private Vector2I? PickSpecialRoom(List<Vector2I> roomPositions, Vector2I start)
    {
        Vector2I? best = null;
        int bestNeighbours = int.MaxValue;
        foreach (var pos in roomPositions)
        {
            if (pos == start || _grid[pos.X, pos.Y] != 1) continue;
            int n = CountAdjacentRooms(pos, roomPositions);
            if (n == 1) return pos;
            bool besideBoss = false;
            foreach (var d in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
            {
                var q = pos + d;
                if (q.X >= 0 && q.Y >= 0 && q.X < GridSize && q.Y < GridSize && _grid[q.X, q.Y] == 2) besideBoss = true;
            }
            if (!besideBoss && n < bestNeighbours) { best = pos; bestNeighbours = n; }
        }
        return best;
    }

    /// <summary>No relic from bosses and secret rooms. It is drawn all the same and counts as taken: so the seed's later items stay what they are.</summary>
    private static bool LeanAltar => BurdenCatalog.Has(BurdenCatalog.LeanAltar);
    private static int BossPay => Items.ItemEffects.PurseValue(DifficultyScaler.BossPurse + (LeanAltar ? BurdenCatalog.LeanBossPurse : 0));
    public int DebugBossPay() => BossPay;

    private void SpawnSecretRoomRewards(Room room, Vector2I gridPos)
    {
        float centerX = Room.RoomWidth / 2.0f;
        float centerY = Room.RoomHeight / 2.0f;

        if (LeanAltar) _offers.Take(gridPos);
        SpawnTreasurePedestal(room, gridPos, new Vector2(centerX, centerY - 20.0f));

        // Dark bargain: a cursed relic on a blood-red pedestal beside it — power with a price, opt-in.
        // Kept as the room's drop, so it is still there when the player comes back (or continues a save):
        // EnterRoom spawns waiting drops right after the room's content.
        using var curseRng = RunRng.ForRoom("curse", DifficultyScaler.CurrentFloor, gridPos);
        if (!_roomDrops.ContainsKey(gridPos)
            && GameManager.Instance?.ItemPool.DrawExact(Items.ItemPools.Shrine, curseRng) is { } curse)
            _roomDrops[gridPos] = "curse|" + curse.Id;

        // Ring of coins around the pedestal, plus a bomb to refund the one used to get in
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Pi * 0.15f + i * (Mathf.Pi * 0.7f / 4.0f);
            var coin = new Items.ConsumablePickup();
            room.CallDeferred(Node.MethodName.AddChild, coin);
            coin.CallDeferred(nameof(Items.ConsumablePickup.Initialize),
                new Vector2(centerX, centerY - 20.0f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 95.0f,
                (int)Items.ConsumableType.Coin, 0, 1);
        }

        var bomb = new Items.ConsumablePickup();
        room.CallDeferred(Node.MethodName.AddChild, bomb);
        bomb.CallDeferred(nameof(Items.ConsumablePickup.Initialize),
            new Vector2(centerX, centerY + 110.0f), (int)Items.ConsumableType.Bomb, 0, 1);

        var sign = new Label
        {
            Text = "~ A SECRET CHAMBER ~",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(centerX - 150, centerY - 150),
            Size = new Vector2(300, 24)
        };
        sign.AddThemeColorOverride("font_color", new Color(0.80f, 0.60f, 1.0f));
        sign.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        sign.AddThemeConstantOverride("shadow_offset_x", 1);
        sign.AddThemeConstantOverride("shadow_offset_y", 1);
        sign.AddThemeFontSizeOverride("font_size", 14);
        room.AddChild(sign);
    }

    private void SpawnShopWares(Room room, Vector2I gridPos)
    {
        if (_grid[gridPos.X, gridPos.Y] != 4 || _clearedRooms.Contains(gridPos)) return;
        if (GameManager.Instance?.TrialIs("paupers_road") == true) { room.SetCleared(); return; } // Pauper's Road: the stalls are empty
        room.SetCleared();
        float centerX = Room.RoomWidth / 2.0f;
        float centerY = Room.RoomHeight / 2.0f;
        var mode = DifficultyScaler.CurrentMode;
        int missingSlots = DifficultyScaler.GetShopMissingSlots(mode);
        using var shopRng = RunRng.ForRoom("shop", DifficultyScaler.CurrentFloor, gridPos);

        // 1-3. Select active consumable wares (Hard drops 1 slot, Nightmare drops 2 slots)
        var consumableSlots = new List<(Items.ConsumableType Type, int BasePrice, float PosX)>
        {
            (Items.ConsumableType.Heart, 3, centerX - 180),
            (Items.ConsumableType.Bomb,  5, centerX - 60),
            (Items.ConsumableType.Key,   5, centerX + 60)
        };

        if (GameManager.Instance?.TrialIs("bloodtide") == true) consumableSlots.RemoveAll(s => s.Type == Items.ConsumableType.Heart);
        int toRemove = Mathf.Clamp(missingSlots, 0, consumableSlots.Count);
        for (int r = 0; r < toRemove; r++)
        {
            int removeIdx = shopRng.RandiRange(0, consumableSlots.Count - 1);
            consumableSlots.RemoveAt(removeIdx);
        }

        // One ware costs half. It is chosen among all that could be here, sold or not, so it stays the same all floor.
        // A heart is three coins to the Tithe Warden: for them it is never cheaper than that
        bool coinHealth = Player.PlayerController.Instance?.Hero?.CoinsAsHealth == true;
        var omen = DrawOmen(shopRng);   // none if the pool is empty
        var onOffer = new List<string> { "relic" };
        if (omen != null) onOffer.Add("omen");
        foreach (var slot in consumableSlots) if (!(coinHealth && slot.Type == Items.ConsumableType.Heart)) onOffer.Add(slot.Type.ToString());
        using var saleRng = RunRng.ForRoom("sale", DifficultyScaler.CurrentFloor, gridPos);
        string sale = onOffer[saleRng.RandiRange(0, onOffer.Count - 1)];
        int Half(string ware, int price) => ware == sale ? (price + 1) / 2 : price;

        foreach (var slot in consumableSlots)
        {
            string ware = slot.Type.ToString();
            if (_soldWares.Contains(ware)) continue;
            var pickup = new Items.ConsumablePickup();
            int full = Mathf.Max(1, Mathf.RoundToInt(DifficultyScaler.GetShopPrice(slot.BasePrice, mode) * Items.ItemEffects.ShopPriceMultiplier()));
            if (coinHealth && slot.Type == Items.ConsumableType.Heart) full = Mathf.Max(3, full);
            int price = Half(ware, full);
            pickup.FullPrice = full;
            pickup.Bought += () => _soldWares.Add(ware);
            pickup.Initialize(new Vector2(slot.PosX, centerY), slot.Type, price: price, value: 1);
            room.AddChild(pickup);
        }

        // 4. Shop Item Pedestal (always preserved so builds progress; price scales +20% on Nightmare)
        var pedestalScene = GD.Load<PackedScene>("res://scenes/items/ItemPedestal.tscn");
        if (pedestalScene != null)
        {
            var pedestal = pedestalScene.Instantiate<Items.ItemPedestal>();
            AssignItem(pedestal, ItemForRoom(gridPos));
            // Price by rarity (10 / 15 / 22), then the difficulty's shop multiplier
            var quality = pedestal.ActiveItem?.Quality ?? pedestal.Item?.Quality ?? Items.ItemQuality.Uncommon;
            pedestal.FullPrice = Mathf.Max(1, Mathf.RoundToInt(DifficultyScaler.GetShopPrice(Items.ItemPool.BasePrice(quality), mode) * Items.ItemEffects.ShopPriceMultiplier()));
            pedestal.Price = Half("relic", pedestal.FullPrice);
            pedestal.Position = new Vector2(centerX + 180, centerY);
            pedestal.Collected += () => _offers.Take(gridPos);
            if (!_offers.IsTaken(gridPos)) room.AddChild(pedestal); else pedestal.QueueFree();

            // An Omen for sale below the counter, and with Pilgrim's Token a trinket too
            if (omen != null && !_soldWares.Contains("omen"))
            {
                var omenPed = pedestalScene.Instantiate<Items.ItemPedestal>();
                omenPed.Omen = omen;
                omenPed.FullPrice = DifficultyScaler.GetShopPrice(omen.Quality == Items.ItemQuality.Common ? 5 : 7, mode);
                omenPed.Price = Half("omen", omenPed.FullPrice);
                omenPed.Collected += () => _soldWares.Add("omen");
                omenPed.Position = new Vector2(centerX + 60, centerY + 120);
                room.AddChild(omenPed);
            }
            // The trinket is drawn once and remembered: drawing takes it out of the run's pool, so a new draw
            // on every visit would show another one each time and leave none for the rooms
            bool hasToken = (_player as Player.PlayerController)?.Stats.HasTrinket("pilgrims_token") == true
                || (GetTree().GetFirstNodeInGroup("player") as Player.PlayerController)?.Stats.HasTrinket("pilgrims_token") == true;
            if (hasToken && !_roomDrops.ContainsKey(gridPos) && DrawTrinket(shopRng) is { } drawn) _roomDrops[gridPos] = "trinket|" + drawn.Id;
            if (_roomDrops.TryGetValue(gridPos, out var ware) && !_takenDrops.Contains(gridPos)
                && Items.TrinketData.FindById(ware.Split('|')[1]) is { } trinket)
            {
                var tPed = pedestalScene.Instantiate<Items.ItemPedestal>();
                tPed.Trinket = trinket;
                tPed.Price = DifficultyScaler.GetShopPrice(12, mode);
                tPed.Position = new Vector2(centerX - 60, centerY + 120);
                tPed.Collected += () => _takenDrops.Add(gridPos);
                room.AddChild(tPed);
            }
        }

        // ── The Veil Bazaar Staging ──
        // 1. Ornate velvet runner rug with golden runic fringes
        var carpetBase = new ColorRect
        {
            Color = new Color(0.10f, 0.07f, 0.14f, 0.95f),
            Position = new Vector2(centerX - 250, centerY - 28),
            Size = new Vector2(500, 92),
            ZIndex = -1
        };
        room.AddChild(carpetBase);

        var carpetVelvet = new ColorRect
        {
            Color = new Color(0.34f, 0.09f, 0.14f, 0.90f),
            Position = new Vector2(centerX - 246, centerY - 24),
            Size = new Vector2(492, 84),
            ZIndex = -1
        };
        room.AddChild(carpetVelvet);

        // Golden fringes and piping
        var fringeLeft = new ColorRect
        {
            Color = new Color(0.85f, 0.70f, 0.25f, 0.9f),
            Position = new Vector2(centerX - 246, centerY - 24),
            Size = new Vector2(4, 84),
            ZIndex = -1
        };
        room.AddChild(fringeLeft);

        var fringeRight = new ColorRect
        {
            Color = new Color(0.85f, 0.70f, 0.25f, 0.9f),
            Position = new Vector2(centerX + 242, centerY - 24),
            Size = new Vector2(4, 84),
            ZIndex = -1
        };
        room.AddChild(fringeRight);

        // Circular floor shadow decals under each item slot
        float[] itemPositionsX = { centerX - 180, centerX - 60, centerX + 60, centerX + 180 };
        foreach (float posX in itemPositionsX)
        {
            var shadow = new Sprite2D
            {
                Texture = PlaceholderSprite.CreateCircleTexture(14, new Color(0, 0, 0, 0.40f)),
                Position = new Vector2(posX, centerY + 8),
                Scale = new Vector2(1.4f, 0.6f),
                ZIndex = -1
            };
            room.AddChild(shadow);
        }

        // 2. The Veil Broker (Atmospheric Merchant)
        var broker = new Rooms.VeilBrokerNPC
        {
            Position = new Vector2(centerX, centerY - 64)
        };
        room.AddChild(broker);

        // 3. Shopkeeper banner title
        var sign = new Label
        {
            Text = "— THE VEIL BAZAAR —\nKeys, Bombs & Curiosities",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(centerX - 150, centerY - 138),
            Size = new Vector2(300, 36)
        };
        sign.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.40f));
        sign.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        sign.AddThemeConstantOverride("shadow_offset_x", 1);
        sign.AddThemeConstantOverride("shadow_offset_y", 1);
        sign.AddThemeFontSizeOverride("font_size", 14);
        room.AddChild(sign);
    }

    private void CheckDoorLockState(Room room, Vector2I currentPos, string direction, Vector2I neighborPos)
    {
        if (HasRoomAt(neighborPos))
        {
            // A shop (type 4) is locked until the first visit; visited rooms are saved, so it stays open after a continue.
            // Only a dead end is locked: a shop on the way to other rooms (1 floor in 7) could cut a hero without a key off from the boss.
            int shopDoors = 0;
            foreach (var d in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
                if (HasRoomAt(neighborPos + d)) shopDoors++;
            bool keyring = Player.PlayerController.Instance?.Stats.HasRelic("wardens_keyring") == true
                           || GameManager.Instance?.TrialIs("paupers_road") == true; // nothing behind it to lock
            if (_grid[neighborPos.X, neighborPos.Y] == 4 && shopDoors == 1 && !_visitedRooms.Contains(neighborPos) && !keyring)
            {
                room.DoorLocked[direction] = true;
            }
        }
    }

    private void SetDoorTargetType(Room room, string direction, Vector2I neighborPos)
    {
        if (HasRoomAt(neighborPos))
        {
            room.DoorTargetType[direction] = _grid[neighborPos.X, neighborPos.Y];
        }
    }

    /// <summary>Drawn room and group of every fight on this floor, dealt when first asked for.</summary>
    private Dictionary<Vector2I, RoomPlan> Plan
    {
        get
        {
            if (_plan != null) return _plan;
            _plan = FloorPlan.Make(RunRng.Seed, DifficultyScaler.CurrentFloor, _grid, DifficultyScaler.CurrentMode);
            if (GameManager.Instance?.DarkFloor == true) FloorPlan.Darken(_plan, RunRng.Seed, DifficultyScaler.CurrentFloor);
            return _plan;
        }
    }
    private Dictionary<Vector2I, RoomPlan> _plan;

    private PackedScene SceneOf(FoeKind kind) => kind switch
    {
        FoeKind.Fly => _flyEnemyScene,
        FoeKind.Shooter => _shooterEnemyScene,
        FoeKind.Chaser => _chaserEnemyScene,
        FoeKind.Charger => _chargerEnemyScene,
        FoeKind.Turret => _turretEnemyScene,
        FoeKind.Guard => _guardEnemyScene,
        _ => _slimeEnemyScene
    };

    private void SpawnRoomContent(Room room, int roomType)
    {
        int floor = DifficultyScaler.CurrentFloor;
        var mode = DifficultyScaler.CurrentMode;

        switch (roomType)
        {
            case 1: // Fight: a drawn room and a planned group (FloorPlan)
                var plan = Plan[_currentRoomPos];
                if (plan.Cursed)
                {
                    room.SetCursed(true);
                    Callable.From(() => UI.HUD.Instance?.ShowEscalationBanner("☠ CURSED CHAMBER ☠", "Elite ambush awaits · Vanquish all to escape", new Color(0.95f, 0.25f, 0.40f))).CallDeferred();
                }
                using (var rng = RunRng.ForRoom("content", floor, _currentRoomPos))
                {
                    room.BuildLayout(plan, rng);
                    // The save doesn't know which pots were broken, so a continued fight has empty ones: no loot twice
                    if (_restoring)
                        foreach (var pot in System.Linq.Enumerable.OfType<Environments.RoomObstacle>(room.GetNode("Obstacles").GetChildren())) pot.DropRoll = 1f;
                    room.SpawnEnemies(plan, SceneOf, rng, floor, mode);
                }
                using (var dark = RunRng.ForRoom("dark", floor, _currentRoomPos)) room.CallChampions(plan.Champions, dark);
                _guests.FightBegins(room, _currentRoomPos);
                break;

            case 2: // Boss room
                if (BossDuels.Active != null) { room.LockRoom(); _bossWaits = true; }
                else SpawnBoss(room, _currentRoomPos);
                break;

            case 3: // Treasure room
                room.SetCleared();
                break;

            case 4: // Shop room
                room.SetCleared();
                break;

            case SecretRoomType: // Secret room: guaranteed relic pedestal + coin cluster, never respawns
                room.SetCleared();
                _clearedRooms.Add(_currentRoomPos);
                _secretRevealed = true;
                SpawnSecretRoomRewards(room, _currentRoomPos);
                break;

            default:
                room.SetCleared();
                break;
        }
    }

    /// <summary>
    /// 3-boss rotation: Floor 1 Veil Goliath, Floor 2 Shadow Weaver, Floor 3 Veil Sovereign,
    /// then the cycle repeats (with stronger scaling) through the endless descent.
    /// </summary>
    private static int GetBossSlotForFloor(int floor) => (Mathf.Max(1, floor) - 1) % 3;

    /// <summary>Name on the screen of the boss guarding the given floor (same rotation as the spawned boss).</summary>
    public static string GetBossNameForFloor(int floor) => GetBossSlotForFloor(floor) switch
    {
        1 => Bosses.ShadowWeaverBoss.NameOf(BossForms.Here(floor)),
        2 => Bosses.VeilSovereignBoss.BossName,
        _ => Bosses.BossEnemy.NameOf(BossForms.Here(floor))
    };

    private PackedScene GetBossSceneForFloor(int floor)
    {
        int slot = GetBossSlotForFloor(floor);
        PackedScene scene = slot switch
        {
            1 => _shadowWeaverScene,
            2 => _veilSovereignScene,
            _ => _bossScene
        };
        return scene ?? _bossScene;
    }

    private void SpawnBoss(Room room, Vector2I gridPos)
    {
        int floor = DifficultyScaler.CurrentFloor;
        var mode = DifficultyScaler.CurrentMode;
        int tier = DifficultyScaler.GetBossAttackTier(floor, mode);

        var bossScene = GetBossSceneForFloor(floor);
        if (bossScene == null) return;

        var boss = bossScene.Instantiate<Bosses.BossBase>();
        boss.Position = new Vector2(Room.RoomWidth / 2.0f, Room.RoomHeight / 2.0f);
        using (var bossRng = RunRng.ForRoom("boss", floor, gridPos)) boss.SpawnSeed = bossRng.Randi() + 1ul;   // decides its drop
        if (_restoring) boss.HarmlessFor = 0.5f;   // the hero was put into the middle first, and for a moment the physics still has them there
        boss.SpawnFloor = floor;
        boss.SpawnDifficulty = mode;
        boss.Form = BossForms.Here(floor);
        room.LockRoom();

        string bossName = boss.DisplayName, shown = boss.ScreenName;

        // Dramatic Boss Encounter Title Splash Intro
        string subtitle = boss.GetIntroSubtitle(tier);
        Callable.From(() => UI.HUD.Instance?.ShowBossIntro(shown, subtitle)).CallDeferred();   // a continued run has no HUD yet

        boss.BossHealthUpdated += (cur, max) =>
        {
            EmitSignal(SignalName.BossHealthChanged, shown, cur, max);
        };

        if (BossDuels.Active != null)
        {
            boss.LeavesNothing = true;
            BossDuels.Instance.Watch(boss);
        }
        boss.EnemyDied += () =>
        {
            if (BossDuels.Active != null)   // no pay, no relic, no way down, and the doors stay shut
            {
                EmitSignal(SignalName.BossDefeated);
                GameEvents.RaiseBossDefeated(bossName, floor);
                return;
            }
            _clearedRooms.Add(gridPos);
            PayHero(room, boss.GlobalPosition, BossPay);
            EmitSignal(SignalName.BossDefeated);
            GameEvents.RaiseBossDefeated(bossName, DifficultyScaler.CurrentFloor);
            GameManager.Instance?.OnRoomCleared();
            // The victory counts now, the relic too: whoever quits during the show finds everything after Continue
            if (_bossRelic != "") _offers[gridPos] = _bossRelic; else ItemForRoom(gridPos);
            if (LeanAltar) _offers.Take(gridPos);
            _offers.SetPlace(gridPos, DefaultPedestalPos(2));
            GameManager.Instance?.BossBeaten();
            if (boss.HasFinale) boss.FinaleEnded += Open;
            else Open();
        };

        // Gates, way down and reward (below trapdoor and portal), once the boss has fallen apart
        void Open()
        {
            if (!IsInstanceValid(room) || room.IsQueuedForDeletion()) return;
            room.SetCleared();
            OpenWayDown(room);
            SpawnTreasurePedestal(room, gridPos, DefaultPedestalPos(2));
            AudioManager.Instance?.PlaySfx(SfxType.RoomClear, 0f);
        }

        room.AddChild(boss);
        GameEvents.RaiseBossBegan(shown);
    }

    /// <summary>This room's part of the floor's purse: an equal share, and what is left over goes to the rooms won first.</summary>
    private int RoomShare()
    {
        int rooms = 0, won = 0;
        var start = new Vector2I(GridCenter, GridCenter);
        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
                if (_grid[x, y] == 1 && new Vector2I(x, y) != start)
                {
                    rooms++;
                    if (_clearedRooms.Contains(new Vector2I(x, y))) won++;
                }
        int purse = Items.ItemEffects.PurseValue(DifficultyScaler.GetRoomPurse(DifficultyScaler.CurrentFloor));
        return purse / rooms + (won < purse % rooms ? 1 : 0);
    }

    /// <summary>Coins for a won fight. They are the hero's at once, so quitting loses nothing; what flies is only the picture.</summary>
    private static void PayHero(Room room, Vector2 from, int coins)
    {
        if (Player.PlayerController.Instance is not { } hero || hero.Stats.CurrentHealth <= 0) return;
        hero.AddCoins(coins);
        Items.CoinFlight.Fly(room, from, coins);
    }

    /// <summary>The trapdoor to the next floor, from floor 3 on beside the portal that ends the run. For every visit to a beaten boss's room.</summary>
    private void OpenWayDown(Room room)
    {
        var centre = new Vector2(Room.RoomWidth / 2.0f, Room.RoomHeight / 2.0f - 35.0f);
        if (Showcase.Active != null)
        {
            room.CallDeferred(Node.MethodName.AddChild, new Rooms.VictoryPortal { Position = centre, ToStations = true });
            return;
        }
        bool offerVictory = DifficultyScaler.CurrentFloor >= 3, offerDark = !offerVictory && GuestRooms.Open;
        foreach (bool dark in offerDark ? new[] { false, true } : new[] { false })
        {
            var trapdoor = _trapdoorScene.Instantiate<Trapdoor>();
            trapdoor.Dark = dark;
            trapdoor.OneOfTwo = offerDark;
            trapdoor.Position = centre + new Vector2(dark ? 110.0f : offerDark || offerVictory ? -110.0f : 0.0f, 0.0f);
            room.CallDeferred(Node.MethodName.AddChild, trapdoor);
        }
        if (offerVictory) room.CallDeferred(Node.MethodName.AddChild, new Rooms.VictoryPortal { Position = centre + new Vector2(110.0f, 0.0f) });
    }

    private void OnDoorEntered(string direction)
    {
        Vector2I offset = direction switch
        {
            "top"    => Vector2I.Up,
            "bottom" => Vector2I.Down,
            "left"   => Vector2I.Left,
            "right"  => Vector2I.Right,
            _        => Vector2I.Zero
        };

        var newPos = _currentRoomPos + offset;
        if (HasRoomAt(newPos))
        {
            EnterRoom(newPos, direction);
        }
    }

    private bool HasRoomAt(Vector2I pos)
    {
        return pos.X >= 0 && pos.X < GridSize &&
               pos.Y >= 0 && pos.Y < GridSize &&
               _grid[pos.X, pos.Y] > 0;
    }

    private string GetOppositeDirection(string direction)
    {
        return direction switch
        {
            "top"    => "bottom",
            "bottom" => "top",
            "left"   => "right",
            "right"  => "left",
            _        => "center"
        };
    }
}
