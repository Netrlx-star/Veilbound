using Godot;
using System.Collections.Generic;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// The Reliquary (main menu): spend Soul Ash on sideways options and browse what you've found.
/// Tabs: Vestments (alternate starting kits per hero), Skins (palettes from completion marks or
/// Soul Ash), Codex (every item; seal up to 5 out of the pools, consecrate a locked one), Trials.
/// Nothing here raises damage, health or speed.
/// </summary>
public partial class ReliquaryModal : Control
{
    private static readonly Color Gold = new(1.0f, 0.85f, 0.38f);
    private static readonly Color Text = new(0.86f, 0.83f, 0.93f);
    private static readonly Color Dim = new(0.56f, 0.52f, 0.66f);

    private enum Tab { Vestments, Skins, Codex, Trials }
    private Tab _tab = Tab.Vestments;
    private PlayerClass _hero;
    private string _codexKind = "relic";

    private Label _title, _ash;
    private VBoxContainer _list;
    private ScrollContainer _scroll;
    private HBoxContainer _tabs;

    /// <summary>Raised when a Trial is started from the window (the menu closes it).</summary>
    public event System.Action TrialStarted;

    public override void _Ready()
    {
        Name = "ReliquaryModal";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.72f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(760, 620) };
        panel.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.07f, 0.05f, 0.10f, 0.97f),
            BorderColor = new Color(0.85f, 0.70f, 0.30f, 0.9f),
            ContentMarginLeft = 24, ContentMarginRight = 24, ContentMarginTop = 16, ContentMarginBottom = 16
        });
        panel.SetAnchorsPreset(LayoutPreset.Center);
        panel.OffsetLeft = -380; panel.OffsetRight = 380; panel.OffsetTop = -310; panel.OffsetBottom = 310;
        AddChild(panel);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        panel.AddChild(root);

        _title = new Label { Text = "✦ RELIQUARY ✦", HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontSizeOverride("font_size", 24);
        _title.AddThemeColorOverride("font_color", Gold);
        UiFonts.ApplyTitle(_title, 1.5f);
        root.AddChild(_title);

        _ash = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _ash.AddThemeFontSizeOverride("font_size", 14);
        _ash.AddThemeColorOverride("font_color", new Color(0.85f, 0.80f, 1.0f));
        root.AddChild(_ash);

        _tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _tabs.AddThemeConstantOverride("separation", 6);
        root.AddChild(_tabs);
        foreach (var (tab, label) in new[] { (Tab.Vestments, "VESTMENTS"), (Tab.Skins, "SKINS"), (Tab.Codex, "CODEX & POOL"), (Tab.Trials, "TRIALS") })
        {
            var b = new Button { Text = label, CustomMinimumSize = new Vector2(150, 32) };
            var t = tab;
            b.Pressed += () => { _tab = t; Rebuild(); };
            _tabs.AddChild(b);
        }

        _scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        root.AddChild(_scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        _scroll.AddChild(_list);

        var close = new Button { Text = "▸ RETURN", CustomMinimumSize = new Vector2(220, 36), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        close.Pressed += Close;
        root.AddChild(close);
    }

    public void Open()
    {
        _hero = GameManager.Instance?.SelectedClass ?? PlayerClass.Wanderer;
        Rebuild();
        Visible = true;
        UiAnim.PopPanel(this);
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.18);
    }

    public void Close() => Visible = false;

    /// <summary>Shows the Trials (debug/test helper).</summary>
    public void DebugShowTrials() { _tab = Tab.Trials; Rebuild(); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || !e.IsActionPressed("ui_cancel")) return;
        Close();
        GetViewport().SetInputAsHandled();
    }

    private ProgressionManager PM => ProgressionManager.Instance;

    private void Rebuild()
    {
        foreach (Node c in _list.GetChildren()) c.QueueFree();
        _ash.Text = $"Soul Ash: {PM?.AshBalance ?? 0} ✦   ·   earned by every run, more for deeper floors, bosses, wins and achievements";
        int i = 0;
        foreach (Node n in _tabs.GetChildren())
            if (n is Button b) b.AddThemeColorOverride("font_color", (int)_tab == i++ ? Gold : Dim);
        switch (_tab)
        {
            case Tab.Vestments: BuildVestments(); break;
            case Tab.Skins: BuildSkins(); break;
            case Tab.Codex: BuildCodex(); break;
            case Tab.Trials: BuildTrials(); break;
        }
        _scroll.ScrollVertical = 0;
    }

    // ── Shared row helpers ──

    private HBoxContainer Row(string title, string detail, Color color, Texture2D icon = null, bool dark = false)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.09f, 0.07f, 0.12f, 0.9f), BorderColor = new Color(0.30f, 0.26f, 0.38f, 0.9f),
            BorderWidthLeft = 2, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 5
        });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        panel.AddChild(row);
        if (icon != null || dark)
        {
            var tr = new TextureRect { Modulate = dark ? new Color(0, 0, 0, 0.85f) : Colors.White };
            Items.ItemIcons.Show(tr, icon, 32);
            row.AddChild(tr);
        }
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var t = new Label { Text = title };
        t.AddThemeFontSizeOverride("font_size", 14);
        t.AddThemeColorOverride("font_color", color);
        var d = new Label { Text = detail, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        d.AddThemeFontSizeOverride("font_size", 12);
        d.AddThemeColorOverride("font_color", Dim);
        text.AddChild(t);
        text.AddChild(d);
        row.AddChild(text);
        _list.AddChild(panel);
        return row;
    }

    private void AddButton(HBoxContainer row, string label, System.Action onPress, bool enabled = true)
    {
        var b = new Button { Text = label, Disabled = !enabled, CustomMinimumSize = new Vector2(130, 30), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        b.Pressed += () => { onPress(); Rebuild(); };
        row.AddChild(b);
    }

    private void HeroPicker()
    {
        var hero = CharacterCatalog.Get(_hero);
        var bar = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        var prev = new Button { Text = "◀", CustomMinimumSize = new Vector2(40, 30) };
        var next = new Button { Text = "▶", CustomMinimumSize = new Vector2(40, 30) };
        var name = new Label { Text = hero.Title, CustomMinimumSize = new Vector2(260, 0), HorizontalAlignment = HorizontalAlignment.Center };
        name.AddThemeColorOverride("font_color", hero.TitleColor);
        name.AddThemeFontSizeOverride("font_size", 16);
        prev.Pressed += () => { _hero = Step(-1); Rebuild(); };
        next.Pressed += () => { _hero = Step(1); Rebuild(); };
        bar.AddChild(prev); bar.AddChild(name); bar.AddChild(next);
        _list.AddChild(bar);
    }

    private PlayerClass Step(int dir)
    {
        var all = CharacterCatalog.All;
        int i = 0;
        for (int k = 0; k < all.Count; k++) if (all[k].Class == _hero) i = k;
        return all[((i + dir) % all.Count + all.Count) % all.Count].Class;
    }

    // ── Tabs ──

    private void BuildVestments()
    {
        HeroPicker();
        var hero = CharacterCatalog.Get(_hero);
        if (PM != null && !PM.IsHeroUnlocked(hero)) { Row("🔒 Hero locked", PM.HeroUnlockHint(hero), Dim); return; }
        var list = MetaCatalog.VestmentsFor(hero.Id);
        long chosen = PM?.GetPref("vest_" + hero.Id) ?? 0;
        var std = Row("Standard kit", "The hero's own starting items", chosen == 0 ? Gold : Text);
        AddButton(std, chosen == 0 ? "EQUIPPED" : "EQUIP", () => PM?.SetPref("vest_" + hero.Id, 0), chosen != 0);
        for (int i = 0; i < list.Count; i++)
        {
            var v = list[i];
            int index = i + 1;
            bool owned = PM?.IsBought("vest", v.Id) == true;
            var row = Row(v.Name, v.Description + (owned ? "" : $"   ·   {v.Cost} Soul Ash"), chosen == index && owned ? Gold : Text);
            if (!owned) AddButton(row, $"BUY {v.Cost} ✦", () => PM?.Buy("vest", v.Id, v.Cost), (PM?.AshBalance ?? 0) >= v.Cost);
            else AddButton(row, chosen == index ? "EQUIPPED" : "EQUIP", () => PM?.SetPref("vest_" + hero.Id, index), chosen != index);
        }
        if (HeroPaths.Of(hero.Id) is { } path && PM?.DemoMode != true)
        {
            bool open = PM?.IsPathOpen(hero.Id) == true, on = PM?.SelectedPath(hero.Id) != null;
            var row = Row($"{(open ? path.Icon : "🔒")} PATH · {path.Name}", open ? path.Rule + " Never ranked." : "Win once with this hero", on ? Gold : open ? Text : Dim);
            if (open)
            {
                AddButton(row, "NORMAL", () => PM?.SetPref("path_" + hero.Id, 0), on);
                AddButton(row, path.Name.ToUpperInvariant(), () => PM?.SetPref("path_" + hero.Id, 1), !on);
            }
        }
        var note = new Label { Text = "Vestments are sidegrades: something gained, something given up. Vestments and Paths are not used in the Daily Rite or Trials.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        note.AddThemeFontSizeOverride("font_size", 11);
        note.AddThemeColorOverride("font_color", Dim);
        _list.AddChild(note);
    }

    private void BuildSkins()
    {
        HeroPicker();
        var hero = CharacterCatalog.Get(_hero);
        long chosen = PM?.GetPref("skin_" + hero.Id) ?? 0;
        for (int i = 0; i < MetaCatalog.Skins.Count; i++)
        {
            var s = MetaCatalog.Skins[i];
            int index = i;
            bool available = PM?.IsSkinAvailable(hero.Id, s) == true;
            string how = s.Id == "default" ? "The hero's own colours"
                : s.RequiredMark is { } m ? $"Earned by winning on {m} with this hero"
                : $"{s.Cost} Soul Ash, for every hero";
            var row = Row(s.Name, how, chosen == index && available ? Gold : available ? Text : Dim);
            var swatch = new ColorRect { Color = s.Id == "default" ? hero.TitleColor : s.Tint, CustomMinimumSize = new Vector2(24, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            row.AddChild(swatch);
            row.MoveChild(swatch, 0);
            if (!available && s.Cost > 0) AddButton(row, $"BUY {s.Cost} ✦", () => PM?.Buy("skin", s.Id, s.Cost), (PM?.AshBalance ?? 0) >= s.Cost);
            else AddButton(row, chosen == index ? "EQUIPPED" : available ? "EQUIP" : "🔒 LOCKED", () => PM?.SetPref("skin_" + hero.Id, index), available && chosen != index);
        }
    }

    private void BuildCodex()
    {
        var bar = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        foreach (var (kind, label) in new[] { ("relic", "Relics"), ("active", "Actives"), ("trinket", "Trinkets"), ("omen", "Omens"), ("syn", "Synergies") })
        {
            var b = new Button { Text = label, CustomMinimumSize = new Vector2(110, 28) };
            b.AddThemeColorOverride("font_color", kind == _codexKind ? Gold : Dim);
            var k = kind;
            b.Pressed += () => { _codexKind = k; Rebuild(); };
            bar.AddChild(b);
        }
        _list.AddChild(bar);
        var info = new Label
        {
            Text = $"Sealed items never appear in your runs ({PM?.SealCount() ?? 0}/{MetaCatalog.MaxSeals}). Consecrating unlocks a locked item for {MetaCatalog.ConsecrateCost} Soul Ash.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center
        };
        info.AddThemeFontSizeOverride("font_size", 11);
        info.AddThemeColorOverride("font_color", Dim);
        _list.AddChild(info);

        var entries = new List<(string Id, string Name, string Desc, Color Color, string Extra)>();
        switch (_codexKind)
        {
            case "relic": foreach (var i in Items.ItemData.ItemCatalog) entries.Add((i.Id, i.Name, i.Description, i.ItemColor, i.Quality.ToString())); break;
            case "active": foreach (var a in Items.ActiveItemData.ActiveItemCatalog) entries.Add((a.Id, a.Name, a.Description, a.ItemColor, $"{a.Quality} · {a.ChargeText}")); break;
            case "trinket": foreach (var t in Items.TrinketData.Catalog) entries.Add((t.Id, t.Name, t.Description, t.ItemColor, t.Quality.ToString())); break;
            case "omen": foreach (var o in Items.OmenData.Catalog) entries.Add((o.Id, o.Name, o.Description, o.ItemColor, o.Quality.ToString())); break;
            case "syn":
                foreach (var s in Items.SynergyData.Catalog)
                {
                    bool seen = PM?.Profile.Codex.Contains("syn:" + s.Id) == true;
                    string needs = s.IsTransformation ? $"any {s.Required} of " + string.Join(", ", System.Array.ConvertAll(s.Members, Items.SynergyData.NameOf))
                                                      : string.Join(" + ", System.Array.ConvertAll(s.Members, Items.SynergyData.NameOf));
                    Row(seen ? s.Name : "??? (" + (s.IsTransformation ? "transformation" : "synergy") + ")", seen ? $"{s.Description}\n{needs}" : needs, seen ? s.Color : Dim);
                }
                return;
        }

        foreach (var e in entries)
        {
            string unlockId = "item:" + e.Id;
            bool unlocked = PM?.IsUnlocked(unlockId) ?? true;
            bool seen = PM?.Profile.Codex.Contains($"{_codexKind}:{e.Id}") == true;
            var icon = Items.ItemIcons.Get(e.Name);
            string title = seen ? e.Name : unlocked ? "???" : "🔒 ???";
            string detail = seen ? $"{e.Desc}   ·   {e.Extra}"
                : unlocked ? "Not found yet"
                : "Unlocks: " + (AchievementCatalog.GrantingAchievement(unlockId)?.Description ?? "—");
            var row = Row(title, detail, seen ? e.Color : Dim, icon, dark: !seen);
            if (!unlocked)
                AddButton(row, $"CONSECRATE {MetaCatalog.ConsecrateCost} ✦", () => PM?.Consecrate(e.Id), (PM?.AshBalance ?? 0) >= MetaCatalog.ConsecrateCost);
            else if (_codexKind != "omen" && (seen || PM?.IsSealed(e.Id) == true))
            {
                bool sealedNow = PM?.IsSealed(e.Id) == true;
                AddButton(row, sealedNow ? "UNSEAL" : "SEAL", () => PM?.ToggleSeal(e.Id), sealedNow || (PM?.SealCount() ?? 0) < MetaCatalog.MaxSeals);
            }
        }
    }

    private void BuildTrials()
    {
        if (PM != null && !PM.IsUnlocked("mode:trials"))
        {
            Row("🔒 Trials", "Unlocked by winning a run on any difficulty (Veil Piercer).", Dim);
            return;
        }
        var hero = CharacterCatalog.Get(GameManager.Instance?.SelectedClass ?? PlayerClass.Wanderer);
        foreach (var t in MetaCatalog.Trials)
        {
            bool done = PM?.Profile.Counter("trial_" + t.Id) > 0;
            string who = t.ForcedHero is PlayerClass forced ? CharacterCatalog.Get(forced).Title : hero.Title + " (menu hero)";
            var row = Row((done ? "★ " : "") + t.Name, $"{t.Description}   ·   {who}   ·   first win: +{t.AshReward} Soul Ash", done ? Gold : Text);
            var id = t.Id;
            AddButton(row, "BEGIN", () => AskFirst.BeforeNewRun(this, () => { Close(); TrialStarted?.Invoke(); GameManager.Instance?.StartTrial(id); }));
        }
        var note = new Label { Text = "Trials are never ranked on the leaderboards.", HorizontalAlignment = HorizontalAlignment.Center };
        note.AddThemeFontSizeOverride("font_size", 11);
        note.AddThemeColorOverride("font_color", Dim);
        _list.AddChild(note);
    }
}
