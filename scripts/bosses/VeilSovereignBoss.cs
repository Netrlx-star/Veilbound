using System.Collections.Generic;
using Godot;
using Veilbound.Bosses.Spine;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 3 boss: the Veil Sovereign, a winged judge with two blades guarding the Victory Portal. Built on
/// the shared boss spine (<see cref="SpineBoss"/>): its moves are data. Three phases (100 / 70 / 40% HP)
/// and a last stand at 10%.
/// <list type="bullet">
/// <item><b>Blade Sweep</b>: a red cone, a gold flash and "ting", then a heavy strike; a blade hero can
///       parry it by slashing the Sovereign during the warning. Two in a row from phase 2.</item>
/// <item><b>Blade Charge</b>: a body-wide lane, then a charge that passes through the hero; hitting a wall
///       leaves it Exposed 1.3 s (0.7 s if it missed), and a ring with a gap bursts where it stopped.</item>
/// <item><b>Orbital Rings</b>: rings of tears whose gap drifts at most 2 tears; three rings with fragile
///       tears from phase 2.</item>
/// <item>Phase 2, "Ascends": <b>Judgement Lances</b>, five circles laid one by one under the hero, each
///       struck 0.9 s after it appears.</item>
/// <item>Phase 3, "Eclipse": <b>Verdict Wall</b>, two waves of feathers from one wall to the other with a
///       lit lane to stand in (Exposed 1.4 s at the wall), and <b>Triple Verdict</b>, three charges in a row
///       (Exposed 1.5 s).</item>
/// <item>Last stand, <b>Last Rite</b>: it kneels in the middle of the room and sends out slow rings until it
///       dies, taking +50% damage.</item>
/// </list>
/// </summary>
public partial class VeilSovereignBoss : SpineBoss
{
    public override Systems.HitMaterial Material => Systems.HitMaterial.Metal;

    public const string BossName = "THE VEIL SOVEREIGN";
    private const int EclipsePhase = 2, LastRitePhase = 3;

    private static readonly Color Gold = new(1.0f, 0.82f, 0.30f), Ember = new(1.0f, 0.45f, 0.30f);

    public override string DisplayName => BossName;
    protected override Color DeathColor => new(1.0f, 0.85f, 0.35f);
    protected override Color AuraTint => PhaseIndex >= EclipsePhase ? Ember : Gold;

    /// <summary>Golden motes drifting down like feathers from the Sovereign's wings.</summary>
    protected override CpuParticles2D CreateAmbientFx()
    {
        var fx = MakeMotes(new Color(1.0f, 0.88f, 0.5f), new Vector2(0, 22), 46f, 18);
        fx.Direction = new Vector2(0, 1);
        fx.Spread = 60f;
        fx.Lifetime = 2.6;
        return fx;
    }

    public override string GetIntroSubtitle(int attackTier) => attackTier switch
    {
        >= 2 => "Ascended Monarch · The Veil Unmade",
        1 => "Gilded Judge of the Veil Core",
        _ => "Sovereign of the Veil Core"
    };

    // ── Move numbers (the audit and the tests read these) ──
    public const float BaseHealth = 480f;   // tuned with tests/game/test_boss_fights.gd
    public const float GuardSeconds = 60f;
    public const float SweepRadius = 175.0f;
    public const float SweepHalfAngle = 1.31f;   // ~75 degrees each side
    public const float ChargeSpeed = 580.0f;
    public const float ChargeTime = 0.85f;
    public const float ChargeWindup = 0.7f;
    public const float ChargeAimLock = 0.3f;      // the lane stops tracking this long before launch
    public const float TripleWindup = 0.5f;
    public const float ImpactRingDelay = 0.4f;    // crack flash before the impact ring (0.6 s to impact even at 1.74× bullet speed)
    public const float RingsWindup = 0.6f;
    /// <summary>Most tears the ring gap may move between consecutive rings.</summary>
    public const int MaxRingGapDrift = 2;
    public const float LanceWindup = 0.4f;
    public const int LanceCount = 5;
    public const float LanceEvery = 0.35f;
    /// <summary>From a circle appearing to the lance striking it.</summary>
    public const float LanceLead = 0.9f;
    public const float LanceRadius = 40f;
    public const float VerdictGlide = 0.6f;
    public const float VerdictWindup = 1.0f;
    public const float WaveEvery = 0.9f;
    public const float FeatherSpeed = 220f;
    /// <summary>Free height between the feathers above and below a safe lane.</summary>
    public const float LaneWidth = 110f;
    /// <summary>Rows of feathers are this close, so nobody slips through anywhere but the lane.</summary>
    public const float FeatherSpacing = 37f;
    /// <summary>After a charge or a glide it doesn't touch the hero until they step off, at most this long.</summary>
    public const float StepOffTime = 2.0f;

