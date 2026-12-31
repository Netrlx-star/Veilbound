using System.Collections.Generic;
using Godot;
using Veilbound.Bosses.Spine;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 2 boss: the Shadow Weaver, who fights for the floor itself. Built on the shared boss spine
/// (<see cref="SpineBoss"/>): her moves are data. Three phases (100 / 66 / 33% HP).
/// <list type="bullet">
/// <item><b>Veil Step</b>: she fades for 0.5 s (still hittable) while a ring marks where she will come
///       out, is gone for 0.25 s, then rears up and fires an aimed fan (5 tears, 7 from phase 2).</item>
/// <item><b>Silk Snare</b>: sticky webs on and around the hero. One slash or explosion cuts a web, three
///       tears tear it; at most 4 lie on the floor.</item>
/// <item><b>Spindle Spiral</b>: a rune turns the way the spiral will turn; 2 arms (3 in phase 3), then
///       Exposed 1.0 s.</item>
/// <item>Phase 2, "Ascends the Thread": <b>Egg Clutch</b> (3 sacs, each hatches a Fly after 4 s unless it
///       is popped, which feeds the Break meter; never more than 4 brood in all) and <b>Loom Lattice</b>:
///       from the far wall she strings threads across the room one by one, then plucks them; the cells
///       between them are always wide enough to stand in. Exposed 1.3 s at the wall.</item>
/// <item>Phase 3, "The Loom Tightens": six threads, a third spiral arm, longer-lived webs and
///       <b>Widow's Crown</b>: a slow spiral with three aimed volleys of parryable needles through it,
///       each announced by gold lines. Exposed 1.4 s.</item>
/// </list>
/// <b>The Moulted Weaver</b> (<see cref="Systems.BossForms.Moulted"/>): Veil Step leaves her empty skin behind (<see cref="WeaverHusk"/>), which repeats
/// the fan from there after a warning of its own. The step opens every phase and comes more often.
/// </summary>
public partial class ShadowWeaverBoss : SpineBoss
{
    public override Systems.HitMaterial Material => Systems.HitMaterial.Shell;

    public const string BossName = "THE SHADOW WEAVER";

    public override string DisplayName => BossName;
    public override string ScreenName => NameOf(Form);
    public static string NameOf(string form) => form == Systems.BossForms.Moulted ? "THE MOULTED WEAVER" : BossName;
    private bool Moulted => Form == Systems.BossForms.Moulted;
    protected override Color DeathColor => Moulted ? new(0.88f, 0.87f, 0.90f) : new(0.70f, 0.40f, 1.0f);
    protected override Color AuraTint => Moulted ? new(0.93f, 0.91f, 0.90f) : new(0.78f, 0.48f, 1.0f);

    /// <summary>Astral motes drifting around the Weaver.</summary>
    protected override CpuParticles2D CreateAmbientFx()
    {
        var fx = MakeMotes(Moulted ? new Color(0.95f, 0.90f, 0.78f) : new Color(0.78f, 0.55f, 1.0f), new Vector2(0, -10), 38f, 16);
        fx.TangentialAccelMin = 18f;
        fx.TangentialAccelMax = 30f;
        return fx;
    }

    public override string GetIntroSubtitle(int attackTier) => Moulted ? "What she sheds still hunts." : attackTier >= 2
        ? "Matriarch of the Starless Loom"
        : attackTier == 1
            ? "Frenzied Sorceress of the Astral Sanctum"
            : "Sorceress of the Astral Sanctum";

    // ── Move numbers (the audit and the tests read these) ──
    public const float BaseHealth = 260f;   // tuned with tests/game/test_boss_fights.gd
    public const float GuardSeconds = 28f;
    public const float VeilFade = 0.5f;
    public const float VeiledTime = 0.25f;
    public const float VeilMinDistance = 190f;
    public const float FanWindup = 0.45f;
    public const float FanStepDeg = 14f;
    public const float FanSpeed = 210f;
    public const float HuskWindup = 0.6f;
    public const float HuskLock = 0.25f;
    public const float SnareWindup = 0.45f;
    public const int MaxWebs = 4;
    public const float WebSlow = 0.45f;
    public const float SpiralWindup = 0.6f;
    public const float SpiralSpeed = 165f;
    public const float EggWindup = 0.7f;
    public const int EggCount = 3;
    public const int MaxBrood = 4;
    public const float EggMinFromHero = 120f;
    public const float EggSpacing = 90f;
    public const float GlideTime = 0.7f;
    public const float ThreadStagger = 0.2f;
    public const float ThreadHold = 1.1f;
    public const float PluckTime = 0.35f;
    /// <summary>Least distance between two parallel threads; the free lane is this minus a thread's width.</summary>
    public const float ThreadSpacing = 136f;
    public const float CrownWindup = 0.7f;
    public const float CrownTime = 4.0f;
    public const float CrownVolleyEvery = 1.2f;
    public const float NeedleLead = 0.4f;
    public const float NeedleSpeed = 230f;
    public const float NeedleStepDeg = 12f;
    /// <summary>The slow spiral under Widow's Crown (120° a second), as data so it can be audited like the others.</summary>
    public static readonly EmitterDef CrownSpiral = new(2, 360f, AimMode.Absolute, 150f, Repeat: 33, Interval: 0.12f, SpinDeg: 14.4f);
    /// <summary>After arriving on the hero she doesn't touch them until they step off, at most this long.</summary>
    public const float StepOffTime = 2.0f;

    protected override float FirstAttackDelay => 1.2f;
    // Needles come three at a time: one slash through a volley is worth about one parry, not an instant Break
    protected override float NeedleBreak => 12f;

    private static Texture2D _tearTexture;
    private static PackedScene _flyScene;
    /// <summary>Rose, so her tears never look like the violet things that ask to be popped.</summary>
    protected override Texture2D BulletTexture => _tearTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(7, new Color(1.0f, 0.40f, 0.74f));

