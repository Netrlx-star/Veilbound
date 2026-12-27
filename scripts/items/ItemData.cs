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
    /// <summary>+0.20 is 20% more damage. Shares add up, so a relic is worth the same to every hero.</summary>
    public float DamageShare { get; init; }
    /// <summary>0.20 is 20% less time between two attacks. These multiply.</summary>
    public float DelayShare { get; init; }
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

    /// <summary>What it is for: a treasure room offers two of one role.</summary>
    public ItemRole Role { get; init; }
    // ── Pools and rarity (see ItemPool) ──
    public ItemQuality Quality { get; init; } = ItemQuality.Common;
    public ItemPools Pools { get; init; } = ItemPools.Treasure;
    public ItemTags Tags { get; init; }
    /// <summary>Plain stat relics the pools may repeat once every item has been seen.</summary>
    public bool Filler => Id is "veil_tear" or "quickening_shard" or "astral_boots" or "soul_vessel";

    /// <summary>The shares as the cards show them, or "".</summary>
    public string ShareText => DamageShare > 0f ? $"+{Mathf.RoundToInt(DamageShare * 100f)}% Damage"
        : DelayShare > 0f ? $"{Mathf.RoundToInt(DelayShare * 100f)}% less time between attacks" : "";

    public string GetStatSummary()
    {
        var stats = new List<string>();
        if (ShareText != "") stats.Add(ShareText);
        if (SpeedBonus > 0) stats.Add($"+{SpeedBonus:0} Speed");
        if (MaxHealthBonus > 0) stats.Add($"+{MaxHealthBonus / 2} Max Heart");
        if (RangeBonus > 0) stats.Add($"+{RangeBonus:0} Range");
        if (MaxHealthBonus < 0) stats.Add($"{MaxHealthBonus / 2} Max Heart");
        if (GrantsPiercing) stats.Add("Piercing Tears");
        if (GrantsBouncing) stats.Add("Bouncing Tears");
        if (Behaviours != null)
            foreach (var b in Behaviours)
                stats.Add(b switch { "homing" => "Homing", "split" => "Splitting", "spectral" => "Spectral", "swell" => "Swelling", "fold" => "Folding", _ => b });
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
            Id = "veil_tear", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat,
            Name = "Veil Tear",
            Description = "Damage Up!",
            ItemColor = new Color(0.3f, 0.7f, 1.0f),
            DamageShare = 0.20f
        },
        new ItemData
        {
            Id = "quickening_shard", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat,
            Name = "Quickening Shard",
            Description = "Attack faster!",
            ItemColor = new Color(0.4f, 1.0f, 0.5f),
            DelayShare = 0.20f
        },
        new ItemData
        {
            Id = "astral_boots", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat | ItemTags.Mobility,
            Name = "Astral Boots",
            Description = "Speed Up!",
            ItemColor = new Color(1.0f, 0.85f, 0.2f),
            SpeedBonus = 50.0f
        },
        new ItemData
        {
            Id = "soul_vessel", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat | ItemTags.Defense,
            Name = "Soul Vessel",
            Description = "Max HP Up!",
            ItemColor = new Color(0.9f, 0.2f, 0.35f),
            MaxHealthBonus = 2
        },
        new ItemData
        {
            Id = "ghost_needle", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Stat,
            Name = "Ghost Needle",
            Description = "Range & Damage Up!",
            ItemColor = new Color(0.75f, 0.4f, 0.95f),
            DamageShare = 0.12f,
            RangeBonus = 120.0f
        },
        new ItemData
        {
            Id = "twin_prism", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Twin Prism",
            Description = "Two shots of 70% each · a blade swings wider and 15% harder",
            ItemColor = new Color(0.25f, 0.95f, 0.85f),
            MultishotBonus = 1
        },
        new ItemData
        {
            Id = "trinity_core", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Trinity Core",
            Description = "Three shots of 55% each · a blade swings far wider and 20% harder",
            ItemColor = new Color(0.98f, 0.45f, 0.15f),
            MultishotBonus = 2
        },
        new ItemData
        {
            Id = "death_scythe", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Death Scythe",
            Description = "Spectral Piercing Tears!",
            ItemColor = new Color(0.85f, 0.85f, 0.95f),
            DamageShare = 0.12f,
            GrantsPiercing = true
        },
        new ItemData
        {
            Id = "rubber_core", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure | ItemPools.Secret, Tags = ItemTags.Projectile,
            Name = "Rubber Core",
            Description = "Bouncing Projectiles!",
            ItemColor = new Color(0.2f, 0.85f, 0.4f),
            SpeedBonus = 20.0f,
            GrantsBouncing = true
        },
        new ItemData
        {
            Id = "viper_fang", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Viper Fang",
            Description = "Poison Tears (Damage over Time)!",
            ItemColor = new Color(0.25f, 0.95f, 0.35f),
            DamageShare = 0.05f,
            InflictsStatus = Enemies.StatusEffectType.Poison
        },
        new ItemData
        {
            Id = "solar_core", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Solar Core",
            Description = "Burn Tears (Flaming rapid ticks)!",
            ItemColor = new Color(1.0f, 0.45f, 0.1f),
            DamageShare = 0.05f,
            InflictsStatus = Enemies.StatusEffectType.Burn
        },
        new ItemData
        {
            Id = "frost_needle", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Frost Needle",
            Description = "Frost Slow (Chills and slows monsters)!",
            ItemColor = new Color(0.35f, 0.85f, 1.0f),
            RangeBonus = 80.0f,
            InflictsStatus = Enemies.StatusEffectType.Slow
        },

        // ── Wave 1 (content expansion) ──
        new ItemData
        {
            Id = "hollow_comet", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Hollow Comet",
            Description = "Homing attacks!",
            ItemColor = new Color(0.90f, 0.88f, 0.75f),
            Behaviours = new[] { "homing" }
        },
        new ItemData
        {
            Id = "splinterglass", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Splinterglass",
            Description = "Shots split into 2 shards on hit!",
            ItemColor = new Color(0.70f, 0.85f, 1.00f),
            Behaviours = new[] { "split" }
        },
        new ItemData
        {
            Id = "wraithglass_lens", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Wraithglass Lens",
            Description = "Spectral shots pass through rocks!",
            ItemColor = new Color(0.75f, 0.70f, 1.00f),
            DamageShare = 0.05f, Behaviours = new[] { "spectral" }
        },
        new ItemData
        {
            Id = "swelling_ember", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Swelling Ember",
            Description = "Shots grow stronger as they fly (+50%)!",
            ItemColor = new Color(1.00f, 0.55f, 0.20f),
            Behaviours = new[] { "swell" }
        },
        new ItemData
        {
            Id = "sermon_bell", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Sermon Bell",
            Description = "Every 6th attack rings out 8 shots!",
            ItemColor = new Color(0.95f, 0.85f, 0.45f)
        },
        new ItemData
        {
            Id = "heavy_reliquary", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Stat,
            Name = "Heavy Reliquary",
            Description = "Damage Up! (heavier, slower shots)",
            ItemColor = new Color(0.80f, 0.62f, 0.35f),
            DamageShare = 0.25f, ExtraMods = new[] { new Player.StatMod(Player.Stat.ProjectileSpeed, Player.ModKind.PercentAdd, -0.10f, "") }
        },
        new ItemData
        {
            Id = "thorned_rosary", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Thorned Rosary",
            Description = "Hits may make foes bleed!",
            ItemColor = new Color(0.85f, 0.20f, 0.30f)
        },
        new ItemData
        {
            Id = "stormglass_vial", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Stormglass Vial",
            Description = "Hits arc lightning to a nearby foe!",
            ItemColor = new Color(0.55f, 0.80f, 1.00f)
        },
        new ItemData
        {
            Id = "winters_hymn", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Winter's Hymn",
            Description = "Hits chill. The 3rd in a row freezes the foe!",
            ItemColor = new Color(0.80f, 0.95f, 1.00f)
        },
        new ItemData
        {
            Id = "witchfire_wick", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Witchfire Wick",
            Description = "Burning foes spread fire when they die!",
            ItemColor = new Color(1.00f, 0.65f, 0.30f)
        },
        new ItemData
        {
            Id = "carrion_moths", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Carrion Moths",
            Description = "Kills may release a hunting moth!",
            ItemColor = new Color(0.92f, 0.88f, 0.75f)
        },
        new ItemData
        {
            Id = "ossuary_drum", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Ossuary Drum",
            Description = "Kills may make corpses explode!",
            ItemColor = new Color(0.92f, 0.86f, 0.72f)
        },
        new ItemData
        {
            Id = "bloodlust_sigil", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Bloodlust Sigil",
            Description = "Each kill in a room: +4% attack speed!",
            ItemColor = new Color(0.90f, 0.15f, 0.20f)
        },
        new ItemData
        {
            Id = "executioners_brand", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Status,
            Name = "Executioner's Brand",
            Description = "Foes below 20% health take double damage!",
            ItemColor = new Color(0.75f, 0.20f, 0.15f)
        },
        new ItemData
        {
            Id = "vampiric_thorn", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Secret, Tags = ItemTags.Defense,
            Name = "Vampiric Thorn",
            Description = "Every 25th kill heals half a heart!",
            ItemColor = new Color(0.70f, 0.10f, 0.25f)
        },
        new ItemData
        {
            Id = "candle_ward", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Candle Ward",
            Description = "A Ward blocks one hit · refills each room!",
            ItemColor = new Color(1.00f, 0.90f, 0.60f)
        },
        new ItemData
        {
            Id = "shroud_of_ash", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Mobility,
            Name = "Shroud of Ash",
            Description = "Dashing leaves a burning trail!",
            ItemColor = new Color(0.60f, 0.35f, 0.70f)
        },
        new ItemData
        {
            Id = "last_vigil", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Last Vigil",
            Description = "At 1 heart or less: +30% damage, +15% speed!",
            ItemColor = new Color(0.95f, 0.35f, 0.40f)
        },
        new ItemData
        {
            Id = "lucky_knucklebone", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure | ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Lucky Knucklebone",
            Description = "Luck Up! (rarer items)",
            ItemColor = new Color(0.95f, 0.92f, 0.85f),
            ExtraMods = new[] { new Player.StatMod(Player.Stat.Luck, Player.ModKind.Flat, 2f, "") }
        },
        new ItemData
        {
            Id = "gilded_edge", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Gilded Edge",
            Description = "+1.5% damage per 5 coins held (max +30%)!",
            ItemColor = new Color(1.00f, 0.82f, 0.30f)
        },
        new ItemData
        {
            Id = "tithe_purse", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Tithe Purse",
            Description = "Each floor: +1 coin per 10 held!",
            ItemColor = new Color(0.85f, 0.65f, 0.30f)
        },
        new ItemData
        {
            Id = "gargoyle_pup", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Gargoyle Pup",
            Description = "A stone familiar copies your attacks!",
            ItemColor = new Color(0.62f, 0.64f, 0.72f)
        },
        new ItemData
        {
            Id = "orbiting_skull", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar | ItemTags.Defense,
            Name = "Orbiting Skull",
            Description = "A skull circles you, blocking shots!",
            ItemColor = new Color(0.92f, 0.89f, 0.80f)
        },
        new ItemData
        {
            Id = "lantern_wisp", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Secret, Tags = ItemTags.Familiar,
            Name = "Lantern Wisp",
            Description = "A wisp lights your way · Range Up!",
            ItemColor = new Color(1.00f, 0.95f, 0.70f),
            RangeBonus = 30.0f
        },
        new ItemData
        {
            Id = "folded_veil", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Folded Veil",
            Description = "Shots that hit a wall go on from the wall across!",
            ItemColor = new Color(0.78f, 0.55f, 1.0f),
            Behaviours = new[] { "fold" }
        },
        new ItemData
        {
            Id = "second_hand", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "The Second Hand",
            Description = "Every 4th attack strikes again from where you stood!",
            ItemColor = new Color(0.95f, 0.82f, 0.48f)
        },
        new ItemData
        {
            Id = "hollowed_heart", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Hollowed Heart",
            Description = "CURSE: Damage Up · -1 heart container",
            ItemColor = new Color(0.55f, 0.05f, 0.12f),
            DamageShare = 0.35f, MaxHealthBonus = -2
        },
        new ItemData
        {
            Id = "blindfold_veil", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Blindfold Veil",
            Description = "CURSE: piercing spectral shots · -30% range",
            ItemColor = new Color(0.35f, 0.25f, 0.45f),
            GrantsPiercing = true, Behaviours = new[] { "spectral" }, ExtraMods = new[] { new Player.StatMod(Player.Stat.Range, Player.ModKind.PercentAdd, -0.30f, "") }
        },

        // ── Wave 2 ──
        new ItemData
        {
            Id = "gravebloom_seed", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Gravebloom Seed",
            Description = "Shots burst into bone shards when they land!",
            ItemColor = new Color(0.88f, 0.84f, 0.70f),
            Behaviours = new[] { "gravebloom" }
        },
        new ItemData
        {
            Id = "returning_sickle", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Projectile,
            Name = "Returning Sickle",
            Description = "Shots fly back to you, hitting again!",
            ItemColor = new Color(0.75f, 0.78f, 0.85f),
            Behaviours = new[] { "boomerang" }
        },
        new ItemData
        {
            Id = "lingering_shade", Role = ItemRole.Attack,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Lingering Shade",
            Description = "Slain foes rise as allied ghosts for a moment!",
            ItemColor = new Color(0.70f, 0.75f, 0.95f)
        },
        new ItemData
        {
            Id = "bramble_mail", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Bramble Mail",
            Description = "Foes that touch you take 3x your damage!",
            ItemColor = new Color(0.45f, 0.60f, 0.30f)
        },
        new ItemData
        {
            Id = "bone_cage", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Treasure, Tags = ItemTags.Defense,
            Name = "Bone Cage",
            Description = "+2 Wards that never refill!",
            ItemColor = new Color(0.92f, 0.88f, 0.78f)
        },
        new ItemData
        {
            Id = "gravediggers_spade", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Gravedigger's Spade",
            Description = "+2 Bombs · secret rooms show on the map!",
            ItemColor = new Color(0.60f, 0.50f, 0.40f)
        },
        new ItemData
        {
            Id = "wardens_keyring", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Shop, Tags = ItemTags.Economy,
            Name = "Warden's Keyring",
            Description = "+2 Keys · shop doors open for you!",
            ItemColor = new Color(0.85f, 0.80f, 0.55f)
        },
        new ItemData
        {
            Id = "grave_moth", Role = ItemRole.Rest,
            Quality = ItemQuality.Common, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Grave Moth",
            Description = "A moth fetches pickups for you!",
            ItemColor = new Color(0.90f, 0.86f, 0.72f)
        },
        new ItemData
        {
            Id = "spectral_blade", Role = ItemRole.Attack,
            Quality = ItemQuality.Rare, Pools = ItemPools.Treasure, Tags = ItemTags.Familiar,
            Name = "Spectral Blade",
            Description = "A ghost sword circles you, slashing foes!",
            ItemColor = new Color(0.55f, 0.90f, 1.00f)
        },
        new ItemData
        {
            Id = "pact_of_hunger", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Pact of Hunger",
            Description = "CURSE: every 15th kill heals · hearts never drop",
            ItemColor = new Color(0.55f, 0.10f, 0.15f)
        },
        new ItemData
        {
            Id = "gamblers_eye", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Gambler's Eye",
            Description = "CURSE: double coin drops · shop prices +50%",
            ItemColor = new Color(0.80f, 0.65f, 0.20f)
        },
        new ItemData
        {
            Id = "bargain_of_bones", Role = ItemRole.Rest,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Bargain of Bones",
            Description = "CURSE: actives charge twice as fast · each use costs half a heart",
            ItemColor = new Color(0.70f, 0.65f, 0.55f)
        },
        new ItemData
        {
            Id = "ember_covenant", Role = ItemRole.Attack,
            Quality = ItemQuality.Uncommon, Pools = ItemPools.Shrine, Tags = ItemTags.Curse,
            Name = "Ember Covenant",
            Description = "CURSE: every hit burns · burning foes hit you twice as hard",
            ItemColor = new Color(0.95f, 0.35f, 0.10f),
            InflictsStatus = Enemies.StatusEffectType.Burn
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
        if (MaxHealthBonus > 0) player.HealBy(Name, MaxHealthBonus);

        if (UI.HUD.Instance != null && GodotObject.IsInstanceValid(UI.HUD.Instance)) UI.HUD.Instance.AddPassiveRelic(this);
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
        if (DamageShare != 0f) b.Add(new(Player.Stat.Damage, Player.ModKind.PercentAdd, DamageShare, Id));
        if (DelayShare != 0f) b.Add(new(Player.Stat.FireDelay, Player.ModKind.PercentMult, -DelayShare, Id));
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
