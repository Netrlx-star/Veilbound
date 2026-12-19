using Godot;

namespace Veilbound.Items;

public enum ActiveItemType
{
    None,
    HourglassOfTime, // Freeze all enemies for 4.0s (3 charges)
    AstralBurst,     // Detonates shockwave, disintegrating enemy bullets & knockback (2 charges)
    CrucibleOfGreed, // Converts all pots & rocks in room into coins/hearts (4 charges)
    BloodRitual      // Consumes 1 half-heart to fire a 10-blade 360° fan of piercing tears (1 charge)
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
    public Color ItemColor { get; set; }

    public static readonly System.Collections.Generic.List<ActiveItemData> ActiveItemCatalog = new()
    {
        new ActiveItemData
        {
            Type = ActiveItemType.AstralBurst,
            Id = "astral_burst",
            Name = "Astral Burst",
            Description = "Clear bullets & blast enemies! (2 Charges)",
            MaxCharges = 2,
            ItemColor = new Color(0.3f, 0.85f, 1.0f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.HourglassOfTime,
            Id = "hourglass_of_time",
            Name = "Hourglass of Time",
            Description = "Freeze all enemies for 4s! (3 Charges)",
            MaxCharges = 3,
            ItemColor = new Color(0.95f, 0.8f, 0.25f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.CrucibleOfGreed,
            Id = "alchemists_crucible",
            Name = "Alchemist's Crucible",
            Description = "Turn rocks & pots into riches! (4 Charges)",
            MaxCharges = 4,
            ItemColor = new Color(0.85f, 0.35f, 0.95f)
        },
        new ActiveItemData
        {
            Type = ActiveItemType.BloodRitual,
            Id = "bloodbound_dagger",
            Name = "Bloodbound Dagger",
            Description = "Pay blood for a 360° blade storm! (1 Charge)",
            MaxCharges = 1,
            ItemColor = new Color(0.95f, 0.15f, 0.25f)
        }
    };

    public static ActiveItemData FindByName(string name) =>
        string.IsNullOrEmpty(name) ? null : ActiveItemCatalog.Find(i => i.Name == name);

    public static ActiveItemData FindById(string id) =>
        string.IsNullOrEmpty(id) ? null : ActiveItemCatalog.Find(i => i.Id == id);

    /// <summary>Looks up by id first, then by display name (old saves and test scripts use names).</summary>
    public static ActiveItemData Find(string idOrName) => FindById(idOrName) ?? FindByName(idOrName);

    public static ActiveItemData GetRandomActiveItem()
    {
        int index = GD.RandRange(0, ActiveItemCatalog.Count - 1);
        return ActiveItemCatalog[index];
    }
}
