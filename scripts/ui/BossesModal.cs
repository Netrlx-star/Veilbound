using Godot;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>"Face them again": the window where a boss is chosen for a single fight, with the menu's own hero and difficulty.</summary>
public partial class BossesModal : Control
{
    private readonly Dictionary<string, (Label Best, Button Fight)> _rows = new();
    private Label _note;
    private Button _hero, _mode, _third, _close;
    private bool _going;   // one press starts one fight

    public event System.Action Closed;
    /// <summary>Hero or difficulty were changed here, and with them in the menu.</summary>
    public event System.Action Changed;

    public override void _Ready()
    {
        Name = "BossesModal";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 12);
        AddChild(ChronicleModal.Window(root, new Vector2(720, 0)));
        var title = ChronicleModal.Text("✦ FACE THEM AGAIN ✦", 24, UiTheme.GoldBright, HorizontalAlignment.Center);
        UiFonts.ApplyTitle(title, 1.5f);
        root.AddChild(title);
        root.AddChild(_note = ChronicleModal.Text("", 14, UiTheme.TextDim, HorizontalAlignment.Center));
        _note.Name = "Note";

        var choices = ChronicleModal.Row(root);
        _hero = ChronicleModal.Push(choices, "Hero", "", NextHero);
        _mode = ChronicleModal.Push(choices, "Mode", "", NextMode);
        _third = ChronicleModal.Push(choices, "Third", "", ThirdPressed);
        foreach (var b in new[] { _hero, _mode, _third }) b.CustomMinimumSize = new Vector2(210, 36);

        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 20);
        grid.AddThemeConstantOverride("v_separation", 6);
        root.AddChild(grid);
        foreach (var duel in BossDuels.All)
        {
            var name = ChronicleModal.Text(duel.Name, 17, UiTheme.Text, HorizontalAlignment.Left);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grid.AddChild(name);
            grid.AddChild(ChronicleModal.Text($"floor {duel.Floor}", 14, UiTheme.TextDim, HorizontalAlignment.Left));
            var best = ChronicleModal.Text("", 14, UiTheme.Text, HorizontalAlignment.Left);
            best.Name = duel.Id + "_best";
            best.CustomMinimumSize = new Vector2(190, 0);
            grid.AddChild(best);
            var cell = new HBoxContainer { CustomMinimumSize = new Vector2(120, 36) };   // stays when its button is not there
            grid.AddChild(cell);
            var fight = ChronicleModal.Push(cell, duel.Id, "FIGHT", () => Fight(duel));
            fight.CustomMinimumSize = new Vector2(120, 36);
            _rows[duel.Id] = (best, fight);
        }
        _close = ChronicleModal.Push(ChronicleModal.Row(root), "Close", "▸ RETURN", Close);
        FocusKeeper.KeepIn(this);
    }

    public void Open()
    {
        var gm = GameManager.Instance;
        if (!Playable(CharacterCatalog.Selected)) { gm.SelectedClass = NextPlayable(gm.SelectedClass); Changed?.Invoke(); }
        _going = false;
        Refresh();
        Visible = true;
        // On the boss that was fought last, or on the first that is open
        var last = BossDuels.Instance.Last is { } duel ? _rows[duel.Id].Fight : null;
        (last is { Visible: true } ? last : _rows.Values.Select(r => r.Fight).FirstOrDefault(f => f.Visible) ?? _close).GrabFocus();
    }

    /// <summary>Also when the profile changes under the open window.</summary>
    public void Refresh()
    {
        var gm = GameManager.Instance;
        var hero = CharacterCatalog.Selected;
        _note.Text = (SaveManager.HasSavedRun() ? "Your saved run waits. " : "") + "Nothing here brings ash, achievements or ranks.";
        _hero.Text = "⟲ " + hero.Title;
        _mode.Text = "⟲ " + gm.SelectedDifficulty.ToString().ToUpperInvariant();
        _mode.AddThemeColorOverride("font_color", DifficultyScaler.GetProfile(gm.SelectedDifficulty).AccentColor);
        var path = HeroPaths.Of(hero.Id);
        _third.Visible = hero.RandomKit || path != null && !gm.DemoMode;
        _third.Disabled = hero.RandomKit && !BossDuels.Instance.HasRoll;
        _third.Text = "⟲ " + (hero.RandomKit ? "NEW ROLL" : BossDuels.Instance.PathOf(hero.Id)?.Name.ToUpperInvariant() ?? "NO PATH");
        _third.TooltipText = hero.RandomKit ? "The next fight comes with another kit. Until then it stays the same against every boss." : path?.Rule ?? "";
        foreach (var duel in BossDuels.All)
        {
            var (best, fight) = _rows[duel.Id];
            fight.Visible = BossDuels.IsOpen(duel);
            var record = BossDuels.Instance.Best(duel, hero, gm.SelectedDifficulty);
            best.Text = !fight.Visible ? BossDuels.AnyOpen ? $"Reach floor {duel.Floor} first." : "Play a run first."
                : record is { } r ? BossDuels.Text(r.Seconds, r.Hits) : gm.DemoMode ? "" : "not beaten yet";
            best.AddThemeColorOverride("font_color", fight.Visible && record != null ? UiTheme.GoldBright : UiTheme.TextDim);
        }
    }

    private void ThirdPressed()
    {
        if (CharacterCatalog.Selected.RandomKit) BossDuels.Instance.RollAnew();
        else BossDuels.Instance.SwitchPath(CharacterCatalog.Selected.Id);
        Refresh();
    }

    private static bool Playable(CharacterDef hero) => ProgressionManager.Instance?.IsHeroUnlocked(hero) != false;

    private static PlayerClass NextPlayable(PlayerClass hero)
    {
        do hero = CharacterCatalog.Next(hero).Class; while (!Playable(CharacterCatalog.Get(hero)));   // the Wanderer is always open
        return hero;
    }

    private void NextHero()
    {
        GameManager.Instance.SelectedClass = NextPlayable(GameManager.Instance.SelectedClass);
        Refresh();
        Changed?.Invoke();
    }

    private void NextMode()
    {
        var gm = GameManager.Instance;
        gm.SelectedDifficulty = BossDuels.Harder(gm.SelectedDifficulty) ?? DifficultyMode.Normal;
        Refresh();
        Changed?.Invoke();
    }

    private void Fight(BossDuel duel)
    {
        if (_going) return;
        _going = true;
        BossDuels.Instance.Start(duel);
    }

    private void Close()
    {
        if (_going) return;
        Visible = false;
        Closed?.Invoke();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsVisibleInTree() || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
