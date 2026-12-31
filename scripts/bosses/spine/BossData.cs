using System.Collections.Generic;

namespace Veilbound.Bosses.Spine;

// Boss attacks as data. Every move is a list of steps the AttackRunner plays on the physics tick:
// a telegraph (warning), then the damage (emitter bursts or a boss-specific custom step), then a
// recovery the player can punish. The data feeds three things: the fight itself, the startup
// validator (BossAudit: warning floors, ring gaps, lanes) and the headless tests.

/// <summary>Floor decal drawn while a telegraph runs (TelegraphDecal shapes, or the boss draws its own).</summary>
public enum TelegraphShape { None, Circle, Line, Ring, Cone, Custom }

/// <summary>Enemy bullet kinds. Fragile ones can be popped by tears and blades; parryable ones by blades.</summary>
public enum BulletKind { Normal, Fragile, Parryable }

/// <summary>How an emitter aims: at the player (the telegraph's locked aim) or at fixed angles.</summary>
public enum AimMode { Player, Absolute }

/// <summary>Where a ring's gap goes: none, facing the player, or drifting from the last gap.</summary>
public enum GapMode { None, FacingPlayer, Drift }

/// <summary>
/// A warning. <see cref="LockBefore"/>: the aim stops following the player this long before the
/// telegraph ends. <see cref="Parryable"/>: blade heroes can parry during it; a gold flash and "ting"
/// come <see cref="GoldCueLead"/> before the strike. <see cref="Cue"/>: the sound of its attack family,
/// the same every time, so a fight can be learnt by ear (the audit wants one on every warning).
/// </summary>
public sealed record TelegraphDef(
    TelegraphShape Shape,
    float Duration,
    float LockBefore = 0f,
    float Radius = 48f,
    float Length = 0f,
    float Width = 0f,
    bool Parryable = false,
    float GoldCueLead = 0.25f,
    bool Aimed = false,
    Systems.SfxType? Cue = null);

/// <summary>
/// One emitter: <see cref="Count"/> bullets per burst spread over <see cref="SpreadDeg"/> (360 = ring),
/// <see cref="Repeat"/> bursts <see cref="Interval"/> seconds apart. Rings can leave a gap of
/// <see cref="GapWidth"/> missing bullets that drifts at most <see cref="MaxGapDrift"/> per burst.
/// <see cref="FragileEvery"/> > 0 turns every n-th bullet of a burst into a fragile one;
/// <see cref="FragileEdges"/> > 0 makes that many bullets at each end of a fan fragile.
/// <see cref="SpinDeg"/>: a ring turns this far each burst (a spiral), starting at the attack's spin
/// angle and in its spin direction (<see cref="AttackRunner.SpinBase"/>, <see cref="AttackRunner.SpinDir"/>).
/// </summary>
public sealed record EmitterDef(
    int Count,
    float SpreadDeg,
    AimMode Aim,
    float Speed,
    int Repeat = 1,
    float Interval = 0f,
    int GapWidth = 0,
    GapMode Gap = GapMode.None,
    int MaxGapDrift = 0,
    BulletKind Kind = BulletKind.Normal,
    int FragileEvery = 0,
    int Damage = 1,
    int FragileEdges = 0,
    float SpinDeg = 0f);

public abstract record AttackStep;
public sealed record TelegraphStep(TelegraphDef Def) : AttackStep;
public sealed record EmitStep(EmitterDef Def) : AttackStep;
public sealed record WaitStep(float Seconds) : AttackStep;
/// <summary>
/// Boss-specific behaviour (a charge, a sweep strike). The boss runs it each tick until it reports
/// done or <see cref="MaxSeconds"/> passes. <see cref="Damaging"/> marks steps that can hurt the player,
/// which must come after a telegraph; <see cref="NominalSeconds"/> is its usual length (for audits).
/// <see cref="MarkerLead"/>: how long before each single hit its own mark shows, where a step has several.
/// </summary>
public sealed record CustomStep(string Name, float MaxSeconds, bool Damaging = false, float NominalSeconds = 0f, float MarkerLead = 0f) : AttackStep;

/// <summary>
/// A move. <see cref="Recovery"/>: seconds the boss stands still afterwards; the first
/// <see cref="ExposedTime"/> of them it is Exposed (takes more damage, feeds the Break meter).
/// <see cref="MaxRange"/>: only chosen when the player is this close (melee moves).
/// <see cref="ParamDraws"/>: random numbers drawn when it starts, always the same count, so the
/// boss's random streams never depend on how the player moves.
/// </summary>
public sealed record AttackDef(
    string Id,
    IReadOnlyList<AttackStep> Steps,
    float Recovery,
    float ExposedTime = 0f,
    float MaxRange = float.MaxValue,
    bool Signature = false,
    bool Melee = false,
    int ParamDraws = 2);

/// <summary>
/// A phase from <see cref="HpFrom"/> (share of max HP) down to the next phase. Its deck lists attack
/// ids (repeat an id to make it more common). Entering it plays a transition of
/// <see cref="TransitionTime"/> seconds (invulnerable, bullets cleared).
/// <see cref="AlwaysOpen"/>: no guard for the whole phase, and full Broken damage. <see cref="First"/>: the move it always begins with.
/// </summary>
public sealed record PhaseDef(
    float HpFrom,
    IReadOnlyList<string> Deck,
    float Rest = 0.5f,
    float TransitionTime = 1.2f,
    string Banner = "",
    string BannerSub = "",
    bool AlwaysOpen = false,
    string First = null);

/// <summary>
/// A boss as data. <paramref name="BaseHealth"/> is before floor and difficulty scaling.
/// <paramref name="GuardSeconds"/>: outside its openings the boss shrugs off part of any damage that comes in
/// faster than its whole Normal health in this many seconds (0 = no guard); see <see cref="SpineBoss.GuardFactor"/>.
/// </summary>
public sealed record BossDef(string Id, string Name, IReadOnlyList<AttackDef> Attacks, IReadOnlyList<PhaseDef> Phases,
    float BaseHealth = 0f, float GuardSeconds = 0f)
{
    public AttackDef Attack(string id)
    {
        foreach (var a in Attacks) if (a.Id == id) return a;
        return null;
    }
}
