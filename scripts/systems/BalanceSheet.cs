using System.Collections.Generic;
using System.Text;
using Veilbound.Bosses.Spine;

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
            if (h.DualForm) rules.Add($"dash swaps tears ({CharacterCatalog.SoulShare:P0} of the Wanderer's damage) and blade ({CharacterCatalog.BodyShare:P0} of the Bladesmith's)");
            sb.AppendLine($"| {h.Title} | {h.Attack} | {h.MaxHealth / 2f:0.#} | {h.Damage:0.0} | {h.FireRate:0.00} | {aps:0.0} | {dps} | {h.MoveSpeed:0} | {h.ProjectileRange:0} | {string.Join(", ", rules)} | {Unlock("char:" + h.Id)} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Path Anvil (Bladesmith): tap ×{Player.PlayerController.AnvilTap}, held cut ×{Player.PlayerController.AnvilCut} over at least {Player.PlayerController.AnvilSweep:0}° after 2 attack delays (never under {Player.PlayerController.AnvilFastest} s), which bursts a Bleed for {Enemies.StatusEffectManager.RuptureDamage:0} at once; {Player.PlayerController.AnvilWalk:P0} walking speed while holding. About 41 damage a second against one target with tap and cut in turn, 31 with taps only, 23 with cuts only.");
        sb.AppendLine($"Path Hanging Stars (Wanderer): ×{Player.HangingStars.Share} out and ×{Player.HangingStars.Share} back, hangs at {Player.HangingStars.Reach:P0} of the range for up to {Player.HangingStars.HangTime} s, at most {Player.HangingStars.Most} shots; all fly home {Player.HangingStars.CallAfter} s after the last attack. About 13 damage a second against one target when let go in time, 7 when only held (normal 12).");
        sb.AppendLine($"Path Left Behind (Sundered): the form that is left stays for {Player.LeftBehind.Time:0} s and repeats {Player.LeftBehind.Strikes} attacks for {Player.LeftBehind.Share:P0}; dash {Player.LeftBehind.DashCooldown} s instead of {Player.PlayerController.DashCooldown} s.");
        sb.AppendLine($"Blade Echo: {Player.PlayerController.BladeEchoDamage:P0} damage; sword arc {CharacterDef.SwordSlashArcDegrees:0}° +30° per extra shot (max 240°), +15 / 20 / 35% damage with 2 / 3 / more shots; tears share the damage: 2 × 70%, 3 × 55%, 5 × 40%; reach 54 px × range/300 (0.8–1.6×). Fireball: ×{Player.PlayerController.FireballDamage} damage after {Player.PlayerController.ChargeTime} s, pierces, bursts for 60% in 80 px. Base DPS leaves out powers and statuses: Rupture alone takes the Bladesmith to about 35 against one target.");
        sb.AppendLine();

        sb.AppendLine("## Hero elements and powers");
        sb.AppendLine();
        sb.AppendLine("| Hero | Element | Power | What it does |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var h in CharacterCatalog.All)
            sb.AppendLine($"| {h.Title} | {h.Element.Name} | {h.Element.PowerName} | {h.Element.PowerText} |");
        sb.AppendLine();
        sb.AppendLine($"Only the hero's own slash or tears count, once per foe and attack. Counts on a foe fade after {Player.HeroPowers.CountTime:0.#} s. Power damage sets off no power and no on-hit relic; a kill still counts as a kill. The wisp deals {Player.HeroPowers.WispBlade:0.#} in blade runs and {Player.HeroPowers.WispShare * 100:0}% of the hero's damage in ranged runs. Icebreak chills other foes within {Player.HeroPowers.ChillRadius:0} px for {Player.HeroPowers.ChillTime:0.#} s, never a boss.");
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
        sb.AppendLine($"- Folded Veil: goes on from the wall across at {Player.FoldBehaviour.Share:P0}, with Rubber Core at 100%.");
        sb.AppendLine($"- The Second Hand: every {Player.AttackEcho.Every}th attack again after {Player.AttackEcho.Delay:0.0} s at {Player.AttackEcho.Share:P0}; with the Hourglass every {Player.AttackEcho.EveryWithHourglass}rd.");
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

        AppendBosses(sb);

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

    /// <summary>The bosses' health, phases and moves, from the same data the fights and the fairness audit use.</summary>
    private static void AppendBosses(StringBuilder sb)
    {
        sb.AppendLine("## Bosses");
        sb.AppendLine();
        sb.AppendLine("Health on each boss's first floor. **Guard**: outside its openings a boss weakens damage that comes in faster than this many points a second, "
            + $"but never below {Bosses.SpineBoss.GuardFloor:P0} of it; Exposed (×{Bosses.SpineBoss.ExposedDamageMult}) and Broken (×{Bosses.SpineBoss.BrokenDamageMult}) bosses have no guard.");
        sb.AppendLine();
        sb.AppendLine("| Boss | Floor | Base health | Normal | Hard | Nightmare | Guard, every difficulty (damage/s) |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        for (int i = 0; i < BossCatalog.All.Count; i++)
        {
            var def = BossCatalog.All[i].Build(0);
            int floor = BossCatalog.All[i].Floor;
            float Hp(DifficultyMode mode) => def.BaseHealth * DifficultyScaler.GetBossHpMultiplier(floor, mode);
            sb.AppendLine($"| {def.Name} | {floor} | {def.BaseHealth:0} | {Hp(DifficultyMode.Normal):0} | {Hp(DifficultyMode.Hard):0} | {Hp(DifficultyMode.Nightmare):0} | {Hp(DifficultyMode.Normal) / def.GuardSeconds:0.0} |");
        }
        sb.AppendLine();
        foreach (var (_, _, build) in BossCatalog.All)
        {
            var def = build(0);
            sb.AppendLine($"### {def.Name}");
            sb.AppendLine();
            for (int p = 0; p < def.Phases.Count; p++)
                sb.AppendLine($"- Phase {p + 1}, from {def.Phases[p].HpFrom:P0} health: {string.Join(", ", def.Phases[p].Deck)}"
                    + (def.Phases[p].AlwaysOpen ? $" (open the whole time: no guard, ×{Bosses.SpineBoss.BrokenDamageMult} damage)" : ""));
            sb.AppendLine();
            sb.AppendLine("| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var a in def.Attacks)
            {
                float warning = 0f;
                bool parry = false, warned = false;
                foreach (var step in a.Steps)
                {
                    if (step is not TelegraphStep t) continue;
                    if (!warned) { warning = t.Def.Duration; warned = true; }
                    parry |= t.Def.Parryable;
                }
                var notes = new List<string>();
                if (a.Signature) notes.Add("signature");
                if (a.Melee) notes.Add("only up close");
                sb.AppendLine($"| {a.Id} | {warning:0.00} | {(parry ? "yes" : "")} | {a.Recovery:0.0#} | {(a.ExposedTime > 0f ? $"{a.ExposedTime:0.0#}" : "")} | {string.Join(", ", notes)} |");
            }
            sb.AppendLine();
        }
    }

    private static string Unlock(string unlockId)
    {
        var a = AchievementCatalog.GrantingAchievement(unlockId);
        return a == null ? "start" : a.Name;
    }
}
