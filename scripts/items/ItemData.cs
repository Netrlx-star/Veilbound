using Godot;
using System.Collections.Generic;

namespace Veilbound.Items;

/// <summary>
/// Definition of a passive item that permanently upgrades the player during a run.
/// </summary>
public class ItemData
{
    /// <summary>Permanent id (snake_case). Saves, synergies and progression refer to items by this,
    /// never by Name, so an item can be renamed freely. Never change an existing id.</summary>
    public string Id { get; init; }
    public string Name { get; set; }
    public string Description { get; set; }
    public Color ItemColor { get; set; }

    // Stat Modifiers
    public float DamageBonus { get; set; } = 0.0f;
    public float FireRateReduction { get; set; } = 0.0f; // Lowers shoot cooldown (Tears up)
    public float SpeedBonus { get; set; } = 0.0f;
    public int MaxHealthBonus { get; set; } = 0;
    public float RangeBonus { get; set; } = 0.0f;
    public int MultishotBonus { get; set; } = 0;
    public bool GrantsPiercing { get; set; } = false;
    public bool GrantsBouncing { get; set; } = false;
    public Enemies.StatusEffectType InflictsStatus { get; set; } = Enemies.StatusEffectType.None;

    /// <summary>Extra projectile behaviours ("split", "homing", …; see Player.ProjectileBehaviours).</summary>
    public string[] Behaviours { get; init; }
    /// <summary>Percent or other modifiers the simple bonus fields above can't express.</summary>
    public Player.StatMod[] ExtraMods { get; init; }

    // ── Pools and rarity (see ItemPool) ──
    public ItemQuality Quality { get; init; } = ItemQuality.Common;
    public ItemPools Pools { get; init; } = ItemPools.Treasure;
    public ItemTags Tags { get; init; }

    public string GetStatSummary()
    {
        var stats = new List<string>();
        if (DamageBonus > 0) stats.Add($"+{DamageBonus:0.#} Damage");
        if (FireRateReduction > 0) stats.Add("+Attack Speed (Tears Up)");
        if (SpeedBonus > 0) stats.Add($"+{SpeedBonus:0} Speed");
        if (MaxHealthBonus > 0) stats.Add($"+{MaxHealthBonus / 2} Max Heart");
        if (RangeBonus > 0) stats.Add($"+{RangeBonus:0} Range");
        if (MultishotBonus > 0) stats.Add($"+{MultishotBonus} Extra Tear");
        if (GrantsPiercing) stats.Add("Piercing Tears");
        if (GrantsBouncing) stats.Add("Bouncing Tears");
        if (InflictsStatus != Enemies.StatusEffectType.None)
        {
            string statusName = InflictsStatus switch
            {
                Enemies.StatusEffectType.Poison => "Poison (Damage Over Time)",
                Enemies.StatusEffectType.Burn => "Burn (Rapid Fire Damage)",
                Enemies.StatusEffectType.Slow => "Frost (Slows Enemies)",
                Enemies.StatusEffectType.Bleed => "Bleed (Rupture Damage)",
                _ => InflictsStatus.ToString()
            };
            stats.Add($"Inflicts {statusName}");
        }

        return string.Join(" · ", stats);
    }

