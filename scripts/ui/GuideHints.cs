using Godot;
using System.Collections.Generic;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Four hints and no more, each shown at most <see cref="SettingsManager.MaxHints"/> times and never again once done:
/// hit back to regain health, a bomb opens a cracked wall, won rooms recharge the item, and (only once) a boss has a guard. One label, so never two at once,
/// and it gives way to the <see cref="ParryHint"/>. Attached by <see cref="HudSkin"/>.
/// </summary>
public partial class GuideHints : Label
{
    public const float Seconds = 4.5f;
    private const float CrackReach = 260f;

    private readonly HashSet<string> _toldHere = new();   // once a room
    private float _left;
    private string _shown = "";
    private int _rally, _won, _charges;
    private Items.ActiveItemData _waitsForCharge;   // the used item, until it has recharged

    public static void Attach(Node hud)
    {
        var hint = new GuideHints { Name = "GuideHint", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        hint.AddThemeFontSizeOverride("font_size", 16);
        hint.AddThemeColorOverride("font_color", new Color(0.90f, 0.86f, 1.0f));
        HudSkin.Outline(hint, 5);
        hint.AnchorLeft = hint.AnchorRight = 0.5f;
        hint.AnchorTop = hint.AnchorBottom = 1f;
        hint.OffsetTop = hint.OffsetBottom = -88f;
        hint.GrowHorizontal = GrowDirection.Both;
        hint.GrowVertical = GrowDirection.Begin;
        hud.AddChild(hint);
        if (hud.GetNodeOrNull("BossBarContainer") is Node bar) hud.MoveChild(hint, bar.GetIndex() + 1);
    }

    public override void _Ready()
    {
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.SecretRoomRevealed += OnSecret;
        GameEvents.ActiveItemUsed += OnItemUsed;
    }

    public override void _ExitTree()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.SecretRoomRevealed -= OnSecret;
        GameEvents.ActiveItemUsed -= OnItemUsed;
    }

    private void OnRoomEntered(int x, int y, int type) => _toldHere.Clear();
    private void OnSecret() => Done("bomb");
    private void OnItemUsed(Items.ActiveItemData item)
    {
        if (item?.Charge != Items.ChargeKind.Rooms || item.SingleUse) return;
        Tell("recharge", "Clear rooms to recharge your item.");
        _waitsForCharge = item;
        _charges = int.MaxValue;   // read anew when the use has been paid
    }

    public override void _Process(double delta)
    {
        var hero = Player.PlayerController.Instance;
        if (hero == null || !IsInstanceValid(hero) || hero.Stats.CurrentHealth <= 0) { Visible = false; _left = 0f; return; }
        var s = hero.Stats;

        if (s.RallyHealth > _rally) Tell("rally", $"Hit back quickly! {hero.Rally.Needed(hero.Hero?.Attack == AttackStyle.Blade)} hits win half a heart back.");
        else if (s.Tally.Rally > _won) Done("rally");
        _rally = s.RallyHealth;
        _won = s.Tally.Rally;

        if (_waitsForCharge != null && s.HeldActiveItem != _waitsForCharge) _waitsForCharge = null;   // another item comes full: that taught nothing
        if (_waitsForCharge != null)
        {
            if (s.ActiveItemCharges > _charges) { Done("recharge"); _waitsForCharge = null; }
            _charges = s.ActiveItemCharges;
        }

        if (s.Bombs > 0 && !_toldHere.Contains("bomb") && RoomManager.Instance?.CurrentRoom is { IsCleared: true } room)
            foreach (Node n in GetTree().GetNodesInGroup("secret_walls"))
                if (n is Node2D crack && room.IsAncestorOf(crack) && crack.GlobalPosition.DistanceTo(hero.GlobalPosition) < CrackReach)
                {
                    Tell("bomb", $"A bomb opens the cracked wall.  [{SettingsManager.Instance?.GetActionKeyName("place_bomb")}]");
                    break;
                }

        if (Bosses.SpineBoss.Active is { } boss && IsInstanceValid(boss) && boss.GuardStiffness > 0.5f && Tell("guard", "Its guard is up. Strike in the openings."))
            SettingsManager.Instance.SetHintsLeft("guard", 0);

        if (GetParent()?.GetNodeOrNull<CanvasItem>("ParryHint")?.Visible == true) _left = 0f;
        _left -= (float)delta;
        Visible = _left > 0f;
        if (Visible) Modulate = new Color(1, 1, 1, Mathf.Min(1f, _left * 3f));
    }

    private bool Tell(string id, string text)
    {
        var settings = SettingsManager.Instance;
        if (settings == null || BossDuels.Active != null || _left > 0f || settings.HintsLeft(id) <= 0 || _toldHere.Contains(id)) return false;
        if (GetParent()?.GetNodeOrNull<CanvasItem>("ParryHint")?.Visible == true) return false;
        _toldHere.Add(id);
        settings.SetHintsLeft(id, settings.HintsLeft(id) - 1);
        _shown = id;
        Text = text;
        _left = Seconds;
        return true;
    }

    private void Done(string id)
    {
        if (_shown == id) _left = Mathf.Min(_left, 0.3f);
        if (BossDuels.Active == null && SettingsManager.Instance is { } s && s.HintsLeft(id) > 0) s.SetHintsLeft(id, 0);
    }
}
