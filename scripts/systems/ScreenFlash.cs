using Godot;

namespace Veilbound.Systems;

/// <summary>
/// The one full-screen flash in the game: a single pale pulse for a boss's phase change, Veil Break or
/// death. Never red, never brighter than <see cref="MaxAlpha"/> and never more than two in a second
/// (photosensitivity guidelines allow three), and the "Screen Flashes" setting dims it or turns it off.
/// </summary>
public static class ScreenFlash
{
    public const float MaxAlpha = 0.18f;
    public const ulong MinGapMs = 500;
    private static readonly Color Pale = new(0.90f, 0.93f, 1.0f);
    private static ulong _nextAtMs;

    public static void Pulse(Node caller, float amount = 1f)
    {
        float alpha = MaxAlpha * Mathf.Clamp(amount, 0f, 1f) * SettingsManager.FlashStrength;
        var scene = caller?.GetTree()?.CurrentScene;
        if (scene == null || alpha <= 0f || Time.GetTicksMsec() < _nextAtMs) return;
        _nextAtMs = Time.GetTicksMsec() + MinGapMs;

        var layer = new CanvasLayer { Name = "ScreenFlash", Layer = 6 };   // over the world, under the HUD
        layer.AddToGroup("screen_flash");
        var rect = new ColorRect { Name = "Rect", Color = new Color(Pale, alpha), MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        scene.AddChild(layer);
        var fade = layer.CreateTween().SetIgnoreTimeScale();   // it must not hang on screen during a freeze
        fade.TweenProperty(rect, "color:a", 0f, 0.35);
        fade.TweenCallback(Callable.From(layer.QueueFree));
    }
}
