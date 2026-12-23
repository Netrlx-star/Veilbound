using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// Makes the HUD's top corner panels (status panel, minimap) see-through so the room corners under
/// them stay visible (Settings → HUD Corners):
///  - Solid: always opaque
///  - Fade when covered: fades to <see cref="CoveredAlpha"/> while the player, an enemy, an enemy
///    bullet or a pickup is underneath, back to opaque when the area is clear
///  - Always translucent: always at <see cref="AlwaysAlpha"/>
/// Added by Game as a child of the HUD; keeps the HUD script itself untouched.
/// </summary>
public partial class HudCornerFader : Node
{
    public const float CoveredAlpha = 0.32f;
    public const float AlwaysAlpha = 0.6f;
    private const float FadeSpeed = 5f;       // alpha per second
    private const float Margin = 18f;         // things this close to a panel count as under it

    private const float LookEvery = 0.1f;     // seconds; the lists of a look are waste for the memory cleanup

    private static readonly StringName[] Groups = { Systems.Names.Player, Systems.Names.Foes, Systems.Names.FoeShots, Systems.Names.Pickups };
    private readonly List<Control> _panels = new();
    private readonly List<Vector2> _things = new();   // where they were on the screen at the last look
    private float _untilLook;

    /// <summary>Registers the corner panels to manage.</summary>
    public void Track(params Control[] panels)
    {
        foreach (var p in panels) if (p != null) _panels.Add(p);
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // keep the pause menu's view of the HUD consistent
    }

    public override void _Process(double delta)
    {
        var mode = Systems.SettingsManager.Instance?.HudCorners ?? Systems.HudCornerMode.FadeWhenCovered;
        _untilLook -= (float)delta;
        if (mode == Systems.HudCornerMode.FadeWhenCovered && _untilLook <= 0f)
        {
            _untilLook = LookEvery;
            Look();
        }
        foreach (var panel in _panels)
        {
            if (!IsInstanceValid(panel) || !panel.Visible) continue;
            float target = mode switch
            {
                Systems.HudCornerMode.Solid => 1f,
                Systems.HudCornerMode.AlwaysTranslucent => AlwaysAlpha,
                _ => IsCovered(panel.GetGlobalRect().Grow(Margin)) ? CoveredAlpha : 1f
            };
            var m = panel.Modulate;
            m.A = Mathf.MoveToward(m.A, target, FadeSpeed * (float)delta);
            panel.Modulate = m;
        }
    }

    private void Look()
    {
        _things.Clear();
        var tree = GetTree();
        foreach (var group in Groups)
            foreach (Node n in tree.GetNodesInGroup(group))
                if (n is Node2D n2d && n2d.IsVisibleInTree()) _things.Add(n2d.GetGlobalTransformWithCanvas().Origin);
    }

    /// <summary>Is any tracked game object's screen position inside the rect?</summary>
    private bool IsCovered(Rect2 rect)
    {
        foreach (var at in _things) if (rect.HasPoint(at)) return true;
        return false;
    }

    /// <summary>Current opacity of a tracked panel (debug/test helper).</summary>
    public float PanelAlpha(int index) => index >= 0 && index < _panels.Count ? _panels[index].Modulate.A : -1f;
}
