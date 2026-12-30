using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Real 2D lighting for rooms (Compatibility renderer):
///  - one CanvasModulate on the game world sets a dark ambient colour per area
///  - wall and obstacle rectangles become LightOccluder2Ds (only lights with shadows use them)
///  - torches and the player's lantern are PointLight2Ds using a shared soft radial texture
///  - "emissive" things that must stay readable in the dark (bullets, damage numbers) get their
///    Modulate boosted by the inverse of the ambient, so after darkening they look unlit
/// The HUD and menus live on CanvasLayers and are never affected.
/// </summary>
public static class RoomLighting
{
    private static Texture2D _lightTexture;

    /// <summary>Ambient colour currently applied to the world (white = no darkening).</summary>
    public static Color CurrentAmbient { get; private set; } = Colors.White;

    /// <summary>Ambient tint for a room: darker and coloured per biome, special rooms set their own mood.</summary>
    public static Color GetAmbient(RoomThemeType theme, int roomType, bool cursed = false)
    {
        if (cursed) return new Color(0.46f, 0.30f, 0.38f);
        switch (roomType)
        {
            case 2: return new Color(0.42f, 0.30f, 0.36f);            // boss: blood-red gloom
            case 4: return new Color(0.62f, 0.52f, 0.44f);            // shop: warm lantern light
            case GuestRooms.Type: return new Color(0.38f, 0.54f, 0.56f);   // guest: cold sea-green
            case RoomManager.SecretRoomType: return new Color(0.48f, 0.38f, 0.64f); // secret: violet
        }
        return theme switch
        {
            RoomThemeType.Spaceship => new Color(0.40f, 0.38f, 0.58f),     // Astral Sanctum: starlit violet
            RoomThemeType.DesertTomb => new Color(0.50f, 0.47f, 0.42f),    // Ossuary: bone-grey gloom
            RoomThemeType.SweetDessert => new Color(0.50f, 0.30f, 0.34f),  // Blood Chapel: crimson dusk
            _ => new Color(0.44f, 0.42f, 0.56f)                       // crypt: cold blue-grey
        };
    }

    /// <summary>Remembers the ambient so emissive boosts can be computed (called by Game).</summary>
    public static void SetCurrentAmbient(Color ambient) => CurrentAmbient = ambient;

    /// <summary>
    /// Modulate multiplier that cancels the ambient darkening, e.g. ambient 0.5 -> x2.
    /// Use on bullets, damage numbers and anything else that must stay fully readable.
    /// </summary>
    public static Color EmissiveBoost(float extra = 1.0f)
    {
        var a = CurrentAmbient;
        return new Color(
            extra / Mathf.Max(0.2f, a.R),
            extra / Mathf.Max(0.2f, a.G),
            extra / Mathf.Max(0.2f, a.B),
            1.0f);
    }

    private static CanvasItemMaterial _unlit;
    /// <summary>
    /// Draws an item in its own colours whatever the light: the room's darkness doesn't dim it and lights
    /// don't wash it out. For things whose colour carries a meaning (enemy bullets, boss warnings):
    /// <see cref="EmissiveBoost"/> only cancels the darkness, so near a light every pale colour turns white.
    /// </summary>
    public static CanvasItemMaterial Unlit =>
        _unlit ??= new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };

    /// <summary>Soft white radial falloff shared by every light (tinted per light via Color).</summary>
    public static Texture2D LightTexture
    {
        get
        {
            if (_lightTexture != null) return _lightTexture;
            var gradient = new Gradient
            {
                Offsets = new[] { 0.0f, 0.25f, 0.6f, 1.0f },
                Colors = new[]
                {
                    new Color(1, 1, 1, 1.0f),
                    new Color(1, 1, 1, 0.75f),
                    new Color(1, 1, 1, 0.25f),
                    new Color(1, 1, 1, 0.0f)
                }
            };
            _lightTexture = new GradientTexture2D
            {
                Gradient = gradient,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1.0f, 0.5f),
                Width = 256,
                Height = 256
            };
            return _lightTexture;
        }
    }

    /// <summary>A point light with the shared texture. <paramref name="radius"/> is in world units.</summary>
    public static PointLight2D CreateLight(Color color, float radius, float energy, bool shadows = false)
    {
        var light = new PointLight2D
        {
            Texture = LightTexture,
            TextureScale = radius * 2.0f / 256.0f,
            Color = color,
            Energy = energy,
            ShadowEnabled = shadows
        };
        if (shadows)
        {
            light.ShadowFilter = Light2D.ShadowFilterEnum.Pcf5;
            light.ShadowColor = new Color(0, 0, 0, 0.85f);
            GraphicsQuality.ShadowCaster(light); // no shadows in Low graphics
        }
        return light;
    }

    /// <summary>
    /// Adds a LightOccluder2D matching a rectangle collision shape (walls, rocks, pots).
    /// <paramref name="scale"/> below 1 shrinks it around the centre, so the object's own sprite
    /// isn't swallowed by its shadow.
    /// </summary>
    public static void AddOccluder(CollisionShape2D shape, float scale = 1.0f)
    {
        if (shape?.Shape is not RectangleShape2D rect) return;
        var e = rect.Size / 2.0f * scale;
        var occluder = new LightOccluder2D
        {
            Name = "Occluder",
            Occluder = new OccluderPolygon2D
            {
                Polygon = new[] { new Vector2(-e.X, -e.Y), new Vector2(e.X, -e.Y), new Vector2(e.X, e.Y), new Vector2(-e.X, e.Y) }
            }
        };
        shape.AddChild(occluder);
    }
}
