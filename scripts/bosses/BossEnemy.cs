using System.Collections.Generic;
using Godot;
using Veilbound.Bosses.Spine;

namespace Veilbound.Bosses;

/// <summary>
/// Floor 1 boss: the Veil Goliath, an ember-gorged brute whose cracked chest glows brighter as it
/// charges. Built on the shared boss spine (<see cref="SpineBoss"/>): its moves are data. It is the
/// first boss, so every move teaches one piece of the telegraph language.
/// <list type="bullet">
/// <item><b>Crater Leap</b>: it crouches while a landing circle follows the hero, the circle locks at
///       takeoff and fills during the 0.85 s flight. The landing hurts inside the circle and fires a
///       ring of embers; the ground glows for 0.35 s, then a shockwave band rolls outward (dash
///       through it or outrun it). Its fists stay buried: Exposed 1.1 s.</item>
/// <item><b>Ember Retch</b>: the jaw opens and the throat glows under an aim cone that locks 0.3 s
///       before a fan of 5 tears.</item>
/// <item><b>Knuckle Sweep</b> (only up close): a fist rears back under a gold cone that flashes
///       0.25 s before the strike. Blade heroes parry it (reel and Veil Break); others back away.</item>
/// <item>Phase 2 at 55% HP ("The Furnace Wakes"): <b>Cinder Rain</b> (6 marked blasts, each shown
///       0.9 s, while it keeps walking), <b>Twin Leap</b> (two leaps, the second re-aimed; Exposed
///       1.3 s after the second only) and <b>Ember Retch+</b> (7 tears, the two outer ones fragile
///       embers that tears and blades can pop for Break).</item>
/// </list>
/// The class keeps its old name so the floor-1 boss scene and room code don't change.
/// </summary>
public partial class BossEnemy : SpineBoss
{
    public override Systems.HitMaterial Material => Systems.HitMaterial.Stone;

    public const string BossName = "VEIL GOLIATH";

    public override string DisplayName => BossName;
    protected override Color AuraColor => new(1.0f, 0.38f, 0.22f);
    protected override Color AuraTint => new(1.0f, 0.55f, 0.22f);

    /// <summary>Embers rising off the Goliath.</summary>
    protected override CpuParticles2D CreateAmbientFx() =>
        MakeMotes(new Color(1.0f, 0.55f, 0.2f), new Vector2(0, -28), 30f, 20);

    public override string GetIntroSubtitle(int attackTier) => attackTier >= 2
        ? "Awakened Titan · The Veil Consumes"
        : attackTier == 1
            ? "Frenzied Titan of the Shattered Core"
            : "Ancient Titan of the Shattered Core";

    // ── Move numbers (the audit and the tests read these) ──
    public const float BaseHealth = 330f;   // tuned with tests/game/test_boss_fights.gd
    public const float GuardSeconds = 30f;
    public const float LeapCrouch = 0.6f;
    public const float TwinCrouch = 0.5f;
    public const float LeapFlight = 0.85f;
    public const float LeapHeight = 80f;
    public const float LandingRadius = 56f;
    public const float ShockwaveEnd = 140f;
    public const float RetchWindup = 0.55f;
    public const float RetchAimLock = 0.3f;
    public const float RetchStepDeg = 16f;
    public const float RetchSpeed = 200f;
    public const float SweepWindup = 0.6f;
    public const float SweepRange = 110f;
    public const float SweepRadius = 90f;
    public const float SweepHalfAngleDeg = 55f;
    public const float CinderSlam = 0.5f;
    public const float CinderLead = 0.9f;
    public const float CinderStagger = 0.15f;
    public const float CinderRadius = 30f;
    public const int CinderCount = 6;
    public const float CinderSpacing = 40f;
    public const float EmberSpeed = 160f;
    public const float PhaseTwoAt = 0.55f;
    /// <summary>After landing on the hero it neither pushes nor touches them until they step off, at most this long.</summary>
    public const float StepOffTime = 2.0f;

    protected override float FirstAttackDelay => 1.2f;

    private int _sweepDamage = 2;
    private Puppets.GoliathPuppet _puppet;
    private Rig.AfterimagePool _afterimages;
    private float _afterimageTimer;
    private uint _normalLayer;
    private bool _airborne;        // in flight: nothing hits it and it touches nobody
    private float _squashLeft;     // a move's impact squash springs back after this
    private bool _wasAttacking;

