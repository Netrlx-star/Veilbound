using Godot;

namespace Veilbound.Player;

/// <summary>
/// Tracks all modifiable player stats for the current run.
/// Items and pickups modify these values.
/// </summary>
public class PlayerStats
{
    // ── Health & Bloodbound Rally ──
    public int MaxHealth { get; set; } = 6;       // In half-hearts (6 = 3 full hearts)
    public int CurrentHealth { get => _health; set { Tally.Changed(_health, value); _health = value; } }
    private int _health = 6;
    /// <summary>What was lost and won back in this run.</summary>
    public Systems.RunTally Tally { get; set; } = new();
    public int RallyHealth { get; set; } = 0;     // Recoverable damage window (Dead Cells / Bloodborne)
    public float RallyTimer { get; set; } = 0.0f;

    // ── Movement ──
    public float MoveSpeed { get; set; } = 200.0f;

    // ── Combat ──
    public float Damage { get; set; } = 3.5f;
    public float FireRate { get; set; } = 0.4f;     // Seconds between shots (lower = faster)
    public float ProjectileSpeed { get; set; } = 350.0f;
    public float ProjectileRange { get; set; } = 300.0f;
    public float Luck { get; set; } = 0.0f;
    public int Multishot { get; set; } = 1; // 1 = normal, 2 = twin parallel, 3 = tri spread

    // ── Consumables ──
    public int Coins { get; set; } = 0;
    public int Bombs { get; set; } = 1;
    public int Keys { get; set; } = 1;

    // ── Run Statistics ──
    public int EnemiesKilled { get; set; } = 0;
    public int ItemsCollected { get; set; } = 0;

    // ── Knockback ──
    public float KnockbackForce { get; set; } = 150.0f;

    // ── Stat modifier stack ──
    /// <summary>Hero base stats + item/synergy modifiers. Call <see cref="Recalculate"/> after changing
    /// it; the plain properties above (Damage, FireRate, …) are then updated from it.</summary>
    public StatBlock Block { get; } = new();

    // ── Projectile behaviours ("pierce", "bounce", "split", "homing"): see Player.ProjectileBehaviours.
    // They shape tears, and ride on the Blade Echo wave for melee heroes.
    public System.Collections.Generic.HashSet<string> Behaviours { get; } = new();
    public bool HasPiercing { get => Behaviours.Contains("pierce"); set { if (value) Behaviours.Add("pierce"); else Behaviours.Remove("pierce"); } }
    public bool HasBouncing { get => Behaviours.Contains("bounce"); set { if (value) Behaviours.Add("bounce"); else Behaviours.Remove("bounce"); } }
    public bool HasBladeDeflection { get; set; } = false; // reserved (the Bladesmith's parry is built in)

    // ── On-hit statuses: every status relic adds one; they stack instead of replacing each other ──
    public System.Collections.Generic.List<Enemies.StatusEffectType> InflictedStatuses { get; } = new();
    public void AddStatus(Enemies.StatusEffectType s) { if (s != Enemies.StatusEffectType.None && !InflictedStatuses.Contains(s)) InflictedStatuses.Add(s); }
    /// <summary>The first status (tear colour, old saves, UI). Setting it adds a status.</summary>
    public Enemies.StatusEffectType InflictedStatus
    {
        get => InflictedStatuses.Count > 0 ? InflictedStatuses[0] : Enemies.StatusEffectType.None;
        set => AddStatus(value);
    }

    // ── Wards: each absorbs one hit instead of health. RegenWards refill on every room clear;
    // extra Wards (heart pickups for the Vow-Keeper) can stack up to WardCap. ──
    public int Wards { get; set; } = 0;
    public int RegenWards { get; set; } = 0;
    public const int WardCap = 4;

    // ── Hero rules (from CharacterDef) ──
    public bool MaxHealthLocked { get; set; } = false;   // Vow-Keeper: heart containers never change
    public bool HeartsBecomeWards { get; set; } = false; // Vow-Keeper: heart pickups give Wards
    public float BurnPotencyMult { get; set; } = 1.0f;   // Ashbound transformation
    public float RallyWindow { get; set; } = 2.5f;       // seconds to win back lost health (Bloodsworn: 4)

    // ── Per-run counters used by item effects ──
    /// <summary>Coins owed to the Broker. While in debt every second coin goes there; DebtHalf: the next one does.</summary>
    public int Debt { get; set; }
    public bool DebtHalf { get; set; }
    public int KillCounter { get; set; } = 0;
    public int AttackCounter { get; set; } = 0;
    public int PowerAttacks { get; set; } = 0;   // hero powers (HeroPowers): attacks made (Bright Star)
    public int PowerHits { get; set; } = 0;      // attacks that hit (Wisp) or hits (Toll)

    // ── Trinket and Omen slots (one each) ──
    public Items.TrinketData HeldTrinket { get; set; }
    public Items.OmenData HeldOmen { get; set; }
    /// <summary>Gallows Reprieve: already saved the player on this floor.</summary>
    public bool GallowsUsedThisFloor { get; set; }

    public bool HasRelic(string id) => CollectedItems.Exists(i => i.Id == id);
    public bool HasTrinket(string id) => HeldTrinket?.Id == id;
    public bool HasSynergy(string id) => ActiveSynergies.Contains(id);

