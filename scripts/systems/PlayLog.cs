using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Veilbound.Player;

namespace Veilbound.Systems;

/// <summary>
/// The Play Log: with Settings → "Play Log" on, every run writes one text file in user://playlog, columns split by tabs, for playtests and for
/// measuring slow PCs. It only listens, draws no random number, and holds no account or PC name. Nothing is sent. Off by default.
/// </summary>
public partial class PlayLog : Node
{
    public const string Folder = "user://playlog";
    public static PlayLog Instance { get; private set; }

    /// <summary>Whether the next run is logged. Never in a showcase started with --showcase.</summary>
    public static bool On => !Showcase.Requested && SettingsManager.Instance?.PlayLogOn == true;
    public static string Letter => SettingsManager.Instance?.PlayLogLetter ?? "A";

    private readonly FrameClock _clock = new();
    private readonly List<float> _frames = new();   // of this fight
    private readonly StringBuilder _lines = new();  // not handed to the writer yet
    private readonly HashSet<ulong> _left = new();  // pedestals that have their line
    private readonly HashSet<string> _firsts = new();
    private string _file;          // null: nothing is logged now
    private string _display = "";
    private double _displayLeft;
    private ulong _oldRooms;       // the run before may still be on the screen while the new one fades in: it doesn't count
    private Room _fightRoom;       // the fight being measured
    private double _roomSince;
    private int _byMouse, _byKeys;  // attacks of this run
    private int _floor;
    private int _runs, _fights;    // logged since the game started
    private bool _fight;           // one boss from the menu: it is no run
    private ulong _endedAt;

