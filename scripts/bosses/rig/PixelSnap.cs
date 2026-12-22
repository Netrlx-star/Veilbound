using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// Keeps procedurally animated pixel art crisp: whole-pixel positions, rotations limited to a few
/// steps (free rotation of pixel art shows "mixels"), and picking a pre-rotated frame by angle.
/// </summary>
public static class PixelSnap
{
    /// <summary>Rounds to whole pixels.</summary>
    public static Vector2 Snap(Vector2 v) => v.Round();

    /// <summary>A thick pixel line made of square blocks (like the art generator's), drawn on <paramref name="on"/>.</summary>
    public static void Line(CanvasItem on, Vector2 a, Vector2 b, Color c, int thickness)
    {
        a = a.Round(); b = b.Round();
        int steps = (int)Mathf.Max(Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y));
        var size = new Vector2(thickness, thickness);
        var off = new Vector2((thickness - 2) / 2f, (thickness - 2) / 2f);
        for (int s = 0; s <= steps; s++)
            on.DrawRect(new Rect2(a.Lerp(b, steps == 0 ? 0f : (float)s / steps).Round() - off, size), c);
    }

    /// <summary>The nearest of <paramref name="steps"/> evenly spaced angles (radians).</summary>
    public static float QuantizeAngle(float angle, int steps)
    {
        if (steps <= 0) return angle;
        float step = Mathf.Tau / steps;
        return Mathf.Round(angle / step) * step;
    }

    /// <summary>Which of <paramref name="frames"/> pre-rotated frames (frame 0 = angle 0, counter-clockwise order) shows an angle.</summary>
    public static int FrameForAngle(float angle, int frames)
    {
        if (frames <= 0) return 0;
        int i = (int)Mathf.Round(angle / (Mathf.Tau / frames));
        return ((i % frames) + frames) % frames;
    }
}

/// <summary>
/// The layered node stack every rigged boss uses, so motions never overwrite each other:
/// Root (movement, shadow) → Attack (attack poses and tweens) → HitReact (hit squash and
/// recoil) → Parts (the sprites). Each layer owns its own transform.
/// </summary>
public static class RigLayers
{
    public readonly record struct Layers(Node2D Attack, Node2D HitReact, Node2D Parts);

    /// <summary>Adds the Attack → HitReact → Parts stack under <paramref name="root"/>.</summary>
    public static Layers Build(Node2D root)
    {
        var attack = new Node2D { Name = "AttackLayer" };
        var hit = new Node2D { Name = "HitReactLayer" };
        var parts = new Node2D { Name = "Parts" };
        root.AddChild(attack);
        attack.AddChild(hit);
        hit.AddChild(parts);
        return new Layers(attack, hit, parts);
    }
}
