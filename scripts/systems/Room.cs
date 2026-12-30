using Godot;
using System.Collections.Generic;
using Veilbound.Enemies;

namespace Veilbound.Systems;

public enum RoomThemeType
{
    Dungeon,
    Spaceship,
    DesertTomb,
    SweetDessert
}

/// <summary>
/// Represents a single room in the dungeon. Handles walls, doors,
/// themed decorations, enemy spawning, and room clearing logic.
/// 
/// Room layout:
///   ┌────────[Top Door]────────┐
///   │                          │
///  [L]       Playable         [R]
///  [D]        Area            [D]
///   │                          │
///   └───────[Bottom Door]──────┘
/// 
/// Room size: 1152 x 624 (playable area within 1280x720 viewport)
/// Wall thickness: 64px
/// </summary>
public partial class Room : Node2D
{
    // ── Room dimensions ──
    public const float RoomWidth = 1280.0f;
    public const float RoomHeight = 720.0f;
    public const float WallThickness = 64.0f;
    public const float DoorWidth = 80.0f;

    // ── Theme & Decor ──
    public RoomThemeType Theme { get; set; } = RoomThemeType.Dungeon;
    public int RoomType { get; set; } = 1; // 1 = Normal, 2 = Boss, 3 = Treasure, 4 = Shop

    // ── Room state ──
    public bool IsCleared { get; private set; } = false;
    public bool IsCursed { get; private set; } = false;
    public int EnemiesRemaining { get; private set; } = 0;
    private double _transitionCooldown = 0.35;

    // ── Door connections (null = no door on that side) ──
    public bool HasTopDoor { get; set; } = false;
    public bool HasBottomDoor { get; set; } = false;
    public bool HasLeftDoor { get; set; } = false;
    public bool HasRightDoor { get; set; } = false;

    // ── Door locks (requires key to enter target room) ──
    public Dictionary<string, bool> DoorLocked { get; } = new();
    public Dictionary<string, int> DoorTargetType { get; } = new(); // 2 = Boss, 3 = Treasure, 4 = Shop, 5 = Secret

    // ── Hidden secret-room walls (cracked wall instead of a door until bombed open) ──
    public HashSet<string> SecretWalls { get; } = new();

    // ── References ──
    private List<BaseEnemy> _enemies = new();
    private List<Area2D> _doors = new();
    private Node2D _wallsContainer;
    private Node2D _doorsContainer;
    private Node2D _decorContainer;
    private Node2D _enemiesContainer;
    private Node2D _atmosphereContainer;
    private readonly List<Node2D> _torches = new();

    // ── Signals ──
    [Signal] public delegate void RoomClearedEventHandler();
    [Signal] public delegate void DoorEnteredEventHandler(string direction);

    public override void _Ready()
    {
        _wallsContainer = new Node2D { Name = "Walls" };
        _doorsContainer = new Node2D { Name = "Doors" };
        _decorContainer = new Node2D { Name = "Decorations" };
        _enemiesContainer = new Node2D { Name = "Enemies" };
        _atmosphereContainer = new Node2D { Name = "Atmosphere" };

        AddChild(_wallsContainer);
        AddChild(_doorsContainer);
        AddChild(_decorContainer);
        AddChild(_enemiesContainer);
        AddChild(_atmosphereContainer);

        BuildWalls();
        BuildDoors();
        BuildSecretWallCracks();
        BuildFloor();
        BuildDecorations();
        BuildAtmosphere();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_transitionCooldown > 0)
        {
            _transitionCooldown -= delta;
            return;
        }

        if (!IsCleared) return;

