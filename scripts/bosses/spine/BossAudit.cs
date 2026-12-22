using System;
using System.Collections.Generic;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// Checks boss data against the fairness rules from the boss update plan, without a scene: every
/// attack is stepped through an <see cref="AttackRunner"/> at 60 ticks a second with a recording host.
/// Run at startup by the content validator and by the headless tests. These are design rules, not
/// industry standards (no published source sets them); they keep a balance change from quietly
/// making a fight unfair.
/// </summary>
public static class BossAudit
{
    /// <summary>No damage sooner than this after an attack starts (average reaction time is ~0.3 s).</summary>
    public const float MinWindup = 0.35f;
    /// <summary>Melee-range attacks give a bit more, since the player is committed to a swing.</summary>
    public const float MinMeleeWindup = 0.40f;
    /// <summary>Aimed warnings stop following the player at least this long before they fire.</summary>
    public const float MinAimLock = 0.25f;
    /// <summary>Parryable strikes flash gold at least this long before they land.</summary>
    public const float MinGoldCue = 0.20f;
    /// <summary>Signature moves leave the boss Exposed at least this long.</summary>
    public const float MinSignatureExposed = 1.0f;
    /// <summary>A bullet fired from 60 px away must take at least this long to arrive, warning included.</summary>
    public const float MinTimeToImpact = 0.6f;
    public const float ImpactDistance = 60f;
    /// <summary>The player's hurtbox (24×28) longer side plus a margin: the width a gap must leave.</summary>
    public const float BodyClearance = 32f;
    /// <summary>Where melee heroes stand (sword reach 54 + boss body ~24 + margin).</summary>
    public const float MeleeStandRadius = 96f;
    /// <summary>Slowest hero walk speed, with a 10% margin: a drifting gap may never need more.</summary>
    public const float MaxFollowSpeed = 0.9f * 190f;
    /// <summary>Gapped rings fired closer together than this overlap into a band with no usable gap.</summary>
    public const float MinGapBurstInterval = 0.3f;
    /// <summary>From this far out a hero fits between two bullets of a spiral arm.</summary>
    public const float MaxSpiralFitRadius = 180f;
    /// <summary>Free band between two arms of a spiral, bullet edges not counted.</summary>
    public const float MinSpiralArmSpacing = 80f;

    private static string Inv(System.FormattableString s) => System.FormattableString.Invariant(s);

    /// <summary>All problems with one boss definition; empty when it passes.</summary>
    /// <param name="maxSpeedMult">Largest projectile speed multiplier the boss can be spawned with.</param>
    public static List<string> Check(BossDef def, float maxSpeedMult = 1f)
    {
        var problems = new List<string>();
        if (def == null) { problems.Add("boss definition missing"); return problems; }
        string who = def.Id;

        // Ids and decks
        var ids = new HashSet<string>();
        foreach (var a in def.Attacks)
            if (!ids.Add(a.Id)) problems.Add(Inv($"{who}: duplicate attack id '{a.Id}'"));
        if (def.Phases.Count == 0) problems.Add(Inv($"{who}: no phases"));
        float lastHp = 1.01f;
        for (int p = 0; p < def.Phases.Count; p++)
        {
            var ph = def.Phases[p];
            if (p == 0 && Math.Abs(ph.HpFrom - 1f) > 0.001f) problems.Add(Inv($"{who}: phase 1 must start at 100% HP"));
            if (ph.HpFrom >= lastHp) problems.Add(Inv($"{who}: phase {p + 1} threshold {ph.HpFrom:P0} is not below the previous one"));
            lastHp = ph.HpFrom;
            if (ph.Deck.Count == 0) problems.Add(Inv($"{who}: phase {p + 1} has an empty deck"));
            foreach (var id in ph.Deck)
                if (def.Attack(id) == null) problems.Add(Inv($"{who}: phase {p + 1} deck names unknown attack '{id}'"));
            if (p > 0 && ph.TransitionTime < 0.8f) problems.Add(Inv($"{who}: phase {p + 1} transition {ph.TransitionTime:0.##} s is too short to read"));
        }

        foreach (var a in def.Attacks)
        {
            CheckTimeline(who, a, maxSpeedMult, problems);
            foreach (var step in a.Steps)
                if (step is EmitStep e) CheckPattern(who, a.Id, e.Def, problems);
        }
        return problems;
    }

    // ── Timeline: warnings before damage ──

