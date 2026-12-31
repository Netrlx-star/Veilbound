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

    /// <summary>The form a seed deals to a floor's boss, "" for the known one.</summary>
    public string FormOn(string seed, int floor) => Systems.BossForms.On(ulong.Parse(seed), floor);

    /// <summary>The moves of one phase as the boss's data lists them, and the one it begins with.</summary>
    public string Deck(string bossClass, int phase)
    {
        var part = BossCatalog.ForClass(bossClass)(0).Phases[phase];
        return string.Join(",", part.Deck) + "|" + part.First;
    }

    /// <summary>
    /// The Quenched Goliath's stones over 3000 landings, a third of them in corners: "most at once, least px to the hero, between two, to the wall, landings without any".
    /// </summary>
    public float[] StoneReport()
    {
        var rnd = new System.Random(77);
        var room = new Rect2(64, 64, 1152, 592);
        float to = BossEnemy.StoneFromWall;
        var floor = room.Grow(-to);
        int most = 0, none = 0;
        float hero = 9999f, between = 9999f, wall = 9999f;
        for (int n = 0; n < 300; n++)
        {
            var standing = new List<Vector2>();
            for (int landing = 0; landing < 10; landing++)
            {
                // The oldest stones may have gone in the meantime
                if (standing.Count > 0 && rnd.Next(3) == 0) standing.RemoveAt(0);
                var him = new Vector2(92 + (float)rnd.NextDouble() * 1096, 92 + (float)rnd.NextDouble() * 536);
                if (landing % 3 == 0) him = new Vector2(rnd.Next(2) == 0 ? 92 : 1188, rnd.Next(2) == 0 ? 92 : 628);
                var at = him + Vector2.FromAngle((float)rnd.NextDouble() * Mathf.Tau) * (float)rnd.NextDouble() * 160f;
                var spots = BossEnemy.StoneSpots(floor, him, at, standing, (float)rnd.NextDouble());
                if (spots.Count == 0 && standing.Count < BossEnemy.MaxStones) none++;
                foreach (var s in spots)
                {
                    hero = Mathf.Min(hero, s.DistanceTo(at));
                    wall = Mathf.Min(wall, Mathf.Min(Mathf.Min(s.X - room.Position.X, room.End.X - s.X), Mathf.Min(s.Y - room.Position.Y, room.End.Y - s.Y)));
                    foreach (var o in standing) between = Mathf.Min(between, s.DistanceTo(o));
                    standing.Add(s);
                }
                most = System.Math.Max(most, standing.Count);
            }
        }
        return [most, hero, between, wall, none];
    }

    public bool StandsBetween(Vector2 him, Vector2 hero, Vector2 stone) => BossEnemy.StandsBetween(him, hero, stone);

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
            new AttackDef("wall_spiral", new AttackStep[]
            {
                new TelegraphStep(new TelegraphDef(TelegraphShape.Ring, 0.6f)),
                new EmitStep(new EmitterDef(5, 360f, AimMode.Absolute, 120f, Repeat: 20, Interval: 0.06f, SpinDeg: 8f)),
            }, Recovery: 1f),
        }, new[] { new PhaseDef(1f, new[] { "rushed", "drifting", "unwarned", "late_cue", "narrow", "band", "wall_spiral", "missing" }) });
        return string.Join("\n", BossAudit.Check(bad, 1f));
    }

    /// <summary>Numbers behind the ring rules for each ring emitter of every spine boss (tier 0 and 2).</summary>
    public string PatternReport()
    {
        var lines = new List<string>();
        foreach (var (id, _, build) in BossCatalog.All)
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
        var part = def.Phases[Mathf.Clamp(phase, 0, def.Phases.Count - 1)];
        selector.SetDeck(part.Deck, part.First);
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

    private static readonly Rect2 WeaverRoom = new(64, 64, 1152, 592);

    private static float[] Rolls(System.Random rnd, int n)
    {
        var p = new float[n];
        for (int i = 0; i < n; i++) p[i] = (float)rnd.NextDouble();
        return p;
    }

    /// <summary>
    /// Loom Lattice over 2000 rolls with the hero anywhere in the room: "threads,minLane,worstWalk,onHero,outside".
    /// minLane: narrowest free band between parallel threads; worstWalk: farthest any hero has to go to a
    /// spot no thread reaches; onHero: rolls where a thread crosses the hero; outside: thread ends off the walls.
    /// </summary>
    public string WeaverLatticeReport(int perSet)
    {
        var rnd = new System.Random(77);
        int count = -1, onHero = 0, outside = 0;
        float minLane = float.MaxValue, worstWalk = 0f;
        float danger = LoomThread.HalfWidth + GoliathShockwave.HeroHalfSize;
        for (int roll = 0; roll < 2000; roll++)
        {
            var hero = WeaverRoom.Position + new Vector2(20, 20) + (WeaverRoom.Size - new Vector2(40, 40)) * new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
            var lines = ShadowWeaverBoss.LatticeLines(WeaverRoom, hero, perSet, Rolls(rnd, 4));
            count = count < 0 || count == lines.Count ? lines.Count : 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var (a, b) = lines[i];
                foreach (var end in new[] { a, b })
                    if (!WeaverRoom.Grow(0.1f).HasPoint(end) || WeaverRoom.Grow(-0.1f).HasPoint(end)) outside++;
                for (int j = i + 1; j < lines.Count; j++)
                {
                    Vector2 d1 = (b - a).Normalized(), d2 = (lines[j].B - lines[j].A).Normalized();
                    if (Mathf.Abs(d1.Dot(d2)) < 0.99f) continue;
                    minLane = Mathf.Min(minLane, Mathf.Abs((lines[j].A - a).Dot(d1.Orthogonal())) - 2f * LoomThread.HalfWidth);
                }
            }
            float DistTo(Vector2 p)
            {
                float d = float.MaxValue;
                foreach (var (a, b) in lines) d = Mathf.Min(d, p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, a, b)));
                return d;
            }
            if (DistTo(hero) < 0.5f) onHero++;
            // Nearest safe spot a hero can stand on, searched in rings around them
            float walk = 999f;
            for (float r = 0f; r <= 200f && walk > 900f; r += 4f)
                for (int k = 0; k < 24; k++)
                {
                    var p = hero + Vector2.FromAngle(k * Mathf.Tau / 24f) * r;
                    if (WeaverRoom.Grow(-14f).HasPoint(p) && DistTo(p) > danger + 2f) { walk = r; break; }
                }
            worstWalk = Mathf.Max(worstWalk, walk);
        }
        return System.FormattableString.Invariant($"{count},{minLane:0.0},{worstWalk:0.0},{onHero},{outside}");
    }

    /// <summary>Egg sac spots over 2000 rolls, hero anywhere: "count,minFromHero,minSpacing,maxFromHero,outside".</summary>
    public string WeaverEggReport()
    {
        var rnd = new System.Random(78);
        var area = new Rect2(92, 92, 1096, 536);
        int count = int.MaxValue, outside = 0;
        float minHero = float.MaxValue, minSpacing = float.MaxValue, maxHero = 0f;
        for (int roll = 0; roll < 2000; roll++)
        {
            var hero = WeaverRoom.Position + new Vector2(14, 14) + (WeaverRoom.Size - new Vector2(28, 28)) * new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
            var spots = ShadowWeaverBoss.EggSpots(area, hero, Rolls(rnd, 7));
            count = System.Math.Min(count, spots.Count);
            for (int i = 0; i < spots.Count; i++)
            {
                if (!area.Grow(0.1f).HasPoint(spots[i])) outside++;
                minHero = Mathf.Min(minHero, spots[i].DistanceTo(hero));
                maxHero = Mathf.Max(maxHero, spots[i].DistanceTo(hero));
                for (int j = i + 1; j < spots.Count; j++) minSpacing = Mathf.Min(minSpacing, spots[i].DistanceTo(spots[j]));
            }
        }
        return System.FormattableString.Invariant($"{count},{minHero:0.0},{minSpacing:0.0},{maxHero:0.0},{outside}");
    }

    /// <summary>Veil Step destinations over 2000 rolls, plus a hero no roll is far enough from: "minFromHero,outside,fallback".</summary>
    public string WeaverVeilReport()
    {
        var rnd = new System.Random(79);
        var area = new Rect2(140, 140, 1000, 440);
        float min = float.MaxValue;
        int outside = 0;
        for (int roll = 0; roll < 2000; roll++)
        {
            var hero = WeaverRoom.Position + WeaverRoom.Size * new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
            var at = ShadowWeaverBoss.VeilSpot(area, new Vector2(640, 360), hero, Rolls(rnd, 12));
            min = Mathf.Min(min, at.DistanceTo(hero));
            if (!area.Grow(0.1f).HasPoint(at)) outside++;
        }
        var centre = area.GetCenter();
        float fallback = ShadowWeaverBoss.VeilSpot(area, centre, centre, new float[] { .5f, .5f, .5f, .5f, .5f, .5f, .5f, .5f, .5f, .5f, .5f, .5f }).DistanceTo(centre);
        return System.FormattableString.Invariant($"{min:0.0},{outside},{fallback:0.0}");
    }

    /// <summary>
    /// Widow's Crown's spiral, which runs inside a custom step the audit can't see into: "fitRadius,armSpacing".
    /// </summary>
    public string WeaverCrownReport()
    {
        var e = ShadowWeaverBoss.CrownSpiral;
        return System.FormattableString.Invariant($"{PatternMath.SpiralFitRadius(e.SpinDeg, e.Speed, e.Interval, BossAudit.BodyClearance):0.0},{PatternMath.SpiralArmSpacing(e.Count, e.SpinDeg, e.Speed, e.Interval):0.0}");
    }

    /// <summary>
    /// Verdict Wall over 2000 rolls, hero at any height: "narrowestLane,worstWalk,smallestShift,largestShift,widestPocket,outside".
    /// worstWalk: farthest a hero has to go to stand whole in the first lane; widestPocket: the widest gap a
    /// wave leaves anywhere but in its lane, walls included; outside: lanes or feathers that don't fit the room.
    /// </summary>
    public string SovereignLaneReport()
    {
        const float half = 14f;   // the hero is 28 px tall
        var rnd = new System.Random(80);
        int outside = 0;
        float lane = float.MaxValue, walk = 0f, minShift = float.MaxValue, maxShift = 0f, pocket = 0f;
        for (int roll = 0; roll < 2000; roll++)
        {
            float hero = WeaverRoom.Position.Y + half + (WeaverRoom.Size.Y - 2f * half) * (float)rnd.NextDouble();
            var lanes = VeilSovereignBoss.SafeLanes(WeaverRoom, hero, Rolls(rnd, 4));
            walk = Mathf.Max(walk, Mathf.Abs(lanes[0] - hero) - (VeilSovereignBoss.LaneWidth / 2f - half));
            float shift = Mathf.Abs(lanes[1] - lanes[0]);
            minShift = Mathf.Min(minShift, shift);
            maxShift = Mathf.Max(maxShift, shift);
            foreach (float y in lanes)
            {
                var edges = new List<float> { WeaverRoom.Position.Y - PatternMath.TearRadius, WeaverRoom.End.Y + PatternMath.TearRadius };
                edges.AddRange(VeilSovereignBoss.FeatherRows(WeaverRoom, y));
                edges.Sort();
                if (edges[0] < WeaverRoom.Position.Y - PatternMath.TearRadius || edges[^1] > WeaverRoom.End.Y + PatternMath.TearRadius) outside++;
                if (y - VeilSovereignBoss.LaneWidth / 2f < WeaverRoom.Position.Y - 0.1f || y + VeilSovereignBoss.LaneWidth / 2f > WeaverRoom.End.Y + 0.1f) outside++;
                for (int i = 1; i < edges.Count; i++)
                {
                    float free = edges[i] - edges[i - 1] - 2f * PatternMath.TearRadius;
                    if (edges[i - 1] < y && y < edges[i]) lane = Mathf.Min(lane, free);
                    else pocket = Mathf.Max(pocket, free);
                }
            }
        }
        return System.FormattableString.Invariant($"{lane:0.0},{walk:0.0},{minShift:0.0},{maxShift:0.0},{pocket:0.0},{outside}");
    }

    /// <summary>The warning sounds of each move, "attack:Sound+Sound" per line, for every spine boss.</summary>
    public string CueReport()
    {
        var lines = new List<string>();
        foreach (var (_, _, build) in BossCatalog.All)
            foreach (var a in build(0).Attacks)
            {
                var cues = new List<string>();
                foreach (var step in a.Steps) if (step is TelegraphStep t) cues.Add(t.Def.Cue?.ToString() ?? "none");
                lines.Add($"{a.Id}:{string.Join("+", cues)}");
            }
        return string.Join("\n", lines);
    }

    /// <summary>Kinds of a ring burst as letters (N normal, F fragile) for one of a boss's attacks, gap at slot 0.</summary>
    public string RingKinds(string bossClass, string attackId, int tier)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var step in BossCatalog.ForClass(bossClass)(tier).Attack(attackId).Steps)
            if (step is EmitStep e)
                foreach (var shot in PatternMath.Burst(e.Def, 0f, 0)) sb.Append(shot.Kind == BulletKind.Fragile ? 'F' : 'N');
        return sb.ToString();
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
        foreach (var (id, _, build) in BossCatalog.All)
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
