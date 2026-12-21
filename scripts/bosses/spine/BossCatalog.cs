using System;
using System.Collections.Generic;

namespace Veilbound.Bosses.Spine;

/// <summary>Every boss built on the spine, for the startup audit and the tests.</summary>
public static class BossCatalog
{
    public static readonly IReadOnlyList<(string Id, Func<int, BossDef> Build)> All = new List<(string, Func<int, BossDef>)>
    {
        ("veil_goliath", tier => BossEnemy.Build(tier)),
        ("shadow_weaver", tier => ShadowWeaverBoss.Build(tier)),
        ("veil_sovereign", tier => VeilSovereignBoss.Build(tier)),
    };

    /// <summary>The boss data for a boss script's class name (BossRng streams are keyed by it).</summary>
    public static Func<int, BossDef> ForClass(string bossClass) => bossClass switch
    {
        nameof(BossEnemy) => tier => BossEnemy.Build(tier),
        nameof(ShadowWeaverBoss) => tier => ShadowWeaverBoss.Build(tier),
        nameof(VeilSovereignBoss) => tier => VeilSovereignBoss.Build(tier),
        _ => null
    };

    /// <summary>The fastest bullets can get: the floor speed-up's cap with Nightmare's multiplier.</summary>
    public static float MaxSpeedMult => Systems.DifficultyScaler.GetProjectileSpeedMultiplier(99, Systems.DifficultyMode.Nightmare);

    /// <summary>Problems with every spine boss at every attack tier (empty when all pass).</summary>
    public static List<string> AuditAll()
    {
        var problems = new List<string>();
        foreach (var (id, build) in All)
            for (int tier = 0; tier <= 2; tier++)
                foreach (var p in BossAudit.Check(build(tier), MaxSpeedMult))
                    problems.Add($"tier {tier}: {p}");
        return problems;
    }
}