    private Puppets.WeaverPuppet _puppet;
    private uint _normalLayer;
    private bool _veiled;                  // between the two places: nothing hits her and she touches nobody
    private float _veilOut;                // seconds of fading back in left
    private bool _wasAttacking, _wasRecovering;
    private SpinRune _rune;
    private TelegraphDecal _mark;          // where Veil Step comes out
    private readonly List<LoomThread> _threads = new();
    private readonly List<TelegraphDecal> _aimLines = new();
    private readonly List<Enemies.BaseEnemy> _brood = new();
    private float _squashLeft;

    private sealed class CrownState { public int Bursts, Volleys; public bool Warned; public float Aim; }
    private sealed class GlideState { public Vector2 From, To; }

    /// <summary>Which move an attack id belongs to ("veil_step2" is a Veil Step).</summary>
    private static string Move(AttackRunner run) => run.Attack.Id.TrimEnd('2');

    public override bool IsInvulnerable => base.IsInvulnerable || _veiled;

    protected override void OnHitWhileInvulnerable()
    {
        if (!_veiled) base.OnHitWhileInvulnerable();   // no "IMMUNE" over an empty spot
    }

    protected override void EnemyReady()
    {
        MaxHealth = BaseHealth;
        CurrentHealth = MaxHealth;
        MoveSpeed = 70.0f;
        ContactDamage = 1.0f;
        _flyScene ??= GD.Load<PackedScene>("res://scenes/enemies/FlyEnemy.tscn");
        AttachPuppet();
    }

    public override void _Ready()
    {
        base._Ready();
        _normalLayer = CollisionLayer;
    }

    // ══════════════════════════════════════════════
    //  THE MOVES, AS DATA
    // ══════════════════════════════════════════════

    protected override BossDef BuildDef(int tier) => Build(tier, Form);

