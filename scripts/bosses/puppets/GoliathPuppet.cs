using Godot;
using Veilbound.Bosses.Rig;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Veil Goliath's rig. The body sprite is drawn without forearms or fists; this node, a child of
/// that Sprite2D, adds them and owns every transform of the body, so motions compose instead of
/// overwriting each other:
/// <list type="bullet">
/// <item><b>Body</b>: squash and stretch from a second-order spring (f 2.5, z 0.4, r −0.3: it first
///       moves the wrong way, which reads as anticipation), times a separate hit-react spring, with the
///       feet kept on the floor; <see cref="Height"/> lifts it for leaps.</item>
/// <item><b>Arms</b>: two-bone IK from each shoulder to its fist, drawn as rimmed stone segments on the
///       art's 2 px grid, bending outward. Each fist is a sprite cut from the boss art that follows its
///       pose target through a spring (follow-through). Arms stretch up to half their length on a big
///       swing and the fist stops there, so a fist never leaves its arm. The arms flash with the body
///       (hits, the gold parry cue) and pass in front of the torso when the fists do.</item>
/// <item><b>Jaw</b>: a maw that opens in three steps (0, 2, 4 px) with the throat glowing inside.</item>
/// <item><b>Furnace</b>: the chest cracks glow brighter (additive) as the Goliath charges a move.</item>
/// </list>
/// The boss only sets targets (<see cref="SetPose"/>, <see cref="Squash"/>, <see cref="Height"/>,
/// <see cref="Jaw"/>, <see cref="Furnace"/>); attack timing never depends on these springs.
/// </summary>
public partial class GoliathPuppet : Node2D
{
    public enum Pose { Normal, Crouch, Raise, Slam, SweepRear, SweepStrike, ChestSlam, Reel, Kneel }

    // Art pixel (ax, ay) of the 32x32 art -> sprite-local pixels (the 64x64 texture is centred)
    private static Vector2 L(float ax, float ay) => new(ax * 2f - 32f, ay * 2f - 32f);

    public static readonly Vector2 ShoulderLeft = L(2, 14), ShoulderRight = L(30, 14);
    public static readonly Vector2 FistRestLeft = L(3, 24), FistRestRight = L(29, 24);
    public const float UpperArm = 9f, Forearm = 9f;
    /// <summary>How far a hard swing may stretch an arm.</summary>
    public const float MaxStretch = 1.5f;
    /// <summary>Pose length for "until the next pose": moves run on the attack runner's clock, which Freeze slows down.</summary>
    public const float Hold = float.PositiveInfinity;
    /// <summary>Sprite-local y of the feet (squash keeps them on the floor).</summary>
    public const float FeetY = 30f;
    private const float FistHalf = 5f;   // fist centre to wrist

    /// <summary>Lift of the body above the floor in pixels (leaps).</summary>
    public float Height { get; set; }
    /// <summary>Body scale the squash spring heads for (1,1 = rest).</summary>
    public Vector2 Squash { get; set; } = Vector2.One;
    /// <summary>0..1 how far the jaw is open (shown in 3 steps).</summary>
    public float Jaw { get; set; }
    /// <summary>0..1 brightness the furnace glow heads for.</summary>
    public float Furnace { get; set; }
    /// <summary>Furnace glow kept as a floor (phase 2 burns hotter).</summary>
    public float FurnaceBase { get; set; }
    /// <summary>Direction of the sweeping fist (sprite-local; set with <see cref="Pose.SweepRear"/>/<see cref="Pose.SweepStrike"/>).</summary>
    public Vector2 AimDir { get; set; } = Vector2.Right;
    /// <summary>How fast the body walks (px/s), for arm swing.</summary>
    public float WalkSpeed { get; set; }
    /// <summary>Rim drawn around the arms (the boss's outline colour, as the body's shader draws it).</summary>
    public Color Rim { get; set; } = new(0.85f, 0.32f, 0.19f);

