using Godot;
using Veilbound.Systems;

namespace Veilbound.Player;

/// <summary>
/// Draws the heroes' elements: shots, slashes, Blade Echoes, hunting sparks and small pieces for hits and dashes.
/// Every element has its own silhouette, so heroes can be told apart without colour. Shots point along local +X.
/// Only pictures: nothing here has a hit area.
/// </summary>
public static class ElementArt
{
    internal static readonly Color Smoke = new(0.32f, 0.30f, 0.32f);
    internal static readonly Color Ink = new(0.03f, 0.03f, 0.05f);

    // ── Small helpers (DrawPrimitive: a flat shape draws nothing instead of failing) ──

    internal static void Tri(CanvasItem c, Vector2 a, Vector2 b, Vector2 d, Color col) =>
        c.DrawPrimitive(new[] { a, b, d }, new[] { col, col, col }, System.Array.Empty<Vector2>());

    internal static void Quad(CanvasItem c, Vector2 a, Vector2 b, Vector2 d, Vector2 e, Color col)
    {
        Tri(c, a, b, d, col);
        Tri(c, a, d, e, col);
    }

    internal static Color Fade(Color c, float a) => new(c.R, c.G, c.B, c.A * Mathf.Clamp(a, 0f, 1f));
    internal static Vector2 Dir(float angle) => Vector2.FromAngle(angle);
    /// <summary>A number of decorative pieces.</summary>
    internal static int Detail(int full) => GraphicsQuality.FewerPieces ? Mathf.Max(1, full / 2) : full;
    /// <summary>A number of parts that make up the shape of a power's main sign: only Low graphics draws it coarser.</summary>
    internal static int Parts(int full) => GraphicsQuality.Low ? Mathf.Max(1, full / 2) : full;

    internal static void Star(CanvasItem c, Vector2 at, float r, float spin, Color col, int points = 5)
    {
        for (int i = 0; i < points; i++)
        {
            float a = spin + i * Mathf.Tau / points, half = Mathf.Pi / points;
            Tri(c, at + Dir(a) * r, at + Dir(a + half) * r * 0.42f, at, col);
            Tri(c, at + Dir(a) * r, at + Dir(a - half) * r * 0.42f, at, col);
        }
    }

    /// <summary>A flame: round at the front, licking backwards along -dir.</summary>
    internal static void Flame(CanvasItem c, Vector2 at, Vector2 dir, float r, float length, float sway, Color col)
    {
        Vector2 side = dir.Orthogonal();
        c.DrawCircle(at, r, col);
        Tri(c, at + side * r, at - side * r, at - dir * length + side * sway, col);
    }

    internal static void Bolt(CanvasItem c, Vector2 from, Vector2 to, float jag, float width, Color col, int seed)
    {
        Vector2 n = (to - from).Orthogonal().Normalized(), last = from;
        for (int i = 1; i <= 4; i++)
        {
            float off = i == 4 ? 0f : ((seed + i) % 2 == 0 ? jag : -jag);
            Vector2 p = from.Lerp(to, i / 4f) + n * off;
            c.DrawLine(last, p, col, width);
            last = p;
        }
    }

    /// <summary>A band from one angle to another: thin at its tail, full at its front.</summary>
    private static void Band(CanvasItem c, float from, float to, float inner, float outer, Color col, float tail = 0.25f)
    {
        const int steps = 14;
        for (int i = 0; i < steps; i++)
        {
            float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
            float a0 = Mathf.Lerp(from, to, t0), a1 = Mathf.Lerp(from, to, t1);
            float in0 = Mathf.Lerp(Mathf.Lerp(outer, inner, tail), inner, t0), in1 = Mathf.Lerp(Mathf.Lerp(outer, inner, tail), inner, t1);
            Quad(c, Dir(a0) * in0, Dir(a0) * outer, Dir(a1) * outer, Dir(a1) * in1, Fade(col, 0.35f + 0.65f * t1));
        }
    }

    // ══════════════════════════════════════════════
    //  SHOTS
    // ══════════════════════════════════════════════

