using Godot;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Veilbound.Items;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// The Chronicle: every run played on this PC by this account, or by the guest, with filters and a line that sums them up.
/// A click opens a run. Nothing here comes from the server or goes to it.
/// </summary>
public partial class ChronicleModal : Control
{
    private const int PerPage = 20, RelicNeeds = 5;
    private static readonly string[] Results = { "All results", "Won", "Lost", "Given up" };
    private static readonly string[] Kinds = { "All kinds", "Plain", "With burdens", "Daily Rite", "Trial", "Chosen seed" };

    private List<RunRecord> _runs = new(), _shown = new();
    private int _page;
    private OptionButton _hero, _difficulty, _result, _kind;
    private Label _sum, _count, _whose;
    private VBoxContainer _rows;
    private Button _before, _next, _deleteAll, _close;
    private Control _open;

    public event System.Action Closed;

    public override void _Ready()
    {
        Name = "ChronicleModal";
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 7);
        AddChild(Window(root, new Vector2(1180, 690)));

        var title = new Label { Text = "✦ CHRONICLE ✦", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 24);
        title.AddThemeColorOverride("font_color", UiTheme.GoldBright);
        UiFonts.ApplyTitle(title, 1.5f);
        root.AddChild(title);
        root.AddChild(_whose = Text("", 12, UiTheme.TextDim, HorizontalAlignment.Center));

        var filters = Row(root);
        _hero = Choice(filters, "HeroFilter", CharacterCatalog.All.Select(RunRecord.NameOf).Prepend("All heroes"));
        _difficulty = Choice(filters, "DifficultyFilter", System.Enum.GetNames<DifficultyMode>().Prepend("All difficulties"));
        _result = Choice(filters, "ResultFilter", Results);
        _kind = Choice(filters, "KindFilter", Kinds);
        root.AddChild(_sum = Text("", 14, UiTheme.GoldBright, HorizontalAlignment.Center));
        _sum.Name = "Sum";

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        root.AddChild(scroll);
        _rows = new VBoxContainer { Name = "Rows", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 1);
        scroll.AddChild(_rows);

