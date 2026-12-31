using Godot;
using System.Collections.Generic;

namespace Veilbound.Player;

/// <summary>
/// A piece of projectile behaviour. A projectile carries a list of these; items add them by id
/// ("pierce", "bounce", "split", "homing"), so a new projectile effect is a new small class here
/// plus one line in <see cref="ProjectileBehaviours.Create"/>.
/// </summary>
public interface IProjectileBehaviour
{
    /// <summary>Every physics frame.</summary>
    void OnTick(Projectile p, float delta) { }
    /// <summary>After the projectile hit an enemy. Return true to keep the projectile alive.</summary>
    bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy) => false;
    /// <summary>When it touches a wall or obstacle. Return true to keep it alive (it has handled it).</summary>
    bool OnHitWall(Projectile p, Node2D body) => false;
    /// <summary>Right before the projectile disappears (range end, a wall, or a hit that ends it).</summary>
    void OnExpire(Projectile p) { }
}

/// <summary>Passes through rocks, pots, a boss's stones (which it cracks) and other obstacles (not walls).</summary>
public sealed class SpectralBehaviour : IProjectileBehaviour
{
    public bool OnHitWall(Projectile p, Node2D body) => body is Environments.RoomObstacle || body.GetParent() is Bosses.StoneBlock;
}

/// <summary>Grows up to +50% size and damage over its range.</summary>
public sealed class SwellBehaviour : IProjectileBehaviour
{
    public const float MaxGrowth = 0.5f;
    private Vector2 _baseScale = Vector2.Zero;

    public void OnTick(Projectile p, float delta)
    {
        if (_baseScale == Vector2.Zero) _baseScale = p.Scale;
        float g = 1f + MaxGrowth * p.RangeProgress;
        p.Scale = _baseScale * g;
        p.Damage = p.BaseDamage * g;
    }
}

/// <summary>Explodes in fire when it ends: always (the Pyre Acolyte's fireball) or only when it
/// reached full range (Comet Pyre).</summary>
public sealed class FireBurstBehaviour : IProjectileBehaviour
{
    private readonly float _radius, _damageShare;
    private readonly bool _onlyAtFullRange;
    private bool _done;
    public FireBurstBehaviour(float radius, float damageShare, bool onlyAtFullRange)
    { _radius = radius; _damageShare = damageShare; _onlyAtFullRange = onlyAtFullRange; }

    public void OnExpire(Projectile p)
    {
        if (_done || (_onlyAtFullRange && p.RangeProgress < 0.98f)) return;
        _done = true;
        var element = _onlyAtFullRange ? null : p.Element;   // the hero's own fireball, not Comet Pyre
        Items.ItemEffects.Burst(p.GlobalPosition, _radius, p.Damage * _damageShare, Enemies.StatusEffectType.Burn,
                                new Color(1.0f, 0.55f, 0.15f), p.ProcDepth + 1, element);
        if (element != null)
            Systems.GameEvents.RaisePowerStruck(new(element, p.GlobalPosition, p.Direction) { Reach = _radius });   // flames that fill the ring
    }
}

/// <summary>At full range (or on a wall) the shot bursts into six bone shards (40% damage each).</summary>
public sealed class GravebloomBehaviour : IProjectileBehaviour
{
    private bool _done;
    public void OnExpire(Projectile p)
    {
        if (_done || p.IsSplitShard || (p.RangeProgress < 0.98f && !p.EndedOnWall)) return;
        _done = true;
        for (int i = 0; i < 6; i++) p.SpawnShard(Vector2.FromAngle(i * Mathf.Tau / 6f), null);
    }
}

/// <summary>Flies out to half range, then returns to the player and can hit again on the way back.</summary>
public sealed class BoomerangBehaviour : IProjectileBehaviour
{
    private bool _returning;
    public void OnTick(Projectile p, float delta)
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        if (!_returning && p.RangeProgress >= 0.5f)
        {
            _returning = true;
            p.ClearHits();          // may hit the same foes again
            p.MaxRange *= 3f;       // range no longer ends it: reaching the player does
        }
        if (_returning)
        {
            Vector2 to = player.GlobalPosition - p.GlobalPosition;
            if (to.Length() < 18f) { p.Expire(); return; }
            p.Direction = to.Normalized();
        }
    }
    public bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy) => true; // keeps flying
}

