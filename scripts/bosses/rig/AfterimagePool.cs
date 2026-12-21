using System.Collections.Generic;
using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// Fading copies of a sprite left behind during fast moves (a charge, a dash). The Compatibility
/// renderer has no particle trails, so these are a small pool of reused Sprite2D copies that fade
/// out over <see cref="FadeTime"/>. Copies live in world space (top level), so they stay where they
/// were left while the owner moves on.
/// </summary>
public partial class AfterimagePool : Node2D
{
    public int Size { get; set; } = 8;
    public float FadeTime { get; set; } = 0.25f;
    public Color Tint { get; set; } = new(1.0f, 0.85f, 0.45f, 0.6f);

    private readonly List<Sprite2D> _copies = new();
    private readonly List<float> _age = new();
    private int _next;

    /// <summary>Copies still fading (tests).</summary>
    public int ActiveCount
    {
        get
        {
            int n = 0;
            foreach (var c in _copies) if (c.Visible) n++;
            return n;
        }
    }

    /// <summary>Copies made so far (never more than <see cref="Size"/>).</summary>
    public int CreatedCount => _copies.Count;

    public override void _Ready() => Name = "AfterimagePool";

    /// <summary>Leaves a fading copy of <paramref name="source"/> where it is drawn now.</summary>
    public void Spawn(Sprite2D source) => SpawnAs(source, source?.Texture);

    /// <summary>
    /// The same with another <paramref name="texture"/> of the same size: a rig whose sprite is only its
    /// torso leaves copies of the whole figure.
    /// </summary>
    public void SpawnAs(Sprite2D source, Texture2D texture)
    {
        if (source == null || texture == null) return;
        Sprite2D copy;
        if (_copies.Count < Size)
        {
            copy = new Sprite2D { TopLevel = true, ZIndex = -1, TextureFilter = TextureFilterEnum.Nearest };
            AddChild(copy);
            _copies.Add(copy);
            _age.Add(0f);
            _next = _copies.Count - 1;
        }
        else
        {
            _next = (_next + 1) % _copies.Count;   // reuse the oldest
            copy = _copies[_next];
        }
        copy.Texture = texture;
        copy.Hframes = source.Hframes;
        copy.Vframes = source.Vframes;
        copy.Frame = source.Frame;
        copy.RegionEnabled = source.RegionEnabled;
        copy.RegionRect = source.RegionRect;
        copy.FlipH = source.FlipH;
        copy.Offset = source.Offset;
        copy.Centered = source.Centered;
        copy.GlobalTransform = source.GlobalTransform;
        copy.Modulate = Tint;
        copy.Visible = true;
        _age[_next] = 0f;
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < _copies.Count; i++)
        {
            if (!_copies[i].Visible) continue;
            _age[i] += (float)delta;
            float a = 1f - _age[i] / FadeTime;
            if (a <= 0f) { _copies[i].Visible = false; continue; }
            _copies[i].Modulate = new Color(Tint, Tint.A * a);
        }
    }
}
