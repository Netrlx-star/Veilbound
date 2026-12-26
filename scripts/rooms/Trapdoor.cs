using Godot;

namespace Veilbound.Systems;

/// <summary>
/// A trapdoor leading to the next floor. Appears in the Boss Room
/// after the floor boss is defeated.
/// </summary>
public partial class Trapdoor : Area2D
{
    private bool _activated = false;
    private readonly Rooms.StepOn _step = new();   // nobody falls who stood here when it opened

    public override void _Ready()
    {
        var label = new Label
        {
            Text = DifficultyScaler.CurrentFloor >= 3 ? "▼ GO DEEPER\nthe next portal is behind the next boss" : $"▼ FLOOR {DifficultyScaler.CurrentFloor + 1}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-105, DifficultyScaler.CurrentFloor >= 3 ? -58 : -42),
            Size = new Vector2(210, 18)
        };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new Color(0.75f, 0.72f, 0.86f));
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(label);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_activated) return;
        var hero = Player.PlayerController.Instance;
        if (_step.Takes(hero != null && OverlapsBody(hero), delta)) TriggerDescent(hero);
    }

    private void TriggerDescent(Player.PlayerController player)
    {
        _activated = true;

        var tween = CreateTween();
        tween.Parallel().TweenProperty(player, "scale", Vector2.Zero, 0.4);
        tween.Parallel().TweenProperty(player, "modulate:a", 0.0f, 0.4);

        tween.Chain().TweenCallback(Callable.From(() =>
        {
            GameManager.Instance?.NextFloor();
        }));
    }
}