    public const float DefaultBodyRadius = 24f;
    private float BodyRadius => (CollisionShape?.Shape as CircleShape2D)?.Radius ?? DefaultBodyRadius;

    // Ember, not gold: a gold tear means "parry me", a violet one "pop me"
    private static Texture2D _tearTexture, _featherTexture;
    protected override Texture2D BulletTexture => _tearTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(7, new Color(1.0f, 0.50f, 0.22f));
    protected override float FirstAttackDelay => 1.8f;

    private int _sweepDamage = 2;
    private int _sweepSide = 1;
    private SovereignSweep _sweepFx;
    private VerdictLanes _lanes;
    private Puppets.SovereignPuppet _puppet;
    private Rig.AfterimagePool _afterimages;
    private float _afterimageTimer, _squashLeft;
    private bool _wasAttacking, _wasRecovering;
    private Vector2 _riteFrom;
    private float _riteTime;

    private sealed class ChargeState { public Vector2 From, Dir; public bool HitHero; }
    private sealed class LanceState { public readonly List<TelegraphDecal> Circles = new(); public int Struck; }
    private sealed class VerdictState { public Vector2 From, To; public float[] Lanes; }

    protected override void EnemyReady()
    {
        MaxHealth = BaseHealth;
        CurrentHealth = MaxHealth;
        MoveSpeed = 55.0f;
        ContactDamage = 2.0f;
        AttachPuppet();
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _sweepDamage = Systems.DifficultyScaler.ScaleIntegerDamage(2.0f, floor, mode);
        base.OnDifficultyScaled(floor, mode);
    }

    // ══════════════════════════════════════════════
    //  THE MOVES, AS DATA
    // ══════════════════════════════════════════════

    protected override BossDef BuildDef(int tier) => Build(tier, BodyRadius);

