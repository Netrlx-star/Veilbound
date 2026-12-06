using Godot;

namespace Veilbound.Systems;

/// <summary>
/// A trapdoor leading to the next floor. Appears in the Boss Room
/// after the floor boss is defeated.
/// </summary>
public partial class Trapdoor : Area2D
{
    private bool _activated = false;
    private double _armTimer = 0.65; // Prevent accidental trigger before picking up boss relic

    public override void _Ready()
    {
        var label = new Label
        {
            Text = $"▼ FLOOR {DifficultyScaler.CurrentFloor + 1}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-55, -42),
            Size = new Vector2(110, 18)
        };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeColorOverride("font_color", new Color(0.75f, 0.72f, 0.86f));
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(label);

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_activated || _armTimer <= 0.0) return;

        _armTimer -= delta;
        if (_armTimer <= 0.0)
        {
            foreach (var body in GetOverlappingBodies())
            {
                if (body is Player.PlayerController player)
                {
                    TriggerDescent(player);
                    break;
                }
            }
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_activated || _armTimer > 0.0) return;

        if (body is Player.PlayerController player)
        {
            TriggerDescent(player);
        }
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
