using Godot;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>The short page after a boss was fought again: who fell, in what time, and straight into the next try.</summary>
public partial class DuelResult : Control
{
    private bool _going;   // one press, one wish

    public override void _Ready()
    {
        Name = "DuelResult";
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var gm = GameManager.Instance;
        var duels = BossDuels.Instance;
        var duel = BossDuels.Active;
        var hero = Player.PlayerController.Instance;
        bool won = duels.Won, both = !won && duels.BossFell;
        // A banner of the last phase would stay on the page for good: the game is paused
        if (HUD.Instance?.FindChild("EscalationBanner", true, false) is CanvasItem banner) banner.Visible = false;

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        AddChild(ChronicleModal.Window(root, new Vector2(620, 0)));
        var title = Line(root, "Title", both ? "BOTH FELL" : $"{duel.Name.ToUpperInvariant()} {(won ? "FELL" : "STANDS")}", 24, won ? UiTheme.GoldBright : new Color(0.95f, 0.25f, 0.30f));
        UiFonts.ApplyTitle(title, 1.5f);
        Line(root, "Who", $"{CharacterCatalog.Selected.Title} · {gm.SelectedDifficulty.ToString().ToUpperInvariant()}{(HeroPaths.Find(gm.RunPath) is { } path ? " · " + path.Name.ToUpperInvariant() : "")}", 14, DifficultyScaler.GetProfile(gm.SelectedDifficulty).AccentColor);
        if (won)
        {
            Line(root, "Result", BossDuels.Text((int)duels.Seconds, duels.Hits), 22, UiTheme.Text);
            if (duels.NewTime || duels.NewHits)
                Line(root, "Best", $"★ New best: {(duels.NewTime && duels.NewHits ? "time and hits" : duels.NewTime ? "time" : "fewest hits")} ★", 16, UiTheme.GoldBright);
        }
        else
        {
            var cause = hero?.LastHurtBy ?? Player.HurtCause.Unknown;
            Line(root, "Result", $"Felled by {cause.Name}\n{cause.Tip}", 16, UiTheme.Text);
            if (!both) Line(root, "Left", $"{Mathf.CeilToInt(duels.BossLeft * 100f)}% was left of it", 16, UiTheme.Text);
        }
        if (CharacterCatalog.Selected.RandomKit && hero != null)
        {
            var kit = new List<string> { hero.Hero.Attack == AttackStyle.Blade ? "Blade" : "Tears" };
            kit.AddRange(hero.Stats.CollectedItems.Select(i => i.Name));
            if (hero.Stats.HeldActiveItem is { } active) kit.Add(active.Name);
            Line(root, "Kit", "Your kit: " + string.Join(", ", kit), 14, UiTheme.TextDim);
        }

        var buttons = ChronicleModal.Row(root);
        var again = ChronicleModal.Push(buttons, "AgainButton", "AGAIN", () => Go(duels.Again));
        if (BossDuels.Harder(gm.SelectedDifficulty) is { } harder)
            ChronicleModal.Push(buttons, "HarderButton", "ON " + harder.ToString().ToUpperInvariant(), () => Go(() => { gm.SelectedDifficulty = harder; duels.Again(); }));
        ChronicleModal.Push(buttons, "OtherBossButton", "OTHER BOSS", () => Go(() => duels.Leave(toWindow: true)));
        ChronicleModal.Push(buttons, "MenuButton", "MENU", () => Go(() => duels.Leave(toWindow: false)));
        foreach (var b in buttons.GetChildren().OfType<Button>()) b.CustomMinimumSize = new Vector2(135, 38);
        FocusKeeper.KeepIn(this);
        again.GrabFocus();

        Modulate = new Color(1, 1, 1, 0);
        CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).TweenProperty(this, "modulate:a", 1.0f, 0.35);
    }

    private static Label Line(Container into, string name, string text, int size, Color color)
    {
        var l = ChronicleModal.Text(text, size, color, HorizontalAlignment.Center);
        l.Name = name;
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(570, 0);
        into.AddChild(l);
        return l;
    }

    private void Go(System.Action where)
    {
        if (_going) return;
        _going = true;
        where();
    }
}
