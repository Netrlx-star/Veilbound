using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>How a hero attacks. Each value is handled once, in PlayerController.HandleShooting.</summary>
public enum AttackStyle
{
    Tears,  // Ranged projectiles (multishot, range, pierce, bounce all apply)
    Blade,  // Melee sword arc that can parry
    Charge  // Tap for embers, hold to charge a fireball (Pyre Acolyte)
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
    /// <summary>"WANDERER", "TITHE WARDEN" (the title without its leading "THE ").</summary>
    public string ShortTitle => Title.StartsWith("THE ") ? Title[4..] : Title;
    public string MenuSubtitle { get; init; }     // main menu altar
    public string PauseSubtitle { get; init; }    // pause menu telemetry
    public Color TitleColor => Element?.Color ?? Colors.White;
    /// <summary>The thin line around the figure: the element's colour.</summary>
    public Color OutlineColor => new(TitleColor, 0.95f);
    /// <summary>The hero's element (<see cref="ElementCatalog"/>); a dual-form hero has another for the body.</summary>
    public string ElementId { get; init; }
    public string BodyElementId { get; init; }
    /// <summary>The element of the form the hero is in now.</summary>
    public HeroElement Element => ElementCatalog.Get(BodyElementId != null && Attack == AttackStyle.Blade ? BodyElementId : ElementId);
    public string WeaponText { get; init; }       // e.g. "Occult Tears"
    public string WeaponIcon { get; init; }       // glyph shown before the weapon line
    public string SpecialText { get; init; }
    /// <summary>ActorVisual / art_manifest actor id.</summary>
    public string ActorId { get; set; }
    /// <summary>Second figure, shown in the melee body form (the Sundered).</summary>
    public string BodyActorId { get; init; }
    /// <summary>Which way the hero faces while idling on the main menu altar.</summary>
    public Vector2 AltarFacing { get; set; } = Vector2.Right;
    /// <summary>Origin height above the hero stage bottom (sprite sheets put the feet at different heights).</summary>
    public float AltarFeetOffset { get; set; } = 98f;
    /// <summary>Procedural placeholder used when the pack art is missing.</summary>
    public Func<Texture2D> PlaceholderTexture { get; init; }
    /// <summary>True if the in-run sprite should be swapped to the placeholder (the Player scene's
    /// default sprite is the Wanderer's).</summary>
    public bool ReplacesSceneSprite { get; init; }

    /// <summary>Tint over the hero art.</summary>
    public Color Tint { get; set; } = Colors.White;

    // ── Gameplay ──
    public AttackStyle Attack { get; set; }
    public int MaxHealth { get; set; } = 6;      // half-hearts
    public float Damage { get; set; } = 3.5f;
    public float FireRate { get; set; } = 0.4f;  // seconds between attacks
    public float MoveSpeed { get; set; } = 200f;
    public float KnockbackForce { get; set; } = 150f;
    public float ProjectileRange { get; set; } = 300f;

