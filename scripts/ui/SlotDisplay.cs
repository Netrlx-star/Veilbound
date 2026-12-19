using Godot;

namespace Veilbound.UI;

/// <summary>
/// Trinket and Omen slots under the active item on the HUD: icon + name, and the Omen key.
/// Each chip hides while its slot is empty. Added by HudSkin.
/// </summary>
public partial class SlotDisplay : VBoxContainer
{
    private string _trinketId = "?", _omenId = "?";
    private HBoxContainer _trinketRow, _omenRow;
    private TextureRect _trinketIcon, _omenIcon;
    private Label _trinketLabel, _omenLabel;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 2);
        (_trinketRow, _trinketIcon, _trinketLabel) = BuildRow();
        (_omenRow, _omenIcon, _omenLabel) = BuildRow();
    }

    private (HBoxContainer, TextureRect, Label) BuildRow()
    {
        var row = new HBoxContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        var icon = new TextureRect { MouseFilter = MouseFilterEnum.Ignore };
        Items.ItemIcons.Show(icon, null, 16);
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.02f, 0.05f, 0.95f));
        row.AddChild(icon);
        row.AddChild(label);
        AddChild(row);
        return (row, icon, label);
    }

    public override void _Process(double delta)
    {
        var s = Player.PlayerController.Instance?.Stats;
        string t = s?.HeldTrinket?.Id ?? "", o = s?.HeldOmen?.Id ?? "";
        if (t == _trinketId && o == _omenId) return;
        _trinketId = t; _omenId = o;

        _trinketRow.Visible = t != "";
        if (s?.HeldTrinket is { } trinket)
        {
            _trinketIcon.Texture = Items.ItemIcons.Get(trinket.Name) ?? Systems.PlaceholderSprite.CreateCircleTexture(6, trinket.ItemColor);
            _trinketLabel.Text = trinket.Name;
            _trinketLabel.AddThemeColorOverride("font_color", trinket.ItemColor.Lightened(0.2f));
        }
        _omenRow.Visible = o != "";
        if (s?.HeldOmen is { } omen)
        {
            string key = Systems.SettingsManager.Instance?.GetActionKeyName("use_omen") ?? "Q";
            _omenIcon.Texture = Items.ItemIcons.Get(omen.Name) ?? Systems.PlaceholderSprite.CreateCircleTexture(6, omen.ItemColor);
            _omenLabel.Text = $"[{key}] {omen.Name}";
            _omenLabel.AddThemeColorOverride("font_color", omen.ItemColor.Lightened(0.2f));
        }
    }
}
