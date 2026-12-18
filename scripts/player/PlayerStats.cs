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
    public int CurrentHealth { get; set; } = 6;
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

    // ── Weapon Modification Flags ──
    public bool HasPiercing { get; set; } = false;      // Death Scythe / Spectral tears
    public bool HasBouncing { get; set; } = false;      // Rubber cement bounce off walls
    public bool HasBladeDeflection { get; set; } = false; // Blasphemy / Casey bullet reflection
    public Enemies.StatusEffectType InflictedStatus { get; set; } = Enemies.StatusEffectType.None;

    // ── Relic Synergies (see Items.SynergyData) ──
    public System.Collections.Generic.HashSet<string> ActiveSynergies { get; } = new();
    public bool HasCausticFlame { get; set; } = false;    // Viper Fang + Solar Core
    public bool HasReaperRicochet { get; set; } = false;  // Death Scythe + Rubber Core
    public bool HasGlacialLance { get; set; } = false;    // Frost Needle + Ghost Needle
    public float DashCooldownMultiplier { get; set; } = 1.0f; // Wind Walker lowers it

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
        Bombs = 1;
        Keys = 1;
        EnemiesKilled = 0;
        ItemsCollected = 0;
        KnockbackForce = 150.0f;
        HasPiercing = false;
        HasBouncing = false;
        HasBladeDeflection = false;
        InflictedStatus = Enemies.StatusEffectType.None;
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
    /// Take damage. Returns true if the player died.
    /// </summary>
    public bool TakeDamage(int amount = 1)
    {
        CurrentHealth -= amount;
        if (CurrentHealth < 0) CurrentHealth = 0;
        return CurrentHealth <= 0;
    }

    /// <summary>
    /// Heal the player. Won't exceed max health.
    /// </summary>
    public void Heal(int amount = 1)
    {
        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
    }
}