        // Active overlap check so player never gets stuck in doorways
        bool atShutDoor = false;
        var player = Player.PlayerController.Instance;
        foreach (var door in _doors)
        {
            if (player == null || !door.OverlapsBody(player)) continue;
            atShutDoor = true;
            if (!TryUnlock(door, player)) continue;
            _transitionCooldown = 0.5;
            EmitSignal(SignalName.DoorEntered, (string)door.GetMeta("direction"));
            return;
        }
        if (!atShutDoor) _refused = false;
    }

    private Tween _deniedTween;
    private bool _refused;   // the hero stands at a shut door and has heard so

    /// <summary>True if the hero may go through: the door isn't key-locked, or they pay a key (none with the Keyring).</summary>
    private bool TryUnlock(Area2D door, Player.PlayerController player)
    {
        if (!(bool)door.GetMeta("locked")) return true;
        if (player.Stats.HasRelic("wardens_keyring") || player.UseKey())
        {
            door.SetMeta("locked", false);
            AudioManager.Instance?.PlaySfx(SfxType.DoorUnlock);
            return true;
        }
        // No key: the padlock flashes red for as long as the hero stands there
        if (_deniedTween?.IsRunning() != true && door.GetNodeOrNull<Sprite2D>("LockIcon") is { } icon)
        {
            if (!_refused) AudioManager.Instance?.PlaySfx(SfxType.NotPossible, 0.0f, 0.0f, 0.3);
            _refused = true;
            _deniedTween = icon.CreateTween();
            _deniedTween.TweenProperty(icon, "modulate", new Color(1, 0.1f, 0.1f), 0.1);
            _deniedTween.TweenProperty(icon, "modulate", Colors.White, 0.15);
            _deniedTween.TweenInterval(0.6);
        }
        return false;
    }

    // ══════════════════════════════════════════════
    //  ROOM CONSTRUCTION
    // ══════════════════════════════════════════════

    private void BuildFloor()
    {
        AssetGenerator.InitializeAssets();

        Texture2D floorTex = Theme switch
        {
            RoomThemeType.Spaceship => AssetGenerator.SpaceshipFloorTexture,
            RoomThemeType.DesertTomb => AssetGenerator.DesertFloorTexture,
            RoomThemeType.SweetDessert => AssetGenerator.DessertFloorTexture,
            _ => AssetGenerator.FloorTileTexture
        };

        var floor = MakeTiledSurface($"floor_{ThemeId}", floorTex, Vector2.Zero, new Vector2(RoomWidth, RoomHeight));
        floor.ZIndex = -10;
        AddChild(floor);
        MoveChild(floor, 0);
    }

    /// <summary>Lower-case theme id used for art manifest keys, e.g. "dungeon", "deserttomb".</summary>
    private string ThemeId => Theme.ToString().ToLowerInvariant();

    /// <summary>
    /// A tiled floor/wall surface: installed pack art from the manifest (shown at its pixel scale,
    /// e.g. 16 px tiles at 2x) when available, otherwise the procedural texture at 1x.
    /// </summary>
    private static TextureRect MakeTiledSurface(string artId, Texture2D fallback, Vector2 position, Vector2 size)
    {
        var packTex = ArtLibrary.GetTexture(artId, out float scale);
        bool usePack = packTex != null;
        float s = usePack ? scale : 1.0f;

        return new TextureRect
        {
            Name = usePack ? $"PackSurface_{artId}" : "Surface",
            Texture = usePack ? packTex : fallback,
            Position = position,
            Size = size / s,
            Scale = Vector2.One * s,
            StretchMode = TextureRect.StretchModeEnum.Tile,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = usePack ? ArtLibrary.GetTint(artId) : Colors.White
        };
    }

    private void BuildDecorations()
    {
        // Pack decals for this theme (manifest "decal_<theme>_*"): scattered bones and stones
        var packDecals = ArtLibrary.GetTextureIds($"decal_{ThemeId}_");
        if (packDecals.Count > 0)
        {
            BuildPackDecorations(packDecals);
            return;
        }

        Texture2D mainDecal = Theme switch
        {
            RoomThemeType.Spaceship => AssetGenerator.DecalTechTexture,
            RoomThemeType.DesertTomb => AssetGenerator.DecalSandTexture,
            RoomThemeType.SweetDessert => AssetGenerator.DecalCandyTexture,
            _ => AssetGenerator.DecalRuneTexture
        };

        Texture2D secondaryDecal = Theme switch
        {
            RoomThemeType.SweetDessert => AssetGenerator.DecalCandyTexture,
            RoomThemeType.DesertTomb => AssetGenerator.DecalSandTexture,
            RoomThemeType.Spaceship => AssetGenerator.DecalTechTexture,
            _ => AssetGenerator.DecalBloodTexture
        };

        // Scatter 4-7 ambient floor decals across room
        int count = GD.RandRange(4, 7);
        for (int i = 0; i < count; i++)
        {
            var decalTex = (i % 2 == 0) ? mainDecal : secondaryDecal;
            var decalRect = new TextureRect
            {
                Texture = decalTex,
                Position = new Vector2(
                    (float)GD.RandRange(WallThickness + 60, RoomWidth - WallThickness - 120),
                    (float)GD.RandRange(WallThickness + 60, RoomHeight - WallThickness - 120)
                ),
                Modulate = new Color(1, 1, 1, (float)GD.RandRange(0.6, 0.95)),
                ZIndex = -5,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _decorContainer.AddChild(decalRect);
        }
    }

    /// <summary>
    /// Scatters 5-9 small pack decals (bones, skulls, stones) on the floor: random picks, random
    /// horizontal flips, positions snapped to the 2 px texel grid, kept clear of the door lanes.
    /// </summary>
    private void BuildPackDecorations(List<string> ids)
    {
        int count = GD.RandRange(5, 9);
        for (int i = 0; i < count; i++)
        {
            string id = ids[GD.RandRange(0, ids.Count - 1)];
            var tex = ArtLibrary.GetTexture(id, out float scale);
            if (tex == null) continue;

            Vector2 pos = Vector2.Zero;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                pos = new Vector2(
                    (float)GD.RandRange(WallThickness + 50, RoomWidth - WallThickness - 50),
                    (float)GD.RandRange(WallThickness + 50, RoomHeight - WallThickness - 50));
                bool inDoorLane = Mathf.Abs(pos.X - RoomWidth / 2) < DoorWidth || Mathf.Abs(pos.Y - RoomHeight / 2) < DoorWidth;
                if (!inDoorLane) break;
            }
            pos = (pos / 2f).Round() * 2f;

            var decal = new Sprite2D
            {
                Name = $"Decal_{id}",
                Texture = tex,
                Position = pos,
                Scale = new Vector2(GD.Randf() < 0.5f ? -scale : scale, scale),
                Modulate = ArtLibrary.GetTint(id) with { A = (float)GD.RandRange(0.8, 1.0) },
                TextureFilter = TextureFilterEnum.Nearest,
                ZIndex = -5
            };
            _decorContainer.AddChild(decal);
        }
    }

    private void BuildAtmosphere()
    {
        // 1. Ambient Floating Dust / Spore / Ember Particles
        // (Vignette & corner lighting decor belong exclusively to Main Menu & Pause Menu, not in-run rooms)
        if (RoomType == 2) // Boss Room: Rising crimson soul embers
        {
            var bossEmbers = AtmosphereGenerator.CreateEmberParticles(
                new Vector2(RoomWidth / 2.0f, RoomHeight * 0.78f),
                new Color(0.95f, 0.28f, 0.18f, 0.65f),
                26
            );
            _atmosphereContainer.AddChild(bossEmbers);
        }
        else if (RoomType == 4) // Shop ("Veil Bazaar"): Warm golden coin sparkles
        {
            var shopEmbers = AtmosphereGenerator.CreateEmberParticles(
                new Vector2(RoomWidth / 2.0f, RoomHeight * 0.72f),
                new Color(1.0f, 0.85f, 0.30f, 0.50f),
                18
            );
            _atmosphereContainer.AddChild(shopEmbers);
        }

        // Ambient airborne motes per area: bone dust (Ossuary), starlight (Astral Sanctum),
        // ash and embers (Blood Chapel), cold dust (Crypt)
        Color dustTint = Theme switch
        {
            RoomThemeType.DesertTomb => new Color(0.86f, 0.82f, 0.70f, 0.24f),
            RoomThemeType.Spaceship => new Color(0.78f, 0.84f, 1.0f, 0.42f),
            RoomThemeType.SweetDessert => new Color(0.92f, 0.32f, 0.28f, 0.30f),
            _ => (RoomType == 2) ? new Color(0.85f, 0.25f, 0.25f, 0.28f) : new Color(0.65f, 0.75f, 0.90f, 0.22f)
        };
        int dustCount = Theme == RoomThemeType.Spaceship ? 40 : 26; // the Sanctum's air is full of stars
        var dustParticles = AtmosphereGenerator.CreateAmbientDustParticles(new Vector2(RoomWidth, RoomHeight), dustTint, dustCount);
        _atmosphereContainer.AddChild(dustParticles);

        // Flickering Wall Torches with soft radial light pools along non-doorway wall spans
        SpawnWallTorches(GetTorchFlameColor());
    }

    private Color GetTorchFlameColor()
    {
        if (IsCursed) return new Color(0.95f, 0.20f, 0.52f);
        if (RoomType == 2) return new Color(0.98f, 0.26f, 0.18f);
        if (RoomType == 4) return new Color(1.0f, 0.84f, 0.30f);
        if (RoomType == GuestRooms.Type) return GuestRooms.Tint;

        return Theme switch
        {
            RoomThemeType.Spaceship => new Color(0.58f, 0.66f, 1.0f),    // Astral Sanctum: cold star-fire
            RoomThemeType.DesertTomb => new Color(1.0f, 0.72f, 0.38f),   // Ossuary: tallow candles
            RoomThemeType.SweetDessert => new Color(1.0f, 0.30f, 0.20f), // Blood Chapel: crimson flame
            _ => new Color(1.0f, 0.56f, 0.18f)                           // Crypt: torch fire
        };
    }

    private void SpawnWallTorches(Color flameColor)
    {
        foreach (var torch in _torches)
        {
            if (IsInstanceValid(torch)) torch.QueueFree();
        }
        _torches.Clear();

        Vector2[] torchPositions =
        {
            new Vector2(240.0f, WallThickness - 10.0f),
            new Vector2(460.0f, WallThickness - 10.0f),
            new Vector2(820.0f, WallThickness - 10.0f),
            new Vector2(1040.0f, WallThickness - 10.0f),
            new Vector2(WallThickness - 8.0f, 175.0f),
            new Vector2(RoomWidth - WallThickness + 8.0f, 175.0f),
            new Vector2(WallThickness - 8.0f, 545.0f),
            new Vector2(RoomWidth - WallThickness + 8.0f, 545.0f)
        };

        foreach (var pos in torchPositions)
        {
            var torch = AtmosphereGenerator.CreateWallTorch(pos, flameColor);
            _atmosphereContainer.AddChild(torch);
            _torches.Add(torch);
        }
    }

    private void BuildWalls()
    {
        BuildWallSide("top", HasTopDoor);
        BuildWallSide("bottom", HasBottomDoor);
        BuildWallSide("left", HasLeftDoor);
        BuildWallSide("right", HasRightDoor);
    }

    /// <summary>Builds one wall, with a doorway gap in the middle when <paramref name="hasDoor"/> is true.</summary>
    private void BuildWallSide(string side, bool hasDoor)
    {
        var wallColor = new Color(0.25f, 0.22f, 0.3f);
        float hDoorStart = (RoomWidth - DoorWidth) / 2.0f;
        float vDoorStart = (RoomHeight - DoorWidth) / 2.0f;

        switch (side)
        {
            case "top":
                if (hasDoor)
                {
                    CreateWallSegment(new Vector2(0, 0), new Vector2(hDoorStart, WallThickness), wallColor, side);
                    CreateWallSegment(new Vector2(hDoorStart + DoorWidth, 0), new Vector2(RoomWidth - hDoorStart - DoorWidth, WallThickness), wallColor, side);
                }
                else CreateWallSegment(new Vector2(0, 0), new Vector2(RoomWidth, WallThickness), wallColor, side);
                break;

            case "bottom":
                if (hasDoor)
                {
                    CreateWallSegment(new Vector2(0, RoomHeight - WallThickness), new Vector2(hDoorStart, WallThickness), wallColor, side);
                    CreateWallSegment(new Vector2(hDoorStart + DoorWidth, RoomHeight - WallThickness), new Vector2(RoomWidth - hDoorStart - DoorWidth, WallThickness), wallColor, side);
                }
                else CreateWallSegment(new Vector2(0, RoomHeight - WallThickness), new Vector2(RoomWidth, WallThickness), wallColor, side);
                break;

            case "left":
                if (hasDoor)
                {
                    CreateWallSegment(new Vector2(0, 0), new Vector2(WallThickness, vDoorStart), wallColor, side);
                    CreateWallSegment(new Vector2(0, vDoorStart + DoorWidth), new Vector2(WallThickness, RoomHeight - vDoorStart - DoorWidth), wallColor, side);
                }
                else CreateWallSegment(new Vector2(0, 0), new Vector2(WallThickness, RoomHeight), wallColor, side);
                break;

            case "right":
                if (hasDoor)
                {
                    CreateWallSegment(new Vector2(RoomWidth - WallThickness, 0), new Vector2(WallThickness, vDoorStart), wallColor, side);
                    CreateWallSegment(new Vector2(RoomWidth - WallThickness, vDoorStart + DoorWidth), new Vector2(WallThickness, RoomHeight - vDoorStart - DoorWidth), wallColor, side);
                }
                else CreateWallSegment(new Vector2(RoomWidth - WallThickness, 0), new Vector2(WallThickness, RoomHeight), wallColor, side);
                break;
        }
    }

    private static Vector2 GetDoorVisualPosition(string direction) => direction switch
    {
        "top"    => new Vector2(RoomWidth / 2, WallThickness / 2),
        "bottom" => new Vector2(RoomWidth / 2, RoomHeight - WallThickness / 2),
        "left"   => new Vector2(WallThickness / 2, RoomHeight / 2),
        _        => new Vector2(RoomWidth - WallThickness / 2, RoomHeight / 2)
    };

    // ══════════════════════════════════════════════
    //  SECRET ROOM WALLS
    // ══════════════════════════════════════════════

    private void BuildSecretWallCracks()
    {
        foreach (var dir in SecretWalls)
        {
            var crack = new Rooms.SecretWallCrack
            {
                Name = $"SecretCrack_{dir}",
                Direction = dir,
                Position = GetDoorVisualPosition(dir)
            };
            _doorsContainer.AddChild(crack);
        }
    }

    /// <summary>
    /// Called when a bomb explodes. Opens any secret wall within reach of the blast.
    /// Returns true if a secret doorway was revealed.
    /// </summary>
    public bool TryRevealSecretNear(Vector2 globalPos, float radius)
    {
        bool revealed = false;
        foreach (var dir in new List<string>(SecretWalls))
        {
            Vector2 crackGlobal = ToGlobal(GetDoorVisualPosition(dir));
            if (crackGlobal.DistanceTo(globalPos) > radius + 40.0f) continue;

            OpenSecretDoor(dir);
            revealed = true;
        }
        return revealed;
    }

    /// <summary>Replaces the solid wall on one side with a doorway leading to the secret room.</summary>
    public void OpenSecretDoor(string dir)
    {
        if (!SecretWalls.Remove(dir)) return;

        var crack = _doorsContainer.GetNodeOrNull<Node2D>($"SecretCrack_{dir}");
        crack?.QueueFree();

        foreach (var child in _wallsContainer.GetChildren())
        {
            if (child is Node wall && wall.HasMeta("side") && (string)wall.GetMeta("side") == dir)
            {
                wall.QueueFree();
            }
        }

        switch (dir)
        {
            case "top": HasTopDoor = true; break;
            case "bottom": HasBottomDoor = true; break;
            case "left": HasLeftDoor = true; break;
            case "right": HasRightDoor = true; break;
        }

        DoorTargetType[dir] = 5;
        BuildWallSide(dir, true);
        CreateDoor(dir, GetDoorVisualPosition(dir), dir);
        UpdateDoorVisuals(locked: !IsCleared);

        // Rubble burst where the wall gave way
        SpawnDoorUnsealParticles(ToGlobal(GetDoorVisualPosition(dir)));
    }

    private void CreateWallSegment(Vector2 position, Vector2 size, Color color, string side = "")
    {
        var wall = new StaticBody2D();
        wall.Position = position + size / 2.0f;
        wall.CollisionLayer = 1; // walls layer
        if (!string.IsNullOrEmpty(side)) wall.SetMeta("side", side);

        var shape = new RectangleShape2D { Size = size };
        var collision = new CollisionShape2D { Shape = shape };
        wall.AddChild(collision);
        RoomLighting.AddOccluder(collision); // walls block light from shadow-casting lights

        Texture2D wallTex = Theme switch
        {
            RoomThemeType.Spaceship => AssetGenerator.SpaceshipWallTexture,
            RoomThemeType.DesertTomb => AssetGenerator.DesertWallTexture,
            RoomThemeType.SweetDessert => AssetGenerator.DessertWallTexture,
            _ => AssetGenerator.WallTileTexture
        };

        // Pack wall pieces for this theme (face, top, rims) if installed, else a tiled texture
        var wallDef = ArtLibrary.GetWalls(ThemeId, out var tileset);
        var pieces = wallDef != null && !string.IsNullOrEmpty(side)
            ? WallPieceStrip.Create(wallDef, tileset, side, size)
            : null;
        if (pieces != null)
        {
            pieces.Position = -size / 2.0f;
            wall.AddChild(pieces);
        }
        else
        {
            wall.AddChild(MakeTiledSurface($"wall_{ThemeId}", wallTex, -size / 2.0f, size));
        }

        _wallsContainer.AddChild(wall);
    }

    private void BuildDoors()
    {
        if (HasTopDoor)    CreateDoor("top",    new Vector2(RoomWidth / 2, WallThickness / 2), "top");
        if (HasBottomDoor) CreateDoor("bottom", new Vector2(RoomWidth / 2, RoomHeight - WallThickness / 2), "bottom");
        if (HasLeftDoor)   CreateDoor("left",   new Vector2(WallThickness / 2, RoomHeight / 2), "left");
        if (HasRightDoor)  CreateDoor("right",  new Vector2(RoomWidth - WallThickness / 2, RoomHeight / 2), "right");
    }

    private void CreateDoor(string name, Vector2 visualPosition, string direction)
    {
        var door = new Area2D();
        door.Name = $"Door_{name}";
        door.CollisionLayer = 64; // doors layer (bit 7)
        door.CollisionMask = 2;   // detect player (bit 2)

        // Calculate generous trigger area extending safely into room
        Vector2 triggerPos = visualPosition;
        Vector2 triggerSize = new Vector2(DoorWidth + 24, DoorWidth + 30);

        switch (direction)
        {
            case "top":
                triggerPos.Y += 15.0f;
                break;
            case "bottom":
                triggerPos.Y -= 15.0f;
                break;
            case "left":
                triggerPos.X += 15.0f;
                triggerSize = new Vector2(DoorWidth + 30, DoorWidth + 24);
                break;
            case "right":
                triggerPos.X -= 15.0f;
                triggerSize = new Vector2(DoorWidth + 30, DoorWidth + 24);
                break;
        }

        door.Position = triggerPos;

        var shape = new RectangleShape2D { Size = triggerSize };
        var collision = new CollisionShape2D { Shape = shape };
        door.AddChild(collision);

        // Invisible block filling the gap in the wall that only enemies collide with, so they can't
        // walk (or be knocked) out of the room; the player and all bullets pass as before
        bool horizontalWall = direction == "top" || direction == "bottom";
        var barrier = new StaticBody2D
        {
            Name = "EnemyBarrier",
            CollisionLayer = BaseEnemy.EnemyBarrierLayer,
            CollisionMask = 0,
            Position = visualPosition - triggerPos
        };
        barrier.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D
            {
                Size = horizontalWall ? new Vector2(DoorWidth, WallThickness) : new Vector2(WallThickness, DoorWidth)
            }
        });
        door.AddChild(barrier);

        // Stone archway: a wooden door for key-locked rooms, otherwise an iron portcullis that is
        // down while the room is being fought and rises when it's cleared
        bool isLocked = DoorLocked.TryGetValue(direction, out bool locked) && locked;
        DoorTargetType.TryGetValue(direction, out int arrivalType);
        var visual = new Rooms.DoorArch
        {
            Name = "Visual",
            Position = visualPosition - triggerPos,
            Rotation = Rooms.DoorArch.RotationFor(direction),
            Style = isLocked ? Rooms.DoorArch.GateStyle.WoodenDoor : Rooms.DoorArch.GateStyle.Portcullis,
            Accent = arrivalType switch
            {
                2 => new Color(0.95f, 0.25f, 0.30f),   // boss
                3 => new Color(1.0f, 0.85f, 0.30f),    // treasure
                4 => new Color(0.90f, 0.75f, 0.35f),   // shop
                GuestRooms.Type => GuestRooms.Tint,
                _ => new Color(0, 0, 0, 0)
            },
            ZIndex = 1 // pillars stand over the wall ends
        };
        visual.SetOpen(!isLocked, instant: true);   // a fight shuts it behind the hero, seen and heard
        visual.Modulate = ArtLibrary.GetWalls(ThemeId, out _)?.TintColor ?? Colors.White; // stone matches this area's walls
        door.AddChild(visual);

        // If locked, add a brass padlock icon
        if (isLocked)
        {
            var lockIcon = new Sprite2D
            {
                Name = "LockIcon",
                Texture = PlaceholderSprite.CreateKeyTexture(),
                Position = visualPosition - triggerPos,
                Scale = new Vector2(1.2f, 1.2f)
            };
            door.AddChild(lockIcon);
        }
        else if (DoorTargetType.TryGetValue(direction, out int targetType))
        {
            // Diegetic doorway heraldry for special rooms (Boss, Treasure, Shop)
            string sigil = targetType switch
            {
                2 => "💀",
                3 => "👑",
                4 => "⚖️",
                5 => "?",
                GuestRooms.Type => GuestRooms.Sign,
                _ => ""
            };

            if (!string.IsNullOrEmpty(sigil))
            {
                var sigilLabel = new Label
                {
                    Text = sigil,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Position = visualPosition - triggerPos - new Vector2(16, 16),
                    Size = new Vector2(32, 32)
                };
                sigilLabel.AddThemeFontSizeOverride("font_size", 16);

                Color sigilCol = targetType switch
                {
                    2 => new Color(0.95f, 0.25f, 0.30f),
                    3 => new Color(1.0f, 0.88f, 0.30f),
                    4 => new Color(0.90f, 0.78f, 0.35f),
                    5 => new Color(0.78f, 0.55f, 1.0f),
                    GuestRooms.Type => GuestRooms.Tint,
                    _ => Colors.White
                };
                sigilLabel.AddThemeColorOverride("font_color", sigilCol);
                door.AddChild(sigilLabel);

                if (targetType == 2)
                {
                    // Pulsating boss doom aura on door
                    var pulseTween = sigilLabel.CreateTween().SetLoops();
                    pulseTween.TweenProperty(sigilLabel, "scale", new Vector2(1.25f, 1.25f), 0.5)
                        .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                    pulseTween.TweenProperty(sigilLabel, "scale", Vector2.One, 0.5)
                        .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                }
            }
        }

        // Store direction as metadata
        door.SetMeta("direction", direction);
        door.SetMeta("locked", isLocked);

        _doorsContainer.AddChild(door);
        _doors.Add(door);
    }

    /// <summary>Puts down the stones and pots of the plan. The generator decides what is in the pots.</summary>
    public void BuildLayout(RoomPlan plan, RandomNumberGenerator rng)
        => Environments.RoomLayoutGenerator.Build(this, plan.Layout, plan.FlipX, plan.FlipY, rng);

    // ══════════════════════════════════════════════
    //  ENEMY MANAGEMENT
    // ══════════════════════════════════════════════

    /// <summary>
    /// Marks a combat chamber as Cursed (Nightmare Floor 5+), adding an arterial dread mist aura.
    /// </summary>
    public void SetCursed(bool cursed)
    {
        IsCursed = cursed;
        if (!cursed || _atmosphereContainer == null) return;

        SpawnWallTorches(GetTorchFlameColor());

        var cursedEmbers = AtmosphereGenerator.CreateEmberParticles(
            new Vector2(RoomWidth / 2.0f, RoomHeight * 0.65f),
            new Color(0.85f, 0.15f, 0.45f, 0.50f),
            24
        );
        _atmosphereContainer.AddChild(cursedEmbers);
    }

    /// <summary>For this long after the hero comes in, enemies can't hurt by touch. None of them shoots before 0.6 s.</summary>
    public const float HarmlessEntry = 0.5f;

    /// <summary>
    /// Puts the foes of the plan on their places. Call this after the room is built. The room's generator gives each its own seed.
    /// </summary>
    public void SpawnEnemies(RoomPlan plan, System.Func<FoeKind, PackedScene> sceneOf, RandomNumberGenerator rng, int floor, DifficultyMode difficulty)
    {
        if (plan.Foes.Count == 0)
        {
            SetCleared();
            return;
        }

        _plan = plan;
        _sceneOf = sceneOf;
        _foeFloor = floor;
        _foeMode = difficulty;
        // The certain champion of a cursed room is the first of the group, not a Turret that was only placed first
        var champion = plan.Cursed ? plan.Group.Foes[0] : (FoeKind?)null;

        for (int i = 0; i < plan.Foes.Count; i++)
        {
            var (kind, at) = plan.Foes[i];
            SpawnFoe(kind, at, rng, champion == kind, i >= plan.Foes.Count - plan.Added);
            if (champion == kind) champion = null;
        }

        // Lock doors when enemies are present
        UpdateDoorVisuals(locked: true, audible: true);
    }

    /// <summary>For tests.</summary>
    public void DebugCallChampions(int count) { using var rng = new RandomNumberGenerator { Seed = 1 }; CallChampions(count, rng); }

    private RoomPlan _plan;
    private System.Func<FoeKind, PackedScene> _sceneOf;
    private int _foeFloor;
    private DifficultyMode _foeMode;

    private BaseEnemy SpawnFoe(FoeKind kind, Vector2 at, RandomNumberGenerator rng, bool champion, bool leavesNothing)
    {
        var enemy = _sceneOf(kind).Instantiate<BaseEnemy>();
        enemy.SpawnSeed = rng.Randi() + 1ul;   // never 0, which means "none"
        enemy.SpawnFloor = _foeFloor;
        enemy.SpawnDifficulty = _foeMode;
        enemy.ForceChampion = champion;
        enemy.LeavesNothing = leavesNothing;
        enemy.HarmlessFor = HarmlessEntry;
        enemy.Position = at;
        enemy.EnemyDied += () => { LastFoeAt = enemy.GlobalPosition; OnEnemyDied(); };
        EnemiesRemaining++;
        _enemiesContainer.AddChild(enemy);
        _enemies.Add(enemy);
        return enemy;
    }

    /// <summary>
    /// Makes this many ordinary foes of the fight champions; where too few are left, another foe comes as one. They leave nothing. It draws only
    /// from its own generator, so all other foes stay what they are.
    /// </summary>
    public void CallChampions(int count, RandomNumberGenerator rng)
    {
        for (int i = 0; i < count; i++)
        {
            var ordinary = _enemies.FindAll(e => IsInstanceValid(e) && e.Champion == ChampionType.None);
            BaseEnemy chosen;
            if (ordinary.Count > 0) chosen = ordinary[rng.RandiRange(0, ordinary.Count - 1)];
            else
            {
                _plan = FloorPlan.WithOneMore(_plan, _foeFloor, rng);
                var (kind, at) = _plan.Foes[^1];
                chosen = SpawnFoe(kind, at, rng, false, true);
                if (chosen.Champion != ChampionType.None) continue;
            }
            ChampionType[] kinds = chosen is TurretEnemy   // it never walks: speed would be no danger
                ? [ChampionType.Crimson, ChampionType.Plague, ChampionType.Volatile]
                : [ChampionType.Crimson, ChampionType.Zephyr, ChampionType.Plague, ChampionType.Volatile];
            chosen.BecomeChampion(kinds[rng.RandiRange(0, kinds.Length - 1)]);
        }
    }

    /// <summary>What the room was filled with, one line, before anything has moved (debug/test helper).</summary>
    public string DebugContent()
    {
        var parts = new List<string>();
        foreach (var e in _enemies)
            if (IsInstanceValid(e)) parts.Add($"{e.GetType().Name}@{e.Position.X:0.0},{e.Position.Y:0.0}/{e.Champion}+{e.SecondaryChampion}");
        if (GetNodeOrNull("Obstacles") is { } obstacles)
            foreach (var n in obstacles.GetChildren())
                if (n is Environments.RoomObstacle o) parts.Add($"{o.Type}@{o.Position.X:0},{o.Position.Y:0}");
        return (IsCursed ? "cursed " : "") + string.Join(" ", parts);
    }

    /// <summary>Where the last enemy fell.</summary>
    public Vector2 LastFoeAt { get; private set; }

    private void OnEnemyDied()
    {
        EnemiesRemaining--;

        if (EnemiesRemaining <= 0)
        {
            ClearRoom();
        }
    }

    private void ClearRoom()
    {
        IsCleared = true;
        UpdateDoorVisuals(locked: false, audible: true);

        // One accent for the last kill: slow for a moment, a swell, then the chime and the banner. A dead hero has won nothing
        CameraShaker.Shake(0.20f);
        if (!HeroFell)
        {
            _wonSlow = TimeScaleService.Push(this, 0.35f, 0.4f);
            _wonUntold = true;
            AudioManager.Instance?.PlaySfx(SfxType.RoomSwell, 0.0f);
            GetTree().CreateTimer(0.25, processAlways: true, processInPhysics: false, ignoreTimeScale: true).Timeout += () => { if (IsInstanceValid(this)) TellWon(); };
        }

        foreach (var door in _doors)
        {
            var visual = door.GetNodeOrNull<Rooms.DoorArch>("Visual");
            if (visual != null)
            {
                var unsealTween = visual.CreateTween();
                unsealTween.TweenProperty(visual, "scale", new Vector2(1.22f, 1.22f), 0.12)
                    .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                unsealTween.TweenProperty(visual, "scale", Vector2.One, 0.15)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            }

            SpawnDoorUnsealParticles(door.GlobalPosition);
        }

        EmitSignal(SignalName.RoomCleared);
        GameManager.Instance?.OnRoomCleared();
    }

    private int _wonSlow;
    private bool _wonUntold;
    private static bool HeroFell => Player.PlayerController.Instance is { } hero && IsInstanceValid(hero) && hero.Stats.CurrentHealth <= 0;

    private void TellWon()
    {
        if (!_wonUntold) return;
        _wonUntold = false;
        if (HeroFell) return;
        AudioManager.Instance?.PlaySfx(SfxType.RoomClear, 0.0f);
        UI.HUD.Instance?.ShowRoomClearedBanner();
    }

    /// <summary>The hero leaves: a win not told yet is told now, and its slow motion ends (never a hit pause).</summary>
    public void Leave()
    {
        TellWon();
        TimeScaleService.Pop(_wonSlow);
    }

    private void SpawnDoorUnsealParticles(Vector2 pos)
    {
        var particles = new CpuParticles2D
        {
            GlobalPosition = pos,
            Emitting = true,
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = 14,
            Lifetime = 0.45,
            Direction = new Vector2(0, -1),
            Spread = 180.0f,
            Gravity = new Vector2(0, 40),
            InitialVelocityMin = 35.0f,
            InitialVelocityMax = 80.0f,
            ScaleAmountMin = 2.0f,
            ScaleAmountMax = 3.5f,
            Color = new Color(0.40f, 0.95f, 0.55f, 0.9f)
        };
        GetTree().CurrentScene?.AddChild(particles);
        particles.GetTree()?.CreateTimer(0.6).Connect("timeout", Callable.From(particles.QueueFree));
    }

    /// <summary>
    /// Lock the room (doors become red/solid) during combat.
    /// </summary>
    public void LockRoom()
    {
        IsCleared = false;
        UpdateDoorVisuals(locked: true, audible: true);
    }

    /// <summary>
    /// Mark this room as already cleared (for revisiting).
    /// </summary>
    public void SetCleared()
    {
        IsCleared = true;
        UpdateDoorVisuals(locked: false, audible: true);   // silent unless a gate moves: after a boss
    }

    private void UpdateDoorVisuals(bool locked, bool audible = false)
    {
        bool moved = false;
        foreach (var door in _doors)
        {
            var visual = door.GetNodeOrNull<Rooms.DoorArch>("Visual");
            if (visual == null) continue;
            // Key-locked doors stay shut until a key opens them; the rest follow the room's seal
            bool keyLocked = door.HasMeta("locked") && (bool)door.GetMeta("locked");
            moved |= visual.SetOpen(!locked && !keyLocked);
        }
        if (moved && audible) AudioManager.Instance?.PlaySfx(locked ? SfxType.DoorClose : SfxType.DoorOpen);
    }

    /// <summary>
    /// Get the spawn position for the player when entering from a direction.
    /// </summary>
    public Vector2 GetPlayerSpawnPosition(string fromDirection)
    {
        float margin = WallThickness + 55.0f;

        return fromDirection switch
        {
            "top"    => new Vector2(RoomWidth / 2, margin),
            "bottom" => new Vector2(RoomWidth / 2, RoomHeight - margin),
            "left"   => new Vector2(margin, RoomHeight / 2),
            "right"  => new Vector2(RoomWidth - margin, RoomHeight / 2),
            _        => new Vector2(RoomWidth / 2, RoomHeight / 2)
        };
    }
}

/// <summary>
/// Forward reference — needed for Room to reference BaseEnemy.
/// Actual class is in BaseEnemy.cs
/// </summary>
// Note: BaseEnemy is already defined in enemies/BaseEnemy.cs
