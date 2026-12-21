using System.Collections.Generic;
using Godot;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// Scene-free boss checks for the GDScript test suites (<c>load("res://scripts/bosses/spine/BossLab.cs").new()</c>):
/// the fairness audit, pattern numbers, deck sequences for a seed and stream save/restore.
/// </summary>
public partial class BossLab : RefCounted
{
    /// <summary>All audit problems for every spine boss and tier, one per line ("" when clean).</summary>
    public string AuditAll() => string.Join("\n", BossCatalog.AuditAll());

    /// <summary>Number of spine bosses in the catalog.</summary>
    public int BossCount() => BossCatalog.All.Count;

    /// <summary>
    /// The audit run on deliberately unfair attacks (0.2 s windup, a 0.1 s aim lock, fast bullets right
    /// after a short warning, a ring gap drifting 4 tears, a signature move with no opening, damage with
    /// no warning, a parry cue 0.1 s ahead, a ring gap narrower than the hero, rings fired every tick,
    /// a deck naming a missing attack): every rule should fire.
    /// </summary>
    public string AuditBadExample()
    {
        var bad = new BossDef("bad_boss", "BAD", new[]
        {
            new AttackDef("rushed", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, 0.2f, LockBefore: 0.1f, Aimed: true)),
                new EmitStep(new EmitterDef(5, 40f, AimMode.Player, 400f)),
            }, Recovery: 0.5f, Signature: true),
            new AttackDef("drifting", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, 0.6f)),
                new EmitStep(new EmitterDef(20, 360f, AimMode.Absolute, 150f, Repeat: 3, Interval: 0.6f, GapWidth: 3, Gap: GapMode.Drift, MaxGapDrift: 4)),
            }, Recovery: 1f),
            new AttackDef("unwarned", new AttackStep[] { new CustomStep("slam", 0.2f, Damaging: true) }, Recovery: 1f),
            new AttackDef("late_cue", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Cone, 0.6f, LockBefore: 0.6f, Parryable: true, GoldCueLead: 0.1f)),
                new CustomStep("strike", 0.1f, Damaging: true),
            }, Recovery: 1f, Melee: true),
            new AttackDef("narrow", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, 0.6f)),
                new EmitStep(new EmitterDef(40, 360f, AimMode.Absolute, 150f, GapWidth: 1, Gap: GapMode.FacingPlayer)),
            }, Recovery: 1f),
            new AttackDef("band", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, 0.6f)),
                new EmitStep(new EmitterDef(20, 360f, AimMode.Absolute, 150f, Repeat: 4, Interval: 0f, GapWidth: 3, Gap: GapMode.Drift, MaxGapDrift: 2)),
            }, Recovery: 1f),
        }, new[] { new PhaseDef(1f, new[] { "rushed", "drifting", "unwarned", "late_cue", "narrow", "band", "missing" }) });
        return string.Join("\n", BossAudit.Check(bad, 1f));
    }

    /// <summary>Numbers behind the ring rules for each ring emitter of every spine boss (tier 0 and 2).</summary>
    public string PatternReport()
    {
        var lines = new List<string>();
        foreach (var (id, build) in BossCatalog.All)
            foreach (int tier in new[] { 0, 2 })
                foreach (var a in build(tier).Attacks)
                    foreach (var s in a.Steps)
                        if (s is EmitStep e && e.Def.SpreadDeg >= 359.9f && e.Def.GapWidth > 0)
                        {
                            float clear = PatternMath.Clearance(BossAudit.MeleeStandRadius, PatternMath.GapAngle(e.Def.Count, e.Def.GapWidth));
                            float follow = e.Def.Gap == GapMode.Drift ? PatternMath.GapFollowSpeed(e.Def.Count, e.Def.MaxGapDrift, e.Def.Interval, BossAudit.BodyClearance) : 0f;
                            lines.Add(System.FormattableString.Invariant($"{id}/t{tier}/{a.Id}: {e.Def.Count} tears, gap {e.Def.GapWidth}, clearance {clear:0} px at {BossAudit.MeleeStandRadius:0} px, follow {follow:0} px/s"));
                        }
        return string.Join("\n", lines);
    }

    /// <summary>Clearance (px) between two bullets <paramref name="degrees"/> apart at radius <paramref name="radius"/>.</summary>
    public float Clearance(float radius, float degrees) => PatternMath.Clearance(radius, PatternMath.Deg(degrees));

    /// <summary>Bullets in one ring burst with a gap (count, gap width, gap slot) — checks the gap is really missing.</summary>
    public int BurstSize(int count, int gapWidth, int gapIndex) =>
        PatternMath.Burst(new EmitterDef(count, 360f, AimMode.Absolute, 100f, GapWidth: gapWidth, Gap: GapMode.Drift), 0f, gapIndex).Count;

    /// <summary>
    /// The attacks a boss's deck picks for a run seed in one phase. <paramref name="reach"/> per pick:
    /// "close" (melee moves usable), "far" (not), or "alternate". Returns "picks|shuffle1;shuffle2;…".
    /// </summary>
    public string DeckSequence(string bossClass, string seed, int floor, int phase, int count, string reach)
    {
        ulong runSeed = ulong.TryParse(seed, out var s) ? s : 1UL;
        using var rng = new BossRng(bossClass, floor, runSeed);
        var build = BossCatalog.ForClass(bossClass);
        if (build == null) return "unknown boss " + bossClass;
        var def = build(Systems.DifficultyScaler.GetBossAttackTier(floor, Systems.DifficultyMode.Normal));
        var selector = new AttackSelector(rng.Deck);
        selector.SetDeck(def.Phases[Mathf.Clamp(phase, 0, def.Phases.Count - 1)].Deck);
        var picks = new List<string>();
        for (int i = 0; i < count; i++)
        {
            bool close = reach == "close" || (reach == "alternate" && i % 2 == 0);
            picks.Add(selector.Next(id => close || (def.Attack(id)?.MaxRange ?? float.MaxValue) >= 9999f));
        }
        return string.Join(",", picks) + "|" + string.Join(";", selector.ShuffleLog);
    }

    /// <summary>
    /// Cinder Rain spots for 500 param rolls, boss above the hero: "fewest,minSpacing,maxFromHero,onHero".
    /// onHero counts rolls whose first spot is exactly on the hero.
    /// </summary>
    public string GoliathCinderReport()
    {
        var rnd = new System.Random(1234);
        int fewest = int.MaxValue, onHero = 0;
        float minSpacing = float.MaxValue, maxFrom = 0f;
        var hero = new Vector2(320, 240);
        for (int roll = 0; roll < 500; roll++)
        {
            var p = new float[6];
            for (int i = 0; i < 6; i++) p[i] = (float)rnd.NextDouble();
            var spots = BossEnemy.CinderSpots(hero + new Vector2((float)rnd.NextDouble() * 200 - 100, -150), hero, p);
            fewest = System.Math.Min(fewest, spots.Count);
            if (spots[0] == hero) onHero++;
            for (int a = 0; a < spots.Count; a++)
            {
                maxFrom = Mathf.Max(maxFrom, spots[a].DistanceTo(hero));
                for (int b = a + 1; b < spots.Count; b++) minSpacing = Mathf.Min(minSpacing, spots[a].DistanceTo(spots[b]));
            }
        }
        return System.FormattableString.Invariant($"{fewest},{minSpacing:0.0},{maxFrom:0.0},{onHero}");
    }

    /// <summary>Kinds of a fan burst as letters (N normal, F fragile): FragileEdges marks the ends.</summary>
    public string FanKinds(int count, int edges)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var shot in PatternMath.Burst(new EmitterDef(count, (count - 1) * 16f, AimMode.Player, 200f, FragileEdges: edges), 0f, 0))
            sb.Append(shot.Kind == BulletKind.Fragile ? 'F' : 'N');
        return sb.ToString();
    }

    /// <summary>Saving a stream's state mid-fight and restoring it gives the same continuation ("ok" or a mismatch).</summary>
    public string StreamRestore(string seed)
    {
        ulong runSeed = ulong.TryParse(seed, out var s) ? s : 1UL;
        using var rng = new BossRng("VeilSovereignBoss", 3, runSeed);
        for (int i = 0; i < 7; i++) rng.Deck.Randi();
        ulong state = rng.Deck.State;
        var a = new List<uint>();
        for (int i = 0; i < 5; i++) a.Add(rng.Deck.Randi());
        rng.Deck.State = state;
        for (int i = 0; i < 5; i++)
            if (rng.Deck.Randi() != a[i]) return $"mismatch at draw {i}";
        return "ok";
    }

    /// <summary>Plays one attack through a runner at 60 ticks/s and reports when it first deals damage ("id:seconds").</summary>
    public string FirstDamageTimes()
    {
        var lines = new List<string>();
        foreach (var (id, build) in BossCatalog.All)
            foreach (var a in build(0).Attacks)
                lines.Add(System.FormattableString.Invariant($"{a.Id}:{FirstDamage(a):0.00}"));
        return string.Join(",", lines);
    }

    private static float FirstDamage(AttackDef a)
    {
        var host = new ProbeHost();
        var run = new AttackRunner(a, host, new float[a.ParamDraws]);
        for (int i = 0; i < 3600 && !run.Done && host.FirstDamage < 0f; i++)
        {
            host.Now = run.Time;
            run.Tick(1f / 60f);
        }
        return host.FirstDamage;
    }

    private sealed class ProbeHost : IAttackHost
    {
        public float Now, FirstDamage = -1f;
        public void TelegraphBegin(AttackRunner run, TelegraphDef t) { }
        public void TelegraphTick(AttackRunner run, TelegraphDef t, float remaining, bool locked) { }
        public void TelegraphEnd(AttackRunner run, TelegraphDef t) { }
        public void Emit(AttackRunner run, EmitterDef e, int burst) { if (FirstDamage < 0f) FirstDamage = Now; }
        public bool Custom(AttackRunner run, CustomStep step, float elapsed, float dt)
        {
            if (step.Damaging && FirstDamage < 0f) FirstDamage = Now;
            return elapsed >= step.NominalSeconds;
        }
        public void Cancelled(AttackRunner run) { }
    }
}
