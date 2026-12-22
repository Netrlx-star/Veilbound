using Godot;

namespace Veilbound.Player;

/// <summary>
/// Art for special projectiles. The fireball uses the first frames of the Fire Wizard pack's
/// Charge sheet ("fx_fire_charge" in art_manifest.json); without the pack the projectile draws its
/// element's flame instead (never a round orange dot: enemy bullets look like that).
/// </summary>
public static class ProjectileArt
{
    private const int FlightFrames = 5;   // frames 0-4 of the sheet show the fireball in flight
    private const int FrameSize = 64;

    /// <summary>Adds the fireball's pictures and light. Returns false when the art pack isn't there.</summary>
    public static bool AttachFireball(Projectile p)
    {
        var sheet = Systems.ArtLibrary.GetTexture("fx_fire_charge", out _);
        if (sheet != null)
        {
            var frames = new SpriteFrames();
            frames.AddAnimation("fly");
            frames.SetAnimationSpeed("fly", 12);
            frames.SetAnimationLoop("fly", true);
            for (int i = 0; i < FlightFrames; i++)
                frames.AddFrame("fly", new AtlasTexture { Atlas = sheet, Region = new Rect2(i * FrameSize, 0, FrameSize, FrameSize) });
            var anim = new AnimatedSprite2D
            {
                SpriteFrames = frames, Animation = "fly", Scale = new Vector2(0.55f, 0.55f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                // The sheet's fireball flies left-to-right with its core right of centre
                Offset = new Vector2(-10, 0)
            };
            p.AddChild(anim);
            anim.Play("fly");
        }
        // A warm light so the fireball lights the room as it flies
        if (!Systems.GraphicsQuality.Low)
            p.AddChild(Systems.RoomLighting.CreateLight(new Color(1f, 0.6f, 0.25f), 90f, 0.7f, shadows: false));
        return sheet != null;
    }
}

/// <summary>The Pyre Acolyte's charging flame, held at the hand; flares white when full.</summary>
public partial class ChargeOrb : Node2D
{
    private float _ratio, _t;

    public override void _Ready() { ZIndex = 5; Modulate = Systems.RoomLighting.EmissiveBoost(); }

    public void SetRatio(float ratio)
    {
        if (Mathf.IsEqualApprox(ratio, _ratio) && ratio == 0f) return;
        _ratio = ratio;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_ratio > 0f) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_ratio < 0.12f) return;
        bool full = _ratio >= 1f;
        float r = 3f + 6f * _ratio + (full ? Mathf.Sin(_t * 18f) * 1.2f : 0f);
        DrawCircle(Vector2.Zero, r * 1.8f, new Color(1f, 0.45f, 0.1f, 0.22f));
        DrawCircle(Vector2.Zero, r, full ? new Color(1f, 0.95f, 0.75f) : new Color(1f, 0.6f, 0.2f));
        DrawCircle(Vector2.Zero, r * 0.5f, new Color(1f, 1f, 0.9f));
    }
}