    /// <summary>A hero's ordinary shot. `trail` is the status relic's colour, or the element's own.</summary>
    public static void DrawShot(CanvasItem c, HeroElement e, float t, bool star, float size, Color trail)
    {
        float k = size;
        int seed = (int)(t * 24f);
        switch (e.Shape)
        {
            case ElementShape.Star:
                float r = (star ? 12f : 7.5f) * k;
                for (int i = 1; i <= Detail(3); i++) Star(c, new Vector2(-6f - 6f * i, Mathf.Sin(t * 20f + i * 2f) * 2f) * k, (4f - i * 0.8f) * k, i, Fade(trail, 0.75f - i * 0.18f), 4);
                if (star) c.DrawArc(Vector2.Zero, r * 1.15f, 0f, Mathf.Tau, 20, Fade(e.Color, 0.65f), 1.5f);
                Star(c, Vector2.Zero, r, t * 5f, e.Color);
                Star(c, Vector2.Zero, r * 0.58f, t * 5f, e.Core);
                break;

            case ElementShape.Flame:
                for (int i = 1; i <= Detail(3); i++) c.DrawCircle(new Vector2(-12f - 5f * i, Mathf.Sin(t * 13f + i) * 2.5f - i) * k, (3.2f - i * 0.5f) * k, Fade(Smoke, 0.5f - i * 0.12f));
                Flame(c, new Vector2(-3f, 0) * k, Vector2.Right, 4.5f * k, 15f * k, Mathf.Sin(t * 40f) * 3f, Fade(trail, 0.9f));
                Flame(c, Vector2.Zero, Vector2.Right, 5.5f * k, 12f * k, Mathf.Sin(t * 40f) * 2f, e.Color);
                Flame(c, new Vector2(1f, 0), Vector2.Right, 3.4f * k, 9f * k, Mathf.Sin(t * 40f + 1f) * 2f, e.Core);
                break;

            case ElementShape.Foxfire:
                foreach (float side in new[] { -1f, 0f, 1f })
                    Flame(c, new Vector2(-5f, side * 4f) * k, Dir(-side * 0.35f), 2.4f * k, (12f + 3f * Mathf.Sin(t * 30f + side * 2f)) * k, Mathf.Sin(t * 26f + side) * 3f, Fade(trail, 0.9f));
                foreach (float side in new[] { -1f, 0f, 1f })
                    Flame(c, new Vector2(-1f, side * 3f) * k, Dir(-side * 0.35f), 3.6f * k, 10f * k, Mathf.Sin(t * 26f + side) * 2f, e.Color);
                Flame(c, Vector2.Zero, Vector2.Right, 2.6f * k, 8f * k, 0f, e.Core);
                break;

            case ElementShape.Bolt:
                Vector2 tip = new Vector2(10f, 0) * k, back = new Vector2(-13f, 0) * k;
                Bolt(c, back - new Vector2(9f, 0) * k, back, 3f * k, 2.5f * k, Fade(trail, 0.8f), seed + 1);
                Bolt(c, back, tip, 4f * k, 5f * k, Fade(e.Color, 0.8f), seed);
                for (int i = 0; i < Detail(2); i++) Bolt(c, new Vector2(-2f, 0) * k, new Vector2(-9f, (i == 0 ? 9f : -9f)) * k, 1.5f * k, 1.5f * k, Fade(trail, 0.8f), seed + i);
                Bolt(c, back, tip, 4f * k, 2f * k, e.Core, seed);
                break;

            default:   // Spirit, and anything a blade hero's relic fires as a tear: a hollow ring of mist with loose strands
                for (int i = 0; i < Detail(3); i++)
                {
                    float y = (i - 1) * 3.5f;
                    c.DrawLine(new Vector2(-5f, y) * k, new Vector2(-17f + Mathf.Abs(y), y + Mathf.Sin(t * 18f + i * 2f) * 3f) * k, Fade(trail, 0.5f), 2f * k);
                }
                c.DrawCircle(Vector2.Zero, 7.5f * k, Fade(e.Color, 0.28f));
                c.DrawArc(Vector2.Zero, 6f * k, 0f, Mathf.Tau, 18, e.Shape == ElementShape.Shadow ? Ink : e.Color, 3f * k);
                c.DrawArc(Vector2.Zero, 7.5f * k, 0f, Mathf.Tau, 18, Fade(e.Shape == ElementShape.Shadow ? e.Color : e.Core, 0.8f), 1.2f * k);
                break;
        }
    }

