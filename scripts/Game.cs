using Godot;

namespace Veilbound;

/// <summary>
/// Main game scene. This is the root of a roguelite run.
/// Sets up the room manager, player, camera, and HUD, then
/// connects them together.
/// </summary>
public partial class Game : Node2D
{
    private Player.PlayerController _player;
    private Systems.RoomManager _roomManager;
    private UI.HUD _hud;
    private Systems.CameraShaker _camera;
    private bool _summaryShown = false;
    private CanvasModulate _ambient;   // dark per-room ambient for the world (HUD is on CanvasLayers)
    private Tween _ambientTween;

    public override void _Ready()
    {
        // Pixel-art world: every world sprite (player, rooms, enemies, effects) inherits crisp
        // nearest-neighbour filtering. The HUD lives on CanvasLayers, so menus and soft UI
        // gradients keep the project's default smooth filtering.
        TextureFilter = TextureFilterEnum.Nearest;

        // World lighting: ambient darkness set per room in UpdateAmbientLight; torches and the
        // player's lantern light it back up
        _ambient = new CanvasModulate { Name = "AmbientLight", Color = Colors.White };
        AddChild(_ambient);

        AddWorldGrade();

        // Create player
        var playerScene = GD.Load<PackedScene>("res://scenes/player/Player.tscn");
        _player = playerScene.Instantiate<Player.PlayerController>();
        _player.GlobalPosition = new Vector2(640, 360); // Center of viewport
        AddChild(_player);

        // Create camera following player with screen trauma shake
        _camera = new Systems.CameraShaker();
        _camera.Enabled = true;
        _camera.PositionSmoothingEnabled = true;
        _camera.PositionSmoothingSpeed = 12.0f;
        // Lock camera to room (don't scroll beyond room bounds)
        _camera.LimitLeft = 0;
        _camera.LimitTop = 0;
        _camera.LimitRight = (int)Systems.Room.RoomWidth;
        _camera.LimitBottom = (int)Systems.Room.RoomHeight;
        _player.AddChild(_camera);

        // Create room manager
        _roomManager = new Systems.RoomManager();
        AddChild(_roomManager);

        // Hits, kills and impacts: listens to GameEvents
        AddChild(new Systems.HitEffects { Name = "HitEffects" });
        AddChild(new Systems.PowerSigns { Name = "PowerSigns" });
        AddChild(new UI.DangerEdge { Name = "DangerEdge" });
        AddChild(new UI.RoomVeil { Name = "RoomVeil" });

        // Create HUD
        var hudScene = GD.Load<PackedScene>("res://scenes/ui/HUD.tscn");
        _hud = hudScene.Instantiate<UI.HUD>();
        AddChild(_hud);
        UI.HudSkin.Apply(_hud); // outlined counters, floor-name plate

        // Corner panels turn see-through over the game (Settings → HUD Corners)
        var cornerFader = new UI.HudCornerFader { Name = "HudCornerFader" };
        cornerFader.Track(_hud.GetNodeOrNull<Control>("TopLeftPanel"), _hud.GetNodeOrNull<Control>("TopRightPanel"));
        _hud.AddChild(cornerFader);

        // Connect signals
        _player.HealthChanged += OnPlayerHealthChanged;
        _player.PlayerDied += OnPlayerDied;
        _player.StatsChanged += OnPlayerStatsChanged;
        _player.ConsumablesChanged += OnConsumablesChanged;
        _player.ActiveItemChanged += OnActiveItemChanged;
        _player.RallyChanged += (rallyHp, timer) => _hud?.UpdateRally(rallyHp, timer);
        HookRoomManagerSignals();

        if (Systems.GameManager.Instance != null)
        {
            Systems.GameManager.Instance.RoomCleared += OnRoomCleared;
            Systems.GameManager.Instance.FloorChanged += OnFloorChanged;
            Systems.GameManager.Instance.RunEnded += OnRunEnded;
        }
        Systems.GameEvents.DuelEnded += OnDuelEnded;

        // Continued runs: show restored relics and active item now that the HUD exists
        foreach (var relic in _player.Stats.CollectedItems)
        {
            _hud?.AddPassiveRelic(relic);
        }
        _player.NotifyActiveItemChanged();

        // Initial HUD & Minimap update
        OnPlayerHealthChanged(_player.Stats.CurrentHealth, _player.Stats.MaxHealth);
        OnPlayerStatsChanged();
        OnConsumablesChanged(_player.Stats.Coins, _player.Stats.Bombs, _player.Stats.Keys);
        _hud?.UpdateFloorDisplay(Systems.GameManager.Instance?.CurrentFloor ?? 1);
        _hud?.UpdateRoomsDisplay(Systems.GameManager.Instance?.RoomsCleared ?? 0);
        OnRoomEntered(_roomManager.CurrentRoomPos);

        int startFloor = Systems.GameManager.Instance?.CurrentFloor ?? 1;
        var chapter = Systems.DifficultyScaler.GetFloorChapter(startFloor);
        var startMode = Systems.DifficultyScaler.CurrentMode;
        if (Systems.GameManager.Instance?.StartedInOldDungeon == true)
        {
            _hud?.ShowEscalationBanner("The dungeon has changed since this run began.", Systems.GameManager.Instance.RunContentVersion < 3 ? "Rooms you had not cleared then are new." : "This run goes on without what is new.", new Color(0.80f, 0.78f, 0.92f));
        }
        else if (startFloor == 1 && Systems.BossDuels.Active == null)
        {
            if (startMode != Systems.DifficultyMode.Normal)
            {
                var profile = Systems.DifficultyScaler.GetProfile(startMode);
                _hud?.ShowEscalationBanner(
                    $"{chapter.Title} · {profile.ShortName}",
                    chapter.Subtitle,   // the goal of the run
                    profile.AccentColor
                );
            }
            else
            {
                _hud?.ShowEscalationBanner(chapter.Title, chapter.Subtitle, chapter.Accent);
            }
        }
    }

