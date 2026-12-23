using Godot;

namespace Veilbound.UI;

/// <summary>Small shared UI animations.</summary>
public static class UiAnim
{
    /// <summary>
    /// Pops a window's main panel in: a slight scale-up (0.94 → 1, springy) around its centre.
    /// Call right after making the window visible (the windows fade themselves in already).
    /// Works while the game is paused.
    /// </summary>
    public static void PopPanel(Control window)
    {
        if (window?.FindChild("*", true, false) == null) return;
        var panel = window.FindChildren("*", "PanelContainer", true, false) is { Count: > 0 } list ? list[0] as Control : null;
        if (panel == null) return;

        var t = panel.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale();
        // Pivot at the centre once the panel has its size (the first open lays it out this frame)
        t.TweenCallback(Callable.From(() => panel.PivotOffset = panel.Size / 2f));
        // Explicit start value: a parent container resets its children's scale when it lays them
        // out (which happens right after the window becomes visible)
        t.TweenProperty(panel, "scale", Vector2.One, 0.18).From(new Vector2(0.94f, 0.94f))
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }
}
