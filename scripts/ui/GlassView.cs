using Godot;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Bosses.Spine;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// The Glass View (F3 on the demo profile): what the game knows and the player doesn't see, for showing the technology. How the dungeon
/// was dealt, what the boss's attack plans and which limits it must keep, how fast the machine is. It only reads.
/// </summary>
public partial class GlassView : CanvasLayer
{
    private const double RenewEvery = 0.25;
    private readonly FrameClock _clock = new();
    private readonly List<float> _frames = new();   // since the last renewal
    private readonly Queue<float> _worst = new();   // the slowest frame of each of the last renewals
    private Label _dungeon, _boss, _machine;
    private Control _bossBox;
    private double _left;
    private int _waiting;   // runs not sent yet, read once when the view opens

    public override void _Ready()
    {
        Layer = 9;   // over the world, under the HUD: the pause menu dims it
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        var column = new VBoxContainer { Name = "Blocks", Position = new Vector2(12, 236), MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        AddChild(column);
        (_dungeon, _) = Block(column, "DUNGEON", new Color(0.72f, 0.66f, 0.95f));
        (_boss, _bossBox) = Block(column, "BOSS", new Color(1.0f, 0.62f, 0.50f));
        (_machine, _) = Block(column, "MACHINE", new Color(0.55f, 0.88f, 0.80f));
    }

    private static (Label, Control) Block(Container column, string title, Color color)
    {
        var panel = new PanelContainer { Name = title, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.03f, 0.07f, 0.62f), BorderColor = new Color(color, 0.7f), BorderWidthLeft = 2,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 5
        });
        column.AddChild(panel);
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 1);
        panel.AddChild(box);
        var head = new Label { Text = title };
        var text = new Label { Name = "Text" };
        foreach (var (label, tint) in new[] { (head, color), (text, new Color(0.92f, 0.90f, 0.97f)) })
        {
            label.AddThemeFontSizeOverride("font_size", 12);
            label.AddThemeColorOverride("font_color", tint);
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            box.AddChild(label);
        }
        return (text, panel);
    }

    public void Toggle()
    {
        if (GameManager.Instance?.DemoMode != true || !InRun) { Visible = false; return; }
        Visible = !Visible;
        if (!Visible) return;
        _waiting = DatabaseManager.Instance is { IsAuthenticated: true } db ? db.QueuedRunCount() : 0;
        _left = 0;
        _worst.Clear();
        _frames.Clear();
        _clock.Reset();
    }

    private static bool InRun => IsInstanceValid(RoomManager.Instance) && RoomManager.Instance.IsInsideTree();

    public override void _Process(double delta)
    {
        if (DebugAlways && !Visible && InRun) Toggle();
        if (!Visible) return;
        if (GameManager.Instance?.DemoMode != true || !InRun) { if (!ScreenFader.Busy) Visible = false; return; }
        float ms = _clock.Tick(GetTree());
        if (ms >= 0f) _frames.Add(ms);
        _left -= delta / System.Math.Max(0.01, Engine.TimeScale);
        if (_left > 0) return;
        _left = RenewEvery;
        Show(_dungeon, DungeonText());
        string boss = BossText();
        _bossBox.Visible = boss != "";
        Show(_boss, boss);
        Show(_machine, MachineText());
    }

    private static void Show(Label label, string text) { if (label.Text != text) label.Text = text; }

    private static string DungeonText()
    {
        var rooms = RoomManager.Instance;
        string text = $"seed {RunRng.Seed} · version {GameManager.Instance.RunContentVersion}\nroom {rooms.RoomName}";
        if (rooms.PlanHere is not { } plan) return text;
        if (plan.FlipX || plan.FlipY) text += ", mirrored";
        return text + $"\ngroup {plan.Group.Id}: {string.Join(", ", plan.Foes.GroupBy(f => f.Kind).Select(g => g.Count() > 1 ? $"{g.Count()} {g.Key}" : $"{g.Key}"))}{(plan.Cursed ? " · cursed" : "")}";
    }

    private static string BossText()
    {
        if (Bosses.SpineBoss.Active is not { } boss || !IsInstanceValid(boss) || boss.Dead) return "";
        string phase = $"phase {boss.PhaseIndex + 1} of {boss.PhaseCount}";
        if (boss.InIntro) return $"enters · {phase}";
        if (boss.InTransition) return $"changes · {phase}";
        if (boss.IsBroken) return $"broken, takes more damage · {phase}";
        if (boss.IsReeling) return $"parried · {phase}";
        if (boss.Running is not { Stage: AttackRunner.RunStage.Steps } run) return $"resting · {phase}";
        string text = $"{run.Attack.Id.TrimEnd('2', '3').Replace('_', ' ')} · {phase}";
        // The warning that runs, or the one before the damage that is coming now
        TelegraphDef warning = null;
        for (int i = 0; i <= run.StepIndex && i < run.Attack.Steps.Count; i++) if (run.Attack.Steps[i] is TelegraphStep t) warning = t.Def;
        if (warning != null)
        {
            text += Inv($"\nwarning {warning.Duration:0.00} s · smallest allowed {(run.Attack.Melee ? BossAudit.MinMeleeWindup : BossAudit.MinWindup):0.00} s");
            if (warning.Aimed) text += Inv($"\naim locks {warning.LockBefore:0.00} s before · allowed {BossAudit.MinAimLock:0.00} s");
        }
        foreach (var step in run.Attack.Steps)
            if (step is CustomStep { MarkerLead: > 0f } c) text += Inv($"\neach hit is marked {c.MarkerLead:0.00} s before");
        return text;
    }

    private string MachineText()
    {
        string text = "";
        if (_frames.Count > 0)
        {
            _worst.Enqueue(_frames.Max());
            while (_worst.Count > 8) _worst.Dequeue();
            text = Inv($"frame {_frames.Average():0.0} ms · slowest {_worst.Max():0.0}\n");
            _frames.Clear();
        }
        else if (_machine.Text.Contains('\n')) text = _machine.Text[..(_machine.Text.IndexOf('\n') + 1)];   // paused: the last numbers stay
        var db = DatabaseManager.Instance;
        text += db?.SyncMode == CloudSyncMode.CloudOnline ? "online" : "offline";
        if (db?.IsAuthenticated != true) return text + " · guest";
        return text + $" · signed in · {_waiting} runs waiting";
    }

    private static string Inv(System.FormattableString s) => System.FormattableString.Invariant(s);

    // ── For tests ──
    public bool DebugAlways { get; set; }
    public string DebugText() => Visible ? $"{_dungeon.Text}|{_boss.Text}|{_machine.Text}" : "";
}