        var bottom = Row(root);
        _before = Push(bottom, "Before", "◀ NEWER", () => Turn(-1));
        _count = Text("", 13, UiTheme.TextDim, HorizontalAlignment.Center);
        _count.Name = "Count";
        _count.CustomMinimumSize = new Vector2(230, 0);
        bottom.AddChild(_count);
        _next = Push(bottom, "Next", "OLDER ▶", () => Turn(1));
        _deleteAll = Push(bottom, "DeleteAll", "DELETE ALL SHOWN", AskAll);
        _close = Push(bottom, "Close", "▸ RETURN", Close);
        FocusKeeper.KeepIn(this);
    }

    public void Open()
    {
        string account = DatabaseManager.Instance?.CurrentUser?.Username;
        _whose.Text = $"{(account == null ? "The guest's runs" : $"The runs of {account}")} on this PC. They are kept here only and go to no server.";
        _runs = RunHistory.Load();
        Filter();
        Visible = true;
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).TweenProperty(this, "modulate:a", 1.0f, 0.18);
        _close.GrabFocus();
    }

    private void Close()
    {
        Shut();
        Visible = false;
        Closed?.Invoke();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsVisibleInTree() || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        if (_open != null) Shut(); else Close();
    }

    // ── What is shown ──

    private void Filter()
    {
        string hero = _hero.Selected > 0 ? CharacterCatalog.All[_hero.Selected - 1].Id : null;
        string difficulty = _difficulty.Selected > 0 ? ((DifficultyMode)(_difficulty.Selected - 1)).ToString() : null;
        _shown = _runs.FindAll(r => (hero == null || r.Hero == hero) && (difficulty == null || r.Difficulty == difficulty)
            && _result.Selected switch { 1 => r.Victory, 2 => !r.Victory && !r.GivenUp, 3 => r.GivenUp, _ => true }
            && _kind.Selected switch
            {
                1 => r.Kind == "standard" && r.Burdens.Count == 0 && r.Path == "",
                2 => r.Burdens.Count > 0,
                3 => r.Kind == "daily",
                4 => r.Kind.StartsWith("trial:"),
                5 => r.Kind == "seeded",
                _ => true
            });
        _sum.Text = Sum(_shown);
        _page = 0;
        Turn(0);
    }

    /// <summary>One line about these runs (newest first).</summary>
    private static string Sum(List<RunRecord> runs)
    {
        if (runs.Count == 0) return "";
        var parts = new List<string> { $"Won {runs.Take(20).Count(r => r.Victory)} of the last {System.Math.Min(20, runs.Count)}" };
        var won = runs.FindAll(r => r.Victory);
        if (won.Count > 0)
        {
            parts.Add($"best time {RunRecord.Time(won.Min(r => r.Seconds))}");
            int row = 0, longest = 0;
            foreach (var r in runs) longest = System.Math.Max(longest, row = r.Victory ? row + 1 : 0);
            parts.Add($"{longest} {(longest == 1 ? "win" : "wins")} in a row");
            var relic = won.SelectMany(r => r.Relics.Distinct()).GroupBy(id => id).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, System.StringComparer.Ordinal).FirstOrDefault();
            if (relic != null && relic.Count() >= RelicNeeds) parts.Add($"most often in a won run: {ItemData.FindById(relic.Key)?.Name ?? relic.Key} ({relic.Count()} of {won.Count})");
        }
        return string.Join("   ·   ", parts);
    }

    private void Turn(int by)
    {
        int pages = System.Math.Max(1, (_shown.Count + PerPage - 1) / PerPage);
        _page = System.Math.Clamp(_page + by, 0, pages - 1);
        foreach (Node n in _rows.GetChildren()) { _rows.RemoveChild(n); n.QueueFree(); }
        for (int i = _page * PerPage; i < System.Math.Min(_shown.Count, (_page + 1) * PerPage); i++) _rows.AddChild(Line(_shown[i]));
        if (_shown.Count == 0) _rows.AddChild(Text(_runs.Count == 0 ? "No run yet. Every run you play is written down here." : "No run like this.", 15, UiTheme.TextDim, HorizontalAlignment.Center));
        _count.Text = $"{_shown.Count} {(_shown.Count == 1 ? "run" : "runs")} · page {_page + 1} of {pages}";
        _before.Disabled = _page == 0;
        _next.Disabled = _page == pages - 1;
        _deleteAll.Disabled = _shown.Count == 0;
    }

    private Button Line(RunRecord r)
    {
        var line = new RunLine { Run = r, Date = Date(r) };
        line.Pressed += () => ShowRun(r);
        return line;
    }

    private static string Date(RunRecord r) => r.EndedAt.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    // ── One run ──

    private void ShowRun(RunRecord r)
    {
        if (_open != null) return;
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(RunPanel.Of(r, $"{Date(r)} · {r.Difficulty} · {RunRecord.Time(r.Seconds)}\n{r.FullResult()}"));
        box.AddChild(Text($"Seed {r.Seed} · dungeon version {r.ContentVersion}", 13, UiTheme.TextDim, HorizontalAlignment.Center));
        var row = Row(box);
        var back = Push(row, "Back", "▸ BACK", Shut);
        Push(row, "Delete", "DELETE", () => AskFirst.Show(_open, "This run is forgotten for good. Scores and achievements stay.", "DELETE", () => Forget(new List<RunRecord> { r })));
        AddChild(_open = Window(box, new Vector2(400, 0)));
        _open.Name = "OneRun";
        FocusKeeper.KeepIn(_open);
        back.GrabFocus();
    }

    private void Shut()
    {
        if (_open == null) return;
        _open.Hide();   // or it would keep the focus
        _open.QueueFree();
        _open = null;
        _close.GrabFocus();
    }

    private void AskAll() => AskFirst.Show(this, $"{(_shown.Count == 1 ? "This run is" : $"These {_shown.Count} runs are")} forgotten for good. Scores and achievements stay.", "DELETE", () => Forget(_shown));

    private void Forget(List<RunRecord> runs)
    {
        RunHistory.Delete(runs.Select(r => r.Id));
        Shut();
        int page = _page;
        _runs = RunHistory.Load();
        Filter();
        Turn(page);
        _close.GrabFocus();
    }

    // ── Pieces ──

    internal static Control Window(Control content, Vector2 size)
    {
        var all = new Control { MouseFilter = MouseFilterEnum.Stop };
        all.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.72f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        all.AddChild(dim);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        all.AddChild(center);
        var panel = new PanelContainer { Name = "Frame", CustomMinimumSize = size };
        panel.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.07f, 0.05f, 0.10f, 0.98f), BorderColor = new Color(0.85f, 0.70f, 0.30f, 0.9f),
            ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 14, ContentMarginBottom = 14
        });
        center.AddChild(panel);
        panel.AddChild(content);
        return all;
    }

    internal static HBoxContainer Row(Container into)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 10);
        into.AddChild(row);
        return row;
    }

    internal static Label Text(string text, int size, Color color, HorizontalAlignment align)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    internal static Button Push(Container row, string name, string text, System.Action go)
    {
        var b = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(150, 34) };
        b.AddThemeFontSizeOverride("font_size", 14);
        b.Pressed += go;
        row.AddChild(b);
        return b;
    }

    private OptionButton Choice(Container row, string name, IEnumerable<string> options)
    {
        var o = new OptionButton { Name = name, CustomMinimumSize = new Vector2(200, 32) };
        o.AddThemeFontSizeOverride("font_size", 14);
        foreach (string text in options) o.AddItem(text);
        o.ItemSelected += _ => Filter();
        row.AddChild(o);
        return o;
    }
}

