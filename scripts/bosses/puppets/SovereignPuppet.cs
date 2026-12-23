using System;
using Godot;
using Veilbound.Bosses.Rig;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Veil Sovereign's rig: a child of the boss's Sprite2D (which holds only the robed body) that adds
/// everything else. Two feathered wings beat with a fast downstroke and a slow upstroke; two arms, solved
/// by two-bone IK, hold blades drawn in 32 directions (a turned sprite would break its pixels); two
/// ribbons hang from the shoulders as Verlet chains; the shards of its crown circle its head. It owns the
/// body's scale (<see cref="Squash"/>) and height (<see cref="Lift"/>).
/// The boss only sets targets; attack timing never depends on the springs.
/// </summary>
public partial class SovereignPuppet : Node2D
{
    public enum Pose { Guard, Spread, WindUp, Strike, Lunge, Raise, Kneel, Reel }

    /// <summary>Pose length for "until the next pose": moves run on the attack runner's clock, which Freeze slows down.</summary>
    public const float Hold = float.PositiveInfinity;
    public const float UpperArm = 9f, Forearm = 9f;
    private const int RibbonPoints = 8, Shards = 5;
    private static readonly Vector2 CrownCentre = new(0f, -20f);

    /// <summary>Height (px) it floats above its place on the floor.</summary>
    public float Lift { get; set; }
    /// <summary>Body scale the squash spring heads for (1,1 = rest).</summary>
    public Vector2 Squash { get; set; } = Vector2.One;
    /// <summary>0..1 how brightly the crown burns; its shards fly wider and faster.</summary>
    public float Halo { get; set; }
    /// <summary>Where a sweep or a charge goes (radians).</summary>
    public float Aim { get; set; }
    /// <summary>Which way a sweep swings (1 or -1).</summary>
    public int Side { get; set; } = 1;
    /// <summary>Rim drawn around the arms (the boss's outline colour).</summary>
    public Color Rim { get; set; } = new(1.0f, 0.82f, 0.3f);
    public Pose CurrentPose { get; private set; } = Pose.Guard;
    public float HaloNow => Mathf.Clamp(_halo.Value, 0f, 1f);

    private bool _eclipse;
    /// <summary>The dark palette of phase 3 on.</summary>
    public bool Eclipse
    {
        get => _eclipse;
        set { _eclipse = value; ApplyPalette(); }
    }
    /// <summary>Phases it has lost: from 1 on two crown shards are missing, at 3 a wing is broken.</summary>
    public int Damage
    {
        get => _damage;
        set { _damage = value; ApplyPalette(); }
    }
    private int _damage;
    private readonly bool[] _shardOff = new bool[Shards];
    private bool ShardGone(int k) => _shardOff[k] || _damage >= 1 && (k == 1 || k == 2);

    private float _poseLeft, _time, _beat, _spread, _folded, _shardAngle;
    private Sprite2D _body;
    private readonly Sprite2D[] _wings = new Sprite2D[2], _blades = new Sprite2D[2];   // 0 = left, 1 = right
    private readonly SecondOrderDynamics2[] _hands = new SecondOrderDynamics2[2];
    private readonly float[] _bladeAngle = new float[2];
    private readonly VerletChain[] _ribbons = new VerletChain[2];
    private Layer _ribbonLayer, _armLayer, _crownBack, _crownFront;
    private readonly SecondOrderDynamics2 _squash = new(3f, 0.45f, 0f, Vector2.One);
    private readonly SecondOrderDynamics _halo = new(4f, 1f, 0f, 0f), _hit = new(6f, 0.35f, 0f, 1f);
    private ShaderLook _look;

    /// <summary>A node that draws one layer of the rig, before or behind the others.</summary>
    private sealed partial class Layer : Node2D
    {
        public Action<Layer> Paint;
        public override void _Draw() => Paint?.Invoke(this);
    }

    /// <summary>Holds a pose for <paramref name="seconds"/>, then eases back to Guard.</summary>
    public void SetPose(Pose pose, float seconds = Hold)
    {
        CurrentPose = pose;
        _poseLeft = seconds;
    }

    /// <summary>A quick flinch.</summary>
    public void HitReact(float strength) => _hit.Reset(1f - strength);

    private static float Out(int i) => i == 0 ? -1f : 1f;
    private static Vector2 Shoulder(int i) => new(i == 0 ? -6f : 5f, -5f);