    // One write after the other on another thread, like the saves
    private static System.Threading.Tasks.Task _writing = System.Threading.Tasks.Task.CompletedTask;
    public static void FinishWriting() => _writing.Wait();

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        GameEvents.RunStarted += (hero, mode, continued) => Begin(hero, mode, continued);
        GameEvents.RunEnded += (victory, _) => End(GameManager.Instance?.Ending switch { RunEnding.Fell => victory ? "won, then died" : "died", RunEnding.Left => "won, then left", _ => "won" }, GameManager.Instance?.Ending == RunEnding.Fell ? Hero?.LastHurtBy?.Name ?? HurtCause.Unknown.Name : "");
        GameEvents.DuelEnded += won => End(won ? FormattableString.Invariant($"won in {BossDuels.Instance.Seconds:0.0} s, hit {BossDuels.Instance.Hits} times")
            : BossDuels.Instance.BossFell ? "died, and so did the boss" : $"died, {Mathf.CeilToInt(BossDuels.Instance.BossLeft * 100)}% of the boss left", won ? "" : Hero?.LastHurtBy?.Name ?? HurtCause.Unknown.Name);
        GameEvents.RoomEntered += (_, _, type) => EnterRoom(type);
        GameEvents.PlayerAttacked += _ => { First("attack"); if (Hero?.AimedWithMouse == true) _byMouse++; else _byKeys++; };
        GameEvents.PlayerDashed += (_, _) => First("dash");
        GameEvents.HeroHit += (cause, paid, left, most) => Line("hit", cause?.Name ?? HurtCause.Unknown.Name, $"paid by {paid}, {left} of {most} left");
        GameEvents.HeroHealed += (source, amount, left, most) => Line("healed", source, $"{amount}, {left} of {most} left");
        GameEvents.BossParried += (boss, attack) => Line("parry", _firsts.Add("parry") ? "first" : "", HurtCause.OfBoss(boss, attack).Name);
        string met = "";   // the name on the screen: the event of its end carries the one the achievements know
        GameEvents.BossBegan += name => { met = name; Callable.From(() => Line("boss", HurtCause.OfBoss(name, "").Name)).CallDeferred(); };   // after the room's own line
        GameEvents.BossPhase += (_, phase, count) => { Line("phase", $"{phase} of {count}"); Write(); };
        GameEvents.BossDefeated += (name, _) => Line("beaten", HurtCause.OfBoss(met != "" ? met : name, "").Name, $"after {Seconds(Now - _roomSince)}");
        GameEvents.ItemTaken += (name, price, seen) => { if (price == 0) Line("taken", name, $"seen for {Seconds(seen)}"); };
        GameEvents.ShopPurchase += (what, price) => Line("bought", what, $"{price} coins");
        GameEvents.GuestChoice += what => Line("chose", what);
        GameEvents.KeyUsed += () => Line("key", "used");
        GameEvents.BombPlaced += () => Line("bomb", "used");
    }

    private static Player.PlayerController Hero => IsInstanceValid(Player.PlayerController.Instance) ? Player.PlayerController.Instance : null;
    private static double Now => GameManager.Instance?.RunElapsedSeconds ?? 0;
    private static string Seconds(double s) => $"{(int)s} s";
    private static ulong RoomsNow => IsInstanceValid(RoomManager.Instance) ? RoomManager.Instance.GetInstanceId() : 0;
    private bool Listening => _file != null && RoomsNow != 0 && RoomsNow != _oldRooms;

    /// <summary>A new run is about to replace the one that is being logged.</summary>
    public void GiveUp()
    {
        LookBack();
        Finish("next", "a new run began");
    }

    private void Begin(CharacterDef hero, DifficultyMode mode, bool continued)
    {
        GiveUp();   // already done for a new run
        if (!On) return;
        var gm = GameManager.Instance;
        string dir = ProjectSettings.GlobalizePath(Folder);
        string name = $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{Letter}_{hero.Class}";
        _fight = gm.ActiveDuel != null;
        if (_fight) _fights++; else _runs++;
        _file = Path.Combine(dir, $"{name}_{(_fight ? $"fight{_fights}" : $"run{_runs}")}.txt");   // the number keeps two runs of one second apart
        _oldRooms = RoomsNow;
        _left.Clear();
        _firsts.Clear();
        _frames.Clear();
        _byMouse = _byKeys = 0;
        _fightRoom = null;
        _floor = gm.CurrentFloor;
        _roomSince = Now;
        _display = Display();
        string kind = _fight ? $"boss fight {gm.ActiveDuel.Id}" : gm.ActiveStation != null ? $"station {gm.ActiveStation.Number}" : gm.ActiveTrial != null ? $"trial {gm.ActiveTrial.Id}" : gm.IsDailyRun ? "daily" : gm.DemoMode ? "demo" : gm.IsSeededRun ? "chosen seed" : "run";
        if (gm.RunPath != "") kind += " on the path " + gm.RunPath;
        if (gm.RunBurdens.Count > 0) kind += " with " + string.Join("+", gm.RunBurdens);
        Add(continued ? "continued" : "start", Letter, $"{hero.Class}", $"{mode}", kind, $"seed {RunRng.Seed}", $"version {gm.RunContentVersion}", _display);
        if (hero.RandomKit)
        {
            var roll = CharacterCatalog.Resolve(hero);
            Add("rolled", roll.Attack == AttackStyle.Blade ? "blade" : "tears", FormattableString.Invariant(
                $"health {roll.MaxHealth}, damage {roll.Damage:0.0}, attack every {roll.FireRate:0.00} s, speed {roll.MoveSpeed:0}, range {roll.ProjectileRange:0}"));
        }
        if (!_fight && _runs > 1 && _endedAt > 0) Add("again", $"run {_runs}", $"{(Time.GetTicksMsec() - _endedAt) / 1000} s after the last one");
        Write();
    }

    private void EnterRoom(int type)
    {
        if (!Listening) return;
        LookBack();
        var rooms = RoomManager.Instance;
        // Not from FloorReached: the new floor's first room is entered before that
        if (GameManager.Instance.CurrentFloor != _floor) Add("floor", $"{_floor = GameManager.Instance.CurrentFloor}");
        _frames.Clear();
        _fightRoom = rooms.CurrentRoom.IsCleared ? null : rooms.CurrentRoom;
        _roomSince = Now;
        if (_fightRoom == null) Add("room", rooms.RoomName, "no fight");
        else if (rooms.PlanHere is { } plan) Add("room", plan.Layout.Id, plan.Group.Id, $"{plan.Foes.Count()} foes{(plan.Cursed ? ", cursed" : "")}");
        else Add("room", rooms.RoomName);
        Write();   // after a crash the file says where it happened
    }

    /// <summary>Items the hero had a look at and didn't take, in the room that is being left.</summary>
    private void LookBack()
    {
        if (!Listening) return;
        foreach (Node n in GetTree().GetNodesInGroup("pickups"))
            if (n is Items.ItemPedestal { SeenSeconds: > 0f, Taken: false } p && _left.Add(p.GetInstanceId()))
                Add("left", p.ItemName, $"seen for {Seconds(p.SeenSeconds)}{(p.Price > 0 ? $", {p.Price} coins" : "")}");
    }

    private void End(string how, string by)
    {
        if (!Listening) return;
        LookBack();
        Finish("end", how, by);
    }

    private void Finish(string what, params string[] rest)
    {
        if (_file == null) return;
        if (_byMouse + _byKeys > 0) Add("aimed", $"mouse {_byMouse}", $"keys {_byKeys}");
        Add(rest.Append(_fightRoom != null ? FrameText() : "").Prepend(what).ToArray());
        Write();
        _file = null;
        _fightRoom = null;
        if (!_fight) _endedAt = Time.GetTicksMsec();
    }

    public override void _Process(double delta)
    {
        if (_file == null) return;
        if (!On) { Finish("off", "the log was switched off"); return; }
        if (GameManager.Instance?.IsRunActive != true) { LookBack(); Finish("quit", "to the menu"); return; }
        float ms = _clock.Tick(GetTree());
        if (_fightRoom != null && Listening)
        {
            if (!IsInstanceValid(_fightRoom) || _fightRoom != RoomManager.Instance.CurrentRoom) _fightRoom = null;
            else
            {
                if (ms >= 0f) _frames.Add(ms);
                if (_fightRoom.IsCleared)
                {
                    Add("cleared", Seconds(Now - _roomSince), FrameText(), Hero is { } h ? $"{h.Stats.CurrentHealth} of {h.Stats.MaxHealth} left" : "");
                    _fightRoom = null;
                    Write();
                }
            }
        }
        _displayLeft -= delta;
        if (_displayLeft > 0) return;
        _displayLeft = 1.0;
        string display = Display();
        if (display == _display) return;
        _display = display;
        Line("changed", display);
    }

    public override void _Notification(int what)
    {
        if (what == (int)NotificationWMCloseRequest) CloseFile();
    }

    public override void _ExitTree() => CloseFile();

    private void CloseFile()
    {
        LookBack();
        Finish("quit", "closed the game");
        FinishWriting();
    }

    private string FrameText() => _frames.Count == 0 ? "" : FormattableString.Invariant(
        $"frames {_frames.Average():0.0} ms, slowest 1% {FrameClock.Within(_frames, 0.99):0.0} ms, worst {_frames.Max():0} ms");

    private static string Display()
    {
        var s = SettingsManager.Instance;
        var size = DisplayServer.WindowGetSize();
        return $"{(s.IsFullscreen() ? "fullscreen" : "window")} {size.X}x{size.Y}, VSync {(s.IsVSync() ? "on" : "off")}, Low Graphics {(s.LowGraphics ? "on" : "off")}, attack mode {s.ShootingMode}";
    }

    private void First(string what) { if (Listening && _firsts.Add(what)) Add(what, "first"); }
    private void Line(string what, params string[] rest) { if (Listening) Add(rest.Prepend(what).ToArray()); }

    private void Add(params string[] columns)
    {
        int t = (int)Now;
        _lines.Append($"{t / 60}:{t % 60:00}\t").AppendJoin('\t', columns.Where(c => !string.IsNullOrEmpty(c))).Append("\r\n");
    }

    /// <summary>Hands the new lines to the writer. A full or locked disk costs lines, never the run.</summary>
    private void Write()
    {
        if (_lines.Length == 0) return;
        string file = _file, text = _lines.ToString();
        _lines.Clear();
        _writing = _writing.ContinueWith(_ =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.AppendAllText(file, text);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PushWarning($"[PlayLog] Not written: {e.Message}"); }
        });
    }

    /// <summary>Opens the folder with the files in the Explorer.</summary>
    public static void OpenFolder()
    {
        string dir = ProjectSettings.GlobalizePath(Folder);
        try { Directory.CreateDirectory(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
        OS.ShellOpen(dir);
    }
}
