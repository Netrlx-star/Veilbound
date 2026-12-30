using System;
using System.Collections.Generic;

namespace Veilbound.Player;

/// <summary>Player stats that items can modify.</summary>
public enum Stat
{
    MaxHealth,        // half-hearts
    Damage,
    FireDelay,        // seconds between attacks (lower = faster)
    MoveSpeed,
    ProjectileSpeed,
    Range,
    Multishot,
    Luck,
    Knockback
}

/// <summary>How a modifier combines: value = (base + Σflat) × (1 + Σadd%) × Π(1 + mult%), then clamped.</summary>
public enum ModKind
{
    Flat,        // +1.5 damage
    PercentAdd,  // +20% (all PercentAdd mods on a stat are summed first)
    PercentMult  // ×1.2 (each multiplies separately — for rare "big" items)
}

/// <summary>One change to one stat, tagged with where it came from (an item id, "syn:…", "buff:…").</summary>
public readonly record struct StatMod(Stat Stat, ModKind Kind, float Value, string Source);

/// <summary>
/// Base stats (from the hero) plus a list of modifiers (from items, synergies, buffs).
/// Values are recomputed only when something changes. Removing everything from one source
/// (e.g. a temporary buff, or a dropped item) is one call.
/// </summary>
public class StatBlock
{
    private readonly Dictionary<Stat, float> _base = new();
    private readonly List<StatMod> _mods = new();
    private readonly Dictionary<Stat, float> _cache = new();
    private bool _dirty = true;

    /// <summary>Lowest/highest allowed values, so stacking can never break the game.</summary>
    private static readonly Dictionary<Stat, (float Min, float Max)> Limits = new()
    {
        [Stat.MaxHealth] = (2, 24),
        [Stat.Damage] = (0.5f, 999),
        [Stat.FireDelay] = (0.12f, 3),
        [Stat.MoveSpeed] = (80, 420),
        [Stat.ProjectileSpeed] = (120, 900),
        [Stat.Range] = (60, 1200),
        [Stat.Multishot] = (1, 8),
        [Stat.Luck] = (-10, 10),
        [Stat.Knockback] = (0, 900)
    };

    public IReadOnlyList<StatMod> Mods => _mods;

    public void SetBase(Stat stat, float value) { _base[stat] = value; _dirty = true; }
    public float GetBase(Stat stat) => _base.TryGetValue(stat, out var v) ? v : 0f;

    public void Add(StatMod mod) { _mods.Add(mod); _dirty = true; }

    /// <summary>Removes every modifier from one source. Returns how many were removed.</summary>
    public int RemoveFrom(string source) => RemoveWhere(s => s == source);

    public int RemoveWhere(Predicate<string> source)
    {
        int n = _mods.RemoveAll(m => source(m.Source));
        if (n > 0) _dirty = true;
        return n;
    }

    public void Clear() { _base.Clear(); _mods.Clear(); _dirty = true; }

    public float Get(Stat stat)
    {
        if (_dirty) Recompute();
        return _cache.TryGetValue(stat, out var v) ? v : 0f;
    }

    public int GetInt(Stat stat) => (int)MathF.Round(Get(stat));

    private void Recompute()
    {
        _cache.Clear();
        foreach (Stat stat in Enum.GetValues(typeof(Stat))) _cache[stat] = Value(stat, GetBase(stat), false);
        _dirty = false;
    }

    /// <summary>The value from another base, without what comes and goes ("buff:…" and "cond:…").</summary>
    public float Lasting(Stat stat, float from) => Value(stat, from, true);

    private float Value(Stat stat, float flat, bool lasting)
    {
        float add = 0f, mult = 1f;
        foreach (var m in _mods)
        {
            if (m.Stat != stat || (lasting && (m.Source.StartsWith("buff:") || m.Source.StartsWith("cond:")))) continue;
            switch (m.Kind)
            {
                case ModKind.Flat: flat += m.Value; break;
                case ModKind.PercentAdd: add += m.Value; break;
                case ModKind.PercentMult: mult *= 1f + m.Value; break;
            }
        }
        float value = flat * (1f + add) * mult;
        return Limits.TryGetValue(stat, out var lim) ? Math.Clamp(value, lim.Min, lim.Max) : value;
    }
}
