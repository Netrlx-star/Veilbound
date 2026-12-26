using Godot;
using Veilbound.Systems;

namespace Veilbound.Rooms;

/// <summary>
/// Astral Ascension Shrine spawned in Floor 3+ Boss Rooms after the Boss is defeated.
/// Allows the explorer to claim Victory (finishing the 3+ level descent and recording a +2,000 Victory Bonus),
/// while leaving the nearby Trapdoor available for endless deeper exploration.
/// </summary>
public partial class VictoryPortal : Area2D
{
    private readonly int _run = GameManager.Instance?.RunNumber ?? 0;
    /// <summary>After a showcase station: leads back to the stations and ends no run.</summary>
    public bool ToStations { get; init; }
    private bool _activated = false;
    private readonly StepOn _step = new();
    private Sprite2D _haloSprite;
    private float _pulseTimer = 0.0f;

    public override void _Ready()
    {
        CollisionLayer = 64; // doors/portals layer
        CollisionMask = 2;   // player layer
        Monitoring = true;
        Monitorable = true;

        var shape = new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 22.0f }
        };
        AddChild(shape);

        _haloSprite = new Sprite2D
        {
            Texture = PlaceholderSprite.CreateCircleTexture(20, new Color(1.0f, 0.88f, 0.30f, 0.85f)),
            Scale = new Vector2(1.25f, 1.25f)
        };
        AddChild(_haloSprite);

        var innerCore = new Sprite2D
        {
            Texture = PlaceholderSprite.CreateCircleTexture(10, new Color(0.95f, 0.98f, 1.0f, 0.95f))
        };
        AddChild(innerCore);

        var embers = AtmosphereGenerator.CreateEmberParticles(
            Vector2.Zero,
            new Color(1.0f, 0.88f, 0.35f, 0.75f),
            16
        );
        AddChild(embers);

        var label = new Label
        {
            Text = ToStations ? "✦ WELL PLAYED ✦\nback to the stations" : "✦ FINISH THE RUN ✦\nvictory",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-80, -58),
            Size = new Vector2(160, 20)
        };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new Color(1.0f, 0.90f, 0.35f));
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(label);
    }

    public override void _Process(double delta)
    {
        _pulseTimer += (float)delta * 3.2f;
        if (_haloSprite != null)
        {
            float pulse = 1.2f + Mathf.Sin(_pulseTimer) * 0.14f;
            _haloSprite.Scale = new Vector2(pulse, pulse);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_activated) return;
        var hero = Player.PlayerController.Instance;
        if (_step.Takes(hero != null && OverlapsBody(hero), delta)) TriggerVictory(hero);
    }

    private void TriggerVictory(Player.PlayerController player)
    {
        _activated = true;
        player.SetPhysicsProcess(false);

        var tween = CreateTween().SetParallel(true);
        tween.TweenProperty(player, "scale", new Vector2(1.4f, 1.4f), 0.35);
        tween.TweenProperty(player, "modulate", new Color(1.0f, 0.95f, 0.55f, 0.0f), 0.40);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (GameManager.Instance?.RunNumber != _run) return;
            if (ToStations) Showcase.Instance?.Leave();
            else GameManager.Instance.EndRun(victory: true);
        }));
    }
}
