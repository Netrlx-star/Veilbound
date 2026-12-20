using Godot;
using Veilbound.Bosses.Rig;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Shadow Weaver's eight legs, drawn every frame behind its body (the body texture is drawn
/// without legs). <b>Planted feet:</b> each foot stays where it stands on the floor while the body
/// moves over it, and steps along a short arc (0.18 s) once the body has pulled it more than
/// <see cref="StepThreshold"/> from its rest spot, landing a little ahead in the direction of travel.
/// The legs move in a spider's tetrapod gait (L0 R1 L2 R3, then the other four): one group is in
/// the air at a time. Knees are solved by two-bone IK, bending the way the drawn leg does.
/// Poses for attack windups: Rear (front legs raised high) and Crouch (low, splayed).
/// Lives as a child of the boss Sprite2D, so it inherits the hit flash; it fades out with the
/// sprite's death dissolve. While the body is lifted (descending on its thread) the legs stay
/// tucked under it instead of reaching for the floor.
/// </summary>
public partial class WeaverPuppet : Node2D
{
    public enum Pose { Normal, Rear, Crouch }

    /// <summary>How far (px) the body can pull a planted foot before it steps.</summary>
    public const float StepThreshold = 9f;
    public const float StepTime = 0.18f;

    // Rest geometry in the 64x64 body texture's pixels (left side; the right side mirrors it)
    private static readonly int[] HipY = { 30, 33, 36, 39 };
    private static readonly int[] KneeX = { 12, 7, 6, 10 };
    private static readonly int[] KneeY = { 14, 20, 26, 33 };
    private static readonly int[] FootX = { 3, 1, 2, 6 };
    private static readonly int[] FootY = { 24, 34, 46, 56 };
    private const float HipX = 27f;

    private static readonly Color LegDark = new(0.16f, 0.09f, 0.26f);
    private static readonly Color LegLight = new(0.40f, 0.26f, 0.60f);
    private static readonly Color Claw = new(0.80f, 0.60f, 1.0f);

    /// <summary>Rim drawn around each leg segment (the boss's outline colour).</summary>
    public Color Rim { get; set; } = new(0.60f, 0.34f, 0.85f);

    private float _rear, _crouch;          // pose blends 0..1
    private Pose _pose = Pose.Normal;
    private float _poseTimer;
    private Vector2 _lastPhysics, _velocity;
    private bool _hasLast;

    // Legs 0-3 left, 4-7 right (same index order as the rest tables)
    private readonly float[] _femur = new float[8], _tibia = new float[8], _bend = new float[8];
    private LegGait _gait;
    private readonly Vector2[] _restGlobal = new Vector2[8];
    private int _overlapFrames, _slideFrames;
    private float _maxPull;
    private readonly Vector2[] _prevFoot = new Vector2[8];
    private readonly int[] _prevSteps = new int[8], _prevPlants = new int[8];
    private readonly bool[] _prevPlanted = new bool[8];

    /// <summary>Holds a pose for <paramref name="seconds"/>, then eases back to Normal.</summary>
    public void SetPose(Pose pose, float seconds)
    {
        _pose = pose;
        _poseTimer = seconds;
    }

    public override void _Ready()
    {
        var legs = new LegStepper[8];
        var groups = new int[8];
        for (int k = 0; k < 8; k++)
        {
            int i = k % 4;
            bool left = k < 4;
            Vector2 hip = Hip(i, left), knee = Local(KneeX[i], KneeY[i], left), foot = RestFoot(i, left, 0f);
            _femur[k] = hip.DistanceTo(knee);
            _tibia[k] = knee.DistanceTo(foot);
            // Bend the way the drawn leg bends: pick the side whose solution lands on the rest knee
            Vector2 a = TwoBoneIk.Solve(hip, foot, _femur[k], _tibia[k], 1f);
            Vector2 b = TwoBoneIk.Solve(hip, foot, _femur[k], _tibia[k], -1f);
            _bend[k] = a.DistanceTo(knee) <= b.DistanceTo(knee) ? 1f : -1f;
            legs[k] = new LegStepper(ToGlobal(foot)) { Threshold = StepThreshold, StepTime = StepTime };
            groups[k] = left == (i % 2 == 0) ? 0 : 1;   // tetrapod: L0 R1 L2 R3 together
        }
        _gait = new LegGait(legs, groups);
    }

    /// <summary>The body only moves on the physics tick, so its speed is measured there (a per-frame
    /// measurement would read 0 or a spike on fast monitors).</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_hasLast && delta > 0) _velocity = (GlobalPosition - _lastPhysics) / (float)delta;
        _lastPhysics = GlobalPosition;
        _hasLast = true;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Pose blends
        if (_poseTimer > 0f) { _poseTimer -= dt; if (_poseTimer <= 0f) _pose = Pose.Normal; }
        _rear = Mathf.MoveToward(_rear, _pose == Pose.Rear ? 1f : 0f, dt * 6f);
        _crouch = Mathf.MoveToward(_crouch, _pose == Pose.Crouch ? 1f : 0f, dt * 6f);