    // ── Hero rules ──
    /// <summary>Statuses every hit applies (the Pyre Acolyte burns).</summary>
    public Enemies.StatusEffectType[] InnateStatuses { get; init; }
    /// <summary>Active item the hero starts a new run with.</summary>
    public string StartingActiveId { get; init; }
    /// <summary>Wards that refill on every room clear (Vow-Keeper).</summary>
    public int RegenWards { get; init; }
    /// <summary>Heart containers can never change (Vow-Keeper).</summary>
    public bool MaxHealthLocked { get; init; }
    /// <summary>Heart pickups give Wards instead of healing (Vow-Keeper).</summary>
    public bool HeartsBecomeWards { get; init; }
    /// <summary>Attack, stats and starting items are rolled from the run seed (the Mummer).</summary>
    public bool RandomKit { get; init; }
    /// <summary>Every tear arcs to a nearby foe for 50% (Stormcantor).</summary>
    public bool ChainShots { get; init; }
    /// <summary>Dashing stuns foes passed through (Stormcantor).</summary>
    public bool StaticDash { get; init; }
    /// <summary>Coins are health: a hit costs 3 coins (6 for a whole heart on Hard); with none, the next hit kills (Tithe Warden).</summary>
    public bool CoinsAsHealth { get; init; }
    /// <summary>Starting coins.</summary>
    public int StartingCoins { get; init; }
    /// <summary>Dashing swaps between a ranged soul form and a melee body form (The Sundered).</summary>
    public bool DualForm { get; init; }
    /// <summary>Dash cooldown multiplier (Stormcantor's is short).</summary>
    public float DashCooldownMult { get; init; } = 1f;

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
        stats.MaxHealthLocked = MaxHealthLocked;
        stats.Coins = StartingCoins;
        stats.DashCooldownMultiplier = DashCooldownMult;
        stats.HeartsBecomeWards = HeartsBecomeWards;
        stats.RegenWards = RegenWards;
        stats.Wards = RegenWards;
        if (InnateStatuses != null) foreach (var s in InnateStatuses) stats.AddStatus(s);
        stats.Recalculate();
        stats.CurrentHealth = stats.MaxHealth;
    }

    /// <summary>Weapon line for the menu, generated from the real numbers so it can't drift.</summary>
    public string WeaponSummary => RandomKit ? "Rolled anew each run"
        : DualForm ? "Tears or blade, swapped by dashing"
        : Attack == AttackStyle.Blade ? $"{WeaponText} ({SwordSlashArcDegrees:0}° Slash Arc)"
        : Attack == AttackStyle.Charge ? $"{WeaponText} (hold to charge)"
        : $"{WeaponText} (Range: {ProjectileRange:0})";

    public string AttackSummary => Attack switch
    {
        AttackStyle.Blade => "Slash Arc",
        AttackStyle.Charge => "Embers, x3 charged",
        _ => "Ranged Tears"
    };

    /// <summary>A copy with the same identity (stats/art can then be changed on the copy).</summary>
    public CharacterDef Clone() => (CharacterDef)MemberwiseClone();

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
            ElementId = "starlight",
            WeaponText = "Occult Tears",
            WeaponIcon = "🔮",
            SpecialText = "Relics shape every tear",
            ActorId = "hero_wanderer",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            ReplacesSceneSprite = false,
            Attack = AttackStyle.Tears,
            // Phase 8 balance: 3.5 dmg / 0.40 s -> 4.0 / 0.36 s (the benchmark showed the ranged
            // starter clearing the reference wave ~2.5x slower than the Bladesmith)
            MaxHealth = 6, Damage = 4.0f, FireRate = 0.36f, MoveSpeed = 200f,
            KnockbackForce = 150f, ProjectileRange = 300f
        },
        new CharacterDef
        {
            Class = PlayerClass.Bladesmith,
            Id = "bladesmith",
            Title = "THE BLADESMITH",
            MenuSubtitle = "Melee Vanguard · Heavy Greatblade & Deflection",
            PauseSubtitle = "Vanguard of the Sanguine Forge",
            ElementId = "steel",
            WeaponText = "Greatblade",
            WeaponIcon = "⚔️",
            SpecialText = "Parries & Deflects Projectiles",
            ActorId = "hero_bladesmith",
            AltarFacing = Vector2.Down,
            AltarFeetOffset = 108f,
            PlaceholderTexture = () => AssetGenerator.KnightTexture,
            ReplacesSceneSprite = true,
            Attack = AttackStyle.Blade,
            MaxHealth = 8, Damage = 6.5f, FireRate = 0.30f, MoveSpeed = 215f, // 7.0 -> 6.5 (Phase 8 balance)
            KnockbackForce = 280f, ProjectileRange = 300f
        },
        new CharacterDef
        {
            Class = PlayerClass.PyreAcolyte,
            Id = "pyre_acolyte",
            Title = "THE PYRE ACOLYTE",
            MenuSubtitle = "Fire Zealot · Embers & Charged Fireballs",
            PauseSubtitle = "Keeper of the Last Flame",
            ElementId = "fire",
            WeaponText = "Ember Staff",
            WeaponIcon = "🔥",
            SpecialText = "Every hit burns · starts with Ember Censer",
            ActorId = "hero_pyre_acolyte",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            Attack = AttackStyle.Charge,
            MaxHealth = 6, Damage = 3.0f, FireRate = 0.45f, MoveSpeed = 190f,
            KnockbackForce = 150f, ProjectileRange = 320f,
            InnateStatuses = new[] { Enemies.StatusEffectType.Burn },
            StartingActiveId = "ember_censer"
        },
        new CharacterDef
        {
            Class = PlayerClass.VowKeeper,
            Id = "vow_keeper",
            Title = "THE VOW-KEEPER",
            MenuSubtitle = "Oathbound Knight · One Heart, Two Wards",
            PauseSubtitle = "Sworn to Never Bleed",
            ElementId = "frost",
            WeaponText = "Oath Blade",
            WeaponIcon = "⚔️",
            SpecialText = "2 Wards refill each room · hearts become Wards",
            ActorId = "hero_vow_keeper",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.KnightTexture,
            ReplacesSceneSprite = true,
            Attack = AttackStyle.Blade,
            MaxHealth = 2, Damage = 8.0f, FireRate = 0.32f, MoveSpeed = 220f,
            KnockbackForce = 260f, ProjectileRange = 300f,
            RegenWards = 2, MaxHealthLocked = true, HeartsBecomeWards = true
        },
        new CharacterDef
        {
            Class = PlayerClass.Mummer,
            Id = "mummer",
            Title = "THE MUMMER",
            MenuSubtitle = "Fox Trickster · New Weapon and Relics Every Run",
            PauseSubtitle = "Wearer of Borrowed Faces",
            ElementId = "foxfire",
            WeaponText = "Borrowed Arms",
            WeaponIcon = "🎭",
            SpecialText = "Random attack, stats and 3 starting items",
            ActorId = "hero_mummer",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            Attack = AttackStyle.Tears,
            RandomKit = true
        },
        new CharacterDef
        {
            Class = PlayerClass.Stormcantor,
            Id = "stormcantor",
            Title = "THE STORMCANTOR",
            MenuSubtitle = "Tempest Caller · Chain Lightning & Static Dash",
            PauseSubtitle = "Voice of the Breaking Sky",
            ElementId = "lightning",
            WeaponText = "Storm Bolts",
            WeaponIcon = "⚡",
            SpecialText = "Shots arc to a 2nd foe · dashing stuns",
            ActorId = "hero_stormcantor",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            Attack = AttackStyle.Tears,
            MaxHealth = 5, Damage = 2.8f, FireRate = 0.28f, MoveSpeed = 225f,
            KnockbackForce = 130f, ProjectileRange = 260f,
            ChainShots = true, StaticDash = true, DashCooldownMult = 0.7f
        },
        new CharacterDef
        {
            Class = PlayerClass.TitheWarden,
            Id = "tithe_warden",
            Title = "THE TITHE WARDEN",
            MenuSubtitle = "Gilded Collector · Coins Are Life",
            PauseSubtitle = "Keeper of the Last Coin",
            ElementId = "coin",
            WeaponText = "Tithe Blade",
            WeaponIcon = "🪙",
            SpecialText = "Half a heart costs 3 coins · cheaper shops",
            ActorId = "hero_tithe_warden",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.KnightTexture,
            ReplacesSceneSprite = true,
            Attack = AttackStyle.Blade,
            MaxHealth = 1, Damage = 5.5f, FireRate = 0.34f, MoveSpeed = 205f,
            KnockbackForce = 240f, ProjectileRange = 300f,
            MaxHealthLocked = true, CoinsAsHealth = true, StartingCoins = 15
        },
        new CharacterDef
        {
            Class = PlayerClass.Sundered,
            Id = "sundered",
            Title = "THE SUNDERED",
            MenuSubtitle = "Split Soul · Ranged Spirit & Melee Body",
            PauseSubtitle = "Two Halves of One Oath",
            ElementId = "spirit", BodyElementId = "shadow",
            WeaponText = "Soul & Steel",
            WeaponIcon = "🔮",
            SpecialText = "Each dash swaps between tears and blade",
            ActorId = "hero_sundered",
            BodyActorId = "hero_sundered_body",
            AltarFacing = Vector2.Right,
            AltarFeetOffset = 98f,
            PlaceholderTexture = () => AssetGenerator.PlayerTexture,
            Attack = AttackStyle.Tears,
            MaxHealth = 6, Damage = 3.64f, FireRate = 0.36f, MoveSpeed = 205f,
            KnockbackForce = 150f, ProjectileRange = 300f,
            DualForm = true
        }
    };

    /// <summary>What the Sundered's forms have of the Bladesmith's and of the Wanderer's damage.</summary>
    public const float BodyShare = 0.85f, SoulShare = 0.91f;

    /// <summary>The Sundered's starting (soul) form.</summary>
    private static CharacterDef SunderedSoul(CharacterDef def)
    {
        var w = Get(PlayerClass.Wanderer);
        var r = def.Clone();
        r.Damage = w.Damage * SoulShare;
        r.FireRate = w.FireRate;
        r.ProjectileRange = w.ProjectileRange;
        r.KnockbackForce = w.KnockbackForce;
        return r;
    }

    /// <summary>
    /// The hero as played this run. For a random-kit hero (the Mummer) the attack and stats
    /// are rolled from the run seed, so a continued run gets the same roll back.
    /// </summary>
    public static CharacterDef Resolve(CharacterDef def)
    {
        if (def != null && def.DualForm) return SunderedSoul(def);
        if (def == null || !def.RandomKit) return def;
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(RunRng.Seed == 0 ? 1 : RunRng.Seed, "mummer") };
        var bladeBase = Get(PlayerClass.Bladesmith);
        var tearBase = Get(PlayerClass.Wanderer);
        bool blade = rng.Randf() < 0.5f;
        var src = blade ? bladeBase : tearBase;
        var r = def.Clone();
        float Roll() => 0.8f + rng.Randf() * 0.4f; // ±20%
        r.Attack = src.Attack;
        r.MaxHealth = Mathf.Max(2, (int)Mathf.Round(src.MaxHealth * Roll() / 2f) * 2);
        r.Damage = src.Damage * Roll();
        r.FireRate = src.FireRate * Roll();
        r.MoveSpeed = src.MoveSpeed * Roll();
        r.KnockbackForce = src.KnockbackForce;
        r.ProjectileRange = src.ProjectileRange * Roll();
        return r;
    }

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