    /// <summary>His fire is out: blue-grey stone and ash-white cracks. Set before it enters the scene.</summary>
    public bool Quenched { get; init; }
    public Texture2D Look(Texture2D known) => Quenched ? Systems.AssetGenerator.QuenchedStone(known) : known;

    public Pose CurrentPose => _pose;

    /// <summary>A shoulder plate is gone (from the second phase on).</summary>
    public bool Worn
    {
        get => _worn;
        set
        {
            _worn = value;
            if (GetParent() is Sprite2D body) body.Texture = Look(value ? Systems.AssetGenerator.GoliathWornBodyTexture : Systems.AssetGenerator.GoliathBodyTexture);
        }
    }
    private bool _worn;

    private Pose _pose = Pose.Normal;
    private float _poseTimer;
    private float _time;
    private readonly SecondOrderDynamics2 _squash = new(2.5f, 0.4f, -0.3f, Vector2.One);
    private readonly SecondOrderDynamics _hit = new(6f, 0.3f, 1f, 1f);
    private readonly SecondOrderDynamics2 _fistL = new(4f, 0.55f, 1.2f, FistRestLeft);
    private readonly SecondOrderDynamics2 _fistR = new(4f, 0.55f, 1.2f, FistRestRight);
    private readonly SecondOrderDynamics _furnace = new(3f, 1f, 0f, 0f);
    private float _bendL = -1f, _bendR = 1f;
    private Vector2 _fistAtL = FistRestLeft, _fistAtR = FistRestRight;   // spring value, held within the arm's reach
    private ShaderLook _look;
    private Sprite2D _fistSpriteL, _fistSpriteR;
    private FaceFx _face;
    private GlowFx _glow;

    /// <summary>Holds a pose for <paramref name="seconds"/>, then eases back to Normal.</summary>
    public void SetPose(Pose pose, float seconds)
    {
        _pose = pose;
        _poseTimer = seconds;
    }

    /// <summary>A hit: the body pops (squashed) and springs back, never touching the attack's squash.</summary>
    public void HitReact(float strength = 0.12f) => _hit.Reset(1f - strength);

