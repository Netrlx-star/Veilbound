using Godot;
using System;
using System.Collections.Generic;
using Veilbound.Enemies;

namespace Veilbound.Systems;

/// <summary>
/// Immutable difficulty tuning profile for each selectable mode.
/// </summary>
public readonly record struct DifficultyProfile(
    DifficultyMode Mode,
    string ShortName,
    string Title,
    string Subtitle,
    string StatSummary,
    float HpMult,
    float DamageMult,
    float SpeedMult,
    float ProjectileSpeedMult,
    float ChampionChanceBonus,
    float HeartDropMult,
    int ShopMissingSlots,
    float ShopPriceMult,
    Color AccentColor
);

/// <summary>
/// Central single source of truth for Veilbound's hybrid floor + difficulty scaling:
///   1. Gradual floor-by-floor exponential HP & linear speed/damage escalation.
///   2. Milestone spike floors (3, 5, 8, 11, 14...) increasing roster, swarms, elites & boss phases.
///   3. Three selectable difficulty modes: Normal, Hard, and Nightmare.
/// </summary>
public static class DifficultyScaler
{
    public static readonly int[] MilestoneFloors = { 3, 5, 8, 11, 14 };

    private static readonly Dictionary<DifficultyMode, DifficultyProfile> Profiles = new()
    {
        [DifficultyMode.Normal] = new DifficultyProfile(
            Mode: DifficultyMode.Normal,
            ShortName: "NORMAL",
            Title: "The Descent",
            Subtitle: "The veil thins. Balanced occult dread.",
            StatSummary: "1.0× Foes · Full Bazaar · Standard Drops",
            HpMult: 1.00f,
            DamageMult: 1.00f,
            SpeedMult: 1.00f,
            ProjectileSpeedMult: 1.00f,
            ChampionChanceBonus: 0.00f,
            HeartDropMult: 1.00f,
            ShopMissingSlots: 0,
            ShopPriceMult: 1.00f,
            AccentColor: new Color(0.78f, 0.74f, 0.92f)
        ),
        [DifficultyMode.Hard] = new DifficultyProfile(
            Mode: DifficultyMode.Hard,
            ShortName: "HARD",
            Title: "Veil Fracture",
            Subtitle: "The boundary cracks. Foes strike harder and heal drops dwindle.",
            StatSummary: "1.35× HP · 1.25× DMG · 1.15× SPD · +10% Champs · -25% Hearts · -1 Shop Item",
            HpMult: 1.35f,
            DamageMult: 1.25f,
            SpeedMult: 1.15f,
            ProjectileSpeedMult: 1.08f,
            ChampionChanceBonus: 0.10f,
            HeartDropMult: 0.75f,
            ShopMissingSlots: 1,
            ShopPriceMult: 1.00f,
            AccentColor: new Color(0.95f, 0.62f, 0.22f)
        ),
        [DifficultyMode.Nightmare] = new DifficultyProfile(
            Mode: DifficultyMode.Nightmare,
            ShortName: "NIGHTMARE",
            Title: "The Veil Consumes",
            Subtitle: "No mercy. Faster tears, scarcer relics, and cursed chambers below Floor 5.",
            StatSummary: "1.75× HP · 1.5× DMG · 1.3× SPD · +25% Champs · -50% Hearts · +20% Prices · Cursed F5+",
            HpMult: 1.75f,
            DamageMult: 1.50f,
            SpeedMult: 1.30f,
            ProjectileSpeedMult: 1.20f,
            ChampionChanceBonus: 0.25f,
            HeartDropMult: 0.50f,
            ShopMissingSlots: 2,
            ShopPriceMult: 1.20f,
            AccentColor: new Color(0.95f, 0.25f, 0.34f)
        )
    };

    public static DifficultyProfile GetProfile(DifficultyMode mode)
    {
        return Profiles.TryGetValue(mode, out var profile) ? profile : Profiles[DifficultyMode.Normal];
    }

    public static DifficultyMode CurrentMode =>
        GameManager.Instance?.SelectedDifficulty ?? DifficultyMode.Normal;

    public static int CurrentFloor =>
        Mathf.Max(1, GameManager.Instance?.CurrentFloor ?? 1);

    /// <summary>
    /// Returns how many major chapter milestones have been reached (0 on floors 1-2, 1 on 3-4, 2 on 5-7, ...).
    /// </summary>
    public static int GetMilestoneTier(int floor)
    {
        int f = Mathf.Max(1, floor);
        int tier = 0;
        foreach (int milestone in MilestoneFloors)
        {
            if (f >= milestone) tier++;
        }

        // Beyond floor 14, every 3rd floor adds an extra abyssal tier
        if (f > 14)
        {
            tier += (f - 14) / 3;
        }
        return tier;
    }

