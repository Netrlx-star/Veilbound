using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// The one owner of <see cref="Engine.TimeScale"/>. Effects (hit-stop, a boss's death slow-motion)
/// push an entry with a scale and a real-time length; the game runs at the slowest active entry
/// and returns to 1.0 only when every entry has expired. Before this, each effect wrote the time
/// scale directly, so a hit-stop ending 35 ms after a boss died reset the boss's 0.7 s slow-motion.
/// </summary>
public static class TimeScaleService
{
    private static readonly Dictionary<int, float> _entries = new();
    private static int _nextId;

    /// <summary>Current effective scale (1.0 when nothing is active).</summary>
    public static float Current => (float)Engine.TimeScale;

    /// <summary>Number of active entries (tests).</summary>
    public static int ActiveCount => _entries.Count;

    /// <summary>
    /// Slows time to <paramref name="scale"/> for <paramref name="realSeconds"/> of real time.
    /// Returns a token that can end the entry early with <see cref="Pop"/>.
    /// </summary>
    public static int Push(Node caller, float scale, float realSeconds)
    {
        var tree = caller?.GetTree();
        if (tree == null) return 0;
        int id = ++_nextId;
        _entries[id] = Mathf.Clamp(scale, 0.01f, 1f);
        Apply();
        // Real-time timer: unaffected by the slow-down it is timing
        tree.CreateTimer(realSeconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true)
            .Timeout += () => Pop(id);
        return id;
    }

    /// <summary>Whether an entry is still slowing the game.</summary>
    public static bool IsActive(int id) => _entries.ContainsKey(id);

    /// <summary>Ends an entry early (safe to call twice or with a stale token).</summary>
    public static void Pop(int id)
    {
        if (_entries.Remove(id)) Apply();
    }

    /// <summary>Drops every entry (new run, scene change) and restores normal speed.</summary>
    public static void Clear()
    {
        _entries.Clear();
        Apply();
    }

    private static void Apply()
    {
        float scale = 1f;
        foreach (var s in _entries.Values) if (s < scale) scale = s;
        Engine.TimeScale = scale;
    }
}
