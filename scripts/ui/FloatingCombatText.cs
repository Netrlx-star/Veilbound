using Godot;
using System;

namespace Veilbound.UI;

/// <summary>What a damage number shows. Its source says so; it is never guessed from a colour.</summary>
public enum NumberKind { Normal, Heavy, Burn, Poison }

/// <summary>
/// A number or a short word that pops up over the fight and drifts away. At most <see cref="Max"/> exist in a scene:
/// one that has faded waits hidden and is used again, and when all are busy the oldest gives way.
/// </summary>
public partial class FloatingCombatText : Node2D
{
    public const int Max = 24;
    private const string Group = "damage_numbers";
    private const float Lifetime = 0.55f;
    // Two dozen bright numbers on one spot can't be read, they only flicker (measured by test_flashes): from the ninth on they get fainter
    private const int CrowdFrom = 8;
    private const float CrowdAlpha = 0.5f;
    private static int _standing;    // numbers in the scene when the last one was taken

    /// <summary>Heavy hits: pale and bigger. Not gold, which means "parry".</summary>
    public static readonly Color HeavyColor = new(1.0f, 0.99f, 0.94f);

    // Its own: the setting that hides numbers must never change what an enemy does
    private static readonly Random _dice = new();
    private static float Roll(float from, float to) => Mathf.Lerp(from, to, _dice.NextSingle());

    private const float SamePlace = 48f;
    private string _word;    // null for numbers and powers
    private Vector2 _from;

    private Label _label;
    private Vector2 _velocity;
    private float _timer;
    private float _strength = 1f;
    private Tween _pop;
    private Color _boost = Colors.White; // cancels the room's dark ambient so numbers stay readable

    /// <summary>What it says (debug/test helper).</summary>
    public string DebugText => _label?.Text ?? "";

    /// <summary>The number of a hit or of a burn or poison tick.</summary>
    public static void Spawn(Node parent, Vector2 worldPos, float amount, NumberKind kind)
    {
        var (text, size, color, pop) = kind switch
        {
            NumberKind.Heavy => ($"{amount:F1}", 17, HeavyColor, 1.35f),
            NumberKind.Poison => ($"{amount:F1} 💧", 12, new Color(0.35f, 0.95f, 0.35f), 1f),
            NumberKind.Burn => ($"{amount:F1} 🔥", 12, new Color(1.0f, 0.58f, 0.18f), 1f),
            _ => ($"{amount:F1}", 12, new Color(1.0f, 0.95f, 0.9f), 1f)
        };
        Take(parent)?.Show(worldPos, text, size, color, pop);
    }

    /// <summary>A power's name with its damage. It rises straight up, so names that come together don't cross.</summary>
    public static void SpawnPower(Node parent, Vector2 worldPos, string text, Color color) =>
        Take(parent)?.Show(worldPos, text, 15, color, 1.35f, steady: true);

    /// <summary>A word. While the same one still stands there it isn't written again: a fast build would only make it flicker.</summary>
    public static void Spawn(Node parent, Vector2 worldPos, string text, Color color, bool big = false)
    {
        if (parent == null) return;
        foreach (Node n in parent.GetTree().GetNodesInGroup(Group))
            if (n is FloatingCombatText { Visible: true } t && t.GetParent() == parent && t._word == text && t._from.DistanceSquaredTo(worldPos) < SamePlace * SamePlace) return;
        if (Take(parent) is not { } shown) return;
        shown.Show(worldPos, text, big ? 15 : 12, color, big ? 1.35f : 1f);
        shown._word = text;
    }

    private static FloatingCombatText Take(Node parent)
    {
        if (parent == null) return null;
        int count = 0;
        FloatingCombatText oldest = null, idle = null;
        foreach (Node n in parent.GetTree().GetNodesInGroup(Group))
        {
            if (n is not FloatingCombatText t || t.GetParent() != parent || t.IsQueuedForDeletion()) continue;
            if (!t.Visible) { idle ??= t; continue; }
            count++;
            if (oldest == null || t._timer > oldest._timer) oldest = t;
        }
        _standing = count;
        if (idle != null) return idle;
        if (count >= Max) return oldest;
        var fresh = new FloatingCombatText { ZIndex = 25 }; // above room obstacles and enemies
        parent.AddChild(fresh);
        return fresh;
    }

    public override void _Ready()
    {
        AddToGroup(Group);
        _label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Position = new Vector2(-50, -12),
            Size = new Vector2(100, 24)
        };
        _label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        _label.AddThemeConstantOverride("shadow_offset_x", 1);
        _label.AddThemeConstantOverride("shadow_offset_y", 1);
        _label.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.02f, 0.06f, 0.95f));
        _label.AddThemeConstantOverride("outline_size", 2);
        AddChild(_label);
    }

    private void Show(Vector2 worldPos, string text, int fontSize, Color color, float pop, bool steady = false)
    {
        GlobalPosition = steady ? worldPos : worldPos + new Vector2(Roll(-8f, 8f), Roll(-6f, 4f));
        _from = worldPos;
        _word = null;
        _timer = 0f;
        _boost = Systems.RoomLighting.EmissiveBoost();
        _strength = steady ? 1f : Mathf.Lerp(1f, CrowdAlpha, Mathf.Clamp((_standing - CrowdFrom) / (float)(Max - CrowdFrom), 0f, 1f));
        Modulate = new Color(_boost, _strength);
        _label.Text = text;
        _label.AddThemeColorOverride("font_color", color);
        _label.AddThemeFontSizeOverride("font_size", fontSize);
        Visible = true;
        SetProcess(true);

        Scale = Vector2.Zero;
        _pop?.Kill();
        _pop = CreateTween();
        _pop.TweenProperty(this, "scale", Vector2.One * pop, 0.12)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

        _velocity = steady ? new Vector2(0f, -60f) : new Vector2(Roll(-35f, 35f), Roll(-110f, -80f)); // an arc upwards
    }

    public override void _Process(double delta)
    {
        _timer += (float)delta;
        GlobalPosition += _velocity * (float)delta;
        _velocity.Y += 120.0f * (float)delta;

        float fade = Mathf.Clamp((_timer - Lifetime * 0.5f) / (Lifetime * 0.5f), 0f, 1f);
        Modulate = new Color(_boost, _strength * (1f - fade));
        if (_timer < Lifetime) return;
        Visible = false;
        SetProcess(false);
    }
}
