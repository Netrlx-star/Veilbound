using Godot;

namespace Veilbound.Enemies;

/// <summary>
/// Ranged shooter enemy. Maintains distance from the player and fires
/// blood tears periodically.
/// Inspired by Isaac's Clotties / Shooters.
/// </summary>
public partial class ShooterEnemy : BaseEnemy
{
    protected override Player.HurtCause TouchCause => Player.HurtCause.Shooter;
    [Export] public float PreferredDistance { get; set; } = 280.0f;
    [Export] public float FireInterval { get; set; } = 2.1f;

    /// <summary>It raises its arm this long before each shot.</summary>
    public const double WarnTime = 0.3;

    private double _fireTimer = 0.0;
    private bool _warning;
    private PackedScene _projectileScene;
    private Node2D _player;

    private float _projectileSpeedMult = 1.0f;
    private int _projectileDamage = 1;

    public override int ShotDamage => _projectileDamage;
    protected override string ArtActorId => "enemy_shooter";
    protected override float Lean => 3f;
    protected override bool WindingUp => _warning;

    protected override void EnemyReady()
    {
        MaxHealth = 12.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 50.0f;
        ContactDamage = 1.0f;

        _fireTimer = FireInterval * 0.7f; // slight offset before first shot
        _projectileScene = GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        FireInterval = Mathf.Max(0.95f, FireInterval / Systems.DifficultyScaler.GetAttackCadenceMultiplier(floor, mode));
        _fireTimer = Mathf.Min(_fireTimer, FireInterval * 0.7f);
        _projectileSpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        _projectileDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode);
    }

    protected override void OnFrozen()
    {
        if (!_warning) return;
        _warning = false;
        _fireTimer = WarnTime;
        Glow(Colors.White, 0.1);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;

        if (_player == null)
        {
            Velocity = Vector2.Zero;
            return;
        }

        Vector2 toPlayer = _player.GlobalPosition - GlobalPosition;
        float distance = toPlayer.Length();
        Vector2 dirToPlayer = toPlayer.Normalized();

        // Spacing AI: Back up if too close, advance if too far, strafe if in ideal zone
        if (distance < PreferredDistance - 40.0f)
        {
            // Back away from player
            Velocity = -dirToPlayer * MoveSpeed;
        }
        else if (distance > PreferredDistance + 60.0f)
        {
            // Move closer
            Velocity = dirToPlayer * MoveSpeed;
        }
        else
        {
            // Strafe perpendicular to player
            Vector2 perpendicular = new Vector2(-dirToPlayer.Y, dirToPlayer.X);
            Velocity = perpendicular * (MoveSpeed * 0.6f);
        }

        // Shooting logic
        _fireTimer -= delta;
        if (!_warning && _fireTimer <= WarnTime)
        {
            _warning = true;
            PlayArtAttack(dirToPlayer, "windup");
            if (!HasAnimatedArt) Glow(new Color(1.7f, 1.2f, 1.2f), WarnTime);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ShooterWarn);
        }
        if (_fireTimer <= 0.0)
        {
            _warning = false;
            if (!HasAnimatedArt) Glow(Colors.White, 0.1);
            ShootAtPlayer(dirToPlayer);
            _fireTimer = FireInterval + (float)GD.RandRange(-0.3, 0.3);
        }

        // Flip sprite
        if (Sprite != null && dirToPlayer.X != 0)
        {
            Sprite.FlipH = dirToPlayer.X < 0;
        }
    }

    private void ShootAtPlayer(Vector2 direction)
    {
        if (_projectileScene == null) return;

        var proj = _projectileScene.Instantiate<EnemyProjectile>();
        proj.Direction = direction;
        proj.Speed *= _projectileSpeedMult;
        proj.Damage = _projectileDamage;
        proj.Cause = Player.HurtCause.ShooterShot;
        proj.GlobalPosition = GlobalPosition;

        GetTree().CurrentScene.AddChild(proj);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Shoot, 0.05f, -4.0f);   // like the Turret's: "a bullet is coming"
        PlayArtAttack(direction);
        Recoil(direction * -4f);
    }
}