    /// <summary>
    /// Pool of items available in treasure rooms.
    /// </summary>
    public static readonly List<ItemData> ItemCatalog = new()
    {
        new ItemData
        {
            Id = "veil_tear",
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat,
            Name = "Veil Tear",
            Description = "Damage Up!",
            ItemColor = new Color(0.3f, 0.7f, 1.0f),
            DamageBonus = 1.5f
        },
        new ItemData
        {
            Id = "quickening_shard",
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat,
            Name = "Quickening Shard",
            Description = "Tears Up!",
            ItemColor = new Color(0.4f, 1.0f, 0.5f),
            FireRateReduction = 0.1f
        },
        new ItemData
        {
            Id = "astral_boots",
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat | ItemTags.Mobility,
            Name = "Astral Boots",
            Description = "Speed Up!",
            ItemColor = new Color(1.0f, 0.85f, 0.2f),
            SpeedBonus = 50.0f
        },
        new ItemData
        {
            Id = "soul_vessel",
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat | ItemTags.Defense,
            Name = "Soul Vessel",
            Description = "Max HP Up!",
            ItemColor = new Color(0.9f, 0.2f, 0.35f),
            MaxHealthBonus = 2
        },
        new ItemData
        {
            Id = "ghost_needle",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Stat,
            Name = "Ghost Needle",
            Description = "Range & Damage Up!",
            ItemColor = new Color(0.75f, 0.4f, 0.95f),
            DamageBonus = 0.8f,
            RangeBonus = 120.0f
        },
        new ItemData
        {
            Id = "twin_prism",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Twin Prism",
            Description = "Double Shot! (2 Parallel Tears)",
            ItemColor = new Color(0.25f, 0.95f, 0.85f),
            MultishotBonus = 1,
            DamageBonus = 0.5f
        },
        new ItemData
        {
            Id = "trinity_core",
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Trinity Core",
            Description = "Triple Shot! (3 Spreading Tears)",
            ItemColor = new Color(0.98f, 0.45f, 0.15f),
            MultishotBonus = 2,
            FireRateReduction = 0.04f
        },
        new ItemData
        {
            Id = "death_scythe",
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Death Scythe",
            Description = "Spectral Piercing Tears!",
            ItemColor = new Color(0.85f, 0.85f, 0.95f),
            DamageBonus = 1.0f,
            GrantsPiercing = true
        },
        new ItemData
        {
            Id = "rubber_core",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Rubber Core",
            Description = "Bouncing Projectiles!",
            ItemColor = new Color(0.2f, 0.85f, 0.4f),
            SpeedBonus = 20.0f,
            GrantsBouncing = true
        },
        new ItemData
        {
            Id = "viper_fang",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Viper Fang",
            Description = "Poison Tears (Damage over Time)!",
            ItemColor = new Color(0.25f, 0.95f, 0.35f),
            DamageBonus = 0.5f,
            InflictsStatus = Enemies.StatusEffectType.Poison
        },
        new ItemData
        {
            Id = "solar_core",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Solar Core",
            Description = "Burn Tears (Flaming rapid ticks)!",
            ItemColor = new Color(1.0f, 0.45f, 0.1f),
            DamageBonus = 0.8f,
            InflictsStatus = Enemies.StatusEffectType.Burn
        },
        new ItemData
        {
            Id = "frost_needle",
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Frost Needle",
            Description = "Frost Slow (Chills and slows monsters)!",
            ItemColor = new Color(0.35f, 0.85f, 1.0f),
            RangeBonus = 80.0f,
            InflictsStatus = Enemies.StatusEffectType.Slow
        }
    };

    /// <summary>
    /// Applies this passive relic to the player: stat bonuses, flags, the HUD relic tray,
    /// the collected-items list, and any synergy it completes.
    /// </summary>
    public void ApplyTo(Player.PlayerController player)
    {
        if (player == null) return;
        var stats = player.Stats;

        ApplyEffects(stats);
        stats.Recalculate();
        if (MaxHealthBonus > 0) player.Heal(MaxHealthBonus);

        UI.HUD.Instance?.AddPassiveRelic(this);
        stats.CollectedItems.Add(this);
        Systems.GameEvents.RaiseRelicAcquired(this);
        SynergyData.ActivateNewSynergies(player);
    }

    /// <summary>
    /// Adds this relic's stat modifiers, projectile behaviours and on-hit status to a stat block —
    /// nothing else (no healing, HUD or events). Also used to rebuild stats when a run is loaded.
    /// Call stats.Recalculate() afterwards.
    /// </summary>
    public void ApplyEffects(Player.PlayerStats stats)
    {
        var b = stats.Block;
        void Flat(Player.Stat s, float v) { if (v != 0) b.Add(new Player.StatMod(s, Player.ModKind.Flat, v, Id)); }
        Flat(Player.Stat.Damage, DamageBonus);
        Flat(Player.Stat.FireDelay, -FireRateReduction);
        Flat(Player.Stat.MoveSpeed, SpeedBonus);
        Flat(Player.Stat.MaxHealth, MaxHealthBonus);
        Flat(Player.Stat.Range, RangeBonus);
        Flat(Player.Stat.Multishot, MultishotBonus);
        if (ExtraMods != null)
            foreach (var m in ExtraMods) b.Add(m with { Source = Id });

        if (GrantsPiercing) stats.Behaviours.Add("pierce");
        if (GrantsBouncing) stats.Behaviours.Add("bounce");
        if (Behaviours != null) foreach (var beh in Behaviours) stats.Behaviours.Add(beh);
        stats.AddStatus(InflictsStatus);
    }

    public static ItemData FindById(string id) =>
        string.IsNullOrEmpty(id) ? null : ItemCatalog.Find(i => i.Id == id);

    public static ItemData FindByName(string name) => ItemCatalog.Find(i => i.Name == name);

    /// <summary>Looks up by id first, then by display name (old saves and test scripts use names).</summary>
    public static ItemData Find(string idOrName) => FindById(idOrName) ?? FindByName(idOrName);

}