    public override void _Ready()
    {
        Name = "GoliathPuppet";
        ShowBehindParent = true;   // the arms hang behind the torso's edge (see _Process); fists and face go in front
        // Bend each elbow away from the body
        foreach (bool left in new[] { true, false })
        {
            Vector2 sh = left ? ShoulderLeft : ShoulderRight, wrist = (left ? FistRestLeft : FistRestRight) + new Vector2(0, -FistHalf);
            Vector2 a = TwoBoneIk.Solve(sh, wrist, UpperArm, Forearm, 1f), b = TwoBoneIk.Solve(sh, wrist, UpperArm, Forearm, -1f);
            float outward = left ? -1f : 1f;
            float bend = a.X * outward >= b.X * outward ? 1f : -1f;
            if (left) _bendL = bend; else _bendR = bend;
        }
        if (GetParent() is Sprite2D body)
        {
            _fistSpriteL = MakeFist(body, Look(Systems.AssetGenerator.GoliathFistLeftTexture), "FistLeft");
            _fistSpriteR = MakeFist(body, Look(Systems.AssetGenerator.GoliathFistRightTexture), "FistRight");
            _face = new FaceFx { Name = "GoliathFace", Puppet = this };
            body.AddChild(_face);
            _glow = new GlowFx { Name = "GoliathGlow", Puppet = this, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
            body.AddChild(_glow);
        }
    }

    private static Sprite2D MakeFist(Sprite2D body, Texture2D tex, string name)
    {
        var s = new Sprite2D { Name = name, Texture = tex, TextureFilter = TextureFilterEnum.Nearest, UseParentMaterial = true };
        body.CallDeferred(Node.MethodName.AddChild, s);
        return s;
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.05f);
        _time += dt;
        if (_poseTimer > 0f) { _poseTimer -= dt; if (_poseTimer <= 0f) _pose = Pose.Normal; }

        // Body: squash spring × hit spring, feet kept on the floor, lifted by Height
        Vector2 sq = _squash.Update(dt, Squash);
        float hit = _hit.Update(dt, 1f);
        var scale = new Vector2(sq.X * (2f - hit), sq.Y * hit);
        scale = new Vector2(Mathf.Clamp(scale.X, 0.5f, 1.8f), Mathf.Clamp(scale.Y, 0.5f, 1.8f));
        if (GetParent() is Sprite2D body)
        {
            body.Scale = scale;
            body.Position = PixelSnap.Snap(new Vector2(0f, (1f - scale.Y) * FeetY - Height));
        }

        // Fists follow their pose targets through springs
        var (tl, tr) = PoseTargets();
        // A blow lands faster than the arms swing otherwise: the fist is there when it hurts
        float quick = _pose is Pose.Slam or Pose.ChestSlam or Pose.SweepStrike ? 1.6f : 1f;
        _fistAtL = HeldFist(ShoulderLeft, _fistL.Update(dt * quick, tl));
        _fistAtR = HeldFist(ShoulderRight, _fistR.Update(dt * quick, tr));
        if (_fistSpriteL != null) _fistSpriteL.Position = PixelSnap.Snap(_fistAtL);
        if (_fistSpriteR != null) _fistSpriteR.Position = PixelSnap.Snap(_fistAtR);
        // Fists on the chest: the arms cross in front of the torso, else they would vanish behind it
        ShowBehindParent = _fistAtL.X < -ChestEdge && _fistAtR.X > ChestEdge;

        _furnace.Update(dt, Mathf.Max(Furnace, FurnaceBase));

        // The arms, maw and glow are drawn, not textured, so they copy what the body's shader is doing:
        // the hit flash and gold parry cue, and the death dissolve (the fists share the shader itself)
        _look = ShaderLook.Of(GetParent() as CanvasItem);
        Modulate = new Color(1, 1, 1, 1f - _look.Dissolve);
        if (_face != null) _face.Modulate = Modulate;
        if (_glow != null) _glow.Modulate = Modulate;

        QueueRedraw();
        _face?.QueueRedraw();
        _glow?.QueueRedraw();
    }

    /// <summary>A part's colour under the body's current flash.</summary>
    private Color Lit(Color c) => _look.Lit(c);

    /// <summary>Fists nearer to the middle than this (sprite-local px) are on the chest.</summary>
    private const float ChestEdge = 17f;

    /// <summary>The arm for a fist at <paramref name="fist"/>: its wrist and segment lengths, stretched up to <see cref="MaxStretch"/>.</summary>
    private static (Vector2 Wrist, float Upper, float Lower) Arm(Vector2 shoulder, Vector2 fist)
    {
        Vector2 wrist = fist - new Vector2(0, FistHalf);
        float stretch = Mathf.Clamp(shoulder.DistanceTo(wrist) / (UpperArm + Forearm), 1f, MaxStretch);
        float upper = UpperArm * stretch, lower = Forearm * stretch;
        return (TwoBoneIk.Reach(shoulder, wrist, upper, lower), upper, lower);
    }

    /// <summary>The fist position nearest to <paramref name="fist"/> that its arm can hold.</summary>
    private static Vector2 HeldFist(Vector2 shoulder, Vector2 fist) => Arm(shoulder, fist).Wrist + new Vector2(0, FistHalf);

