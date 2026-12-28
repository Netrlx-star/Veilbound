using Godot;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>The small window where the player chooses burdens for the next run: a switch and a rule each.</summary>
public partial class BurdensModal : Control
{
    private readonly Dictionary<string, CheckBox> _switches = new();
    private readonly Dictionary<string, Label> _rules = new();
    private Label _note;
    private Button _close;

    public event System.Action Closed;

    /// <summary>What the menu's button says for the chosen difficulty.</summary>
    public static string ButtonText()
    {
        var gm = GameManager.Instance;
        return GameManager.BurdensOpen ? $"BURDENS · {gm.ChosenBurdens.Count(id => BurdenCatalog.Fits(id, gm.SelectedDifficulty))}" : "🔒 BURDENS";
    }

    public override void _Ready()
    {
        Name = "BurdensModal";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        AddChild(ChronicleModal.Window(root, new Vector2(560, 0)));
        var title = ChronicleModal.Text("✦ BURDENS ✦", 24, UiTheme.GoldBright, HorizontalAlignment.Center);
        UiFonts.ApplyTitle(title, 1.5f);
        root.AddChild(title);
        root.AddChild(_note = Wrapped("", UiTheme.TextDim, HorizontalAlignment.Center));
        _note.Name = "Note";
        foreach (var burden in BurdenCatalog.All)
        {
            var on = new CheckBox { Name = burden.Id, Text = $"{burden.Icon} {burden.Name}" };
            on.AddThemeFontSizeOverride("font_size", 17);
            on.Toggled += chosen => Choose(burden.Id, chosen);
            on.AddThemeStyleboxOverride("disabled", new StyleBoxEmpty { ContentMarginTop = 6, ContentMarginBottom = 6, ContentMarginLeft = 4 });
            var pair = new VBoxContainer();
            pair.AddThemeConstantOverride("separation", 0);
            root.AddChild(pair);
            pair.AddChild(on);
            pair.AddChild(_rules[burden.Id] = Wrapped("", UiTheme.Text, HorizontalAlignment.Left));
            _switches[burden.Id] = on;
        }
        _close = ChronicleModal.Push(ChronicleModal.Row(root), "Close", "▸ RETURN", Close);
        FocusKeeper.KeepIn(this);
    }

    private static Label Wrapped(string text, Color color, HorizontalAlignment align)
    {
        var l = ChronicleModal.Text(text, 14, color, align);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(510, 0);
        return l;
    }

    private static void Choose(string id, bool chosen)
    {
        var all = GameManager.Instance.ChosenBurdens;
        if (chosen) all.Add(id); else all.Remove(id);
    }

    public void Open()
    {
        var gm = GameManager.Instance;
        bool open = GameManager.BurdensOpen;
        _note.Text = open ? "Rules that make the next run harder. A run with burdens is not ranked; ash, achievements and marks count.\nNot in the Daily Rite and in Trials."
            : gm.DemoMode ? "Not in the showcase." : "🔒 To unlock: " + ProgressionManager.Instance?.ModeUnlockHint(DifficultyMode.Hard);
        foreach (var burden in BurdenCatalog.All)
        {
            bool fits = BurdenCatalog.Fits(burden.Id, gm.SelectedDifficulty);
            var on = _switches[burden.Id];
            on.Disabled = !open || !fits;
            on.SetPressedNoSignal(open && fits && gm.ChosenBurdens.Contains(burden.Id));
            _rules[burden.Id].Text = fits ? burden.Rule : $"Only on Normal: {gm.SelectedDifficulty} has these blows already.";
            _rules[burden.Id].Modulate = on.Disabled ? new Color(1, 1, 1, 0.55f) : Colors.White;
        }
        Visible = true;
        (_switches.Values.FirstOrDefault(s => !s.Disabled) ?? (Button)_close).GrabFocus();
    }

    private void Close()
    {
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
