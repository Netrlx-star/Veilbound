using Godot;

namespace Veilbound.Systems;

public enum PlayerClass
{
    Wanderer,   // Ranged tears
    Bladesmith  // Melee sword slash
}

public enum DifficultyMode
{
    Normal,     // The Descent — baseline roguelite balance
    Hard,       // Veil Fracture — tougher foes, scarcer hearts & bazaar stock
    Nightmare   // The Veil Consumes — lethal threat, faster tears, cursed chambers
}

/// <summary>
/// Global game manager autoload. Handles game state, scene transitions,
/// and run-level data persistence.
/// </summary>
public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; }

    // ── Character & Difficulty Selection ──
    public PlayerClass SelectedClass { get; set; } = PlayerClass.Wanderer;
    public DifficultyMode SelectedDifficulty { get; set; } = DifficultyMode.Normal;

    // ── Current run stats ──
    public int CurrentFloor { get; set; } = 1;
    public int RoomsCleared { get; set; } = 0;
    public double RunElapsedSeconds { get; private set; } = 0.0;
    public bool IsRunActive { get; private set; } = false;

    // ── Saved Run Loading ──
    public bool ShouldLoadSavedRun { get; set; } = false;
    public SavedRunData CachedSavedRun { get; set; } = null;

    // ── Signals ──
    [Signal] public delegate void RunStartedEventHandler();
    [Signal] public delegate void RunEndedEventHandler(bool victory);
    [Signal] public delegate void FloorChangedEventHandler(int newFloor);
    [Signal] public delegate void RoomClearedEventHandler();

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // Keep running even when paused
        UI.UiFonts.InstallIcons();            // pixel icons in place of emoji, before any UI is drawn
        UI.UiFonts.InstallTextScaling(GetTree()); // Settings → Text Size applies to every UI control
        // Gothic look for every control that doesn't style itself. Godot doesn't pass the root
        // window's theme through CanvasLayers (HUD, pause, settings opened in a run), so controls
        // sitting directly on a layer get it too.
        var theme = UI.UiTheme.Build();
        GetTree().Root.Theme = theme;
        UI.UiFeedback.Install(GetTree());         // hover tick + click on every button
        if (OS.IsDebugBuild()) ContentValidator.ValidateAndReport(); // catches broken item/hero tables early
        AddChild(new UI.ScreenFader { Name = "ScreenFader" }); // fades between menu and run
        GetTree().NodeAdded += node =>
        {
            if (node is Control c && c.Theme == null && c.GetParent() is CanvasLayer) c.Theme = theme;
        };
    }

    public override void _Process(double delta)
    {
        if (IsRunActive && !GetTree().Paused)
        {
            RunElapsedSeconds += delta;
        }
    }

    public override void _ExitTree()
    {
        UI.HudArt.ReleaseCache(); // free cached HUD textures before Godot's leak check at exit
    }

    public override void _Notification(int what)
    {
        // Auto-save on Alt+F4 or window close request
        if (what == (int)Node.NotificationWMCloseRequest)
        {
            if (IsRunActive)
            {
                SaveManager.SaveCurrentRun();
            }
        }
    }

    /// <summary>
    /// Start a new roguelite run. Resets all per-run state and loads the game scene.
    /// </summary>
    public void StartNewRun()
    {
        SaveManager.ClearSavedRun();
        ShouldLoadSavedRun = false;
        CachedSavedRun = null;

        CurrentFloor = 1;
        RoomsCleared = 0;
        RunElapsedSeconds = 0.0;
        IsRunActive = true;

        EmitSignal(SignalName.RunStarted);
        GameEvents.RaiseRunStarted(CharacterCatalog.Get(SelectedClass), SelectedDifficulty, false);
        UI.ScreenFader.ChangeScene(GetTree(), "res://scenes/Game.tscn");
    }

    /// <summary>
    /// Continues an existing saved run.
    /// </summary>
    public void ContinueSavedRun()
    {
        var data = SaveManager.LoadRun();
        if (data == null) return;

        CachedSavedRun = data;
        ShouldLoadSavedRun = true;

        if (System.Enum.TryParse<PlayerClass>(data.PlayerClass, out var pClass))
        {
            SelectedClass = pClass;
        }

        SelectedDifficulty = System.Enum.TryParse<DifficultyMode>(data.Difficulty, out var diff)
            ? diff
            : DifficultyMode.Normal;

        CurrentFloor = data.CurrentFloor;
        RoomsCleared = data.RoomsCleared;
        RunElapsedSeconds = data.DurationSeconds;
        IsRunActive = true;

        EmitSignal(SignalName.RunStarted);
        GameEvents.RaiseRunStarted(CharacterCatalog.Get(SelectedClass), SelectedDifficulty, true);
        UI.ScreenFader.ChangeScene(GetTree(), "res://scenes/Game.tscn");
    }

    /// <summary>
    /// End the current run (death or victory).
    /// </summary>
    public void EndRun(bool victory = false)
    {
        IsRunActive = false;
        SaveManager.ClearSavedRun();
        EmitSignal(SignalName.RunEnded, victory);
        GameEvents.RaiseRunEnded(victory, CurrentFloor);
    }

    /// <summary>
    /// Return to the main menu.
    /// </summary>
    public void ReturnToMenu()
    {
        if (IsRunActive)
        {
            SaveManager.SaveCurrentRun();
        }
        IsRunActive = false;
        UI.ScreenFader.ChangeScene(GetTree(), "res://scenes/ui/MainMenu.tscn");
    }

    /// <summary>
    /// Advance to the next floor.
    /// </summary>
    public void NextFloor()
    {
        CurrentFloor++;
        EmitSignal(SignalName.FloorChanged, CurrentFloor);
        GameEvents.RaiseFloorReached(CurrentFloor);
    }

    // ── Debug / test helpers (callable from GDScript test scripts) ──

    /// <summary>Number of content errors (see ContentValidator); warnings are not counted.</summary>
    public int DebugContentErrorCount() => ContentValidator.ValidateAndReport();

    /// <summary>How many times a GameEvents event was raised ("EnemyKilled", "RunStarted", …).</summary>
    public int DebugEventCount(string eventName) => GameEvents.RaisedCount(eventName);

    /// <summary>
    /// Track a room being cleared.
    /// </summary>
    public void OnRoomCleared()
    {
        RoomsCleared++;
        EmitSignal(SignalName.RoomCleared);
        GameEvents.RaiseRoomCleared(RoomsCleared);
    }
}
