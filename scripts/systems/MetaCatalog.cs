using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// A vestment: an alternate starting kit for one hero, bought once with Soul Ash and chosen before a
/// run. Always a sidegrade: it gives an item and takes something from the default kit (a bomb, a key,
/// some coins or the starting active). Never raises damage, health or speed directly.
/// </summary>
public sealed class VestmentDef
{
    public string Id { get; init; }
    public string HeroId { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public int Cost { get; init; } = 15;
    /// <summary>Item given at the start: relic, active, trinket or Omen id.</summary>
    public string[] StartItems { get; init; } = System.Array.Empty<string>();
    public int BombDelta { get; init; }
    public int KeyDelta { get; init; }
    public int CoinDelta { get; init; }
    /// <summary>Replaces the hero's starting active instead of adding to it.</summary>
    public bool ReplacesStartingActive { get; init; }
}

/// <summary>A palette for a hero: earned by completion marks, or bought with Soul Ash.</summary>
public sealed class SkinDef
{
    public string Id { get; init; }
    public string Name { get; init; }
    public Color Tint { get; init; }
    /// <summary>Completion mark that grants it (Hard / Nightmare), or null when bought.</summary>
    public DifficultyMode? RequiredMark { get; init; }
    public int Cost { get; init; }
}

/// <summary>A Trial: a fixed modifier run with its own completion reward. Never ranked.</summary>
public sealed class TrialDef
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    /// <summary>Hero the Trial forces, or null for the hero chosen on the menu.</summary>
    public PlayerClass? ForcedHero { get; init; }
    public string[] StartItems { get; init; } = System.Array.Empty<string>();
    public int AshReward { get; init; } = 15;
}

public static class MetaCatalog
{
    public static readonly IReadOnlyList<VestmentDef> Vestments = new List<VestmentDef>
    {
        new() { Id = "wanderer_pilgrim", HeroId = "wanderer", Name = "Pilgrim's Cowl", Description = "Start with an Omen of the Lantern · no bomb", StartItems = new[] { "omen_of_the_lantern" }, BombDelta = -1 },
        new() { Id = "wanderer_gambler", HeroId = "wanderer", Name = "Gambler's Habit", Description = "Start with a Lucky Knucklebone · no key", StartItems = new[] { "lucky_knucklebone" }, KeyDelta = -1 },
        new() { Id = "bladesmith_thorn", HeroId = "bladesmith", Name = "Thornguard Plate", Description = "Start with Bramble Mail · no bomb", StartItems = new[] { "bramble_mail" }, BombDelta = -1 },
        new() { Id = "bladesmith_lantern", HeroId = "bladesmith", Name = "Lantern Bearer", Description = "Start with a Lantern Wisp · no key", StartItems = new[] { "lantern_wisp" }, KeyDelta = -1 },
        new() { Id = "pyre_swell", HeroId = "pyre_acolyte", Name = "Kindler's Robe", Description = "Swelling Ember instead of the Ember Censer", StartItems = new[] { "swelling_ember" }, ReplacesStartingActive = true },
        new() { Id = "pyre_witch", HeroId = "pyre_acolyte", Name = "Witchfire Stole", Description = "Start with a Witchfire Wick · no bomb", StartItems = new[] { "witchfire_wick" }, BombDelta = -1 },
        new() { Id = "vow_candle", HeroId = "vow_keeper", Name = "Candle Oath", Description = "Start with a Candle Ward · no bomb", StartItems = new[] { "candle_ward" }, BombDelta = -1 },
        new() { Id = "vow_skull", HeroId = "vow_keeper", Name = "Ossuary Oath", Description = "Start with an Orbiting Skull · no key", StartItems = new[] { "orbiting_skull" }, KeyDelta = -1 },
        new() { Id = "mummer_masks", HeroId = "mummer", Name = "Twin Masks", Description = "Start with an Omen of Plenty · no bomb", StartItems = new[] { "omen_of_plenty" }, BombDelta = -1 },
        new() { Id = "mummer_wanderer", HeroId = "mummer", Name = "Moth-Eaten Motley", Description = "Start with a Moth-Eaten Glove · no key", StartItems = new[] { "moth_eaten_glove" }, KeyDelta = -1 },
        new() { Id = "storm_glass", HeroId = "stormcantor", Name = "Stormglass Mantle", Description = "Start with a Stormglass Vial · no bomb", StartItems = new[] { "stormglass_vial" }, BombDelta = -1 },
        new() { Id = "storm_comet", HeroId = "stormcantor", Name = "Comet Hood", Description = "Start with a Hollow Comet · no key", StartItems = new[] { "hollow_comet" }, KeyDelta = -1 },
        new() { Id = "tithe_purse", HeroId = "tithe_warden", Name = "Usurer's Coat", Description = "Start with a Tithe Purse · 5 fewer coins", StartItems = new[] { "tithe_purse" }, CoinDelta = -5 },
        new() { Id = "tithe_gilded", HeroId = "tithe_warden", Name = "Gilded Tabard", Description = "Start with a Gilded Edge · no bomb", StartItems = new[] { "gilded_edge" }, BombDelta = -1 },
        new() { Id = "sundered_moth", HeroId = "sundered", Name = "Mothwing Shroud", Description = "Start with a Grave Moth · no bomb", StartItems = new[] { "grave_moth" }, BombDelta = -1 },
        new() { Id = "sundered_rosary", HeroId = "sundered", Name = "Penitent's Rosary", Description = "Start with a Thorned Rosary · no key", StartItems = new[] { "thorned_rosary" }, KeyDelta = -1 },
    };