    /// <summary>A star of the Hanging Stars Path: ink with a pale rim. It hangs almost still, and shrinks before it goes out.</summary>
    public static void DrawHangingStar(CanvasItem c, float t, bool star, bool hangs, float size, Color trail)
    {
        float r = (star ? 13f : 9.5f) * size, spin = hangs ? t * 0.8f : t * 6f;
        if (!hangs)
            for (int i = 1; i <= Detail(2); i++) Star(c, new Vector2(-7f - 6f * i, 0f), 4.5f - i, i, Fade(trail, 0.55f - i * 0.15f), 4);
        Star(c, Vector2.Zero, r, spin, Rim, 4);
        c.DrawCircle(Vector2.Zero, r * 0.52f, Rim);
        Star(c, Vector2.Zero, r * 0.72f, spin, Night, 4);
        c.DrawCircle(Vector2.Zero, r * 0.38f, Night);
        if (star) c.DrawCircle(Vector2.Zero, r * 0.14f, Rim);
    }
    private static readonly Color Rim = new(0.80f, 0.88f, 0.92f), Night = new(0.05f, 0.07f, 0.16f);

    /// <summary>The Blade Echo: the hero's slash, small and flying.</summary>
    public static void DrawCrescent(CanvasItem c, HeroElement e, float t, Color trail)
    {
        c.DrawArc(new Vector2(-3f, 0), 9f, -1.1f, 1.1f, 12, Fade(trail, 0.45f), 3f);
        if (e.Shape == ElementShape.Shadow)
        {
            c.DrawArc(Vector2.Zero, 9f, -1.3f, 1.3f, 14, e.Color, 5f);
            c.DrawArc(Vector2.Zero, 9f, -1.2f, 1.2f, 14, Ink, 2.5f);
            return;
        }
        c.DrawArc(Vector2.Zero, 9f, -1.25f, 1.25f, 14, e.Color, 3f);
        c.DrawArc(new Vector2(-1f, 0), 9f, -0.9f, 0.9f, 10, e.Shape == ElementShape.Foxfire ? e.Core : Fade(e.Core, 0.9f), 1.2f);
        for (int i = -1; i <= 1; i++) Piece(c, e, Dir(i * 0.8f) * 10f, i * 0.8f + t * 3f, 2.6f, 0.9f);
    }

    // ══════════════════════════════════════════════
    //  SLASHES
    // ══════════════════════════════════════════════

    /// <summary>A sword slash. It fills the arc that hits (drawn to 1.05 of the reach), front first. A status relic adds a rim outside it.</summary>
    public static void DrawSlash(CanvasItem c, HeroElement e, float start, float sweep, float radius, float progress, Color? glow)
    {
        float a = 1f - progress * progress, R = radius;   // solid while it cuts, then gone
        float front = start + sweep * Mathf.Min(1f, progress * 1.5f);
        float At(float share) => Mathf.Lerp(start, front, share);
        switch (e.Shape)
        {
            case ElementShape.Frost:
                Band(c, start, front, R * 0.70f, R * 0.96f, Fade(e.Color, 0.75f * a));
                Band(c, start, front, R * 0.88f, R * 0.96f, Fade(e.Core, a), 1f);
                int shards = Detail(8);
                for (int i = 0; i < shards; i++)
                {
                    float at = At((i + 0.5f) / shards), size = i % 2 == 0 ? 0.30f : 0.20f;
                    Vector2 d = Dir(at), n = d.Orthogonal();
                    Tri(c, d * R * 1.05f, d * R * (1.05f - size) + n * 5f, d * R * (1.05f - size) - n * 5f, Fade(i % 2 == 0 ? e.Core : e.Color, a * 1.4f));
                }
                break;

            case ElementShape.Foxfire:
                int tongues = Detail(9);
                for (int i = 0; i < tongues; i++)
                {
                    float at = At((i + 0.5f) / tongues), lick = 0.72f + 0.30f * Mathf.Abs(Mathf.Sin(i * 1.9f + progress * 9f));
                    Vector2 d = Dir(at), n = d.Orthogonal();
                    Tri(c, d * R * Mathf.Min(1.05f, lick + 0.1f), d * R * 0.62f + n * 8f, d * R * 0.62f - n * 8f, Fade(e.Color, 0.95f * a));
                }
                Band(c, start, front, R * 0.58f, R * 0.74f, Fade(e.Color, 0.85f * a));
                Band(c, start, front, R * 0.63f, R * 0.70f, Fade(e.Core, a), 1f);
                break;

            case ElementShape.Coin:
                Band(c, start, front, R * 0.76f, R * 0.98f, Fade(e.Color, 0.9f * a));
                Band(c, start, front, R * 0.93f, R * 0.98f, Fade(e.Core, a), 1f);
                int slivers = Detail(7);
                for (int i = 0; i < slivers; i++)
                    Piece(c, e, Dir(At((i + 0.5f) / slivers)) * R * (0.50f + 0.09f * (i % 3) + 0.25f * progress), i * 1.3f + progress * 9f, 5f, a * 1.5f);
                break;

            case ElementShape.Shadow:
                Band(c, start, front, R * 0.56f, R * 1.03f, Fade(e.Color, a * 1.5f), 0.45f);
                Band(c, start, front, R * 0.56f + 4f, R * 1.03f - 4f, Fade(Ink, a * 1.8f), 0.35f);
                for (int i = 0; i < Detail(5); i++)
                {
                    Vector2 d = Dir(At((i + 0.5f) / 5f)), n = d.Orthogonal();
                    Tri(c, d * R * 0.62f + n * 4f, d * R * 0.62f - n * 4f, d * R * (0.40f - 0.12f * progress) - n * 9f, Fade(Ink, a * 1.2f));
                }
                break;

            default:   // Steel: the broadest cut, with thin white-hot sparks inside it
                Band(c, start, front, R * 0.52f, R * 1.02f, Fade(e.Color, 0.80f * a));
                Band(c, start, front, R * 0.92f, R * 1.02f, Fade(e.Core, a), 1f);
                for (int i = 0; i < Detail(6); i++)
                {
                    Vector2 d = Dir(At(0.35f + 0.1f * i)), n = d.Orthogonal();
                    Vector2 p = d * R * (0.55f + 0.08f * (i % 4) + 0.12f * progress);
                    c.DrawLine(p, p + (d + n).Normalized() * 8f, Fade(new Color(1f, 0.97f, 0.88f), a * 1.5f), 1.2f);
                }
                break;
        }
        if (glow is { } status) Band(c, start, front, R * 1.02f, R * 1.08f, Fade(status, 0.8f * a), 1f);
    }

