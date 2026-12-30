using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Items;

/// <summary>Rarity: how often an item appears. Shown as the pedestal's frame colour.</summary>
public enum ItemQuality { Common, Uncommon, Rare }

/// <summary>Where an item can appear. An item can be in several pools.</summary>
[Flags]
public enum ItemPools
{
    None = 0,
    Treasure = 1,  // treasure rooms, boss rewards — the biggest pool and the fallback
    Shop = 2,      // the Veil Bazaar pedestal
    Secret = 4,    // secret rooms: odd, high-variance items
    Shrine = 8     // opt-in curses / dark bargains (Phase 2)
}

/// <summary>Attack: raises the damage or the number of the hero's attacks, or hurts foes by itself. Rest: everything else.</summary>
public enum ItemRole { None, Attack, Rest }

/// <summary>What an item is about — for synergy sets, achievements and filtering.</summary>
[Flags]
public enum ItemTags
{
    None = 0,
    Stat = 1,
    Projectile = 2,
    Status = 4,
    Defense = 8,
    Economy = 16,
    Mobility = 32,
    Familiar = 64,
    Curse = 128
}

/// <summary>
/// The run's item pools: weighted, seeded draws by rarity, with each item appearing at most once
/// per run (it leaves the pools when it is first shown on a pedestal). Rarity odds improve on
/// deeper floors and with Luck. When a pool runs dry, it falls back to the Treasure pool and
/// finally to repeats of common stat relics, so a pedestal is never empty.
/// The state (which items are gone) lives in the run and is saved with it.
/// </summary>
public class ItemPool
{
    /// <summary>Rarity odds (Common, Uncommon, Rare) by floor; floor 3+ uses the last row.</summary>
    private static readonly float[][] TierOdds =
    {
        new[] { 0.70f, 0.25f, 0.05f },
        new[] { 0.50f, 0.35f, 0.15f },
        new[] { 0.30f, 0.45f, 0.25f }
    };

    /// <summary>Rare chance gained per point of Luck (percentage points).</summary>
    public const float RarePerLuck = 0.02f;

    /// <summary>Share of pedestals that offer an active item instead of a relic.</summary>
    public const float ActiveShare = 0.25f;

    private readonly HashSet<string> _removed = new();

    /// <summary>Ids that can no longer appear this run.</summary>
    public IReadOnlyCollection<string> Removed => _removed;

    public void Reset() => _removed.Clear();
    public void Restore(IEnumerable<string> removedIds)
    {
        _removed.Clear();
        if (removedIds != null) foreach (var id in removedIds) _removed.Add(id);
    }
    public void Remove(string id) { if (!string.IsNullOrEmpty(id)) _removed.Add(id); }
    public bool IsRemoved(string id) => _removed.Contains(id);

    /// <summary>Rarity odds for a floor and luck, as (common, uncommon, rare) summing to 1.</summary>
    public static (float Common, float Uncommon, float Rare) OddsFor(int floor, float luck)
    {
        var row = TierOdds[Math.Clamp(floor, 1, TierOdds.Length) - 1];
        float rare = Math.Clamp(row[2] + luck * RarePerLuck, 0f, 0.9f);
        float shift = rare - row[2];
        // Luck takes its share from Common first, then Uncommon
        float common = row[0] - shift, uncommon = row[1];
        if (common < 0) { uncommon += common; common = 0; }
        if (uncommon < 0) uncommon = 0;
        float sum = common + uncommon + rare;
        return (common / sum, uncommon / sum, rare / sum);
    }

    public static ItemQuality RollQuality(RandomNumberGenerator rng, int floor, float luck)
    {
        var (c, u, _) = OddsFor(floor, luck);
        float r = rng.Randf();
        return r < c ? ItemQuality.Common : r < c + u ? ItemQuality.Uncommon : ItemQuality.Rare;
    }

    /// <summary>
    /// Draws an item for a pedestal and removes it from the pools. Exactly one of the two outputs is set.
    /// </summary>
    /// <summary>Draws a relic only from one pool, with no fallback (null when that pool is empty) —
    /// used for the secret room's dark bargain (curses).</summary>
    public ItemData DrawExact(ItemPools pool, RandomNumberGenerator rng)
    {
        var candidates = ItemData.ItemCatalog.FindAll(i => (i.Pools & pool) != 0 && Systems.ItemUnlocks.IsAvailable(i.Id));
        if (candidates.TrueForAll(i => _removed.Contains(i.Id))) return null;
        // Drawn from the whole pool until one is still there, so an earlier find doesn't shift this draw
        ItemData pick;
        do pick = candidates[rng.RandiRange(0, candidates.Count - 1)]; while (_removed.Contains(pick.Id));
        Remove(pick.Id);
        return pick;
    }

