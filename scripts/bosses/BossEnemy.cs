using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// First major boss: Veil Goliath.
/// Inspired by Monstro from The Binding of Isaac.
/// Features high HP, leap-slam attacks with projectile bursts, and aimed spit attacks.
/// </summary>
public partial class BossEnemy : BossBase
{
    public const string BossName = "VEIL GOLIATH";

    public override string DisplayName => BossName;

    protected override Color AuraColor => new(1.0f, 0.38f, 0.22f);

    /// <summary>Embers rising off the Goliath.</summary>
    protected override CpuParticles2D CreateAmbientFx() =>
        MakeMotes(new Color(1.0f, 0.55f, 0.2f), new Vector2(0, -28), 30f, 20);

    public override string GetIntroSubtitle(int attackTier) => attackTier >= 2
        ? "Awakened Titan · The Veil Consumes"
        : attackTier == 1
            ? "Frenzied Titan of the Shattered Core"
            : "Ancient Titan of the Shattered Core";

    private enum BossState { Idle, PreparingLeap, InAir, Landing, SpewingTears }

    private BossState _state = BossState.Idle;
    private double _stateTimer = 1.5;
    private Node2D _player;
    private Vector2 _leapTarget;
    private Vector2 _leapStart;
    private float _leapProgress = 0.0f;
    private float _leapArcSpeed = 1.0f;
    private float _restMultiplier = 1.0f;
    private float _projectileSpeedMult = 1.0f;
    private int _projectileDamage = 1;
    private int _attackTier = 0;
    private PackedScene _projectileScene;

    // Spit telegraph: the throat glows and an aim cone follows the player, then locks before release
    public const float SpitWindup = 0.55f;
    public const float SpitAimLock = 0.3f;
    public const float LandingDecalRadius = 56f;
    private Vector2 _spitDir = Vector2.Right;
    private TelegraphDecal _spitCone;
    private TelegraphDecal _landingDecal;

    protected override void EnemyReady()
    {
        MaxHealth = 80.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 40.0f;
        ContactDamage = 2.0f;

        _projectileScene = GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _attackTier = Systems.DifficultyScaler.GetBossAttackTier(floor, mode);
        _projectileSpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        _projectileDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode);
        _leapArcSpeed = _attackTier >= 2 ? 1.25f : (_attackTier == 1 ? 1.12f : 1.0f);
        _restMultiplier = _attackTier >= 2 ? 0.78f : (_attackTier == 1 ? 0.88f : 1.0f);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
        _stateTimer -= delta;

        switch (_state)
        {
            case BossState.Idle:
                HandleIdleState();
                break;

            case BossState.PreparingLeap:
                HandlePreparingLeap();
                break;

            case BossState.InAir:
                HandleInAir((float)delta);
                break;

            case BossState.Landing:
                HandleLanding();
                break;

            case BossState.SpewingTears:
                HandleSpewing();
                break;
        }

