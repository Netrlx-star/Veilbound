using System;

namespace Veilbound.Bosses.Spine;

/// <summary>What a boss does when its running attack reaches each kind of step.</summary>
public interface IAttackHost
{
    /// <summary>A telegraph starts: show its warning and choose its aim.</summary>
    void TelegraphBegin(AttackRunner run, TelegraphDef t);
    /// <summary>Every tick of a telegraph. <paramref name="locked"/>: past the aim-lock point (stop tracking).</summary>
    void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked);
    /// <summary>The telegraph ran to its end (the damage comes next).</summary>
    void TelegraphEnd(AttackRunner run, TelegraphDef t);
    /// <summary>Fire burst number <paramref name="burst"/> of an emitter.</summary>
    void Emit(AttackRunner run, EmitterDef e, int burst);
    /// <summary>Run a custom step for one tick; return true once it has finished.</summary>
    bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt);
    /// <summary>The attack was cut short (parry, Break, phase change, death): clear its visuals.</summary>
    void Cancelled(AttackRunner run);
}

/// <summary>
/// Plays one <see cref="AttackDef"/> as a timeline, one step at a time, driven by <see cref="Tick"/>
/// from the physics tick (no wall-clock timers, so it is deterministic and can be stepped in tests).
/// An emitter or damaging custom step can only run after the telegraph before it has finished.
/// After the last step comes the recovery; its first <c>ExposedTime</c> seconds are Exposed.
/// </summary>
public sealed class AttackRunner
{
    public enum RunStage { Steps, Recovery, Done }

    public AttackDef Attack { get; }
    public IAttackHost Host { get; }
    /// <summary>Random numbers drawn when the attack started (always <c>ParamDraws</c> of them).</summary>
    public float[] Params { get; }

    public RunStage Stage { get; private set; } = RunStage.Steps;
    public int StepIndex { get; private set; }
    public float StepTime { get; private set; }
    /// <summary>Seconds since the attack started (scaled time).</summary>
    public float Time { get; private set; }
    public float RecoveryLeft { get; private set; }
    public float ExposedLeft { get; private set; }
    public bool IsExposed => Stage == RunStage.Recovery && ExposedLeft > 0f;
    public bool Done => Stage == RunStage.Done;

    /// <summary>Time dilation (statuses on the boss slow its attacks): 1 = normal speed.</summary>
    public float Scale { get; set; } = 1f;

    /// <summary>Aim chosen at the telegraph (radians), shared with the emitters that follow.</summary>
    public float Aim { get; set; }
    /// <summary>Ring slot of the current gap (drifts between bursts).</summary>
    public int GapIndex { get; set; }
    /// <summary>Where a spiral starts (radians) and which way it turns (1 or -1).</summary>
    public float SpinBase { get; set; }
    public float SpinDir { get; set; } = 1f;
    /// <summary>Scratch value a boss can use during custom steps.</summary>
    public object State { get; set; }

    private int _burst;
    private float _burstTimer;
    private bool _stepStarted;

    public AttackRunner(AttackDef attack, IAttackHost host, float[] parameters)
    {
        Attack = attack;
        Host = host;
        Params = parameters ?? Array.Empty<float>();
    }

    public AttackStep CurrentStep => Stage == RunStage.Steps && StepIndex < Attack.Steps.Count ? Attack.Steps[StepIndex] : null;

    /// <summary>The telegraph being shown right now, or null.</summary>
    public TelegraphDef CurrentTelegraph => CurrentStep is TelegraphStep t ? t.Def : null;

    /// <summary>Seconds until the current telegraph strikes (0 if none).</summary>
    public float TelegraphRemaining => CurrentStep is TelegraphStep t ? MathF.Max(0f, t.Def.Duration - StepTime) : 0f;

    public void Tick(float dt)
    {
        if (Stage == RunStage.Done) return;
        dt *= Scale;
        Time += dt;

        if (Stage == RunStage.Recovery)
        {
            RecoveryLeft -= dt;
            ExposedLeft = MathF.Max(0f, ExposedLeft - dt);
            if (RecoveryLeft <= 0f) Stage = RunStage.Done;
            return;
        }

        var step = Attack.Steps[StepIndex];
        if (!_stepStarted)
        {
            _stepStarted = true;
            StepTime = 0f;
            switch (step)
            {
                case TelegraphStep t: Host.TelegraphBegin(this, t.Def); break;
                case EmitStep e:
                    _burst = 0;
                    _burstTimer = 0f;
                    break;
            }
        }
        else StepTime += dt;

        switch (step)
        {
            case TelegraphStep t:
            {
                float remaining = t.Def.Duration - StepTime;
                Host.TelegraphTick(this, t.Def, MathF.Max(0f, remaining), remaining <= t.Def.LockBefore);
                if (remaining <= 0f)
                {
                    Host.TelegraphEnd(this, t.Def);
                    Advance();
                }
                break;
            }
            case EmitStep e:
            {
                _burstTimer -= _burst == 0 ? 0f : dt;
                if (_burst == 0 || _burstTimer <= 0f)
                {
                    Host.Emit(this, e.Def, _burst);
                    _burst++;
                    _burstTimer = e.Def.Interval;
                    if (_burst >= Math.Max(1, e.Def.Repeat)) Advance();
                }
                break;
            }
            case WaitStep w:
                if (StepTime >= w.Seconds) Advance();
                break;
            case CustomStep c:
                if (Host.Custom(this, c, StepTime, dt) || StepTime >= c.MaxSeconds) Advance();
                break;
            default:
                Advance();
                break;
        }
    }

    private void Advance()
    {
        StepIndex++;
        _stepStarted = false;
        if (StepIndex >= Attack.Steps.Count)
        {
            Stage = RunStage.Recovery;
            RecoveryLeft = MathF.Max(Attack.Recovery, ExposedFor);
            ExposedLeft = ExposedFor;
            if (RecoveryLeft <= 0f) Stage = RunStage.Done;
        }
    }

    /// <summary>Stops the attack now (the host clears its visuals).</summary>
    public void Cancel()
    {
        if (Stage == RunStage.Done) return;
        Stage = RunStage.Done;
        Host.Cancelled(this);
    }

    /// <summary>Lengthens or shortens the Exposed window from inside a custom step (e.g. a charge that missed the wall).</summary>
    public void OverrideExposed(float seconds) => _exposedOverride = seconds;
    private float? _exposedOverride;
    internal float ExposedFor => _exposedOverride ?? Attack.ExposedTime;
}
