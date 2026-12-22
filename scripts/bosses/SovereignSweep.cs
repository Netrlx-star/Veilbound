using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Visual for the Veil Sovereign's blade sweep: a red cone that fills up as a warning,
/// then a bright gold slash flash when the blade strikes. Purely visual; the boss does the hit check.
/// </summary>
public partial class SovereignSweep : Node2D
{
    public float Radius { get; set; } = 170.0f;
    public float HalfAngle { get; set; } = Mathf.DegToRad(75.0f);
    public float AimAngle { get; set; } = 0.0f;
    /// <summary>0..1 how full the warning is. The boss sets it, so the cone slows down with the attack.</summary>
    public float Progress { get; set; }

    private double _age = 0.0;
    private bool _struck = false;
    private double _strikeAge = 0.0;
    private const double FlashTime = 0.25;

    public override void _Ready()
    {
        ZIndex = -1;
        Material = Systems.RoomLighting.Unlit;
    }

    /// <summary>Switches from the warning to the strike flash.</summary>
    public void Strike()
    {
        _struck = true;
        _strikeAge = 0.0;
        ZIndex = 4;
    }

    /// <summary>Removes the warning without striking (boss was parried).</summary>
    public void Cancel()
    {
        QueueFree();
    }

    public override void _Process(double delta)
    {
        _age += delta;
        if (_struck)
        {
            _strikeAge += delta;
            if (_strikeAge >= FlashTime)
            {
                QueueFree();
                return;
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        const int steps = 24;
        var pts = new Vector2[steps + 2];
        pts[0] = Vector2.Zero;
        float start = AimAngle - HalfAngle;

        if (!_struck)
        {
            float fill = Mathf.Clamp(Progress, 0f, 1f);
            float pulse = 0.5f + 0.5f * Mathf.Sin((float)_age * 18.0f);

            // Outer warning cone
            for (int i = 0; i <= steps; i++)
            {
                float a = start + 2.0f * HalfAngle * i / steps;
                pts[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius;
            }
            DrawColoredPolygon(pts, new Color(0.9f, 0.1f, 0.15f, 0.14f + 0.06f * pulse));
            DrawPolyline(pts[1..], new Color(1.0f, 0.3f, 0.3f, 0.65f), 2.0f);

            // Inner fill grows to the edge right before the strike
            var inner = new Vector2[steps + 2];
            inner[0] = Vector2.Zero;
            for (int i = 0; i <= steps; i++)
            {
                float a = start + 2.0f * HalfAngle * i / steps;
                inner[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius * fill;
            }
            DrawColoredPolygon(inner, new Color(1.0f, 0.2f, 0.2f, 0.22f));
            return;
        }

        // Strike flash: bright gold arc band that fades out
        float alpha = 1.0f - (float)(_strikeAge / FlashTime);
        float glow = alpha * Systems.SettingsManager.FlashStrength;
        float rim = Mathf.Lerp(0.35f * alpha, alpha, Systems.SettingsManager.FlashStrength);   // stays, faintly: it shows the reach
        for (int i = 0; i < steps; i++)
        {
            float a0 = start + 2.0f * HalfAngle * i / steps;
            float a1 = start + 2.0f * HalfAngle * (i + 1) / steps;
            var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
            var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
            var band = new[] { d0 * Radius * 0.45f, d0 * Radius, d1 * Radius, d1 * Radius * 0.45f };
            DrawColoredPolygon(band, new Color(1.0f, 0.85f, 0.35f, 0.55f * glow));
            DrawLine(d0 * Radius * 0.97f, d1 * Radius * 0.97f, new Color(1.0f, 1.0f, 0.9f, rim), 3.0f);
        }
    }
}