        // Legs stay attached to the body wherever it is drawn (e.g. descending on its thread)
        bool lifted = false;
        if (GetParent() is Sprite2D sprite)
        {
            Position = sprite.Offset;
            lifted = Mathf.Abs(sprite.Offset.Y) > 4f;
        }

        for (int k = 0; k < 8; k++) _restGlobal[k] = ToGlobal(RestFoot(k % 4, k < 4, _crouch));
        if (_gait != null)
        {
            if (lifted)
                for (int k = 0; k < 8; k++) _gait.Legs[k].Plant(_restGlobal[k]);   // tucked under the lifted body
            else
            {
                for (int k = 0; k < 8; k++)
                {
                    var l = _gait.Legs[k];
                    _prevPlanted[k] = !l.Stepping; _prevFoot[k] = l.Foot; _prevSteps[k] = l.Steps; _prevPlants[k] = l.Plants;
                }
                _gait.Update(_restGlobal, _velocity, dt);
                for (int k = 0; k < 8; k++)
                {
                    var l = _gait.Legs[k];
                    // A foot that stayed down (no step, no re-plant) must not have moved at all
                    if (_prevPlanted[k] && !l.Stepping && l.Steps == _prevSteps[k] && l.Plants == _prevPlants[k] &&
                        l.Foot.DistanceTo(_prevFoot[k]) > 0.001f) _slideFrames++;
                    _maxPull = Mathf.Max(_maxPull, l.Foot.DistanceTo(_restGlobal[k]));
                }
            }
            if (_gait.GroupsOverlap()) _overlapFrames++;
        }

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
        if (_gait == null) return;
        for (int k = 0; k < 8; k++) DrawLeg(k);
    }

    private void DrawLeg(int k)
    {
        int i = k % 4;
        bool left = k < 4;
        var leg = _gait.Legs[k];
        Vector2 hip = Hip(i, left);

        // The planted (or stepping) foot, lifted on its arc
        Vector2 foot = ToLocal(leg.Foot) + new Vector2(0f, -3f * leg.Lift);

        // Rear: the front pair rises high (a striking posture) whatever its feet were doing
        if (i < 2 && _rear > 0f)
        {
            Vector2 raised = RestFoot(i, left, 0f) + new Vector2(left ? -3f : 3f, -(16f - i * 6f));
            foot = foot.Lerp(raised, _rear);
        }

        foot = TwoBoneIk.Reach(hip, foot, _femur[k], _tibia[k]);
        Vector2 knee = TwoBoneIk.Solve(hip, foot, _femur[k], _tibia[k], _bend[k]);
        knee += new Vector2(0f, 3f * _crouch);   // crouch: knees drop a little

        // Rim first (4 px), then the leg (2 px), so each segment carries an outline like the body
        Segment(hip, knee, Rim, 4);
        Segment(knee, foot, Rim, 4);
        Segment(hip, knee, LegDark, 2);
        Segment(knee, foot, LegDark, 2);
        DrawRect(new Rect2(knee.Round(), new Vector2(2, 2)), LegLight);
        DrawRect(new Rect2(foot.Round(), new Vector2(1, 1)), Claw);
    }

    private static Vector2 Hip(int i, bool left) => Local(HipX, HipY[i], left);

    /// <summary>Where a foot rests relative to the body (crouch splays the feet outward).</summary>
    private static Vector2 RestFoot(int i, bool left, float crouch) => Local(FootX[i] - crouch * 2f, FootY[i], left);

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

    // ── Debug / test helpers ──

    /// <summary>Total steps taken by all feet.</summary>
    public int DebugSteps()
    {
        int n = 0;
        if (_gait != null) foreach (var l in _gait.Legs) n += l.Steps;
        return n;
    }

    /// <summary>Frames in which feet of both gait groups were in the air at once (should stay 0).</summary>
    public int DebugOverlapFrames() => _overlapFrames;

    /// <summary>World position of foot <paramref name="k"/> (0-3 left, 4-7 right).</summary>
    public Vector2 DebugFoot(int k) => _gait?.Legs[k].Foot ?? Vector2.Zero;

    /// <summary>Largest distance (px) between a drawn foot and its rest spot since the last reset (walking frames only).</summary>
    public float DebugMaxPull() => _maxPull;

    public void DebugResetPull() => _maxPull = 0f;

    /// <summary>Largest distance (px) between a drawn foot and its rest spot on this frame.</summary>
    public float DebugPullNow()
    {
        float worst = 0f;
        if (_gait != null)
            for (int k = 0; k < 8; k++) worst = Mathf.Max(worst, _gait.Legs[k].Foot.DistanceTo(_restGlobal[k]));
        return worst;
    }

    /// <summary>Frames in which a foot that stayed planted moved anyway (should stay 0).</summary>
    public int DebugSlideFrames() => _slideFrames;

    /// <summary>Teleports the gait detected, and feet the far-behind safety net had to re-plant.</summary>
    public int DebugTeleports() => _gait?.Teleports ?? 0;
    public int DebugSafetyPlants() => _gait?.SafetyPlants ?? 0;

    /// <summary>True while any foot is in the air.</summary>
    public bool DebugAnyStepping()
    {
        if (_gait != null) foreach (var l in _gait.Legs) if (l.Stepping) return true;
        return false;
    }
}