    /// <summary>A relic of one role that is no curse, as rare as the floor has it; null when none is left. The hero's luck doesn't count.</summary>
    public ItemData DrawRelic(ItemRole role, int floor, RandomNumberGenerator rng)
    {
        var pick = Pick(ItemData.ItemCatalog.FindAll(i => i.Role == role), i => i.Id, i => i.Quality, i => i.Pools, ItemPools.Treasure | ItemPools.Shop, RollQuality(rng, floor, 0f), rng);
        if (pick != null) Remove(pick.Id);
        return pick;
    }

    public void Draw(ItemPools pool, int floor, float luck, RandomNumberGenerator rng,
                     out ItemData relic, out ActiveItemData active, ItemRole role = ItemRole.None)
    {
        // Of one role: nothing at all when that role has run out
        var relics = role == ItemRole.None ? ItemData.ItemCatalog : ItemData.ItemCatalog.FindAll(i => i.Role == role);
        var actives = role == ItemRole.None ? ActiveItemData.ActiveItemCatalog : ActiveItemData.ActiveItemCatalog.FindAll(a => a.Role == role);
        relic = null; active = null;
        bool wantActive = rng.Randf() < ActiveShare;
        var quality = RollQuality(rng, floor, luck);

        // Try: the wanted kind in the wanted pool → the other kind → the same in Treasure
        foreach (var p in pool == ItemPools.Treasure ? new[] { pool } : new[] { pool, ItemPools.Treasure })
        {
            foreach (bool asActive in new[] { wantActive, !wantActive })
            {
                if (asActive) active = Pick(actives, a => a.Id, a => a.Quality, a => a.Pools, p, quality, rng);
                else relic = Pick(relics, i => i.Id, i => i.Quality, i => i.Pools, p, quality, rng);
                if (active != null) { Remove(active.Id); return; }
                if (relic != null) { Remove(relic.Id); return; }
            }
        }

        if (role != ItemRole.None) return;

        // Everything has been seen: repeat a common stat relic (better than an empty pedestal)
        var filler = ItemData.ItemCatalog.FindAll(i => i.Filler);
        relic = filler.Count > 0 ? filler[rng.RandiRange(0, filler.Count - 1)] : ItemData.ItemCatalog[0];
    }

    /// <summary>Picks from items in the pool that are still available, preferring the rolled rarity,
    /// then the nearest other rarities. Equal weights within a rarity.</summary>
    private T Pick<T>(List<T> catalog, Func<T, string> id, Func<T, ItemQuality> quality, Func<T, ItemPools> pools,
                      ItemPools pool, ItemQuality wanted, RandomNumberGenerator rng) where T : class
    {
        // Order of rarities to try: the wanted one, then the closest (rarer first when tied)
        var order = wanted switch
        {
            ItemQuality.Common => new[] { ItemQuality.Common, ItemQuality.Uncommon, ItemQuality.Rare },
            ItemQuality.Uncommon => new[] { ItemQuality.Uncommon, ItemQuality.Rare, ItemQuality.Common },
            _ => new[] { ItemQuality.Rare, ItemQuality.Uncommon, ItemQuality.Common }
        };
        foreach (var q in order)
        {
            var candidates = catalog.FindAll(x => quality(x) == q && (pools(x) & pool) != 0 && !_removed.Contains(id(x))
                                                  && Systems.ItemUnlocks.IsAvailable(id(x)));
            if (candidates.Count > 0) return candidates[rng.RandiRange(0, candidates.Count - 1)];
        }
        return null;
    }

    /// <summary>Shop price for an item's rarity, before the difficulty multiplier.</summary>
    public static int BasePrice(ItemQuality q) => q switch
    {
        ItemQuality.Common => 10,
        ItemQuality.Uncommon => 15,
        _ => 22
    };

    /// <summary>Frame colour for curses (blood red).</summary>
    public static readonly Color CurseColor = new(0.85f, 0.10f, 0.18f);

    /// <summary>Frame colour for a rarity (bronze, silver, violet).</summary>
    public static Color FrameColor(ItemQuality q) => q switch
    {
        ItemQuality.Common => new Color(0.78f, 0.52f, 0.28f),
        ItemQuality.Uncommon => new Color(0.80f, 0.84f, 0.92f),
        _ => new Color(0.72f, 0.42f, 1.0f)
    };

    public static string QualityName(ItemQuality q) => q.ToString().ToUpperInvariant();
}
