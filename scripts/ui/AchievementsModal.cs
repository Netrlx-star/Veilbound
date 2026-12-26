using Godot;

namespace Veilbound.UI;

/// <summary>
/// Achievements window (main menu): every achievement with its state, what it unlocks, and a
/// progress bar for the ones that take several runs. Built in code like the credits window.
/// </summary>
public partial class AchievementsModal : Control
{
    private static readonly Color Gold = new(1.0f, 0.85f, 0.38f);
    private static readonly Color Text = new(0.86f, 0.83f, 0.93f);
    private static readonly Color Dim = new(0.56f, 0.52f, 0.66f);

    private PanelContainer _panel;
    private ScrollContainer _scroll;
    private VBoxContainer _list;
    private Label _title;

    public override void _Ready()
    {
        Name = "AchievementsModal";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.72f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        _panel = new PanelContainer { CustomMinimumSize = new Vector2(680, 600) };
        _panel.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.07f, 0.05f, 0.10f, 0.97f),
            BorderColor = new Color(0.85f, 0.70f, 0.30f, 0.9f),
            ContentMarginLeft = 26, ContentMarginRight = 26, ContentMarginTop = 18, ContentMarginBottom = 18
        });
        _panel.SetAnchorsPreset(LayoutPreset.Center);
        _panel.OffsetLeft = -340; _panel.OffsetRight = 340;
        _panel.OffsetTop = -300; _panel.OffsetBottom = 300;
        AddChild(_panel);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(root);

        _title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontSizeOverride("font_size", 24);
        _title.AddThemeColorOverride("font_color", Gold);
        UiFonts.ApplyTitle(_title, 1.5f);
        root.AddChild(_title);

        _scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        root.AddChild(_scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        _scroll.AddChild(_list);

        var close = new Button { Text = "▸ RETURN", CustomMinimumSize = new Vector2(220, 38), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        close.AddThemeFontSizeOverride("font_size", 16);
        close.AddThemeStyleboxOverride("normal", Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(0.11f, 0.09f, 0.15f, 0.92f), new Color(0.85f, 0.70f, 0.30f, 0.85f)));
        var hover = Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(0.20f, 0.15f, 0.26f, 0.98f), new Color(1.0f, 0.88f, 0.40f, 1.0f));
        close.AddThemeStyleboxOverride("hover", hover);
        close.AddThemeStyleboxOverride("pressed", hover);
        close.AddThemeStyleboxOverride("focus", hover);
        close.Pressed += Close;
        root.AddChild(close);
    }

    public void Open()
    {
        Rebuild();
        Visible = true;
        UiAnim.PopPanel(this);
        _scroll.ScrollVertical = 0;
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.18);
    }

    public void Close() => Visible = false;

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || !e.IsActionPressed("ui_cancel")) return;
        Close();
        GetViewport().SetInputAsHandled();
    }

    private void Rebuild()
    {
        foreach (Node c in _list.GetChildren()) c.QueueFree();
        var pm = Systems.ProgressionManager.Instance;
        int earned = 0;
        foreach (var a in Systems.AchievementCatalog.All) if (pm?.HasAchievement(a.Id) == true) earned++;
        _title.Text = $"✦ ACHIEVEMENTS ✦  {earned} / {Systems.AchievementCatalog.All.Count}";

        // Earned first, then the closest to done
        var ordered = new System.Collections.Generic.List<Systems.AchievementDef>(Systems.AchievementCatalog.All);
        ordered.Sort((x, y) =>
        {
            bool ex = pm?.HasAchievement(x.Id) == true, ey = pm?.HasAchievement(y.Id) == true;
            if (ex != ey) return ex ? -1 : 1;
            return 0;
        });
        foreach (var a in ordered) _list.AddChild(BuildRow(a, pm));
    }

    public static Control BuildRow(Systems.AchievementDef a, Systems.ProgressionManager pm, bool compact = false)
    {
        bool has = pm?.HasAchievement(a.Id) == true;
        var row = new PanelContainer();
        row.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = has ? new Color(0.16f, 0.12f, 0.08f, 0.85f) : new Color(0.08f, 0.07f, 0.11f, 0.85f),
            BorderColor = has ? new Color(0.85f, 0.70f, 0.30f, 0.8f) : new Color(0.28f, 0.25f, 0.36f, 0.8f),
            BorderWidthLeft = 2, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 5
        });
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 2);
        row.AddChild(box);

        var name = new Label { Text = $"{(has ? "★" : "☆")} {a.Name}   ·   {a.Description}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        name.AddThemeFontSizeOverride("font_size", compact ? 13 : 14);
        name.AddThemeColorOverride("font_color", has ? Gold : Text);
        box.AddChild(name);

        var rewards = new System.Collections.Generic.List<string>();
        foreach (var r in a.Rewards) rewards.Add(Systems.AchievementCatalog.RewardName(r));
        var reward = new Label { Text = a.Brings != null ? $"   Brings: {a.Brings}" : $"   {(has ? "Unlocked" : "Unlocks")}: {string.Join(", ", rewards)}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        reward.AddThemeFontSizeOverride("font_size", 12);
        reward.AddThemeColorOverride("font_color", Dim);
        box.AddChild(reward);

        if (!has && a.ShowsProgress && pm != null)
        {
            var (cur, target) = pm.Progress(a);
            box.AddChild(new ProgressStrip { Ratio = target > 0 ? cur / (float)target : 0f, Caption = $"{cur} / {target}" });
        }
        return row;
    }
}

/// <summary>A thin gold progress bar with a caption.</summary>
public partial class ProgressStrip : Control
{
    public float Ratio;
    public string Caption = "";

    public override void _Ready() { CustomMinimumSize = new Vector2(0, 14); MouseFilter = MouseFilterEnum.Ignore; }

    public override void _Draw()
    {
        float w = Size.X - 70f;
        DrawRect(new Rect2(10, 4, w, 7), new Color(0.04f, 0.03f, 0.06f, 0.95f));
        DrawRect(new Rect2(10, 4, w * Mathf.Clamp(Ratio, 0f, 1f), 7), new Color(0.85f, 0.68f, 0.28f));
        DrawRect(new Rect2(10, 4, w, 7), new Color(0.45f, 0.38f, 0.25f, 0.9f), false, 1f);
        var font = GetThemeDefaultFont();
        DrawString(font, new Vector2(w + 18, 12), Caption, HorizontalAlignment.Left, -1, UiFonts.SmallestText, new Color(0.75f, 0.70f, 0.82f));
    }
}
