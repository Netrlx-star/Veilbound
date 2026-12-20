using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Sticky shadow web cast by the Shadow Weaver.
/// Shows a faint telegraph first, then becomes active and slows the player while they stand in it.
/// The dodge dash still moves at full speed, so dashing out is always an escape.
/// </summary>
public partial class WebZone : Node2D
{
    public float Radius { get; set; } = 70.0f;
    public float SlowFactor { get; set; } = 0.45f;
    public double TelegraphTime { get; set; } = 0.55;
    public double ActiveTime { get; set; } = 5.5;

    private const double FadeOutTime = 0.6;
    private static readonly Color WebColor = new(0.72f, 0.55f, 1.0f);

    private double _age = 0.0;
    private float _spin;
    /// <summary>Rotation of the web's spokes (cosmetic; set from the boss's fx stream).</summary>
    public float Spin { set => _spin = value; }

    public bool IsActive => _age >= TelegraphTime && _age < TelegraphTime + ActiveTime;

    public override void _Ready()
    {
        ZIndex = -1; // On the floor, under characters
        AddToGroup("boss_webs");
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += delta;

        if (IsActive)
        {
            var player = Player.PlayerController.Instance;
            if (player != null && GodotObject.IsInstanceValid(player) &&
                player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius)
            {
                player.ApplySlow(SlowFactor, 0.12);
            }
        }

        if (_age >= TelegraphTime + ActiveTime + FadeOutTime)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <summary>Removes the web early with a quick fade (e.g. when the boss dies).</summary>
    public void Dissolve()
    {
        double end = TelegraphTime + ActiveTime;
        if (_age < end) _age = end;
    }

    public override void _Draw()
    {
        float alpha;
        float scale = 1.0f;

        if (_age < TelegraphTime)
        {
            // Telegraph: a faint ring that pulses, then grows into the web
            float t = (float)(_age / TelegraphTime);
            alpha = 0.18f + 0.12f * Mathf.Sin(t * Mathf.Pi * 4.0f);
            DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 40, new Color(WebColor, 0.55f), 2.0f);
            scale = Mathf.Lerp(0.35f, 1.0f, t);
        }
        else if (_age < TelegraphTime + ActiveTime)
        {
            alpha = 0.62f;
        }
        else
        {
            float t = (float)((_age - TelegraphTime - ActiveTime) / FadeOutTime);
            alpha = Mathf.Lerp(0.62f, 0.0f, Mathf.Clamp(t, 0.0f, 1.0f));
        }

        float r = Radius * scale;

        // Dark sticky pool
        DrawCircle(Vector2.Zero, r, new Color(0.10f, 0.04f, 0.18f, alpha * 0.45f));

        // Radial spokes
        const int spokes = 8;
        var strand = new Color(WebColor, alpha);
        for (int i = 0; i < spokes; i++)
        {
            float a = _spin + i * Mathf.Tau / spokes;
            DrawLine(Vector2.Zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, strand, 1.5f);
        }

        // Concentric rings, slightly polygonal like real webs
        for (int ring = 1; ring <= 3; ring++)
        {
            float rr = r * ring / 3.5f;
            var pts = new Vector2[spokes + 1];
            for (int i = 0; i <= spokes; i++)
            {
                float a = _spin + i * Mathf.Tau / spokes;
                pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
            }
            DrawPolyline(pts, new Color(WebColor, alpha * 0.85f), 1.2f);
        }
    }
}
