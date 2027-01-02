using Godot;
using Veilbound.Bosses;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Tells a blade hero what the gold flash means, at the first strike that can be parried: once a fight, in at most
/// <see cref="SettingsManager.MaxParryHints"/> fights, and never again after the first parry. Attached by <see cref="HudSkin"/>.
/// </summary>
public partial class ParryHint : Label
{
    public const float Seconds = 4f;
    private static readonly Color Gold = new(1.0f, 0.85f, 0.35f);   // the colour of the flash it talks about

    private SpineBoss _toldAt;
    private float _left;

    public static void Attach(Node hud)
    {
        var hint = new ParryHint { Name = "ParryHint", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        hint.AddThemeFontSizeOverride("font_size", 16);
        hint.AddThemeColorOverride("font_color", Gold);
        HudSkin.Outline(hint, 5);
        // Right above the boss bar, which grows upwards with the Break meter
        hint.AnchorLeft = hint.AnchorRight = 0.5f;
        hint.AnchorTop = hint.AnchorBottom = 1f;
        hint.OffsetTop = hint.OffsetBottom = -88f;
        hint.GrowHorizontal = GrowDirection.Both;
        hint.GrowVertical = GrowDirection.Begin;
        hud.AddChild(hint);
        // Under everything that covers the game: map, game-over screen
        if (hud.GetNodeOrNull("BossBarContainer") is Node bar) hud.MoveChild(hint, bar.GetIndex() + 1);
    }

    public override void _Process(double delta)
    {
        var settings = SettingsManager.Instance;
        var boss = SpineBoss.Active;
        // None in a boss fought again from the menu: it would use one up
        if (settings == null || boss == null || !IsInstanceValid(boss) || boss.Health <= 0 || BossDuels.Active != null) { Visible = false; _left = 0f; return; }

        bool blade = Player.PlayerController.Instance?.Hero?.Attack == AttackStyle.Blade;   // the Sundered changes it with each dash
        if (boss.WasParried)
        {
            _left = 0f;
            if (settings.ParryHintsLeft > 0) settings.SetParryHintsLeft(0);
        }
        else if (blade && settings.ParryHintsLeft > 0 && boss != _toldAt && boss.CanBeParriedNow) Tell(settings, boss);

        _left -= (float)delta;
        Visible = blade && _left > 0f;
        if (Visible) Modulate = new Color(1, 1, 1, Mathf.Min(1f, _left * 3f));
    }

    private void Tell(SettingsManager settings, SpineBoss boss)
    {
        _toldAt = boss;
        _left = Seconds;
        settings.SetParryHintsLeft(settings.ParryHintsLeft - 1);
        Text = Systems.HeroPaths.Has(Systems.HeroPaths.Anvil) ? "Hold your cut and let go when the boss flashes gold to parry!" : "Strike the boss when it flashes gold to parry!";
        Text += $"  [{settings.AttackKeys()}]";
    }
}
