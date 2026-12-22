using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Seeded randomness for a run. Each system draws from its own named stream ("items", later
/// "floors", "drops"…), so the same seed always gives the same items no matter what else
/// happened in between. Streams are seeded with FNV-1a of seed + name (never
/// string.GetHashCode, which .NET randomises per process). Stream states are saved with the run.
/// </summary>
public static class RunRng
{
    public static ulong Seed { get; private set; }
    private static readonly Dictionary<string, RandomNumberGenerator> _streams = new();

    /// <summary>Starts a run. Pass 0 for a random seed.</summary>
    public static void Begin(ulong seed = 0)
    {
        foreach (var s in _streams.Values) s.Dispose();
        _streams.Clear();
        if (seed == 0)
        {
            using var r = new RandomNumberGenerator();
            r.Randomize();
            seed = ((ulong)r.Randi() << 32) | r.Randi();
            if (seed == 0) seed = 1;
        }
        Seed = seed;
    }

    /// <summary>The generator for one subsystem, created on first use.</summary>
    public static RandomNumberGenerator Stream(string name)
    {
        if (Seed == 0) Begin();
        if (!_streams.TryGetValue(name, out var rng))
        {
            rng = new RandomNumberGenerator { Seed = Fnv1a(Seed, name) };
            _streams[name] = rng;
        }
        return rng;
    }

    /// <summary>
    /// A fresh generator for one thing in one room ("content", "drop"...). It depends only on the seed,
    /// the floor and the cell, so a room is the same in whatever order the hero walks. Dispose it after use.
    /// </summary>
    public static RandomNumberGenerator ForRoom(string what, int floor, Vector2I cell)
    {
        if (Seed == 0) Begin();
        return new RandomNumberGenerator { Seed = Fnv1a(Seed, $"{what}:f{floor}:{cell.X},{cell.Y}") };
    }

    /// <summary>Current state of every stream (for the save file).</summary>
    public static Dictionary<string, ulong> CaptureStates()
    {
        var states = new Dictionary<string, ulong>();
        foreach (var kv in _streams) states[kv.Key] = kv.Value.State;
        return states;
    }

    /// <summary>Continues a saved run: same seed, streams resume where they were.</summary>
    public static void Restore(ulong seed, Dictionary<string, ulong> states)
    {
        Begin(seed == 0 ? 1 : seed);
        if (states == null) return;
        foreach (var kv in states) Stream(kv.Key).State = kv.Value;
    }

    /// <summary>Frees the generators (called at exit, before Godot's leak check).</summary>
    public static void Release()
    {
        foreach (var s in _streams.Values) s.Dispose();
        _streams.Clear();
    }

    /// <summary>The seed as a short code players can share (base-36).</summary>
    public static string SeedCode => ToBase36(Seed);

    public static ulong Fnv1a(ulong seed, string name)
    {
        const ulong offset = 14695981039346656037UL, prime = 1099511628211UL;
        ulong h = offset;
        for (int i = 0; i < 8; i++) { h ^= (seed >> (i * 8)) & 0xFF; h *= prime; }
        foreach (char c in name) { h ^= c; h *= prime; }
        return h;
    }

    private static string ToBase36(ulong v)
    {
        const string digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        if (v == 0) return "0";
        var sb = new System.Text.StringBuilder();
        while (v > 0) { sb.Insert(0, digits[(int)(v % 36)]); v /= 36; }
        return sb.ToString();
    }
}
