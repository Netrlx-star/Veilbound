using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

public enum SparkShape { Line, Chip, Dust, Smoke, Element, Round, Streak, Fork, Star, Disc, Ring }

/// <summary>One short-lived piece. It flies `Way` (a full path) while it lives; `Size` is a radius or half a length.</summary>
public struct Spark
{
    public SparkShape Shape;
    public Vector2 At, Way;
    public float Angle, Size, Life, Age;
    public Color Color;
    public HeroElement Element;
    /// <summary>The frame it was made in: it doesn't age before that frame is on screen, so two frames are two frames.</summary>
    public ulong Born;
}

/// <summary>
/// Every short piece of the fight as plain data, drawn in one go instead of a node for each effect. Lies under enemy
/// bullets (z 10) and boss warnings (z 14 and up). When it is full the oldest pieces go first.
/// </summary>
public partial class SparkLayer : Node2D
{
    public const int Max = 200;
    /// <summary>Nothing bright may last longer than this.</summary>
    public const float BrightLife = 0.28f;

    private readonly List<Spark> _sparks = new();
    private bool _drawn;

    public int Count => _sparks.Count;
    public int Bright => _sparks.Count(s => s.Shape != SparkShape.Smoke);
    public Vector2 First => _sparks.Count > 0 ? _sparks[0].At : Vector2.Zero;
    public int Of(SparkShape shape) => _sparks.Count(s => s.Shape == shape);

    /// <summary>For dust: under the figures and lit like the floor.</summary>
    public bool Ground { get; init; }

    public override void _Ready()
    {
        if (Ground) { ZIndex = -1; return; }
        ZIndex = 6;
        Material = RoomLighting.Unlit;
    }

    public void Add(Spark spark)
    {
        int max = GraphicsQuality.Low ? Max / 2 : Max;
        if (_sparks.Count >= max) _sparks.RemoveRange(0, _sparks.Count - max + 1);
        spark.Born = Engine.GetProcessFrames();
        _sparks.Add(spark);
        QueueRedraw();   // seen in the frame it happens
    }

    public void Clear() => _sparks.Clear();

    public override void _Process(double delta)
    {
        if (_sparks.Count == 0 && !_drawn) return;
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            if (s.Born == Engine.GetProcessFrames()) continue;
            s.Age += (float)delta;
            if (s.Age >= s.Life) _sparks.RemoveAt(i);
            else _sparks[i] = s;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        _drawn = _sparks.Count > 0;
        foreach (var s in _sparks) if (s.Shape == SparkShape.Smoke) DrawSpark(s);
        foreach (var s in _sparks) if (s.Shape != SparkShape.Smoke) DrawSpark(s);
    }