/// <summary>Passes through enemies.</summary>
public sealed class PierceBehaviour : IProjectileBehaviour
{
    public bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy) => true;
}

/// <summary>Passes through one enemy (the Wanderer's Bright Star).</summary>
public sealed class PierceOnceBehaviour : IProjectileBehaviour
{
    private bool _used;
    public bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy)
    {
        if (_used) return false;
        return _used = true;
    }
}

/// <summary>Folded Veil: at the room's outer wall the shot goes on from the opposite one, once, with its full range again. From then on it is
/// no attack of the hero's: no Rally, no power, no on-hit relic.</summary>
public sealed class FoldBehaviour : IProjectileBehaviour
{
    public const float Share = 0.70f;
    private static readonly Color Violet = new(0.78f, 0.55f, 1.0f);
    private readonly float _share;
    private bool _used;
    private ulong _at;
    public FoldBehaviour(float share) => _share = share;

    public bool OnHitWall(Projectile p, Node2D body)
    {
        if (body is Environments.RoomObstacle) return false;
        // In a corner or beside a gate it touches two walls in one step: the second one lies behind it by now
        if (_used) return Engine.GetPhysicsFrames() - _at <= 1;
        if (Systems.RoomManager.Instance?.CurrentRoom is not { } room || Across(p.GlobalPosition - room.GlobalPosition, p.Direction, 6f * p.Scale.X + 4f) is not { } to) return false;
        _used = true;
        _at = Engine.GetPhysicsFrames();
        Items.ItemEffects.Ring(p.GlobalPosition, 14f, Violet);
        p.GoOnFrom(room.GlobalPosition + to, _share);
        Items.ItemEffects.Ring(p.GlobalPosition, 14f, Violet);
        return true;
    }

    /// <summary>The place opposite, as far from its wall as the shot is wide; out of a corner the opposite corner. Null if it flies at no outer wall here.</summary>
    public static Vector2? Across(Vector2 at, Vector2 way, float gap)
    {
        const float near = Systems.Room.WallThickness;
        float? x = Flip(at.X, way.X, Systems.Room.RoomWidth), y = Flip(at.Y, way.Y, Systems.Room.RoomHeight);
        if (x == null && y == null) return null;
        return new Vector2(x ?? Mathf.Clamp(at.X, near + gap, Systems.Room.RoomWidth - near - gap), y ?? Mathf.Clamp(at.Y, near + gap, Systems.Room.RoomHeight - near - gap));

        float? Flip(float v, float go, float size) =>
            go > 0.01f && size - near - v < gap + 20f ? near + gap : go < -0.01f && v - near < gap + 20f ? size - near - gap : null;
    }
}

/// <summary>Bounces off walls a few times, optionally growing stronger each bounce.</summary>
public sealed class BounceBehaviour : IProjectileBehaviour
{
    private int _remaining;
    private readonly float _growth;
    public BounceBehaviour(int bounces, float damageGrowth) { _remaining = bounces; _growth = damageGrowth; }
    public int Remaining => _remaining;

    public bool OnHitWall(Projectile p, Node2D body)
    {
        if (_remaining <= 0) return false;
        _remaining--;
        p.Damage *= _growth;
        p.Direction = (-p.Direction + new Vector2((float)GD.RandRange(-0.2, 0.2), (float)GD.RandRange(-0.2, 0.2))).Normalized();
        // Arcing Ricochet synergy: each bounce throws a lightning arc at the nearest foe
        if (PlayerController.Instance?.Stats.HasSynergy("arcing_ricochet") == true)
            Items.ItemEffects.LightningArc(p.GlobalPosition, p.Damage * 0.5f, null, p.ProcDepth + 1);
        return true;
    }
}

/// <summary>On its first enemy hit, splits into two weaker shards that fly off at an angle.
/// Shards never split again.</summary>
public sealed class SplitBehaviour : IProjectileBehaviour
{
    public const float ShardDamage = 0.4f;
    public const float ShardAngleDeg = 35f;
    private bool _done;

