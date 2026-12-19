using System.Collections.Generic;
using System.Text;

namespace Veilbound.Systems;

/// <summary>
/// Builds docs/balance.md straight from the game's tables (heroes, items, synergies, pools,
/// achievements), so the sheet used for tuning can never drift from the code.
/// Regenerate with GameManager.DebugWriteBalanceSheet() after changing numbers.
/// </summary>
public static class BalanceSheet
{
    public static string Build()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Veilbound balance sheet");
        sb.AppendLine();
        sb.AppendLine("Generated from the game's data (`scripts/systems/BalanceSheet.cs`). Do not edit by hand: change the numbers in code, then regenerate.");
        sb.AppendLine("All values are first drafts for play-testing.");
        sb.AppendLine();

        // ── Heroes ──
        sb.AppendLine("## Heroes");
        sb.AppendLine();
        sb.AppendLine("| Hero | Attack | Hearts | Damage | Delay (s) | Attacks/s | Base DPS | Speed | Range | Rules | Unlock |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var h in CharacterCatalog.All)
        {
            if (h.RandomKit)
            {
                sb.AppendLine($"| {h.Title} | random | rolled | Wanderer or Bladesmith ±20% | | | | | | 2 relics + 1 active from the pools | {Unlock("char:" + h.Id)} |");
                continue;
            }
            float aps = 1f / h.FireRate;
            string dps = h.Attack == AttackStyle.Charge
                ? $"{h.Damage * aps:0.0} tap / {h.Damage * Player.PlayerController.FireballDamage / Player.PlayerController.ChargeTime:0.0} charged (+burst)"
                : $"{h.Damage * aps:0.0}";
            var rules = new List<string>();
            if (h.InnateStatuses != null) rules.Add("hits apply " + string.Join("/", h.InnateStatuses));
            if (!string.IsNullOrEmpty(h.StartingActiveId)) rules.Add("starts with " + Items.SynergyData.NameOf(h.StartingActiveId));
            if (h.RegenWards > 0) rules.Add($"{h.RegenWards} Wards/room");
            if (h.MaxHealthLocked) rules.Add("hearts locked");
            if (h.HeartsBecomeWards) rules.Add("hearts → Wards");
            if (h.Attack == AttackStyle.Blade) rules.Add("parry, Blade Echo");
            if (h.ChainShots) rules.Add("shots chain 50%");
            if (h.StaticDash) rules.Add("dash stuns");
            if (h.CoinsAsHealth) rules.Add($"coins are health (starts {h.StartingCoins}), +50% coins, -25% prices");
            if (h.DualForm) rules.Add("dash swaps tears/blade (85% stats)");
            sb.AppendLine($"| {h.Title} | {h.Attack} | {h.MaxHealth / 2f:0.#} | {h.Damage:0.0} | {h.FireRate:0.00} | {aps:0.0} | {dps} | {h.MoveSpeed:0} | {h.ProjectileRange:0} | {string.Join(", ", rules)} | {Unlock("char:" + h.Id)} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Blade Echo: {Player.PlayerController.BladeEchoDamage:P0} damage; sword arc {CharacterDef.SwordSlashArcDegrees:0}° +30° per extra shot (max 240°), reach 54 px × range/300 (0.8–1.6×). Fireball: ×{Player.PlayerController.FireballDamage} damage after {Player.PlayerController.ChargeTime} s, pierces, bursts for 60% in 80 px.");
        sb.AppendLine();

        // ── Pools ──
        sb.AppendLine("## Item pools and rarity");
        sb.AppendLine();
        sb.AppendLine("| Floor | Common | Uncommon | Rare |");
        sb.AppendLine("|---|---|---|---|");
        for (int f = 1; f <= 3; f++)
        {
            var (c, u, r) = Items.ItemPool.OddsFor(f, 0);
            sb.AppendLine($"| {(f == 3 ? "3+" : f.ToString())} | {c:P0} | {u:P0} | {r:P0} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Luck: +{Items.ItemPool.RarePerLuck:P0} Rare per point. Actives: {Items.ItemPool.ActiveShare:P0} of pedestals. Shop prices: {Items.ItemPool.BasePrice(Items.ItemQuality.Common)} / {Items.ItemPool.BasePrice(Items.ItemQuality.Uncommon)} / {Items.ItemPool.BasePrice(Items.ItemQuality.Rare)} coins before the difficulty multiplier. No item repeats within a run; after every item has been seen, plain stat relics repeat.");
        sb.AppendLine();

        // ── Relics ──
        sb.AppendLine("## Relics");
        sb.AppendLine();
        sb.AppendLine("| Relic | Rarity | Pools | Tags | Effect | Unlock |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var i in Items.ItemData.ItemCatalog)
        {
            string summary = i.GetStatSummary();
            string effect = string.IsNullOrEmpty(summary) ? i.Description : $"{i.Description} ({summary})";
            sb.AppendLine($"| {i.Name} | {i.Quality} | {i.Pools} | {i.Tags} | {effect.Replace("|", "/")} | {Unlock("item:" + i.Id)} |");
        }
        sb.AppendLine();

        // ── Actives ──
        sb.AppendLine("## Active items");
        sb.AppendLine();
        sb.AppendLine("| Active | Rarity | Pools | Charge | Effect | Unlock |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var a in Items.ActiveItemData.ActiveItemCatalog)
            sb.AppendLine($"| {a.Name} | {a.Quality} | {a.Pools} | {a.ChargeText} | {a.Description} | {Unlock("item:" + a.Id)} |");
        sb.AppendLine();

        // ── Trinkets and Omens ──
        sb.AppendLine("## Trinkets (one slot, swap to change)");
        sb.AppendLine();
        sb.AppendLine("| Trinket | Rarity | Effect | Unlock |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var t in Items.TrinketData.Catalog)
            sb.AppendLine($"| {t.Name} | {t.Quality} | {t.Description} | {Unlock("item:" + t.Id)} |");
        sb.AppendLine();
        sb.AppendLine("## Omens (one slot, single use, Q)");
        sb.AppendLine();
        sb.AppendLine("| Omen | Rarity | Effect | Unlock |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var o in Items.OmenData.Catalog)
            sb.AppendLine($"| {o.Name} | {o.Quality} | {o.Description} | {Unlock("item:" + o.Id)} |");
        sb.AppendLine();
        sb.AppendLine($"Room-clear drops (ordinary rooms): trinket {RoomManager.TrinketDropChance:P0}, Omen {RoomManager.OmenDropChance:P0}. Every shop sells one Omen; with Pilgrim's Token also a trinket.");
        sb.AppendLine();

        // ── Item effect constants ──
        sb.AppendLine("## Item effect numbers");
        sb.AppendLine();
        sb.AppendLine($"- Sermon Bell: every {Items.ItemEffects.SermonBellEvery}th attack, 8 shots at 75% damage.");
        sb.AppendLine($"- Carrion Moths: {Items.ItemEffects.CarrionMothChance:P0} of kills, a homing moth at 80% damage.");
        sb.AppendLine($"- Ossuary Drum: {Items.ItemEffects.OssuaryDrumChance:P0} of kills, 150% damage in 72 px.");
        sb.AppendLine($"- Thorned Rosary: {Items.ItemEffects.ThornedRosaryChance:P0} bleed chance per hit.");
        sb.AppendLine($"- Vampiric Thorn: half a heart every {Items.ItemEffects.VampiricThornEvery} kills.");
        sb.AppendLine($"- Bloodlust Sigil: +4% attack speed per kill, max {Items.ItemEffects.BloodlustMaxStacks}, reset on room clear.");
        sb.AppendLine($"- Gargoyle Pup: copies attacks at {Items.ItemEffects.GargoyleDamage:P0}.");
        sb.AppendLine($"- Split shards: {Player.SplitBehaviour.ShardDamage:P0} damage at ±{Player.SplitBehaviour.ShardAngleDeg}°. Swelling: up to +{Player.SwellBehaviour.MaxGrowth:P0}.");
        sb.AppendLine($"- Proc guard: effects chain at most {Player.CombatPipeline.MaxProcDepth} deep; explosions and arcs have proc coefficient 0.");
        sb.AppendLine();

        // ── Synergies ──
        sb.AppendLine("## Synergies and transformations");
        sb.AppendLine();
        sb.AppendLine("| Name | Needs | Effect |");
        sb.AppendLine("|---|---|---|");
        foreach (var s in Items.SynergyData.Catalog)
        {
            string needs = s.IsTransformation
                ? $"any {s.Required} of " + string.Join(", ", System.Array.ConvertAll(s.Members, Items.SynergyData.NameOf))
                : string.Join(" + ", System.Array.ConvertAll(s.Members, Items.SynergyData.NameOf));
            sb.AppendLine($"| {s.Name} | {needs} | {s.Description} |");
        }
        sb.AppendLine();

        // ── Achievements ──
        sb.AppendLine("## Achievements");
        sb.AppendLine();
        sb.AppendLine("| Achievement | Condition | Kind | Unlocks |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var a in AchievementCatalog.All)
        {
            var rewards = new List<string>();
            foreach (var r in a.Rewards) rewards.Add(AchievementCatalog.RewardName(r));
            sb.AppendLine($"| {a.Name} | {a.Description} | {a.Kind} | {string.Join(", ", rewards)} |");
        }
        return sb.ToString();
    }

    private static string Unlock(string unlockId)
    {
        var a = AchievementCatalog.GrantingAchievement(unlockId);
        return a == null ? "start" : a.Name;
    }
}
