using Godot;
using Veilbound.Bosses.Rig;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Shadow Weaver's rig: a child of the boss's Sprite2D (which holds only the hooded torso) that
/// draws the eight legs behind it, carries the abdomen as a sprite of its own on a loose spring
/// (f 2, z 0.3: it swings behind her and pulses while she lays eggs), lights the eye cluster and the
/// spinneret, trails a loose silk thread and hangs her from the ceiling (<see cref="Lift"/>).
/// It owns the torso's scale (<see cref="Squash"/>) and fades every part together (<see cref="Veil"/>),
/// through SelfModulate, so a status tint on the sprite can't bring her back into view.
/// <b>Planted feet:</b> each foot stays where it stands on the floor while the body
/// moves over it, and steps along a short arc (0.18 s) once the body has pulled it more than
/// <see cref="StepThreshold"/> from its rest spot, landing a little ahead in the direction of travel.
/// The legs move in a spider's tetrapod gait (L0 R1 L2 R3, then the other four): one group is in
/// the air at a time. Knees are solved by two-bone IK, bending the way the drawn leg does.
/// Poses for attack windups: Rear (front legs raised high), Crouch (low, splayed), Spin (the front
/// pairs weave in circles) and Hang (legs drawn in, dangling). While the body is lifted on its thread
/// the legs stay tucked under it instead of reaching for the floor. The boss only sets targets; attack
/// timing never depends on the springs.
/// </summary>
public partial class WeaverPuppet : Node2D
{
    public enum Pose { Normal, Rear, Crouch, Spin, Hang }

    /// <summary>Pose length for "until the next pose": moves run on the attack runner's clock, which Freeze slows down.</summary>
    public const float Hold = float.PositiveInfinity;
    /// <summary>How far above her the thread reaches (off the top of the screen).</summary>
    public const float ThreadTop = 760f;
    private static readonly Vector2 AbdomenPivot = new(0f, 14f);
    private static readonly Vector2 Spinneret = new(0f, 26f);
    private const int DragPoints = 12;

    /// <summary>Height (px) she hangs above the floor on her thread.</summary>
    public float Lift { get; set; }
    /// <summary>The thread to the ceiling is out.</summary>
    public bool OnThread { get; set; }
    /// <summary>Body scale the squash spring heads for (1,1 = rest).</summary>
    public Vector2 Squash { get; set; } = Vector2.One;
    /// <summary>0..1 how brightly the eyes burn.</summary>
    public float Eyes { get; set; }
    /// <summary>0..1 glow at the spinneret.</summary>
    public float SpinneretGlow { get; set; }
    /// <summary>0..1 how strongly the abdomen pulses (laying eggs).</summary>
    public float Pulse { get; set; }
    /// <summary>0 = solid, 1 = gone. The eyes are the last thing to fade.</summary>
    public float Veil { get; set; }
    /// <summary>Way the front legs weave in <see cref="Pose.Spin"/> (1 or -1).</summary>
    public float SpinDir { get; set; } = 1f;
    /// <summary>Colour laid over every part (she darkens toward rose as the phases pass).</summary>
    public Color Tint { get; set; } = Colors.White;

    public Pose CurrentPose => _pose;

    /// <summary>0 whole, 1 the abdomen has a crack, 2 it is open and torn silk hangs from it.</summary>
    public int Damage
    {
        get => _damage;
        set { _damage = value; if (_abdomen != null) _abdomen.Texture = Systems.AssetGenerator.WeaverAbdomenTexture(value, Moulted); }
    }
    private int _damage;
    private readonly VerletChain[] _torn = new VerletChain[3];
    private static Vector2 TornAt(int i) => new(-9f + i * 3f, 12f + i * 5f);   // along the crack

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

    /// <summary>In the colours of old bone. Set before it enters the scene.</summary>
    public bool Moulted { get; init; }
    private Color LegDark => Moulted ? new(0.46f, 0.43f, 0.45f) : new(0.16f, 0.09f, 0.26f);
    private Color LegLight => Moulted ? new(0.90f, 0.87f, 0.80f) : new(0.40f, 0.26f, 0.60f);
    private static readonly Color Claw = new(0.80f, 0.60f, 1.0f);

    /// <summary>Rim drawn around each leg segment (the boss's outline colour).</summary>
    public Color Rim { get; set; } = new(0.60f, 0.34f, 0.85f);