    /// <summary>The Weaver's moves and phases at an attack tier (also used by the startup audit).</summary>
    public static BossDef Build(int tier, string form = "")
    {
        bool moulted = form == Systems.BossForms.Moulted;
        float cadence = tier >= 2 ? 0.78f : tier == 1 ? 0.88f : 1.0f;
        float spin = tier >= 1 ? 17f : 15f, interval = tier >= 2 ? 0.075f : 0.09f;

        AttackDef Step(string id, int tears) => new(id,
        [
            new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, VeilFade, Cue: Systems.SfxType.WarnVanish)),   // she fades, a ring marks where to
            new CustomStep("veil", VeiledTime + 0.1f, NominalSeconds: VeiledTime),
            new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, FanWindup, LockBefore: 0.25f, Length: 220f, Aimed: true, Cue: Systems.SfxType.WarnVolley)),
            new EmitStep(new EmitterDef(tears, (tears - 1) * FanStepDeg, AimMode.Player, FanSpeed)),
            .. moulted ? HuskFan(tears - 2) : [],
        ], Recovery: 0.8f, ParamDraws: 12);

        // The same fan, two tears narrower, from where she was: only its starting point is another (AttackFrom)
        static AttackStep[] HuskFan(int tears) =>
        [
            new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, HuskWindup, LockBefore: HuskLock, Length: 220f, Aimed: true, Cue: Systems.SfxType.WarnHusk)),
            new EmitStep(new EmitterDef(tears, (tears - 1) * FanStepDeg, AimMode.Player, FanSpeed)),
        ];

        AttackDef Snare(string id) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, SnareWindup, Cue: Systems.SfxType.WarnSilk)),
            new CustomStep("webs", 0.05f),   // every web shows its own ring for 0.55 s before it holds
        }, Recovery: 1.0f, ParamDraws: 6);

        AttackDef Spiral(string id, int arms, float seconds) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, SpiralWindup, Radius: 44f, Cue: Systems.SfxType.WarnSpin)),
            // Bursts land on whole physics ticks, so 0.09 s plays as 0.1 s
            new EmitStep(new EmitterDef(arms, 360f, AimMode.Absolute, SpiralSpeed,
                Repeat: 1 + Mathf.FloorToInt(seconds / (Mathf.Ceil(interval * 60f - 0.001f) / 60f)), Interval: interval, SpinDeg: spin)),
        }, Recovery: 1.2f, ExposedTime: 1.0f, ParamDraws: 2);

        AttackDef Lattice(string id, int threads) => new(id, new AttackStep[]
        {
            new CustomStep("glide", GlideTime + 0.1f, NominalSeconds: GlideTime),
            new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, threads * ThreadStagger + ThreadHold, Cue: Systems.SfxType.WarnSilk)),
            new CustomStep("pluck", PluckTime + 0.1f, Damaging: true, NominalSeconds: PluckTime),
        }, Recovery: 1.3f, ExposedTime: 1.3f, Signature: true, ParamDraws: 4);

        return new BossDef(moulted ? "moulted_weaver" : "shadow_weaver", NameOf(form),
            new[]
            {
                Step("veil_step", 5), Snare("silk_snare"), Spiral("spindle_spiral", 2, 1.6f),
                Step("veil_step2", 7),
                new AttackDef("egg_clutch", new AttackStep[]
                {
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, EggWindup, Cue: Systems.SfxType.WarnSilk)),
                    new CustomStep("eggs", 0.05f),
                }, Recovery: 0.6f, ParamDraws: 1 + 2 * EggCount),
                Lattice("loom_lattice", 4),
                Snare("silk_snare2"), Spiral("spindle_spiral2", 3, 2.0f), Lattice("loom_lattice2", 6),
                new AttackDef("widows_crown", new AttackStep[]
                {
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, CrownWindup, Radius: 52f, Cue: Systems.SfxType.WarnSpin)),
                    // The spiral and the needle volleys overlap, so they share one step; every volley has its own warning
                    new CustomStep("crown", CrownTime + 0.2f, Damaging: true, NominalSeconds: CrownTime),
                }, Recovery: 1.4f, ExposedTime: 1.4f, Signature: true, ParamDraws: 2),
            },
            new[]
            {
                new PhaseDef(1.0f, moulted ? ["veil_step", "veil_step", "veil_step", "silk_snare", "spindle_spiral", "spindle_spiral"]
                    : new[] { "veil_step", "veil_step", "silk_snare", "silk_snare", "spindle_spiral", "spindle_spiral" },
                    Rest: 0.6f * cadence, First: moulted ? "veil_step" : null),
                new PhaseDef(0.66f, moulted ? ["veil_step2", "veil_step2", "veil_step2", "silk_snare", "spindle_spiral", "egg_clutch", "loom_lattice", "loom_lattice"] : new[] { "veil_step2", "veil_step2", "silk_snare", "spindle_spiral", "egg_clutch", "egg_clutch", "loom_lattice", "loom_lattice" },
                    Rest: 0.55f * cadence, TransitionTime: 1.2f, Banner: "SHE ASCENDS THE THREAD", BannerSub: "Pop the egg sacs · Stand between the threads", First: moulted ? "veil_step2" : null),
                new PhaseDef(0.33f, moulted ? ["veil_step2", "veil_step2", "silk_snare2", "spindle_spiral2", "egg_clutch", "loom_lattice2", "widows_crown", "widows_crown"] : new[] { "veil_step2", "silk_snare2", "spindle_spiral2", "egg_clutch", "loom_lattice2", "widows_crown", "widows_crown" },
                    Rest: 0.5f * cadence, TransitionTime: 1.2f, Banner: "THE LOOM TIGHTENS", BannerSub: "Gold needles can be parried", First: moulted ? "veil_step2" : null),
            }, BaseHealth, GuardSeconds);
    }

    /// <summary>
    /// Where Veil Step comes out: the best of six spots from the params stream (far from the hero, and
    /// somewhere else than now); if the hero is too close to all of them, the farthest corner.
    /// Pure, so the tests can check it.
    /// </summary>
    public static Vector2 VeilSpot(Rect2 area, Vector2 boss, Vector2 hero, float[] p)
    {
        Vector2 best = Vector2.Zero;
        float bestScore = -1f;
        for (int i = 0; i < 6; i++)
        {
            var at = area.Position + area.Size * new Vector2(P(p, 2 * i), P(p, 2 * i + 1));
            float d = at.DistanceTo(hero);
            if (d < VeilMinDistance) continue;
            float score = Mathf.Min(d, 420f) + at.DistanceTo(boss) * 0.3f;
            if (score > bestScore) { bestScore = score; best = at; }
        }
        if (bestScore >= 0f) return best;
        Vector2 far = area.Position;
        foreach (var corner in new[] { new Vector2(area.End.X, area.Position.Y), new Vector2(area.Position.X, area.End.Y), area.End })
            if (corner.DistanceTo(hero) > far.DistanceTo(hero)) far = corner;
        return far;
    }

    /// <summary>
    /// Three sac spots around the hero, a third of a turn apart, 150-220 px out (a blade hero can walk to
    /// each); a spot the walls would push too close to the hero or another sac turns further round.
    /// </summary>
    public static List<Vector2> EggSpots(Rect2 area, Vector2 hero, float[] p)
    {
        var spots = new List<Vector2>();
        float start = P(p, 0) * Mathf.Tau;
        for (int i = 0; i < EggCount; i++)
        {
            float a = start + i * Mathf.Tau / EggCount + (P(p, 1 + 2 * i) - 0.5f) * 0.6f;
            float dist = 150f + P(p, 2 + 2 * i) * 70f;
            Vector2 at = hero;
            bool good = false;
            // Once round at its own distance; in a corner that can run out of room, so once more at full reach
            for (int turn = 0; turn < 48 && !good; turn++)
            {
                at = (hero + Vector2.FromAngle(a + turn * Mathf.Tau / 24f) * (turn < 24 ? dist : 220f)).Clamp(area.Position, area.End);
                good = at.DistanceTo(hero) >= EggMinFromHero;
                foreach (var s in spots) good &= s.DistanceTo(at) >= EggSpacing;
            }
            spots.Add(at);
        }
        return spots;
    }

    /// <summary>
    /// The lattice: two sets of parallel threads crossing at right angles, tilted 25-65°, from wall to
    /// wall. The first thread of each set passes through the hero (so everyone has to move, but never
    /// more than a few steps) and the others lie at least <see cref="ThreadSpacing"/> further on, toward
    /// the middle of the room, so the cells between them are always real shelter.
    /// </summary>
    public static List<(Vector2 A, Vector2 B)> LatticeLines(Rect2 room, Vector2 hero, int perSet, float[] p)
    {
        var lines = new List<(Vector2, Vector2)>();
        hero = hero.Clamp(room.Position, room.End);
        Vector2 centre = room.GetCenter();
        float tilt = Mathf.DegToRad(25f + P(p, 0) * 40f);
        for (int i = 0; i < perSet; i++)
            for (int set = 0; set < 2; set++)
            {
                Vector2 dir = Vector2.FromAngle(tilt + set * Mathf.Pi / 2f), side = dir.Orthogonal();
                if (side.Dot(centre - hero) < 0f) side = -side;
                float spacing = ThreadSpacing + P(p, 1 + set) * 50f;
                lines.Add(Clip(room, hero + side * spacing * i, dir));
            }
        return lines;
    }

    /// <summary>The part of an endless line that lies inside a rectangle.</summary>
    private static (Vector2, Vector2) Clip(Rect2 r, Vector2 at, Vector2 dir)
    {
        float lo = float.NegativeInfinity, hi = float.PositiveInfinity;
        for (int axis = 0; axis < 2; axis++)
        {
            float d = dir[axis];
            if (Mathf.Abs(d) < 1e-5f) continue;
            float t1 = (r.Position[axis] - at[axis]) / d, t2 = (r.End[axis] - at[axis]) / d;
            lo = Mathf.Max(lo, Mathf.Min(t1, t2));
            hi = Mathf.Min(hi, Mathf.Max(t1, t2));
        }
        return (at + dir * lo, at + dir * Mathf.Max(lo, hi));
    }

    // ══════════════════════════════════════════════
    //  LOOKS: the rig
    // ══════════════════════════════════════════════

    private void AttachPuppet()
    {
        if (Sprite == null) return;
        Sprite.Texture = Systems.AssetGenerator.WeaverTorsoTexture(Moulted);
        _puppet = new Puppets.WeaverPuppet { Name = "WeaverPuppet", ShowBehindParent = true, Rim = OutlineColor, Moulted = Moulted };
        Sprite.AddChild(_puppet);
    }

    /// <summary>Entrance: the Weaver lowers herself from the ceiling on her thread, legs drawn in.</summary>
    protected override void PlayEntrance()
    {
        if (_puppet == null) return;
        const float start = 300f;
        _puppet.Lift = start;
        Sprite.Offset = new Vector2(0, -start);
        _puppet.OnThread = true;
        _puppet.SetPose(Puppets.WeaverPuppet.Pose.Hang, Puppets.WeaverPuppet.Hold);
        var descend = CreateTween();
        descend.TweenMethod(Callable.From<float>(h => _puppet.Lift = h), start, 0f, 1.0)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        descend.TweenCallback(Callable.From(() =>
        {
            _puppet.OnThread = false;
            _puppet.SetPose(Puppets.WeaverPuppet.Pose.Crouch, 0.25f);
        }));
    }

    protected override void IdleMove(float dt)
    {
        if (!HasPlayer) { Velocity = Vector2.Zero; return; }
        // Orbit: keep about 240 px away while circling sideways
        Vector2 away = GlobalPosition - Target.GlobalPosition;
        if (away == Vector2.Zero) away = Vector2.Up;
        Vector2 dir = Target.GlobalPosition + away.Normalized().Rotated(0.35f) * 240f - GlobalPosition;
        Velocity = dir.Length() > 8f ? dir.Normalized() * MoveSpeed : Vector2.Zero;
        if (Sprite != null) Sprite.FlipH = Target.GlobalPosition.X < GlobalPosition.X;
    }

    private void Pose(Puppets.WeaverPuppet.Pose pose, float seconds = Puppets.WeaverPuppet.Hold) => _puppet?.SetPose(pose, seconds);

    /// <summary>An impact squash that springs back to rest after a moment.</summary>
    private void ImpactSquash(Vector2 squash, float seconds = 0.12f)
    {
        if (_puppet == null) return;
        _puppet.Squash = squash;
        _squashLeft = seconds;
    }

    private void ResetLooks()
    {
        _squashLeft = 0f;
        if (_puppet == null || KeepsPose) return;
        _puppet.Squash = Vector2.One;
        _puppet.Lift = 0f;
        _puppet.OnThread = false;
        _puppet.Pulse = 0f;
        _puppet.SpinneretGlow = 0f;
        _puppet.Eyes = 0.12f * PhaseIndex;   // they never quite go out again
        _puppet.SetPose(Puppets.WeaverPuppet.Pose.Normal, 0f);
    }

    protected override void LateTick(float dt)
    {
        if (_squashLeft > 0f)
        {
            _squashLeft -= dt;
            if (_squashLeft <= 0f && _puppet != null) _puppet.Squash = Vector2.One;
        }
        if (_veilOut > 0f)
        {
            _veilOut = Mathf.Max(0f, _veilOut - dt);
            SetVeil(_veilOut / 0.15f);
        }

        // The recovery starts: whatever the move put on the floor goes, and an Exposed Weaver sags
        bool recovering = Runner?.Stage == AttackRunner.RunStage.Recovery;
        if (recovering && !_wasRecovering)
        {
            EndRune();
            EndThreads();
            EndAimLines();
            if (_puppet != null)
            {
                _puppet.Pulse = 0f;
                _puppet.SpinneretGlow = 0f;
                _puppet.Eyes = 0f;
                if (IsExposed && !_puppet.OnThread) { Pose(Puppets.WeaverPuppet.Pose.Crouch); _puppet.Squash = new Vector2(1.1f, 0.92f); }
                else if (!_puppet.OnThread) Pose(Puppets.WeaverPuppet.Pose.Normal, 0f);
            }
        }
        _wasRecovering = recovering;

        // A move that ended normally leaves no pose or glow behind (a cancelled one resets in Cancelled)
        bool attacking = Runner != null;
        if (_wasAttacking && !attacking && !IsStaggered && !InTransition) ResetLooks();
        _wasAttacking = attacking;
    }

    // ══════════════════════════════════════════════
    //  THE VEIL
    // ══════════════════════════════════════════════

    private CanvasItem _shadow, _motes;
    private PointLight2D _auraLight;

    /// <summary>Fades her and everything that would give her place away: shadow, aura and motes.</summary>
    private void SetVeil(float v)
    {
        if (_puppet != null)
        {
            _puppet.Veil = v;
            _puppet.ShowVeil();
        }
        _shadow ??= GetNodeOrNull<CanvasItem>("BossShadow");
        _auraLight ??= GetNodeOrNull<PointLight2D>("BossAura");
        _motes ??= GetNodeOrNull<CanvasItem>("BossAmbientFx");
        if (_shadow != null) _shadow.SelfModulate = new Color(1, 1, 1, 1f - v);
        if (_auraLight != null) _auraLight.Enabled = v < 0.6f;
        if (_motes != null) _motes.SelfModulate = new Color(1, 1, 1, 1f - v);
    }

    private void Vanish(Vector2 to)
    {
        if (Moulted) ShedSkin();
        _veiled = true;
        CollisionLayer = 0u;
        StopTouching();
        GlobalPosition = to;
        SetVeil(1f);
    }

    // ── The Moulted Weaver's skin ──

    private WeaverHusk _husk;
    private WeaverHusk Husk => _husk != null && IsInstanceValid(_husk) && !_husk.IsGone ? _husk : null;
    /// <summary>The second half of a Moulted Weaver's Veil Step: the warning and the fan of the skin.</summary>
    private bool HuskTurn => Moulted && Runner is { Stage: AttackRunner.RunStage.Steps, StepIndex: >= 4 } run && Move(run) == "veil_step";
    protected override Vector2 AttackFrom => HuskTurn && Husk is { } skin ? skin.GlobalPosition : GlobalPosition;
    protected override Player.HurtCause TouchCause => HuskTurn ? Player.HurtCause.OfBoss(ScreenName, "") : base.TouchCause;   // she herself, not the skin
    public override Player.HurtCause AttackCause => HuskTurn ? Player.HurtCause.OfBoss(ScreenName, "husk") : base.AttackCause;

    private void ShedSkin()
    {
        if (GetParent() is not Node2D parent) return;
        _husk = new WeaverHusk { Mother = this, Legs = _puppet?.LegsNow() ?? [], Flipped = Sprite?.FlipH == true, Damage = _puppet?.Damage ?? 0 };
        parent.AddChild(_husk);
        _husk.GlobalPosition = GlobalPosition;
    }

    /// <summary>Broken in time: its fan doesn't come, and it counts like a parry.</summary>
    public void OnHuskBroken()
    {
        if (HuskTurn) FinishDecal();
        AddBreak(ParryBreak);
    }

    private void EndHusk()
    {
        Husk?.Fade();
        _husk = null;
    }

    public override void Emit(AttackRunner run, EmitterDef e, int burst)
    {
        if (!HuskTurn) { base.Emit(run, e, burst); return; }
        if (Husk == null) return;
        base.Emit(run, e, burst);
        EndHusk();
    }

    /// <summary>Back in the world: hittable at once, but she touches the hero only once they have stepped off.</summary>
    private void Appear()
    {
        if (!_veiled) return;
        _veiled = false;
        CollisionLayer = _normalLayer;
        TouchWhenClear(StepOffTime);
        _veilOut = 0.15f;
        Pose(Puppets.WeaverPuppet.Pose.Crouch);
        ImpactSquash(new Vector2(1.15f, 0.88f));
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossRush, 0.05f, -2f);
    }

    /// <summary>Motes drawn into the spot she will step out of.</summary>
    private void SpawnVoidMotes(Vector2 at)
    {
        var scene = GetTree().CurrentScene;
        if (scene == null) return;
        var fx = new CpuParticles2D
        {
            Amount = 22,
            Lifetime = 0.45,
            OneShot = true,
            Explosiveness = 0.2f,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Ring,
            EmissionRingRadius = 34.0f,
            EmissionRingInnerRadius = 26.0f,
            RadialAccelMin = -160.0f,
            RadialAccelMax = -120.0f,
            Gravity = Vector2.Zero,
            ScaleAmountMin = 2.0f,
            ScaleAmountMax = 3.5f,
            Color = new Color(0.55f, 0.25f, 0.95f, 0.9f),
            ZIndex = 3
        };
        scene.AddChild(fx);
        fx.GlobalPosition = at;
        fx.Emitting = true;
        GetTree().After(0.9, () => { if (IsInstanceValid(fx)) fx.QueueFree(); });
    }

    // ══════════════════════════════════════════════
    //  TELEGRAPHS
    // ══════════════════════════════════════════════

    public override void TelegraphBegin(AttackRunner run, TelegraphDef t)
    {
        base.TelegraphBegin(run, t);
        Velocity = Vector2.Zero;
        _squashLeft = 0f;
        Vector2 hero = HasPlayer ? Target.GlobalPosition : GlobalPosition + Vector2.Down * 80f;
        switch (Move(run))
        {
            case "veil_step" when HuskTurn:   // she stands and holds the thread
                if (Husk == null) { FinishDecal(); break; }
                Husk.Wake();
                if (CurrentDecal != null) CurrentDecal.ConeHalfAngleDeg = (((EmitStep)run.Attack.Steps[run.StepIndex + 1]).Def.Count - 1) / 2f * FanStepDeg + 6f;
                Pose(Puppets.WeaverPuppet.Pose.Crouch);
                if (_puppet != null) { _puppet.Squash = new Vector2(1.04f, 0.97f); _puppet.SpinneretGlow = 1f; }
                break;
            case "veil_step" when t.Shape == TelegraphShape.Custom:
            {
                Vector2 to = VeilSpot(Arena(140f), GlobalPosition, hero, run.Params);
                run.State = to;
                _mark = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Ring, to, VeilFade + VeiledTime, SilkFx.Violet);
                _mark.Radius = 34f;
                _mark.ExternalProgress = 0f;
                SpawnVoidMotes(to);
                Pose(Puppets.WeaverPuppet.Pose.Crouch);
                if (_puppet != null) { _puppet.Squash = new Vector2(0.8f, 1.15f); _puppet.Eyes = 1f; }
                break;
            }
            case "veil_step":   // the aimed fan: the cone is as wide as the fan
                if (CurrentDecal != null) CurrentDecal.ConeHalfAngleDeg = (FanTears(run) - 1) / 2f * FanStepDeg + 6f;
                Pose(Puppets.WeaverPuppet.Pose.Rear);
                if (_puppet != null) { _puppet.Squash = new Vector2(0.94f, 1.08f); _puppet.Eyes = 0.8f; }
                break;
            case "silk_snare":
                Pose(Puppets.WeaverPuppet.Pose.Rear);
                if (_puppet != null) { _puppet.Squash = new Vector2(0.9f, 1.12f); _puppet.SpinneretGlow = 1f; }
                break;
            case "spindle_spiral":
            {
                int arms = run.Attack.Steps[1] is EmitStep e ? e.Def.Count : 2;
                StartSpin(run, arms, 0.7f);
                break;
            }
            case "widows_crown":
                StartSpin(run, CrownSpiral.Count, 1f);
                break;
            case "egg_clutch":
                Pose(Puppets.WeaverPuppet.Pose.Crouch);
                if (_puppet != null) { _puppet.Pulse = 1f; _puppet.SpinneretGlow = 0.8f; _puppet.Squash = new Vector2(1.08f, 0.94f); }
                break;
            case "loom_lattice":
            {
                int perSet = Mathf.RoundToInt((t.Duration - ThreadHold) / ThreadStagger) / 2;
                foreach (var (a, b) in LatticeLines(Arena(Systems.Room.WallThickness), hero, perSet, run.Params))
                {
                    var thread = new LoomThread { A = a, B = b };
                    GetTree().CurrentScene.AddChild(thread);
                    _threads.Add(thread);
                }
                if (_puppet != null) { _puppet.Eyes = 1f; _puppet.SpinneretGlow = 1f; }
                break;
            }
        }
    }

    private static int FanTears(AttackRunner run)
    {
        foreach (var s in run.Attack.Steps) if (s is EmitStep e) return e.Def.Count;
        return 5;
    }

    /// <summary>The spiral's start angle and direction come from the params stream; the rune shows the direction.</summary>
    private void StartSpin(AttackRunner run, int arms, float eyes)
    {
        run.SpinBase = P(run.Params, 0) * Mathf.Tau;
        run.SpinDir = P(run.Params, 1) < 0.5f ? 1f : -1f;
        EndRune();
        _rune = new SpinRune { Direction = run.SpinDir, Arms = arms };
        GetTree().CurrentScene.AddChild(_rune);
        _rune.GlobalPosition = GlobalPosition;
        if (_puppet != null)
        {
            _puppet.SpinDir = run.SpinDir;
            _puppet.Eyes = eyes;
            _puppet.Squash = new Vector2(1.06f, 0.96f);
        }
        Pose(Puppets.WeaverPuppet.Pose.Spin);
    }

    public override void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked)
    {
        if (HuskTurn && Husk == null) return;   // broken: nothing aims any more
        base.TelegraphTick(run, t, remaining, locked);
        float elapsed = t.Duration - remaining;
        switch (Move(run))
        {
            case "veil_step" when t.Shape == TelegraphShape.Custom:
                SetVeil(Mathf.Clamp(elapsed / t.Duration, 0f, 1f) * 0.92f);
                ShowMark(elapsed);
                break;
            case "loom_lattice":
            {
                float allIn = _threads.Count * ThreadStagger;
                for (int i = 0; i < _threads.Count; i++)
                {
                    var thread = _threads[i];
                    float shown = Mathf.Clamp(elapsed / ThreadStagger - i, 0f, 1f);
                    if (thread.Shown <= 0f && shown > 0f) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossRush, 0.05f, -8f);
                    thread.Shown = shown;
                    thread.Charge = Mathf.Clamp((elapsed - allIn) / ThreadHold, 0f, 1f);
                }
                break;
            }
        }
    }

    private void ShowMark(float elapsed)
    {
        if (_mark != null && IsInstanceValid(_mark)) _mark.ExternalProgress = elapsed / (VeilFade + VeiledTime);
    }

    // ══════════════════════════════════════════════
    //  CUSTOM STEPS
    // ══════════════════════════════════════════════

    public override bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
    {
        Velocity = Vector2.Zero;   // the spine leaves custom steps alone; knockback must not build into drift
        switch (step.Name)
        {
            case "veil":
                if (elapsed == 0f) Vanish(run.State is Vector2 to ? to : GlobalPosition);
                ShowMark(VeilFade + elapsed);
                if (elapsed + 1e-4f < VeiledTime) return false;
                EndMark();
                Appear();
                return true;
            case "webs": CastWebs(run); return true;
            case "eggs": LayEggs(run); return true;
            case "glide": return Glide(run, elapsed);
            case "pluck": return Pluck(run, elapsed);
            case "crown": return Crown(run, elapsed);
        }
        return true;
    }

    // ── Silk Snare ──

    private void CastWebs(AttackRunner run)
    {
        ImpactSquash(new Vector2(1.12f, 0.9f));
        Pose(Puppets.WeaverPuppet.Pose.Normal, 0f);
        if (GetParent() is not Node2D parent) return;
        Vector2 hero = HasPlayer ? Target.GlobalPosition : GlobalPosition;
        int count = Mathf.Min(MaxWebs, 2 + (PhaseIndex >= 1 ? 1 : 0) + (AttackTier >= 2 ? 1 : 0));
        Rect2 area = Arena(110f);
        for (int i = 0; i < count; i++)
        {
            Vector2 at = hero;
            // One on the hero, the rest around them
            if (i > 0) at += Vector2.FromAngle((P(run.Params, 0) + (i - 1f) / Mathf.Max(1, count - 1)) * Mathf.Tau) * (110f + P(run.Params, i) * 80f);
            while (LiveWebs(out var oldest) >= MaxWebs) oldest.Dissolve();
            var web = new WebZone
            {
                Spin = Rng.Fx.RandfRange(0f, Mathf.Tau),
                Radius = PhaseIndex >= 1 ? 78f : 68f,
                SlowFactor = AttackTier >= 2 ? 0.40f : WebSlow,
                ActiveTime = run.Attack.Id == "silk_snare2" ? 7.0 : 5.5
            };
            parent.AddChild(web);
            web.GlobalPosition = at.Clamp(area.Position, area.End);
        }
    }

    /// <summary>Webs still holding (fading ones don't count) and the oldest of them.</summary>
    private int LiveWebs(out WebZone oldest)
    {
        oldest = null;
        int n = 0;
        foreach (var node in GetTree().GetNodesInGroup("boss_webs"))
            if (node is WebZone { IsGone: false } web && !web.IsQueuedForDeletion())
            {
                oldest ??= web;
                n++;
            }
        return n;
    }

    // ── Egg Clutch ──

    /// <summary>Living brood flies plus sacs that may still hatch.</summary>
    private int BroodCount()
    {
        _brood.RemoveAll(f => !IsInstanceValid(f) || f.Dead || f.IsQueuedForDeletion());
        int sacs = 0;
        foreach (var n in GetTree().GetNodesInGroup("boss_sacs"))
            if (n is EggSac { IsDone: false }) sacs++;
        return _brood.Count + sacs;
    }

    protected override bool CanUse(string attackId) => attackId != "egg_clutch" || BroodCount() + EggCount <= MaxBrood;

    private void LayEggs(AttackRunner run)
    {
        ImpactSquash(new Vector2(0.9f, 1.12f));
        if (GetParent() is not Node2D parent) return;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.EggLay);
        Vector2 hero = HasPlayer ? Target.GlobalPosition : GlobalPosition;
        foreach (var at in EggSpots(Arena(92f), hero, run.Params))
        {
            var sac = new EggSac { Mother = this, From = GlobalPosition + new Vector2(0, 24) };
            parent.AddChild(sac);
            sac.GlobalPosition = at;
        }
    }

    public void OnSacPopped(EggSac sac) => AddBreak(FragileBreak);

    private int _hatched;
    public void OnSacHatched(EggSac sac)
    {
        if (IsDead || InTransition || _flyScene == null || GetParent() is not Node2D parent) return;
        if (BroodCount() >= MaxBrood) return;
        var fly = _flyScene.Instantiate<Enemies.BaseEnemy>();
        fly.IsSummon = true;
        fly.SpawnSeed = Systems.RunRng.Fnv1a(Systems.RunRng.Seed, $"brood:f{SpawnFloor}:{_hatched++}") | 1UL;   // 0 would mean "none"
        fly.SpawnFloor = SpawnFloor;
        fly.SpawnDifficulty = SpawnDifficulty;
        fly.Position = parent.ToLocal(sac.GlobalPosition);
        _brood.Add(fly);
        parent.CallDeferred(Node.MethodName.AddChild, fly);
    }

    // ── Loom Lattice ──

    /// <summary>She swings along her thread to the far wall; she can be hit on the way but touches nobody.</summary>
    private bool Glide(AttackRunner run, float elapsed)
    {
        if (elapsed == 0f || run.State is not GlideState)
        {
            foreach (var n in GetTree().GetNodesInGroup("boss_webs")) (n as WebZone)?.Dissolve();   // no web may lie in a safe cell
            run.State = new GlideState { From = GlobalPosition, To = LoomAnchor(P(run.Params, 3)) };
            StopTouching();
            if (_puppet != null) { _puppet.OnThread = true; _puppet.Lift = 8f; }
            Pose(Puppets.WeaverPuppet.Pose.Hang);
        }
        var glide = (GlideState)run.State;
        float t = Mathf.Clamp(elapsed / GlideTime, 0f, 1f);
        GlobalPosition = glide.From.Lerp(glide.To, t * t * (3f - 2f * t));
        if (_puppet != null) _puppet.Lift = 8f + 10f * t + Mathf.Sin(t * Mathf.Pi) * 14f;
        if (elapsed + 1e-4f < GlideTime) return false;
        TouchWhenClear(StepOffTime);
        return true;
    }

    /// <summary>A spot along the top wall, never right beside the hero.</summary>
    private Vector2 LoomAnchor(float roll)
    {
        Rect2 room = Arena(0f);
        int first = Mathf.Min(2, (int)(roll * 3f));
        Vector2 at = Vector2.Zero;
        for (int k = 0; k < 3; k++)
        {
            at = room.Position + new Vector2(room.Size.X * (0.25f + 0.25f * ((first + k) % 3)), 122f);
            if (!HasPlayer || at.DistanceTo(Target.GlobalPosition) >= 170f) break;
        }
        return at;
    }

    private bool Pluck(AttackRunner run, float elapsed)
    {
        if (elapsed == 0f)
        {
            foreach (var t in _threads) { t.Shown = 1f; t.Live = true; }
            Systems.CameraShaker.Shake(0.3f);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.SilkSnap, 0.03f);
            ImpactSquash(new Vector2(1.12f, 0.9f));
        }
        // One hit at most: the hero is safe for a second after it. A dash through a live thread is a dodge
        if (HasPlayer && Target is Player.PlayerController pc)
            foreach (var t in _threads)
                if (t.DistanceTo(pc.GlobalPosition) <= LoomThread.HalfWidth + GoliathShockwave.HeroHalfSize)
                {
                    pc.HurtBy(ProjectileDamage, AttackCause);
                    break;
                }
        if (elapsed + 1e-4f < PluckTime) return false;
        EndThreads();
        return true;
    }

    // ── Widow's Crown ──

    private bool Crown(AttackRunner run, float elapsed)
    {
        if (elapsed == 0f || run.State is not CrownState) run.State = new CrownState();
        var s = (CrownState)run.State;

        while (s.Bursts < CrownSpiral.Repeat && s.Bursts * CrownSpiral.Interval <= elapsed + 1e-4f)
        {
            Emit(run, CrownSpiral, s.Bursts);
            s.Bursts++;
        }

        float volleyAt = (s.Volleys + 1) * CrownVolleyEvery;
        if (volleyAt < CrownTime)
        {
            if (!s.Warned && elapsed + 1e-4f >= volleyAt - NeedleLead)
            {
                // The aim is locked as the gold lines appear: they show exactly where the needles will go
                s.Warned = true;
                s.Aim = AngleToPlayer();
                ShowGoldCue();
                if (_puppet != null) _puppet.Eyes = 1f;
                for (int i = -1; i <= 1; i++)
                {
                    var line = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Line, GlobalPosition, NeedleLead, new Color(1f, 0.82f, 0.35f));
                    line.Length = 260f;
                    line.Width = 8f;
                    line.Direction = Vector2.FromAngle(s.Aim + PatternMath.Deg(NeedleStepDeg) * i);
                    line.ExternalProgress = 0f;
                    _aimLines.Add(line);
                }
            }
            foreach (var line in _aimLines)
                if (IsInstanceValid(line)) line.ExternalProgress = 1f - (volleyAt - elapsed) / NeedleLead;
            if (elapsed + 1e-4f >= volleyAt)
            {
                for (int i = -1; i <= 1; i++)
                    SpawnBullet(Vector2.FromAngle(s.Aim + PatternMath.Deg(NeedleStepDeg) * i), NeedleSpeed, BulletKind.Parryable);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.NeedleSting, 0.03f);
                EndAimLines();
                if (_puppet != null) _puppet.Eyes = 0.5f;
                s.Warned = false;
                s.Volleys++;
            }
        }
        return elapsed + 1e-4f >= CrownTime;
    }

    // ══════════════════════════════════════════════
    //  CLEANING UP
    // ══════════════════════════════════════════════

    private void EndMark()
    {
        if (_mark != null && IsInstanceValid(_mark)) _mark.Finish();
        _mark = null;
    }

    private void EndRune()
    {
        if (_rune != null && IsInstanceValid(_rune)) _rune.Finish();
        _rune = null;
    }

    private void EndThreads()
    {
        foreach (var t in _threads) if (IsInstanceValid(t)) t.Finish();
        _threads.Clear();
    }

    private void EndAimLines()
    {
        foreach (var l in _aimLines) if (IsInstanceValid(l)) l.Finish();
        _aimLines.Clear();
    }

    /// <summary>Cut short (Break, phase change, death), wherever in the move she was: solid, hittable, nothing left on the floor.</summary>
    public override void Cancelled(AttackRunner run)
    {
        base.Cancelled(run);
        EndMark();
        EndRune();
        EndThreads();
        EndAimLines();
        EndHusk();
        Appear();
        _veilOut = 0f;
        SetVeil(0f);
        TouchWhenClear(StepOffTime);
        ResetLooks();
    }

    private void ClearSilk()
    {
        foreach (var n in GetTree().GetNodesInGroup("boss_webs")) (n as WebZone)?.Dissolve();
        foreach (var n in GetTree().GetNodesInGroup("boss_sacs")) (n as EggSac)?.Wither();
    }

    protected override void OnPhaseStart(int phase)
    {
        ClearSilk();
        StopTouching();   // she hangs over the floor: nobody bumps into an empty spot
        if (_puppet == null) return;
        _puppet.Tint = Moulted ? new Color(1f, 1f - 0.04f * phase, 1f - 0.07f * phase) : phase >= 2 ? new Color(1.0f, 0.72f, 0.88f) : new Color(1.0f, 0.88f, 1.0f);
        _puppet.Damage = phase;
        _puppet.OnThread = true;
        _puppet.Eyes = 1f;
        Pose(Puppets.WeaverPuppet.Pose.Hang);
        var climb = CreateTween();
        climb.TweenMethod(Callable.From<float>(h => { if (InTransition) _puppet.Lift = h; }), 5f, 54f, 0.5)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }

    protected override void OnTransitionEnd(int phase)
    {
        ResetLooks();
        TouchWhenClear(StepOffTime);
        Pose(Puppets.WeaverPuppet.Pose.Crouch, 0.3f);
        ImpactSquash(new Vector2(1.2f, 0.82f));
        Systems.CameraShaker.Shake(0.25f);
    }

    protected override void OnBreakStart()
    {
        ResetLooks();
        Pose(Puppets.WeaverPuppet.Pose.Crouch);
        if (_puppet != null) { _puppet.Eyes = 0f; _puppet.Squash = new Vector2(1.15f, 0.85f); }
    }

    protected override void OnBreakEnd() => ResetLooks();

    public override void DebugKill()
    {
        Appear();   // hits do nothing while she is veiled
        base.DebugKill();
    }

    protected override void Die()
    {
        ClearSilk();
        foreach (var fly in _brood)
        {
            if (!IsInstanceValid(fly)) continue;
            // Hatched this very frame: not in the scene yet, and it never will be
            if (!fly.IsInsideTree()) { fly.QueueFree(); continue; }
            fly.SetPhysicsProcess(false);   // it neither chases nor touches anyone while it fades
            var fade = fly.CreateTween();
            fade.TweenProperty(fly, "modulate:a", 0.0f, 0.3);
            fade.TweenCallback(Callable.From(fly.QueueFree));
        }
        _brood.Clear();
        base.Die();
    }

    public override System.Func<LoosePart[]>[] FinaleParts() => _puppet?.Parts() ?? [];

    public override void _ExitTree()
    {
        // Her floor signs live in the scene, not under her: take them along if she is removed mid-move
        foreach (var t in _threads) if (IsInstanceValid(t)) t.QueueFree();
        _threads.Clear();
        if (_rune != null && IsInstanceValid(_rune)) _rune.QueueFree();
        _rune = null;
        if (_husk != null && IsInstanceValid(_husk)) _husk.QueueFree();
        _husk = null;
        base._ExitTree();
    }

    // ── Debug / test helpers ──

    /// <summary>"pose:eyes:lift:veil" as the rig shows them.</summary>
    public string DebugRig() => _puppet == null ? "" :
        System.FormattableString.Invariant($"{_puppet.CurrentPose}:{_puppet.EyesNow:0.00}:{_puppet.Lift:0}:{_puppet.Veil:0.00}");
    public bool DebugVeiled() => _veiled;
    public bool DebugHuskTurn() => HuskTurn;
    /// <summary>The abdomen's size and swing right now ("scale,px").</summary>
    public string DebugAbdomen() => _puppet == null ? "" : System.FormattableString.Invariant($"{_puppet.AbdomenScale:0.00},{_puppet.AbdomenLag:0.0}");
    public int DebugBrood() => BroodCount();
    public bool DebugCanUse(string id) => CanUse(id);
}
