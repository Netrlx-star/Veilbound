using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// A rope of points (silk thread, cape, ribbon) simulated with Verlet integration and distance
/// constraints. Point 0 is pinned to an anchor that the owner moves; the rest swing, fall and
/// trail behind with follow-through. Positions are in whatever space the owner uses.
/// </summary>
public sealed class VerletChain
{
    public Vector2[] Points { get; }
    private readonly Vector2[] _previous;
    private float _lastDt;
    public float SegmentLength { get; }
    public Vector2 Gravity { get; set; } = new(0f, 300f);
    /// <summary>Velocity kept per 1/60 s (1 = no air drag); scaled to the real frame time.</summary>
    public float Damping { get; set; } = 0.98f;
    public int Iterations { get; set; } = 8;

    public VerletChain(Vector2 anchor, int points, float segmentLength, Vector2 direction = default)
    {
        Points = new Vector2[Mathf.Max(2, points)];
        _previous = new Vector2[Points.Length];
        SegmentLength = segmentLength;
        Vector2 dir = direction == Vector2.Zero ? Vector2.Down : direction.Normalized();
        for (int i = 0; i < Points.Length; i++)
            Points[i] = _previous[i] = anchor + dir * segmentLength * i;
    }

    /// <summary>
    /// One step: move the anchor, integrate, then pull every segment back to its length. Time-corrected
    /// Verlet, so drag and swing look the same at any frame rate; a frame hitch is capped at 1/20 s.
    /// </summary>
    public void Update(float dt, Vector2 anchor)
    {
        if (dt <= 0f) return;
        dt = Mathf.Min(dt, 0.05f);
        float ratio = _lastDt > 0f ? dt / _lastDt : 1f;
        float keep = Mathf.Pow(Damping, dt * 60f);
        _lastDt = dt;
        Points[0] = anchor;
        _previous[0] = anchor;
        for (int i = 1; i < Points.Length; i++)
        {
            Vector2 velocity = (Points[i] - _previous[i]) * ratio * keep;
            _previous[i] = Points[i];
            Points[i] += velocity + Gravity * dt * dt;
        }
        for (int it = 0; it < Iterations; it++)
        {
            Points[0] = anchor;
            for (int i = 0; i < Points.Length - 1; i++)
            {
                Vector2 delta = Points[i + 1] - Points[i];
                float d = delta.Length();
                if (d < 1e-6f) continue;
                Vector2 fix = delta * ((d - SegmentLength) / d);
                if (i == 0) Points[i + 1] -= fix;            // the anchor never moves
                else { Points[i] += fix * 0.5f; Points[i + 1] -= fix * 0.5f; }
            }
        }
        // Final follow-the-leader pass: a thread never stretches, even when the anchor jerks hard
        // (it may still go slack)
        for (int i = 1; i < Points.Length; i++)
        {
            Vector2 delta = Points[i] - Points[i - 1];
            float d = delta.Length();
            if (d > SegmentLength) Points[i] = Points[i - 1] + delta * (SegmentLength / d);
        }
    }

    /// <summary>Puts the whole chain at rest hanging from <paramref name="anchor"/> (after a teleport).</summary>
    public void Reset(Vector2 anchor, Vector2 direction = default)
    {
        Vector2 dir = direction == Vector2.Zero ? Vector2.Down : direction.Normalized();
        for (int i = 0; i < Points.Length; i++)
            Points[i] = _previous[i] = anchor + dir * SegmentLength * i;
        _lastDt = 0f;
    }

    /// <summary>The most any link is stretched past its length, relative (0 = never stretched), for tests.</summary>
    public float MaxStretch()
    {
        float worst = 0f;
        for (int i = 0; i < Points.Length - 1; i++)
            worst = Mathf.Max(worst, ((Points[i + 1] - Points[i]).Length() - SegmentLength) / SegmentLength);
        return worst;
    }
}
