using Godot;

namespace Veilbound.Rooms;

/// <summary>
/// Pixel-art stone doorway drawn in code on the world's 2 px texel grid, in the CraftPix dungeon
/// palette: cobble pillars and a lintel with an arched opening and keystone, a dark passage, and
/// either an iron portcullis (rooms sealed during combat) or a banded wooden door (key-locked
/// rooms) that slides up when it opens. Special rooms get an accent rim (boss red, treasure gold...).
///
/// Drawn for the top wall (wall above, room below, origin at the door's centre); other walls rotate
/// it in 90-degree steps, which keeps the pixels exact.
/// </summary>
public partial class DoorArch : Node2D
{
    public enum GateStyle { Portcullis, WoodenDoor }

    private const float U = 2f;            // one art pixel
    private const float HalfGap = 40f;     // Room.DoorWidth / 2
    private const float Pillar = 16f;      // pillar width
    private const float HalfWall = 32f;    // Room.WallThickness / 2
    private const float ArchBottom = -12f; // underside of the lintel
    private const float Travel = 46f;      // how far the gate rises when open

    // CraftPix dungeon palette (sampled from walls_floor.png)
    private static readonly Color Outline = new(0.07f, 0.07f, 0.11f);
    private static readonly Color Dark = new(0.20f, 0.20f, 0.27f);
    private static readonly Color Mid = new(0.28f, 0.28f, 0.36f);
    private static readonly Color Stone = new(0.34f, 0.34f, 0.43f);
    private static readonly Color Light = new(0.41f, 0.40f, 0.52f);
    private static readonly Color Passage = new(0.03f, 0.02f, 0.05f);
    private static readonly Color Iron = new(0.15f, 0.14f, 0.19f);
    private static readonly Color IronLit = new(0.56f, 0.56f, 0.66f);

    // Light spilling from the doorway into the room: tells the door's state at a glance
    private static readonly Color SealedGlow = new(1.0f, 0.28f, 0.22f);
    private static readonly Color OpenGlow = new(1.0f, 0.80f, 0.55f);
    private static readonly Color KeyGlow = new(1.0f, 0.80f, 0.30f);
    private PointLight2D _glow;
    private static readonly Color Wood = new(0.55f, 0.37f, 0.27f);
    private static readonly Color WoodDark = new(0.40f, 0.25f, 0.22f);

    private float _openness;
    private GateStyle _style = GateStyle.Portcullis;
    private Color _accent = new(0, 0, 0, 0);
    private Tween _tween;
    private CollisionShape2D _gate;        // solid while the gate is down: a sealed fight can't be walked out of

    /// <summary>0 = gate fully down, 1 = fully raised. Exported so tweens can animate it.</summary>
    [Export] public float Openness { get => _openness; set { _openness = Mathf.Clamp(value, 0f, 1f); QueueRedraw(); UpdateGlow(); } }

    [Export] public GateStyle Style { get => _style; set { _style = value; QueueRedraw(); UpdateGlow(); } }

    /// <summary>Rim colour for special rooms (transparent = none).</summary>
    [Export] public Color Accent { get => _accent; set { _accent = value; QueueRedraw(); UpdateGlow(); } }

