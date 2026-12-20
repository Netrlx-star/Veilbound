using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 3 boss: The Veil Sovereign, a winged dual-blade arch-phantom guarding the Victory Portal.
/// - Blade Sweep: a red warning cone, then a heavy strike. The Bladesmith can parry it by slashing
///   the Sovereign during the warning, which staggers it for a free damage window.
/// - Orbital Rings: expanding rings of tears, each with a safe gap that shifts between rings.
/// - Blade Charge: a telegraphed line, then a fast charge that ends in an impact burst.
/// - Phase 2 at 50% HP: double sweeps and an extra ring.
/// </summary>
public partial class VeilSovereignBoss : BossBase
{
    public const string BossName = "THE VEIL SOVEREIGN";

    public override string DisplayName => BossName;
    protected override Color DeathColor => new(1.0f, 0.85f, 0.35f);

    /// <summary>Golden motes drifting down like feathers from the Sovereign's wings.</summary>
    protected override CpuParticles2D CreateAmbientFx()
    {
        var fx = MakeMotes(new Color(1.0f, 0.88f, 0.5f), new Vector2(0, 22), 46f, 18);
        fx.Direction = new Vector2(0, 1);
        fx.Spread = 60f;
        fx.Lifetime = 2.6;
        return fx;
    }

    public override string GetIntroSubtitle(int attackTier) => attackTier switch
    {
        >= 2 => "Ascended Monarch · The Veil Unmade",
        1 => "Gilded Judge of the Veil Core",
        _ => "Sovereign of the Veil Core"
    };

    private enum SovereignState { Idle, SweepWindup, ChargeWindup, Charging, Rings, Staggered, Ascending }

    private const float SweepRadius = 175.0f;
    private const float SweepHalfAngle = 1.31f;   // ~75 degrees each side
    private const float ChargeSpeed = 580.0f;
    public const double ChargeTime = 0.85;
    public const double ChargeWindup = 0.7;
    public const double ChargeAimLock = 0.3;      // the line stops tracking this long before launch
    public const double ImpactRingDelay = 0.3;    // crack flash before the impact ring
    public const double RingsWindup = 0.6;        // was 0.35 s, a pose only
    private float BodyRadius => (CollisionShape?.Shape as CircleShape2D)?.Radius ?? 24f;
    /// <summary>The charge warning: as wide as the body that hits, as long as the charge can travel.</summary>
    public float ChargeLineWidth => BodyRadius * 2f;
    public float ChargeLineLength => ChargeSpeed * (float)ChargeTime + BodyRadius;
    private const double ParryStaggerTime = 1.7;

    private static readonly Color TearColor = new(1.0f, 0.82f, 0.30f);
    private static Texture2D _tearTexture;

    private SovereignState _state = SovereignState.Idle;
    private double _stateTimer = 1.8;
    private Node2D _player;
    private PackedScene _projectileScene;

    private int _attackTier = 0;
    private float _projectileSpeedMult = 1.0f;
    private int _projectileDamage = 1;
    private int _sweepDamage = 2;
    private float _cadence = 1.0f;
    private bool _phaseTwo = false;
    private SovereignState _lastAttack = SovereignState.Idle;

    // Sweep
    private SovereignSweep _sweepFx;
    private float _sweepAim;
    private int _sweepsLeft = 0;

    // Charge
    private Vector2 _chargeDir;
    private TelegraphDecal _chargeLine;

    // Rings
    private int _ringsLeft = 0;
    private double _ringTimer = 0.0;
    private int _ringGapIndex = 0;

    /// <summary>True right after a successful parry, for tests and HUD hooks.</summary>
    public bool IsStaggered => _state == SovereignState.Staggered;

    protected override void EnemyReady()
    {
        MaxHealth = 140.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 55.0f;
        ContactDamage = 2.0f;

        _projectileScene = GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
        _tearTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(7, TearColor);
        AttachPuppet();
    }

    private Puppets.SovereignPuppet _puppet;

