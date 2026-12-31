using System;
using System.Collections.Generic;

namespace Veilbound.Bosses.Spine;

/// <summary>Every boss built on the spine, and each of its forms, for the startup audit, the balance sheet and the tests. Floor: where it first stands.</summary>
public static class BossCatalog
{
    public static readonly IReadOnlyList<(string Id, int Floor, Func<int, BossDef> Build)> All = new List<(string, int, Func<int, BossDef>)>
    {
        ("veil_goliath", 1, tier => BossEnemy.Build(tier)),
        ("shadow_weaver", 2, tier => ShadowWeaverBoss.Build(tier)),
        ("veil_sovereign", 3, tier => VeilSovereignBoss.Build(tier)),
        ("quenched_goliath", 1, tier => BossEnemy.Build(tier, Systems.BossForms.Quenched)),
        ("moulted_weaver", 2, tier => ShadowWeaverBoss.Build(tier, Systems.BossForms.Moulted)),
    };

    /// <summary>The boss data for a boss script's class name, with ":form" for another face (BossRng streams are keyed by it).</summary>
    public static Func<int, BossDef> ForClass(string bossClass) => bossClass switch
    {
        nameof(BossEnemy) => tier => BossEnemy.Build(tier),
        nameof(ShadowWeaverBoss) => tier => ShadowWeaverBoss.Build(tier),
        nameof(BossEnemy) + ":" + Systems.BossForms.Quenched => tier => BossEnemy.Build(tier, Systems.BossForms.Quenched),
        nameof(ShadowWeaverBoss) + ":" + Systems.BossForms.Moulted => tier => ShadowWeaverBoss.Build(tier, Systems.BossForms.Moulted),
        nameof(VeilSovereignBoss) => tier => VeilSovereignBoss.Build(tier),
        _ => null
    };

    /// <summary>The fastest bullets can get: the floor speed-up's cap with Nightmare's multiplier.</summary>
    public static float MaxSpeedMult => Systems.DifficultyScaler.GetProjectileSpeedMultiplier(99, Systems.DifficultyMode.Nightmare);

    /// <summary>Problems with every spine boss at every attack tier (empty when all pass).</summary>
    public static List<string> AuditAll()
    {
        var problems = new List<string>();
        foreach (var (_, _, build) in All)
            for (int tier = 0; tier <= 2; tier++)
                foreach (var p in BossAudit.Check(build(tier), MaxSpeedMult))
                    problems.Add($"tier {tier}: {p}");
        return problems;
    }
}
