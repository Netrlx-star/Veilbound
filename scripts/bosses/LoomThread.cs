using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// One thread of the Loom Lattice, from wall to wall. It flickers in, hangs taut while the hero reads
/// the pattern, and hurts only while it is plucked. The Weaver drives it (<see cref="Shown"/>,
/// <see cref="Charge"/>, <see cref="Live"/>), so it follows the attack's own clock.
/// </summary>
public partial class LoomThread : Node2D
{
    /// <summary>Half the width of a plucked thread.</summary>
    public const float HalfWidth = 5f;

    public Vector2 A { get; set; }
    public Vector2 B { get; set; }
    /// <summary>0..1: how far the thread has been drawn in.</summary>
    public float Shown { get; set; }
    /// <summary>0..1: how close the pluck is.</summary>
    public float Charge { get; set; }
    /// <summary>True while it hurts.</summary>
    public bool Live { get; set; }

    private float _time;
    private bool _finishing;
    private static readonly Color Danger = new(1.0f, 0.42f, 0.55f);

    public override void _Ready()
    {
        ZIndex = 15;   // with the floor warnings: above particles
        Material = Systems.RoomLighting.Unlit;
        AddToGroup("boss_threads");
    }

    /// <summary>Distance from a point to the thread.</summary>
    public float DistanceTo(Vector2 p) => p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, A, B));

    public void Finish()
    {
        if (_finishing || !IsInsideTree()) return;
        _finishing = true;
        Live = false;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.15);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Shown <= 0f) return;
        Vector2 from = ToLocal(A), to = ToLocal(B);
        Vector2 dir = (to - from).Normalized(), side = dir.Orthogonal();
        if (Live)
        {
            // Plucked: a bright band as wide as it hurts, shaking
            float shake = Mathf.Sin(_time * 90f) * 1.5f;
            DrawLine(from, to, new Color(Danger, 0.55f), HalfWidth * 2f);
            DrawLine(from + side * shake, to + side * shake, Colors.White, 3f);
            return;
        }
        // The warning: the band it will hurt, filling in, around a white thread that flickers as it appears
        float flicker = Shown < 1f ? (Mathf.Sin(_time * 60f) > 0f ? 1f : 0.35f) : 1f;
        Vector2 end = from.Lerp(to, Shown);
        DrawLine(from, end, new Color(Danger, 0.12f + 0.28f * Charge), HalfWidth * 2f);
        DrawLine(from, end, new Color(SilkFx.Silk, (0.65f + 0.35f * Charge) * flicker), 2f);
        // Pegs at the walls
        DrawRect(new Rect2(from.Round() - new Vector2(4, 4), new Vector2(8, 8)), SilkFx.Violet);
        if (Shown >= 1f) DrawRect(new Rect2(to.Round() - new Vector2(4, 4), new Vector2(8, 8)), SilkFx.Violet);
    }
}
