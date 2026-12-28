using Godot;

namespace Veilbound.UI;

/// <summary>
/// Game-wide UI feedback: every button, check box and option button plays a soft tick when the
/// mouse moves over it and a click when pressed. Hooked once on the scene tree (GameManager), so
/// buttons created later (in code or scenes) get it too. Flat buttons (invisible click areas)
/// stay silent.
/// </summary>
public static class UiFeedback
{
    private const string Hooked = "vb_ui_feedback";

    public static void Install(SceneTree tree)
    {
        if (tree == null) return;
        tree.NodeAdded += node =>
        {
            if (node is not BaseButton button || button is Button { Flat: true } || button.HasMeta(Hooked)) return;
            button.SetMeta(Hooked, true);   // a button moved to another place enters the tree again
            button.MouseEntered += () =>
            {
                if (!button.Disabled)
                    Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.UiHover, 0.04f, -10f, 0.06);
            };
            button.Pressed += () =>
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.UiClick, 0.03f, -4f, 0.05);
        };
    }
}
