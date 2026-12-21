using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// The rune under the Shadow Weaver before a spiral. It turns the way the spiral will turn, with
/// arrowheads along its rim, so the hero knows which way to walk before the first tear.
/// </summary>
public partial class SpinRune : Node2D
{
    /// <summary>1 = clockwise on screen, -1 = the other way.</summary>
    public float Direction { get; set; } = 1f;
    public int Arms { get; set; } = 2;
    public float Radius { get; set; } = 58f;

    private float _angle;
    private bool _finishing;

    public override void _Ready()
    {
        Name = "SpinRune";
        ZIndex = 14;
        Material = Systems.RoomLighting.Unlit;
        Modulate = new Color(1f, 1f, 1f, 0f);
        AddToGroup("boss_runes");
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.12);
    }

    public void Finish()
    {
        if (_finishing || !IsInsideTree()) return;
        _finishing = true;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.2);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _PhysicsProcess(double delta)
    {
        _angle += Direction * 2.6f * (float)delta;
        QueueRedraw();
    }

    /// <summary>How far it has turned, in radians (debug/test helper).</summary>
    public float DebugAngle() => _angle;

    public override void _Draw()
    {
        var c = new Color(SilkFx.Violet, 0.85f);
        DrawArc(Vector2.Zero, Radius - 12f, 0f, Mathf.Tau, 40, new Color(c, 0.35f), 2f);
        int marks = Arms * 2;
        for (int i = 0; i < marks; i++)
        {
            float a = _angle + i * Mathf.Tau / marks;
            // An arc with an arrowhead at its leading end
            float from = a - Direction * 0.55f;
            DrawArc(Vector2.Zero, Radius, Mathf.Min(from, a), Mathf.Max(from, a), 10, c, 3f);
            Vector2 tip = Vector2.FromAngle(a + Direction * 0.14f) * Radius;
            Vector2 back = Vector2.FromAngle(a - Direction * 0.02f);
            DrawColoredPolygon(new[] { tip, back * (Radius + 8f), back * (Radius - 8f) }, c);
        }
        for (int i = 0; i < Arms; i++)
        {
            Vector2 d = Vector2.FromAngle(_angle + i * Mathf.Tau / Arms);
            DrawLine(d * 20f, d * (Radius - 14f), new Color(c, 0.5f), 2f);
        }
    }
}
