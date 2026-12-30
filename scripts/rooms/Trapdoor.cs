using Godot;

namespace Veilbound.Systems;

/// <summary>
/// A trapdoor leading to the next floor. Appears in the Boss Room
/// after the floor boss is defeated.
/// </summary>
public partial class Trapdoor : Area2D
{
    /// <summary>The dark way down.</summary>
    public bool Dark { get; set; }
    /// <summary>There is another way beside it, so its sign says which one it is.</summary>
    public bool OneOfTwo { get; set; }
    private static readonly Color DarkTint = new(1.0f, 0.62f, 0.68f);
    private bool _activated = false;
    private readonly Rooms.StepOn _step = new();   // nobody falls who stood here when it opened

    public override void _Ready()
    {
        string text = DifficultyScaler.CurrentFloor >= 3 ? "▼ GO DEEPER\nthe next portal is behind the next boss"
            : $"▼ FLOOR {DifficultyScaler.CurrentFloor + 1}" + (Dark ? ", THE DARK WAY ☾\none more foe in every fight,\none more champion in two.\nWin them all: one of two relics" : OneOfTwo ? "\nthe quiet way" : "");
        if (Dark) GetNode<ColorRect>("OuterFrame").Color = new Color(0.42f, 0.10f, 0.16f);
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-105, -42 - 16 * text.Count("\n")),
            Size = new Vector2(210, 18)
        };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", Dark ? DarkTint : new Color(0.75f, 0.72f, 0.86f));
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
            if (OneOfTwo) GameEvents.RaiseGuestChoice(Dark ? "the dark way" : "the quiet way");
            GameManager.Instance?.Descend(Dark);
        }));
    }
}
