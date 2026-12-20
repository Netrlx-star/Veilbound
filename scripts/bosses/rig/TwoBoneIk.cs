using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// Two-bone inverse kinematics by the law of cosines (hip/shoulder → knee/elbow → foot/hand).
/// Written by hand instead of Godot's 2D IK modifiers, which are marked experimental and bend
/// pixel art badly: here the parts stay rigid sprites or drawn segments.
/// </summary>
public static class TwoBoneIk
{
    /// <summary>
    /// The joint position for a chain from <paramref name="root"/> reaching for <paramref name="target"/>.
    /// <paramref name="bend"/> +1 or −1 picks which side the joint bends to (counter-/clockwise of the
    /// root→target line). A target out of reach is clamped to full extension; one too close is pushed
    /// out to the shortest reach, so the segments always keep their lengths.
    /// </summary>
    public static Vector2 Solve(Vector2 root, Vector2 target, float upper, float lower, float bend)
    {
        Vector2 toTarget = target - root;
        float dist = toTarget.Length();
        float maxReach = upper + lower - 0.001f;
        float minReach = Mathf.Abs(upper - lower) + 0.001f;
        Vector2 dir = dist > 1e-5f ? toTarget / dist : Vector2.Down;
        dist = Mathf.Clamp(dist, minReach, maxReach);

        // Angle at the root between root→target and root→joint
        float cos = (upper * upper + dist * dist - lower * lower) / (2f * upper * dist);
        float angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
        return root + dir.Rotated(angle * Mathf.Sign(bend == 0f ? 1f : bend)) * upper;
    }

    /// <summary>Where the end can actually be: the target, clamped to the chain's reach.</summary>
    public static Vector2 Reach(Vector2 root, Vector2 target, float upper, float lower)
    {
        Vector2 toTarget = target - root;
        float dist = toTarget.Length();
        if (dist < 1e-5f) return root + Vector2.Down * Mathf.Abs(upper - lower);
        float clamped = Mathf.Clamp(dist, Mathf.Abs(upper - lower), upper + lower);
        return root + toTarget / dist * clamped;
    }
}