        // Emit current health for HUD
        EmitBossHealth();
    }

    private void HandleIdleState()
    {
        if (_player != null)
        {
            // Slowly creep towards player
            var dir = (_player.GlobalPosition - GlobalPosition).Normalized();
            Velocity = dir * MoveSpeed;

            if (Sprite != null)
            {
                Sprite.FlipH = dir.X < 0;
            }
        }

        if (_stateTimer <= 0)
        {
            // Choose next attack: 60% chance leap, 40% chance spit
            if (Rng.Deck.Randf() < 0.6f)
            {
                StartLeapPreparation();
            }
            else
            {
                StartSpewAttack();
            }
        }
    }

    private void StartLeapPreparation()
    {
        LogAttack("leap");
        _state = BossState.PreparingLeap;
        _stateTimer = 0.7 * _restMultiplier; // Windup duration
        Velocity = Vector2.Zero;

        // Visual squash anticipation
        if (Sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", new Vector2(1.3f, 0.7f), 0.6 * _restMultiplier);
        }
    }

    private void HandlePreparingLeap()
    {
        if (_stateTimer <= 0)
        {
            _state = BossState.InAir;
            _leapStart = GlobalPosition;
            _leapTarget = _player != null ? _player.GlobalPosition : GlobalPosition;
            _leapProgress = 0.0f;
            _stateTimer = 1.0 / _leapArcSpeed; // Air time

            // The landing spot is marked for the whole flight, filling up as the Goliath comes down
            _landingDecal = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Circle, _leapTarget, (float)_stateTimer);
            _landingDecal.Radius = LandingDecalRadius;

            if (Sprite != null)
            {
                Sprite.Scale = new Vector2(1.2f, 1.2f);
            }
        }
    }

    private void HandleInAir(float delta)
    {
        _leapProgress += delta * _leapArcSpeed;
        float t = Mathf.Clamp(_leapProgress, 0.0f, 1.0f);

        // Move towards target in X/Y plane
        GlobalPosition = _leapStart.Lerp(_leapTarget, t);

        // Simulate height using sprite offset
        float height = Mathf.Sin(t * Mathf.Pi) * 80.0f;
        if (Sprite != null)
        {
            Sprite.Position = new Vector2(0, -height);
        }

        if (t >= 1.0f)
        {
            _state = BossState.Landing;
            _stateTimer = 0.4 * _restMultiplier;
        }
    }

    private void HandleLanding()
    {
        _landingDecal?.Finish();
        _landingDecal = null;
        if (Sprite != null)
        {
            Sprite.Position = Vector2.Zero;
            Sprite.Scale = new Vector2(1.4f, 0.6f);
            var tween = CreateTween();
            tween.TweenProperty(Sprite, "scale", Vector2.One, 0.3);
        }

        // Radial burst scales with floor & difficulty tier (8 -> 10 -> 12)
        int primaryCount = 8 + _attackTier * 2;
        SpawnRadialBurst(primaryCount, 0.0f, 180.0f);

        // Milestone / Nightmare Tier 2 unlocks a delayed staggered aftershock ring
        if (_attackTier >= 2)
        {
            GetTree().CreateTimer(0.22).Timeout += () =>
            {
                if (!GodotObject.IsInstanceValid(this) || IsDead || !IsInsideTree()) return;
                SpawnRadialBurst(8, Mathf.Tau / 16.0f, 165.0f);
            };
        }

        _state = BossState.Idle;
        _stateTimer = 1.5 * _restMultiplier;
    }

    /// <summary>Starts an attack now (debug/test helper): "leap" or "spit".</summary>
    public void DebugForceAttack(string id)
    {
        if (id == "leap") StartLeapPreparation();
        else if (id == "spit") StartSpewAttack();
    }

    private int SpitHalfFan => _attackTier >= 1 ? 3 : 2; // 5-tear fan -> 7-tear fan at Tier 1+

    private void StartSpewAttack()
    {
        LogAttack("spit");
        _state = BossState.SpewingTears;
        _stateTimer = SpitWindup;
        Velocity = Vector2.Zero;
        _spitDir = AimAtPlayer();

        // Telegraph: faint aim cone as wide as the fan, and the Goliath's body glows ember-orange
        _spitCone = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Cone, GlobalPosition, SpitWindup, TelegraphDecal.Aim);
        _spitCone.Length = 220f;
        _spitCone.ConeHalfAngleDeg = SpitHalfFan * 16f + 6f;
        _spitCone.Direction = _spitDir;
        if (Sprite != null)
        {
            var glow = CreateTween();
            glow.TweenProperty(Sprite, "modulate", new Color(1.7f, 0.95f, 0.6f), SpitWindup);
        }
    }

    private Vector2 AimAtPlayer() =>
        _player != null && GodotObject.IsInstanceValid(_player) && _player.GlobalPosition != GlobalPosition
            ? (_player.GlobalPosition - GlobalPosition).Normalized()
            : _spitDir;

    private void FireAimedFan(Vector2 baseDir, int halfCount, float stepDegrees)
    {
        float baseAngle = baseDir.Angle();

        for (int i = -halfCount; i <= halfCount; i++)
        {
            float angle = baseAngle + Mathf.DegToRad(i * stepDegrees);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            SpawnBossTear(dir, 200.0f + Rng.Range(-20f, 20f));
        }
    }

    private void HandleSpewing()
    {
        // The cone follows the player until the aim locks, then holds still until release
        if (_stateTimer > SpitAimLock)
        {
            _spitDir = AimAtPlayer();
            if (_spitCone != null && GodotObject.IsInstanceValid(_spitCone)) _spitCone.Direction = _spitDir;
        }
        if (_stateTimer > 0) return;

        _spitCone?.Finish();
        _spitCone = null;
        if (Sprite != null)
        {
            var back = CreateTween();
            back.TweenProperty(Sprite, "modulate", BaseSpriteTint, 0.15);
        }
        FireAimedFan(_spitDir, SpitHalfFan, 16.0f);

        // Milestone / Nightmare Tier 2 follows with a second wave along the same (locked) aim
        if (_attackTier >= 2)
        {
            var dir = _spitDir;
            GetTree().CreateTimer(0.32, false, true).Timeout += () =>
            {
                if (!GodotObject.IsInstanceValid(this) || IsDead || !IsInsideTree()) return;
                FireAimedFan(dir, 2, 13.0f);
            };
        }

        _state = BossState.Idle;
        _stateTimer = 2.0 * _restMultiplier; // Cooldown after the fan
    }

    protected override void Die()
    {
        _spitCone?.Finish();
        _landingDecal?.Finish();
        base.Die();
    }

    private void SpawnRadialBurst(int count, float angleOffset, float baseSpeed)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = angleOffset + (Mathf.Tau / count) * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            SpawnBossTear(dir, baseSpeed);
        }
    }

    private void SpawnBossTear(Vector2 direction, float speed)
    {
        if (_projectileScene == null) return;

        var proj = _projectileScene.Instantiate<Enemies.EnemyProjectile>();
        proj.Direction = direction;
        proj.Speed = speed * _projectileSpeedMult;
        proj.Damage = _projectileDamage;
        proj.GlobalPosition = GlobalPosition;

        GetTree().CurrentScene?.AddChild(proj);
    }
}