    /// <summary>Where each fist heads in the current pose (sprite-local).</summary>
    private (Vector2 Left, Vector2 Right) PoseTargets()
    {
        Vector2 l = FistRestLeft, r = FistRestRight;
        switch (_pose)
        {
            case Pose.Normal:
            {
                // Idle breathing, plus an arm swing while walking
                float swing = Mathf.Sin(_time * 6f) * Mathf.Clamp(WalkSpeed / 40f, 0f, 1f) * 3f;
                float breathe = Mathf.Sin(_time * 2.2f) * 1f;
                l += new Vector2(0, breathe + swing);
                r += new Vector2(0, breathe - swing);
                break;
            }
            case Pose.Crouch:   l += new Vector2(-5, 6); r += new Vector2(5, 6); break;
            case Pose.Raise:    l = L(6, 6); r = L(26, 6); break;
            case Pose.Slam:     l += new Vector2(-8, 10); r += new Vector2(8, 10); break;
            case Pose.ChestSlam: l = L(9.5f, 17); r = L(22.5f, 17); break;   // near enough for the elbows to bend
            case Pose.Reel:     l += new Vector2(-8, -10); r += new Vector2(8, -12); break;
            case Pose.Kneel:    l += new Vector2(-3, 12); r += new Vector2(3, 12); break;
            case Pose.SweepRear:
            {
                // The fist on the aim side rears back and up
                bool rightSide = AimDir.X >= 0f;
                Vector2 back = new Vector2(rightSide ? 8f : -8f, -14f);
                if (rightSide) r += back; else l += back;
                break;
            }
            case Pose.SweepStrike:
            {
                bool rightSide = AimDir.X >= 0f;
                Vector2 sh = rightSide ? ShoulderRight : ShoulderLeft;
                Vector2 thrown = sh + AimDir.Normalized() * (UpperArm + Forearm + FistHalf);
                if (rightSide) r = thrown; else l = thrown;
                break;
            }
        }
        return (l, r);
    }

    public override void _Draw()
    {
        if (_fistSpriteL?.Visible != false) DrawArm(ShoulderLeft, _fistAtL, _bendL);
        if (_fistSpriteR?.Visible != false) DrawArm(ShoulderRight, _fistAtR, _bendR);
    }

    /// <summary>What comes off when it is beaten: both horns, the fists with their arms, the shoulder plate it has left and a foot.</summary>
    public System.Func<LoosePart[]>[] Parts()
    {
        if (GetParent() is not Sprite2D body) return [];
        _look = default;
        QueueRedraw();
        // Columns and rows of the 32x32 art, which is drawn at 2x with 4 px around it
        LoosePart[] Cells(int x, int y, int w, int h) => BossFinale.Cut(body, new Rect2I(4 + 2 * x, 4 + 2 * y, 2 * w, 2 * h));
        LoosePart[] Fist(Sprite2D fist) { QueueRedraw(); return [BossFinale.Take(fist)]; }
        return
        [
            () => Cells(23, 1, 6, 7),
            () => Fist(_fistSpriteL),
            () => Cells(0, 9, 7, 6),
            () => Cells(3, 1, 6, 7),
            () => Fist(_fistSpriteR),
            () => Cells(7, 26, 8, 6),
        ];
    }

    private void DrawArm(Vector2 shoulder, Vector2 fist, float bend)
    {
        var (outline, shadow, stone, highlight) = Systems.AssetGenerator.GoliathArmColors(Quenched);
        var (wrist, upper, lower) = Arm(shoulder, fist);
        Vector2 elbow = TwoBoneIk.Solve(shoulder, wrist, upper, lower, bend);
        Segment(shoulder, elbow, Lit(Rim), 10);   // 1 px of rim around the outline, like the body's shader
        Segment(elbow, wrist, Lit(Rim), 10);
        Segment(shoulder, elbow, Lit(outline), 8);
        Segment(elbow, wrist, Lit(outline), 8);
        Segment(shoulder, elbow, Lit(stone), 4);
        Segment(elbow, wrist, Lit(shadow), 4);
        DrawRect(new Rect2(Grid(elbow) - new Vector2(2, 2), new Vector2(4, 4)), Lit(highlight));
    }

    /// <summary>Snaps to the art's 2 px grid.</summary>
    private static Vector2 Grid(Vector2 v) => new(Mathf.Round(v.X / 2f) * 2f, Mathf.Round(v.Y / 2f) * 2f);