    // ── Relic Synergies (see Items.SynergyData) ──
    // Nothing is ever taken out during a run, so it stays in the order the pairs and sets were completed (RunRecord names the build after it)
    public System.Collections.Generic.HashSet<string> ActiveSynergies { get; } = new();
    public bool HasCausticFlame { get; set; } = false;    // Viper Fang + Solar Core
    public bool HasReaperRicochet { get; set; } = false;  // Death Scythe + Rubber Core
    public bool HasGlacialLance { get; set; } = false;    // Frost Needle + Ghost Needle
    public float DashCooldownMultiplier { get; set; } = 1.0f; // Wind Walker lowers it

    /// <summary>
    /// Takes every relic and synergy off and puts these on: what a loaded run and a swapped relic both do. Everything else stays: the
    /// hero's base, vestment, Trial, health and coins. Only effects on stats; nothing heals, pays out or is announced.
    /// </summary>
    public void SetLoadout(System.Collections.Generic.IEnumerable<Items.ItemData> relics, System.Collections.Generic.IEnumerable<string> synergies, Systems.CharacterDef hero)
    {
        var worn = new System.Collections.Generic.List<Items.ItemData>(relics);
        var formed = new System.Collections.Generic.List<string>(synergies);
        Block.RemoveWhere(source => source.StartsWith("syn:") || Items.ItemData.FindById(source) != null);
        Behaviours.Clear();
        InflictedStatuses.Clear();
        foreach (var s in hero?.InnateStatuses ?? System.Array.Empty<Enemies.StatusEffectType>()) AddStatus(s);
        HasCausticFlame = HasReaperRicochet = HasGlacialLance = false;
        DashCooldownMultiplier = hero?.DashCooldownMult ?? 1f;
        ActiveSynergies.Clear();
        CollectedItems.Clear();
        foreach (var relic in worn)
        {
            relic.ApplyEffects(this);
            CollectedItems.Add(relic);
        }
        foreach (var id in formed) Items.SynergyData.RestoreFlags(id, this);
        Recalculate();
    }

    // ── Active Item Slot & Passive Relics ──
    public Items.ActiveItemData HeldActiveItem { get; set; } = null;
    public int ActiveItemCharges { get; set; } = 0;
    public System.Collections.Generic.List<Items.ItemData> CollectedItems { get; } = new();

    /// <summary>
    /// Reset stats to default for a new run.
    /// </summary>
    public void Reset()
    {
        MaxHealth = 6;
        CurrentHealth = 6;
        RallyHealth = 0;
        RallyTimer = 0.0f;
        MoveSpeed = 200.0f;
        Damage = 3.5f;
        FireRate = 0.4f;
        ProjectileSpeed = 350.0f;
        ProjectileRange = 300.0f;
        Luck = 0.0f;
        Multishot = 1;
        Coins = 0;
        Debt = 0;
        DebtHalf = false;
        Bombs = 1;
        Keys = 1;
        EnemiesKilled = 0;
        ItemsCollected = 0;
        KnockbackForce = 150.0f;
        Behaviours.Clear();
        Wards = 0;
        RegenWards = 0;
        MaxHealthLocked = false;
        HeartsBecomeWards = false;
        BurnPotencyMult = 1.0f;
        RallyWindow = 2.5f;
        KillCounter = 0;
        AttackCounter = 0;
        PowerAttacks = 0;
        PowerHits = 0;
        HeldTrinket = null;
        HeldOmen = null;
        GallowsUsedThisFloor = false;
        HasBladeDeflection = false;
        InflictedStatuses.Clear();
        Block.Clear();
        Block.SetBase(Stat.MaxHealth, 6);
        Block.SetBase(Stat.Damage, 3.5f);
        Block.SetBase(Stat.FireDelay, 0.4f);
        Block.SetBase(Stat.MoveSpeed, 200f);
        Block.SetBase(Stat.ProjectileSpeed, 350f);
        Block.SetBase(Stat.Range, 300f);
        Block.SetBase(Stat.Multishot, 1);
        Block.SetBase(Stat.Luck, 0);
        Block.SetBase(Stat.Knockback, 150f);
        ActiveSynergies.Clear();
        HasCausticFlame = false;
        HasReaperRicochet = false;
        HasGlacialLance = false;
        DashCooldownMultiplier = 1.0f;
        HeldActiveItem = null;
        ActiveItemCharges = 0;
        CollectedItems.Clear();
    }

    /// <summary>
    /// Copies the modifier stack's results into the plain stat properties. Current health is
    /// clamped to the (possibly lower) maximum but never raised — healing is the caller's choice.
    /// </summary>
    public void Recalculate()
    {
        // A locked hero (Vow-Keeper) keeps its base heart containers whatever items say
        MaxHealth = MaxHealthLocked ? (int)Block.GetBase(Stat.MaxHealth) : Block.GetInt(Stat.MaxHealth);
        Damage = Block.Get(Stat.Damage);
        FireRate = Block.Get(Stat.FireDelay);
        MoveSpeed = Block.Get(Stat.MoveSpeed);
        ProjectileSpeed = Block.Get(Stat.ProjectileSpeed);
        ProjectileRange = Block.Get(Stat.Range);
        Multishot = Block.GetInt(Stat.Multishot);
        Luck = Block.Get(Stat.Luck);
        KnockbackForce = Block.Get(Stat.Knockback);
        if (CurrentHealth > MaxHealth) CurrentHealth = MaxHealth;
    }

    /// <summary>
    /// Take damage. Returns true if the player died.
    /// </summary>
    public bool TakeDamage(int amount = 1)
    {
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        return CurrentHealth <= 0;
    }

    /// <summary>
    /// Heal the player. Won't exceed max health. It fills the wound that Rally could have won back.
    /// </summary>
    public void Heal(int amount = 1)
    {
        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
        RallyHealth = Mathf.Max(0, RallyHealth - amount);
    }
}