    private sealed class Recorder : IAttackHost
    {
        public readonly List<(float Time, string What, object Def)> Events = new();
        public float Now;
        public void TelegraphBegin(AttackRunner run, TelegraphDef t) => Events.Add((Now, "tele_begin", t));
        public void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked) { }
        public void TelegraphEnd(AttackRunner run, TelegraphDef t) => Events.Add((Now, "tele_end", t));
        public void Emit(AttackRunner run, EmitterDef e, int burst) => Events.Add((Now, "emit", e));
        public bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
        {
            if (elapsed == 0f) Events.Add((Now, step.Damaging ? "hurt" : "custom", step));
            return elapsed + 1e-4f >= step.NominalSeconds;
        }
        public void Cancelled(AttackRunner run) { }
    }

    private static void CheckTimeline(string who, AttackDef a, float maxSpeedMult, List<string> problems)
    {
        var rec = new Recorder();
        var run = new AttackRunner(a, rec, new float[a.ParamDraws]);
        const float dt = 1f / 60f;
        for (int i = 0; i < 60 * 30 && !run.Done; i++)
        {
            rec.Now = run.Time;
            run.Tick(dt);
        }
        if (!run.Done) problems.Add(Inv($"{who}/{a.Id}: never finishes"));

        float floor = a.Melee ? MinMeleeWindup : MinWindup;
        float? teleBegin = null, teleEnd = null;
        bool anyDamage = false;
        foreach (var (time, what, obj) in rec.Events)
        {
            switch (what)
            {
                case "tele_begin":
                {
                    var t = (TelegraphDef)obj;
                    teleBegin = time;
                    teleEnd = null;
                    if (t.Duration < floor) problems.Add(Inv($"{who}/{a.Id}: warning {t.Duration:0.00} s is under the {floor:0.00} s floor"));
                    if (t.Cue == null) problems.Add(Inv($"{who}/{a.Id}: warning has no sound"));
                    if (t.Aimed && t.LockBefore < MinAimLock) problems.Add(Inv($"{who}/{a.Id}: aim locks {t.LockBefore:0.00} s before firing (needs {MinAimLock:0.00} s)"));
                    if (t.Parryable && (t.GoldCueLead < MinGoldCue || t.GoldCueLead > t.Duration))
                        problems.Add(Inv($"{who}/{a.Id}: parry cue {t.GoldCueLead:0.00} s ahead (needs {MinGoldCue:0.00} s, within the warning)"));
                    break;
                }
                case "tele_end":
                    teleEnd = time;
                    break;
                case "emit":
                case "hurt":
                {
                    if (teleBegin == null) { problems.Add(Inv($"{who}/{a.Id}: deals damage before any warning")); break; }
                    if (teleEnd == null) problems.Add(Inv($"{who}/{a.Id}: deals damage while its warning is still running"));
                    if (!anyDamage && time < floor - 1e-3f)
                        problems.Add(Inv($"{who}/{a.Id}: first damage {time:0.00} s after it starts (floor {floor:0.00} s)"));
                    if (obj is EmitterDef e)
                    {
                        float speed = Math.Max(1f, e.Speed * maxSpeedMult);
                        float lead = time - teleBegin.Value + ImpactDistance / speed;
                        if (lead < MinTimeToImpact - 1e-3f)
                            problems.Add(Inv($"{who}/{a.Id}: bullets reach 60 px {lead:0.00} s after the warning starts (needs {MinTimeToImpact:0.00} s)"));
                    }
                    anyDamage = true;
                    break;
                }
            }
        }
        if (a.Signature && a.ExposedTime < MinSignatureExposed)
            problems.Add(Inv($"{who}/{a.Id}: signature move leaves only {a.ExposedTime:0.00} s Exposed (needs {MinSignatureExposed:0.00} s)"));
    }

    // ── Patterns: gaps a hero can actually use ──

    private static void CheckPattern(string who, string attack, EmitterDef e, List<string> problems)
    {
        bool ring = e.SpreadDeg >= 359.9f;
        if (ring && e.SpinDeg != 0f && e.Repeat > 1)
        {
            float fit = PatternMath.SpiralFitRadius(e.SpinDeg, e.Speed, e.Interval, BodyClearance);
            if (fit > MaxSpiralFitRadius)
                problems.Add(Inv($"{who}/{attack}: spiral arms are a wall out to {fit:0} px (max {MaxSpiralFitRadius:0})"));
            float spacing = PatternMath.SpiralArmSpacing(e.Count, e.SpinDeg, e.Speed, e.Interval);
            if (spacing < MinSpiralArmSpacing)
                problems.Add(Inv($"{who}/{attack}: spiral arms pass {spacing:0} px apart (needs {MinSpiralArmSpacing:0})"));
        }
        if (!ring || e.GapWidth <= 0) return;
        float gapClear = PatternMath.Clearance(MeleeStandRadius, PatternMath.GapAngle(e.Count, e.GapWidth));
        if (gapClear < BodyClearance)
            problems.Add(Inv($"{who}/{attack}: ring gap leaves {gapClear:0} px at {MeleeStandRadius:0} px (needs {BodyClearance:0})"));
        if (e.Repeat > 1 && e.Interval < MinGapBurstInterval)
            problems.Add(Inv($"{who}/{attack}: gapped rings {e.Interval:0.00} s apart overlap into a band (needs {MinGapBurstInterval:0.00} s)"));
        if (e.Gap == GapMode.Drift && e.Repeat > 1)
        {
            float follow = PatternMath.GapFollowSpeed(e.Count, e.MaxGapDrift, e.Interval, BodyClearance);
            if (follow > MaxFollowSpeed)
                problems.Add(Inv($"{who}/{attack}: following the drifting gap needs {follow:0} px/s (max {MaxFollowSpeed:0})"));
        }
    }
}
