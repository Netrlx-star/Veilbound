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
    /// <summary>How it looks (and, for Fireball, how big it is).</summary>
    public ProjectileLook Look { get; set; } = ProjectileLook.Tear;
    /// <summary>The hero attack it belongs to; null for echoes, shards, bell shots and familiars.</summary>
    public HeroAttack Attack { get; set; }
    /// <summary>What it looks like; the hero's current element unless the spawner knows better.</summary>
    public Systems.HeroElement Element { get; set; }
    /// <summary>Proc guard values handed to every hit (see HitContext).</summary>
    public float ProcCoefficient { get; set; } = 1f;
    public int ProcDepth { get; set; }
    /// <summary>Damage when fired (growth effects scale from it).</summary>
    public float BaseDamage { get; private set; }
    /// <summary>True when the projectile ended by hitting a wall or obstacle.</summary>
    public bool EndedOnWall { get; private set; }

    /// <summary>0 at launch → 1 at full range.</summary>
    public float RangeProgress => MaxRange > 0 ? Mathf.Clamp(_distanceTraveled / MaxRange, 0f, 1f) : 1f;

    /// <summary>The first status, for the tear colour.</summary>
    public Enemies.StatusEffectType InflictedStatus => Statuses.Count > 0 ? Statuses[0] : Enemies.StatusEffectType.None;

    // ── Internal ──
    private float _distanceTraveled = 0.0f;
    private readonly HashSet<Node2D> _hitEnemies = new();
    private bool _dead;

    private float _age;
    private bool _drawFireball;   // no art pack: the flame is drawn
    /// <summary>The trail's colour: a relic's status, or the element.</summary>
    public Color Trail { get; private set; }

    /// <summary>The colour of a status a relic adds, or null.</summary>
    public static Color? StatusColor(Enemies.StatusEffectType status) => status switch
    {
        Enemies.StatusEffectType.Poison => new Color(0.35f, 0.95f, 0.35f),
        Enemies.StatusEffectType.Burn => new Color(1.0f, 0.55f, 0.15f),
        Enemies.StatusEffectType.Slow => new Color(0.40f, 0.85f, 1.0f),
        Enemies.StatusEffectType.Bleed => new Color(0.95f, 0.25f, 0.30f),
        _ => null
    };

    public override void _Ready()
    {
        BaseDamage = Damage;
        AddToGroup("player_projectiles");
        if (Source == HitSource.BladeEcho) AddToGroup("blade_echo");
        if (IsSplitShard) AddToGroup("split_shards");

        var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (Source == HitSource.BladeEcho) Look = ProjectileLook.Echo;
        Element ??= Attack?.Element ?? PlayerController.Instance?.Hero?.Element ?? Systems.ElementCatalog.All[0];
        // A status relic colours the trail; the shape stays the hero's (whose own Burn is no relic)
        var innate = PlayerController.Instance?.Hero?.InnateStatuses;
        Trail = StatusColor(Statuses.Find(s => innate == null || System.Array.IndexOf(innate, s) < 0)) ?? Element.Color;
        // Everything is drawn in _Draw, or animated (fireball), in its own colours whatever the light
        if (sprite != null) sprite.Visible = false;
        Rotation = Direction.Angle();
        if (Look is ProjectileLook.Moth or ProjectileLook.Mote or ProjectileLook.Fireball) Modulate = Systems.RoomLighting.EmissiveBoost();
        else Material = Systems.RoomLighting.Unlit;
        if (Look == ProjectileLook.Echo) Scale = new Vector2(1.6f, 1.6f);
        if (Look == ProjectileLook.Fireball) { Scale = new Vector2(2.2f, 2.2f); _drawFireball = !ProjectileArt.AttachFireball(this); }

        BodyEntered += OnBodyEntered;
        AreaEntered += OnAreaEntered;
    }

    // Dozens of bright shots along the same lines flicker (measured by test_flashes), so a swarm is drawn softer
    private const int SwarmFrom = 16, SwarmFull = 40;
    private const float SwarmAlpha = 0.18f;   // 0.35 until Chasers stood firm: now every shot takes the same line
    private static int _flying;
    public override void _EnterTree() => _flying++;
    public override void _ExitTree() => _flying--;
    private static float SwarmFade => Mathf.Lerp(1f, SwarmAlpha, Mathf.Clamp((_flying - SwarmFrom) / (float)(SwarmFull - SwarmFrom), 0f, 1f));

    public override void _PhysicsProcess(double delta)
    {
        if (_dead) return;
        SelfModulate = new Color(1f, 1f, 1f, SwarmFade);
        float dt = (float)delta;
        foreach (var b in Behaviours) b.OnTick(this, dt);
        Rotation = Direction.Angle();
        _age += dt;
        QueueRedraw();

        var movement = Direction * Speed * dt;
        GlobalPosition += movement;
        _distanceTraveled += movement.Length();
        if (_distanceTraveled >= MaxRange)
        {
            foreach (var b in Behaviours) b.OnExpire(this); // e.g. fireball / Comet Pyre bursts
            Systems.GameEvents.RaiseShotEnded(GlobalPosition, Direction, ShownElement, false);
            DestroyProjectile();
        }
    }

    public override void _Draw()
    {
        switch (Look)
        {
            case ProjectileLook.Tear:
            case ProjectileLook.Ember:
                ElementArt.DrawShot(this, Element, _age, Attack?.Star == true, IsSplitShard ? 0.65f : 1f, Trail);
                break;
            case ProjectileLook.Fireball:
                if (_drawFireball) ElementArt.DrawShot(this, Element, _age, false, 1f, Trail);
                break;
            case ProjectileLook.Echo:
                ElementArt.DrawCrescent(this, Element, _age, Trail);
                break;
            case ProjectileLook.Moth:
                // Pale moth: two wing triangles and a dark body
                var wing = new Color(0.93f, 0.90f, 0.78f, 0.95f);
                DrawColoredPolygon(new[] { new Vector2(0, 0), new Vector2(-5, -6), new Vector2(-1, -1) }, wing);
                DrawColoredPolygon(new[] { new Vector2(0, 0), new Vector2(-5, 6), new Vector2(-1, 1) }, wing);
                DrawLine(new Vector2(-3, 0), new Vector2(2, 0), new Color(0.25f, 0.2f, 0.2f), 1.5f);
                break;
            case ProjectileLook.Mote:
                DrawCircle(Vector2.Zero, 4f, new Color(1f, 0.97f, 0.80f, 0.35f));
                DrawCircle(Vector2.Zero, 2f, new Color(1f, 1f, 0.92f, 1f));
                break;
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_dead) return;

        // Walls: a behaviour may bounce it; otherwise it breaks
        if (body is StaticBody2D)
        {
            if (body is Environments.RoomObstacle obstacle) obstacle.TakeDamage(Damage);   // a pot breaks, a stone doesn't
            foreach (var b in Behaviours)
                if (b.OnHitWall(this, body)) return;
            EndedOnWall = true;
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.WallHit);
            Systems.GameEvents.RaiseShotEnded(GlobalPosition, Direction, ShownElement, true);
            foreach (var b in Behaviours) b.OnExpire(this);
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
                Statuses = new List<Enemies.StatusEffectType>(Statuses),
                ProcCoefficient = ProcCoefficient,
                ProcDepth = ProcDepth,
                Attack = Attack,
                Element = ShownElement
            });

            bool survive = false;
            foreach (var b in Behaviours)
                survive |= b.OnHitEnemy(this, enemy); // every behaviour reacts (a split also fires on a piercing tear)
            if (!survive)
            {
                foreach (var b in Behaviours) b.OnExpire(this);
                DestroyProjectile();
            }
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

    /// <summary>The element of its pieces; a familiar's shot has none.</summary>
    private Systems.HeroElement ShownElement => Look is ProjectileLook.Moth or ProjectileLook.Mote ? null : Element;

    /// <summary>Forgets which enemies were hit, so they can be hit again (returning shots).</summary>
    public void ClearHits() => _hitEnemies.Clear();

    /// <summary>It flies on from another place with its full range and a share of its damage, and is no attack of the hero's any more (FoldBehaviour).</summary>
    public void GoOnFrom(Vector2 place, float share)
    {
        Element ??= Attack?.Element;
        GlobalPosition = place;
        _distanceTraveled = 0f;
        BaseDamage *= share;
        Damage *= share;
        Attack = null;
        ProcCoefficient = 0f;
        ClearHits();
    }

    /// <summary>Ends the projectile now (behaviours' OnExpire run first).</summary>
    public void Expire()
    {
        if (_dead) return;
        foreach (var b in Behaviours) b.OnExpire(this);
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
        shard.Element = Element;
        shard.Behaviours = ProjectileBehaviours.Create(PlayerController.Instance?.Stats, isShard: true);
        shard.ProcCoefficient = ProcCoefficient;
        shard.ProcDepth = ProcDepth;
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