/// <summary>One run as a line that can be pressed. It draws everything itself: twenty lines of labels and icons would take too long to build at once.</summary>
public partial class RunLine : Button
{
    public RunRecord Run;
    public string Date;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 23);
        TextureFilter = TextureFilterEnum.Nearest;   // the icons
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        int size = Mathf.RoundToInt(13 * UiFonts.TextScale);
        float x = 8, y = Mathf.Round((Size.Y - font.GetHeight(size)) / 2 + font.GetAscent(size));
        void Cell(string text, int width, Color color)
        {
            DrawString(font, new Vector2(x, y), text, HorizontalAlignment.Left, width - 8, size, color);
            x += width;
        }
        Cell(Date, 110, UiTheme.TextDim);
        Cell(Run.BuildName(), 285, Run.HeroDef.TitleColor);
        Cell(Run.Difficulty, 95, DifficultyScaler.GetProfile(System.Enum.TryParse<DifficultyMode>(Run.Difficulty, out var m) ? m : default).AccentColor);
        Cell(Run.Result(), 285, Run.Victory ? UiTheme.GoldBright : UiTheme.Text);
        Cell(RunRecord.Time(Run.Seconds), 64, UiTheme.Text);

        void Icons(string icons, Color color)
        {
            if (string.IsNullOrEmpty(icons)) return;
            DrawString(font, new Vector2(x, y), icons, HorizontalAlignment.Left, -1, size, color);
            x += font.GetStringSize(icons, HorizontalAlignment.Left, -1, size).X + 8;
        }
        Icons(HeroPaths.Find(Run.Path)?.Icon, HeroPaths.Color);
        Icons(BurdenCatalog.Icons(Run.Burdens), new Color(0.95f, 0.45f, 0.40f));

        // The relics as small icons; what doesn't fit is a number
        int fit = (int)(Size.X - x - 30) / 18, left = Run.Relics.Count - fit;
        for (int i = 0; i < System.Math.Min(fit, Run.Relics.Count); i++)
        {
            var relic = ItemData.FindById(Run.Relics[i]);
            var at = new Rect2(x + i * 18, Mathf.Floor(Size.Y / 2 - 8), 16, 16);
            if (ItemIcons.Get(relic?.Name) is { } icon) DrawTextureRect(icon, at, false);
            else DrawCircle(at.GetCenter(), 5, relic?.ItemColor ?? UiTheme.TextDim);
        }
        if (left > 0) DrawString(font, new Vector2(x + fit * 18 + 2, y), $"+{left}", HorizontalAlignment.Left, -1, UiFonts.SmallestText, UiTheme.TextDim);
    }
}
