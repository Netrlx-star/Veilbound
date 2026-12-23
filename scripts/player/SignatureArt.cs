using Godot;
using Veilbound.Systems;
using static Veilbound.Player.ElementArt;

namespace Veilbound.Player;

/// <summary>
/// Draws the signs of the heroes' powers (<see cref="PowerSigns"/>). Each has its own outline, wider than a foe, so it is seen
/// past the white flash of the hit and without colour. In its first frame a sign is almost complete: a hit pause shows that frame.
/// </summary>
public static class SignatureArt
{
    public static void Draw(CanvasItem c, in PowerSign s)
    {
        float k = Mathf.Clamp(s.Age / s.Life, 0f, 1f), outward = 1f - (1f - k) * (1f - k);
        c.DrawSetTransform(s.At);
        switch (s.Kind)
        {
            default:
                switch (s.Element.Shape)
                {
                    case ElementShape.Steel: Cut(c, s, k, outward); break;
                    case ElementShape.Star: Flare(c, s, k, outward); break;
                    case ElementShape.Flame: Blaze(c, s, k, outward); break;
                    case ElementShape.Frost: Spikes(c, s, k); break;
                    case ElementShape.Foxfire: Spiral(c, s, k, outward); break;
                }
                break;
        }
        c.DrawSetTransform(Vector2.Zero);
    }

    /// <summary>The bright middle, as strong as the setting for screen flashes allows.</summary>
    private static Color Bright(HeroElement e) => e.Color.Lerp(e.Core, 0.25f + 0.75f * SettingsManager.FlashStrength);

    private static float Solid(float k) => 1f - k * k;   // stands, then goes

