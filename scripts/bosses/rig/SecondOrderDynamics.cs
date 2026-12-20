using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// A spring that follows a target with character (t3ssel8r's "second-order dynamics"):
/// <list type="bullet">
/// <item><b>f</b> frequency in Hz: how fast it reacts.</item>
/// <item><b>z</b> damping: 0 wobbles forever, &lt;1 overshoots, 1 settles without overshoot, &gt;1 lags.</item>
/// <item><b>r</b> initial response: 0 eases in, 1 follows at once, &gt;1 overshoots at the start,
///       &lt;0 first moves the wrong way (free anticipation).</item>
/// </list>
/// For continuous secondary motion only (sway, lag, recoil, squash). Fairness-critical timing
/// (windups, aim locks, strikes) comes from the attack data, never from a spring.
/// </summary>
public sealed class SecondOrderDynamics
{
    private readonly float _k1, _k2, _k3;
    private float _xp, _y, _yd;

    public float Value => _y;
    public float Velocity => _yd;

    public SecondOrderDynamics(float f, float z, float r, float start = 0f)
    {
        _k1 = z / (Mathf.Pi * f);
        _k2 = 1f / ((Mathf.Tau * f) * (Mathf.Tau * f));
        _k3 = r * z / (Mathf.Tau * f);
        _xp = start;
        _y = start;
        _yd = 0f;
    }

    /// <summary>Advances by <paramref name="dt"/> toward target <paramref name="x"/>; returns the new value.</summary>
    public float Update(float dt, float x)
    {
        if (dt <= 0f) return _y;
        float xd = (x - _xp) / dt;
        _xp = x;
        // Stable for any dt: clamp k2 so the integration can't blow up on a slow frame
        float k2 = Mathf.Max(_k2, Mathf.Max(dt * dt / 2f + dt * _k1 / 2f, dt * _k1));
        _y += dt * _yd;
        _yd += dt * (x + _k3 * xd - _y - _k1 * _yd) / k2;
        return _y;
    }

    /// <summary>Jumps to a value with no motion (e.g. after a teleport).</summary>
    public void Reset(float value)
    {
        _xp = value;
        _y = value;
        _yd = 0f;
    }
}

/// <summary><see cref="SecondOrderDynamics"/> for 2D positions.</summary>
public sealed class SecondOrderDynamics2
{
    private readonly SecondOrderDynamics _x, _y;

    public SecondOrderDynamics2(float f, float z, float r, Vector2 start = default)
    {
        _x = new SecondOrderDynamics(f, z, r, start.X);
        _y = new SecondOrderDynamics(f, z, r, start.Y);
    }

    public Vector2 Value => new(_x.Value, _y.Value);

    public Vector2 Update(float dt, Vector2 target) => new(_x.Update(dt, target.X), _y.Update(dt, target.Y));

    public void Reset(Vector2 value)
    {
        _x.Reset(value.X);
        _y.Reset(value.Y);
    }
}
