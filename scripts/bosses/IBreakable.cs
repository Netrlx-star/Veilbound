using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Something a boss leaves on the floor that the hero can destroy (a web, an egg sac). It is an Area2D
/// on the enemy-bullet layer, so a blade's sweep finds it, and it watches for player tears itself.
/// Tears fly on through it: silk never shields the boss. Members of <see cref="Breakables.Group"/> also
/// break in explosions. They must never join "enemy_projectiles" (items erase whatever is in it).
/// </summary>
public interface IBreakable
{
    /// <summary>A blade or an explosion hit it: it breaks at once.</summary>
    void Break();

    /// <summary>Its size: an explosion that reaches its edge breaks it.</summary>
    float BreakRadius { get; }
}

public static class Breakables
{
    public const string Group = "boss_breakables";

    /// <summary>Breaks everything breakable within an explosion (bombs, fire bursts, Astral Burst).</summary>
    public static void BreakNear(SceneTree tree, Vector2 globalPos, float radius)
    {
        if (tree == null) return;
        foreach (Node n in tree.GetNodesInGroup(Group))
            if (n is Node2D spot and IBreakable silk && spot.GlobalPosition.DistanceTo(globalPos) <= radius + silk.BreakRadius) silk.Break();
    }
}