    /// <summary>A thick pixel line of square blocks on the 2 px art grid.</summary>
    private void Segment(Vector2 a, Vector2 b, Color c, int thickness)
    {
        a = Grid(a); b = Grid(b);
        int steps = (int)Mathf.Max(Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y)) / 2;
        var size = new Vector2(thickness, thickness);
        var off = size / 2f;
        for (int s = 0; s <= steps; s++)
        {
            float t = steps == 0 ? 0f : (float)s / steps;
            DrawRect(new Rect2(Grid(a.Lerp(b, t)) - off, size), c);
        }
    }

    /// <summary>Furnace brightness right now (0..1).</summary>
    public float FurnaceNow => Mathf.Clamp(_furnace.Value, 0f, 1f);
    /// <summary>Jaw opening in steps (0, 1 or 2).</summary>
    public int JawStep => Mathf.Clamp(Mathf.RoundToInt(Jaw * 2f), 0, 2);
    /// <summary>How far (px) the striking fist, or the further of both in a slam, is from where its pose wants it.</summary>
    public float StrikeGap
    {
        get
        {
            var (l, r) = PoseTargets();
            float left = _fistAtL.DistanceTo(HeldFist(ShoulderLeft, l)), right = _fistAtR.DistanceTo(HeldFist(ShoulderRight, r));
            return _pose == Pose.SweepStrike ? (AimDir.X >= 0f ? right : left) : Mathf.Max(left, right);
        }
    }
    /// <summary>Largest distance (px) between an arm's drawn end and the wrist of its fist sprite.</summary>
    public float ArmGap
    {
        get
        {
            if (_fistSpriteL == null || _fistSpriteR == null) return 0f;
            var half = new Vector2(0, FistHalf);
            return Mathf.Max((_fistSpriteL.Position - half).DistanceTo(Arm(ShoulderLeft, _fistAtL).Wrist),
                (_fistSpriteR.Position - half).DistanceTo(Arm(ShoulderRight, _fistAtR).Wrist));
        }
    }

    /// <summary>The maw, drawn in front of the face.</summary>
    private sealed partial class FaceFx : Node2D
    {
        public GoliathPuppet Puppet;
        private static readonly Color Lava = new(1.00f, 0.42f, 0.10f), Core = new(1.00f, 0.88f, 0.48f);

        public override void _Draw()
        {
            if (Puppet == null) return;
            int step = Puppet.JawStep;
            if (step == 0) return;
            var (outline, _, _, _) = Systems.AssetGenerator.GoliathArmColors(Puppet.Quenched);
            // Below the lava teeth (art row 12, columns 12-19)
            Vector2 top = L(12, 13);
            float h = step * 2f;
            DrawRect(new Rect2(top + new Vector2(-2, 0), new Vector2(20, h + 2)), Puppet.Lit(outline));
            DrawRect(new Rect2(top + new Vector2(2, 0), new Vector2(12, h)), Puppet.Lit(Puppet.Quenched ? new Color(0.30f, 0.34f, 0.42f) : Lava.Lerp(Core, Puppet.FurnaceNow)));
        }
    }

    /// <summary>The chest furnace glow (additive).</summary>
    private sealed partial class GlowFx : Node2D
    {
        public GoliathPuppet Puppet;
        private static readonly Color Ember = new(1.0f, 0.5f, 0.15f);

        public override void _Draw()
        {
            if (Puppet == null) return;
            float f = Puppet.FurnaceNow;
            if (f <= 0.02f) return;
            Vector2 c = L(16, 17);
            var ember = Puppet.Quenched ? new Color(0.75f, 0.82f, 1.0f) : Ember;
            // Stepped squares, not a smooth gradient, to stay pixel-like
            DrawRect(new Rect2(c - new Vector2(10, 10), new Vector2(20, 20)), new Color(ember, 0.10f * f));
            DrawRect(new Rect2(c - new Vector2(6, 8), new Vector2(12, 16)), new Color(ember, 0.18f * f));
            DrawRect(new Rect2(c - new Vector2(2, 4), new Vector2(4, 8)), Puppet.Quenched ? new Color(1f, 1f, 1f, 0.35f * f) : new Color(1f, 0.85f, 0.5f, 0.35f * f));
        }
    }
}