    public override void _Ready()
    {
        _body = GetParent<Sprite2D>();
        UseParentMaterial = true;   // the wings go through the body's actor shader (outline, flash, dissolve)
        for (int i = 0; i < 2; i++)
        {
            // The wing's shoulder is the image's top-right corner; the right wing is the same image flipped
            _wings[i] = new Sprite2D
            {
                Name = i == 0 ? "WingLeft" : "WingRight", Centered = false, FlipH = i == 1,
                Offset = new Vector2(i == 0 ? -31 : 0, -1), Position = new Vector2(i == 0 ? -6 : 5, -8),
                UseParentMaterial = true, TextureFilter = TextureFilterEnum.Nearest
            };
            AddChild(_wings[i]);
            _hands[i] = new SecondOrderDynamics2(5f, 0.7f, 0f, HandTarget(i).Hand);
            _bladeAngle[i] = HandTarget(i).Blade;
            _ribbons[i] = new VerletChain(ToGlobal(RibbonAnchor(i)), RibbonPoints, 4f, Vector2.Down)
                { Gravity = new Vector2(70f * Out(i), 90f), Damping = 0.94f };
        }
        _ribbonLayer = new Layer { Name = "Ribbons", Paint = DrawRibbons };
        AddChild(_ribbonLayer);
        _crownBack = new Layer { Name = "CrownBack", Paint = l => DrawShards(l, front: false) };
        AddChild(_crownBack);

        // In front of the body: arms, blades, crown
        _armLayer = new Layer { Name = "Arms", Paint = DrawArms };
        _body.CallDeferred(Node.MethodName.AddChild, _armLayer);
        for (int i = 0; i < 2; i++)
        {
            _blades[i] = new Sprite2D { Name = i == 0 ? "BladeLeft" : "BladeRight", UseParentMaterial = true, TextureFilter = TextureFilterEnum.Nearest };
            _body.CallDeferred(Node.MethodName.AddChild, _blades[i]);
        }
        _crownFront = new Layer { Name = "CrownFront", Paint = l => DrawShards(l, front: true) };
        _body.CallDeferred(Node.MethodName.AddChild, _crownFront);
        ApplyPalette();
    }

    private void ApplyPalette()
    {
        if (_body == null) return;
        _body.Texture = Systems.AssetGenerator.SovereignBodyTexture(_eclipse);
        for (int i = 0; i < 2; i++) _wings[i].Texture = i == 1 && _damage >= 3 ? Systems.AssetGenerator.SovereignBrokenWingTexture : Systems.AssetGenerator.SovereignWingTexture(_eclipse);
    }

    /// <summary>Where a pose wants a hand and which way its blade points.</summary>
    private (Vector2 Hand, float Blade) HandTarget(int i)
    {
        float o = Out(i);
        // An angle seen from the hand's own side: 0 = straight out, positive = down
        float Outward(float deg) => i == 1 ? Mathf.DegToRad(deg) : Mathf.Pi - Mathf.DegToRad(deg);
        Vector2 Toward(float angle, float reach) => new Vector2(o * 4f, -3f) + Vector2.FromAngle(angle) * reach;
        return CurrentPose switch
        {
            Pose.Spread => (new Vector2(o * 21f, -10f), Outward(-38f)),
            Pose.WindUp => (Toward(Aim - Side * 1.4f, 13f), Aim - Side * (1.4f + 0.12f * o)),
            Pose.Strike => (Toward(Aim + Side * 1.3f, 14f), Aim + Side * (1.3f + 0.12f * o)),
            Pose.Lunge => (Toward(Aim, 12f), Aim + 0.1f * o),
            Pose.Raise => (new Vector2(o * 9f, -18f), -Mathf.Pi / 2f - 0.6f * o),   // crossed over its head
            Pose.Kneel => (new Vector2(o * 9f, 9f), Outward(84f)),
            Pose.Reel => (new Vector2(o * 18f, -14f), Outward(-65f)),
            _ => (new Vector2(o * 13f, 6f), Outward(60f)),
        };
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.05f);
        _time += dt;
        _poseLeft -= dt;
        if (_poseLeft <= 0f) CurrentPose = Pose.Guard;
        _look = ShaderLook.Of(_body);
        _halo.Update(dt, Halo);

        // Body: hover, height, squash and flinch
        bool kneeling = CurrentPose == Pose.Kneel;
        _folded = Mathf.MoveToward(_folded, CurrentPose is Pose.Lunge or Pose.Kneel or Pose.Reel ? 1f : 0f, dt * 7f);
        _spread = Mathf.MoveToward(_spread, CurrentPose is Pose.Spread or Pose.Raise or Pose.WindUp ? 1f : 0f, dt * 5f);
        float bob = Mathf.Sin(_time * 2.2f) * 2f * (1f - _folded) + (kneeling ? 4f : 0f);
        _body.Offset = new Vector2(0f, Mathf.Round(bob - Lift));
        Vector2 sq = _squash.Update(dt, Squash);
        float hit = _hit.Update(dt, 1f);
        _body.Scale = new Vector2(Mathf.Clamp(sq.X * (2f - hit), 0.5f, 1.6f), Mathf.Clamp(sq.Y * hit, 0.5f, 1.6f));
        Position = _body.Offset;