    // ══════════════════════════════════════════════
    //  HUNTING SPARKS AND PIECES
    // ══════════════════════════════════════════════

    /// <summary>The Mummer's wisp (much bigger than a shot) or a thrown jade coin.</summary>
    public static void DrawHunter(CanvasItem c, HeroElement e, float t)
    {
        if (e.Shape == ElementShape.Coin)
        {
            c.DrawLine(new Vector2(-5f, 0), new Vector2(-18f, 0), Fade(e.Color, 0.45f), 3f);
            float turn = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(t * 16f));
            Vector2 y = new(0, 7f), x = new(7f * turn, 0);
            Quad(c, -y, x, y, -x, e.Color);
            Quad(c, -y * 0.72f, x * 0.72f, y * 0.72f, -x * 0.72f, e.Core);
            Quad(c, -y * 0.3f, x * 0.3f, y * 0.3f, -x * 0.3f, e.Color);
            return;
        }
        foreach (float side in new[] { -1f, 1f })
            Flame(c, new Vector2(-2f, side * 5f), Dir(-side * 0.3f), 5f, 24f + 5f * Mathf.Sin(t * 24f + side), Mathf.Sin(t * 20f + side) * 5f, Fade(e.Color, 0.6f));
        Flame(c, Vector2.Zero, Vector2.Right, 9f, 30f, Mathf.Sin(t * 22f) * 5f, Fade(e.Color, 0.95f));
        Flame(c, new Vector2(1f, 0), Vector2.Right, 5.5f, 14f, 0f, e.Core);
        c.DrawCircle(new Vector2(3f, -2.2f), 1.3f, Colors.White);
        c.DrawCircle(new Vector2(3f, 2.2f), 1.3f, Colors.White);
    }

    /// <summary>One small piece of the element: hit bursts, dash trails, the ready glow.</summary>
    public static void Piece(CanvasItem c, HeroElement e, Vector2 at, float angle, float size, float alpha)
    {
        Vector2 d = Dir(angle), n = d.Orthogonal();
        Color col = Fade(e.Color, alpha), core = Fade(e.Core, alpha);
        switch (e.Shape)
        {
            case ElementShape.Star: Star(c, at, size * 1.2f, angle, col, 4); Star(c, at, size * 0.55f, angle, core, 4); break;
            case ElementShape.Steel: c.DrawLine(at - d * size * 1.4f, at + d * size * 1.4f, core, 1.4f); break;
            case ElementShape.Flame: Flame(c, at, Vector2.Down, size * 0.6f, size * 2f, 0f, col); Flame(c, at, Vector2.Down, size * 0.3f, size, 0f, core); break;
            case ElementShape.Frost: Tri(c, at + d * size * 1.6f, at + n * size * 0.6f, at - n * size * 0.6f, core); Tri(c, at - d * size, at + n * size * 0.6f, at - n * size * 0.6f, col); break;
            case ElementShape.Foxfire: Flame(c, at, -d, size * 0.7f, size * 2.2f, size * 0.5f, col); c.DrawCircle(at, size * 0.35f, core); break;
            case ElementShape.Bolt: Bolt(c, at - d * size * 1.5f, at + d * size * 1.5f, size * 0.7f, 1.6f, col, (int)(angle * 7f)); break;
            case ElementShape.Coin: Quad(c, at - d * size, at + n * size * 0.3f, at + d * size, at - n * size * 0.3f, col); c.DrawLine(at - d * size * 0.6f, at + d * size * 0.6f, core, 1f); break;
            case ElementShape.Shadow: c.DrawCircle(at, size * 0.95f, col); c.DrawCircle(at, size * 0.6f, Fade(Ink, alpha * 1.4f)); break;
            default: c.DrawArc(at, size * 0.9f, 0f, Mathf.Tau, 12, col, 1.5f); break;
        }
    }
}

