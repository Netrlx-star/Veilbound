using Godot;

namespace Veilbound.Systems;

/// <summary>The sound rules without any sound, for the tests (<c>load("res://scripts/systems/SoundLab.cs").new()</c>).</summary>
public partial class SoundLab : RefCounted
{
    private VoicePool _pool = new(24, 6);
    private HitCrowd _crowd = new();

    public void Reset() { _pool = new(24, 6); _crowd = new(); }
    public int Take(int priority) => _pool.Take(priority);
    public int Playing(int voice) => _pool.Playing(voice);
    public void Release(int voice) => _pool.Release(voice);

    /// <summary>What is heard of a hit: "body", "stronger body", "material", "kill", joined by commas.</summary>
    public string Hit(int ms, int weight, int material, bool killed)
    {
        var s = _crowd.Hit(ms, (HitWeight)weight, (HitMaterial)material, killed);
        var parts = new System.Collections.Generic.List<string>();
        if (s.Body) parts.Add(s.ReplacesBody ? "stronger body" : "body");
        if (s.Material) parts.Add("material");
        if (s.Kill) parts.Add("kill");
        return string.Join(",", parts);
    }

    public float Dip(float now, bool cue, float seconds) => SoundMix.Dip(now, cue, seconds);
    public int Priority(string type) => System.Enum.TryParse<SfxType>(type, out var t) ? SoundMix.Of(t).Priority : 0;
}