        Flap(dt);
        var fade = new Color(1f, 1f, 1f, 1f - _look.Dissolve);
        for (int i = 0; i < 2; i++)
        {
            var (hand, angle) = HandTarget(i);
            _hands[i].Update(dt, hand);
            float speed = CurrentPose == Pose.Strike ? 32f : 13f;
            _bladeAngle[i] = Mathf.LerpAngle(_bladeAngle[i], angle, 1f - Mathf.Exp(-speed * dt));
            _blades[i].Texture = Systems.AssetGenerator.SovereignBladeTexture(PixelSnap.FrameForAngle(_bladeAngle[i], Systems.AssetGenerator.SovereignBladeFrames));
            _blades[i].Position = PixelSnap.Snap(_body.Offset + Hand(i));

            Vector2 anchor = ToGlobal(RibbonAnchor(i));
            if (_ribbons[i].Points[0].DistanceTo(anchor) > 60f) _ribbons[i].Reset(anchor);   // a teleport, not a move
            else _ribbons[i].Update(dt, anchor);
        }
        _shardAngle += dt * (1.6f + 5f * HaloNow);
        foreach (var layer in new[] { _ribbonLayer, _armLayer, _crownBack, _crownFront })
        {
            layer.SelfModulate = fade;   // drawn parts can't use the dissolve shader: they fade with it
            layer.QueueRedraw();
        }
        _armLayer.Position = _crownFront.Position = _body.Offset;
    }

    /// <summary>A quick downstroke and a slow recovery; wide when spread, swept back when folded.</summary>
    private void Flap(float dt)
    {
        _beat = Mathf.PosMod(_beat + dt * Mathf.Lerp(0.5f, 1.5f, _spread), 1f);
        float stroke = _beat < 0.3f ? Mathf.Lerp(1f, -1f, Mathf.SmoothStep(0f, 0.3f, _beat)) : Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0.3f, 1f, _beat));
        float raise = 0.38f * _spread - 0.55f * _folded + stroke * Mathf.Lerp(0.14f, 0.3f, _spread) * (1f - 0.85f * _folded);
        // Positive rotation raises the left wing (its tip points left); the right wing mirrors it
        for (int i = 0; i < 2; i++)
        {
            _wings[i].Rotation = PixelSnap.QuantizeAngle(-Out(i) * raise, 72);
            _wings[i].Scale = new Vector2(1f + 0.15f * _spread - 0.25f * _folded, 1f);
        }
    }

    private Vector2 Hand(int i) => TwoBoneIk.Reach(Shoulder(i), _hands[i].Value, UpperArm, Forearm);
    private static Vector2 RibbonAnchor(int i) => new(Out(i) * 8f, -3f);
    /// <summary>The elbows point away from the body.</summary>
    private Vector2 Elbow(int i)
    {
        Vector2 a = TwoBoneIk.Solve(Shoulder(i), Hand(i), UpperArm, Forearm, 1f), b = TwoBoneIk.Solve(Shoulder(i), Hand(i), UpperArm, Forearm, -1f);
        return a.X * Out(i) >= b.X * Out(i) ? a : b;
    }

    // ── Drawing ──

    private Color Robe => _eclipse ? new Color(0.36f, 0.27f, 0.44f) : new Color(0.90f, 0.88f, 0.94f);
    private Color Trim => _eclipse ? new Color(1.0f, 0.50f, 0.28f) : new Color(1.0f, 0.80f, 0.28f);

    private void DrawArms(Layer l)
    {
        foreach (var (color, thickness) in new[] { (Rim, 6), (new Color(0.10f, 0.07f, 0.12f), 4), (Robe, 2) })
            for (int i = 0; i < 2; i++)
            {
                PixelSnap.Line(l, Shoulder(i), Elbow(i), _look.Lit(color), thickness);
                PixelSnap.Line(l, Elbow(i), Hand(i), _look.Lit(color), thickness);
            }
        for (int i = 0; i < 2; i++) l.DrawRect(new Rect2(Hand(i).Round() - Vector2.One, new Vector2(3, 3)), _look.Lit(Trim));
    }

    private void DrawRibbons(Layer l)
    {
        for (int i = 0; i < 2; i++)
            for (int k = 0; k < RibbonPoints - 1; k++)
            {
                Vector2 a = l.ToLocal(_ribbons[i].Points[k]), b = l.ToLocal(_ribbons[i].Points[k + 1]);
                PixelSnap.Line(l, a, b, _look.Lit(Trim.Darkened(0.55f)), k < 5 ? 5 : 3);
                PixelSnap.Line(l, a, b, _look.Lit(Trim.Darkened(0.08f * k)), k < 5 ? 3 : 1);
            }
    }

    /// <summary>The crown's shards circle the head: those on the far side are drawn behind it.</summary>
    private void DrawShards(Layer l, bool front)
    {
        float halo = HaloNow;
        for (int k = 0; k < Shards; k++)
        {
            if (ShardGone(k)) continue;
            float a = _shardAngle + k * Mathf.Tau / Shards;
            if ((Mathf.Sin(a) >= 0f) != front) continue;
            Vector2 at = ShardAt(k);
            if (halo > 0.05f) l.DrawRect(new Rect2(at - new Vector2(3, 4), new Vector2(7, 9)), new Color(Trim, 0.35f * halo));
            l.DrawRect(new Rect2(at - new Vector2(1, 2), new Vector2(3, 5)), _look.Lit(Trim.Darkened(0.4f)));
            l.DrawRect(new Rect2(at - new Vector2(0, 2), new Vector2(1, 5)), _look.Lit(Trim.Lerp(Colors.White, 0.4f + 0.5f * halo)));
        }
    }

    /// <summary>What comes off when it is beaten: the crown's shards in two goes, wings and blades.</summary>
    public System.Func<LoosePart[]>[] Parts()
    {
        _look = default;
        foreach (var layer in new[] { _ribbonLayer, _armLayer, _crownBack, _crownFront }) layer.QueueRedraw();
        LoosePart[] Crown(params int[] shards)
        {
            var off = new System.Collections.Generic.List<LoosePart>();
            foreach (int k in shards)
            {
                if (ShardGone(k)) continue;
                Vector2 at = ShardAt(k);
                off.Add(BossFinale.Drawn(_crownFront, at, (at + new Vector2(0, -2), at + new Vector2(0, 2), Trim.Darkened(0.4f), 3), (at + new Vector2(0, -2), at + new Vector2(0, 2), Trim.Lerp(Colors.White, 0.5f), 1)));
                _shardOff[k] = true;
            }
            _crownBack.QueueRedraw();
            _crownFront.QueueRedraw();
            return off.ToArray();
        }
        return
        [
            () => Crown(0, 1),
            () => [BossFinale.Take(_wings[0])],
            () => Crown(2, 3, 4),
            () => [BossFinale.Take(_blades[0])],
            () => [BossFinale.Take(_wings[1])],
            () => [BossFinale.Take(_blades[1])],
        ];
    }

    private Vector2 ShardAt(int k)
    {
        float a = _shardAngle + k * Mathf.Tau / Shards;
        return (CrownCentre + new Vector2(Mathf.Cos(a) * (13f + 7f * HaloNow), Mathf.Sin(a) * (4f + 2f * HaloNow))).Round();
    }

    // ── Debug / test helpers ──

    /// <summary>The worst error (px) in the arms: bones off their length, or a blade off its hand.</summary>
    public float DebugArmError()
    {
        float worst = 0f;
        for (int i = 0; i < 2; i++)
        {
            worst = Mathf.Max(worst, Mathf.Abs(Shoulder(i).DistanceTo(Elbow(i)) - UpperArm));
            worst = Mathf.Max(worst, Mathf.Abs(Elbow(i).DistanceTo(Hand(i)) - Forearm));
            worst = Mathf.Max(worst, _blades[i].Position.DistanceTo(_body.Offset + Hand(i)) - 0.75f);   // it snaps to whole pixels
        }
        return worst;
    }

    /// <summary>The most a ribbon is stretched, relative to its length.</summary>
    public float DebugRibbonStretch() => Mathf.Max(_ribbons[0].MaxStretch(), _ribbons[1].MaxStretch());
    /// <summary>How far (radians) the later of the two blades still is from crossing the line of its sweep; 0 = it has crossed.</summary>
    public float DebugStrikeGap() => Mathf.Max(0f, Mathf.Max(Side * Mathf.AngleDifference(_bladeAngle[0], Aim), Side * Mathf.AngleDifference(_bladeAngle[1], Aim)));
    /// <summary>Which way the right blade points (radians).</summary>
    public float DebugBladeAngle() => _bladeAngle[1];
}
