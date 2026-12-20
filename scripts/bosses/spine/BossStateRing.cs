using Godot;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// A ring under a spine boss that shows its punishable states: a pulsing cyan ring while Exposed
/// (+25% damage) and a bright, wide double ring while Broken (+50%). Drawn as its own node so it
/// never touches the boss sprite's modulate, which status effects (Freeze, Burn…) use for tints.
/// </summary>
public partial class BossStateRing : Node2D
{
    public enum Mode { None, Exposed, Broken }

    private static readonly Color ExposedColor = new(0.45f, 0.95f, 1.0f);
    private static readonly Color BrokenColor = new(0.85f, 1.0f, 1.0f);

    public float Radius { get; set; } = 34f;
    private Mode _mode = Mode.None;
    private float _t;

    public override void _Ready()
    {
        Name = "BossStateRing";
        ZIndex = 2;
        Visible = false;
    }

    public void Show(Mode mode)
    {
        if (mode == _mode) return;
        _mode = mode;
        Visible = mode != Mode.None;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_mode == Mode.None) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(_t * (_mode == Mode.Broken ? 16f : 9f));
        if (_mode == Mode.Exposed)
        {
            DrawArc(new Vector2(0, 6), Radius, 0f, Mathf.Tau, 40, new Color(ExposedColor, 0.45f + 0.45f * pulse), 2f + pulse);
        }
        else
        {
            DrawArc(new Vector2(0, 6), Radius + 4f, 0f, Mathf.Tau, 44, new Color(BrokenColor, 0.55f + 0.4f * pulse), 3f);
            DrawArc(new Vector2(0, 6), Radius - 4f, 0f, Mathf.Tau, 40, new Color(ExposedColor, 0.4f + 0.4f * pulse), 2f);
        }
    }
}
