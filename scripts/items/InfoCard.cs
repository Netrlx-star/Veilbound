using Godot;

namespace Veilbound.Items;

/// <summary>The card over something the hero can choose: a dark panel with a thin gold line, as wide as its text needs but always inside the screen.</summary>
public partial class InfoCard : PanelContainer
{
    private const float CardWidth = 230f;
    private readonly Label _label;

    public InfoCard()
    {
        Name = "AppraisalCard";
        CustomMinimumSize = new Vector2(CardWidth, 0);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        ZIndex = 30;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.08f, 0.15f, 0.95f), BorderColor = new Color(0.85f, 0.70f, 0.25f, 0.90f),
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 5
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(4);
        AddThemeStyleboxOverride("panel", style);

        _label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _label.AddThemeColorOverride("font_color", new Color(1.0f, 0.95f, 0.85f));
        _label.AddThemeFontSizeOverride("font_size", 12);
        AddChild(_label);
    }

    /// <summary>What it says, or "" while it is hidden.</summary>
    public string Text => Visible ? _label.Text : "";

    /// <summary>Above the thing at this place; below it where the screen ends.</summary>
    public void Show(string text, Vector2 at)
    {
        _label.Text = text;
        Visible = true;
        ResetSize();
        float x = Mathf.Clamp(at.X - Size.X / 2f, 8f, 1272f - Size.X) - at.X;
        bool above = at.Y - 58f - Size.Y >= 8f;
        Position = new Vector2(x, above ? -58f - Size.Y : 38f);
    }
}
