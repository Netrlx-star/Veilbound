using Godot;
using System.Collections.Generic;

namespace Veilbound.Player;

/// <summary>
/// A dynamic sweeping melee blade slash arc executed by the Bladesmith character.
/// Slashes across a wide arc in front of the player, slicing through all enemies
/// and obstacles within range and applying heavy knockback.
/// </summary>
public partial class SwordSlashArc : Area2D
{
    public float Damage { get; set; } = 7.0f;
    public float KnockbackForce { get; set; } = 280.0f;
    public Vector2 SlashDirection { get; set; } = Vector2.Right;
    public float SlashRadius { get; set; } = 54.0f;
    /// <summary>The attack this slash is (its element, and what it has hit).</summary>
    public HeroAttack Attack { get; set; }
    /// <summary>What it looks like when it is no attack of its own.</summary>
    public Systems.HeroElement Element { get; set; }
    /// <summary>The Second Hand's copy of a swing: it hurts, but sets off no relic, returns no shots, cuts no silk and breaks no boss's guard.</summary>
    public bool IsEcho { get; set; }
    /// <summary>With the Anvil Path a tap returns no shots and parries nothing, and the held cut bursts a Bleed instead of leaving one.</summary>
    public BladeBlow Blow { get; set; }
    /// <summary>What its damage counts as when it is no attack of its own.</summary>
    public Systems.DamageSource From { get; set; } = Systems.DamageSource.Relics;
    /// <summary>Statuses from relics.</summary>
    public List<Enemies.StatusEffectType> Statuses { get; set; } = new();
    /// <summary>Arc width in degrees (wider with extra-shot relics).</summary>
    public float SweepDegrees { get; set; } = 120.0f;
    /// <summary>The second swing is drawn the other way round. What it hits is the same.</summary>
    public bool Backhand { get; set; }

    private readonly HashSet<Node2D> _hitTargets = new();
    private float _slashProgress = 0.0f; // 0.0 to 1.0
    private float _startAngle;
    private float _sweepAngle;
    private const float SlashDuration = 0.20f;

    private Color? _glow;   // a status relic colours the outer glow

    public override void _Ready()
    {
        Material = Systems.RoomLighting.Unlit;
        if (Statuses.Count > 0) _glow = Projectile.StatusColor(Statuses[0]);
        CollisionLayer = 0;
        // 4 = enemies, 1 = obstacles, 16 = enemy bullets. (The mask used to be 4|1|8, which left out the
        // enemy-bullet layer: the blade never deflected anything and Deflector couldn't be earned.)
        CollisionMask = IsEcho ? 4u | 1u : 4u | 1u | 16u;
        if (IsEcho) Modulate = new Color(1f, 1f, 1f, 0.6f);

        _sweepAngle = Mathf.DegToRad(SweepDegrees);
        _startAngle = SlashDirection.Angle() - _sweepAngle / 2.0f;

        // Build precise arc collision shape
        var collisionShape = new CollisionPolygon2D();
        var points = new List<Vector2> { Vector2.Zero };
        int segments = 10;
        for (int i = 0; i <= segments; i++)
        {
            float angle = _startAngle + (i / (float)segments) * _sweepAngle;
            points.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SlashRadius);
        }
        collisionShape.Polygon = points.ToArray();
        AddChild(collisionShape);

        BodyEntered += OnBodyEntered;
        AreaEntered += OnAreaEntered;

        // Animated slash sweep tween
        var tween = CreateTween();
        tween.TweenProperty(this, nameof(_slashProgress), 1.0f, SlashDuration)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        QueueRedraw();
        CheckCollisions();
    }

    private void CheckCollisions()
    {
        foreach (var body in GetOverlappingBodies())
        {
            if (body is Node2D node)
            {
                OnBodyEntered(node);
            }
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_hitTargets.Contains(body)) return;
        _hitTargets.Add(body);

        if (body is Enemies.BaseEnemy enemy)
        {
            if (!IsEcho && Blow != BladeBlow.Tap) enemy.OnMeleeHit(SlashDirection);
            Vector2 hitDir = (enemy.GlobalPosition - GlobalPosition).Normalized();
            if (hitDir == Vector2.Zero) hitDir = SlashDirection;

            // Same hit pipeline as tears: on-hit relics and synergies work for the blade too.
            // The Bladesmith's power is the Bleed itself: the 3rd one ruptures.
            var statuses = new List<Enemies.StatusEffectType>(Statuses);
            if (Attack?.Element?.Power == Systems.HeroPower.Rupture && !statuses.Contains(Enemies.StatusEffectType.Bleed))
                statuses.Add(Enemies.StatusEffectType.Bleed);
            bool cut = Blow == BladeBlow.Cut;
            if (cut) statuses.Remove(Enemies.StatusEffectType.Bleed);
            CombatPipeline.HitEnemy(enemy, new HitContext
            {
                Ruptures = cut && !IsEcho,
                Damage = Damage,
                Source = HitSource.Blade,
                Attack = Attack,
                From = From,
                Element = Element,
                ProcCoefficient = IsEcho ? 0f : 1f,
                Direction = hitDir,
                Knockback = KnockbackForce,
                Statuses = statuses,
                StatusDuration = 4.0f,
                StatusPotency = 0.35f
            });
        }
        else if (body is Environments.RoomObstacle obstacle)
        {
            obstacle.TakeDamage(Damage);
        }
    }

    private void OnAreaEntered(Area2D area)
    {
        if (IsEcho) return;
        // The blade cuts webs and egg sacs open
        if (area is Bosses.IBreakable silk) { silk.Break(); return; }

        // Deflect/destroy enemy projectiles caught in the blade's sweep (Blasphemy / Casey mechanic)
        if (area is Enemies.EnemyProjectile projectile)
        {
            if (projectile.IsParked) return;
            // Fragile orbs burst under the blade instead of bouncing back
            if (projectile.Kind == Bosses.Spine.BulletKind.Fragile && !projectile.IsDeflected) { projectile.Pop(); return; }
            if (Blow == BladeBlow.Tap) return;
            if (!projectile.IsDeflected)
            {
                Systems.GameEvents.RaiseProjectileDeflected();
                projectile.OnDeflectedByBlade();   // parryable needles feed their boss's Break meter
            }
            projectile.Deflect(SlashDirection, 1.4f, new Color(0.4f, 1.0f, 0.9f)); // cyan reflected glow

            Systems.GameEvents.RaiseBulletReturned(projectile.GlobalPosition, SlashDirection);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Parry);
        }
    }

    public override void _Draw()
    {
        if (_slashProgress >= 1.0f) return;

        ElementArt.DrawSlash(this, Attack?.Element ?? Element ?? Systems.ElementCatalog.Get("steel"), Backhand ? _startAngle + _sweepAngle : _startAngle, Backhand ? -_sweepAngle : _sweepAngle, SlashRadius, _slashProgress, _glow);
        if (Blow == BladeBlow.Cut)   // a second, thin edge outside: the cut is told from a tap at a glance
            DrawArc(Vector2.Zero, SlashRadius * (1.04f + 0.10f * _slashProgress), _startAngle, _startAngle + _sweepAngle, 32,
                new Color(Systems.ElementCatalog.Get("steel").Core, 0.8f * (1f - _slashProgress)), 2.5f);
    }
}
