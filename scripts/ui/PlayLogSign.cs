using Godot;

namespace Veilbound.UI;

/// <summary>"Play Log on, player A" in a menu's corner while the log is on, so nobody forgets it.</summary>
public partial class PlayLogSign : Label
{
    public override void _Ready()
    {
        Name = "PlayLogSign";
        Position = new Vector2(30, 14);
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeFontSizeOverride("font_size", 13);
        AddThemeColorOverride("font_color", new Color(1.0f, 0.82f, 0.35f));
        _Process(0);
    }

    public override void _Process(double delta)
    {
        string text = Systems.PlayLog.On ? $"Play Log on, player {Systems.PlayLog.Letter}" : "";
        if (Text != text) Text = text;
    }
}
