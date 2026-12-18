using Godot;

namespace Veilbound.Player;

/// <summary>
/// Tiny dodge-dash cooldown bar drawn under the player's feet.
/// Shows only while recharging, then gives a short bright flash when the dash is ready again.
/// </summary>
public partial class DashMeter : Node2D
{
    private const float BarWidth = 30.0f;
    private const float BarHeight = 4.0f;

    private static readonly Color BackColor = new(0.05f, 0.06f, 0.10f, 0.75f);
    private static readonly Color FillColor = new(0.45f, 0.82f, 1.0f, 0.95f);
    private static readonly Color ReadyColor = new(0.85f, 0.97f, 1.0f, 1.0f);

    private float _ratio = 1.0f;
    private float _flash = 0.0f;

    public override void _Ready()
    {
        ZIndex = 5;
        Visible = false;
    }

    public void SetRatio(float ratio)
    {
        ratio = Mathf.Clamp(ratio, 0.0f, 1.0f);
        if (Mathf.IsEqualApprox(ratio, _ratio)) return;
        _ratio = ratio;
        Visible = _ratio < 1.0f || _flash > 0.0f;
        QueueRedraw();
    }

    public void FlashReady()
    {
        _flash = 1.0f;
        Visible = true;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_flash <= 0.0f) return;

        _flash = Mathf.Max(0.0f, _flash - (float)delta * 3.5f);
        if (_flash <= 0.0f && _ratio >= 1.0f) Visible = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var origin = new Vector2(-BarWidth / 2.0f, 0.0f);
        DrawRect(new Rect2(origin - Vector2.One, new Vector2(BarWidth + 2.0f, BarHeight + 2.0f)), BackColor);

        if (_flash > 0.0f && _ratio >= 1.0f)
        {
            var c = ReadyColor;
            c.A = _flash;
            DrawRect(new Rect2(origin, new Vector2(BarWidth, BarHeight)), c);
            return;
        }

        DrawRect(new Rect2(origin, new Vector2(BarWidth * _ratio, BarHeight)), FillColor);
    }
}
