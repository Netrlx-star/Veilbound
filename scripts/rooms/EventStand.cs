using Godot;
using System;
using Veilbound.Items;

namespace Veilbound.Rooms;

/// <summary>
/// One choice in a guest room: a low stone with a sign floating over it and a card that says everything, numbers included. The hero chooses by
/// standing there for a second, never in passing. Whoever stood there when it appeared, or has just chosen, steps off first.
/// </summary>
public partial class EventStand : Node2D
{
    /// <summary>Near enough to choose; near enough to read.</summary>
    public const float Reach = 26f, CardReach = 170f;

    /// <summary>What the card says now, and whether standing here does anything.</summary>
    public Func<(string Text, bool Can)> Offer { get; init; }
    public Action Chosen { get; init; }
    /// <summary>A character of UiGlyphs.</summary>
    public string Sign { get; init; } = "";
    /// <summary>Shows this relic in place of a sign.</summary>
    public ItemData Relic { get; init; }
    public Color Tint { get; init; } = Colors.White;

    public string CardText => _card.Text;
    /// <summary>For tests: what it would say, and whether it can be chosen.</summary>
    public string DebugOffer() => Offer().Text;
    public bool DebugCan() => Offer().Can;

    private readonly InfoCard _card = new();
    private readonly TabRing _ring = new() { Position = new Vector2(0, -4), ZIndex = 5 };
    private StepOn _step = new();
    private Label _sign;
    private float _time;
    private bool _refused;

    public override void _Ready()
    {
        AddToGroup("event_stands");
        AddToGroup("pickups");   // the HUD fades its corners over it
        ZIndex = -1;   // the hero stands on it
        _sign = new Label { Text = Sign, HorizontalAlignment = HorizontalAlignment.Center, Size = new Vector2(60, 30), ZIndex = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        _sign.AddThemeColorOverride("font_color", Tint);
        _sign.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        _sign.AddThemeFontSizeOverride("font_size", 24);
        if (Relic != null)
        {
            var art = ItemIcons.Get(Relic.Name, out float scale);
            _sign.Text = "";
            _sign.AddChild(new Sprite2D { Texture = art ?? Systems.PlaceholderSprite.CreateCircleTexture(9, Relic.ItemColor), Scale = Vector2.One * (art == null ? 1f : scale), Position = new Vector2(30, 14), TextureFilter = TextureFilterEnum.Nearest });
        }
        AddChild(_sign);
        AddChild(_ring);
        AddChild(_card);
    }

    public override void _Draw()
    {
        DrawCircle(new Vector2(0, 7), 17f, new Color(0, 0, 0, 0.35f));
        DrawRect(new Rect2(-14, -6, 28, 14), new Color(0.24f, 0.22f, 0.30f));
        DrawRect(new Rect2(-17, -10, 34, 6), new Color(0.40f, 0.37f, 0.48f));
        DrawArc(new Vector2(0, -3), Reach, 0, Mathf.Tau, 40, Tint with { A = 0.35f }, 1.5f);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _sign.Position = new Vector2(-30, -48f + Mathf.Sin(_time * 3f) * 3f);
        var hero = Hero;
        if (hero == null || !IsNearest(hero)) { _card.Visible = false; return; }
        var (text, can) = Offer();
        _sign.Modulate = can ? Colors.White : new Color(0.62f, 0.62f, 0.68f, 0.8f);
        _card.Show(text, GlobalPosition);
    }

    public override void _PhysicsProcess(double delta)
    {
        var hero = Hero;
        bool here = hero != null && GlobalPosition.DistanceTo(hero.GlobalPosition) <= Reach;
        bool takes = _step.Takes(here, delta), can = takes && Offer().Can;
        if (takes && !can && !_refused) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.NotPossible, 0f, 0f, 0.3);
        _refused = takes && !can;
        _ring.Tick(can, delta);
        if (!_ring.Full) return;
        _ring.Tick(false, 0);
        _step = new StepOn();
        Chosen();
    }

    /// <summary>The hero, unless this stand's room is being left.</summary>
    private Player.PlayerController Hero =>
        Player.PlayerController.Instance is { } hero && IsInstanceValid(hero) && !IsQueuedForDeletion() && Systems.RoomManager.Instance?.CurrentRoom?.IsAncestorOf(this) == true ? hero : null;

    private bool IsNearest(Player.PlayerController hero)
    {
        float mine = GlobalPosition.DistanceSquaredTo(hero.GlobalPosition);
        if (mine > CardReach * CardReach) return false;
        foreach (Node n in GetTree().GetNodesInGroup("event_stands"))
            if (n is EventStand other && other != this && !other.IsQueuedForDeletion())
            {
                float theirs = other.GlobalPosition.DistanceSquaredTo(hero.GlobalPosition);
                if (theirs < mine || theirs == mine && other.GetIndex() < GetIndex()) return false;
            }
        return true;
    }
}
