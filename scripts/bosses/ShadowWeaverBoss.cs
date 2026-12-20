using Godot;
using System.Collections.Generic;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 2 boss: The Shadow Weaver, a two-phase arachnid sorcerer.
/// - Teleports with a void telegraph at its destination, then fires an aimed fan.
/// - Rotating twin spiral bursts (triple spiral in phase 2).
/// - Casts sticky webs that slow the player (the dodge dash ignores the slow).
/// - At 50% HP it shrieks, summons 2 Flies and attacks faster.
/// </summary>
public partial class ShadowWeaverBoss : BossBase
{
    public const string BossName = "THE SHADOW WEAVER";

    public override string DisplayName => BossName;
    protected override Color DeathColor => new(0.70f, 0.40f, 1.0f);

    /// <summary>Astral motes drifting around the Weaver.</summary>
    protected override CpuParticles2D CreateAmbientFx()
    {
        var fx = MakeMotes(new Color(0.78f, 0.55f, 1.0f), new Vector2(0, -10), 38f, 16);
        fx.TangentialAccelMin = 18f;
        fx.TangentialAccelMax = 30f;
        return fx;
    }

    public override string GetIntroSubtitle(int attackTier) => attackTier >= 2
        ? "Matriarch of the Starless Loom"
        : attackTier == 1
            ? "Frenzied Sorceress of the Astral Sanctum"
            : "Sorceress of the Astral Sanctum";

    private enum WeaverState { Idle, Vanishing, Appearing, Spiral, CastingWeb, Shrieking }

    // Room interior bounds (boss is a child of the Room node, so these are local coordinates)
    private const float MinX = 150.0f, MaxX = Systems.Room.RoomWidth - 150.0f;
    private const float MinY = 140.0f, MaxY = Systems.Room.RoomHeight - 140.0f;
    private const int MaxActiveWebs = 4;

    private static readonly Color TearColor = new(0.70f, 0.35f, 1.0f);
    private static Texture2D _tearTexture;

    private WeaverState _state = WeaverState.Idle;
    private double _stateTimer = 1.6;
    private Node2D _player;
    private PackedScene _projectileScene;
    private PackedScene _flyScene;

    private int _attackTier = 0;
    private float _projectileSpeedMult = 1.0f;
    private int _projectileDamage = 1;
    private float _cadence = 1.0f;   // < 1 = faster attacks
    private bool _phaseTwo = false;
    private WeaverState _lastAttack = WeaverState.Idle;
    private int _attacksSinceWeb = 0;

    // Teleport
    private Vector2 _teleportTarget;

    // Spiral
    private double _spiralShotTimer = 0.0;
    private float _spiralAngle = 0.0f;
    private float _spiralSpinDir = 1.0f;

    private readonly List<Enemies.BaseEnemy> _summons = new();

    protected override void EnemyReady()
    {
        MaxHealth = 110.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 70.0f;
        ContactDamage = 1.0f;

        _projectileScene = GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
        _flyScene = GD.Load<PackedScene>("res://scenes/enemies/FlyEnemy.tscn");
        _tearTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(7, TearColor);
        AttachPuppet();
    }

    private Puppets.WeaverPuppet _puppet;

    /// <summary>Entrance: the Weaver lowers itself from the ceiling on a silk thread, legs tucked.</summary>
    protected override void PlayEntrance()
    {
        if (Sprite == null) return;
        const float start = -300f;
        var thread = new Line2D
        {
            Name = "EntranceThread",
            Width = 1.5f,
            DefaultColor = new Color(0.86f, 0.80f, 1.0f, 0.8f),
            Points = new[] { new Vector2(0, -440), new Vector2(0, start - 20) },
            ShowBehindParent = true
        };
        AddChild(thread);
        Sprite.Offset = new Vector2(0, start);
        _puppet?.SetPose(Puppets.WeaverPuppet.Pose.Crouch, 1.1f);

        var descend = CreateTween();
        descend.TweenMethod(Callable.From<float>(y =>
        {
            if (Sprite == null) return;
            Sprite.Offset = new Vector2(0, Mathf.Round(y));
            thread.SetPointPosition(1, new Vector2(0, y - 20));
        }), start, 0f, 1.0).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        descend.TweenProperty(thread, "modulate:a", 0.0f, 0.4);
        descend.TweenCallback(Callable.From(thread.QueueFree));
    }

