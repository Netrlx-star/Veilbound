using Godot;
using System.Collections.Generic;

namespace Veilbound.Items;

/// <summary>
/// Trinkets: small passive charms in their own slot (one at a time; picking up another drops the held
/// one). Their effects live in ItemEffects, keyed by id. They come from room-clear drops.
/// </summary>
public class TrinketData
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public ItemQuality Quality { get; init; } = ItemQuality.Common;
    public Color ItemColor { get; init; }

    public static readonly List<TrinketData> Catalog = new()
    {
        new() { Id = "cracked_bell", Name = "Cracked Bell", Description = "Hits may stun foes for a moment", Quality = ItemQuality.Common, ItemColor = new Color(0.85f, 0.78f, 0.45f) },
        new() { Id = "moth_eaten_glove", Name = "Moth-Eaten Glove", Description = "Pickups drift toward you", Quality = ItemQuality.Common, ItemColor = new Color(0.80f, 0.72f, 0.60f) },
        new() { Id = "wax_seal", Name = "Wax Seal", Description = "Your active item gains a charge each floor", Quality = ItemQuality.Uncommon, ItemColor = new Color(0.85f, 0.20f, 0.20f) },
        new() { Id = "corroded_spur", Name = "Corroded Spur", Description = "+25% damage against champions", Quality = ItemQuality.Common, ItemColor = new Color(0.55f, 0.70f, 0.45f) },
        new() { Id = "pilgrims_token", Name = "Pilgrim's Token", Description = "Shops stock an extra ware", Quality = ItemQuality.Uncommon, ItemColor = new Color(0.90f, 0.85f, 0.55f) },
        new() { Id = "gallows_reprieve", Name = "Gallows Reprieve", Description = "Once per floor, a killing blow leaves you at half a heart", Quality = ItemQuality.Rare, ItemColor = new Color(0.55f, 0.45f, 0.40f) },
    };

    public static TrinketData FindById(string id) => string.IsNullOrEmpty(id) ? null : Catalog.Find(t => t.Id == id);
}

/// <summary>What an Omen does when used.</summary>
public enum OmenType { Lantern, Hearth, Gate, Plenty, Veil }

/// <summary>
/// Omens: single-use consumables in their own slot, used with the Omen key (Q). Dropped by rooms,
/// sold in shops; they may repeat.
/// </summary>
public class OmenData
{
    public string Id { get; init; }
    public OmenType Type { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public ItemQuality Quality { get; init; } = ItemQuality.Common;
    public Color ItemColor { get; init; }

    public static readonly List<OmenData> Catalog = new()
    {
        new() { Id = "omen_of_the_lantern", Type = OmenType.Lantern, Name = "Omen of the Lantern", Description = "Reveals the whole floor map", ItemColor = new Color(1.0f, 0.90f, 0.55f) },
        new() { Id = "omen_of_the_hearth", Type = OmenType.Hearth, Name = "Omen of the Hearth", Description = "Heals you fully", Quality = ItemQuality.Uncommon, ItemColor = new Color(1.0f, 0.45f, 0.40f) },
        new() { Id = "omen_of_the_gate", Type = OmenType.Gate, Name = "Omen of the Gate", Description = "Carries you to the treasure room", Quality = ItemQuality.Uncommon, ItemColor = new Color(0.65f, 0.55f, 1.0f) },
        new() { Id = "omen_of_plenty", Type = OmenType.Plenty, Name = "Omen of Plenty", Description = "Spawns a second item choice here", Quality = ItemQuality.Rare, ItemColor = new Color(0.95f, 0.80f, 0.30f) },
        new() { Id = "omen_of_the_veil", Type = OmenType.Veil, Name = "Omen of the Veil", Description = "6 seconds of invulnerability", Quality = ItemQuality.Uncommon, ItemColor = new Color(0.60f, 0.85f, 1.0f) },
    };

    public static OmenData FindById(string id) => string.IsNullOrEmpty(id) ? null : Catalog.Find(o => o.Id == id);
}
