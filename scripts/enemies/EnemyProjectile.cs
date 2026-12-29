using Godot;
using Veilbound.Bosses.Spine;

namespace Veilbound.Enemies;

/// <summary>
/// Projectile fired by enemies towards the player.
/// Deals damage to the player and gets destroyed upon colliding with walls or the player.
/// Boss bullets come from a <see cref="BossBulletPool"/> and go back to it instead of being freed.
/// Kinds: <b>Fragile</b> orbs (violet, cracked rim) pop when a player tear or blade touches them,
/// feeding the boss's Break meter; <b>Parryable</b> needles (gold rim) can be deflected by a blade
/// for a big Break gain.
/// </summary>
public partial class EnemyProjectile : Area2D
{
    [Export] public float Speed { get; set; } = 220.0f;
    [Export] public int Damage { get; set; } = 1;
    [Export] public float MaxLifetime { get; set; } = 4.0f;
    public bool IsDeflected { get; set; } = false;

    public Vector2 Direction { get; set; } = Vector2.Zero;

    /// <summary>The pool this bullet returns to (null for ordinary enemy bullets).</summary>
    public BossBulletPool Pool { get; set; }
    /// <summary>Spawned parked (hidden, inactive) until launched (pooled bullets).</summary>
    public bool StartParked { get; set; }
    public bool IsParked { get; private set; }
    public BulletKind Kind { get; private set; } = BulletKind.Normal;
    /// <summary>The boss that fired it (Break meter gains from popping or parrying it).</summary>
    public Node2D Shooter { get; private set; }
    /// <summary>What the end screen says when it kills the hero. Kept here because the shooter may be dead by then.</summary>
    public Player.HurtCause Cause { get; set; } = Player.HurtCause.Unknown;

    private float _lifetime = 0.0f;
    private Sprite2D _sprite;
    private Texture2D _defaultTexture;
    private uint _baseMask;
    private float _baseLifetime;

    private static Texture2D _fragileTexture, _parryableTexture;

    public override void _Ready()
    {
        ZIndex = 10;   // above every hero effect (at most 9), below the floor warnings (14 and up)
        _baseMask = CollisionMask;
        _baseLifetime = MaxLifetime;

        _sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (_sprite != null) _sprite.Material = Systems.RoomLighting.Unlit;   // the same colour in the dark and next to a light
        if (_sprite != null && _sprite.Texture == null)
        {
            // Enemy tears are crimson/blood red
            _sprite.Texture = Systems.PlaceholderSprite.CreateCircleTexture(7, new Color(0.9f, 0.2f, 0.2f));
        }
        _defaultTexture = _sprite?.Texture;

        BodyEntered += OnBodyEntered;
        AreaEntered += OnAreaEntered;

        if (StartParked) Park();
        else AddToGroup("enemy_projectiles");
    }

    /// <summary>Fires a (pooled) bullet.</summary>
    public void Launch(Vector2 globalPos, Vector2 direction, float speed, int damage, BulletKind kind,
                       Texture2D texture = null, Node2D shooter = null)
    {
        IsParked = false;
        GlobalPosition = globalPos;
        Direction = direction;
        Speed = speed;
        Damage = damage;
        Kind = kind;
        Shooter = shooter;
        Cause = (shooter as Bosses.SpineBoss)?.AttackCause ?? Player.HurtCause.Unknown;
        IsDeflected = false;
        _lifetime = 0f;
        MaxLifetime = _baseLifetime;   // a boss may have let its last flight run longer
        Modulate = Colors.White;   // a pooled bullet may have been deflected (tinted) before
        if (_sprite != null)
            _sprite.Texture = kind switch
            {
                BulletKind.Fragile => _fragileTexture ??= MakeFragileTexture(),
                BulletKind.Parryable => _parryableTexture ??= MakeParryableTexture(),
                _ => texture ?? _defaultTexture
            };
        // Fragile orbs also notice player tears (layer 8)
        CollisionMask = kind == BulletKind.Fragile ? _baseMask | 8u : _baseMask;
        Visible = true;
        SetDeferred(Area2D.PropertyName.Monitoring, true);
        SetDeferred(Area2D.PropertyName.Monitorable, true);
        if (!IsInGroup("enemy_projectiles")) AddToGroup("enemy_projectiles");
    }

    /// <summary>
    /// Hides and stops the bullet (pooled bullets wait here between uses). Its process mode is left
    /// alone: changing it disables the collision object, which Godot forbids inside the physics
    /// callbacks that despawn bullets. Monitoring goes off deferred; the update skips parked bullets.
    /// </summary>
    public void Park()
    {
        IsParked = true;
        Visible = false;
        SetDeferred(Area2D.PropertyName.Monitoring, false);
        SetDeferred(Area2D.PropertyName.Monitorable, false);
        if (IsInGroup("enemy_projectiles")) RemoveFromGroup("enemy_projectiles");
    }