    public override void _Ready()
    {
        _gate = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(HalfGap * 2, HalfWall * 2) },
            Disabled = _openness >= 0.5f
        };
        var body = new StaticBody2D { Name = "Gate", CollisionLayer = 1, CollisionMask = 0 };   // the walls' layer
        body.AddChild(_gate);
        AddChild(body);

        _glow = Systems.RoomLighting.CreateLight(OpenGlow, 95f, 0.55f);
        _glow.Name = "DoorGlow";
        _glow.Position = new Vector2(0, HalfWall + 10); // just inside the room
        AddChild(_glow);
        UpdateGlow();
    }

    /// <summary>Sealed: red. Open: warm torchlight. Key-locked: gold. Special rooms: their accent.</summary>
    private void UpdateGlow()
    {
        if (_glow == null) return;
        bool shut = _openness < 0.5f;
        Color c = _accent.A > 0 ? _accent
            : !shut ? OpenGlow
            : _style == GateStyle.WoodenDoor ? KeyGlow
            : SealedGlow;
        _glow.Color = c;
        _glow.Energy = shut ? 0.5f : 0.6f;
    }

    /// <summary>Rotation for a door in the given wall ("top", "bottom", "left", "right").</summary>
    public static float RotationFor(string direction) => direction switch
    {
        "bottom" => Mathf.Pi,
        "left" => -Mathf.Pi / 2f,
        "right" => Mathf.Pi / 2f,
        _ => 0f
    };

    /// <summary>Raises or lowers the gate, animated unless <paramref name="instant"/>. True if that moves it.</summary>
    public bool SetOpen(bool open, bool instant = false)
    {
        float target = open ? 1f : 0f;
        bool moves = !Mathf.IsEqualApprox(_target, target);
        _target = target;
        _gate?.SetDeferred(CollisionShape2D.PropertyName.Disabled, open);   // often called inside a physics callback
        _tween?.Kill();
        if (instant || !IsInsideTree() || Mathf.IsEqualApprox(_openness, target)) { Openness = target; return moves; }
        _tween = CreateTween();
        _tween.TweenProperty(this, "Openness", target, open ? 0.5 : 0.18)
            .SetTrans(open ? Tween.TransitionType.Quad : Tween.TransitionType.Bounce)
            .SetEase(Tween.EaseType.Out);
        return moves;
    }

    private float _target = -1f;

    public override void _Draw()
    {
        // 1. Dark passage through the wall
        R(-HalfGap, -HalfWall, HalfGap * 2, HalfWall * 2, Passage);

        // 2. The gate, risen by Openness, hidden under the lintel
        float lift = _openness * Travel;
        if (_style == GateStyle.Portcullis) DrawPortcullis(lift); else DrawWoodenDoor(lift);

        // 3. Pillars on both sides of the opening
        DrawPillar(-HalfGap - Pillar);
        DrawPillar(HalfGap);

        // 4. Lintel with a stepped arch and a keystone
        DrawLintel();

        // 5. Accent rim for special rooms
        if (_accent.A > 0)
        {
            var rim = new Color(_accent.R, _accent.G, _accent.B, 0.85f * _accent.A);
            R(-HalfGap, ArchBottom - U, U, HalfWall - ArchBottom + U, rim);
            R(HalfGap - U, ArchBottom - U, U, HalfWall - ArchBottom + U, rim);
            R(-HalfGap + 8, ArchBottom - U, HalfGap * 2 - 16, U, rim);
            R(-4, -HalfWall - 2, 8, 6, _accent);             // keystone gem
            R(-2, -HalfWall, 4, 2, _accent.Lightened(0.5f));
        }
    }

    private void DrawPortcullis(float lift)
    {
        float top = ArchBottom - 2 - lift, bottom = HalfWall - lift;
        // vertical bars with spiked feet
        for (float x = -30; x <= 30; x += 10)
        {
            Bar(x - 2, top, 4, bottom - top);
            R(x - 1, bottom, 2, U, Iron);                   // spike
        }
        // crossbars
        Bar(-HalfGap + 2, top + 10, HalfGap * 2 - 4, 4);
        Bar(-HalfGap + 2, top + 28, HalfGap * 2 - 4, 4);
    }

    private void Bar(float x, float y, float w, float h)
    {
        // clip to the inside of the wall: nothing above the wall's outer edge
        if (y < -HalfWall) { h -= -HalfWall - y; y = -HalfWall; }
        if (h <= 0) return;
        R(x, y, w, h, Iron);
        if (w <= h) R(x, y, U, h, IronLit); else R(x, y, w, U, IronLit);
    }

    private void DrawWoodenDoor(float lift)
    {
        float top = ArchBottom - 2 - lift, bottom = HalfWall - lift;
        float y0 = Mathf.Max(top, -HalfWall), h = bottom - y0;
        if (h <= 0) return;
        R(-HalfGap + 2, y0, HalfGap * 2 - 4, h, Wood);
        for (float x = -HalfGap + 12; x < HalfGap - 4; x += 12) R(x, y0, U, h, WoodDark);   // plank seams
        foreach (float band in new[] { top + 8, top + 30 })                                    // iron bands + studs
        {
            if (band < -HalfWall || band > bottom - 4) continue;
            R(-HalfGap + 2, band, HalfGap * 2 - 4, 4, Iron);
            for (float x = -HalfGap + 8; x < HalfGap - 4; x += 12) R(x, band + 1, U, U, IronLit);
        }
        R(-HalfGap + 2, y0, U, h, WoodDark.Darkened(0.3f));
    }

    private void DrawPillar(float x0)
    {
        float y0 = -HalfWall, h = HalfWall * 2 + 8; // 8 px base standing in the room
        R(x0 - U, y0, Pillar + 2 * U, h + U, Outline);
        R(x0, y0, Pillar, h, Stone);
        // cobble courses: mortar line every 12 px, blocks offset on alternate courses
        int course = 0;
        for (float y = y0 + 10; y < y0 + h; y += 12, course++)
        {
            R(x0, y, Pillar, U, Dark);
            R(x0 + (course % 2 == 0 ? 6 : 10), y - 10, U, 10, Mid);
        }
        R(x0, y0, U, h, Light);                    // lit edge
        R(x0 + Pillar - U, y0, U, h, Mid);         // shaded edge
        R(x0 - U, y0 + h - 4, Pillar + 2 * U, 4, Dark); // base plinth
        R(x0 - U, y0 + h - 4, Pillar + 2 * U, U, Light);
    }

    private void DrawLintel()
    {
        float left = -HalfGap - Pillar, width = (HalfGap + Pillar) * 2;
        R(left - U, -HalfWall - U, width + 2 * U, HalfWall + ArchBottom + 2 * U, Outline);
        R(left, -HalfWall, width, HalfWall + ArchBottom, Stone);
        R(left, -HalfWall, width, U, Light);
        // voussoir joints
        for (float x = left + 14; x < left + width - 4; x += 14) R(x, -HalfWall + U, U, HalfWall + ArchBottom - U, Dark);
        // stepped arch: stone fills the opening's top corners
        float[] steps = { 14, 8, 4, 2 };
        for (int i = 0; i < steps.Length; i++)
        {
            float y = ArchBottom + i * U;
            R(-HalfGap, y, steps[i], U, Stone);
            R(HalfGap - steps[i], y, steps[i], U, Stone);
            R(-HalfGap + steps[i], y, U, U, Outline);
            R(HalfGap - steps[i] - U, y, U, U, Outline);
        }
        R(-HalfGap + steps[0], ArchBottom - U, HalfGap * 2 - 2 * steps[0], U, Outline); // arch underside
        // keystone
        R(-8, -HalfWall - 4, 16, HalfWall + ArchBottom + 6, Outline);
        R(-6, -HalfWall - 2, 12, HalfWall + ArchBottom + 2, Light);
        R(-6, -HalfWall - 2, 12, U, Light.Lightened(0.2f));
        R(4, -HalfWall, U, HalfWall + ArchBottom, Mid);
    }

    private void R(float x, float y, float w, float h, Color c)
    {
        if (w <= 0 || h <= 0) return;
        DrawRect(new Rect2(x, y, w, h), c);
    }
}
