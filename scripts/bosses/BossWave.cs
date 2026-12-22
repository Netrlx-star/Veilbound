using Godot;

namespace Veilbound.Bosses;

/// <summary>A ring that rushes outward from a boss at a big moment (phase change, Veil Break, death). Only for show.</summary>
public partial class BossWave : Node2D
{
    private const float Life = 0.6f;
    private float _reach, _t;
    private Color _color;

    /// <param name="delay">Seconds before it starts (a death sends out several).</param>
    public static void Spawn(Node owner, Vector2 at, Color color, float reach, float delay = 0f)
    {
        var wave = new BossWave { _reach = reach, _color = color, _t = -delay, ZIndex = 3, Material = Systems.RoomLighting.Unlit };
        owner.GetTree().CurrentScene?.AddChild(wave);
        wave.GlobalPosition = at;
    }

    public override void _Ready() => AddToGroup("boss_waves");

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_t >= Life) QueueFree();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_t < 0f) return;
        float left = Mathf.Clamp(1f - _t / Life, 0f, 1f);
        float radius = _reach * (1f - left * left * left);
        if (radius < 1f) return;
        DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 64, new Color(_color, 0.75f * left), 2f + 6f * left);
        DrawArc(Vector2.Zero, radius * 0.8f, 0f, Mathf.Tau, 56, new Color(_color, 0.35f * left), 2f);
    }
}