    /// <summary>Entrance: the Sovereign glides down from above with its wings spread wide.</summary>
    protected override void PlayEntrance()
    {
        if (_puppet == null) { base.PlayEntrance(); return; }
        _puppet.EntranceOffset = -220f;
        _puppet.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.3f);
        CreateTween().TweenProperty(_puppet, "EntranceOffset", 0.0f, 1.1)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Flapping wings and hover: the body texture is drawn without wings, the puppet adds them.</summary>
    private void AttachPuppet()
    {
        if (Sprite == null) return;
        Sprite.Texture = Systems.AssetGenerator.VeilSovereignBodyTexture;
        _puppet = new Puppets.SovereignPuppet { Name = "SovereignPuppet", ShowBehindParent = true };
        Sprite.AddChild(_puppet);
    }
    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _attackTier = Systems.DifficultyScaler.GetBossAttackTier(floor, mode);
        _projectileSpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        _projectileDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode);
        _sweepDamage = Systems.DifficultyScaler.ScaleIntegerDamage(2.0f, floor, mode);
        _cadence = _attackTier >= 2 ? 0.8f : (_attackTier == 1 ? 0.9f : 1.0f);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
        _stateTimer -= delta;

        if (!_phaseTwo && CurrentHealth <= MaxHealth * 0.5f && _state == SovereignState.Idle)
        {
            StartAscend();
        }

        switch (_state)
        {
            case SovereignState.Idle:         HandleIdle(); break;
            case SovereignState.SweepWindup:  HandleSweepWindup(); break;
            case SovereignState.ChargeWindup: HandleChargeWindup(); break;
            case SovereignState.Charging:     HandleCharging(); break;
            case SovereignState.Rings:        HandleRings(delta); break;
            case SovereignState.Staggered:    HandleStaggered(); break;
            case SovereignState.Ascending:    HandleAscend(); break;
        }

        EmitBossHealth();
    }

    private bool HasPlayer => _player != null && GodotObject.IsInstanceValid(_player);

    // ══════════════════════════════════════════════
    //  IDLE: stalk the player, then choose an attack
    // ══════════════════════════════════════════════

    private void HandleIdle()
    {
        if (HasPlayer)
        {
            Vector2 toPlayer = _player.GlobalPosition - GlobalPosition;
            float dist = toPlayer.Length();
            // Close in to sweep range, but don't hug the player
            Velocity = dist > 130.0f ? toPlayer.Normalized() * MoveSpeed : Vector2.Zero;
            if (Sprite != null) Sprite.FlipH = toPlayer.X < 0;
        }
        else
        {
            Velocity = Vector2.Zero;
        }

        if (_stateTimer > 0) return;

        float dist2 = HasPlayer ? GlobalPosition.DistanceTo(_player.GlobalPosition) : 999.0f;
        bool close = dist2 < SweepRadius + 40.0f;
        float roll = Rng.Deck.Randf();

        // Close: 45% sweep, 25% charge, 30% rings. Far: 55% charge, 45% rings (a sweep can't reach).
        // Charge and rings never repeat back-to-back, so every fight shows all three attacks.
        SovereignState pick = close
            ? (roll < 0.45f ? SovereignState.SweepWindup : roll < 0.70f ? SovereignState.ChargeWindup : SovereignState.Rings)
            : (roll < 0.55f ? SovereignState.ChargeWindup : SovereignState.Rings);

        if (pick == _lastAttack && pick != SovereignState.SweepWindup)
        {
            pick = close ? SovereignState.SweepWindup
                 : pick == SovereignState.ChargeWindup ? SovereignState.Rings : SovereignState.ChargeWindup;
        }

        switch (pick)
        {
            case SovereignState.SweepWindup:  StartSweep(_phaseTwo ? 2 : 1); break;
            case SovereignState.ChargeWindup: StartChargeWindup(); break;
            default:                          StartRings(); break;
        }
    }

    private void ReturnToIdle(double rest)
    {
        _state = SovereignState.Idle;
        _stateTimer = rest * _cadence * (_phaseTwo ? 0.8 : 1.0);
        if (Sprite != null) Sprite.Rotation = 0.0f;
    }

    // ══════════════════════════════════════════════
    //  BLADE SWEEP (parryable)
    // ══════════════════════════════════════════════

    private void StartSweep(int sweeps)
    {
        LogAttack("sweep");
        _lastAttack = SovereignState.SweepWindup;
        _sweepsLeft = sweeps;
        BeginSweepWindup(_phaseTwo ? 0.62 : 0.75);
    }

    private void BeginSweepWindup(double windup)
    {
        _state = SovereignState.SweepWindup;
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, (float)windup); // wings rise for the sweep
        _stateTimer = windup;
        Velocity = Vector2.Zero;

        _sweepAim = HasPlayer ? (_player.GlobalPosition - GlobalPosition).Angle() : 0.0f;
        _sweepFx = new SovereignSweep
        {
            Name = "SweepFx",
            Radius = SweepRadius,
            HalfAngle = SweepHalfAngle,
            AimAngle = _sweepAim,
            WindupTime = windup
        };
        AddChild(_sweepFx);

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "rotation", Mathf.Cos(_sweepAim) >= 0 ? -0.35f : 0.35f, windup * 0.8);
        }
    }

    private void HandleSweepWindup()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        // Strike!
        _sweepFx?.Strike();
        _sweepFx = null;
        Systems.CameraShaker.Shake(0.30f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Slash, 0.04f, 2.0f);

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "rotation", 0.0f, 0.12);
        }

        if (HasPlayer && _player is Player.PlayerController pc)
        {
            Vector2 toPlayer = pc.GlobalPosition - GlobalPosition;
            float angleDiff = Mathf.Abs(Mathf.AngleDifference(_sweepAim, toPlayer.Angle()));
            if (toPlayer.Length() <= SweepRadius + 12.0f && angleDiff <= SweepHalfAngle)
            {
                pc.TakeDamage(_sweepDamage); // the dash's i-frames still protect
            }
        }

        _sweepsLeft--;
        if (_sweepsLeft > 0)
        {
            BeginSweepWindup(0.5); // quicker follow-up swing in phase 2
            return;
        }

        ReturnToIdle(1.3);
    }

    public override void OnMeleeHit(Vector2 slashDirection)
    {
        if (_state != SovereignState.SweepWindup || IsDead) return;

        // Parry! Cancel the swing and stagger the Sovereign
        _sweepFx?.Cancel();
        _sweepFx = null;
        _sweepsLeft = 0;
        _state = SovereignState.Staggered;
        _stateTimer = ParryStaggerTime;
        Velocity = Vector2.Zero;
        ApplyKnockback(slashDirection, 260.0f);

        Systems.CameraShaker.Shake(0.4f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Parry, 0.0f, 3.0f);
        UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -40), 0.0f,
            new Color(0.45f, 1.0f, 0.95f), true, "PARRIED!");

        if (Sprite != null)
        {
            Sprite.SelfModulate = new Color(0.6f, 0.8f, 1.0f);
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "rotation", 0.5f, 0.15);
            tween.TweenProperty(Sprite, "rotation", -0.2f, 0.4);
        }
    }

    private void HandleStaggered()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        if (Sprite != null) Sprite.SelfModulate = _phaseTwo ? new Color(1.0f, 0.85f, 0.6f) : Colors.White;
        ReturnToIdle(0.6);
    }

    // ══════════════════════════════════════════════
    //  BLADE CHARGE
    // ══════════════════════════════════════════════

    /// <summary>Starts an attack now (debug/test helper): "sweep", "charge" or "rings".</summary>
    public void DebugForceAttack(string id)
    {
        switch (id)
        {
            case "sweep": StartSweep(1); break;
            case "charge": StartChargeWindup(); break;
            case "rings": StartRings(); break;
        }
    }

    private void StartChargeWindup()
    {
        LogAttack("charge");
        _state = SovereignState.ChargeWindup;
        _lastAttack = SovereignState.ChargeWindup;
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Folded, 1.5f); // wings sweep back to charge
        _stateTimer = ChargeWindup;
        Velocity = Vector2.Zero;

        _chargeDir = HasPlayer ? (_player.GlobalPosition - GlobalPosition).Normalized() : Vector2.Right;
        if (_chargeDir == Vector2.Zero) _chargeDir = Vector2.Right;

        // The lane it will charge down: body-wide (it used to be 30 px for a 48 px body) and exactly as
        // long as the charge can travel; it follows the player, then locks before launch
        _chargeLine = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Line, GlobalPosition, (float)ChargeWindup);
        _chargeLine.Width = ChargeLineWidth;
        _chargeLine.Length = ChargeLineLength;
        _chargeLine.Direction = _chargeDir;

        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(0.85f, 1.15f), 0.5);
        }
    }

    private void HandleChargeWindup()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > ChargeAimLock && HasPlayer)
        {
            var aim = _player.GlobalPosition - GlobalPosition;
            if (aim != Vector2.Zero) _chargeDir = aim.Normalized();
            if (_chargeLine != null && GodotObject.IsInstanceValid(_chargeLine)) _chargeLine.Direction = _chargeDir;
        }
        if (_stateTimer > 0) return;

        _chargeLine?.Finish();
        _chargeLine = null;
        _state = SovereignState.Charging;
        _stateTimer = ChargeTime;
        if (Sprite != null) Sprite.Scale = new Vector2(1.2f, 0.85f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Dash, 0.0f, 2.0f);
    }

    private void HandleCharging()
    {
        bool hitWall = false;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            if (GetSlideCollision(i).GetCollider() is StaticBody2D) hitWall = true;
        }

        if (hitWall || _stateTimer <= 0)
        {
            Velocity = Vector2.Zero;
            if (Sprite != null)
            {
                var tween = CreateTween();
                tween.TweenProperty(Sprite, "scale", Vector2.One, 0.2);
            }
            if (hitWall) Systems.CameraShaker.Shake(0.35f);
            // Impact burst after a short crack flash (it used to fire the instant the charge ended),
            // with a 2-tear gap facing the player
            var crack = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, GlobalPosition, (float)ImpactRingDelay, new Color(1.0f, 0.82f, 0.35f));
            crack.Radius = 40f;
            GetTree().CreateTimer(ImpactRingDelay, false, true).Timeout += () =>
            {
                if (!GodotObject.IsInstanceValid(this) || IsDead || !IsInsideTree()) return;
                int n = _phaseTwo ? 10 : 8;
                float toPlayer = HasPlayer ? (_player.GlobalPosition - GlobalPosition).Angle() : 0f;
                SpawnRing(n, 2, Mathf.PosMod(Mathf.RoundToInt(toPlayer / Mathf.Tau * n), n), 170.0f);
            };
            ReturnToIdle(1.2);
            return;
        }

        Velocity = _chargeDir * ChargeSpeed;
    }

    // ══════════════════════════════════════════════
    //  ORBITAL RINGS (each with a shifting safe gap)
    // ══════════════════════════════════════════════

    private void StartRings()
    {
        LogAttack("rings");
        _state = SovereignState.Rings;
        _lastAttack = SovereignState.Rings;
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.4f); // wings beat out the rings
        _ringsLeft = _phaseTwo ? 3 : 2;
        _ringTimer = RingsWindup;
        Velocity = Vector2.Zero;
        var halo = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, GlobalPosition, (float)RingsWindup, new Color(1.0f, 0.82f, 0.35f));
        halo.Radius = 52f;

        // Start the first gap facing the player so it is readable
        int count = RingCount;
        float toPlayer = HasPlayer ? (_player.GlobalPosition - GlobalPosition).Angle() : 0.0f;
        _ringGapIndex = Mathf.PosMod(Mathf.RoundToInt(toPlayer / Mathf.Tau * count), count);
    }

    private int RingCount => _attackTier >= 2 ? 24 : 20;
    /// <summary>Most tears the ring gap may move between consecutive rings.</summary>
    public const int MaxRingGapDrift = 2;

    private void HandleRings(double delta)
    {
        Velocity = Vector2.Zero;
        _ringTimer -= delta;
        if (_ringTimer > 0) return;

        SpawnRing(RingCount, 3, _ringGapIndex, 150.0f);
        // The gap drifts at most 2 tears between rings: at ±4 (72°) a player near the boss would need
        // ~253 px/s to follow it, faster than any hero walks; ±2 needs ~127 px/s
        _ringGapIndex = Mathf.PosMod(_ringGapIndex + (Rng.Params.Randf() < 0.5f ? MaxRingGapDrift : -MaxRingGapDrift), RingCount);
        _ringsLeft--;
        _ringTimer = 0.6;

        if (_ringsLeft <= 0) ReturnToIdle(1.2);
    }

    /// <summary>Fires <paramref name="count"/> tears in a circle, leaving <paramref name="gapSize"/> missing in a row.</summary>
    private void SpawnRing(int count, int gapSize, int gapIndex, float speed)
    {
        float offset = Rng.Range(0f, Mathf.Tau / count) * (gapSize == 0 ? 1 : 0);
        for (int i = 0; i < count; i++)
        {
            int fromGap = Mathf.PosMod(i - gapIndex + gapSize / 2, count);
            if (gapSize > 0 && fromGap < gapSize) continue;

            float a = offset + i * Mathf.Tau / count;
            SpawnTear(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed);
        }
    }

    // ══════════════════════════════════════════════
    //  PHASE 2: ASCEND (50% HP)
    // ══════════════════════════════════════════════

    private void StartAscend()
    {
        _phaseTwo = true;
        _state = SovereignState.Ascending;
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.2f); // wings spread to ascend
        _stateTimer = 0.9;
        Velocity = Vector2.Zero;

        Systems.CameraShaker.Shake(0.4f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossIntro, 0.0f, -3.0f);
        UI.HUD.Instance?.ShowEscalationBanner("THE SOVEREIGN ASCENDS", "Twin blades unbound · Read the gaps", new Color(1.0f, 0.82f, 0.30f));

        if (Sprite != null)
        {
            Sprite.SelfModulate = new Color(1.0f, 0.85f, 0.6f);
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(1.3f, 1.3f), 0.3);
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.4);
        }
    }

    private void HandleAscend()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer <= 0)
        {
            SpawnRing(RingCount, 4, Mathf.RoundToInt(Rng.Params.Randf() * RingCount), 140.0f);
            ReturnToIdle(0.7);
        }
    }

    // ══════════════════════════════════════════════
    //  PROJECTILES & CLEANUP
    // ══════════════════════════════════════════════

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

    protected override void Die()
    {
        _sweepFx?.Cancel();
        _sweepFx = null;
        _chargeLine?.QueueFree();
        _chargeLine = null;
        base.Die();
    }
}