    public static readonly IReadOnlyList<SkinDef> Skins = new List<SkinDef>
    {
        new() { Id = "default", Name = "Default", Tint = Colors.White },
        new() { Id = "crimson", Name = "Crimson", Tint = new Color(1.0f, 0.62f, 0.62f), RequiredMark = DifficultyMode.Hard },
        new() { Id = "gilded", Name = "Gilded", Tint = new Color(1.0f, 0.88f, 0.50f), RequiredMark = DifficultyMode.Nightmare },
        new() { Id = "spectral", Name = "Spectral", Tint = new Color(0.62f, 0.85f, 1.0f), Cost = 25 },
    };

    public static readonly IReadOnlyList<TrialDef> Trials = new List<TrialDef>
    {
        new() { Id = "glass_pilgrimage", Name = "Glass Pilgrimage", Description = "One heart, double damage" },
        new() { Id = "paupers_road", Name = "Pauper's Road", Description = "No shops" },
        new() { Id = "lightless_descent", Name = "Lightless Descent", Description = "No map" },
        new() { Id = "bloodtide", Name = "Bloodtide", Description = "Hearts never drop: heal only by striking back (Rally)" },
        new() { Id = "oath_of_steel", Name = "Oath of Steel", Description = "The Bladesmith, without a dash", ForcedHero = PlayerClass.Bladesmith },
        new() { Id = "ember_rite", Name = "Ember Rite", Description = "Start with Solar Core and the Ember Covenant curse", StartItems = new[] { "solar_core", "ember_covenant" } },
    };

    public static VestmentDef FindVestment(string id) { foreach (var v in Vestments) if (v.Id == id) return v; return null; }
    public static TrialDef FindTrial(string id) { foreach (var t in Trials) if (t.Id == id) return t; return null; }
    public static SkinDef FindSkin(string id) { foreach (var s in Skins) if (s.Id == id) return s; return Skins[0]; }

    public static List<VestmentDef> VestmentsFor(string heroId)
    {
        var list = new List<VestmentDef>();
        foreach (var v in Vestments) if (v.HeroId == heroId) list.Add(v);
        return list;
    }

    /// <summary>Soul Ash for one run: floors ×2, bosses ×3, a win +10, scaled by difficulty.</summary>
    public static int RunAsh(int floor, int bosses, bool victory, DifficultyMode mode)
    {
        float baseAsh = floor * 2 + bosses * 3 + (victory ? 10 : 0);
        float mult = mode == DifficultyMode.Nightmare ? 2f : mode == DifficultyMode.Hard ? 1.5f : 1f;
        return Mathf.RoundToInt(baseAsh * mult);
    }

    public const int AshPerAchievement = 5;
    public const int ConsecrateCost = 30;
    public const int MaxSeals = 5;
}
