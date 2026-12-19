using Godot;
using System.Collections.Generic;

namespace Veilbound.Items;

/// <summary>
/// Cross-item synergies: owning both relics of a pair unlocks a bonus effect on top of the
/// two relics' own stats. Checked every time a passive relic is picked up.
/// </summary>
public class SynergyData
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    /// <summary>Item ids (ItemData.Id) of the pair.</summary>
    public string ItemA { get; init; }
    public string ItemB { get; init; }

    /// <summary>Display names of the pair, for UI text.</summary>
    public string ItemAName => ItemData.FindById(ItemA)?.Name ?? ItemA;
    public string ItemBName => ItemData.FindById(ItemB)?.Name ?? ItemB;
    public Color Color { get; init; }

    public static readonly List<SynergyData> Catalog = new()
    {
        new SynergyData
        {
            Id = "caustic_flame", Name = "Caustic Flame",
            Description = "Tears poison AND burn · Afflicted foes explode on death",
            ItemA = "viper_fang", ItemB = "solar_core",
            Color = new Color(0.75f, 0.95f, 0.25f)
        },
        new SynergyData
        {
            Id = "reaper_ricochet", Name = "Reaper's Ricochet",
            Description = "Piercing tears bounce 4 times · +15% damage per bounce",
            ItemA = "death_scythe", ItemB = "rubber_core",
            Color = new Color(0.80f, 0.95f, 0.85f)
        },
        new SynergyData
        {
            Id = "glacial_lance", Name = "Glacial Lance",
            Description = "Hits on slowed foes SHATTER for +75% damage",
            ItemA = "frost_needle", ItemB = "ghost_needle",
            Color = new Color(0.55f, 0.85f, 1.0f)
        },
        new SynergyData
        {
            Id = "prism_storm", Name = "Prism Storm",
            Description = "+1 extra tear · Faster fire rate",
            ItemA = "twin_prism", ItemB = "trinity_core",
            Color = new Color(0.45f, 1.0f, 0.90f)
        },
        new SynergyData
        {
            Id = "wind_walker", Name = "Wind Walker",
            Description = "Dodge dash cooldown -40%",
            ItemA = "astral_boots", ItemB = "quickening_shard",
            Color = new Color(1.0f, 0.92f, 0.45f)
        }
    };

    public static SynergyData FindById(string id) => Catalog.Find(s => s.Id == id);

    /// <summary>All synergies that include the given relic (by item id).</summary>
    public static List<SynergyData> ForRelic(string relicId) =>
        Catalog.FindAll(s => s.ItemA == relicId || s.ItemB == relicId);

    /// <summary>The partner's item id.</summary>
    public string PartnerOf(string relicId) => relicId == ItemA ? ItemB : ItemA;

    /// <summary>The partner's display name.</summary>
    public string PartnerNameOf(string relicId) => ItemData.FindById(PartnerOf(relicId))?.Name ?? PartnerOf(relicId);

    /// <summary>
    /// Activates every synergy the player has just completed, applies its effect and announces it.
    /// Returns the synergies activated by this call.
    /// </summary>
    public static List<SynergyData> ActivateNewSynergies(Player.PlayerController player)
    {
        var activated = new List<SynergyData>();
        if (player == null) return activated;

        var stats = player.Stats;
        var owned = new HashSet<string>();
        foreach (var item in stats.CollectedItems) owned.Add(item.Id);

        foreach (var syn in Catalog)
        {
            if (stats.ActiveSynergies.Contains(syn.Id)) continue;
            if (!owned.Contains(syn.ItemA) || !owned.Contains(syn.ItemB)) continue;

            stats.ActiveSynergies.Add(syn.Id);
            Apply(syn, stats);
            activated.Add(syn);
            Systems.GameEvents.RaiseSynergyActivated(syn);
        }

        if (activated.Count > 0)
        {
            player.NotifyStatsChanged();

            // Let the relic's own banner show first, then announce the synergy
            var first = activated[0];
            string title = activated.Count == 1 ? $"SYNERGY · {first.Name.ToUpper()}" : $"{activated.Count} SYNERGIES UNLOCKED";
            string subtitle = activated.Count == 1
                ? $"{first.ItemAName} + {first.ItemBName}\n{first.Description}"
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

        // One-time stat bonuses (these are part of the saved stats, so a loaded run must not re-apply them)
        if (syn.Id == "prism_storm")
        {
            stats.Multishot += 1;
            stats.FireRate = Mathf.Max(0.12f, stats.FireRate - 0.03f);
        }
    }

    /// <summary>
    /// Marks a synergy active and sets its behaviour flags without touching numeric stats.
    /// Used when continuing a saved run.
    /// </summary>
    public static void RestoreFlags(string id, Player.PlayerStats stats)
    {
        if (string.IsNullOrEmpty(id) || stats == null) return;
        stats.ActiveSynergies.Add(id);

        switch (id)
        {
            case "caustic_flame":   stats.HasCausticFlame = true; break;
            case "reaper_ricochet": stats.HasReaperRicochet = true; break;
            case "glacial_lance":   stats.HasGlacialLance = true; break;
            case "wind_walker":     stats.DashCooldownMultiplier = 0.6f; break;
        }
    }
}