    /// <summary>Removes the bullet: back to its pool, or freed.</summary>
    public void Despawn()
    {
        if (IsParked) return;
        if (Pool != null && IsInstanceValid(Pool)) Pool.Return(this);
        else QueueFree();
    }

    /// <summary>Despawns every enemy bullet in the scene (pooled ones go back to their pools).</summary>
    public static void ClearAll(SceneTree tree)
    {
        if (tree == null) return;
        foreach (Node n in tree.GetNodesInGroup("enemy_projectiles"))
        {
            if (n is EnemyProjectile p) p.Despawn();
            else n.QueueFree();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsParked) return;
        GlobalPosition += Direction * Speed * (float)delta;
        _lifetime += (float)delta;

        if (_lifetime >= MaxLifetime)
        {
            Despawn();
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (IsParked) return;
        // Hit wall
        if (body is StaticBody2D)
        {
            Despawn();
            return;
        }

        // If deflected, damages enemies instead of player
        if (IsDeflected)
        {
            if (body is BaseEnemy enemy)
            {
                enemy.TakeHit(Damage * 4.0f, new(Systems.HitWeight.Heavy, Systems.DamageSource.Bombs, Direction)); // Heavy reflected damage
                enemy.ApplyKnockback(Direction, 250.0f);
                Despawn();
            }
            return;
        }

        // Hit player
        if (body is Player.PlayerController player)
        {
            player.HurtBy(Damage, Cause);
            Despawn();
        }
    }

    private void OnAreaEntered(Area2D area)
    {
        // A player tear pops a fragile orb
        if (!IsParked && Kind == BulletKind.Fragile && !IsDeflected && area is Player.Projectile { Hangs: false })
            Pop();
    }

    /// <summary>A fragile orb bursts (tear or blade): a puff of sparks and Break for its boss.</summary>
    public void Pop()
    {
        if (IsParked || Kind != BulletKind.Fragile) return;
        if (Shooter is Bosses.SpineBoss boss && IsInstanceValid(boss)) boss.OnFragilePopped(this);
        var puff = new CpuParticles2D
        {
            GlobalPosition = GlobalPosition,
            OneShot = true,
            Explosiveness = 1f,
            Amount = 8,
            Lifetime = 0.3,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 40f,
            InitialVelocityMax = 90f,
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 2.5f,
            Color = new Color(0.78f, 0.55f, 1.0f),
            ZIndex = 6
        };
        GetTree().CurrentScene?.AddChild(puff);
        puff.Emitting = true;
        GetTree().CreateTimer(0.5).Timeout += () => { if (IsInstanceValid(puff)) puff.QueueFree(); };
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.OrbPop);
        Despawn();
    }

    /// <summary>
    /// Turns the bullet against enemies (blade, Mirror of Rebuke): new direction and speed, a cyan glow,
    /// and enemies added to its collision mask (layer 4). Without that it could never touch an enemy,
    /// so reflected shots used to fly harmlessly through them.
    /// </summary>
    public void Deflect(Vector2 direction, float speedMult, Color glow)
    {
        IsDeflected = true;
        Direction = direction.Normalized();
        Speed *= speedMult;
        Modulate = glow;
        CollisionMask |= 4u;
    }

    /// <summary>Called by the blade when it deflects this bullet.</summary>
    public void OnDeflectedByBlade()
    {
        if (Kind == BulletKind.Parryable && Shooter is Bosses.SpineBoss boss && IsInstanceValid(boss))
            boss.OnParryableDeflected(this);
    }

    // Violet orb with a dark cracked rim: "shoot me" (fragile)
    private static Texture2D MakeFragileTexture()
    {
        const int r = 8, size = r * 2 + 1;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var fill = new Color(0.74f, 0.50f, 1.0f);
        var rim = new Color(0.25f, 0.10f, 0.40f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x - r, y - r).Length();
                if (d > r) continue;
                bool crack = d > r - 2.2f || (x == r && y < r - 2) || (y == r + 1 && x > r + 1 && x < r + 5);
                img.SetPixel(x, y, crack ? rim : fill);
            }
        return ImageTexture.CreateFromImage(img);
    }

    // Pale needle-orb with a gold rim: "parry me" (blade)
    private static Texture2D MakeParryableTexture()
    {
        const int r = 7, size = r * 2 + 1;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var gold = new Color(1.0f, 0.84f, 0.30f);
        var core = new Color(1.0f, 0.97f, 0.85f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x - r, y - r).Length();
                if (d > r) continue;
                img.SetPixel(x, y, d > r - 2.2f ? gold : core);
            }
        return ImageTexture.CreateFromImage(img);
    }
}
