using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>How a hero attacks. Each value is handled once, in PlayerController.HandleShooting.</summary>
public enum AttackStyle
{
    Tears,  // Ranged projectiles (multishot, range, pierce, bounce all apply)
    Blade   // Melee sword arc that can parry
}

/// <summary>
/// Everything that makes one playable hero different, in one place: identity, menu text,
/// art, base stats and attack style. Adding a hero = a new PlayerClass value + one entry in
/// <see cref="CharacterCatalog"/> (plus the name in backend/src/heroes.js for the leaderboard).
/// Nothing else in the game should branch on which hero is selected.
/// </summary>
public sealed class CharacterDef
{
    public PlayerClass Class { get; init; }
    /// <summary>Stable lower-case id for progression data ("wanderer").</summary>
    public string Id { get; init; }
    /// <summary>Name stored in saves, the local DB and sent to the cloud leaderboard ("Wanderer").
    /// Never change it for an existing hero.</summary>
    public string SaveKey => Class.ToString();

    // ── Presentation ──
    public string Title { get; init; }            // "THE WANDERER"
    public string MenuSubtitle { get; init; }     // main menu altar
    public string PauseSubtitle { get; init; }    // pause menu telemetry
    public Color TitleColor { get; init; }
    public string WeaponText { get; init; }       // e.g. "Occult Tears"
    public string WeaponIcon { get; init; }       // glyph shown before the weapon line
    public string SpecialText { get; init; }
    /// <summary>ActorVisual / art_manifest actor id.</summary>
    public string ActorId { get; init; }
    /// <summary>Which way the hero faces while idling on the main menu altar.</summary>
    public Vector2 AltarFacing { get; init; } = Vector2.Right;
    /// <summary>Origin height above the hero stage bottom (sprite sheets put the feet at different heights).</summary>
    public float AltarFeetOffset { get; init; } = 98f;
    /// <summary>Procedural placeholder used when the pack art is missing.</summary>
    public Func<Texture2D> PlaceholderTexture { get; init; }
    /// <summary>True if the in-run sprite should be swapped to the placeholder (the Player scene's
    /// default sprite is the Wanderer's).</summary>
    public bool ReplacesSceneSprite { get; init; }

    // ── Gameplay ──
    public AttackStyle Attack { get; init; }
    public int MaxHealth { get; init; } = 6;      // half-hearts
    public float Damage { get; init; } = 3.5f;
    public float FireRate { get; init; } = 0.4f;  // seconds between attacks
    public float MoveSpeed { get; init; } = 200f;
    public float KnockbackForce { get; init; } = 150f;
    public float ProjectileRange { get; init; } = 300f;

    /// <summary>Applies this hero's base stats on top of a freshly reset stat block.</summary>
    public void ApplyBaseStats(Player.PlayerStats stats)
    {
        if (stats == null) return;
        var b = stats.Block;
        b.SetBase(Player.Stat.MaxHealth, MaxHealth);
        b.SetBase(Player.Stat.Damage, Damage);
        b.SetBase(Player.Stat.FireDelay, FireRate);
        b.SetBase(Player.Stat.MoveSpeed, MoveSpeed);
        b.SetBase(Player.Stat.Knockback, KnockbackForce);
        b.SetBase(Player.Stat.Range, ProjectileRange);
        stats.Recalculate();
        stats.CurrentHealth = stats.MaxHealth;
    }

    /// <summary>Weapon line for the menu, generated from the real numbers so it can't drift.</summary>
    public string WeaponSummary => Attack == AttackStyle.Tears
        ? $"{WeaponText} (Range: {ProjectileRange:0})"
        : $"{WeaponText} ({SwordSlashArcDegrees:0}° Slash Arc)";

    public string AttackSummary => Attack == AttackStyle.Tears ? "Ranged Tears" : "Slash Arc";

    /// <summary>Kept in sync with Player.SwordSlashArc's sweep.</summary>
    public const float SwordSlashArcDegrees = 120f;
}

/// <summary>All playable heroes, in menu order.</summary>
public static class CharacterCatalog
{
    public static readonly IReadOnlyList<CharacterDef> All = new List<CharacterDef>
    {
        new CharacterDef
        {
            Class = PlayerClass.Wanderer,
            Id = "wanderer",
            Title = "THE WANDERER",
            MenuSubtitle = "Ranged Occult Mystic · Tear Sparks & Relics",
            PauseSubtitle = "Seeker of the Astral Shards",
            TitleColor = new Color(1.0f, 0.88f, 0.45f),
            WeaponText = "Occult Tears",
            WeaponIcon = "🔮",
            SpecialText = "Relics shape every tear",
            ActorId = "hero_wanderer",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            ReplacesSceneSprite = false,
            Attack = AttackStyle.Tears,
            MaxHealth = 6, Damage = 3.5f, FireRate = 0.4f, MoveSpeed = 200f,
            KnockbackForce = 150f, ProjectileRange = 300f
        },
        new CharacterDef
        {
            Class = PlayerClass.Bladesmith,
            Id = "bladesmith",
            Title = "THE BLADESMITH",
            MenuSubtitle = "Melee Vanguard · Heavy Greatblade & Deflection",
            PauseSubtitle = "Vanguard of the Sanguine Forge",
            TitleColor = new Color(1.0f, 0.42f, 0.42f),
            WeaponText = "Greatblade",
            WeaponIcon = "⚔️",
            SpecialText = "Parries & Deflects Projectiles",
            ActorId = "hero_bladesmith",
            AltarFacing = Vector2.Down,
            AltarFeetOffset = 108f,
            PlaceholderTexture = () => AssetGenerator.KnightTexture,
            ReplacesSceneSprite = true,
            Attack = AttackStyle.Blade,
            MaxHealth = 8, Damage = 7.0f, FireRate = 0.30f, MoveSpeed = 215f,
            KnockbackForce = 280f, ProjectileRange = 300f
        }
    };

    public static CharacterDef Get(PlayerClass cls)
    {
        foreach (var c in All) if (c.Class == cls) return c;
        return All[0];
    }

    /// <summary>The hero for the current selection (Wanderer when no game manager exists).</summary>
    public static CharacterDef Selected => Get(GameManager.Instance?.SelectedClass ?? PlayerClass.Wanderer);

    /// <summary>The next hero in menu order (wraps around).</summary>
    public static CharacterDef Next(PlayerClass cls)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].Class == cls) return All[(i + 1) % All.Count];
        return All[0];
    }

    /// <summary>Finds a hero by its save key ("Wanderer"), or null.</summary>
    public static CharacterDef FindBySaveKey(string key)
    {
        foreach (var c in All) if (c.SaveKey == key) return c;
        return null;
    }
}
