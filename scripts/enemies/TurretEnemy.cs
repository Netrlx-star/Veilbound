using Godot;

namespace Veilbound.Enemies;

/// <summary>
/// Stone Eye Turret: an immovable obsidian totem. Its eye glows as a warning, then it fires a
/// 4-way cross of orbs that turns on with each volley and never repeats, so players use rocks as cover
/// and step between the arms.
/// </summary>
public partial class TurretEnemy : BaseEnemy
{
    protected override Player.HurtCause TouchCause => Player.HurtCause.Turret;
    public override Systems.HitMaterial Material => Systems.HitMaterial.Stone;

    private const double GlowTime = 0.35;
    /// <summary>The golden section of 90 degrees: every volley falls into the widest gap left by the ones before it. With 22.5 the same 16 lines
    /// came again and again, and a hero between two of them was never hit.</summary>
    private static readonly float Turn = Mathf.DegToRad(34.4f);

    private double _fireInterval = 1.7;
    private double _fireTimer;
    private bool _glowing = false;
    private float _volleyAngle = 0.0f;
    private float _projectileSpeedMult = 1.0f;
    private int _projectileDamage = 1;
    private PackedScene _projectileScene;
    private static Texture2D _orbTexture;

    public override int ShotDamage => _projectileDamage;
    protected override string ArtActorId => "enemy_turret";

    protected override bool WindingUp => _glowing;

    protected override void EnemyReady()
    {
        MaxHealth = 22.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 0.0f;
        ContactDamage = 1.0f;

        _projectileScene = GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
        _orbTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(6, new Color(1.0f, 0.45f, 0.25f));
        _fireTimer = SpawnRng.RandfRange(0.8f, 1.6f); // desync turrets in the same room
        _volleyAngle = SpawnRng.Randf() < 0.5f ? 0.0f : Mathf.Pi / 4.0f;
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _fireInterval = Mathf.Max(1.0, _fireInterval / Systems.DifficultyScaler.GetAttackCadenceMultiplier(floor, mode));
        _projectileSpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        _projectileDamage = Systems.DifficultyScaler.AnnouncedDamage(Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode), mode);
    }

    protected override float KnockbackResist => 1f;

    protected override void OnFrozen()
    {
        if (!_glowing) return;
        _glowing = false;
        _fireTimer = GlowTime;
        Glow(Colors.White, 0.1);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        // Rooted in place
        Velocity = Vector2.Zero;

        _fireTimer -= delta;

        if (!_glowing && _fireTimer <= GlowTime)
        {
            _glowing = true;
            SquashTo(0.94f, (float)GlowTime);
            Glow(new Color(1.8f, 0.9f, 0.6f), GlowTime);
        }

        if (_fireTimer <= 0)
        {
            FireCross();
            _fireTimer = _fireInterval;
            _glowing = false;
            Spring(1.08f, 0.2f);
            Glow(Colors.White, 0.2);
        }
    }

    private void FireCross()
    {
        if (_projectileScene == null) return;

        for (int i = 0; i < 4; i++)
        {
            float a = _volleyAngle + i * Mathf.Pi / 2.0f;
            var proj = _projectileScene.Instantiate<EnemyProjectile>();
            proj.Direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            proj.Speed = 190.0f * _projectileSpeedMult;
            proj.Damage = _projectileDamage;
            proj.Cause = Player.HurtCause.TurretShot;
            proj.GlobalPosition = GlobalPosition;

            var sprite = proj.GetNodeOrNull<Sprite2D>("Sprite2D");
            if (sprite != null) sprite.Texture = _orbTexture;

            GetTree().CurrentScene?.AddChild(proj);
        }

        _volleyAngle += Turn;
        PlayArtAttack(Vector2.Down);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Shoot, 0.05f, -4.0f);
    }
}
