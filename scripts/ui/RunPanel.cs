using Godot;
using Veilbound.Items;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>"YOUR RUN": what one run was made of. Beside the end screen, and in the Chronicle for a run opened there.</summary>
public partial class RunPanel : VBoxContainer
{
    private const int TextWidth = 316;
    private Label _relicName;

    public static RunPanel Of(RunRecord run, string heading = "— YOUR RUN —")
    {
        var p = new RunPanel { Name = "RunPanel" };
        p.AddThemeConstantOverride("separation", 5);
        p.Build(run, heading);
        return p;
    }

    private void Build(RunRecord run, string heading)
    {
        Line(heading, 13, UiTheme.TextDim, "Heading");
        Line(run.BuildName(), 19, UiTheme.GoldBright, "BuildName");
        Relics(run);

        var biggest = run.Biggest();
        if (biggest.Count > 0) Head("WHERE THE DAMAGE CAME FROM");
        foreach (var (source, share) in biggest)
        {
            Line(run.NameOf(source), 13, UiTheme.Text, "Source" + source, HorizontalAlignment.Left);
            AddChild(new ProgressStrip { Ratio = share, Caption = $"{share * 100f:0}%" });
        }
        if (run.Attack != "")
        {
            Head("ONE ATTACK, BARE > WITH EVERYTHING");
            Line(run.Attack, 13, UiTheme.Text, "Attack");
        }
        var health = run.HealthLines();
        if (health.Count == 0) return;
        Head("HEALTH");
        Line(string.Join("\n", health), 13, UiTheme.Text, "Health");
    }

    private void Relics(RunRecord run)
    {
        if (run.Relics.Count == 0) { Line("No relics", 13, UiTheme.TextDim, "RelicName"); return; }
        AddChild(Icons(run, 32, name => _relicName.Text = name ?? Count(run)));
        _relicName = Line(Count(run), 13, UiTheme.TextDim, "RelicName");
    }

    private static string Count(RunRecord run) => run.Relics.Count == 1 ? "1 relic" : $"{run.Relics.Count} relics, in the order you took them";

    /// <summary>The relics in the order they were taken. With <paramref name="named"/> they can be pointed at: it gets the name, and null when none is.</summary>
    public static Control Icons(RunRecord run, int pixels, System.Action<string> named = null)
    {
        var row = new HFlowContainer { Name = "Relics", Alignment = FlowContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("h_separation", 3);
        row.AddThemeConstantOverride("v_separation", 3);
        foreach (string id in run.Relics)
        {
            var relic = ItemData.FindById(id);
            var icon = new TextureRect { Name = id, MouseFilter = named == null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop };
            ItemIcons.Show(icon, ItemIcons.Get(relic?.Name) ?? PlaceholderSprite.CreateCircleTexture(7, relic?.ItemColor ?? UiTheme.TextDim), pixels);
            row.AddChild(icon);
            if (named == null) continue;
            string name = relic?.Name ?? id;
            icon.FocusMode = FocusModeEnum.All;
            foreach (var (on, off) in new[] { (Control.SignalName.MouseEntered, Control.SignalName.MouseExited), (Control.SignalName.FocusEntered, Control.SignalName.FocusExited) })
            {
                icon.Connect(on, Callable.From(() => { icon.Modulate = new Color(1.5f, 1.4f, 1.1f); named(name); }));
                icon.Connect(off, Callable.From(() => { icon.Modulate = Colors.White; named(null); }));
            }
        }
        return row;
    }

    private void Head(string text) => Line(text, 12, UiTheme.TextDim, "Head");

    private Label Line(string text, int size, Color color, string name, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var l = new Label { Name = name, Text = text, HorizontalAlignment = align, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(TextWidth, 0) };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        AddChild(l);
        return l;
    }

    /// <summary>A frame like the end screen's own, in its colour.</summary>
    public static PanelContainer Framed(RunPanel content, Color border)
    {
        var frame = new PanelContainer { Name = "RunFrame", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.08f, 0.06f, 0.12f, 0.96f), BorderColor = border,
            ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 18, ContentMarginBottom = 18
        });
        frame.AddChild(content);
        return frame;
    }
}