    private void OnPlayerStatsChanged()
    {
        if (_player == null || _hud == null) return;
        _hud.UpdateStats(
            _player.Stats.Damage,
            _player.Stats.FireRate,
            _player.Stats.MoveSpeed,
            _player.Stats.ProjectileRange
        );
    }

    private void OnConsumablesChanged(int coins, int bombs, int keys)
    {
        _hud?.UpdateConsumables(coins, bombs, keys);
    }

    private void OnActiveItemChanged(string name, int currentCharges, int maxCharges)
    {
        _hud?.UpdateActiveItem(name, currentCharges, maxCharges);
    }

    private void HookRoomManagerSignals()
    {
        if (_roomManager == null) return;
        _roomManager.RoomEntered += OnRoomEntered;
        _roomManager.BossHealthChanged += (name, cur, max) => _hud?.ShowBossBar(name, cur, max);
        _roomManager.BossDefeated += () => _hud?.HideBossBar();
    }

    private void OnRoomEntered(Vector2I currentPos)
    {
        _hud?.UpdateMinimap(_roomManager.MapGrid, _roomManager.VisitedRooms, currentPos);
        UpdateAmbientLight();

        // Hide boss bar if entering a non-boss room
        if (_roomManager.Grid[currentPos.X, currentPos.Y] != 2)
        {
            _hud?.HideBossBar();
        }
    }

    /// <summary>
    /// Full-screen colour grade + vignette over the world only: a CanvasLayer at layer 5 sits above
    /// the world and below the HUD (layer 10), so the HUD and menus are never graded.
    /// </summary>
    private void AddWorldGrade()
    {
        const string path = "res://shaders/world_grade.gdshader";
        if (!ResourceLoader.Exists(path)) return;

        var layer = new CanvasLayer { Name = "WorldGrade", Layer = 5 };
        var rect = new ColorRect
        {
            Name = "GradeRect",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>(path) }
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        AddChild(Systems.GraphicsQuality.Optional(layer)); // Low graphics: no full-screen pass

        Systems.GraphicsQuality.Changed += UpdateAmbientLight;
    }

    /// <summary>Fades the world's ambient darkness to the current room's mood (HUD unaffected).</summary>
    private void UpdateAmbientLight()
    {
        var room = _roomManager?.CurrentRoom;
        if (_ambient == null || room == null || !IsInstanceValid(room)) return;

        var target = Systems.GraphicsQuality.AdjustAmbient(
            Systems.RoomLighting.GetAmbient(room.Theme, room.RoomType, room.IsCursed));
        Systems.RoomLighting.SetCurrentAmbient(target);
        _ambientTween?.Kill();
        _ambientTween = CreateTween();
        _ambientTween.TweenProperty(_ambient, "color", target, 0.35);
    }

    private void OnPlayerHealthChanged(int currentHealth, int maxHealth)
    {
        _hud?.UpdateHearts(currentHealth, maxHealth);
    }

    private readonly int _run = Systems.GameManager.Instance?.RunNumber ?? 0;

    private void OnPlayerDied()
    {
        if (_summaryShown) return;   // the run was won in the moment the hero fell
        if (Systems.GameManager.Instance is { } current && current.RunNumber != _run) return;   // a new run has begun already
        GD.Print("Player died! Recording run and showing Game Over summary.");
        if (Systems.GameManager.Instance != null)
        {
            Systems.GameManager.Instance.EndRun(victory: false);
        }
        else
        {
            FinalizeAndShowSummary(victory: false);
        }
    }

    private void OnRunEnded(bool victory)
    {
        FinalizeAndShowSummary(victory);
    }

