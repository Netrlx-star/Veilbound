using Godot;
using Veilbound.Bosses.Spine;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 3 boss: The Veil Sovereign, a winged dual-blade arch-phantom guarding the Victory Portal.
/// Built on the shared boss spine (<see cref="SpineBoss"/>): its moves are data.
/// - Blade Sweep: a red warning cone, a gold flash and "ting", then a heavy strike. Blade heroes can
///   parry it by slashing the Sovereign during the warning: it reels and its Break meter fills.
/// - Orbital Rings: expanding rings of tears, each with a safe gap that drifts at most 2 tears.
/// - Blade Charge: a body-wide warning lane, then a fast charge; hitting a wall leaves it Exposed
///   (1.3 s; 0.7 s if it missed), then a ring with a gap bursts from where it stopped.
/// - Phase 2 at 50% HP ("Ascends", invulnerable 1.2 s, bullets cleared): double sweeps, a bigger
///   impact ring and a third ring.
/// </summary>
public partial class VeilSovereignBoss : SpineBoss
{
    public const string BossName = "THE VEIL SOVEREIGN";

    public override string DisplayName => BossName;
    protected override Color DeathColor => new(1.0f, 0.85f, 0.35f);
    protected override Color AuraTint => new(1.0f, 0.82f, 0.30f);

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

    public const float SweepRadius = 175.0f;
    public const float SweepHalfAngle = 1.31f;   // ~75 degrees each side
    public const float ChargeSpeed = 580.0f;
    public const float ChargeTime = 0.85f;
    public const float ChargeWindup = 0.7f;
    public const float ChargeAimLock = 0.3f;      // the lane stops tracking this long before launch
    public const float ImpactRingDelay = 0.4f;    // crack flash before the impact ring (0.6 s to impact even at 1.74× bullet speed)
    public const float RingsWindup = 0.6f;
    /// <summary>Most tears the ring gap may move between consecutive rings.</summary>
    public const int MaxRingGapDrift = 2;
    public const float DefaultBodyRadius = 24f;
    private float BodyRadius => (CollisionShape?.Shape as CircleShape2D)?.Radius ?? DefaultBodyRadius;
    /// <summary>The charge warning: as wide as the body that hits, as long as the charge can travel.</summary>
    public float ChargeLineWidth => BodyRadius * 2f;
    public float ChargeLineLength => ChargeSpeed * ChargeTime + BodyRadius;

    private static readonly Color TearColor = new(1.0f, 0.82f, 0.30f);
    private static Texture2D _tearTexture;
    protected override Texture2D BulletTexture => _tearTexture;
    protected override float FirstAttackDelay => 1.8f;

    private int _sweepDamage = 2;
    private SovereignSweep _sweepFx;
    private Vector2 _chargeDir = Vector2.Right;
    private Puppets.SovereignPuppet _puppet;
    private Tween _bodyTween; // tilt / squash of the body sprite (killed when an attack is cut short)

    /// <summary>Starts a body tween, replacing any running one (a running tween would overwrite resets).</summary>
    private Tween BodyTween()
    {
        _bodyTween?.Kill();
        _bodyTween = CreateTween();
        return _bodyTween;
    }

    private void ResetBody()
    {
        _bodyTween?.Kill();
        _bodyTween = null;
        if (Sprite != null) { Sprite.Rotation = 0f; Sprite.Scale = Vector2.One; }
    }

