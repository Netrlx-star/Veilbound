using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// A boss attack warning drawn on the floor: where damage will land and when. The shape fills
/// from the outline to solid over <see cref="Duration"/>, so "full" means "now". Drawn above the
/// floor and particles (ZIndex 15) at full opacity from its first frame, and freed on its own
/// shortly after it completes (or when its boss calls <see cref="Finish"/>).
/// Shapes carry the meaning as well as colours (colour-blind safe):
/// <list type="bullet">
/// <item><b>Circle</b>: a hatched disc, area damage where it fills.</item>
/// <item><b>Line</b>: a lane (charge, beam), width = the attacker's hitbox.</item>
/// <item><b>Ring</b>: a thin ring around the boss, a burst of tears is coming out of it.</item>
/// <item><b>Cone</b>: a faint aim cone for aimed fans.</item>
/// </list>
/// Time comes from the physics tick (scaled with the game), so warnings slow down with hit-stop.
/// </summary>
public partial class TelegraphDecal : Node2D
{
    public enum Shape { Circle, Line, Ring, Cone }

    public static readonly Color Danger = new(1.0f, 0.34f, 0.18f);
    public static readonly Color Aim = new(1.0f, 0.78f, 0.45f);

    public Shape Kind { get; set; } = Shape.Circle;
    public float Duration { get; set; } = 0.8f;
    public float Radius { get; set; } = 48f;
    public float Length { get; set; } = 300f;
    public float Width { get; set; } = 48f;
    public float ConeHalfAngleDeg { get; set; } = 30f;
    /// <summary>A Cone that fills from its point to its edge like the other shapes: the whole sector is hit, not only the aim shown.</summary>
    public bool Fills { get; set; }
    public Color Tint { get; set; } = Danger;
    private Vector2 _direction = Vector2.Right;
    /// <summary>Direction for Line and Cone (sets the node's rotation).</summary>
    public Vector2 Direction { get => _direction; set { _direction = value; Rotation = value.Angle(); } }

    public float Elapsed { get; private set; }
    /// <summary>
    /// Set by an owner that times the warning itself (a spine boss's attack runner, which slows down
    /// under Freeze): the decal then shows this progress and waits for <see cref="Finish"/>.
    /// </summary>
    public float? ExternalProgress { get; set; }
    public float Progress => ExternalProgress is float p ? Mathf.Clamp(p, 0f, 1f)
        : Duration <= 0f ? 1f : Mathf.Clamp(Elapsed / Duration, 0f, 1f);
    /// <summary>The spot or direction is final: the edge turns white.</summary>
    public bool Locked { get; set; }
    private bool _finishing;

    /// <summary>Spawns a decal in the current scene at a global position.</summary>
    public static TelegraphDecal Spawn(Node owner, Shape kind, Vector2 globalPos, float duration, Color? tint = null)
    {
        var decal = new TelegraphDecal { Kind = kind, Duration = duration, Tint = tint ?? Danger, ZIndex = 15, Name = "Telegraph" };
        var parent = owner.GetTree()?.CurrentScene ?? owner;
        parent.AddChild(decal);
        decal.GlobalPosition = globalPos;
        return decal;
    }

    public override void _Ready()
    {
        AddToGroup("boss_telegraphs");
        Material = Systems.RoomLighting.Unlit;   // a warning must read the same in every corner of the room
    }

    public override void _PhysicsProcess(double delta)
    {
        Elapsed += (float)delta;
        // Self-timed decals finish themselves; owner-driven ones too if the owner vanished (safety net)
        float limit = ExternalProgress == null ? Duration + 0.15f : Duration * 4f + 2f;
        if (!_finishing && Elapsed >= limit) Finish();
        QueueRedraw();
    }

    /// <summary>Fades out and frees the decal (call when the attack resolves or is cancelled).</summary>
    public void Finish()
    {
        if (_finishing || !IsInsideTree()) return;
        _finishing = true;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.12f);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        float p = Progress;
        var edge = new Color(Locked ? new Color(1f, 0.96f, 0.9f) : Tint, 0.95f);
        var fill = new Color(Tint, 0.18f + 0.32f * p);
        switch (Kind)
        {
            case Shape.Circle:
                DrawCircle(Vector2.Zero, Radius, new Color(Tint, 0.10f));
                DrawCircle(Vector2.Zero, Radius * p, fill);
                DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 40, edge, 2f);
                // Hatching: a few diagonal strokes so the meaning doesn't rely on colour
                for (float x = -Radius; x <= Radius; x += 12f)
                {
                    float h = Mathf.Sqrt(Mathf.Max(0f, Radius * Radius - x * x));
                    DrawLine(new Vector2(x - h * 0.35f, -h * 0.7f), new Vector2(x + h * 0.35f, h * 0.7f), new Color(Tint, 0.22f), 1f);
                }
                break;
            case Shape.Line:
            {
                var rect = new Rect2(0f, -Width / 2f, Length, Width);
                DrawRect(rect, new Color(Tint, 0.10f));
                DrawRect(new Rect2(0f, -Width / 2f, Length * p, Width), fill);
                DrawRect(rect, edge, false, 2f);
                break;
            }
            case Shape.Ring:
                DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 48, new Color(Tint, 0.35f + 0.55f * p), 2f + 3f * p);
                DrawArc(Vector2.Zero, Radius * (1.35f - 0.35f * p), 0f, Mathf.Tau, 48, new Color(Tint, 0.25f * (1f - p)), 1.5f);
                break;
            case Shape.Cone:
            {
                float a = Mathf.DegToRad(ConeHalfAngleDeg);
                var pts = new Vector2[18];
                pts[0] = Vector2.Zero;
                for (int i = 0; i < 17; i++) pts[i + 1] = Vector2.FromAngle(-a + 2f * a * i / 16f) * Length;
                if (Fills)
                {
                    DrawColoredPolygon(pts, new Color(Tint, 0.10f));
                    DrawArc(Vector2.Zero, Length, -a, a, 24, edge, 2f);
                    if (p > 0.02f)
                    {
                        for (int i = 1; i < pts.Length; i++) pts[i] *= p;
                        DrawColoredPolygon(pts, fill);
                    }
                }
                else DrawColoredPolygon(pts, new Color(Tint, 0.06f + 0.14f * p));
                DrawLine(Vector2.Zero, Vector2.FromAngle(-a) * Length, new Color(edge, Locked ? 0.9f : 0.5f), Locked ? 2f : 1f);
                DrawLine(Vector2.Zero, Vector2.FromAngle(a) * Length, new Color(edge, Locked ? 0.9f : 0.5f), Locked ? 2f : 1f);
                break;
            }
        }
    }
}