    public static bool IsMilestoneFloor(int floor)
    {
        int f = Mathf.Max(1, floor);
        foreach (int milestone in MilestoneFloors)
        {
            if (f == milestone) return true;
        }
        return f > 14 && (f - 14) % 3 == 0;
    }

    /// <summary>
    /// Hybrid enemy HP curve: gradual +10% compound per floor + 8% chapter step per milestone tier × mode multiplier.
    /// </summary>
    public static float GetEnemyHpMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float gradual = Mathf.Pow(1.10f, f - 1);
        float milestone = 1.0f + GetMilestoneTier(f) * 0.08f;
        return gradual * milestone * profile.HpMult;
    }

    /// <summary>
    /// Boss HP scales more substantially per floor so deep titans match late-run player synergy builds.
    /// </summary>
    public static float GetBossHpMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float gradual = 1.0f + (f - 1) * 0.22f;
        float milestone = 1.0f + GetMilestoneTier(f) * 0.10f;
        return gradual * milestone * profile.HpMult;
    }

    /// <summary>
    /// Linear +5% speed per floor (floor portion capped at 1.65×) × mode speed multiplier.
    /// </summary>
    public static float GetEnemySpeedMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float floorSpeed = Mathf.Min(1.65f, 1.0f + (f - 1) * 0.05f);
        return floorSpeed * profile.SpeedMult;
    }

    /// <summary>
    /// +7.5% damage per floor × mode damage multiplier.
    /// Breakpoints: Floor 9 Normal = 2 dmg; Floor 4 Hard = 2 dmg; Floor 1 Nightmare = 2 dmg.
    /// </summary>
    public static float GetEnemyDamageMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float floorDamage = 1.0f + (f - 1) * 0.075f;
        return floorDamage * profile.DamageMult;
    }

    public static int ScaleIntegerDamage(float baseDamage, int floor, DifficultyMode mode)
    {
        float raw = baseDamage * GetEnemyDamageMultiplier(floor, mode);
        return Mathf.Max(1, (int)MathF.Round(raw, MidpointRounding.AwayFromZero));
    }

    public static float GetProjectileSpeedMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float floorProj = Mathf.Min(1.45f, 1.0f + (f - 1) * 0.03f);
        return floorProj * profile.ProjectileSpeedMult;
    }

    /// <summary>
    /// Tightens shooter cooldowns slightly at deeper floors and harder modes without turning them into bullet hoses.
    /// </summary>
    public static float GetAttackCadenceMultiplier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        float modeBonus = mode switch
        {
            DifficultyMode.Hard => 1.08f,
            DifficultyMode.Nightmare => 1.18f,
            _ => 1.00f
        };
        float floorBonus = Mathf.Min(1.30f, 1.0f + (f - 1) * 0.025f);
        return floorBonus * modeBonus;
    }

    public static float GetChampionChance(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        var profile = GetProfile(mode);
        float baseChance = 0.12f + (f - 1) * 0.015f + GetMilestoneTier(f) * 0.03f;
        return Mathf.Clamp(baseChance + profile.ChampionChanceBonus, 0.12f, 0.65f);
    }

    /// <summary>
    /// Chance for a rolled Champion to become an Elite with dual Champion traits.
    /// Unlocks at Floor 5 on Nightmare and Floor 8 on Normal/Hard.
    /// </summary>
    public static float GetEliteDualModChance(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        if (mode == DifficultyMode.Nightmare)
        {
            if (f < 5) return 0.0f;
            return f >= 8 ? 0.50f : 0.30f;
        }

        if (f < 8) return 0.0f;
        return f >= 11 ? 0.45f : 0.25f;
    }

    public static int GetEnemyCount(int floor, DifficultyMode mode, bool isCursedRoom, RandomNumberGenerator rng)
    {
        int f = Mathf.Max(1, floor);
        int tier = GetMilestoneTier(f);

        int minCount = Mathf.Clamp(2 + tier, 2, 5);
        int maxCount = Mathf.Clamp(4 + (f >= 2 ? 1 : 0) + tier, 4, 8);

        if (mode == DifficultyMode.Hard && f >= 3)
        {
            maxCount = Mathf.Min(9, maxCount + 1);
        }
        else if (mode == DifficultyMode.Nightmare)
        {
            minCount = Mathf.Min(6, minCount + 1);
            maxCount = Mathf.Min(9, maxCount + 1);
        }

        if (isCursedRoom)
        {
            minCount = Mathf.Min(8, minCount + 1);
            maxCount = Mathf.Min(10, maxCount + 1);
        }

        return rng.RandiRange(minCount, maxCount);
    }

    public static float GetHeartDropMultiplier(DifficultyMode mode)
        => GetProfile(mode).HeartDropMult;

    public static int GetShopMissingSlots(DifficultyMode mode)
        => GetProfile(mode).ShopMissingSlots;

    /// <summary>What the ordinary rooms of a floor pay together when they are won, and what its boss pays.</summary>
    public static int GetRoomPurse(int floor) => floor switch { <= 2 => 10, _ => 16 };
    public const int BossPurse = 4;

    public static int GetShopPrice(int basePrice, DifficultyMode mode)
    {
        float mult = GetProfile(mode).ShopPriceMult;
        return Mathf.Max(1, (int)MathF.Round(basePrice * mult, MidpointRounding.AwayFromZero));
    }

    public static bool RollCursedRoom(int floor, DifficultyMode mode, RandomNumberGenerator rng)
    {
        return mode == DifficultyMode.Nightmare && floor >= 5 && rng.Randf() < 0.30f;
    }

    /// <summary>
    /// Floor- and difficulty-gated enemy roster selection:
    ///   Normal F1-2: Slime, Fly | F3+: + Chaser, Shooter
    ///   Hard   F1: Slime, Fly | F2: + Chaser | F3+: + Shooter
    ///   Nightmare F1: Slime, Fly, Chaser | F2+: + Shooter
    /// Horned Charger joins on Floor 2+ (Nightmare: Floor 1+),
    /// Stone Eye Turret on Floor 3+ (Nightmare: Floor 2+).
    /// </summary>
    public static PackedScene[] GetAvailableEnemyPool(
        int floor,
        DifficultyMode mode,
        PackedScene slime,
        PackedScene fly,
        PackedScene chaser,
        PackedScene shooter,
        PackedScene charger = null,
        PackedScene turret = null)
    {
        var pool = new List<PackedScene>();
        if (slime != null) pool.Add(slime);
        if (fly != null) pool.Add(fly);

        bool unlockChaser = mode switch
        {
            DifficultyMode.Nightmare => true,
            DifficultyMode.Hard => floor >= 2,
            _ => floor >= 3
        };

        bool unlockShooter = mode switch
        {
            DifficultyMode.Nightmare => floor >= 2,
            _ => floor >= 3
        };

        if (unlockChaser && chaser != null) pool.Add(chaser);
        if (unlockShooter && shooter != null) pool.Add(shooter);

        bool unlockCharger = mode == DifficultyMode.Nightmare || floor >= 2;
        bool unlockTurret = mode == DifficultyMode.Nightmare ? floor >= 2 : floor >= 3;
        if (unlockCharger && charger != null) pool.Add(charger);
        if (unlockTurret && turret != null) pool.Add(turret);

        return pool.ToArray();
    }

    public static int GetBossAttackTier(int floor, DifficultyMode mode)
    {
        int f = Mathf.Max(1, floor);
        int tier = 0;
        if (f >= 3 || mode >= DifficultyMode.Hard) tier = 1;
        if (f >= 5 || (mode == DifficultyMode.Nightmare && f >= 3)) tier = 2;
        return tier;
    }

    public static string GetMilestoneDescription(int floor)
    {
        int f = Mathf.Max(1, floor);
        if (f == 3) return "Chasers & Shooters Awaken · Larger Swarms · +Champions";
        if (f == 5) return "Titan Fury Phase · +Champions · Abyssal Scaling";
        if (f == 8) return "Dual-Trait Elites Awaken · Relentless Swarms";
        if (f == 11) return "Deep Veil Surge · High Champion Saturation";
        return $"Abyssal Escalation Tier {GetMilestoneTier(f)} · {GetEnemyHpMultiplier(f, CurrentMode):F2}× Threat";
    }

    public static (string Title, string ShortName, string Subtitle, Color Accent) GetFloorChapter(int floor)
    {
        int f = Mathf.Max(1, floor);
        return f switch
        {
            1 => ("CHAPTER I · THE SUNKEN CRYPT", "The Sunken Crypt", "Three floors down, the Veil Sovereign waits.", new Color(0.80f, 0.78f, 0.92f)),
            2 => ("CHAPTER II · ASTRAL SANCTUM", "Astral Sanctum", "Starlit vaults haunted by the Shadow Weaver", new Color(0.40f, 0.88f, 1.0f)),
            3 => ("CHAPTER III · THE VEIL CORE", "The Veil Core", "Throne of the Veil Sovereign · Defeat it to claim Victory", new Color(1.0f, 0.84f, 0.34f)),
            _ => ($"CHAPTER {f} · ABYSSAL DEPTHS", "Abyssal Depths", $"Uncharted descent · {GetEnemyHpMultiplier(f, CurrentMode):F2}× Threat", new Color(0.95f, 0.34f, 0.42f))
        };
    }
}
