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
    /// <summary>When it touches a wall. Return true to keep it alive (it has handled the wall).</summary>
    bool OnHitWall(Projectile p) => false;
}

/// <summary>Passes through enemies.</summary>
public sealed class PierceBehaviour : IProjectileBehaviour
{
    public bool OnHitEnemy(Projectile p, Enemies.BaseEnemy enemy) => true;
}

/// <summary>Bounces off walls a few times, optionally growing stronger each bounce.</summary>
public sealed class BounceBehaviour : IProjectileBehaviour
{
    private int _remaining;
    private readonly float _growth;
    public BounceBehaviour(int bounces, float damageGrowth) { _remaining = bounces; _growth = damageGrowth; }
    public int Remaining => _remaining;

    public bool OnHitWall(Projectile p)
    {
        if (_remaining <= 0) return false;
        _remaining--;
        p.Damage *= _growth;
        p.Direction = (-p.Direction + new Vector2((float)GD.RandRange(-0.2, 0.2), (float)GD.RandRange(-0.2, 0.2))).Normalized();
        return true;
    }
}

/// <summary>On its first enemy hit, splits into two weaker shards that fly off at an angle.
/// Shards never split again.</summary>
public sealed class SplitBehaviour : IProjectileBehaviour
{
    public const float ShardDamage = 0.5f;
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

    public void OnTick(Projectile p, float delta)
    {
        Node2D target = null;
        float best = SeekRadius * SeekRadius;
        foreach (Node n in p.GetTree().GetNodesInGroup("enemies"))
        {
            if (n is not Enemies.BaseEnemy e || e.Dead) continue;
            Vector2 to = e.GlobalPosition - p.GlobalPosition;
            float d2 = to.LengthSquared();
            if (d2 < best && to.Normalized().Dot(p.Direction) > -0.2f) { best = d2; target = e; }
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
    public static readonly string[] Known = { "pierce", "bounce", "split", "homing" };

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
            }
        }
        return list;
    }
}