    private sealed class LeapState { public Vector2 From, To; public bool Flying; }
    private sealed class CinderState
    {
        public readonly List<Vector2> Spots = new();
        public readonly List<TelegraphDecal> Decals = new();
        public int Spawned, Blasted;
    }

    protected override void EnemyReady()
    {
        MaxHealth = BaseHealth;
        CurrentHealth = MaxHealth;
        MoveSpeed = 40.0f;
        ContactDamage = 2.0f;
        AttachPuppet();
    }

    public override void _Ready()
    {
        base._Ready();
        _normalLayer = CollisionLayer;
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _sweepDamage = Systems.DifficultyScaler.ScaleIntegerDamage(2.0f, floor, mode);
        base.OnDifficultyScaled(floor, mode);
    }

    // ══════════════════════════════════════════════
    //  THE MOVES, AS DATA
    // ══════════════════════════════════════════════

    protected override BossDef BuildDef(int tier) => Build(tier);

    /// <summary>The Goliath's moves and phases at an attack tier (also used by the startup audit).</summary>
    public static BossDef Build(int tier)
    {
        int embers = 8 + tier * 2;
        float cadence = tier >= 2 ? 0.8f : tier == 1 ? 0.9f : 1.0f;

        // The landing circle follows the hero while it crouches and locks at takeoff; the flight is the
        // locked part of the warning, so the spot is shown for the whole crouch plus flight
        TelegraphStep LeapWarning(float crouch) => new(new TelegraphDef(TelegraphShape.Circle, crouch + LeapFlight,
            LockBefore: LeapFlight, Radius: LandingRadius, Aimed: true, Cue: Systems.SfxType.WarnSlam));
        AttackStep Land() => new CustomStep("land", 0.05f, Damaging: true);
        AttackStep Embers() => new EmitStep(new EmitterDef(embers, 360f, AimMode.Absolute, EmberSpeed));

        AttackDef Retch(string id, int tears, int fragileEdges) => new(id, new AttackStep[]
        {
            new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, RetchWindup, LockBefore: RetchAimLock, Length: 220f, Aimed: true, Cue: Systems.SfxType.WarnVolley)),
            new EmitStep(new EmitterDef(tears, (tears - 1) * RetchStepDeg, AimMode.Player, RetchSpeed, FragileEdges: fragileEdges)),
        }, Recovery: 0.6f, ParamDraws: 1);

        return new BossDef("veil_goliath", BossName,
            new[]
            {
                new AttackDef("crater_leap", new[] { LeapWarning(LeapCrouch), Land(), Embers() },
                    Recovery: 1.1f, ExposedTime: 1.1f, Signature: true, ParamDraws: 1),
                Retch("ember_retch", 5, 0),
                new AttackDef("knuckle_sweep", new AttackStep[]
                {
                    // Aimed when it starts, parryable for the whole windup
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, SweepWindup, LockBefore: SweepWindup,
                        Length: SweepRadius, Parryable: true, GoldCueLead: 0.25f, Cue: Systems.SfxType.WarnBlade)),
                    new CustomStep("knuckle", 0.1f, Damaging: true),
                }, Recovery: 0.7f, MaxRange: SweepRange, Melee: true, ParamDraws: 1),
                new AttackDef("cinder_rain", new AttackStep[]
                {
                    new TelegraphStep(new TelegraphDef(TelegraphShape.Custom, CinderSlam, Cue: Systems.SfxType.WarnSky)),   // chest slam and roar
                    // Each blast has its own 0.9 s marker; the step runs until the last one lands
                    new CustomStep("cinder", CinderStagger * (CinderCount - 1) + CinderLead + 0.2f, Damaging: true,
                        NominalSeconds: CinderStagger * (CinderCount - 1) + CinderLead, MarkerLead: CinderLead),
                }, Recovery: 0.5f, ParamDraws: 6),
                new AttackDef("twin_leap", new[] { LeapWarning(LeapCrouch), Land(), Embers(), LeapWarning(TwinCrouch), Land(), Embers() },
                    Recovery: 1.3f, ExposedTime: 1.3f, Signature: true, ParamDraws: 1),
                Retch("ember_retch2", 7, 1),
            },
            new[]
            {
                new PhaseDef(1.0f, new[] { "crater_leap", "crater_leap", "ember_retch", "ember_retch", "knuckle_sweep", "knuckle_sweep" },
                    Rest: 0.6f * cadence),
                new PhaseDef(PhaseTwoAt, new[] { "twin_leap", "cinder_rain", "cinder_rain", "ember_retch2", "ember_retch2", "knuckle_sweep", "knuckle_sweep" },
                    Rest: 0.5f * cadence, TransitionTime: 1.2f, Banner: "THE FURNACE WAKES", BannerSub: "Cinders fall · Pop the fragile embers"),
            }, BaseHealth, GuardSeconds);
    }

    /// <summary>
    /// Where Cinder Rain's blasts land: on the hero, either side of them across the boss's line, and
    /// three spots from the params stream around them, none closer than <see cref="CinderSpacing"/> to
    /// another. Pure, so the tests can check the spacing.
    /// </summary>
    public static List<Vector2> CinderSpots(Vector2 boss, Vector2 hero, float[] p)
    {
        Vector2 toHero = hero - boss;
        Vector2 side = (toHero.LengthSquared() > 1f ? toHero.Normalized() : Vector2.Right).Orthogonal();
        var aimed = new[] { hero, hero + side * 64f, hero - side * 64f };
        var spots = new List<Vector2>();
        for (int i = 0; i < 3; i++)
        {
            spots.Add(Spaced(aimed[i], spots, side));
            float ang = (p.Length > 2 * i ? p[2 * i] : 0.5f) * Mathf.Tau;
            float dist = 70f + (p.Length > 2 * i + 1 ? p[2 * i + 1] : 0.5f) * 70f;
            spots.Add(Spaced(hero + Vector2.FromAngle(ang) * dist, spots, Vector2.FromAngle(ang)));
        }
        return spots;
    }

    private static Vector2 Spaced(Vector2 at, List<Vector2> taken, Vector2 push)
    {
        push = push.LengthSquared() > 0f ? push.Normalized() : Vector2.Right;
        for (int tries = 0; tries < 24; tries++)
        {
            bool clear = true;
            foreach (var t in taken) if (t.DistanceTo(at) < CinderSpacing) { clear = false; break; }
            if (clear) return at;
            at += push * 12f;
        }
        return at;
    }

    // ══════════════════════════════════════════════
    //  LOOKS: the rig
    // ══════════════════════════════════════════════

    private void AttachPuppet()
    {
        if (Sprite == null) return;
        Sprite.Texture = Systems.AssetGenerator.GoliathBodyTexture;
        _puppet = new Puppets.GoliathPuppet { Rim = OutlineColor };
        Sprite.AddChild(_puppet);
        _afterimages = new Rig.AfterimagePool { Size = 6, FadeTime = 0.22f, Tint = new Color(1.0f, 0.55f, 0.25f, 0.5f) };
        AddChild(_afterimages);
    }

    /// <summary>
    /// It drops from above and slams down. The rig's height is animated, not the sprite's offset (that
    /// would move the torso alone and leave its arms standing on the floor).
    /// </summary>
    protected override void PlayEntrance()
    {
        if (_puppet == null) { base.PlayEntrance(); return; }
        const float dropFrom = 260f;
        _puppet.Height = dropFrom;
        Sprite.Position = new Vector2(0f, -dropFrom);
        var drop = CreateTween();
        drop.TweenMethod(Callable.From<float>(h => _puppet.Height = h), dropFrom, 0f, 0.45)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        drop.TweenCallback(Callable.From(() =>
        {
            Systems.CameraShaker.Shake(0.45f);
            SpawnLandingDust();
            _puppet.Squash = new Vector2(1.3f, 0.7f);
        }));
        drop.TweenInterval(0.12);
        drop.TweenCallback(Callable.From(() => _puppet.Squash = Vector2.One));
    }

    protected override void IdleMove(float dt)
    {
        if (!HasPlayer) { Velocity = Vector2.Zero; SetWalk(0f); return; }
        Vector2 toPlayer = Target.GlobalPosition - GlobalPosition;
        Velocity = toPlayer.Length() > 64f ? toPlayer.Normalized() * MoveSpeed : Vector2.Zero;
        SetWalk(Velocity.Length());
    }

    private void SetWalk(float speed) { if (_puppet != null) _puppet.WalkSpeed = speed; }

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
        _puppet.Height = 0f;
        _puppet.Jaw = 0f;
        _puppet.Furnace = 0f;
        _puppet.SetPose(Puppets.GoliathPuppet.Pose.Normal, 0f);
    }

    // ══════════════════════════════════════════════
    //  TELEGRAPHS
    // ══════════════════════════════════════════════

    public override void TelegraphBegin(AttackRunner run, TelegraphDef t)
    {
        base.TelegraphBegin(run, t);
        Velocity = Vector2.Zero;
        SetWalk(0f);
        _squashLeft = 0f;
        // Poses hold until the move sets the next one (or ends): the runner slows under Freeze, a timer wouldn't
        const float hold = Puppets.GoliathPuppet.Hold;
        var decal = CurrentDecal;
        switch (t.Shape)
        {
            case TelegraphShape.Circle:   // a leap: crouch while the circle follows the hero
                if (decal != null) decal.GlobalPosition = LandingSpot(decal.GlobalPosition);
                run.State = new LeapState { From = GlobalPosition, To = decal?.GlobalPosition ?? GlobalPosition };
                if (_puppet != null)
                {
                    _puppet.SetPose(Puppets.GoliathPuppet.Pose.Crouch, hold);
                    _puppet.Squash = new Vector2(1.3f, 0.7f);
                    _puppet.Jaw = 0f;
                    _puppet.Furnace = 0.6f;
                }
                break;
            case TelegraphShape.Cone when t.Parryable:   // knuckle sweep
                if (decal != null) decal.ConeHalfAngleDeg = SweepHalfAngleDeg;
                if (_puppet != null)
                {
                    _puppet.AimDir = Vector2.FromAngle(run.Aim);
                    _puppet.SetPose(Puppets.GoliathPuppet.Pose.SweepRear, hold);
                    _puppet.Squash = new Vector2(0.9f, 1.1f);
                }
                break;
            case TelegraphShape.Cone:     // ember retch: the cone is as wide as the fan
            {
                int tears = NextEmitCount(run);
                if (decal != null) decal.ConeHalfAngleDeg = (tears - 1) / 2f * RetchStepDeg + 6f;
                if (_puppet != null) { _puppet.Jaw = 1f; _puppet.Furnace = 0.8f; _puppet.Squash = new Vector2(0.92f, 1.08f); }
                break;
            }
            case TelegraphShape.Custom:   // cinder rain: chest slam and roar
                if (_puppet != null)
                {
                    _puppet.SetPose(Puppets.GoliathPuppet.Pose.ChestSlam, hold);
                    _puppet.Jaw = 1f;
                    _puppet.Furnace = 1f;
                    _puppet.Squash = new Vector2(1.15f, 0.88f);
                }
                break;
        }
    }

    /// <summary>Bullets in the emitter after the current telegraph (sizes the aim cone).</summary>
    private static int NextEmitCount(AttackRunner run)
    {
        for (int i = run.StepIndex + 1; i < run.Attack.Steps.Count; i++)
            if (run.Attack.Steps[i] is EmitStep e) return e.Def.Count;
        return 5;
    }

    public override void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked)
    {
        base.TelegraphTick(run, t, remaining, locked);
        if (t.Shape != TelegraphShape.Circle || run.State is not LeapState leap) return;
        var decal = CurrentDecal;
        if (!locked)
        {
            // The circle follows the hero until takeoff
            if (HasPlayer && decal != null) decal.GlobalPosition = LandingSpot(Target.GlobalPosition);
            return;
        }
        if (!leap.Flying) TakeOff(leap, decal);
        // Flight: the locked part of the warning; slows with the attack (Freeze, Slow)
        float progress = Mathf.Clamp(1f - remaining / Mathf.Max(0.01f, t.LockBefore), 0f, 1f);
        GlobalPosition = leap.From.Lerp(leap.To, progress);
        if (_puppet != null) _puppet.Height = Mathf.Sin(progress * Mathf.Pi) * LeapHeight;
        _afterimageTimer -= (float)GetPhysicsProcessDeltaTime();
        if (_afterimageTimer <= 0f && Sprite != null)
        {
            _afterimageTimer = 0.06f;
            _afterimages?.SpawnAs(Sprite, _puppet?.Worn == true ? Systems.AssetGenerator.GoliathWornWholeTexture : Systems.AssetGenerator.GoliathBossTexture);   // the whole figure: the rig's body has no arms
        }
    }

    /// <summary>
    /// Where it lands for a hero at <paramref name="hero"/>: on them, but always inside the room. A hero
    /// can stand in a door gap that is closed to enemies; landing there would push it out of the arena.
    /// </summary>
    private Vector2 LandingSpot(Vector2 hero)
    {
        if (GetParent() is not Systems.Room room) return hero;
        float inset = Systems.Room.WallThickness + ((CollisionShape?.Shape as CircleShape2D)?.Radius ?? 26f) + 2f;
        Vector2 min = room.GlobalPosition + new Vector2(inset, inset);
        Vector2 max = room.GlobalPosition + new Vector2(Systems.Room.RoomWidth - inset, Systems.Room.RoomHeight - inset);
        return hero.Clamp(min, max);
    }

    private void TakeOff(LeapState leap, TelegraphDecal decal)
    {
        leap.Flying = true;
        leap.From = GlobalPosition;
        leap.To = decal?.GlobalPosition ?? LandingSpot(HasPlayer ? Target.GlobalPosition : GlobalPosition);
        LeaveGround();
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossRush);
        if (_puppet != null)
        {
            _puppet.SetPose(Puppets.GoliathPuppet.Pose.Raise, Puppets.GoliathPuppet.Hold);
            _puppet.Squash = new Vector2(0.85f, 1.2f);
        }
    }

    /// <summary>In the air nothing hits it and it touches nobody.</summary>
    private void LeaveGround()
    {
        _airborne = true;
        CollisionLayer = 0u;
        StopTouching();
    }

    /// <summary>
    /// Back on the floor: hittable (and parryable) at once, even by a hero it landed on. It only starts
    /// pushing and touching them again once they have stepped off.
    /// </summary>
    private void TouchDown()
    {
        if (!_airborne) return;
        _airborne = false;
        CollisionLayer = _normalLayer;
        TouchWhenClear(StepOffTime);
    }

    protected override void LateTick(float dt)
    {
        if (_squashLeft > 0f)
        {
            _squashLeft -= dt;
            if (_squashLeft <= 0f && _puppet != null) _puppet.Squash = Vector2.One;
        }
        // A move that ended normally leaves no pose, open jaw or glow behind (a cancelled one resets in Cancelled)
        bool attacking = Runner != null;
        if (_wasAttacking && !attacking && !IsStaggered && !InTransition) ResetLooks();
        _wasAttacking = attacking;
    }

    // ══════════════════════════════════════════════
    //  CUSTOM STEPS
    // ══════════════════════════════════════════════

    public override bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
    {
        switch (step.Name)
        {
            case "land": Land(run); return true;
            case "knuckle": Knuckle(run.Aim); return true;
            case "cinder": return TickCinder(run, elapsed);
        }
        return true;
    }

    private void Land(AttackRunner run)
    {
        if (run.State is LeapState leap) GlobalPosition = leap.To;
        run.State = null;
        Systems.CameraShaker.Shake(0.45f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossImpact);
        SpawnLandingDust();
        if (_puppet != null)
        {
            _puppet.Height = 0f;
            _puppet.SetPose(Puppets.GoliathPuppet.Pose.Slam, Puppets.GoliathPuppet.Hold);   // fists buried: the opening
            _puppet.Furnace = 0.3f;
            ImpactSquash(new Vector2(1.35f, 0.65f));
        }
        // Inside the warned circle: hit. Then the edge glows for a moment and the band rolls outward from it
        if (HasPlayer && Target is Player.PlayerController pc &&
            pc.GlobalPosition.DistanceTo(GlobalPosition) <= LandingRadius + GoliathShockwave.HeroHalfSize)
            pc.HurtBy(ProjectileDamage, AttackCause);
        var wave = GoliathShockwave.Spawn(this, GlobalPosition, ProjectileDamage);
        wave.StartRadius = LandingRadius;
        wave.EndRadius = ShockwaveEnd;
        TouchDown();
    }

    private void Knuckle(float aim)
    {
        FinishDecal();
        Systems.CameraShaker.Shake(0.3f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.StoneSwing, 0.03f);
        if (_puppet != null)
        {
            _puppet.AimDir = Vector2.FromAngle(aim);
            _puppet.SetPose(Puppets.GoliathPuppet.Pose.SweepStrike, 0.45f);
            ImpactSquash(new Vector2(1.1f, 0.92f), 0.15f);
        }
        if (HasPlayer && Target is Player.PlayerController pc)
        {
            Vector2 to = pc.GlobalPosition - GlobalPosition;
            float diff = Mathf.Abs(Mathf.AngleDifference(aim, to.Angle()));
            if (to.Length() <= SweepRadius + GoliathShockwave.HeroHalfSize && diff <= Mathf.DegToRad(SweepHalfAngleDeg))
                pc.HurtBy(_sweepDamage, AttackCause);
        }
    }

    private bool TickCinder(AttackRunner run, float elapsed)
    {
        if (elapsed == 0f || run.State is not CinderState)
        {
            var state = new CinderState();
            Vector2 hero = HasPlayer ? Target.GlobalPosition : GlobalPosition + Vector2.Down * 80f;
            state.Spots.AddRange(CinderSpots(GlobalPosition, hero, run.Params));
            run.State = state;
            if (_puppet != null)
            {
                _puppet.SetPose(Puppets.GoliathPuppet.Pose.Normal, 0f);
                _puppet.Jaw = 0.5f;
                _puppet.Squash = Vector2.One;
            }
        }
        var s = (CinderState)run.State;

        // It keeps walking at half speed while the cinders fall
        if (HasPlayer)
        {
            Vector2 to = Target.GlobalPosition - GlobalPosition;
            Velocity = to.Length() > 64f ? to.Normalized() * MoveSpeed * 0.5f : Vector2.Zero;
            SetWalk(Velocity.Length());
        }

        while (s.Spawned < s.Spots.Count && elapsed >= s.Spawned * CinderStagger)
        {
            var d = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Circle, s.Spots[s.Spawned], CinderLead);
            d.Radius = CinderRadius;
            d.ExternalProgress = 0f;
            s.Decals.Add(d);
            s.Spawned++;
        }
        for (int i = s.Blasted; i < s.Spawned; i++)
            if (IsInstanceValid(s.Decals[i])) s.Decals[i].ExternalProgress = (elapsed - i * CinderStagger) / CinderLead;
        while (s.Blasted < s.Spawned && elapsed >= s.Blasted * CinderStagger + CinderLead)
        {
            Blast(s.Spots[s.Blasted], s.Decals[s.Blasted]);
            s.Blasted++;
        }
        if (s.Blasted < s.Spots.Count) return false;
        Velocity = Vector2.Zero;
        SetWalk(0f);
        if (_puppet != null) { _puppet.Jaw = 0f; _puppet.Furnace = 0f; }
        return true;
    }

    private void Blast(Vector2 at, TelegraphDecal decal)
    {
        if (IsInstanceValid(decal)) decal.Finish();
        Systems.CameraShaker.Shake(0.15f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.CinderBlast, 0.03f);
        // Not MakeMotes: its 2.2 s preprocess would play a 0.5 s burst out before the first frame
        var puff = new CpuParticles2D
        {
            OneShot = true,
            Explosiveness = 0.9f,
            Amount = 14,
            Lifetime = 0.5,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = CinderRadius * 0.6f,
            Direction = Vector2.Up,
            Spread = 70f,
            Gravity = new Vector2(0, 90),
            InitialVelocityMin = 40f,
            InitialVelocityMax = 110f,
            ScaleAmountMin = 2f,
            ScaleAmountMax = 4f,
            Color = new Color(1.0f, 0.6f, 0.25f),
            ZIndex = 5,
            Name = "CinderPuff"
        };
        GetTree().CurrentScene?.AddChild(puff);
        puff.GlobalPosition = at;
        puff.Emitting = true;
        GetTree().CreateTimer(1.0).Timeout += () => { if (IsInstanceValid(puff)) puff.QueueFree(); };
        if (HasPlayer && Target is Player.PlayerController pc && pc.GlobalPosition.DistanceTo(at) <= CinderRadius + GoliathShockwave.HeroHalfSize)
            pc.HurtBy(ProjectileDamage, AttackCause);
    }

    public override void Emit(AttackRunner run, EmitterDef e, int burst)
    {
        base.Emit(run, e, burst);
        if (_puppet != null && e.Aim == AimMode.Player) { _puppet.Jaw = 0f; _puppet.Furnace = 0f; ImpactSquash(new Vector2(1.08f, 0.94f), 0.15f); }
    }

    public override void Cancelled(AttackRunner run)
    {
        base.Cancelled(run);
        if (run.State is CinderState s)
            foreach (var d in s.Decals) if (IsInstanceValid(d)) d.Finish();
        run.State = null;
        // The landing's band belongs to the leap: a Break, a phase change or the boss's death ends it too
        GoliathShockwave.ClearAll(GetTree());
        Velocity = Vector2.Zero;
        ResetLooks();
        TouchDown();   // cut short in the air: it drops where it is
    }

    // ══════════════════════════════════════════════
    //  PARRY, BREAK, PHASE 2, HITS
    // ══════════════════════════════════════════════

    protected override float ModifyIncomingDamage(float damage)
    {
        damage = base.ModifyIncomingDamage(damage);
        if (damage > 0f) _puppet?.HitReact(damage >= 6f ? 0.18f : 0.1f);
        return damage;
    }

    protected override void OnParried(Vector2 slashDirection)
    {
        if (_puppet == null) return;
        _puppet.SetPose(Puppets.GoliathPuppet.Pose.Reel, ReelTime);
        _puppet.Squash = new Vector2(0.85f, 1.15f);
        _puppet.Jaw = 1f;
    }

    protected override void OnReelEnd() => ResetLooks();

    protected override void OnBreakStart()
    {
        base.OnBreakStart();
        if (_puppet == null) return;
        _puppet.SetPose(Puppets.GoliathPuppet.Pose.Kneel, BreakDuration);
        _puppet.Squash = new Vector2(1.15f, 0.82f);
        _puppet.Jaw = 0.5f;
        _puppet.Furnace = 0f;
    }

    protected override void OnBreakEnd()
    {
        base.OnBreakEnd();
        ResetLooks();
    }

    protected override void OnPhaseStart(int phase)
    {
        if (_puppet == null) return;
        // The furnace wakes: a roar with fists raised, and the cracks burn hotter from now on
        _puppet.SetPose(Puppets.GoliathPuppet.Pose.Raise, 1.1f);
        _puppet.Jaw = 1f;
        _puppet.Furnace = 1f;
        _puppet.FurnaceBase = 0.45f;
        _puppet.Worn = true;
        _puppet.Squash = new Vector2(0.9f, 1.15f);
    }

    protected override void OnTransitionEnd(int phase) => ResetLooks();

    protected override void Die()
    {
        base.Die();
        if (_puppet == null || KeepsPose) return;
        ResetLooks();
        SetWalk(0f);
        _puppet.Jaw = 0.5f;
    }

    public override System.Func<LoosePart[]>[] FinaleParts() => _puppet?.Parts() ?? [];

    // ── Debug / test helpers ──

    /// <summary>True in flight (nothing hits it).</summary>
    public bool DebugAirborne() => _airborne;
    /// <summary>The body's squash target, "x,y" (1,1 = rest).</summary>
    public string DebugSquash() => _puppet == null ? "" : System.FormattableString.Invariant($"{_puppet.Squash.X:0.00},{_puppet.Squash.Y:0.00}");
    /// <summary>Largest gap (px) between an arm's end and its fist right now.</summary>
    public float DebugArmGap() => _puppet?.ArmGap ?? 0f;
    /// <summary>Distance (px) of the striking fist from its target.</summary>
    public float DebugStrikeGap() => _puppet?.StrikeGap ?? 0f;
    /// <summary>Lift of the body (px) as the rig shows it.</summary>
    public float DebugHeight() => _puppet?.Height ?? 0f;
    /// <summary>The rig's pose name, jaw step and furnace level: "Pose:jaw:furnace".</summary>
    public string DebugRig() => _puppet == null ? "" :
        System.FormattableString.Invariant($"{_puppet.CurrentPose}:{_puppet.JawStep}:{_puppet.FurnaceNow:0.00}");
    /// <summary>Afterimages left so far.</summary>
    public int DebugAfterimages() => _afterimages?.CreatedCount ?? 0;
}
