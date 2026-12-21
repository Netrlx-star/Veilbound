using System;
using System.Collections.Generic;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// Bullet-pattern arithmetic with no engine dependencies, so it can be checked without a scene.
/// Angles in radians, distances in pixels.
/// </summary>
public static class PatternMath
{
    public const float TearRadius = 7f;

    /// <summary>One bullet of a burst: its direction angle and whether it is fragile.</summary>
    public readonly record struct Shot(float Angle, BulletKind Kind);

    /// <summary>
    /// The bullets of one burst. <paramref name="aimAngle"/> centres fans and places a facing gap;
    /// <paramref name="gapIndex"/> is the ring slot the gap is centred on (ignored without a gap);
    /// <paramref name="turn"/> rotates a ring (spirals turn a little every burst).
    /// </summary>
    public static List<Shot> Burst(EmitterDef e, float aimAngle, int gapIndex, float turn = 0f)
    {
        var shots = new List<Shot>(e.Count);
        bool ring = e.SpreadDeg >= 359.9f;
        float step = ring ? MathF.Tau / e.Count : (e.Count > 1 ? Deg(e.SpreadDeg) / (e.Count - 1) : 0f);
        float start = ring ? turn : aimAngle - Deg(e.SpreadDeg) / 2f;
        int fragileCounter = 0;
        for (int i = 0; i < e.Count; i++)
        {
            if (ring && e.GapWidth > 0 && InGap(i, gapIndex, e.GapWidth, e.Count)) continue;
            var kind = e.Kind;
            if (e.FragileEvery > 0 && ++fragileCounter % e.FragileEvery == 0) kind = BulletKind.Fragile;
            if (!ring && e.FragileEdges > 0 && (i < e.FragileEdges || i >= e.Count - e.FragileEdges)) kind = BulletKind.Fragile;
            shots.Add(new Shot(start + step * i, kind));
        }
        return shots;
    }

    /// <summary>
    /// True when ring slot <paramref name="i"/> is one of the gap's missing bullets. Odd widths are
    /// centred on <paramref name="gapIndex"/>; even widths on the line between slots gapIndex-1 and gapIndex.
    /// </summary>
    public static bool InGap(int i, int gapIndex, int gapWidth, int count)
    {
        int fromGap = Mod(i - gapIndex + gapWidth / 2, count);
        return fromGap < gapWidth;
    }

    /// <summary>The ring slot nearest to an angle.</summary>
    public static int SlotForAngle(float angle, int count) => Mod((int)MathF.Round(angle / MathF.Tau * count), count);

    /// <summary>The gap index that centres a gap of <paramref name="width"/> on an angle (even widths straddle it).</summary>
    public static int GapIndexFacing(float angle, int count, int width)
    {
        float slots = angle / MathF.Tau * count;
        return Mod((int)MathF.Round(width % 2 == 0 ? slots + 0.5f : slots), count);
    }

    /// <summary>Free space between two bullets <paramref name="angle"/> apart at radius <paramref name="r"/> (edge to edge).</summary>
    public static float Clearance(float r, float angle) => 2f * r * MathF.Sin(angle / 2f) - 2f * TearRadius;

    /// <summary>Angle of a ring's gap opening: the gap's missing bullets plus one spacing.</summary>
    public static float GapAngle(int count, int gapWidth) => (gapWidth + 1) * MathF.Tau / count;

    /// <summary>Radius from which a gapless ring lets a body of <paramref name="bodyWidth"/> slip between bullets.</summary>
    public static float PorousRadius(int count, float bodyWidth) =>
        (bodyWidth + 2f * TearRadius) / (2f * MathF.Sin(MathF.PI / count));

    /// <summary>
    /// Walking speed needed to follow a drifting gap: the arc the gap moves (at the radius where the
    /// ring stops being porous, the farthest point that still needs the gap) per burst interval.
    /// </summary>
    public static float GapFollowSpeed(int count, int drift, float interval, float bodyWidth)
    {
        if (drift <= 0) return 0f;
        if (interval <= 0f) return float.PositiveInfinity;
        float r = PorousRadius(count, bodyWidth);
        return r * drift * MathF.Tau / count / interval;
    }

    /// <summary>
    /// The distance from the boss at which a body of <paramref name="bodyWidth"/> fits between two
    /// consecutive bullets of a spiral arm (closer in, the arm is a wall: walk with it or back off).
    /// </summary>
    public static float SpiralFitRadius(float spinDeg, float speed, float interval, float bodyWidth)
    {
        float a = Deg(MathF.Abs(spinDeg)), step = speed * interval, need = bodyWidth + 2f * TearRadius;
        for (float r = 10f; r < 1000f; r += 2f)
        {
            float far = r + step;
            if (MathF.Sqrt(r * r + far * far - 2f * r * far * MathF.Cos(a)) >= need) return r;
        }
        return float.PositiveInfinity;
    }

    /// <summary>Radial distance between two arms of a spiral passing the same spot.</summary>
    public static float SpiralArmSpacing(int arms, float spinDeg, float speed, float interval) =>
        360f / arms / MathF.Max(0.01f, MathF.Abs(spinDeg)) * interval * speed;

    public static float Deg(float degrees) => degrees * MathF.PI / 180f;

    public static int Mod(int a, int n) => ((a % n) + n) % n;
}