    /// <summary>Rupture: one straight cut along the blow, whose two halves slide apart.</summary>
    private static void Cut(CanvasItem c, in PowerSign s, float k, float outward)
    {
        Vector2 d = Dir(s.Angle), n = d.Orthogonal();
        float half = 40f * s.Size * (0.92f + 0.08f * outward), a = Solid(k);
        Color bright = Bright(s.Element);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 at = n * side * (1f + 8f * outward) * s.Size + d * side * 7f * outward * s.Size;
            Tri(c, at - d * half, at + d * half, at + n * side * 9f * s.Size * (1f - 0.6f * k), Fade(s.Element.Color, a));
            if (GraphicsQuality.Low) continue;
            Tri(c, at - d * half * 0.94f, at + d * half * 0.94f, at + n * side * 4.5f * s.Size * (1f - 0.6f * k), Fade(bright, a));
        }
    }

    /// <summary>Bright Star: four long rays with four short ones between them, and a ring that runs out.</summary>
    private static void Flare(CanvasItem c, in PowerSign s, float k, float outward)
    {
        float a = Solid(k), length = 38f * s.Size * (0.9f + 0.1f * outward), wide = 7f * s.Size * (1f - 0.8f * k);
        Color bright = Bright(s.Element);
        if (!s.Small) c.DrawArc(Vector2.Zero, (16f + 18f * outward) * s.Size, 0f, Mathf.Tau, 28, Fade(s.Element.Color, 0.8f * (1f - k)), 2f);
        for (int i = 0; i < 8; i++)
        {
            bool main = i % 2 == 0;
            if (!main && GraphicsQuality.Low) continue;
            Vector2 d = Dir(i * Mathf.Pi / 4f), n = d.Orthogonal();
            float l = main ? length : length * 0.5f;
            Tri(c, d * l, n * wide, -n * wide, Fade(s.Element.Color, a));
            if (main) Tri(c, d * l * 0.8f, n * wide * 0.5f, -n * wide * 0.5f, Fade(bright, a));
        }
    }

    /// <summary>The fireball's explosion: flames swell out to the ring that burns, smoke curls up from them.</summary>
    private static void Blaze(CanvasItem c, in PowerSign s, float k, float outward)
    {
        float a = Solid(k), r = s.Reach;
        Color bright = Bright(s.Element);
        int smoke = s.Small ? 0 : Detail(6), flames = Detail(s.Small ? 5 : 11);
        for (int i = 0; i < smoke; i++)
        {
            Vector2 at = Dir(i * Mathf.Tau / smoke + 0.4f) * r * 0.62f * outward + new Vector2(Mathf.Sin(k * 5f + i) * 5f, -26f * k);
            c.DrawCircle(at, r * (0.08f + 0.06f * k), Fade(Smoke, 1.6f * k * (1f - k)));
        }
        for (int i = 0; i < flames; i++)
        {
            // Round at the inside, licking outwards
            float turn = i * Mathf.Tau / flames + s.Seed, reach = r * (i % 2 == 0 ? 1f : 0.82f) * (0.72f + 0.28f * outward);
            Vector2 d = Dir(turn), at = d * reach * 0.52f;
            float thick = r * 0.17f * (1f - 0.45f * k), sway = Mathf.Sin(s.Age * 30f + i * 2f) * 7f;
            Flame(c, at, -d, thick, reach * 0.48f, sway, Fade(s.Element.Color, a));
            Flame(c, at, -d, thick * 0.55f, reach * 0.26f, sway * 0.5f, Fade(bright, a));
        }
    }

    /// <summary>Icebreak: spikes of ice around the foe, each with a bright and a dark side. They stand, then break outwards.</summary>
    private static void Spikes(CanvasItem c, in PowerSign s, float k)
    {
        const float breaks = 0.35f;
        float broken = Mathf.Max(0f, (k - breaks) / (1f - breaks)), grown = 0.86f + 0.14f * Mathf.Min(1f, k / 0.15f), a = 1f - broken * broken;
        Color light = Bright(s.Element), dark = s.Element.Color.Darkened(0.35f);
        int spikes = Detail(s.Small ? 5 : 9);
        for (int i = 0; i < spikes; i++)
        {
            Vector2 d = Dir(i * Mathf.Tau / spikes - Mathf.Pi / 2f + 0.12f * (i % 3 - 1)), n = d.Orthogonal() * 6.5f * s.Size;
            float tip = (i % 2 == 0 ? 42f : 31f) * s.Size * grown, foot = 12f * s.Size;
            if (broken <= 0f)
            {
                Tri(c, d * foot + n, d * tip, d * foot, Fade(light, a));
                Tri(c, d * foot - n, d * tip, d * foot, Fade(dark, a));
                continue;
            }
            // The upper half flies off, the lower half falls aside
            float mid = Mathf.Lerp(foot, tip, 0.5f), shrink = 1f - 0.4f * broken;
            Vector2 off = d * 20f * broken * s.Size, aside = off * 0.4f + n * broken;
            Tri(c, off + d * mid + n * 0.5f * shrink, off + d * tip, off + d * mid - n * 0.5f * shrink, Fade(light, a));
            Tri(c, aside + d * foot + n * shrink, aside + d * mid, aside + d * foot - n * shrink, Fade(dark, a));
        }
    }

    /// <summary>Wisp: tongues of foxfire that curl outwards in a spiral.</summary>
    private static void Spiral(CanvasItem c, in PowerSign s, float k, float outward)
    {
        int steps = Detail(8);
        float a = Solid(k), turn = s.Seed + outward * 1.5f;
        int arms = s.Small ? 2 : 3;
        for (int arm = 0; arm < arms; arm++)
        {
            Vector2 last = Vector2.Zero, lastSide = Vector2.Zero;
            for (int i = 0; i <= steps; i++)
            {
                float share = i / (float)steps, angle = turn + arm * Mathf.Tau / arms + share * 2.6f;
                Vector2 d = Dir(angle), at = d * (6f + 32f * share) * s.Size * (0.88f + 0.12f * outward);
                // Thick in the middle, pointed at both ends
                Vector2 side = d * 6.5f * s.Size * Mathf.Sin(Mathf.Pi * (0.12f + 0.88f * share)) * (1f - 0.6f * k);
                if (i > 0)
                {
                    Quad(c, last + lastSide, at + side, at - side, last - lastSide, Fade(s.Element.Color, a));
                    Quad(c, last + lastSide * 0.35f, at + side * 0.35f, at - side * 0.35f, last - lastSide * 0.35f, Fade(s.Element.Core, a));
                }
                (last, lastSide) = (at, side);
            }
        }
    }



}
