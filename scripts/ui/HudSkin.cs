using Godot;

namespace Veilbound.UI;

/// <summary>
/// Visual polish for the in-run HUD, applied once by Game after the HUD is built (so HUD.cs keeps
/// its logic only): bigger outlined counters, and the floor name and room count set on a gothic
/// plate instead of floating over the game. Hearts (HudArt), the minimap frame (Minimap) and the
/// stats drawer (game theme) are styled at their source.
/// </summary>
public static class HudSkin
{
    private static readonly Color OutlineInk = new(0.03f, 0.02f, 0.05f, 0.95f);

    /// <summary>Whether the hearts beat as an alarm: at most a third of the maximum (but at least 1), never at full health.</summary>
    public static bool IsLowHealth(int health, int max) => health > 0 && health < max && health <= Mathf.Max(1, max / 3);

    /// <summary>
    /// Whether the next hits could kill: edge of the screen, music and heartbeat follow it. Never while a Ward is left. Beside
    /// the rule of the hearts, the Tithe Warden is in danger without coins, which take the hits for them.
    /// </summary>
    public static bool InDanger(Player.PlayerController hero)
    {
        if (hero == null || !GodotObject.IsInstanceValid(hero)) return false;
        var s = hero.Stats;
        if (s.CurrentHealth <= 0 || s.Wards > 0) return false;
        return hero.Hero?.CoinsAsHealth == true ? s.Coins <= 0 : IsLowHealth(s.CurrentHealth, s.MaxHealth);
    }

    public static void Apply(Node hud)
    {
        if (hud == null) return;

        // Coin / bomb / key counts: larger, outlined so they read over any floor (or a faded panel)
        foreach (var name in new[] { "CoinLabel", "BombLabel", "KeyLabel" })
            if (hud.FindChild(name, true, false) is Label l)
            {
                l.AddThemeFontSizeOverride("font_size", 16);
                Outline(l, 4);
            }

        // What the hero owes the Broker, right of the coins
        if (hud.FindChild("CoinLabel", true, false) is Label coins)
        {
            var debt = new DebtDisplay { Name = "DebtDisplay", Visible = false };
            debt.AddThemeFontSizeOverride("font_size", 16);
            debt.AddThemeColorOverride("font_color", Items.ShopTab.TabColor);
            Outline(debt, 4);
            coins.GetParent().AddChild(debt);
        }

        // Lightless Descent (Trial): no minimap
        if (Systems.GameManager.Instance?.TrialIs("lightless_descent") == true && hud.FindChild("Minimap", true, false) is CanvasItem mini)
            mini.Visible = false;

        // The banner of a found item is small and closes at any key
        ItemBannerCloser.Attach(hud);

        // Boss bar: phase ticks, the Veil Break meter and phase-driven colour for spine bosses
        BossBarOverlay.Attach(hud);

        // Hitting back, bombs and cracked walls, recharging; and what the gold flash means, for blade heroes
        GuideHints.Attach(hud);
        ParryHint.Attach(hud);

        // Wards (shields that absorb a hit) sit right after the hearts
        if (hud.FindChild("HeartsContainer", true, false) is Control hearts && hearts.GetParent() is Control heartRow)
        {
            var wards = new WardDisplay { Name = "WardDisplay" };
            heartRow.AddChild(wards);
            heartRow.MoveChild(wards, hearts.GetIndex() + 1);
        }

        // Trinket and Omen slots right under the active item
        if (hud.FindChild("ActiveItemContainer", true, false) is Control active && active.GetParent() is Control activeParent)
        {
            var slots = new SlotDisplay { Name = "SlotDisplay" };
            activeParent.AddChild(slots);
            activeParent.MoveChild(slots, active.GetIndex() + 1);
        }

        // Stats drawer: its lines wrap, so the panel keeps its 205 px design width and slides fully
        // off-screen when closed (a long controls line used to widen it and leave a strip showing)
        if (hud.FindChild("DrawerPanel", true, false) is Control drawer)
            foreach (var node in drawer.FindChildren("*", "Label", true, false))
                if (node is Label l) l.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        // The controls guide names the map key that is really bound. HUD rewrites this line whenever the
        // drawer or the settings change, so it is corrected each time the label is drawn anew (deferred: a change
        // made while it is being drawn would not be painted).
        if (hud.FindChild("BombGuideLabel", true, false) is Label guide)
            guide.Draw += () =>
            {
                if (guide.Text.Contains("[TAB]"))
                    guide.SetDeferred(Label.PropertyName.Text, guide.Text.Replace("[TAB]", Systems.SettingsManager.Instance?.GetActionKeyName("toggle_map") ?? "M"));
            };

        // Floor name + room count on a plate
        if (hud.FindChild("InfoContainer", true, false) is Control info && info.GetParent() is Control row)
        {
            int index = info.GetIndex();
            var plate = new PanelContainer
            {
                Name = "FloorPlate",
                SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            plate.AddThemeStyleboxOverride("panel", new GothicStyleBox
            {
                BgColor = new Color(0.06f, 0.04f, 0.09f, 0.82f),
                BorderColor = new Color(0.40f, 0.34f, 0.52f, 0.85f),
                Ornate = false,
                ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 5
            });
            row.RemoveChild(info);
            plate.AddChild(info);
            row.AddChild(plate);
            row.MoveChild(plate, index);

            foreach (var name in new[] { "FloorLabel", "RoomsLabel" })
                if (info.FindChild(name, true, false) is Label l) Outline(l, 4);
        }
    }

    internal static void Outline(Label label, int size)
    {
        label.AddThemeConstantOverride("outline_size", size);
        label.AddThemeColorOverride("font_outline_color", OutlineInk);
    }
}
