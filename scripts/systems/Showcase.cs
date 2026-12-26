using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>One prepared start for showing the game.</summary>
/// <param name="Relics">Given after the hero's own kit.</param>
/// <param name="Pedestals">Planned pedestal items by room type (3 treasure, 4 shop, 5 secret); key 1 stands in the start room.</param>
public sealed record Station(int Number, string Name, string Line, PlayerClass Hero, int Floor, bool AtBoss,
    string[] Relics, IReadOnlyDictionary<int, string> Pedestals);

/// <summary>
/// Shows the game to visitors (demo profile only): three stations that start with one click, start again with F5, can't be lost and
/// go back to the menu when nobody plays. Lives under GameManager and keeps running while the game is paused.
/// Started with "-- --showcase" the menu offers nothing else.
/// </summary>
public partial class Showcase : Node
{
    public static Showcase Instance { get; private set; }

    /// <summary>The game was started for a showcase (Showcase.bat).</summary>
    public static readonly bool Requested = OS.GetCmdlineUserArgs().Contains("--showcase");

    /// <summary>The station being played, or null.</summary>
    public static Station Active => GameManager.Instance?.ActiveStation;

    private static readonly Dictionary<int, string> None = new();

    public static readonly Station[] Stations =
    {
        // Splinterglass + Death Scythe = Glass Requiem without a bomb; Pup + Comet = Gargoyle's Gaze for a presenter who knows the way
        new(1, "The First Floor", "rooms, foes, shop · 3 to 5 minutes", PlayerClass.Wanderer, 1, false, System.Array.Empty<string>(),
            new Dictionary<int, string> { [1] = "splinterglass", [3] = "death_scythe", [5] = "gargoyle_pup", [4] = "hollow_comet" }),
        new(2, "The Goliath", "a boss to parry · 1 minute", PlayerClass.Bladesmith, 1, true, System.Array.Empty<string>(), None),
        new(3, "The Sovereign", "the last boss, with a full build · 2 minutes", PlayerClass.Wanderer, 3, true,
            new[] { "splinterglass", "death_scythe", "hollow_comet", "gargoyle_pup", "soul_vessel", "astral_boots" }, None),
    };

    /// <summary>Nobody touched anything for this long: back to the stations.</summary>
    public const double IdleSeconds = 90.0;
    public const double SafeSeconds = 2.0;
    private const int FallsUntilHelp = 5;

    private enum Wish { None, Again, Leave }
    private Wish _wish;               // asked for while the screen was fading
    private ulong _lastInput;
    private double _idleLimit = IdleSeconds;
    private string _presenter;        // the settings from the menu: what a visitor changes in a station is undone
    private PlayerClass _heroBefore;
    private DifficultyMode _modeBefore;
    private Label _sign;
    private ulong _signUntil;

    public UI.GlassView Glass { get; private set; }
    public int Falls { get; set; }   // set by tests

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(Glass = new UI.GlassView { Name = "GlassView" });
        var layer = new CanvasLayer { Name = "Sign", Layer = 90 };
        AddChild(layer);
        _sign = new Label { Name = "Text", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        _sign.AddThemeFontSizeOverride("font_size", 18);
        _sign.AddThemeColorOverride("font_color", new Color(1.0f, 0.86f, 0.45f));
        UI.HudSkin.Outline(_sign, 6);
        layer.AddChild(_sign);
        _sign.AnchorLeft = _sign.AnchorRight = 0.5f;
        _sign.GrowHorizontal = Control.GrowDirection.Both;
        _sign.OffsetTop = 168f;
    }

    // ── Starting, starting again, leaving ──

    public void Start(int number)
    {
        if (GameManager.Instance is not { DemoMode: true } gm || UI.ScreenFader.Busy || number < 1 || number > Stations.Length) return;
        if (Active == null)
        {
            _presenter = SettingsManager.Instance?.Snapshot();
            (_heroBefore, _modeBefore) = (gm.SelectedClass, gm.SelectedDifficulty);
        }
        else
        {
            if (_presenter != null) SettingsManager.Instance?.Restore(_presenter);
            GetTree().Paused = true;   // the old room does nothing to the new run any more; the fade lets go again
        }
        SettingsManager.Instance?.FreeKeys(Key.F3, Key.F5);
        Falls = 0;
        _sign.Visible = false;
        _wish = Wish.None;
        _lastInput = Time.GetTicksMsec();
        gm.StartStation(Stations[number - 1]);
    }

    /// <summary>The same station from its beginning. While the screen fades the wish is kept and carried out once.</summary>
    public void StartAgain() => Do(Wish.Again);

    /// <summary>Back to the menu with the stations.</summary>
    public void Leave() => Do(Wish.Leave);

    private void Do(Wish wish)
    {
        if (Active is not { } station) return;
        if (UI.ScreenFader.Busy) { _wish = wish; return; }
        _wish = Wish.None;
        if (wish == Wish.Again) Start(station.Number);
        else GameManager.Instance.ReturnToMenu();
    }

    /// <summary>The menu is about to be built: the station is over and the presenter's settings are back.</summary>
    public void BackInMenu()
    {
        _wish = Wish.None;
        _sign.Visible = false;
        if (Active == null) return;
        var gm = GameManager.Instance;
        gm.EndStation();
        (gm.SelectedClass, gm.SelectedDifficulty) = (_heroBefore, _modeBefore);
        if (_presenter != null) SettingsManager.Instance?.Restore(_presenter, true);
        _presenter = null;
    }

    // ── Falling ──

    /// <summary>A blow that would have killed the hero of a station.</summary>
    public void Fell()
    {
        Falls++;
        string text = $"In the showcase you stand up again.  Falls: {Falls}";
        if (Falls >= FallsUntilHelp) text += "\nF5: start again    Esc: back to the stations";
        _sign.Text = text;
        _sign.Visible = true;
        _signUntil = Time.GetTicksMsec() + (Falls >= FallsUntilHelp ? 6000u : 3500u);
    }

    // ── Keys, idle visitors, a lost window ──

    public override void _Input(InputEvent e)
    {
        _lastInput = Time.GetTicksMsec();
        if (e is not InputEventKey { Pressed: true, Echo: false } key || GameManager.Instance?.DemoMode != true) return;
        if (key.Keycode == Key.F5 && Active != null) StartAgain();
        else if (key.Keycode == Key.F3 && IsInstanceValid(RoomManager.Instance)) Glass.Toggle();
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksMsec();
        if (_sign.Visible && now > _signUntil) _sign.Visible = false;
        if (Active == null || UI.ScreenFader.Busy) return;
        if (_wish != Wish.None) { Do(_wish); return; }
        if (Input.IsAnythingPressed()) _lastInput = now;   // a held key sends no new events
        if (now - _lastInput > _idleLimit * 1000.0) Leave();
    }

    public override void _Notification(int what)
    {
        if (what != NotificationApplicationFocusOut || GameManager.Instance is not { DemoMode: true, IsRunActive: true } || GetTree().Paused || UI.ScreenFader.Busy) return;
        if (IsInstanceValid(UI.HUD.Instance) && UI.HUD.Instance.IsInsideTree()) UI.HUD.Instance.TogglePauseMenu();
    }

    // ── For tests ──
    public void DebugSetIdleLimit(double seconds) => _idleLimit = seconds;
    public int DebugStation() => Active?.Number ?? 0;
    public string DebugSign() => _sign.Visible ? _sign.Text : "";
    public bool DebugRequested() => Requested;
}