    /// <summary>A boss fought again has its own short page: there is no run to sum up.</summary>
    private void OnDuelEnded(bool won)
    {
        if (_summaryShown) return;
        _summaryShown = true;
        GetTree().Paused = true;
        _hud.HideBossBar();
        if (won) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Victory, 0.0f);
        _hud.AddChild(new UI.DuelResult());
    }

    private async void FinalizeAndShowSummary(bool victory)
    {
        if (_summaryShown) return;
        _summaryShown = true;

        var gm = Systems.GameManager.Instance;
        int floor = gm?.CurrentFloor ?? 1;
        int rooms = gm?.RoomsCleared ?? 0;
        int enemies = _player?.Stats?.EnemiesKilled ?? 0;
        int items = _player?.Stats?.ItemsCollected ?? 0;
        var difficulty = gm?.SelectedDifficulty ?? Systems.DifficultyMode.Normal;
        var heroClass = gm?.SelectedClass ?? Systems.PlayerClass.Wanderer;
        double duration = gm?.RunElapsedSeconds ?? 0.0;

        int previewScore = Systems.DatabaseManager.CalculateRunScore(floor, rooms, enemies, items, difficulty, victory);
        var db = Systems.DatabaseManager.Instance;
        string pendingMsg = db != null && db.IsAuthenticated
            ? (db.IsCloudConfigured ? "⏳ Syncing High Score with Cloud..." : "⏳ Saving score...")
            : "Guest run — sign in from the Main Menu to save High Scores.";

        _hud?.HideBossBar();
        _hud?.ShowRunSummary(floor, rooms, enemies, items, victory, duration,
            new Systems.RunRecordOutcome(previewScore, false, false, 0, pendingMsg));

        if (db == null) return;
        // Showcase demo runs (demo profile, unlock-all) and Trials never reach the leaderboards
        if (gm?.ActiveTrial != null)
        {
            _hud?.UpdateRunRecordOutcome(new Systems.RunRecordOutcome(previewScore, false, false, 0, $"Trial · {gm.ActiveTrial.Name} — not ranked."));
            return;
        }
        if (gm?.IsSeededRun == true)
        {
            _hud?.UpdateRunRecordOutcome(new Systems.RunRecordOutcome(previewScore, false, false, 0, "Chosen seed — not ranked."));
            return;
        }
        if (gm?.RunBurdens.Count > 0)
        {
            _hud?.UpdateRunRecordOutcome(new Systems.RunRecordOutcome(previewScore, false, false, 0, "Run with burdens — not ranked."));
            return;
        }
        if (gm is { RunPath: not "" })
        {
            _hud?.UpdateRunRecordOutcome(new Systems.RunRecordOutcome(previewScore, false, false, 0, "Run with a Path, not ranked."));
            return;
        }
        if (gm?.DemoMode == true)
        {
            _hud?.UpdateRunRecordOutcome(new Systems.RunRecordOutcome(previewScore, false, false, 0, "Showcase demo run — not recorded."));
            return;
        }

        bool daily = gm?.IsDailyRun == true;
        var outcome = await db.RecordCompletedRunAsync(floor, rooms, enemies, items, difficulty, heroClass, victory, duration,
            !daily ? "standard" : gm.StartedInOldDungeon ? Systems.DatabaseManager.OldDaily : "daily", daily ? Systems.RunRng.Seed.ToString() : null, daily ? gm.DailyDate : null,
            gm?.RunContentVersion ?? Systems.ContentVersion.Current);
        if (!GodotObject.IsInstanceValid(this) || !GodotObject.IsInstanceValid(_hud)) return;

        _hud.UpdateRunRecordOutcome(outcome);
    }

    private void OnRoomCleared()
    {
        int roomsCleared = Systems.GameManager.Instance?.RoomsCleared ?? 0;
        _hud?.UpdateRoomsDisplay(roomsCleared);
    }

    private void OnFloorChanged(int newFloor)
    {
        _hud?.UpdateFloorDisplay(newFloor);
        _hud?.HideBossBar();

        // Regenerate new dungeon floor
        _roomManager?.QueueFree();
        _roomManager = new Systems.RoomManager();
        AddChild(_roomManager);
        HookRoomManagerSignals();

        // Reset player visuals and position for new floor
        if (_player != null)
        {
            _player.GlobalPosition = new Vector2(640, 360);
            _player.Scale = Vector2.One;
            _player.Modulate = Colors.White;
        }

        OnRoomEntered(_roomManager.CurrentRoomPos);

        var chapter = Systems.DifficultyScaler.GetFloorChapter(newFloor);
        if (Systems.DifficultyScaler.IsMilestoneFloor(newFloor))
        {
            _hud?.ShowEscalationBanner(
                $"{chapter.Title}  (MILESTONE)",
                Systems.DifficultyScaler.GetMilestoneDescription(newFloor),
                new Color(1.0f, 0.72f, 0.25f)
            );
        }
        else
        {
            _hud?.ShowEscalationBanner(chapter.Title, chapter.Subtitle, chapter.Accent);
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_summaryShown) return;

        // The map pauses the game, and this node with it, so the open map closes itself (TacticalMapOverlay)
        if (@event.IsActionPressed("toggle_map"))
        {
            _hud?.ToggleTacticalMap();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("ui_cancel"))
        {
            _hud?.TogglePauseMenu();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree()
    {
        Systems.GraphicsQuality.Changed -= UpdateAmbientLight;
        if (Systems.GameManager.Instance != null)
        {
            Systems.GameManager.Instance.RoomCleared -= OnRoomCleared;
            Systems.GameManager.Instance.FloorChanged -= OnFloorChanged;
            Systems.GameManager.Instance.RunEnded -= OnRunEnded;
        }
        Systems.GameEvents.DuelEnded -= OnDuelEnded;
    }
}
