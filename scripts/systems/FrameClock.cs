using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Real time between two frames. Never delta: slow motion falsifies it, and Godot smooths it. Pauses, fades and the first half second
/// after a fade don't count, because nobody plays then. Call <see cref="Tick"/> once a frame.
/// </summary>
public sealed class FrameClock
{
    private const ulong AfterFade = 500_000;
    private ulong _last, _quietUntil;

    /// <summary>The next frame is the first again: for whoever didn't call <see cref="Tick"/> for a while.</summary>
    public void Reset() => _last = 0;

    /// <summary>Milliseconds since the frame before, or a negative number when this frame doesn't count.</summary>
    public float Tick(SceneTree tree)
    {
        ulong now = Time.GetTicksUsec();
        if (UI.ScreenFader.Busy) _quietUntil = now + AfterFade;
        if (tree.Paused || now < _quietUntil) { _last = 0; return -1f; }
        float ms = _last == 0 ? -1f : (now - _last) / 1000f;
        _last = now;
        return ms;
    }

    /// <summary>The frame time that this share of the frames stays within (0.99: all but the slowest 1%).</summary>
    public static float Within(List<float> frames, double share)
    {
        if (frames.Count == 0) return 0f;
        var sorted = frames.ToArray();
        Array.Sort(sorted);
        return sorted[Math.Clamp((int)Math.Ceiling(share * sorted.Length) - 1, 0, sorted.Length - 1)];
    }
}
