using Godot;
using System.Collections.Generic;

namespace Veilbound.Player;

/// <summary>
/// Player projectile: a tear, a split shard, or the Blade Echo crescent. Travels until it runs out
/// of range or a hit ends it. What happens on hits and walls comes from its behaviour list
/// (<see cref="IProjectileBehaviour"/>); damage and statuses go through <see cref="CombatPipeline"/>.
/// </summary>
public partial class Projectile : Area2D
{
    // ── Set by the spawner ──
    public Vector2 Direction { get; set; } = Vector2.Right;
    public float Speed { get; set; } = 350.0f;
    public float Damage { get; set; } = 3.5f;
    public float MaxRange { get; set; } = 300.0f;
    public float Knockback { get; set; } = 200.0f;
    public HitSource Source { get; set; } = HitSource.Tear;
    public List<Enemies.StatusEffectType> Statuses { get; set; } = new();
    public List<IProjectileBehaviour> Behaviours { get; set; } = new();
    /// <summary>True for the shards a split creates (they never split again).</summary>
    public bool IsSplitShard { get; set; }

    /// <summary>The first status, for the tear colour.</summary>
    public Enemies.StatusEffectType InflictedStatus => Statuses.Count > 0 ? Statuses[0] : Enemies.StatusEffectType.None;

    // ── Internal ──
    private float _distanceTraveled = 0.0f;
    private readonly HashSet<Node2D> _hitEnemies = new();
    private bool _dead;

    private static readonly Color EchoColor = new(0.55f, 0.92f, 1.0f, 0.95f);

    public override void _Ready()
    {
        Modulate = Systems.RoomLighting.EmissiveBoost(); // tears glow: unaffected by the room's darkness
        AddToGroup("player_projectiles");
        if (Source == HitSource.BladeEcho) AddToGroup("blade_echo");
        if (IsSplitShard) AddToGroup("split_shards");

        var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (Source == HitSource.BladeEcho)
        {
            // The echo is drawn as a crescent (see _Draw) and hits a little wider
            if (sprite != null) sprite.Visible = false;
            Scale = new Vector2(1.6f, 1.6f);
            Rotation = Direction.Angle();
        }
        else if (sprite != null && sprite.Texture == null)
        {
            Color tearColor = InflictedStatus switch
            {
                Enemies.StatusEffectType.Poison => new Color(0.35f, 0.95f, 0.35f),
                Enemies.StatusEffectType.Burn => new Color(1.0f, 0.55f, 0.15f),
                Enemies.StatusEffectType.Slow => new Color(0.40f, 0.85f, 1.0f),
                Enemies.StatusEffectType.Bleed => new Color(0.95f, 0.25f, 0.30f),
                _ => new Color(0.35f, 0.75f, 1.0f)
            };
            sprite.Texture = Systems.PlaceholderSprite.CreateCircleTexture(IsSplitShard ? 4 : 6, tearColor);
        }

        BodyEntered += OnBodyEntered;
        AreaEntered += OnAreaEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_dead) return;
        float dt = (float)delta;
        foreach (var b in Behaviours) b.OnTick(this, dt);
        if (Source == HitSource.BladeEcho) Rotation = Direction.Angle();

        var movement = Direction * Speed * dt;
        GlobalPosition += movement;
        _distanceTraveled += movement.Length();
        if (_distanceTraveled >= MaxRange) DestroyProjectile();
    }

    public override void _Draw()
    {
        if (Source != HitSource.BladeEcho) return;
        // Crescent facing the travel direction (local +X), fading at the tips
        DrawArc(Vector2.Zero, 9f, -1.25f, 1.25f, 14, EchoColor, 2.5f);
        DrawArc(new Vector2(-2f, 0), 9f, -0.9f, 0.9f, 10, new Color(1, 1, 1, 0.8f), 1.2f);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_dead) return;

        // Walls: a behaviour may bounce it; otherwise it breaks
        if (body is StaticBody2D)
        {
            foreach (var b in Behaviours)
                if (b.OnHitWall(this)) return;
            DestroyProjectile();
            return;
        }

        if (!body.IsInGroup("enemies") || _hitEnemies.Contains(body)) return;
        _hitEnemies.Add(body);

        if (body is Enemies.BaseEnemy enemy)
        {
            CombatPipeline.HitEnemy(enemy, new HitContext
            {
                Damage = Damage,
                Source = Source,
                Direction = Direction,
                Knockback = Knockback,
                Statuses = new List<Enemies.StatusEffectType>(Statuses)
            });

            bool survive = false;
            foreach (var b in Behaviours)
                survive |= b.OnHitEnemy(this, enemy); // every behaviour reacts (a split also fires on a piercing tear)
            if (!survive) DestroyProjectile();
        }
        else if (body.HasMethod("TakeDamage"))
        {
            body.Call("TakeDamage", Damage);
            DestroyProjectile();
        }
    }

    private void OnAreaEntered(Area2D area)
    {
        if (_dead || !area.IsInGroup("enemy_hurtbox")) return;
        var enemy = area.GetParent();
        if (enemy != null && enemy.HasMethod("TakeDamage")) enemy.Call("TakeDamage", Damage);
        DestroyProjectile();
    }

    /// <summary>Spawns a split shard flying in a new direction (used by SplitBehaviour).</summary>
    public void SpawnShard(Vector2 direction, Node2D ignore)
    {
        if (string.IsNullOrEmpty(SceneFilePath)) return;
        var shard = GD.Load<PackedScene>(SceneFilePath).Instantiate<Projectile>();
        shard.Direction = direction.Normalized();
        shard.Speed = Speed;
        shard.Damage = Damage * SplitBehaviour.ShardDamage;
        shard.MaxRange = Mathf.Max(80f, (MaxRange - _distanceTraveled) * 0.7f);
        shard.Knockback = Knockback * 0.5f;
        shard.Source = Source == HitSource.BladeEcho ? HitSource.Tear : Source;
        shard.Statuses = new List<Enemies.StatusEffectType>(Statuses);
        shard.IsSplitShard = true;
        shard.Behaviours = ProjectileBehaviours.Create(PlayerController.Instance?.Stats, isShard: true);
        if (ignore != null) shard._hitEnemies.Add(ignore);
        shard.GlobalPosition = GlobalPosition;
        GetTree().CurrentScene?.CallDeferred(Node.MethodName.AddChild, shard);
    }

    private void DestroyProjectile()
    {
        if (_dead) return;
        _dead = true;
        QueueFree();
    }
}
