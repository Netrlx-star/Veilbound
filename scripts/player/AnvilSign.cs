using Godot;

namespace Veilbound.Player;

/// <summary>The held cut of the Anvil Path: an edge grows around the hero to both sides of the aim. Closed to a half circle and white-hot: let go.</summary>
public partial class AnvilSign : Node2D
{
    private const float Radius = 27f, FlareTime = 0.18f;
    private float _ratio, _flare;
    private Vector2 _aim = Vector2.Right;

    public override void _Ready()
    {
        ZIndex = 1;
        Material = Systems.RoomLighting.Unlit;
        Visible = false;
    }

    /// <summary>ratio: 0 hides it, 1 is ready.</summary>
    public void Show(float ratio, Vector2 aim)
    {
        if (ratio >= 1f && _ratio < 1f) _flare = FlareTime;
        _ratio = ratio;
        _aim = aim;
        Visible = ratio > 0f;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _flare = Mathf.Max(0f, _flare - (float)delta);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var steel = Systems.ElementCatalog.Get("steel");
        bool full = _ratio >= 1f;
        float at = _aim.Angle(), half = Mathf.Pi / 2f * _ratio, r = Radius + 6f * _flare / FlareTime;
        DrawArc(Vector2.Zero, r, at - half, at + half, 24, new Color(full ? steel.Core : steel.Color, full ? 0.9f : 0.55f), full ? 3f : 2f);
        foreach (float end in new[] { at - half, at + half })
            DrawLine(Vector2.FromAngle(end) * (r - 5f), Vector2.FromAngle(end) * (r + 4f), new Color(steel.Core, full ? 0.95f : 0.7f), 2f);
    }
}
