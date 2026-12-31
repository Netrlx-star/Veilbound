using System.Collections.Generic;
using Godot;
using Veilbound.Bosses.Spine;
using Veilbound.Enemies;

namespace Veilbound.Bosses;

/// <summary>
/// A boss built on the shared spine: its moves are <see cref="AttackDef"/> data played by an
/// <see cref="AttackRunner"/>, chosen by a seeded shuffle-bag <see cref="AttackSelector"/>, over
/// phases from its <see cref="BossDef"/>. The lifecycle is
/// Intro → Fighting(phase) → Transition → Fighting(next phase)…, with Reel (after a parry) and
/// Broken (Veil Break) interrupting it, then Dying.
/// <list type="bullet">
/// <item><b>Phase lock</b>: HP stops at each phase threshold until the transition (invulnerable,
///       bullets cleared, banner) has played, so burst damage can't skip a phase.</item>
/// <item><b>Veil Break meter</b> (0-100): a parry adds 35, popping a fragile bullet 10, damage
///       while Exposed 1 per 1% of max HP; it decays at 8/s after 3 s without gain. Full: the boss's
///       attack is cancelled, it kneels for 2.5 s taking +50% damage, and the meter locks for 12 s.</item>
/// <item><b>Exposed</b>: the first seconds of a move's recovery; +25% damage taken.</item>
/// <item><b>Statuses</b>: Freeze slows its attacks to half speed (at most 1.5 s, then 8 s immune),
///       Slow to 85%.</item>
/// </list>
/// Subclasses provide the data (<see cref="BuildDef"/>), idle movement, custom steps and visuals.
/// </summary>
public abstract partial class SpineBoss : BossBase, IAttackHost
{
    public const float BreakMax = 100f;
    public const float ParryBreak = 35f;
    public const float FragileBreak = 10f;
    public const float BreakDuration = 2.5f;
    public const float BreakLockTime = 12f;
    public const float BreakDecayDelay = 3f;
    public const float BreakDecayRate = 8f;
    public const float ReelTime = 1.0f;
    public const float BrokenDamageMult = 1.5f;
    public const float ExposedDamageMult = 1.25f;

    /// <summary>The spine boss currently fighting (the HUD's boss bar overlay reads it).</summary>
    public static SpineBoss Active { get; private set; }

    public BossDef Def { get; private set; }
    public int AttackTier { get; private set; }
    public float SpeedMult { get; private set; } = 1f;
    public int ProjectileDamage { get; private set; } = 1;
    public int PhaseIndex { get; private set; }
    public int PhaseCount => Def?.Phases.Count ?? 1;
    public PhaseDef Phase => Def?.Phases[Mathf.Clamp(PhaseIndex, 0, PhaseCount - 1)];

    public float BreakMeter { get; private set; }
    public bool IsBroken => _brokenLeft > 0f;
    public bool BreakLocked => _breakLockLeft > 0f;
    public bool IsReeling => _reelLeft > 0f;
    /// <summary>A strike is being announced that a blade can parry.</summary>
    public bool CanBeParriedNow => _runner?.CurrentTelegraph?.Parryable == true;
    /// <summary>A strike of this boss was parried at least once.</summary>
    public bool WasParried { get; private set; }
    public bool InTransition => _transitionLeft > 0f;
    public virtual bool IsExposed => _runner?.IsExposed == true;
    /// <summary>How much more damage an Exposed boss takes.</summary>
    protected virtual float ExposedMult => ExposedDamageMult;
    /// <summary>Reeling from a parry or Broken.</summary>
    public bool IsStaggered => IsReeling || IsBroken;

    public override bool IsInvulnerable => base.IsInvulnerable || InTransition;

    private Node2D _target;
    /// <summary>The hero (looked up on demand, so it is known even before the first fight tick).</summary>
    protected Node2D Target
    {
        get
        {
            if (_target == null || !IsInstanceValid(_target)) _target = GetTree()?.GetFirstNodeInGroup("player") as Node2D;
            return _target;
        }
    }
    protected bool HasPlayer => Target != null && IsInstanceValid(Target);
    protected AttackRunner Runner => _runner;
    /// <summary>The running attack, only to look at (Glass View).</summary>
    public AttackRunner Running => _runner;
    /// <summary>What the end screen says when the running attack kills the hero (its body, between attacks).</summary>
    public virtual Player.HurtCause AttackCause => Player.HurtCause.OfBoss(ScreenName, _runner?.Attack.Id);
    protected override Player.HurtCause TouchCause => AttackCause;
    protected BossBulletPool Pool { get; private set; }