    protected override void EnemyReady()
    {
        MaxHealth = 140.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 55.0f;
        ContactDamage = 2.0f;

        _tearTexture ??= Systems.PlaceholderSprite.CreateCircleTexture(7, TearColor);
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
        float laneWidth = bodyRadius * 2f, laneLength = ChargeSpeed * ChargeTime + bodyRadius;
        int ringCount = tier >= 2 ? 24 : 20;
        float cadence = tier >= 2 ? 0.8f : tier == 1 ? 0.9f : 1.0f;

        AttackDef Sweep(string id, float recovery, params float[] windups)
        {
            var steps = new System.Collections.Generic.List<AttackStep>();
            foreach (float w in windups)
            {
                // Aimed when it starts (the cone doesn't follow), parryable the whole windup
                steps.Add(new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, w, LockBefore: w, Parryable: true, GoldCueLead: 0.25f)));
                steps.Add(new CustomStep("sweep_strike", 0.1f, Damaging: true));
            }
            return new AttackDef(id, steps, recovery, MaxRange: SweepRadius + 40f, Melee: true, ParamDraws: 1);
        }

        AttackDef Charge(string id, int impactCount) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Line, ChargeWindup, LockBefore: ChargeAimLock,
                Width: laneWidth, Length: laneLength, Aimed: true)),
            new CustomStep("charge", ChargeTime + 0.05f, Damaging: true, NominalSeconds: ChargeTime),
            new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, ImpactRingDelay, Radius: 40f)),
            new EmitStep(new EmitterDef(impactCount, 360f, AimMode.Absolute, 170f, GapWidth: 2, Gap: GapMode.FacingPlayer)),
        }, Recovery: 1.3f, ExposedTime: 1.3f, Signature: true, ParamDraws: 1);

        AttackDef Rings(string id, int rings) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, RingsWindup, Radius: 52f)),
            new EmitStep(new EmitterDef(ringCount, 360f, AimMode.Absolute, 150f, Repeat: rings, Interval: 0.6f,
                GapWidth: 3, Gap: GapMode.Drift, MaxGapDrift: MaxRingGapDrift)),
        }, Recovery: 1.0f, ParamDraws: 4);

        return new BossDef("veil_sovereign", BossName,
            new[]
            {
                Sweep("sweep", 0.9f, 0.75f),
                Sweep("sweep2", 1.0f, 0.62f, 0.5f),
                Charge("charge", 8),
                Charge("charge2", 10),
                Rings("rings", 2),
                Rings("rings3", 3),
            },
            new[]
            {
                new PhaseDef(1.0f, new[] { "sweep", "sweep", "charge", "rings" }, Rest: 0.5f * cadence),
                new PhaseDef(0.5f, new[] { "sweep2", "sweep2", "charge2", "rings3" }, Rest: 0.4f * cadence,
                    TransitionTime: 1.2f, Banner: "THE SOVEREIGN ASCENDS", BannerSub: "Twin blades unbound · Read the gaps"),
            });
    }

    // ══════════════════════════════════════════════
    //  LOOKS: puppet wings, entrance
    // ══════════════════════════════════════════════

    /// <summary>Entrance: the Sovereign glides down from above with its wings spread wide.</summary>
    protected override void PlayEntrance()
    {
        if (_puppet == null) { base.PlayEntrance(); return; }
        _puppet.EntranceOffset = -220f;
        _puppet.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.3f);
        CreateTween().TweenProperty(_puppet, "EntranceOffset", 0.0f, 1.1)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Flapping wings and hover: the body texture is drawn without wings, the puppet adds them.</summary>
    private void AttachPuppet()
    {
        if (Sprite == null) return;
        Sprite.Texture = Systems.AssetGenerator.VeilSovereignBodyTexture;
        _puppet = new Puppets.SovereignPuppet { Name = "SovereignPuppet", ShowBehindParent = true };
        Sprite.AddChild(_puppet);
    }

    private Color PhaseTint => PhaseIndex >= 1 ? new Color(1.0f, 0.85f, 0.6f) : Colors.White;

    // ══════════════════════════════════════════════
    //  BETWEEN ATTACKS: stalk the player
    // ══════════════════════════════════════════════

    protected override void IdleMove(float dt)
    {
        if (!HasPlayer) { Velocity = Vector2.Zero; return; }
        Vector2 toPlayer = Target.GlobalPosition - GlobalPosition;
        // Close in to sweep range, but don't hug the player
        Velocity = toPlayer.Length() > 130.0f ? toPlayer.Normalized() * MoveSpeed : Vector2.Zero;
        if (Sprite != null) Sprite.FlipH = toPlayer.X < 0;
    }

    // ══════════════════════════════════════════════
    //  TELEGRAPHS AND CUSTOM STEPS
    // ══════════════════════════════════════════════

    public override void TelegraphBegin(AttackRunner run, TelegraphDef t)
    {
        base.TelegraphBegin(run, t);
        Velocity = Vector2.Zero;
        switch (t.Shape)
        {
            case TelegraphShape.Custom:   // the blade sweep's own cone
                _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, t.Duration);
                _sweepFx?.Cancel();
                _sweepFx = new SovereignSweep
                {
                    Name = "SweepFx",
                    Radius = SweepRadius,
                    HalfAngle = SweepHalfAngle,
                    AimAngle = run.Aim,
                    WindupTime = t.Duration
                };
                AddChild(_sweepFx);
                if (Sprite != null)
                    BodyTween().TweenProperty(Sprite, "rotation", Mathf.Cos(run.Aim) >= 0 ? -0.35f : 0.35f, t.Duration * 0.8f);
                break;
            case TelegraphShape.Line:     // the charge lane
                _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Folded, 1.5f);
                if (Sprite != null) BodyTween().TweenProperty(Sprite, "scale", new Vector2(0.85f, 1.15f), t.Duration * 0.7f);
                break;
            case TelegraphShape.Ring when run.Attack.Id.StartsWith("rings"):
                _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.4f);
                break;
        }
    }

    public override bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
    {
        switch (step.Name)
        {
            case "sweep_strike":
                StrikeSweep(run.Aim);
                return true;
            case "charge":
                return TickCharge(run, elapsed);
        }
        return true;
    }

    private void StrikeSweep(float aim)
    {
        _sweepFx?.Strike();
        _sweepFx = null;
        Systems.CameraShaker.Shake(0.30f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Slash, 0.04f, 2.0f);
        if (Sprite != null) BodyTween().TweenProperty(Sprite, "rotation", 0.0f, 0.12);

        if (HasPlayer && Target is Player.PlayerController pc)
        {
            Vector2 toPlayer = pc.GlobalPosition - GlobalPosition;
            float angleDiff = Mathf.Abs(Mathf.AngleDifference(aim, toPlayer.Angle()));
            if (toPlayer.Length() <= SweepRadius + 12.0f && angleDiff <= SweepHalfAngle)
                pc.TakeDamage(_sweepDamage); // the dash's i-frames still protect
        }
    }

    private bool TickCharge(AttackRunner run, float elapsed)
    {
        // Speed follows the attack clock (Slow/Freeze slow it), so the charge always covers exactly
        // the warned lane: ChargeSpeed × ChargeTime of attack time
        float speed = ChargeSpeed * run.Scale;
        if (elapsed == 0f)
        {
            _chargeDir = Vector2.FromAngle(run.Aim);
            _bodyTween?.Kill();
            if (Sprite != null) Sprite.Scale = new Vector2(1.2f, 0.85f);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Dash, 0.0f, 2.0f);
            Velocity = _chargeDir * speed;
            return false;
        }

        bool hitWall = false;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
            if (GetSlideCollision(i).GetCollider() is StaticBody2D) hitWall = true;

        if (hitWall || elapsed >= ChargeTime)
        {
            Velocity = Vector2.Zero;
            if (Sprite != null) BodyTween().TweenProperty(Sprite, "scale", Vector2.One, 0.2);
            if (hitWall) Systems.CameraShaker.Shake(0.35f);
            else run.OverrideExposed(0.7f);   // blade not stuck in a wall: a shorter opening
            return true;
        }
        Velocity = _chargeDir * speed;
        return false;
    }

    public override void Cancelled(AttackRunner run)
    {
        base.Cancelled(run);
        _sweepFx?.Cancel();
        _sweepFx = null;
        Velocity = Vector2.Zero;
        ResetBody();
    }

    // ══════════════════════════════════════════════
    //  PARRY, BREAK, PHASE 2
    // ══════════════════════════════════════════════

    protected override void OnParried(Vector2 slashDirection)
    {
        if (Sprite == null) return;
        Sprite.SelfModulate = new Color(0.6f, 0.8f, 1.0f);
        var tween = BodyTween();
        tween.TweenProperty(Sprite, "rotation", 0.5f, 0.15);
        tween.TweenProperty(Sprite, "rotation", -0.2f, 0.4);
    }

    protected override void OnReelEnd()
    {
        if (Sprite == null) return;
        Sprite.SelfModulate = PhaseTint;
        ResetBody();
    }

    protected override void OnBreakStart()
    {
        base.OnBreakStart();
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Folded, BreakDuration);
        if (Sprite != null) { Sprite.SelfModulate = PhaseTint; BodyTween().TweenProperty(Sprite, "rotation", 0.25f, 0.2); }
    }

    protected override void OnBreakEnd()
    {
        base.OnBreakEnd();
        ResetBody();
        if (Sprite != null) Sprite.SelfModulate = PhaseTint;
    }

    protected override void OnPhaseStart(int phase)
    {
        _puppet?.SetPose(Puppets.SovereignPuppet.Pose.Spread, 1.2f); // wings spread to ascend
        if (Sprite == null) return;
        ResetBody();
        Sprite.SelfModulate = PhaseTint;
        var tween = BodyTween();
        tween.TweenProperty(Sprite, "scale", new Vector2(1.3f, 1.3f), 0.3);
        tween.TweenProperty(Sprite, "scale", Vector2.One, 0.4);
    }

    protected override void Die()
    {
        _sweepFx?.Cancel();
        _sweepFx = null;
        base.Die();
    }
}