    public bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy)
    {
        if (_done || p.IsSplitShard) return false;
        _done = true;
        foreach (float sign in new[] { -1f, 1f })
            p.SpawnShard(p.Direction.Rotated(Mathf.DegToRad(ShardAngleDeg) * sign), enemy);
        return false;
    }
}

/// <summary>Steers gently toward the nearest enemy ahead.</summary>
public sealed class HomingBehaviour : IProjectileBehaviour
{
    public const float SeekRadius = 190f;
    public const float TurnRate = 5.0f; // radians per second
    private const float Aimed = 0.96f;   // 16 degrees
    private static readonly StringName[] Broken = { Systems.Names.Sacs, Bosses.WeaverHusk.Group };

    public void OnTick(Projectile p, float delta)
    {
        Node2D target = null;
        float best = SeekRadius * SeekRadius;
        foreach (Node n in p.GetTree().GetNodesInGroup(Systems.Names.Foes))
        {
            if (n is not Enemies.BaseEnemy e || e.Dead) continue;
            Vector2 to = e.GlobalPosition - p.GlobalPosition;
            float d2 = to.LengthSquared();
            if (d2 < best && to.Normalized().Dot(p.Direction) > -0.2f) { best = d2; target = e; }
        }
        // Egg sacs and a warning skin too: a tear aimed at one must not bend away to the boss behind it
        foreach (var group in Broken)
            foreach (Node n in p.GetTree().GetNodesInGroup(group))
            {
                if (n is not Node2D silk || n is Bosses.WeaverHusk { Awake: false } or Bosses.WeaverHusk { IsGone: true }) continue;
                Vector2 to = silk.GlobalPosition - p.GlobalPosition;
                float d2 = to.LengthSquared();
                float ahead = to.Normalized().Dot(p.Direction);
                if (ahead > Aimed && d2 < SeekRadius * SeekRadius) d2 = 0f;   // it flies right at it: nearer foes don't matter
                if (d2 < best && ahead > -0.2f) { best = d2; target = silk; }
            }
        if (target == null) return;
        float wanted = (target.GlobalPosition - p.GlobalPosition).Angle();
        float angle = Mathf.RotateToward(p.Direction.Angle(), wanted, TurnRate * delta);
        p.Direction = Vector2.FromAngle(angle);
    }
}

public static class ProjectileBehaviours
{
    /// <summary>Every behaviour id an item may grant.</summary>
    public static readonly string[] Known = { "pierce", "bounce", "split", "homing", "spectral", "swell", "gravebloom", "boomerang", "fold" };

    /// <summary>Fresh behaviour instances for one projectile, from the player's behaviour ids.</summary>
    public static List<IProjectileBehaviour> Create(PlayerStats stats, bool isShard = false)
    {
        var list = new List<IProjectileBehaviour>();
        if (stats == null) return list;
        foreach (var id in stats.Behaviours)
        {
            switch (id)
            {
                case "pierce": list.Add(new PierceBehaviour()); break;
                case "bounce": list.Add(new BounceBehaviour(stats.HasReaperRicochet ? 4 : 2, stats.HasReaperRicochet ? 1.15f : 1f)); break;
                case "split": if (!isShard) list.Add(new SplitBehaviour()); break;
                case "homing": list.Add(new HomingBehaviour()); break;
                case "spectral": list.Add(new SpectralBehaviour()); break;
                case "swell": list.Add(new SwellBehaviour()); break;
                case "gravebloom": if (!isShard) list.Add(new GravebloomBehaviour()); break;
                case "fold": if (!isShard) list.Insert(0, new FoldBehaviour(stats.HasSynergy("endless_hall") ? 1f : FoldBehaviour.Share)); break;   // before it bounces
                case "boomerang": if (!isShard) list.Add(new BoomerangBehaviour()); break;
            }
        }
        // Synergies that change projectiles
        if (isShard && stats.HasSynergy("glass_requiem") && !stats.Behaviours.Contains("pierce")) list.Add(new PierceBehaviour());
        if (stats.HasSynergy("comet_pyre")) list.Add(new FireBurstBehaviour(60f, 0.8f, onlyAtFullRange: true));
        return list;
    }
}