    private AttackRunner _runner;
    private AttackSelector _selector;
    private float _restLeft;
    private float _transitionLeft, _brokenLeft, _breakLockLeft, _reelLeft;
    private float _sinceBreakGain = 99f;
    private bool _pendingTransition;
    private bool _lockOff;
    private float _freezeTime, _freezeImmune;
    private TelegraphDecal _decal;
    private BossStateRing _stateRing;
    private bool _goldCueShown, _lockCueShown;
    private Tween _cueTween;

    /// <summary>The boss's moves and phases at a given attack tier (0-2).</summary>
    protected abstract BossDef BuildDef(int tier);

    /// <summary>Seconds after the intro before the first attack.</summary>
    protected virtual float FirstAttackDelay => 1.5f;

    /// <summary>Texture for normal bullets (null = the default crimson tear).</summary>
    protected virtual Texture2D BulletTexture => null;

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        AttackTier = Systems.DifficultyScaler.GetBossAttackTier(floor, mode);
        _difficultyHealth = Systems.DifficultyScaler.GetProfile(mode).HpMult;
        SpeedMult = Systems.DifficultyScaler.GetProjectileSpeedMultiplier(floor, mode);
        ProjectileDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode);
        Def = BuildDef(AttackTier);
    }

    public override void _Ready()
    {
        base._Ready();
        Def ??= BuildDef(AttackTier);
        Pool = new BossBulletPool();
        AddChild(Pool);
        _stateRing = new BossStateRing { Radius = ((CollisionShape?.Shape as CircleShape2D)?.Radius ?? 24f) + 10f };
        AddChild(_stateRing);
        _restLeft = FirstAttackDelay;
        Active = this;
    }

    public override void _ExitTree()
    {
        if (Active == this) Active = null;
        base._ExitTree();
    }

    private AttackSelector Selector
    {
        get
        {
            if (_selector == null)
            {
                _selector = new AttackSelector(Rng.Deck);
                _selector.SetDeck(Phase.Deck, Phase.First);
            }
            return _selector;
        }
    }

    // ══════════════════════════════════════════════
    //  LIFECYCLE (runs once the intro is over)
    // ══════════════════════════════════════════════

    protected sealed override void EnemyPhysicsProcess(double delta)
    {
        float dt = (float)delta;
        TickBreakMeter(dt);

        float statusScale = StatusTimeScale(dt);
        if (_pendingTransition && !InTransition) StartTransition();

        if (InTransition)
        {
            Velocity = Vector2.Zero;
            _transitionLeft -= dt;
            if (_transitionLeft <= 0f) EndTransition();
        }
        else if (IsBroken)
        {
            Velocity = Vector2.Zero;
            _brokenLeft -= dt;
            BreakMeter = BreakMax * Mathf.Max(0f, _brokenLeft) / BreakDuration;
            if (_brokenLeft <= 0f) { BreakMeter = 0f; OnBreakEnd(); _restLeft = 0.4f; }
        }
        else if (IsReeling)
        {
            Velocity = Vector2.Zero;
            _reelLeft -= dt;
            if (_reelLeft <= 0f) { OnReelEnd(); _restLeft = 0.4f; }
        }
        else if (_runner != null)
        {
            _runner.Scale = statusScale;
            // Standing still unless a custom step (a charge) moves it; knockback can't build into drift
            if (_runner.CurrentStep is not CustomStep) Velocity = Vector2.Zero;
            _runner.Tick(dt);
            if (_runner.Done)
            {
                _runner = null;
                _restLeft = Phase.Rest;
            }
        }
        else
        {
            IdleMove(dt);
            _restLeft -= dt;
            if (_restLeft <= 0f && !DebugHoldAttacks) StartNextAttack();
        }

        TickStepOff(dt);
        LateTick(dt);
        _stateRing?.Show(InTransition ? BossStateRing.Mode.Veiled : IsBroken ? BossStateRing.Mode.Broken : IsExposed ? BossStateRing.Mode.Exposed : BossStateRing.Mode.None);
        EmitBossHealth();
    }

    /// <summary>Runs at the end of every fight tick, whatever the boss is doing.</summary>
    protected virtual void LateTick(float dt) { }

    /// <summary>Movement between attacks (default: stand still).</summary>
    protected virtual void IdleMove(float dt) => Velocity = Vector2.Zero;

    private void StartNextAttack()
    {
        float dist = HasPlayer ? GlobalPosition.DistanceTo(Target.GlobalPosition) : 0f;
        string id = Selector.Next(a => dist <= (Def.Attack(a)?.MaxRange ?? float.MaxValue) && CanUse(a));
        if (id == null) { _restLeft = 0.3f; return; }
        StartAttack(Def.Attack(id));
    }

    /// <summary>
    /// Whether a move makes sense right now (an egg clutch while the brood is full does not). A card that
    /// can't be used waits in the bag, so this never changes the shuffles.
    /// </summary>
    protected virtual bool CanUse(string attackId) => true;

    private void StartAttack(AttackDef attack)
    {
        // A fixed number of draws per attack: the params stream never depends on player behaviour
        var p = new float[attack.ParamDraws];
        for (int i = 0; i < p.Length; i++) p[i] = Rng.Params.Randf();
        _runner = new AttackRunner(attack, this, p);
        _goldCueShown = false;
        LogAttack(attack.Id);
        _runner.Tick(0f); // the first step (its warning) begins the same frame the attack starts
    }

    private float StatusTimeScale(float dt)
    {
        float scale = 1f;
        bool frozen = StatusManager?.HasEffect(StatusEffectType.Freeze) == true;
        _freezeImmune = Mathf.Max(0f, _freezeImmune - dt);
        if (frozen && _freezeImmune <= 0f)
        {
            scale = 0.5f;
            _freezeTime += dt;
            if (_freezeTime >= 1.5f) { _freezeImmune = 8f; _freezeTime = 0f; }
        }
        else if (!frozen) _freezeTime = 0f;
        if (StatusManager?.HasEffect(StatusEffectType.Slow) == true) scale = Mathf.Min(scale, 0.85f);
        return scale;
    }

    // ══════════════════════════════════════════════
    //  DAMAGE: Exposed / Broken multipliers and the phase lock
    // ══════════════════════════════════════════════

    /// <summary>The guard lets this much through before it stiffens: so many seconds of its steady rate.</summary>
    public const float GuardSlack = 1.5f;
    /// <summary>The least the guard ever lets through.</summary>
    public const float GuardFloor = 0.4f;
    private float _guardLoad;   // damage taken outside openings, draining at the steady rate

    /// <summary>
    /// The guard: 1 while recent damage stays under the steady rate, down to <see cref="GuardFloor"/> when it
    /// pours in faster (a blade that never leaves, a strong build). Exposed and Broken bosses have no guard, so
    /// the openings are where burst damage pays. Pure, for the tests.
    /// </summary>
    public static float GuardFactor(float load, float ratePerSecond)
    {
        float slack = ratePerSecond * GuardSlack;
        return slack <= 0f ? 1f : Mathf.Clamp(2f - load / slack, GuardFloor, 1f);
    }

    /// <summary>For the boss bar: 0 without a guard (an opening, or a boss that has none), else how stiff it is, from 0 (hits land whole) to 1 (at its floor).</summary>
    public float GuardStiffness => IsBroken || IsExposed ? 0f : (1f - GuardFactor(_guardLoad, GuardRate)) / (1f - GuardFloor);
    /// <summary>This boss guards itself outside its openings.</summary>
    public bool HasGuard => GuardRate > 0f;

    /// <summary>
    /// The damage a second the guard lets through untouched. It follows the floor's share of the boss's health but
    /// not the difficulty's: if it did, Hard and Nightmare would hand their extra health straight back to a blade.
    /// </summary>
    private float GuardRate => Def is { GuardSeconds: > 0f } ? MaxHealth / _difficultyHealth / Def.GuardSeconds : 0f;
    private float _difficultyHealth = 1f;   // how much of MaxHealth's scaling came from the difficulty

    protected override float ModifyIncomingDamage(float damage)
    {
        if (Def == null) return damage;
        if (IsBroken) damage *= BrokenDamageMult;
        else if (IsExposed) damage *= ExposedMult;
        else damage *= GuardFactor(_guardLoad, GuardRate);

        if (!_lockOff && PhaseIndex + 1 < PhaseCount)
        {
            float threshold = Def.Phases[PhaseIndex + 1].HpFrom * MaxHealth;
            if (CurrentHealth - damage <= threshold)
            {
                damage = Mathf.Max(0f, CurrentHealth - threshold);
                _pendingTransition = true;
            }
        }
        // Only damage that was dealt stiffens the guard, not what the phase lock held back
        if (!IsBroken && !IsExposed) _guardLoad = Mathf.Min(_guardLoad + damage, GuardRate * GuardSlack * 2f);
        // A hit that reaches the phase lock doesn't feed the meter: the transition would cancel the Break
        if (IsExposed && damage > 0f && !_pendingTransition) AddBreak(damage / MaxHealth * 100f);
        return damage;
    }

    // ══════════════════════════════════════════════
    //  PHASE TRANSITIONS
    // ══════════════════════════════════════════════

    private void StartTransition()
    {
        _pendingTransition = false;
        if (PhaseIndex + 1 >= PhaseCount) return;
        CancelAttack();
        EndReel();
        if (IsBroken) { _brokenLeft = 0f; _breakLockLeft = 0f; BreakMeter = 0f; OnBreakEnd(); }
        PhaseIndex++;
        _transitionLeft = Phase.TransitionTime;
        EnemyProjectile.ClearAll(GetTree()); // a phase change clears the board
        Systems.TimeScaleService.Push(this, 0.05f, 0.15f);
        Systems.CameraShaker.Shake(0.4f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.PhaseShift, 0.0f);
        Systems.ScreenFlash.Pulse(this);
        if (!string.IsNullOrEmpty(Phase.Banner))
            UI.HUD.Instance?.ShowEscalationBanner(Phase.Banner, Phase.BannerSub, AuraTint);
        OnPhaseStart(PhaseIndex);
        Systems.GameEvents.RaiseBossPhase(DisplayName, PhaseIndex + 1, PhaseCount);
        FloorShade.Under(this);
        BossWave.Spawn(this, GlobalPosition, AuraTint, 320f);
    }

    private void EndTransition()
    {
        _transitionLeft = 0f;
        Selector.SetDeck(Phase.Deck, Phase.First);
        _restLeft = 0.5f;
        OnTransitionEnd(PhaseIndex);
    }

    /// <summary>A new phase begins (the transition is starting): visuals, poses.</summary>
    protected virtual void OnPhaseStart(int phase) { }
    protected virtual void OnTransitionEnd(int phase) { }

    /// <summary>Colour for banners and cues.</summary>
    protected virtual Color AuraTint => new(1.0f, 0.85f, 0.4f);

    // ══════════════════════════════════════════════
    //  VEIL BREAK, PARRY, REEL
    // ══════════════════════════════════════════════

    /// <summary>Adds to the Veil Break meter (ignored while Broken, locked or in a transition).</summary>
    public void AddBreak(float amount)
    {
        if (amount <= 0f || IsDead || IsBroken || BreakLocked || InTransition) return;
        BreakMeter = Mathf.Min(BreakMax, BreakMeter + amount);
        _sinceBreakGain = 0f;
        if (BreakMeter >= BreakMax) StartBreak();
    }

    private void TickBreakMeter(float dt)
    {
        _guardLoad = Mathf.Max(0f, _guardLoad - GuardRate * dt);
        _breakLockLeft = Mathf.Max(0f, _breakLockLeft - dt);
        if (IsBroken) return;
        _sinceBreakGain += dt;
        if (_sinceBreakGain > BreakDecayDelay && BreakMeter > 0f)
            BreakMeter = Mathf.Max(0f, BreakMeter - BreakDecayRate * dt);
    }

    private void StartBreak()
    {
        CancelAttack();
        EndReel();
        _brokenLeft = BreakDuration;
        _breakLockLeft = BreakLockTime;
        Systems.TimeScaleService.Push(this, 0.05f, 0.12f);   // a big moment gets a short freeze
        Systems.CameraShaker.Shake(0.5f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.VeilBreak, 0.0f);
        Systems.ScreenFlash.Pulse(this, 0.7f);
        BossWave.Spawn(this, GlobalPosition, new Color(0.55f, 0.95f, 1.0f), 200f);
        UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -44), "VEIL BREAK!",
            new Color(0.55f, 0.95f, 1.0f), true);
        OnBreakStart();
    }

    protected virtual void OnBreakStart() { }
    protected virtual void OnBreakEnd() { }

    /// <summary>Ends a reel early (Break, phase change, forced attack, death), restoring the boss's look.</summary>
    private void EndReel()
    {
        if (_reelLeft <= 0f) return;
        _reelLeft = 0f;
        OnReelEnd();
    }

    /// <summary>Blade hit: parries a parryable warning (the attack is cancelled, the boss reels).</summary>
    public override void OnMeleeHit(Vector2 slashDirection)
    {
        if (IsDead || InTransition || IsBroken || _runner?.CurrentTelegraph?.Parryable != true) return;
        Systems.GameEvents.RaiseBossParried(ScreenName, _runner.Attack.Id);
        CancelAttack();
        WasParried = true;
        _reelLeft = ReelTime;
        ApplyKnockback(slashDirection, 260f);
        Systems.TimeScaleService.Push(this, 0.05f, 0.12f);
        Systems.CameraShaker.Shake(0.4f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Parry, 0.0f, 3.0f);
        UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -40), "PARRIED!",
            new Color(0.45f, 1.0f, 0.95f), true);
        Systems.GameEvents.RaiseProjectileDeflected(); // counts toward Deflector like a deflected shot
        OnParried(slashDirection);
        AddBreak(ParryBreak);
    }

    protected virtual void OnParried(Vector2 slashDirection) { }
    protected virtual void OnReelEnd() { }

    /// <summary>A fragile bullet of this boss was popped.</summary>
    public void OnFragilePopped(EnemyProjectile bullet) => AddBreak(FragileGain);
    protected virtual float FragileGain => FragileBreak;

    /// <summary>A parryable bullet of this boss was deflected by a blade.</summary>
    public void OnParryableDeflected(EnemyProjectile bullet) => AddBreak(NeedleBreak);

    /// <summary>Break gained per deflected parryable bullet (less for a boss that fires them in volleys).</summary>
    protected virtual float NeedleBreak => ParryBreak;

    // ══════════════════════════════════════════════
    //  TOUCH: moves that carry the boss over the hero
    // ══════════════════════════════════════════════

    private const uint PlayerLayer = 2u;
    private float _stepOffLeft;

    /// <summary>
    /// The boss stops pushing and hurting the hero by contact (a leap, a glide, a teleport). It can still
    /// be hit unless its collision layer is cleared too.
    /// </summary>
    protected void StopTouching()
    {
        _stepOffLeft = 0f;
        CollisionMask &= ~PlayerLayer;
    }

    /// <summary>
    /// Contact comes back once the hero has stepped off the boss, or after <paramref name="maxSeconds"/>,
    /// so arriving on top of them never counts as a touch.
    /// </summary>
    protected void TouchWhenClear(float maxSeconds)
    {
        if ((CollisionMask & PlayerLayer) != 0u) return;
        _stepOffLeft = maxSeconds;
        TickStepOff(0f);
    }

    private void TickStepOff(float dt)
    {
        if (_stepOffLeft <= 0f) return;
        _stepOffLeft -= dt;
        // The hero is a 24x28 box: its corners reach 18.4 px
        float clear = ((CollisionShape?.Shape as CircleShape2D)?.Radius ?? 24f) + 20f;
        if (_stepOffLeft > 0f && HasPlayer && GlobalPosition.DistanceTo(Target.GlobalPosition) <= clear) return;
        _stepOffLeft = 0f;
        CollisionMask |= PlayerLayer;
    }

    /// <summary>True while the boss can touch and push the hero (debug/test helper).</summary>
    public bool DebugTouchesHero() => (CollisionMask & PlayerLayer) != 0u;

    private void CancelAttack()
    {
        var run = _runner;
        _runner = null;
        run?.Cancel();
    }

    // ══════════════════════════════════════════════
    //  ATTACK HOST: default telegraphs and emitters
    // ══════════════════════════════════════════════

    /// <summary>One of an attack's random numbers (0.5 if it drew fewer).</summary>
    protected static float P(float[] p, int i) => p != null && i < p.Length ? p[i] : 0.5f;

    /// <summary>The room's floor in global coordinates, <paramref name="inset"/> px in from its outer edge.</summary>
    protected Rect2 Arena(float inset)
    {
        Vector2 origin = (GetParent() as Node2D)?.GlobalPosition ?? Vector2.Zero;
        return new Rect2(origin + new Vector2(inset, inset),
            new Vector2(Systems.Room.RoomWidth - 2f * inset, Systems.Room.RoomHeight - 2f * inset));
    }

    /// <summary>Where the running step starts: warnings lie and bullets fly from there.</summary>
    protected virtual Vector2 AttackFrom => GlobalPosition;

    protected float AngleToPlayer() =>
        HasPlayer && Target.GlobalPosition != AttackFrom ? (Target.GlobalPosition - AttackFrom).Angle() : 0f;

    public virtual void TelegraphBegin(AttackRunner run, TelegraphDef t)
    {
        run.Aim = AngleToPlayer();
        _goldCueShown = _lockCueShown = false;
        if (t.Cue is Systems.SfxType cue) Systems.AudioManager.Instance?.PlaySfx(cue, 0.0f, -3.0f);
        FinishDecal();
        TelegraphDecal.Shape? shape = t.Shape switch
        {
            TelegraphShape.Circle => TelegraphDecal.Shape.Circle,
            TelegraphShape.Line => TelegraphDecal.Shape.Line,
            TelegraphShape.Ring => TelegraphDecal.Shape.Ring,
            TelegraphShape.Cone => TelegraphDecal.Shape.Cone,
            _ => null
        };
        if (shape == null) return;
        var at = t.Shape == TelegraphShape.Circle && HasPlayer ? Target.GlobalPosition : AttackFrom;
        _decal = TelegraphDecal.Spawn(this, shape.Value, at, t.Duration, t.Parryable ? new Color(1f, 0.82f, 0.35f) : null);
        _decal.Radius = t.Radius;
        if (t.Length > 0f) _decal.Length = t.Length;
        if (t.Width > 0f) _decal.Width = t.Width;
        _decal.Direction = Vector2.FromAngle(run.Aim);
        _decal.ExternalProgress = 0f; // driven by the runner, so it slows down with the attack
    }

    public virtual void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked)
    {
        if (t.Aimed && !locked)
        {
            run.Aim = AngleToPlayer();
            if (_decal != null && IsInstanceValid(_decal)) _decal.Direction = Vector2.FromAngle(run.Aim);
        }
        if (_decal != null && IsInstanceValid(_decal) && t.Duration > 0f) _decal.ExternalProgress = 1f - remaining / t.Duration;
        // The aim (or landing spot) stops following: the decal's edge turns white with a tick
        if (locked && !_lockCueShown && t.Aimed)
        {
            _lockCueShown = true;
            if (CurrentDecal is TelegraphDecal d) d.Locked = true;
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.AimLock, 0.0f, -6.0f);
        }
        // Parryable: gold flash and a high "ting" just before the strike
        if (t.Parryable && !_goldCueShown && remaining <= t.GoldCueLead)
        {
            _goldCueShown = true;
            ShowGoldCue();
        }
    }

    public virtual void TelegraphEnd(AttackRunner run, TelegraphDef t) => FinishDecal();

    /// <summary>The floor decal of the running telegraph (null if none).</summary>
    protected TelegraphDecal CurrentDecal => _decal != null && IsInstanceValid(_decal) ? _decal : null;

    protected void FinishDecal()
    {
        if (_decal != null && IsInstanceValid(_decal)) _decal.Finish();
        _decal = null;
    }

    /// <summary>The parry cue: a gold flash on the boss and a high "ting".</summary>
    protected virtual void ShowGoldCue()
    {
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.GoldCue, 0.0f);
        if (Sprite?.Material is ShaderMaterial mat)
        {
            mat.SetShaderParameter("flash_color", new Color(1.0f, 0.85f, 0.35f));
            _cueTween?.Kill();
            var tw = _cueTween = CreateTween();
            tw.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter(Systems.Names.Flash, v)), 0.9f, 0.0f, 0.22);
            tw.TweenCallback(Callable.From(() => mat.SetShaderParameter("flash_color", Colors.White)));
        }
    }

    protected override bool ShowingWarning => _runner?.CurrentTelegraph != null;
    public override bool ShowingCueFlash => _cueTween?.IsRunning() == true;

    public virtual void Emit(AttackRunner run, EmitterDef e, int burst)
    {
        bool ring = e.SpreadDeg >= 359.9f;
        if (ring && e.GapWidth > 0)
        {
            if (burst == 0 || e.Gap == GapMode.FacingPlayer)
                run.GapIndex = PatternMath.GapIndexFacing(AngleToPlayer(), e.Count, e.GapWidth);
            else if (e.Gap == GapMode.Drift)
            {
                float roll = run.Params.Length > 0 ? run.Params[burst % run.Params.Length] : 0.5f;
                run.GapIndex = PatternMath.Mod(run.GapIndex + (roll < 0.5f ? e.MaxGapDrift : -e.MaxGapDrift), e.Count);
            }
        }
        float aim = e.Aim == AimMode.Player ? run.Aim : 0f;
        int damage = Mathf.Max(1, ProjectileDamage * e.Damage);
        float turn = e.SpinDeg != 0f ? run.SpinBase + PatternMath.Deg(e.SpinDeg) * burst * run.SpinDir : 0f;
        foreach (var shot in PatternMath.Burst(e, aim, run.GapIndex, turn))
            SpawnBullet(Vector2.FromAngle(shot.Angle), e.Speed, shot.Kind, damage);
        // One soft sound per pattern; of a spiral's many bursts every third
        if (e.SpinDeg == 0f) Systems.AudioManager.Instance?.PlaySfx(ring ? Systems.SfxType.BurstRing : Systems.SfxType.BurstFan, 0.03f);
        else if (burst % 3 == 0) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BurstSpiral, 0.03f);
    }

    public virtual bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt) => true;

    public virtual void Cancelled(AttackRunner run) => FinishDecal();

    /// <summary>Fires one bullet from the boss (pooled; speed scaled by difficulty).</summary>
    protected EnemyProjectile SpawnBullet(Vector2 dir, float speed, BulletKind kind = BulletKind.Normal, int damage = -1)
    {
        var b = Pool.Get();
        b.Launch(AttackFrom, dir.Normalized(), speed * SpeedMult, damage < 0 ? ProjectileDamage : damage, kind, BulletTexture, this);
        return b;
    }

    /// <summary>The figure keeps the pose of the killing blow: resetting its looks must do nothing.</summary>
    protected bool KeepsPose => HasFinale;

    protected override void Die()
    {
        DecideStaging();
        CancelAttack();
        EndReel();
        _transitionLeft = 0f;
        Pool?.ReturnAll();
        base.Die();
    }

    // ══════════════════════════════════════════════
    //  DEBUG / TEST HELPERS
    // ══════════════════════════════════════════════

    public override void DebugKill()
    {
        _lockOff = true;
        _transitionLeft = 0f;
        _pendingTransition = false;
        base.DebugKill();
    }

    /// <summary>Starts a named attack now (debug/test helper).</summary>
    public void DebugForceAttack(string id)
    {
        var a = Def?.Attack(id);
        if (a == null || InTransition || IsBroken) return;
        CancelAttack();
        EndReel();
        StartAttack(a);
    }

    /// <summary>Stops the boss from starting attacks on its own (debug/test helper; forced attacks still run).</summary>
    public bool DebugHoldAttacks { get; set; }

    /// <summary>Empties and unlocks the Veil Break meter (debug/test helper).</summary>
    public void DebugResetBreak()
    {
        BreakMeter = 0f;
        _breakLockLeft = 0f;
        _sinceBreakGain = 0f;
    }

    public float DebugBreak() => BreakMeter;
    public float DebugGuardRate() => GuardRate;
    /// <summary>The running attack's time scale (debug/test helper; -1 with no attack).</summary>
    public float DebugRunnerScale() => _runner?.Scale ?? -1f;
    public void DebugAddBreak(float amount) => AddBreak(amount);
    public int DebugPhase() => PhaseIndex;
    public string DebugRunner() => _runner == null ? "" : $"{_runner.Attack.Id}:{_runner.Stage}:{_runner.StepIndex}";
    public string DebugPool() => Pool == null ? "" : $"{Pool.Created}/{Pool.Available}";

    /// <summary>Fires a few bullets of a kind straight at the player (debug/test helper): "fragile" or "parryable".</summary>
    public void DebugShoot(string kind, int count, float speed)
    {
        var k = kind == "fragile" ? BulletKind.Fragile : kind == "parryable" ? BulletKind.Parryable : BulletKind.Normal;
        float a = AngleToPlayer();
        for (int i = 0; i < count; i++)
            SpawnBullet(Vector2.FromAngle(a + (i - (count - 1) / 2f) * 0.12f), speed, k);
    }
}
