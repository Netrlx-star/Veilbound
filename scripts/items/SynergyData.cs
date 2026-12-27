using Godot;
using System.Collections.Generic;

namespace Veilbound.Items;

/// <summary>
/// Item combinations. Two kinds:
/// - Named synergies: own every member (usually a pair) → a bonus effect.
/// - Transformations (sets): own any <see cref="Threshold"/> distinct members of a themed set →
///   the hero changes look and gains a set bonus. Transformations are sticky once earned.
/// Members are item ids (relics, and the held active item). Checked whenever the loadout changes.
/// Effects live where they act (ItemEffects, projectile behaviours, the hit pipeline), asking
/// <c>stats.HasSynergy(id)</c>.
/// </summary>
public class SynergyData
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    /// <summary>Item ids that form this synergy or set.</summary>
    public string[] Members { get; init; }
    /// <summary>Distinct members needed. 0 = all of them (a named synergy).</summary>
    public int Threshold { get; init; }
    public Color Color { get; init; }

    public int Required => Threshold > 0 ? Threshold : Members.Length;
    /// <summary>True for a themed set ("any 3 of these") rather than a fixed pair.</summary>
    public bool IsTransformation => Threshold > 0 && Threshold < Members.Length;

    // Pair helpers (named synergies are pairs today)
    public string ItemA => Members.Length > 0 ? Members[0] : "";
    public string ItemB => Members.Length > 1 ? Members[1] : "";
    public string ItemAName => NameOf(ItemA);
    public string ItemBName => NameOf(ItemB);

    /// <summary>Display name of any item id (relic or active).</summary>
    public static string NameOf(string id) => ItemData.FindById(id)?.Name ?? ActiveItemData.FindById(id)?.Name
                                              ?? TrinketData.FindById(id)?.Name ?? OmenData.FindById(id)?.Name ?? id;

    public static readonly List<SynergyData> Catalog = new()
    {
        // ── Named synergies ──
        new SynergyData
        {
            Id = "caustic_flame", Name = "Caustic Flame",
            Description = "Tears poison AND burn · Afflicted foes explode on death",
            Members = new[] { "viper_fang", "solar_core" },
            Color = new Color(0.75f, 0.95f, 0.25f)
        },
        new SynergyData
        {
            Id = "reaper_ricochet", Name = "Reaper's Ricochet",
            Description = "Piercing tears bounce 4 times · +15% damage per bounce",
            Members = new[] { "death_scythe", "rubber_core" },
            Color = new Color(0.80f, 0.95f, 0.85f)
        },
        new SynergyData
        {
            Id = "glacial_lance", Name = "Glacial Lance",
            Description = "Hits on slowed foes SHATTER for +75% damage",
            Members = new[] { "frost_needle", "ghost_needle" },
            Color = new Color(0.55f, 0.85f, 1.0f)
        },
        new SynergyData
        {
            Id = "prism_storm", Name = "Prism Storm",
            Description = "Five shots of 40%, or a swing 35% harder · 8% less time between attacks",
            Members = new[] { "twin_prism", "trinity_core" },
            Color = new Color(0.45f, 1.0f, 0.90f)
        },
        new SynergyData
        {
            Id = "wind_walker", Name = "Wind Walker",
            Description = "Dodge dash cooldown -40%",
            Members = new[] { "astral_boots", "quickening_shard" },
            Color = new Color(1.0f, 0.92f, 0.45f)
        },
        new SynergyData
        {
            Id = "glass_requiem", Name = "Glass Requiem",
            Description = "Split shards pierce",
            Members = new[] { "splinterglass", "death_scythe" },
            Color = new Color(0.82f, 0.90f, 1.0f)
        },
        new SynergyData
        {
            Id = "comet_pyre", Name = "Comet Pyre",
            Description = "Shots that reach full range explode in fire",
            Members = new[] { "swelling_ember", "solar_core" },
            Color = new Color(1.0f, 0.50f, 0.15f)
        },
        new SynergyData
        {
            Id = "arcing_ricochet", Name = "Arcing Ricochet",
            Description = "Every bounce throws a lightning arc",
            Members = new[] { "rubber_core", "stormglass_vial" },
            Color = new Color(0.55f, 0.80f, 1.0f)
        },
        new SynergyData
        {
            Id = "gargoyles_gaze", Name = "Gargoyle's Gaze",
            Description = "The gargoyle's shots home and pierce",
            Members = new[] { "gargoyle_pup", "hollow_comet" },
            Color = new Color(0.72f, 0.75f, 0.85f)
        },
        new SynergyData
        {
            Id = "pyre_harvest", Name = "Pyre Harvest",
            Description = "Corpse explosions set everything they hit on fire",
            Members = new[] { "witchfire_wick", "ossuary_drum" },
            Color = new Color(1.0f, 0.62f, 0.30f)
        },
        new SynergyData
        {
            Id = "usurers_blade", Name = "Usurer's Blade",
            Description = "Purse interest up to 10 · Gilded Edge up to +45% damage",
            Members = new[] { "tithe_purse", "gilded_edge" },
            Color = new Color(1.0f, 0.85f, 0.30f)
        },

        new SynergyData
        {
            Id = "frozen_hour", Name = "Frozen Hour",
            Description = "During the Hourglass, skulls spin twice as fast and freeze what they touch",
            Members = new[] { "orbiting_skull", "hourglass_of_time" },
            Color = new Color(0.75f, 0.90f, 1.0f)
        },
        new SynergyData
        {
            Id = "bloodletter", Name = "Bloodletter",
            Description = "Each bleed feeds Bloodlust and counts for Rally like a swing",
            Members = new[] { "thorned_rosary", "bloodlust_sigil" },
            Color = new Color(0.90f, 0.15f, 0.25f)
        },
        new SynergyData
        {
            Id = "tolling_dusk", Name = "Tolling Dusk",
            Description = "The Sermon Bell's ring always stuns",
            Members = new[] { "sermon_bell", "cracked_bell" },
            Color = new Color(0.95f, 0.85f, 0.50f)
        },
        new SynergyData
        {
            Id = "veilwalker", Name = "Veilwalker",
            Description = "A kill right after a blink refills the Shadowstep Charm",
            Members = new[] { "shadowstep_charm", "astral_boots" },
            Color = new Color(0.70f, 0.55f, 1.0f)
        },

        new SynergyData
        {
            Id = "endless_hall", Name = "Endless Hall",
            Description = "Folded shots keep their full damage, then bounce",
            Members = new[] { "folded_veil", "rubber_core" },
            Color = new Color(0.78f, 0.55f, 1.0f)
        },
        new SynergyData
        {
            Id = "stolen_minute", Name = "Stolen Minute",
            Description = "Every 3rd attack strikes again",
            Members = new[] { "second_hand", "hourglass_of_time" },
            Color = new Color(0.95f, 0.82f, 0.48f)
        },

        // ── Transformations (any 3 of the set) ──
        new SynergyData
        {
            Id = "mothkin", Name = "Mothkin",
            Description = "Pale wings · Attacks shed light motes · +60 range",
            Members = new[] { "hollow_comet", "carrion_moths", "candle_ward", "lantern_wisp", "grave_moth" },
            Threshold = 3,
            Color = new Color(0.92f, 0.90f, 0.78f)
        },
        new SynergyData
        {
            Id = "ashbound", Name = "Ashbound",
            Description = "Wreathed in embers · Burn deals 30% more damage",
            Members = new[] { "solar_core", "swelling_ember", "witchfire_wick", "shroud_of_ash", "ember_censer" },
            Threshold = 3,
            Color = new Color(1.0f, 0.45f, 0.18f)
        },
        new SynergyData
        {
            Id = "bloodsworn", Name = "Bloodsworn",
            Description = "Crimson trail · Rally lasts 4s, 2 swings win half a heart · clearing a room after a hit heals half a heart",
            Members = new[] { "thorned_rosary", "bloodlust_sigil", "vampiric_thorn", "last_vigil", "crimson_chalice", "bloodbound_dagger" },
            Threshold = 3,
            Color = new Color(0.85f, 0.10f, 0.18f)
        },
        new SynergyData
        {
            Id = "ossuary", Name = "Ossuary",
            Description = "Bone-plated · a second orbiting skull · hits you take release bone shards",
            Members = new[] { "death_scythe", "gravebloom_seed", "ossuary_drum", "executioners_brand", "bone_cage", "orbiting_skull" },
            Threshold = 3,
            Color = new Color(0.92f, 0.88f, 0.75f)
        }
    };

    public static SynergyData FindById(string id) => Catalog.Find(s => s.Id == id);

    /// <summary>All synergies and sets that include the given item id.</summary>
    public static List<SynergyData> ForRelic(string itemId) =>
        Catalog.FindAll(s => System.Array.IndexOf(s.Members, itemId) >= 0);

    /// <summary>For a pair: the partner's item id.</summary>
    public string PartnerOf(string itemId) => itemId == ItemA ? ItemB : ItemA;

    /// <summary>For a pair: the partner's display name.</summary>
    public string PartnerNameOf(string itemId) => NameOf(PartnerOf(itemId));

    /// <summary>Item ids the player owns: relics plus the held active item.</summary>
    public static HashSet<string> OwnedIds(Player.PlayerStats stats)
    {
        var owned = new HashSet<string>();
        foreach (var item in stats.CollectedItems) owned.Add(item.Id);
        if (stats.HeldActiveItem != null) owned.Add(stats.HeldActiveItem.Id);
        if (stats.HeldTrinket != null) owned.Add(stats.HeldTrinket.Id);
        return owned;
    }

    /// <summary>What stays when this item is taken: there is one place for an active item and one for a trinket.</summary>
    public static HashSet<string> OwnedBeside(string itemId, Player.PlayerStats stats)
    {
        var owned = OwnedIds(stats);
        if (stats.HeldActiveItem is { } active && active.Id != itemId && ActiveItemData.FindById(itemId) != null) owned.Remove(active.Id);
        if (stats.HeldTrinket is { } trinket && trinket.Id != itemId && TrinketData.Catalog.Exists(t => t.Id == itemId)) owned.Remove(trinket.Id);
        return owned;
    }

    /// <summary>How many distinct members the player owns.</summary>
    public int OwnedCount(HashSet<string> owned)
    {
        int n = 0;
        foreach (var m in Members) if (owned.Contains(m)) n++;
        return n;
    }

    /// <summary>True if taking <paramref name="itemId"/> would complete this synergy or set now.</summary>
    public bool WouldComplete(string itemId, Player.PlayerStats stats)
    {
        if (stats.ActiveSynergies.Contains(Id) || System.Array.IndexOf(Members, itemId) < 0) return false;
        var owned = OwnedBeside(itemId, stats);
        return !owned.Contains(itemId) && OwnedCount(owned) + 1 >= Required;
    }

    /// <summary>
    /// Activates every synergy the player has just completed, applies its effect and announces it.
    /// Returns the synergies activated by this call.
    /// </summary>
    public static List<SynergyData> ActivateNewSynergies(Player.PlayerController player)
    {
        var activated = new List<SynergyData>();
        if (player == null) return activated;

        var stats = player.Stats;
        var owned = OwnedIds(stats);

        foreach (var syn in Catalog)
        {
            if (stats.ActiveSynergies.Contains(syn.Id)) continue;
            if (syn.OwnedCount(owned) < syn.Required) continue;

            Apply(syn, stats);
            activated.Add(syn);
            Systems.GameEvents.RaiseSynergyActivated(syn);
        }

        if (activated.Count > 0)
        {
            player.NotifyStatsChanged();
            ItemEffects.SyncCompanions(player); // transformations change the hero's look

            // Let the item's own banner show first, then announce the synergy
            var first = activated[0];
            string kind = first.IsTransformation ? "TRANSFORMATION" : "SYNERGY";
            string title = activated.Count == 1 ? $"{kind} · {first.Name.ToUpper()}" : $"{activated.Count} SYNERGIES UNLOCKED";
            string subtitle = activated.Count == 1
                ? (first.IsTransformation ? first.Description : $"{first.ItemAName} + {first.ItemBName}\n{first.Description}")
                : string.Join(" · ", activated.ConvertAll(s => s.Name));
            player.GetTree().CreateTimer(1.6).Timeout += () =>
            {
                UI.HUD.Instance?.ShowEscalationBanner(title, subtitle, first.Color);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Victory, 0.0f, -6.0f);
            };
        }

        return activated;
    }

    private static void Apply(SynergyData syn, Player.PlayerStats stats)
    {
        RestoreFlags(syn.Id, stats);
        stats.Recalculate();
    }

    /// <summary>
    /// Marks a synergy active and applies its effect: behaviour flags plus any stat modifiers
    /// (added once per synergy, to the stat block). Used on activation and when a saved run's
    /// stats are rebuilt. Call stats.Recalculate() afterwards.
    /// </summary>
    public static void RestoreFlags(string id, Player.PlayerStats stats)
    {
        if (string.IsNullOrEmpty(id) || stats == null) return;
        bool isNew = stats.ActiveSynergies.Add(id);

        switch (id)
        {
            case "caustic_flame":   stats.HasCausticFlame = true; break;
            case "reaper_ricochet": stats.HasReaperRicochet = true; break;
            case "glacial_lance":   stats.HasGlacialLance = true; break;
            case "wind_walker":     stats.DashCooldownMultiplier = 0.6f; break;
            case "prism_storm" when isNew:
                stats.Block.Add(new Player.StatMod(Player.Stat.Multishot, Player.ModKind.Flat, 1, "syn:prism_storm"));
                stats.Block.Add(new Player.StatMod(Player.Stat.FireDelay, Player.ModKind.PercentMult, -0.08f, "syn:prism_storm"));
                break;
            case "mothkin" when isNew:
                stats.Block.Add(new Player.StatMod(Player.Stat.Range, Player.ModKind.Flat, 60, "syn:mothkin"));
                break;
            // Other synergies are read where they act (stats.HasSynergy)
        }
    }
}
