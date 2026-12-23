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







}
