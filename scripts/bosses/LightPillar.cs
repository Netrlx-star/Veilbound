using Godot;

namespace Veilbound.Bosses;

/// <summary>The flash of a Judgement Lance landing: a pillar of light on the circle it struck. Only for show.</summary>
public partial class LightPillar : Node2D
{
    private const float Life = 0.28f, Height = 520f;
    public float Radius { get; set; } = 40f;
    private float _t;

    public static void Spawn(Node owner, Vector2 at, float radius)
    {
        var p = new LightPillar { Radius = radius, ZIndex = 16, Material = Systems.RoomLighting.Unlit };
        owner.GetTree().CurrentScene?.AddChild(p);
        p.GlobalPosition = at;
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_t >= Life) QueueFree();
        QueueRedraw();
    }

    public override void _Draw()
    {
        float left = Mathf.Clamp(1f - _t / Life, 0f, 1f);
        float glow = left * Systems.SettingsManager.FlashStrength;   // the ring below stays: it shows where it struck
        foreach (var (share, alpha) in new[] { (0.9f, 0.22f), (0.5f, 0.45f), (0.18f, 0.95f) })
        {
            float half = Mathf.Round(Radius * share * left);
            DrawRect(new Rect2(-half, -Height, half * 2f, Height + 6f), new Color(1f, 0.97f, 0.88f, alpha * glow));
        }
        DrawArc(Vector2.Zero, Radius * (1.25f - 0.25f * left), 0f, Mathf.Tau, 40, new Color(1f, 0.97f, 0.88f, left), 3f);
    }
}