    /// <summary>Animated legs: the body texture is drawn without them, the puppet draws them live.</summary>
    private void AttachPuppet()
    {
        if (Sprite == null) return;
        Sprite.Texture = Systems.AssetGenerator.ShadowWeaverBodyTexture;
        _puppet = new Puppets.WeaverPuppet { Name = "WeaverPuppet", ShowBehindParent = true, Rim = OutlineColor };
        Sprite.AddChild(_puppet);
    }
    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _attackTier = Systems.DifficultyScaler.GetBossAttackTier(floor, mode);
        _projectileSpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        _projectileDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode);
        _cadence = _attackTier >= 2 ? 0.78f : (_attackTier == 1 ? 0.88f : 1.0f);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
        _stateTimer -= delta;

        if (!_phaseTwo && CurrentHealth <= MaxHealth * 0.5f && _state == WeaverState.Idle)
        {
            StartShriek();
        }

        switch (_state)
        {
            case WeaverState.Idle:       HandleIdle(); break;
            case WeaverState.Vanishing:  HandleVanishing(); break;
            case WeaverState.Appearing:  HandleAppearing(); break;
            case WeaverState.Spiral:     HandleSpiral(delta); break;
            case WeaverState.CastingWeb: HandleCastingWeb(); break;
            case WeaverState.Shrieking:  HandleShriek(); break;
        }

        EmitBossHealth();
    }

    // ══════════════════════════════════════════════
    //  IDLE: drift around the player at a distance, then pick an attack
    // ══════════════════════════════════════════════

    private void HandleIdle()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player))
        {
            Vector2 away = GlobalPosition - _player.GlobalPosition;
            if (away == Vector2.Zero) away = Vector2.Up;
            // Orbit: keep ~240px away while circling sideways
            Vector2 desired = _player.GlobalPosition + away.Normalized().Rotated(0.35f) * 240.0f;
            Vector2 dir = desired - GlobalPosition;
            Velocity = dir.Length() > 8.0f ? dir.Normalized() * MoveSpeed : Vector2.Zero;

            if (Sprite != null) Sprite.FlipH = _player.GlobalPosition.X < GlobalPosition.X;
        }
        else
        {
            Velocity = Vector2.Zero;
        }

        if (_stateTimer > 0) return;

        float roll = Rng.Deck.Randf();
        bool tooManyWebs = GetTree().GetNodesInGroup("boss_webs").Count >= MaxActiveWebs;

        // Webs are the Weaver's signature: guarantee one at least every third attack
        if (!tooManyWebs && (_attacksSinceWeb >= 2 || roll >= 0.67f)) StartWebCast();
        else if (roll < 0.34f && _lastAttack != WeaverState.Vanishing) StartVanish();
        else StartSpiral();
    }

    private void ReturnToIdle(double rest)
    {
        _state = WeaverState.Idle;
        _stateTimer = rest * _cadence * (_phaseTwo ? 0.8 : 1.0);
    }

    // ══════════════════════════════════════════════
    //  TELEPORT
    // ══════════════════════════════════════════════

    /// <summary>Starts an attack now (debug/test helper): "teleport", "spiral", "web" or "shriek".</summary>
    public void DebugForceAttack(string id)
    {
        switch (id)
        {
            case "teleport": StartVanish(); break;
            case "spiral": StartSpiral(); break;
            case "web": StartWebCast(); break;
            case "shriek": StartShriek(); break;
        }
    }

    /// <summary>Warning before each attack that fires (seconds).</summary>
    public const double SpiralWindup = 0.6;
    public const double ShriekRingDelay = 0.5;
    public const float TeleportTelegraph = 0.75f;   // vanish 0.45 + appear 0.3

    private void StartVanish()
    {
        LogAttack("teleport");
        _state = WeaverState.Vanishing;
        _lastAttack = WeaverState.Vanishing;
        _attacksSinceWeb++;
        _stateTimer = 0.45;
        Velocity = Vector2.Zero;
        _teleportTarget = PickTeleportTarget();

        SpawnVoidTelegraph(_teleportTarget);
        // The destination is marked until she reappears (0.75 s). She stays hittable while she fades:
        // she used to turn off her collision here, an invulnerability nothing announced.
        if (GetParent() is Node2D room)
        {
            var mark = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, room.ToGlobal(_teleportTarget), TeleportTelegraph, new Color(0.70f, 0.42f, 1.0f));
            mark.Radius = 34f;
        }

        if (Sprite != null)
        {
            var tween = CreateTween().SetParallel(true);
            tween.TweenProperty(Sprite, "scale", new Vector2(0.25f, 1.6f), 0.4);
            tween.TweenProperty(Sprite, "modulate:a", 0.0f, 0.4);
        }
    }

    private void HandleVanishing()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        Position = _teleportTarget;
        _state = WeaverState.Appearing;
        _puppet?.SetPose(Puppets.WeaverPuppet.Pose.Crouch, 0.35f); // lands low out of the void
        _stateTimer = 0.3;

        if (Sprite != null)
        {
            var tween = CreateTween().SetParallel(true);
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.25)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(Sprite, "modulate:a", 1.0f, 0.2);
        }
    }

    private void HandleAppearing()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        FireAimedFan(_phaseTwo ? 3 : 2, 14.0f, 210.0f);
        ReturnToIdle(1.3);
    }

    private Vector2 PickTeleportTarget()
    {
        Vector2 best = Position;
        float bestScore = -1.0f;
        Vector2 playerLocal = _player != null && GodotObject.IsInstanceValid(_player)
            ? ToLocalInRoom(_player.GlobalPosition)
            : new Vector2(Systems.Room.RoomWidth / 2.0f, Systems.Room.RoomHeight / 2.0f);

        // Try a few random spots; prefer ones a fair distance from both the player and the current spot
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector2(Rng.Range(MinX, MaxX), Rng.Range(MinY, MaxY));
            float dPlayer = p.DistanceTo(playerLocal);
            if (dPlayer < 190.0f) continue;
            float score = Mathf.Min(dPlayer, 420.0f) + p.DistanceTo(Position) * 0.3f;
            if (score > bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best;
    }

    private Vector2 ToLocalInRoom(Vector2 global)
    {
        return GetParent() is Node2D parent ? parent.ToLocal(global) : global;
    }

    private void SpawnVoidTelegraph(Vector2 localPos)
    {
        var parent = GetParent() as Node2D;
        if (parent == null) return;

        var voidFx = new CpuParticles2D
        {
            Position = localPos,
            Amount = 22,
            Lifetime = 0.45,
            OneShot = true,
            Explosiveness = 0.2f,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Ring,
            EmissionRingRadius = 34.0f,
            EmissionRingInnerRadius = 26.0f,
            RadialAccelMin = -160.0f,
            RadialAccelMax = -120.0f,
            Gravity = Vector2.Zero,
            ScaleAmountMin = 2.0f,
            ScaleAmountMax = 3.5f,
            Color = new Color(0.55f, 0.25f, 0.95f, 0.9f),
            ZIndex = 3
        };
        parent.AddChild(voidFx);
        voidFx.Emitting = true;
        GetTree().CreateTimer(0.9).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(voidFx)) voidFx.QueueFree();
        };
    }

    // ══════════════════════════════════════════════
    //  SPIRAL BURST
    // ══════════════════════════════════════════════

    private void StartSpiral()
    {
        LogAttack("spiral");
        _state = WeaverState.Spiral;
        _lastAttack = WeaverState.Spiral;
        _attacksSinceWeb++;
        _stateTimer = SpiralWindup + (_phaseTwo ? 1.75 : 1.35);
        _puppet?.SetPose(Puppets.WeaverPuppet.Pose.Rear, 0.6f + (float)SpiralWindup); // rears up to spin the spiral
        _spiralShotTimer = SpiralWindup; // wind-up before the first shot (was 0.25 s, below reaction time)
        var ring = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, GlobalPosition, (float)SpiralWindup, new Color(0.70f, 0.42f, 1.0f));
        ring.Radius = 44f;
        _spiralAngle = Rng.Range(0f, Mathf.Tau);
        _spiralSpinDir = Rng.Params.Randf() < 0.5f ? 1.0f : -1.0f;
        Velocity = Vector2.Zero;

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(1.15f, 0.88f), 0.2);
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.2);
        }
    }

    private void HandleSpiral(double delta)
    {
        Velocity = Vector2.Zero;
        _spiralShotTimer -= delta;

        if (_spiralShotTimer <= 0)
        {
            int arms = _phaseTwo ? 3 : 2;
            for (int i = 0; i < arms; i++)
            {
                float a = _spiralAngle + i * Mathf.Tau / arms;
                SpawnTear(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 165.0f);
            }
            _spiralAngle += Mathf.DegToRad(_attackTier >= 1 ? 17.0f : 15.0f) * _spiralSpinDir;
            _spiralShotTimer = _attackTier >= 2 ? 0.075 : 0.09;
        }

        if (_stateTimer <= 0) ReturnToIdle(1.2);
    }

    // ══════════════════════════════════════════════
    //  WEB CAST
    // ══════════════════════════════════════════════

    private void StartWebCast()
    {
        LogAttack("web");
        _state = WeaverState.CastingWeb;
        _lastAttack = WeaverState.CastingWeb;
        _puppet?.SetPose(Puppets.WeaverPuppet.Pose.Rear, 0.5f); // rears up to cast the web
        _attacksSinceWeb = 0;
        _stateTimer = 0.45;
        Velocity = Vector2.Zero;

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(0.9f, 1.18f), 0.35);
        }
    }

    private void HandleCastingWeb()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.15);
        }

        if (_player != null && GodotObject.IsInstanceValid(_player))
        {
            Vector2 target = ToLocalInRoom(_player.GlobalPosition);
            SpawnWeb(target);

            int extra = (_phaseTwo ? 2 : 1) + (_attackTier >= 2 ? 1 : 0);
            for (int i = 0; i < extra; i++)
            {
                float a = Rng.Range(0f, Mathf.Tau);
                float d = Rng.Range(110f, 190f);
                SpawnWeb(target + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d);
            }
        }

        ReturnToIdle(1.0);
    }

    private void SpawnWeb(Vector2 localPos)
    {
        if (GetParent() is not Node2D parent) return;
        if (GetTree().GetNodesInGroup("boss_webs").Count >= MaxActiveWebs + 2) return;

        localPos = new Vector2(Mathf.Clamp(localPos.X, MinX - 40, MaxX + 40), Mathf.Clamp(localPos.Y, MinY - 30, MaxY + 30));
        var web = new WebZone
        {
            Spin = Rng.Fx.RandfRange(0f, Mathf.Tau),
            Position = localPos,
            Radius = _phaseTwo ? 78.0f : 68.0f,
            SlowFactor = _attackTier >= 2 ? 0.40f : 0.45f
        };
        parent.AddChild(web);
    }

    // ══════════════════════════════════════════════
    //  PHASE 2 SHRIEK (50% HP): summon 2 Flies, faster attacks
    // ══════════════════════════════════════════════

    private void StartShriek()
    {
        LogAttack("shriek");
        _phaseTwo = true;
        _state = WeaverState.Shrieking;
        _puppet?.SetPose(Puppets.WeaverPuppet.Pose.Rear, 0.9f); // rears up to shriek
        _stateTimer = 0.8;
        Velocity = Vector2.Zero;

        Systems.CameraShaker.Shake(0.35f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossIntro, 0.0f, -4.0f);
        UI.HUD.Instance?.ShowEscalationBanner("THE WEAVER ENRAGES", "The loom tightens · Brood summoned", new Color(0.72f, 0.40f, 1.0f));

        BaseSpriteTintOverride(new Color(1.0f, 0.70f, 1.0f));
        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(1.3f, 1.3f), 0.25);
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.35);
        }

        SummonFlies(2);
        // A protective ring that also clears space around the boss, after a visible warning (it used
        // to fire instantly, under the banner)
        var warn = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, GlobalPosition, (float)ShriekRingDelay, new Color(0.70f, 0.42f, 1.0f));
        warn.Radius = 60f;
        GetTree().CreateTimer(ShriekRingDelay, false, true).Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(this) || IsDead || !IsInsideTree()) return;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.Tau / 12.0f;
                SpawnTear(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 150.0f);
            }
        };
    }

    private void HandleShriek()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer <= 0) ReturnToIdle(0.8);
    }

    private void BaseSpriteTintOverride(Color tint)
    {
        if (Sprite != null) Sprite.SelfModulate = tint;
    }

    private void SummonFlies(int count)
    {
        if (_flyScene == null || GetParent() is not Node2D parent) return;

        for (int i = 0; i < count; i++)
        {
            var fly = _flyScene.Instantiate<Enemies.BaseEnemy>();
            float side = i % 2 == 0 ? -1.0f : 1.0f;
            fly.Position = Position + new Vector2(side * 56.0f, -24.0f);
            fly.SpawnFloor = SpawnFloor;
            fly.SpawnDifficulty = SpawnDifficulty;
            parent.CallDeferred(Node.MethodName.AddChild, fly);
            _summons.Add(fly);
        }
    }

    // ══════════════════════════════════════════════
    //  PROJECTILES
    // ══════════════════════════════════════════════

    private void FireAimedFan(int halfCount, float stepDegrees, float speed)
    {
        if (_player == null || !GodotObject.IsInstanceValid(_player)) return;

        float baseAngle = (_player.GlobalPosition - GlobalPosition).Angle();
        for (int i = -halfCount; i <= halfCount; i++)
        {
            float a = baseAngle + Mathf.DegToRad(i * stepDegrees);
            SpawnTear(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed);
        }
    }

    private void SpawnTear(Vector2 direction, float speed)
    {
        if (_projectileScene == null) return;

        var proj = _projectileScene.Instantiate<Enemies.EnemyProjectile>();
        proj.Direction = direction;
        proj.Speed = speed * _projectileSpeedMult;
        proj.Damage = _projectileDamage;
        proj.GlobalPosition = GlobalPosition;

        var sprite = proj.GetNodeOrNull<Sprite2D>("Sprite2D");
        if (sprite != null) sprite.Texture = _tearTexture;

        GetTree().CurrentScene?.AddChild(proj);
    }

    // ══════════════════════════════════════════════
    //  DEATH: clean up webs and summoned flies
    // ══════════════════════════════════════════════

    protected override void Die()
    {
        foreach (var node in GetTree().GetNodesInGroup("boss_webs"))
        {
            if (node is WebZone web) web.Dissolve();
        }

        foreach (var fly in _summons)
        {
            if (!GodotObject.IsInstanceValid(fly) || !fly.IsInsideTree()) continue;
            var tween = fly.CreateTween();
            tween.TweenProperty(fly, "modulate:a", 0.0f, 0.3);
            tween.TweenCallback(Callable.From(fly.QueueFree));
        }
        _summons.Clear();

        base.Die();
    }
}