    /// <summary>The Sovereign's moves and phases at an attack tier (also used by the startup audit).</summary>
    public static BossDef Build(int tier, float bodyRadius = DefaultBodyRadius)
    {
        int ringCount = tier >= 2 ? 24 : 20;
        float cadence = tier >= 2 ? 0.8f : tier == 1 ? 0.9f : 1.0f;

        AttackDef Sweep(string id, float recovery, params float[] windups)
        {
            var steps = new List<AttackStep>();
            foreach (float w in windups)
            {
                // Aimed when it starts (the cone doesn't follow), parryable the whole windup
                steps.Add(new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, w, LockBefore: w, Parryable: true, GoldCueLead: 0.25f, Cue: Systems.SfxType.WarnBlade)));
                steps.Add(new CustomStep("sweep_strike", 0.1f, Damaging: true));
            }
            return new AttackDef(id, steps, recovery, MaxRange: SweepRadius + 40f, Melee: true, ParamDraws: 1);
        }

        AttackDef Charge(string id, int charges, float windup, float aimLock, float exposed)
        {
            var steps = new List<AttackStep>();
            for (int i = 0; i < charges; i++)
            {
                steps.Add(new TelegraphStep(new TelegraphDef(TelegraphShape.Line, windup, LockBefore: aimLock,
                    Width: bodyRadius * 2f, Length: ChargeSpeed * ChargeTime + bodyRadius, Aimed: true, Cue: Systems.SfxType.WarnCharge)));
                steps.Add(new CustomStep("charge", ChargeTime + 0.05f, Damaging: true, NominalSeconds: ChargeTime));
            }
            steps.Add(new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, ImpactRingDelay, Radius: 40f, Cue: Systems.SfxType.WarnRing)));
            steps.Add(new EmitStep(new EmitterDef(10, 360f, AimMode.Absolute, 170f, GapWidth: 2, Gap: GapMode.FacingPlayer)));
            return new AttackDef(id, steps, Recovery: exposed, ExposedTime: exposed, Signature: true, ParamDraws: 1);
        }

        AttackDef Rings(string id, int rings, int fragileEvery) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, RingsWindup, Radius: 52f, Cue: Systems.SfxType.WarnRing)),
            new EmitStep(new EmitterDef(ringCount, 360f, AimMode.Absolute, 150f, Repeat: rings, Interval: 0.6f,
                GapWidth: 3, Gap: GapMode.Drift, MaxGapDrift: MaxRingGapDrift, FragileEvery: fragileEvery)),
        }, Recovery: 1.0f, ParamDraws: 4);

        float lances = (LanceCount - 1) * LanceEvery + LanceLead;
        return new BossDef("veil_sovereign", BossName,
            new[]
            {
                Sweep("sweep", 0.9f, 0.75f),
                Sweep("sweep2", 1.0f, 0.65f, 0.55f),
                Charge("charge", 1, ChargeWindup, ChargeAimLock, 1.3f),
                Charge("triple_verdict", 3, TripleWindup, 0.25f, 1.5f),
                Rings("rings", 2, 0),
                Rings("rings3", 3, (ringCount - 3) / 4),   // four fragile tears in each ring
                new AttackDef("judgement_lances", new AttackStep[]
                {
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, LanceWindup, Cue: Systems.SfxType.WarnSky)),
                    new CustomStep("lances", lances + 0.1f, Damaging: true, NominalSeconds: lances, MarkerLead: LanceLead),   // every lance has its own circle
                }, Recovery: 0.8f, ParamDraws: 1),
                new AttackDef("verdict_wall", new AttackStep[]
                {
                    new CustomStep("wall_glide", VerdictGlide + 0.1f, NominalSeconds: VerdictGlide),   // the lanes show from here on
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, VerdictWindup, Cue: Systems.SfxType.WarnWall)),
                    new CustomStep("feathers", WaveEvery + 0.1f, Damaging: true, NominalSeconds: WaveEvery),
                }, Recovery: 1.4f, ExposedTime: 1.4f, Signature: true, ParamDraws: 4),
                new AttackDef("last_rite", new AttackStep[]
                {
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, RingsWindup, Radius: 52f, Cue: Systems.SfxType.WarnRing)),
                    new EmitStep(new EmitterDef(16, 360f, AimMode.Absolute, 120f, Repeat: 5, Interval: 1.1f,
                        GapWidth: 4, Gap: GapMode.Drift, MaxGapDrift: 1)),
                }, Recovery: 0.5f, ParamDraws: 5),
            },
            new[]
            {
                new PhaseDef(1.0f, new[] { "sweep", "sweep", "charge", "rings" }, Rest: 0.5f * cadence),
                new PhaseDef(0.7f, new[] { "sweep2", "sweep2", "charge", "rings3", "judgement_lances", "judgement_lances" }, Rest: 0.45f * cadence,
                    TransitionTime: 1.2f, Banner: "THE SOVEREIGN ASCENDS", BannerSub: "Keep moving under the lances"),
                new PhaseDef(0.4f, new[] { "sweep2", "judgement_lances", "rings3", "verdict_wall", "verdict_wall", "triple_verdict", "triple_verdict" }, Rest: 0.4f * cadence,
                    TransitionTime: 1.4f, Banner: "ECLIPSE OF THE VEIL", BannerSub: "Stand in the white lane"),
                new PhaseDef(0.1f, new[] { "last_rite" }, Rest: 0.3f,
                    TransitionTime: 1.0f, Banner: "LAST RITE", BannerSub: "It kneels · Slip through the gaps", AlwaysOpen: true),
            }, BaseHealth, GuardSeconds);
    }

    /// <summary>
    /// Middles of Verdict Wall's two safe lanes: the first 30-100 px from the hero (everyone has to move, but
    /// not far), the second half a lane to a whole one further, always inside the room. Pure, for the tests.
    /// </summary>
    public static float[] SafeLanes(Rect2 room, float heroY, float[] p)
    {
        float top = room.Position.Y + LaneWidth / 2f, bottom = room.End.Y - LaneWidth / 2f;
        float Step(float from, float by) => from + by >= top && from + by <= bottom ? from + by : Mathf.Clamp(from - by, top, bottom);
        float first = Step(Mathf.Clamp(heroY, top, bottom), (P(p, 0) < 0.5f ? -1f : 1f) * (30f + 70f * P(p, 1)));
        return new[] { first, Step(first, (P(p, 2) < 0.5f ? -1f : 1f) * LaneWidth * (0.5f + 0.5f * P(p, 3))) };
    }

    /// <summary>Heights of one wave's feathers: rows from the lane's edges out to the walls. Pure, for the tests.</summary>
    public static List<float> FeatherRows(Rect2 room, float lane)
    {
        const float r = PatternMath.TearRadius;
        float top = room.Position.Y + r + 1f, bottom = room.End.Y - r - 1f;
        var rows = new List<float>();
        foreach (float way in new[] { -1f, 1f })
        {
            float edge = way < 0f ? top : bottom, y = lane + way * (LaneWidth / 2f + r);
            for (; (edge - y) * way >= 0f; y += way * FeatherSpacing) rows.Add(y);
            // The last row may leave a pocket at the wall wide enough to hide in: close it
            if ((edge - (y - way * FeatherSpacing)) * way > 10f && (edge - lane) * way >= LaneWidth / 2f + r) rows.Add(edge);
        }
        return rows;
    }

    // ══════════════════════════════════════════════
    //  LOOKS: the rig
    // ══════════════════════════════════════════════

    private void AttachPuppet()
    {
        if (Sprite == null) return;
        _puppet = new Puppets.SovereignPuppet { Name = "SovereignPuppet", ShowBehindParent = true, Rim = OutlineColor };
        Sprite.AddChild(_puppet);
        _afterimages = new Rig.AfterimagePool { Tint = new Color(1.0f, 0.82f, 0.45f, 0.5f) };
        AddChild(_afterimages);
    }

    /// <summary>Entrance: the Sovereign glides down from above with its wings spread wide.</summary>
    protected override void PlayEntrance()
    {
        if (_puppet == null) { base.PlayEntrance(); return; }
        _puppet.Lift = 220f;
        _puppet.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.3f);
        CreateTween().TweenMethod(Callable.From<float>(h => _puppet.Lift = h), 220f, 0f, 1.1)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private void Pose(Puppets.SovereignPuppet.Pose pose, float seconds = Puppets.SovereignPuppet.Hold) => _puppet?.SetPose(pose, seconds);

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
        bool rite = PhaseIndex >= LastRitePhase;
        _puppet.Squash = rite ? new Vector2(1.08f, 0.88f) : Vector2.One;
        _puppet.Lift = 0f;
        _puppet.Halo = rite ? 1f : 0f;
        Pose(rite ? Puppets.SovereignPuppet.Pose.Kneel : Puppets.SovereignPuppet.Pose.Guard);
    }

    protected override void IdleMove(float dt)
    {
        Velocity = Vector2.Zero;
        if (!HasPlayer || PhaseIndex >= LastRitePhase) return;
        // Close in to sweep range, but don't hug the player
        Vector2 toPlayer = Target.GlobalPosition - GlobalPosition;
        if (toPlayer.Length() > 130.0f) Velocity = toPlayer.Normalized() * MoveSpeed;
        if (Sprite != null) Sprite.FlipH = toPlayer.X < 0;
    }

    protected override void LateTick(float dt)
    {
        if (_squashLeft > 0f)
        {
            _squashLeft -= dt;
            if (_squashLeft <= 0f && _puppet != null) _puppet.Squash = PhaseIndex >= LastRitePhase ? new Vector2(1.08f, 0.88f) : Vector2.One;
        }

        // Last Rite: to the middle of the room as it kneels, and nothing moves it from there
        if (PhaseIndex >= LastRitePhase)
        {
            _riteTime += dt;
            float t = Mathf.Clamp(_riteTime / 0.6f, 0f, 1f);
            GlobalPosition = _riteFrom.Lerp(Arena(0f).GetCenter(), t * t * (3f - 2f * t));
            Velocity = Vector2.Zero;
        }

        // The recovery starts: an Exposed Sovereign sags where its move left it
        bool recovering = Runner?.Stage == AttackRunner.RunStage.Recovery;
        if (recovering && !_wasRecovering && PhaseIndex < LastRitePhase && _puppet != null)
        {
            _puppet.Halo = 0f;
            if (IsExposed) Pose(Puppets.SovereignPuppet.Pose.Kneel);
            else if (_puppet.CurrentPose != Puppets.SovereignPuppet.Pose.Strike) Pose(Puppets.SovereignPuppet.Pose.Guard);
        }
        _wasRecovering = recovering;

        // A move that ended normally leaves no pose behind (a cancelled one resets in Cancelled)
        bool attacking = Runner != null;
        if (_wasAttacking && !attacking && !IsStaggered && !InTransition) ResetLooks();
        _wasAttacking = attacking;
    }

    /// <summary>Copies of the whole figure left behind while it rushes.</summary>
    private void Trail(float dt)
    {
        _afterimageTimer -= dt;
        if (_afterimageTimer > 0f) return;
        _afterimageTimer = 0.04f;
        _afterimages?.SpawnAs(Sprite, Systems.AssetGenerator.SovereignWholeTexture(PhaseIndex >= EclipsePhase));
    }

    // ══════════════════════════════════════════════
    //  TELEGRAPHS
    // ══════════════════════════════════════════════

    public override void TelegraphBegin(AttackRunner run, TelegraphDef t)
    {
        base.TelegraphBegin(run, t);
        Velocity = Vector2.Zero;
        switch (run.Attack.Id)
        {
            case "sweep" or "sweep2":
                _sweepFx?.Cancel();
                _sweepFx = new SovereignSweep { Name = "SweepFx", Radius = SweepRadius, HalfAngle = SweepHalfAngle, AimAngle = run.Aim };
                AddChild(_sweepFx);
                _sweepSide = -_sweepSide;   // the second sweep comes back the other way
                Pose(Puppets.SovereignPuppet.Pose.WindUp);
                break;
            case "charge" or "triple_verdict" when t.Shape == TelegraphShape.Line:
                Pose(Puppets.SovereignPuppet.Pose.Lunge);
                if (_puppet != null) _puppet.Squash = new Vector2(0.88f, 1.1f);
                _squashLeft = 0f;
                break;
            case "judgement_lances":
                Pose(Puppets.SovereignPuppet.Pose.Raise);
                if (_puppet != null) _puppet.Halo = 1f;
                break;
            case "rings" or "rings3" or "verdict_wall":
                Pose(Puppets.SovereignPuppet.Pose.Spread);
                if (_puppet != null) _puppet.Halo = 1f;
                break;
        }
        AimRig(run);
    }

    private void AimRig(AttackRunner run)
    {
        if (_puppet == null) return;
        _puppet.Aim = run.Aim;
        _puppet.Side = _sweepSide;
    }

    public override void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked)
    {
        base.TelegraphTick(run, t, remaining, locked);
        AimRig(run);
        float progress = 1f - remaining / t.Duration;
        if (_sweepFx != null) _sweepFx.Progress = progress;
        if (run.Attack.Id == "verdict_wall" && LanesLive) _lanes.Charge = progress;
    }

    // ══════════════════════════════════════════════
    //  CUSTOM STEPS
    // ══════════════════════════════════════════════

    public override bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
    {
        Velocity = Vector2.Zero;   // the spine leaves custom steps alone; knockback must not build into drift
        return step.Name switch
        {
            "sweep_strike" => StrikeSweep(run.Aim),
            "charge" => TickCharge(run, elapsed, dt),
            "lances" => Lances(run, elapsed),
            "wall_glide" => GlideToWall(run, elapsed, dt),
            "feathers" => Feathers(run, elapsed),
            _ => true
        };
    }

    // ── Blade Sweep ──

    private bool StrikeSweep(float aim)
    {
        _sweepFx?.Strike();
        _sweepFx = null;
        Systems.CameraShaker.Shake(0.30f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.GreatBlade, 0.03f);
        Pose(Puppets.SovereignPuppet.Pose.Strike, 0.4f);   // the swing plays on into the recovery
        if (HasPlayer && Target is Player.PlayerController pc)
        {
            Vector2 toPlayer = pc.GlobalPosition - GlobalPosition;
            if (toPlayer.Length() <= SweepRadius + GoliathShockwave.HeroHalfSize &&
                Mathf.Abs(Mathf.AngleDifference(aim, toPlayer.Angle())) <= SweepHalfAngle)
                pc.HurtBy(_sweepDamage, AttackCause); // the dash's i-frames still protect
        }
        return true;
    }

    // ── Blade Charge, Triple Verdict ──

    /// <summary>
    /// The charge hurts by itself instead of by bumping into the hero: it passes through them (once per
    /// charge), so it always covers its whole lane and never shoves anyone along.
    /// </summary>
    private bool TickCharge(AttackRunner run, float elapsed, float dt)
    {
        if (elapsed == 0f)
        {
            run.State = new ChargeState { From = GlobalPosition, Dir = Vector2.FromAngle(run.Aim) };
            StopTouching();
            _afterimageTimer = 0f;
            ImpactSquash(new Vector2(1.2f, 0.85f), 0.2f);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossRush, 0.05f, 2f);
        }
        var s = (ChargeState)run.State;

        if (!s.HitHero && HasPlayer && Target is Player.PlayerController pc &&
            pc.GlobalPosition.DistanceTo(GlobalPosition) <= BodyRadius + GoliathShockwave.HeroHalfSize)
        {
            s.HitHero = true;
            TouchPlayer(pc);
        }

        // A wall in front stops it, and so does one that has pushed it out of its painted lane;
        // brushing along a wall does not
        bool hitWall = Mathf.Abs((GlobalPosition - s.From).Cross(s.Dir)) > 8f;
        for (int i = 0; elapsed > 0f && i < GetSlideCollisionCount(); i++)
            hitWall |= GetSlideCollision(i).GetCollider() is StaticBody2D && GetSlideCollision(i).GetNormal().Dot(s.Dir) < -0.25f;

        if (hitWall || elapsed >= ChargeTime)
        {
            TouchWhenClear(StepOffTime);
            ImpactSquash(hitWall ? new Vector2(0.82f, 1.15f) : Vector2.One);
            if (hitWall)
            {
                Systems.CameraShaker.Shake(0.35f);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.WallCrash, 0.03f);
                SpawnWallChips(GlobalPosition + s.Dir * BodyRadius, -s.Dir);
            }
            else if (run.Attack.Id == "charge") run.OverrideExposed(0.7f);   // blade not stuck in a wall: a shorter opening
            return true;
        }
        // Speed follows the attack clock (Slow/Freeze slow it), so the charge always covers exactly
        // the warned lane: ChargeSpeed × ChargeTime of attack time
        Velocity = s.Dir * ChargeSpeed * run.Scale;
        Trail(dt);
        return false;
    }

    // ── Judgement Lances ──

    private bool Lances(AttackRunner run, float elapsed)
    {
        if (elapsed == 0f) run.State = new LanceState();
        var s = (LanceState)run.State;
        while (s.Circles.Count < LanceCount && elapsed + 1e-4f >= s.Circles.Count * LanceEvery)
        {
            var circle = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Circle,
                HasPlayer ? Target.GlobalPosition : GlobalPosition, LanceLead);
            circle.Radius = LanceRadius;
            circle.ExternalProgress = 0f;
            s.Circles.Add(circle);
        }
        for (int i = s.Struck; i < s.Circles.Count; i++)
        {
            float t = (elapsed - i * LanceEvery) / LanceLead;
            s.Circles[i].ExternalProgress = t;
            if (t + 1e-4f < 1f) continue;
            Strike(s.Circles[i].GlobalPosition);
            s.Circles[i].Finish();
            s.Struck = i + 1;   // they strike in the order they appeared
        }
        return s.Struck >= LanceCount;
    }

    private void Strike(Vector2 at)
    {
        LightPillar.Spawn(this, at, LanceRadius);
        Systems.CameraShaker.Shake(0.18f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossBurst);
        if (HasPlayer && Target is Player.PlayerController pc && pc.GlobalPosition.DistanceTo(at) <= LanceRadius + GoliathShockwave.HeroHalfSize)
            pc.HurtBy(ProjectileDamage, AttackCause);
    }

    // ── Verdict Wall ──

    private bool LanesLive => _lanes != null && IsInstanceValid(_lanes);

    /// <summary>
    /// It glides to the nearer side wall (the other one if the hero stands there) and hangs in the mouth of
    /// the first lane: the way that is safe is also the way to reach it.
    /// </summary>
    private bool GlideToWall(AttackRunner run, float elapsed, float dt)
    {
        if (elapsed == 0f)
        {
            Rect2 room = Arena(Systems.Room.WallThickness);
            Vector2 hero = HasPlayer ? Target.GlobalPosition : room.GetCenter();
            var lanes = SafeLanes(room, hero.Y, run.Params);
            bool left = hero.X < room.GetCenter().X;
            Vector2 At(bool atLeft) => new(atLeft ? room.Position.X + 52f : room.End.X - 52f, lanes[0]);
            if (At(left).DistanceTo(hero) < 190f) left = !left;
            run.State = new VerdictState { From = GlobalPosition, To = At(left), Lanes = lanes };
            EndLanes();
            _lanes = new VerdictLanes { Area = room, FromLeft = left, Lanes = lanes, LaneWidth = LaneWidth, Speed = FeatherSpeed * SpeedMult };
            GetTree().CurrentScene.AddChild(_lanes);
            StopTouching();
            _afterimageTimer = 0f;
            if (Sprite != null) Sprite.FlipH = !left;
            Pose(Puppets.SovereignPuppet.Pose.Spread);
        }
        var s = (VerdictState)run.State;
        float t = Mathf.Clamp(elapsed / VerdictGlide, 0f, 1f);
        GlobalPosition = s.From.Lerp(s.To, t * t * (3f - 2f * t));
        Trail(dt);
        if (elapsed + 1e-4f < VerdictGlide) return false;
        TouchWhenClear(StepOffTime);
        return true;
    }

    private bool Feathers(AttackRunner run, float elapsed)
    {
        var s = (VerdictState)run.State;
        if (elapsed == 0f) LaunchWave(s.Lanes[0]);
        if (elapsed + 1e-4f < WaveEvery) return false;
        LaunchWave(s.Lanes[1]);
        return true;
    }

    private void LaunchWave(float lane)
    {
        Rect2 room = Arena(Systems.Room.WallThickness);
        bool fromLeft = GlobalPosition.X < room.GetCenter().X;
        Vector2 dir = fromLeft ? Vector2.Right : Vector2.Left;
        float x = fromLeft ? room.Position.X + VerdictLanes.StartInset : room.End.X - VerdictLanes.StartInset;
        foreach (float y in FeatherRows(room, lane))
        {
            var f = Pool.Get();
            f.Launch(new Vector2(x, y), dir, FeatherSpeed * SpeedMult, ProjectileDamage, BulletKind.Normal,
                _featherTexture ??= Systems.AssetGenerator.SovereignFeatherTexture, this);
            f.MaxLifetime = room.Size.X / f.Speed + 0.1f;   // the default would end it in the middle of the room
        }
        if (LanesLive) _lanes.Launch();
        ImpactSquash(new Vector2(1.12f, 0.9f));
        Systems.CameraShaker.Shake(0.2f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.WingBeat, 0.03f);
    }

    /// <summary>Until the last wave has passed the hero nothing new starts: they may not leave the lane.</summary>
    protected override bool CanUse(string attackId) => !LanesLive || !HasPlayer || _lanes.HasPassed(Target.GlobalPosition);

    private void EndLanes()
    {
        if (LanesLive) _lanes.Finish();
        _lanes = null;
    }

    // ══════════════════════════════════════════════
    //  CUT SHORT, PARRY, BREAK, PHASES
    // ══════════════════════════════════════════════

    public override void Cancelled(AttackRunner run)
    {
        base.Cancelled(run);
        _sweepFx?.Cancel();
        _sweepFx = null;
        if (run.State is LanceState s)
            foreach (var c in s.Circles) if (IsInstanceValid(c)) c.Finish();
        if (run.State is VerdictState && LanesLive) _lanes.DropRest();   // a wave already in the air keeps its lane
        Velocity = Vector2.Zero;
        TouchWhenClear(StepOffTime);
        ResetLooks();
    }

    protected override float ModifyIncomingDamage(float damage)
    {
        damage = base.ModifyIncomingDamage(damage);
        if (damage > 0f) _puppet?.HitReact(damage >= 6f ? 0.16f : 0.08f);
        return damage;
    }

    /// <summary>During Last Rite it is wide open the whole time.</summary>
    public override bool IsExposed => base.IsExposed || (Phase is { AlwaysOpen: true } && !InTransition && !IsDead);
    protected override float ExposedMult => Phase is { AlwaysOpen: true } ? BrokenDamageMult : ExposedDamageMult;

    protected override void OnParried(Vector2 slashDirection)
    {
        if (Sprite != null) Sprite.SelfModulate = new Color(0.6f, 0.8f, 1.0f);
        Pose(Puppets.SovereignPuppet.Pose.Reel);
        ImpactSquash(new Vector2(1.15f, 0.88f), 0.2f);
    }

    protected override void OnReelEnd()
    {
        if (Sprite != null) Sprite.SelfModulate = Colors.White;
        ResetLooks();
    }

    protected override void OnBreakStart()
    {
        ResetLooks();
        Pose(Puppets.SovereignPuppet.Pose.Kneel);
        if (_puppet != null) { _puppet.Halo = 0f; _puppet.Squash = new Vector2(1.1f, 0.88f); }
    }

    protected override void OnBreakEnd() => ResetLooks();

    protected override void OnPhaseStart(int phase)
    {
        EndLanes();   // the feathers are gone with the other bullets
        StopTouching();
        ResetLooks();
        if (GetNodeOrNull<PointLight2D>("BossAura") is { } aura) aura.Color = AuraTint;
        _riteFrom = GlobalPosition;
        _riteTime = 0f;
        if (_puppet == null) return;
        _puppet.Eclipse = phase >= EclipsePhase;
        _puppet.Damage = phase;
        _puppet.Halo = 1f;
        if (phase >= LastRitePhase) return;   // it kneels (ResetLooks)
        Pose(Puppets.SovereignPuppet.Pose.Spread);   // wings spread to ascend
        CreateTween().TweenMethod(Callable.From<float>(h => { if (InTransition) _puppet.Lift = h; }), 0f, 26f, 0.6)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }

    protected override void OnTransitionEnd(int phase)
    {
        ResetLooks();
        TouchWhenClear(StepOffTime);
        ImpactSquash(new Vector2(1.18f, 0.84f));
        Systems.CameraShaker.Shake(0.25f);
    }

    protected override void Die()
    {
        EndLanes();
        base.Die();
    }

    public override System.Func<LoosePart[]>[] FinaleParts() => _puppet?.Parts() ?? [];

    /// <summary>How far (radians) the blades still are from crossing their aim.</summary>
    public float DebugStrikeGap() => _puppet?.DebugStrikeGap() ?? 0f;

    public override void _ExitTree()
    {
        // The lanes live in the scene, not under it: take them along if it is removed mid-move
        if (LanesLive) _lanes.QueueFree();
        _lanes = null;
        base._ExitTree();
    }

    // ── Debug / test helpers ──

    /// <summary>"pose:lift:halo:eclipse" as the rig shows them.</summary>
    public string DebugRig() => _puppet == null ? "" :
        System.FormattableString.Invariant($"{_puppet.CurrentPose}:{_puppet.Lift:0}:{_puppet.HaloNow:0.00}:{(_puppet.Eclipse ? 1 : 0)}");
    public bool DebugCanUse(string id) => CanUse(id);
    public int DebugAfterimages() => _afterimages?.CreatedCount ?? 0;
}