    private float _rear, _crouch, _spin, _hang;          // pose blends 0..1
    private float _time;
    private readonly SecondOrderDynamics2 _squash = new(3f, 0.45f, 0f, Vector2.One);
    private readonly SecondOrderDynamics2 _abdomenLag = new(2f, 0.3f, 0f, Vector2.Zero);
    private readonly SecondOrderDynamics _abdomenSwell = new(2f, 0.3f, 0f, 0f);
    private readonly SecondOrderDynamics _eyes = new(4f, 1f, 0f, 0f);
    private readonly SecondOrderDynamics _spinneret = new(4f, 1f, 0f, 0f);
    private Sprite2D _abdomen;
    private GlowFx _glow;
    private VerletChain _drag;
    private ShaderLook _look;
    private float _thread;                 // 0..1 the ceiling thread's opacity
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

        if (GetParent() is Sprite2D body)
        {
            _abdomen = new Sprite2D
            {
                Name = "Abdomen", Texture = Systems.AssetGenerator.WeaverAbdomenTexture(0, Moulted),
                TextureFilter = TextureFilterEnum.Nearest, UseParentMaterial = true, ShowBehindParent = true
            };
            body.CallDeferred(Node.MethodName.AddChild, _abdomen);   // after this node, so it covers the legs' roots
            _glow = new GlowFx { Name = "WeaverGlow", Puppet = this, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
            body.CallDeferred(Node.MethodName.AddChild, _glow);
        }
        for (int i = 0; i < _torn.Length; i++) _torn[i] = new VerletChain(ToGlobal(TornAt(i)), 6, 3.5f, Vector2.Down) { Gravity = new Vector2(-24f + 16f * i, 60f), Damping = 0.92f };
        _drag = new VerletChain(ToGlobal(Spinneret), DragPoints, 4f, Vector2.Down) { Gravity = new Vector2(0f, 30f), Damping = 0.93f };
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
        float dt = Mathf.Min((float)delta, 0.05f);
        _time += dt;

        // Pose blends
        if (_poseTimer > 0f) { _poseTimer -= dt; if (_poseTimer <= 0f) _pose = Pose.Normal; }
        _rear = Mathf.MoveToward(_rear, _pose == Pose.Rear ? 1f : 0f, dt * 6f);
        _crouch = Mathf.MoveToward(_crouch, _pose == Pose.Crouch ? 1f : 0f, dt * 6f);
        _spin = Mathf.MoveToward(_spin, _pose == Pose.Spin ? 1f : 0f, dt * 6f);
        _hang = Mathf.MoveToward(_hang, _pose == Pose.Hang ? 1f : 0f, dt * 6f);
        _thread = Mathf.MoveToward(_thread, OnThread ? 1f : 0f, dt * 5f);
        _eyes.Update(dt, Eyes);
        _spinneret.Update(dt, SpinneretGlow);

        // Legs stay attached to the body wherever it is drawn (e.g. descending on its thread)
        bool lifted = false;
        if (GetParent() is Sprite2D sprite)
        {
            sprite.Offset = new Vector2(0f, -Mathf.Round(Lift));
            Vector2 sq = _squash.Update(dt, Squash);
            sprite.Scale = new Vector2(Mathf.Clamp(sq.X, 0.5f, 1.6f), Mathf.Clamp(sq.Y, 0.5f, 1.6f));
            Position = sprite.Offset;
            lifted = Mathf.Abs(sprite.Offset.Y) > 4f;
            UpdateAbdomen(sprite, dt);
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

        // The loose thread she trails; put straight down again after a teleport
        Vector2 spinneret = ToGlobal(Spinneret + _abdomenLag.Value);
        if (_drag.Points[0].DistanceTo(spinneret) > 60f) _drag.Reset(spinneret, Vector2.Down);
        else _drag.Update(dt, spinneret);
        for (int i = 0; _damage >= 2 && i < _torn.Length; i++)
        {
            Vector2 at = ToGlobal(TornAt(i) + _abdomenLag.Value);
            if (_torn[i].Points[0].DistanceTo(at) > 60f) _torn[i].Reset(at, Vector2.Down);
            else _torn[i].Update(dt, at);
        }

        // The legs, thread and glow are drawn, not textured, so they copy what the body's shader is doing:
        // the hit flash and gold cue, and the death dissolve (the abdomen shares the shader itself)
        _look = ShaderLook.Of(GetParent() as CanvasItem);
        ShowVeil();
        if (_glow != null)
        {
            _glow.Position = Position;
            _glow.QueueRedraw();
        }

        QueueRedraw();
    }

    /// <summary>The abdomen lags behind the body on its spring and swells in beats while she lays.</summary>
    /// <summary>Puts <see cref="Veil"/> on every part of her picture; at once, because a beaten boss gets no more frames.</summary>
    public void ShowVeil()
    {
        var seen = new Color(Tint, 1f - Veil);
        if (GetParent() is Sprite2D body) body.SelfModulate = seen;
        if (_abdomen != null) _abdomen.SelfModulate = seen;
        float left = 1f - _look.Dissolve;
        SelfModulate = new Color(Tint, left * (1f - Veil));
        if (_glow != null) _glow.SelfModulate = new Color(1, 1, 1, left * Mathf.Clamp(2f - 2f * Veil, 0f, 1f));
    }

    private void UpdateAbdomen(Sprite2D body, float dt)
    {
        if (_abdomen == null) return;
        Vector2 lag = _abdomenLag.Update(dt, (-_velocity * 0.04f).LimitLength(5f));
        float beat = Pulse * Mathf.Max(0f, Mathf.Sin(_time * 14f)) * 0.22f;
        float s = Mathf.Clamp(1f + _abdomenSwell.Update(dt, beat + 0.02f * Mathf.Sin(_time * 2.4f)), 0.8f, 1.35f);
        _abdomen.Scale = new Vector2(s, s);
        _abdomen.Position = PixelSnap.Snap(body.Offset + lag + AbdomenPivot * (1f - s));   // it swells around its own middle
        _abdomen.FlipH = body.FlipH;
    }

    public override void _Draw()
    {
        if (_gait == null) return;
        DrawSilk();
        for (int k = 0; k < 8; k++) if (!_legGone[k]) DrawLeg(k);
    }

    private readonly bool[] _legGone = new bool[8];
    private bool AbdomenGone => _abdomen?.Visible == false;

    /// <summary>What comes off when she is beaten: her legs, and between them the abdomen.</summary>
    public System.Func<LoosePart[]>[] Parts()
    {
        if (_gait == null) return [];
        _look = default;
        QueueRedraw();
        LoosePart Leg(int k)
        {
            var (hip, knee, foot) = LegNow(k);
            _legGone[k] = true;
            QueueRedraw();
            return BossFinale.Drawn(this, knee, (hip, knee, Rim, 4), (knee, foot, Rim, 4), (hip, knee, LegDark, 2), (knee, foot, LegDark, 2));
        }
        return
        [
            () => [Leg(0)],
            () => [Leg(5)],
            () => [Leg(2), Leg(7)],
            () => { var part = BossFinale.Take(_abdomen); QueueRedraw(); _glow.QueueRedraw(); return [part]; },
            () => [Leg(4), Leg(1)],
            () => [Leg(3), Leg(6)],
        ];
    }

    private void DrawLeg(int k)
    {
        var (hip, knee, foot) = LegNow(k);

        // Rim first (4 px), then the leg (2 px), so each segment carries an outline like the body
        PixelSnap.Line(this, hip, knee, _look.Lit(Rim), 4);
        PixelSnap.Line(this, knee, foot, _look.Lit(Rim), 4);
        PixelSnap.Line(this, hip, knee, _look.Lit(LegDark), 2);
        PixelSnap.Line(this, knee, foot, _look.Lit(LegDark), 2);
        DrawRect(new Rect2(knee.Round(), new Vector2(2, 2)), _look.Lit(LegLight));
        DrawRect(new Rect2(foot.Round(), new Vector2(1, 1)), Claw);
    }

    /// <summary>All her legs as they stand now, for the skin she leaves.</summary>
    public (Vector2 Hip, Vector2 Knee, Vector2 Foot)[] LegsNow() => _gait == null ? [] : System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, 8), LegNow));

    /// <summary>Where a leg's joints are drawn in the current pose.</summary>
    private (Vector2 Hip, Vector2 Knee, Vector2 Foot) LegNow(int k)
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

        // Spin: the front two pairs weave in circles, each a quarter turn behind the last
        if (i < 2 && _spin > 0f)
        {
            float a = _time * 9f * SpinDir + k * Mathf.Pi / 2f;
            Vector2 weave = RestFoot(i, left, 0f) + new Vector2(left ? 5f : -5f, -12f + i * 4f) + Vector2.FromAngle(a) * 5f;
            foot = foot.Lerp(weave, _spin);
        }
        // Hang: legs drawn in under her, swaying
        if (_hang > 0f)
        {
            Vector2 dangling = Local(Mathf.Lerp(FootX[i], 20f, 0.55f), FootY[i] + 6f, left) + new Vector2(Mathf.Sin(_time * 2.6f + k) * 1.5f, 0f);
            foot = foot.Lerp(dangling, _hang);
        }

        foot = TwoBoneIk.Reach(hip, foot, _femur[k], _tibia[k]);
        Vector2 knee = TwoBoneIk.Solve(hip, foot, _femur[k], _tibia[k], _bend[k]);
        knee += new Vector2(0f, 3f * _crouch);   // crouch: knees drop a little
        return (hip, knee, foot);
    }

    /// <summary>The loose thread behind her, and the one that holds her to the ceiling.</summary>
    private void DrawSilk()
    {
        for (int i = 0; !AbdomenGone && i < DragPoints - 1; i++)
            DrawLine(ToLocal(_drag.Points[i]), ToLocal(_drag.Points[i + 1]), new Color(SilkFx.Silk, 0.55f * (1f - (float)i / DragPoints)), 1f);
        for (int k = 0; _damage >= 2 && !AbdomenGone && k < _torn.Length; k++)
            for (int i = 0; i < _torn[k].Points.Length - 1; i++)
                DrawLine(ToLocal(_torn[k].Points[i]), ToLocal(_torn[k].Points[i + 1]), new Color(SilkFx.Violet.Lerp(SilkFx.Silk, 0.6f), 0.8f - 0.12f * i), 2f);
        if (_thread <= 0f) return;
        // Taut from the ceiling to the top of her hood, with a slow sway in the middle
        Vector2 hood = new(0f, -24f);
        var prev = hood;
        for (int i = 1; i <= 12; i++)
        {
            float t = i / 12f;
            var p = hood + new Vector2(Mathf.Sin(t * Mathf.Pi) * Mathf.Sin(_time * 1.8f) * 4f, -ThreadTop * t);
            DrawLine(prev, p, new Color(SilkFx.Silk, 0.85f * _thread), 1.5f);
            prev = p;
        }
    }

    /// <summary>Eyes and spinneret, additive, in front of the torso.</summary>
    private sealed partial class GlowFx : Node2D
    {
        public WeaverPuppet Puppet;
        private static readonly Color Eye = new(0.40f, 0.95f, 1.0f), EyeHot = new(0.95f, 0.45f, 1.0f);
        // Eye cluster of the 64x64 art: x, y, hot
        private static readonly (int X, int Y, bool Hot)[] Cluster =
            { (28, 20, false), (35, 20, false), (30, 19, true), (33, 19, true), (29, 22, false), (34, 22, false), (31, 21, false), (32, 21, false) };

        public override void _Draw()
        {
            if (Puppet == null) return;
            float e = Puppet.EyesNow;
            if (e > 0.02f)
            {
                foreach (var (x, y, hot) in Cluster)
                {
                    var c = hot ? EyeHot : Eye;
                    var at = new Vector2(x - 32, y - 32);
                    DrawRect(new Rect2(at - Vector2.One, new Vector2(3, 3)), new Color(c, 0.45f * e));
                    DrawRect(new Rect2(at, Vector2.One), new Color(1f, 1f, 1f, 0.9f * e));
                }
                DrawRect(new Rect2(-8, -17, 16, 10), new Color(EyeHot, 0.16f * e));
            }
            float s = Puppet.SpinneretNow;
            if (s > 0.02f && !Puppet.AbdomenGone)
            {
                Vector2 at = (Spinneret + Puppet._abdomenLag.Value).Round();
                DrawRect(new Rect2(at - new Vector2(7, 5), new Vector2(14, 10)), new Color(SilkFx.Violet, 0.22f * s));
                DrawRect(new Rect2(at - new Vector2(3, 3), new Vector2(6, 6)), new Color(SilkFx.Silk, 0.6f * s));
            }
        }
    }

    /// <summary>Eye and spinneret brightness right now (0..1).</summary>
    public float EyesNow => Mathf.Clamp(_eyes.Value, 0f, 1f);
    public float SpinneretNow => Mathf.Clamp(_spinneret.Value, 0f, 1f);
    /// <summary>How far the abdomen swings from its place right now (px).</summary>
    public float AbdomenLag => _abdomenLag.Value.Length();
    /// <summary>The abdomen's size now (1 = rest).</summary>
    public float AbdomenScale => _abdomen?.Scale.X ?? 1f;

    private static Vector2 Hip(int i, bool left) => Local(HipX, HipY[i], left);

    /// <summary>Where a foot rests relative to the body (crouch splays the feet outward).</summary>
    private static Vector2 RestFoot(int i, bool left, float crouch) => Local(FootX[i] - crouch * 2f, FootY[i], left);

    private static Vector2 Local(float x, float y, bool left)
    {
        if (!left) x = 63f - x;      // mirror (the right hip sits at 36 = 63 - 27)
        return new Vector2(x - 32f, y - 32f);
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
