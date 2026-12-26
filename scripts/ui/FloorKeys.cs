using Godot;
using System.Collections.Generic;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Worn key marks on the floor of the very first room: move, attack, dash, with the keys that are really bound.
/// A mark fades once its key was used and does not come back (Settings can bring them back).
/// </summary>
public partial class FloorKeys : Node2D
{
    private static readonly Color Worn = new(0.82f, 0.76f, 0.94f, 0.55f);
    private readonly Dictionary<string, Control> _marks = new();

    public static bool Wanted => SettingsManager.Instance is { } s && (s.HintsLeft("move") > 0 || s.HintsLeft("attack") > 0 || s.HintsLeft("dash") > 0);

    public override void _Ready()
    {
        Name = "FloorKeys";
        ZIndex = -1;   // on the floor, under everybody
        ZAsRelative = false;
        var sm = SettingsManager.Instance;
        if (sm == null) return;
        Add("move", sm.KeyNames("move_up", "move_left", "move_down", "move_right"), "MOVE", -270f);
        Add("attack", sm.AttackKeys(), "ATTACK", 0f);
        if (GameManager.Instance?.TrialIs("oath_of_steel") != true) Add("dash", sm.DashKeys(), "DASH", 270f);
        GameEvents.PlayerAttacked += OnAttacked;
        GameEvents.PlayerDashed += OnDashed;
    }

    public override void _ExitTree()
    {
        GameEvents.PlayerAttacked -= OnAttacked;
        GameEvents.PlayerDashed -= OnDashed;
    }

    /// <summary>The keys may have been changed in the pause menu.</summary>
    public override void _Notification(int what)
    {
        if (what != NotificationUnpaused || SettingsManager.Instance is not { } sm) return;
        foreach (var (id, mark) in _marks)
            if (mark.GetNodeOrNull<Label>("Keys") is { } keys)
                keys.Text = id switch { "move" => sm.KeyNames("move_up", "move_left", "move_down", "move_right"), "attack" => sm.AttackKeys(), _ => sm.DashKeys() };
    }

    private void Add(string id, string keys, string word, float x)
    {
        if (SettingsManager.Instance.HintsLeft(id) <= 0) return;
        var box = new VBoxContainer { Name = id, Position = new Vector2(x - 130f, 0f), Size = new Vector2(260f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        // Readable away from the lamps too
        var cap = new Label { Material = RoomLighting.Unlit, Name = "Keys", Text = keys, HorizontalAlignment = HorizontalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        cap.AddThemeFontSizeOverride("font_size", 18);
        cap.AddThemeColorOverride("font_color", Worn);
        var edge = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.03f, 0.08f, 0.35f), BorderColor = Worn with { A = 0.45f },
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 3, ContentMarginBottom = 5
        };
        edge.SetBorderWidthAll(2);
        edge.BorderWidthBottom = 4;
        cap.AddThemeStyleboxOverride("normal", edge);
        var what = new Label { Material = RoomLighting.Unlit, Text = word, HorizontalAlignment = HorizontalAlignment.Center };
        what.AddThemeFontSizeOverride("font_size", 13);
        what.AddThemeColorOverride("font_color", Worn);
        box.AddChild(cap);
        box.AddChild(what);
        AddChild(box);
        _marks[id] = box;
    }

    private void OnAttacked(Vector2 _) => Used("attack");
    private void OnDashed(Vector2 _, Vector2 __) => Used("dash");

    public override void _PhysicsProcess(double delta)
    {
        if (_marks.ContainsKey("move") && Player.PlayerController.Instance is { } hero && hero.Velocity.Length() > 40f
            && (Input.IsActionPressed("move_up") || Input.IsActionPressed("move_down") || Input.IsActionPressed("move_left") || Input.IsActionPressed("move_right")))
            Used("move");
    }

    private void Used(string id)
    {
        if (!_marks.Remove(id, out var mark)) return;
        SettingsManager.Instance?.SetHintsLeft(id, 0);
        var fade = CreateTween();
        fade.TweenProperty(mark, "modulate:a", 0f, 0.8);
        fade.TweenCallback(Callable.From(mark.QueueFree));
    }
}