    private void DrawSpark(in Spark s)
    {
        float k = s.Age / s.Life, outward = 1f - (1f - k) * (1f - k), size = s.Size * (1f - 0.5f * k);
        Vector2 at = s.At + s.Way * outward, d = Vector2.FromAngle(s.Angle), n = d.Orthogonal();
        Color fading = s.Color with { A = s.Color.A * (1f - k) };
        switch (s.Shape)
        {
            case SparkShape.Line: DrawLine(at - d * size, at + d * size, fading, 1.6f); break;
            case SparkShape.Chip: Quad(at - d * size, at + n * size * 0.7f, at + d * size * 0.8f, at - n * size * 0.6f, fading); break;
            case SparkShape.Dust: Quad(at - d * size, at + n * size, at + d * size, at - n * size, fading); break;
            case SparkShape.Smoke: Puff(at, s.Size * (0.7f + 0.6f * outward), fading); break;
            case SparkShape.Element: Player.ElementArt.Piece(this, s.Element, at, s.Angle, size, 1f - k); break;
            // Contact shapes and the bomb's disc stand at full strength for their two frames
            case SparkShape.Round: DrawCircle(at, s.Size, s.Color); break;
            case SparkShape.Disc: DrawCircle(at, s.Size, s.Color); break;
            case SparkShape.Streak: Quad(at - d * s.Size, at + n * s.Size * 0.11f, at + d * s.Size, at - n * s.Size * 0.11f, s.Color); break;
            case SparkShape.Star:
                Quad(at - d * size, at + n * size * 0.22f, at + d * size, at - n * size * 0.22f, s.Color);
                Quad(at - n * size, at + d * size * 0.22f, at + n * size, at - d * size * 0.22f, s.Color);
                break;
            case SparkShape.Fork:
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 arm = d.Rotated(i * 0.6f), knee = at + arm * s.Size * 0.5f + arm.Orthogonal() * s.Size * 0.18f * (i == 0 ? 1f : i);
                    DrawLine(at, knee, s.Color, 2f);
                    DrawLine(knee, at + arm * s.Size, s.Color, 1.5f);
                }
                break;
            case SparkShape.Ring: DrawArc(at, s.Size * (0.6f + 0.4f * outward), 0f, Mathf.Tau, 40, fading, 8f * (1f - k) + 1.5f); break;
        }
    }

    // One picture for all puffs: the engine draws them together, while each circle would be a draw call of its own
    private static ImageTexture _puff;
    private void Puff(Vector2 at, float radius, Color colour)
    {
        PreparePuff();
        DrawTextureRect(_puff, new Rect2(at - Vector2.One * radius, Vector2.One * radius * 2f), false, colour);
    }

    public static void PreparePuff()
    {
        if (_puff == null)
        {
            const int n = 64;
            var image = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    image.SetPixel(x, y, new Color(1f, 1f, 1f, new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).Length() <= n / 2f ? 1f : 0f));
            _puff = ImageTexture.CreateFromImage(image);
        }
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col) =>
        DrawPrimitive(new[] { a, b, c, d }, new[] { col, col, col, col }, System.Array.Empty<Vector2>());
}

/// <summary>Dark marks on the floor: scorch and crumbs. They lie under everything and never look like something to dodge.</summary>
public partial class FloorRemains : Node2D
{
    public const int Max = 24;
    private const float Stay = 12f, FadeTime = 1.5f;

    private readonly List<(Vector2 at, float size, float angle, bool scorch, float born)> _marks = new();
    private float _clock;

    public int Count => _marks.Count;

    public override void _Ready() => ZIndex = -4;   // over the floor and its cracks, under all that stands on it

    public void Add(Vector2 at, float size, float angle, bool scorch)
    {
        if (GraphicsQuality.FewerPieces) return;
        if (_marks.Count >= Max) _marks.RemoveAt(0);
        _marks.Add((at, size, angle, scorch, _clock));
        QueueRedraw();
    }

    public void Clear() { _marks.Clear(); QueueRedraw(); }

    public override void _Process(double delta)
    {
        if (_marks.Count == 0) return;
        _clock += (float)delta;
        if (_marks[0].born + Stay > _clock) return;   // the oldest is first: nothing fades yet
        _marks.RemoveAll(m => _clock - m.born > Stay + FadeTime);
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var m in _marks)
        {
            float a = 1f - Mathf.Clamp((_clock - m.born - Stay) / FadeTime, 0f, 1f);
            if (!m.scorch)
            {
                Vector2 d = Vector2.FromAngle(m.angle) * m.size, n = d.Orthogonal() * 0.7f;
                DrawColoredPolygon(new[] { m.at - d, m.at + n, m.at + d * 0.8f, m.at - n }, new Color(0.10f, 0.09f, 0.10f, 0.75f * a));
                continue;
            }
            // A ragged blot: a few overlapping flat circles
            var soot = new Color(0.05f, 0.04f, 0.05f, 0.28f * a);
            DrawCircle(m.at, m.size * 0.62f, soot);
            for (int i = 0; i < 7; i++)
            {
                float way = m.angle + i * Mathf.Tau / 7f;
                DrawCircle(m.at + Vector2.FromAngle(way) * m.size * 0.5f, m.size * (0.30f + 0.14f * Mathf.Sin(way * 3f + m.angle)), soot);
            }
        }
    }
}
