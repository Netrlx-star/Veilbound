using Godot;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Shadow Weaver's eight legs, drawn every frame behind its body (the body texture is drawn
/// without legs). A tetrapod spider gait: legs L1 R2 L3 R4 step together, then the other four;
/// each foot swings forward lifted and plants back, knees bending as it lifts. The gait speeds up
/// with the boss's movement and settles to a slow twitch when it stands still.
/// Poses for attack windups: Rear (front legs raised high) and Crouch (low, splayed).
/// Lives as a child of the boss Sprite2D, so it inherits the hit flash; it fades out with the
/// sprite's death dissolve.
/// </summary>
public partial class WeaverPuppet : Node2D
{
    public enum Pose { Normal, Rear, Crouch }

    // Rest geometry in the 64x64 body texture's pixels (left side; the right side mirrors it)
    private static readonly int[] HipY = { 30, 33, 36, 39 };
    private static readonly int[] KneeX = { 12, 7, 6, 10 };
    private static readonly int[] KneeY = { 14, 20, 26, 33 };
    private static readonly int[] FootX = { 3, 1, 2, 6 };
    private static readonly int[] FootY = { 24, 34, 46, 56 };

    private static readonly Color LegDark = new(0.16f, 0.09f, 0.26f);
    private static readonly Color LegLight = new(0.40f, 0.26f, 0.60f);
    private static readonly Color Claw = new(0.80f, 0.60f, 1.0f);

    /// <summary>Rim drawn around each leg segment (the boss's outline colour).</summary>
    public Color Rim { get; set; } = new(0.60f, 0.34f, 0.85f);

    private float _phase;
    private float _amp = 0.25f;
    private float _rear, _crouch;          // pose blends 0..1
    private Pose _pose = Pose.Normal;
    private float _poseTimer;
    private Vector2 _lastGlobal;
    private bool _hasLast;

    /// <summary>Holds a pose for <paramref name="seconds"/>, then eases back to Normal.</summary>
    public void SetPose(Pose pose, float seconds)
    {
        _pose = pose;
        _poseTimer = seconds;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Gait speed from how fast the boss is actually moving
        float speed = 0f;
        if (_hasLast && dt > 0f) speed = (GlobalPosition - _lastGlobal).Length() / dt;
        _lastGlobal = GlobalPosition; _hasLast = true;
        float moving = Mathf.Clamp(speed / 160f, 0f, 1f);
        _amp = Mathf.MoveToward(_amp, Mathf.Lerp(0.25f, 1f, moving), dt * 4f);
        _phase += dt * Mathf.Lerp(1.6f, 15f, moving);

        // Pose blends
        if (_poseTimer > 0f) { _poseTimer -= dt; if (_poseTimer <= 0f) _pose = Pose.Normal; }
        _rear = Mathf.MoveToward(_rear, _pose == Pose.Rear ? 1f : 0f, dt * 6f);
        _crouch = Mathf.MoveToward(_crouch, _pose == Pose.Crouch ? 1f : 0f, dt * 6f);

        // Legs stay attached to the body wherever it is drawn (e.g. descending on its thread)
        if (GetParent() is Sprite2D sprite) Position = sprite.Offset;

        // Fade out together with the body's death dissolve
        if (GetParent() is CanvasItem body && body.Material is ShaderMaterial mat &&
            mat.GetShaderParameter("dissolve").VariantType == Variant.Type.Float)
        {
            float d = (float)mat.GetShaderParameter("dissolve");
            Modulate = new Color(1, 1, 1, 1f - d);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        for (int i = 0; i < 4; i++)
        {
            DrawLeg(i, left: true);
            DrawLeg(i, left: false);
        }
    }

    private void DrawLeg(int i, bool left)
    {
        // Tetrapod gait: L0 R1 L2 R3 in one group, the other four half a cycle later
        bool groupA = left == (i % 2 == 0);
        float phase = _phase + (groupA ? 0f : Mathf.Pi);
        float stride = Mathf.Sin(phase) * 3f * _amp;
        float lift = Mathf.Max(0f, Mathf.Cos(phase)) * _amp;

        // Texture pixels -> local (sprite is centred on its 64x64 texture)
        float hipX = 27f, kneeX = KneeX[i], footX = FootX[i];
        float hipY = HipY[i], kneeY = KneeY[i] - lift * 3f, footY = FootY[i] + stride - lift;
        footX += lift * 1.5f;

        // Rear: the front pair rises high (a striking posture), the rest splay a little
        if (i < 2)
        {
            kneeY -= _rear * (10f - i * 4f);
            footY -= _rear * (16f - i * 6f);
            footX -= _rear * 3f;
        }
        else footX -= _rear * 1.5f;

        // Crouch: knees drop, feet splay outwards
        kneeY += _crouch * 3f;
        footX -= _crouch * 2f;

        Vector2 hip = Local(hipX, hipY, left), knee = Local(kneeX, kneeY, left), foot = Local(footX, footY, left);

        // Rim first (4 px), then the leg (2 px), so each segment carries an outline like the body
        Segment(hip, knee, Rim, 4);
        Segment(knee, foot, Rim, 4);
        Segment(hip, knee, LegDark, 2);
        Segment(knee, foot, LegDark, 2);
        DrawRect(new Rect2(knee.Round(), new Vector2(2, 2)), LegLight);
        DrawRect(new Rect2(foot.Round(), new Vector2(1, 1)), Claw);
    }

    private static Vector2 Local(float x, float y, bool left)
    {
        if (!left) x = 63f - x;      // mirror (the right hip sits at 36 = 63 - 27)
        return new Vector2(x - 32f, y - 32f);
    }

    /// <summary>A thick pixel line made of square blocks (like the generator's Line()).</summary>
    private void Segment(Vector2 a, Vector2 b, Color c, int thickness)
    {
        a = a.Round(); b = b.Round();
        int steps = (int)Mathf.Max(Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y));
        var size = new Vector2(thickness, thickness);
        var off = new Vector2((thickness - 2) / 2f, (thickness - 2) / 2f);
        for (int s = 0; s <= steps; s++)
        {
            float t = steps == 0 ? 0f : (float)s / steps;
            DrawRect(new Rect2(a.Lerp(b, t).Round() - off, size), c);
        }
    }
}
