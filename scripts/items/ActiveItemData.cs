using Godot;

namespace Veilbound.Items;

public enum ActiveItemType
{
    None,
    HourglassOfTime, // Freeze all enemies for 4.0s (3 charges)
    AstralBurst,     // Detonates shockwave, disintegrating enemy bullets & knockback (2 charges)
    CrucibleOfGreed, // Converts all pots & rocks in room into coins/hearts (4 charges)
    BloodRitual,     // Consumes 1 half-heart to fire a 10-blade 360° fan of piercing tears (1 charge)
    Bellshatter,     // Stuns nearby foes and hurts them (1 room)
    ShadowstepCharm, // Blink toward your aim with i-frames (recharges over 4 s)
    EmberCenser,     // A ring of fire around you for 4 s (2 rooms)
    CrimsonChalice,  // Pay half a heart: +50% damage for 8 s (never lethal)
    CoinEaterIdol,   // Pay 5 coins: heal one heart
    MirrorOfRebuke,  // Reflects every enemy shot on screen (3 rooms)
    RiteCandle,      // Rerolls the pedestals in the room (single use)
    GravecallHorn    // Summons 3 allied ghosts for 8 s (6 rooms)
}

/// <summary>How an active item becomes usable again.</summary>
public enum ChargeKind
{
    Rooms,  // charges = rooms to clear (the classic)
    Timed,  // charges = seconds; refills over time
    Coins,  // always ready; each use costs Cost coins
    Health  // always ready; each use costs Cost half-hearts (never lethal)
}

/// <summary>
/// Data definition for rechargeable Spacebar Active Items.
/// </summary>
public class ActiveItemData
{
    public ActiveItemType Type { get; set; }
    /// <summary>Permanent id (snake_case); see ItemData.Id. Never change an existing id.</summary>
    public string Id { get; init; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int MaxCharges { get; set; }
    public ChargeKind Charge { get; init; } = ChargeKind.Rooms;
    /// <summary>Coins or half-hearts per use, for Coins/Health charge kinds.</summary>
    public int Cost { get; init; }
    /// <summary>Burns out after one use (the slot empties).</summary>
    public bool SingleUse { get; init; }

    /// <summary>"2 rooms", "4s", "5 coins", "½ heart" — for banners and the HUD.</summary>
    public string ChargeText => Charge switch
    {
        ChargeKind.Timed => $"recharges in {MaxCharges}s",
        ChargeKind.Coins => $"costs {Cost} coins",
        ChargeKind.Health => Cost == 1 ? "costs ½ heart" : $"costs {Cost / 2f:0.#} hearts",
        _ => MaxCharges == 1 ? "1 room" : $"{MaxCharges} rooms"
    };
    /// <summary>What it is for: a treasure room offers two of one role.</summary>
    public ItemRole Role { get; init; }
    public ItemQuality Quality { get; init; } = ItemQuality.Common;
    public ItemPools Pools { get; init; } = ItemPools.Treasure;
    public ItemTags Tags { get; init; }
    public Color ItemColor { get; set; }

    public static readonly System.Collections.Generic.List<ActiveItemData> ActiveItemCatalog = new()
    {
        new ActiveItemData
        {
            Type = ActiveItemType.AstralBurst,
            Id = "astral_burst", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Defense,
            Name = "Astral Burst",
            Description = "Clear bullets & blast enemies! (2 Charges)",
            MaxCharges = 2,
            ItemColor = new Color(0.3f, 0.85f, 1.0f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.HourglassOfTime,
            Id = "hourglass_of_time", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Defense,
            Name = "Hourglass of Time",
            Description = "Slow all enemies for 4s! (3 Charges)",
            MaxCharges = 3,
            ItemColor = new Color(0.95f, 0.8f, 0.25f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.CrucibleOfGreed,
            Id = "alchemists_crucible", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Alchemist's Crucible",
            Description = "Turn rocks & pots into riches! (4 Charges)",
            MaxCharges = 4,
            ItemColor = new Color(0.85f, 0.35f, 0.95f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.BloodRitual,
            Id = "bloodbound_dagger", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Bloodbound Dagger",
            Description = "Pay blood for a 360° blade storm! (1 Charge)",
            MaxCharges = 1,
            ItemColor = new Color(0.95f, 0.15f, 0.25f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.Bellshatter,
            Id = "bellshatter", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Bellshatter",
            Description = "Stun nearby foes and shake them apart!",
            MaxCharges = 1,
            ItemColor = new Color(0.85f, 0.80f, 0.55f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.ShadowstepCharm,
            Id = "shadowstep_charm", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Mobility,
            Name = "Shadowstep Charm",
            Description = "Blink through the dark, untouchable!",
            MaxCharges = 4, Charge = ChargeKind.Timed,
            ItemColor = new Color(0.65f, 0.45f, 1.0f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.EmberCenser,
            Id = "ember_censer", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Ember Censer",
            Description = "Swing a ring of fire around you!",
            MaxCharges = 2,
            ItemColor = new Color(1.0f, 0.50f, 0.15f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.CrimsonChalice,
            Id = "crimson_chalice", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Secret, Tags = ItemTags.Stat,
            Name = "Crimson Chalice",
            Description = "Drink deep: +50% damage for 8s!",
            MaxCharges = 1, Charge = ChargeKind.Health, Cost = 1,
            ItemColor = new Color(0.80f, 0.10f, 0.20f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.CoinEaterIdol,
            Id = "coin_eater_idol", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Coin-Eater Idol",
            Description = "Feed it coins, it mends your heart!",
            MaxCharges = 1, Charge = ChargeKind.Coins, Cost = 5,
            ItemColor = new Color(1.0f, 0.82f, 0.30f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.MirrorOfRebuke,
            Id = "mirror_of_rebuke", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Mirror of Rebuke",
            Description = "Throw every enemy shot back!",
            MaxCharges = 3,
            ItemColor = new Color(0.70f, 0.85f, 1.0f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.RiteCandle,
            Id = "rite_candle", Role = ItemRole.Rest,
            Quality = ItemQuality.Rare, Pools = ItemPools.Secret, Tags = ItemTags.Economy,
            Name = "Rite Candle",
            Description = "Reroll the items in this room (burns out)!",
            MaxCharges = 1, SingleUse = true,
            ItemColor = new Color(1.0f, 0.92f, 0.70f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.GravecallHorn,
            Id = "gravecall_horn", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Gravecall Horn",
            Description = "Summon three ghostly allies!",
            MaxCharges = 6,
            ItemColor = new Color(0.65f, 0.70f, 0.95f)
        }
    };

    public static ActiveItemData FindByName(string name) =>
        string.IsNullOrEmpty(name) ? null : ActiveItemCatalog.Find(i => i.Name == name);

    public static ActiveItemData FindById(string id) =>
        string.IsNullOrEmpty(id) ? null : ActiveItemCatalog.Find(i => i.Id == id);

    /// <summary>Looks up by id first, then by display name (old saves and test scripts use names).</summary>
    public static ActiveItemData Find(string idOrName) => FindById(idOrName) ?? FindByName(idOrName);

}