/// <summary>A puff of an element: where a hero's hit lands, or behind a dash. Gone within 0.3 s, never lies on the floor.</summary>
public partial class ElementBurst : Node2D
{
    public HeroElement Element;
    public bool Big;
    /// <summary>A dash trail: fewer, slower pieces.</summary>
    public bool Trail;
    /// <summary>One of many victims at once: only two pieces.</summary>
    public bool Few;

    private const float Life = 0.28f;
    private static readonly RandomNumberGenerator _rng = new();   // its own: a picture must never change the run's random numbers
    private float[] _angles, _speeds;
    private float _t;

    /// <summary>How many pieces it is made of (debug/test helper).</summary>
    public int PieceCount => _angles?.Length ?? 0;

    private static int Pieces(bool big, bool trail) => (trail ? 4 : big ? 10 : 6) / (GraphicsQuality.FewerPieces ? 2 : 1);

    public override void _Ready()
    {
        ZIndex = Trail ? -1 : 5;
        Material = RoomLighting.Unlit;
        AddToGroup("element_bursts");
        int n = Few ? 2 : Pieces(Big, Trail);
        _angles = new float[n];
        _speeds = new float[n];
        for (int i = 0; i < n; i++)
        {
            _angles[i] = (i + _rng.RandfRange(-0.35f, 0.35f)) * Mathf.Tau / n;
            _speeds[i] = Trail ? _rng.RandfRange(6f, 14f) : _rng.RandfRange(18f, Big ? 36f : 26f);
        }
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_t >= Life) { QueueFree(); return; }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_angles == null) return;
        float k = _t / Life, outward = 1f - (1f - k) * (1f - k);
        for (int i = 0; i < _angles.Length; i++)
        {
            Vector2 way = Vector2.FromAngle(_angles[i]), at = way * (5f + _speeds[i] * outward);
            float size = (Big ? 4.5f : 3.5f) * (1f - 0.5f * k);
            ElementArt.Piece(this, Element, at, _angles[i], size, 1f - k);
        }
    }
}

/// <summary>Four pieces of the element circling the hero's feet while the next hit sets off the power. They gather from outside.</summary>
public partial class PowerGlow : Node2D
{
    private const float GatherTime = 0.15f;
    private float _t;
    private float _gather;
    private bool _shown;

    public override void _Ready() { ZIndex = 1; Material = RoomLighting.Unlit; AddToGroup("power_glow"); }

    /// <summary>How far the pieces have gathered: 0 outside, 1 at the feet, -1 when hidden (debug/test helper).</summary>
    public float DebugGathered => _shown ? _gather : -1f;

    public override void _Process(double delta)
    {
        bool ready = GetParent<PlayerController>()?.Powers?.Ready == true;
        if (!ready && !_shown) return;
        _gather = ready && !_shown ? 0f : Mathf.Min(1f, _gather + (float)delta / GatherTime);
        _shown = ready;
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_shown || GetParent<PlayerController>()?.Hero?.Element is not { } e) return;
        float far = 1f + 1.4f * (1f - _gather) * (1f - _gather);
        for (int i = 0; i < 4; i++)
        {
            float a = _t * 4f + i * Mathf.Tau / 4f;
            ElementArt.Piece(this, e, new Vector2(Mathf.Cos(a) * 23f, Mathf.Sin(a) * 9f) * far, a, 5f, 1f);
        }
    }
}
