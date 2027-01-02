using Godot;

namespace Veilbound.Systems;

public enum PlayerClass
{
    Wanderer,    // Ranged tears
    Bladesmith,  // Melee sword slash
    PyreAcolyte, // Charged fire magic
    VowKeeper,   // One heart, shielded by Wards
    Mummer,      // A random kit every run
    Stormcantor, // Chain lightning, stunning dash
    TitheWarden, // Coins are health
    Sundered     // Swaps ranged/melee form on dash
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

    /// <summary>
    /// Microseconds of play since the game started, for item timers. Unlike the PC's clock it stops while paused,
    /// slows down with the game, and counts the same for the same seed on any PC. It never goes back, not even
    /// between runs. Whole numbers, so a timer ends on the same tick however long the game has been open.
    /// </summary>
    public static long GameTimeUsec { get; private set; }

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
        Items.ItemEffects.Install();              // relic effects listen to game events
        RunHistory.Install();
        // Achievements and unlocks (deferred: the DatabaseManager autoload is ready after this one)
        Callable.From(() => AddChild(new ProgressionManager { Name = "ProgressionManager" })).CallDeferred();
        if (OS.IsDebugBuild()) ContentValidator.ValidateAndReport(); // catches broken item/hero tables early
        AddChild(new UI.ScreenFader { Name = "ScreenFader" }); // fades between menu and run
        AddChild(new Showcase { Name = "Showcase" });
        AddChild(new BossDuels { Name = "BossDuels" });
        AddChild(new PlayLog { Name = "PlayLog" });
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

    public override void _PhysicsProcess(double delta)
    {
        if (!GetTree().Paused) GameTimeUsec += (long)System.Math.Round(delta * 1_000_000.0);
    }

    public override void _ExitTree()
    {
        SaveManager.FinishWriting();
        UI.HudArt.ReleaseCache(); // free cached HUD textures before Godot's leak check at exit
        RunRng.Release();
        HitstopManager.Release();
        // Nodes that are gone can leave textures to C# objects nobody uses any more. Godot counts them as leaked, unless they are let go now
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
    }

    public override void _Notification(int what)
    {
        // Auto-save on Alt+F4 or window close request
        if (what == (int)Node.NotificationWMCloseRequest)
        {
            if (IsRunActive)
            {
                SaveManager.SaveCurrentRun();
                SaveManager.FinishWriting();
            }
        }
    }

    /// <summary>
    /// Start a new roguelite run. Resets all per-run state and loads the game scene.
    /// </summary>
    // ── Run randomness and item pools ──
    /// <summary>Items that can still appear this run (rarity, pools, no repeats). Saved with the run.</summary>
    public Items.ItemPool ItemPool { get; } = new();
    /// <summary>Seed for the next new run; 0 = random. (Tests, the showcase demo and later daily runs set it.)</summary>
    public ulong NextRunSeed { get; set; } = 0;
    /// <summary>The planned showcase run (demo profile): a floor 1 with a treasure room, a shop and a
    /// secret room (found with the seed-search script; re-check it if floor generation changes).</summary>
    public const ulong ShowcaseSeed = 11;

    /// <summary>
    /// Planned floor-1 pedestals for the showcase, by room type (3 treasure, 4 shop, 5 secret, 2 boss):
    /// Splinterglass + Death Scythe = Glass Requiem (shards pierce); Hollow Comet + Gargoyle Pup =
    /// Gargoyle's Gaze (the familiar's shots home and pierce). Hollow Comet also starts the Mothkin set.
    /// </summary>
    public static readonly System.Collections.Generic.Dictionary<int, string> ShowcaseItems = new()
    {
        [3] = "splinterglass",
        [5] = "death_scythe",
        [4] = "hollow_comet",
        [2] = "gargoyle_pup"
    };
    /// <summary>True while the showcase demo profile is active (see ProgressionManager.DemoMode).</summary>
    public bool DemoMode => ProgressionManager.Instance?.DemoMode == true;
    /// <summary>The Trial being played (a fixed-modifier run, never ranked), or null.</summary>
    public TrialDef ActiveTrial { get; private set; }
    private TrialDef _startingTrial;

    /// <summary>The showcase station being played (demo profile only), or null.</summary>
    public Station ActiveStation { get; private set; }
    private Station _startingStation;

    /// <summary>Starts a station: always the same hero, seed and floor, on Normal. Call it through <see cref="Showcase"/>.</summary>
    public void StartStation(Station station)
    {
        SelectedClass = station.Hero;
        SelectedDifficulty = DifficultyMode.Normal;
        NextRunSeed = ShowcaseSeed;
        _startingStation = station;
        StartNewRun();
    }

    public void EndStation() => ActiveStation = null;

    /// <summary>The boss being fought again from the menu, or null. While it is set nothing is saved or counted.</summary>
    public BossDuel ActiveDuel { get; private set; }
    private BossDuel _startingDuel;

    /// <summary>Starts a fight against one boss with the menu's hero and difficulty. Call it through <see cref="BossDuels"/>.</summary>
    public void StartDuel(BossDuel duel)
    {
        _startingDuel = duel;
        StartNewRun();
    }

    public void EndDuel() => ActiveDuel = null;

    /// <summary>The fight is over, won or lost: its own end, not that of a run. Saving and counting stay off until the menu is back.</summary>
    public void FinishDuel()
    {
        if (_finished == RunNumber) return;
        _finished = RunNumber;
        IsRunActive = false;
        GameEvents.RaiseDuelEnded(BossDuels.Instance.Won);
    }

    /// <summary>Starts a Trial with the menu's hero (or the Trial's forced hero), on Normal.</summary>
    public void StartTrial(string trialId)
    {
        var trial = MetaCatalog.FindTrial(trialId);
        if (trial == null) return;
        if (trial.ForcedHero is PlayerClass forced) SelectedClass = forced;
        SelectedDifficulty = DifficultyMode.Normal;
        _startingTrial = trial;
        StartNewRun();
    }

    /// <summary>True while a Trial with this id is running.</summary>
    public bool TrialIs(string id) => ActiveTrial?.Id == id;

    /// <summary>Starts a Trial (debug/test helper).</summary>
    public void DebugStartTrial(string id) => StartTrial(id);

    /// <summary>The current run is today's Daily Rite (fixed seed + hero, Normal, full item pool).</summary>
    public bool IsDailyRun { get; private set; }
    /// <summary>The Daily Rite's date ("YYYY-MM-DD", UTC) when IsDailyRun.</summary>
    public string DailyDate { get; private set; } = "";
    private bool _startingDaily;

    /// <summary>Starts today's Daily Rite: the day's hero and seed on Normal, with every item in the pool.</summary>
    public void StartDailyRun() => StartDailyRun(DailyRite.Today);

    /// <summary>Starts the same kind of run again: this Daily Rite, this Trial, or a new run with this hero.</summary>
    public void RestartRun()
    {
        if (ActiveDuel != null) { BossDuels.Instance.Again(); return; }
        if (IsRunActive && RunWon) { Finish(RunEnding.Left); return; }   // the end page first; "again" there starts the new run
        SaveManager.SaveCurrentRun();   // a run left from the pause menu is given up as it stands, not as it was at the last door
        // The server takes a Daily Rite until the end of the next day; the run needs up to two hours of that
        if (ActiveStation != null) Showcase.Instance.StartAgain();
        else if (IsDailyRun) StartDailyRun(string.CompareOrdinal(DailyDate, System.DateTime.UtcNow.AddHours(2).AddDays(-1).ToString("yyyy-MM-dd")) >= 0 ? DailyDate : DailyRite.Today);
        else if (ActiveTrial != null) StartTrial(ActiveTrial.Id);
        else StartNewRun();
    }

    private void StartDailyRun(string date)
    {
        SelectedClass = DailyRite.Hero(date).Class;
        SelectedDifficulty = DifficultyMode.Normal;
        NextRunSeed = DailyRite.Seed(date);
        DailyDate = date;
        _startingDaily = true;
        StartNewRun();
    }

    /// <summary>"-- --seed=N": every plain run starts with this seed; 0 without it.</summary>
    private static readonly ulong ChosenSeed = ReadChosenSeed();
    private static ulong ReadChosenSeed()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--seed=") && ulong.TryParse(arg["--seed=".Length..], out ulong seed)) return seed;
        return 0;
    }
    /// <summary>The player chose the seed: the run is stored, but never ranked.</summary>
    public bool IsSeededRun { get; private set; }

    /// <summary>Burdens chosen in the menu for the next run. Forgotten when the game closes or the account changes.</summary>
    public System.Collections.Generic.HashSet<string> ChosenBurdens { get; } = new();
    /// <summary>The burdens of this run (ids of BurdenCatalog).</summary>
    public System.Collections.Generic.IReadOnlyList<string> RunBurdens { get; private set; } = System.Array.Empty<string>();
    /// <summary>The Path the hero of this run is on (an id of HeroPaths), "" for none.</summary>
    public string RunPath { get; private set; } = "";
    public static bool BurdensOpen => ProgressionManager.Instance is { DemoMode: false } pm && pm.IsModeUnlocked(DifficultyMode.Hard);

    /// <summary>The content version this run started with. Continue keeps it, however often.</summary>
    public int RunContentVersion { get; private set; } = ContentVersion.Current;
    /// <summary>The run was started before the dungeon last changed.</summary>
    public bool StartedInOldDungeon => RunContentVersion != ContentVersion.Current;

    /// <summary>The boss of floor 3 fell and the hero lived: however this run ends, it is won. Saved with the run, counted once when it ends.</summary>
    public bool RunWon { get; private set; }
    /// <summary>How the last run ended.</summary>
    public RunEnding Ending { get; private set; }

    /// <summary>The boss of this floor is beaten. The run is saved at once if that won it.</summary>
    public void BossBeaten()
    {
        if (RunWon || ActiveStation != null || CurrentFloor < 3 || Player.PlayerController.Instance is not { Stats.CurrentHealth: > 0 }) return;
        RunWon = true;
        SaveManager.SaveCurrentRun();
    }

    /// <summary>True from StartNewRun until the player hands out the hero's starting items.</summary>
    public bool FreshRunPending { get; set; } = false;

    public void StartNewRun()
    {
        PlayLog.Instance?.GiveUp();   // while the old run still has its time and rooms
        ActiveDuel = _startingDuel;   // before the saved run is touched: a fight leaves it alone
        _startingDuel = null;
        var left = SaveManager.LoadRun();
        SaveManager.ClearSavedRun();   // first: a win must not count twice
        RunHistory.StoreGivenUp(left);
        if (DemoMode) SettingsManager.Instance?.ShowHintsAgain();   // the next visitor sees what the first one saw
        ShouldLoadSavedRun = false;
        CachedSavedRun = null;
        ActiveTrial = _startingTrial;
        _startingTrial = null;
        ActiveStation = _startingStation;
        _startingStation = null;
        IsDailyRun = _startingDaily;
        if (!IsDailyRun) DailyDate = "";
        _startingDaily = false;
        IsSeededRun = ChosenSeed != 0 && NextRunSeed == 0 && ActiveTrial == null && ActiveDuel == null && !DemoMode;
        RunBurdens = IsDailyRun || ActiveTrial != null || ActiveStation != null || ActiveDuel != null || !BurdensOpen ? System.Array.Empty<string>()
            : BurdenCatalog.Known(ChosenBurdens).FindAll(id => BurdenCatalog.Fits(id, SelectedDifficulty));
        string heroId = CharacterCatalog.Get(SelectedClass).Id;
        RunPath = IsDailyRun || ActiveTrial != null || ActiveStation != null ? ""
            : (ActiveDuel != null ? BossDuels.Instance.PathOf(heroId) : ProgressionManager.Instance?.SelectedPath(heroId))?.Id ?? "";
        RunRng.Begin(NextRunSeed != 0 ? NextRunSeed : ActiveDuel != null ? 0 : DemoMode ? ShowcaseSeed : IsSeededRun ? ChosenSeed : 0);
        NextRunSeed = 0;
        ItemPool.Reset();
        RemoveStartingItems();
        RunContentVersion = _debugVersion ?? ContentVersion.Current;
        _debugVersion = null;
        FreshRunPending = true;

        CurrentFloor = ActiveDuel?.Floor ?? ActiveStation?.Floor ?? 1;
        DarkFloor = false;
        RunWon = false;
        RoomsCleared = 0;
        RunElapsedSeconds = 0.0;
        IsRunActive = true;
        RunNumber++;

        EmitSignal(SignalName.RunStarted);
        GameEvents.RaiseRunStarted(CharacterCatalog.Get(SelectedClass), SelectedDifficulty, false);
        UI.ScreenFader.ChangeScene(GetTree(), "res://scenes/Game.tscn");
    }

    /// <summary>The vestment this run starts with: none in the Daily Rite, Trials, stations and boss fights.</summary>
    public VestmentDef StartingVestment(string heroId)
        => IsDailyRun || ActiveTrial != null || ActiveStation != null || ActiveDuel != null ? null : ProgressionManager.Instance?.SelectedVestment(heroId);

    /// <summary>What the hero is about to be given leaves the pool before the first floor's items are drawn. Omens are in no pool.</summary>
    private void RemoveStartingItems()
    {
        var hero = CharacterCatalog.Get(SelectedClass);
        var vestment = StartingVestment(hero.Id);
        if (vestment?.ReplacesStartingActive != true) ItemPool.Remove(hero.StartingActiveId);
        foreach (var given in new[] { vestment?.StartItems, ActiveTrial?.StartItems, ActiveStation?.Relics })
            foreach (var id in given ?? System.Array.Empty<string>())
                if (Items.OmenData.FindById(id) == null) ItemPool.Remove(id);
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
        FreshRunPending = false;
        RunContentVersion = data.ContentVersion;
        IsDailyRun = data.Mode == "daily";
        IsSeededRun = data.Mode == "seeded";
        ActiveTrial = MetaCatalog.FindTrial(data.TrialId);
        DailyDate = IsDailyRun ? data.DailyDate ?? "" : "";
        RunBurdens = BurdenCatalog.Known(data.Burdens);
        RunPath = HeroPaths.Find(data.Path)?.Id ?? "";
        if (!IsDailyRun && ActiveTrial == null)   // "Play again" keeps them
        {
            ChosenBurdens.Clear();
            ChosenBurdens.UnionWith(RunBurdens);
        }
        RunRng.Restore(data.Seed, data.RngStates);   // older saves: a fresh seed
        ItemPool.Restore(data.PoolRemoved);

        if (System.Enum.TryParse<PlayerClass>(data.PlayerClass, out var pClass))
        {
            SelectedClass = pClass;
        }

        SelectedDifficulty = System.Enum.TryParse<DifficultyMode>(data.Difficulty, out var diff)
            ? diff
            : DifficultyMode.Normal;

        CurrentFloor = data.CurrentFloor;
        DarkFloor = data.DarkFloor;
        RunWon = data.IsWon;
        RoomsCleared = data.RoomsCleared;
        RunElapsedSeconds = data.DurationSeconds;
        IsRunActive = true;
        RunNumber++;

        EmitSignal(SignalName.RunStarted);
        GameEvents.RaiseRunStarted(CharacterCatalog.Get(SelectedClass), SelectedDifficulty, true);
        UI.ScreenFader.ChangeScene(GetTree(), "res://scenes/Game.tscn");
    }

    /// <summary>Counts the runs since the start. While a restart fades, the old scene still plays and must not end the new run.</summary>
    public int RunNumber { get; private set; }

    /// <summary>
    /// End the current run: home through the portal, or by the hero's death. A run already won stays won.
    /// </summary>
    public void EndRun(bool victory = false)
    {
        if (ActiveDuel != null) FinishDuel();
        else Finish(victory ? RunEnding.Home : RunEnding.Fell);
    }

    private int _finished = -1;   // the RunNumber that has ended: a portal still at work can't end the same run again

    private void Finish(RunEnding how)
    {
        if (_finished == RunNumber) return;
        _finished = RunNumber;
        bool victory = RunWon || how == RunEnding.Home;
        Ending = how;
        IsRunActive = false;
        SaveManager.ClearSavedRun();
        GameEvents.RaiseRunEnded(victory, CurrentFloor);   // first: the end screen shows what this run earned and unlocked
        EmitSignal(SignalName.RunEnded, victory);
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
    public void NextFloor() => Descend(false);

    /// <summary>This floor was reached by the dark way (see FloorPlan.Darken).</summary>
    public bool DarkFloor { get; private set; }

    public void Descend(bool dark)
    {
        DarkFloor = dark;
        CurrentFloor++;
        AudioManager.Instance?.PlaySfx(SfxType.NextFloor);
        EmitSignal(SignalName.FloorChanged, CurrentFloor);
        GameEvents.RaiseFloorReached(CurrentFloor);
    }

    // ── Debug / test helpers (callable from GDScript test scripts) ──

    /// <summary>Writes docs/balance.md from the game's tables (run from the editor/project folder).</summary>
    public string DebugWriteBalanceSheet()
    {
        string path = ProjectSettings.GlobalizePath("res://docs/balance.md");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, BalanceSheet.Build());
        return path;
    }

    /// <summary>The cloud API address in use (tests check it is the local test server).</summary>
    public string DebugCloudUrl() => DatabaseManager.Instance?.CloudBaseUrl ?? "";

    /// <summary>Registers + signs in (debug/test helper; only used against a local test server).</summary>
    public async void DebugRegister(string user, string pass)
    {
        var db = DatabaseManager.Instance;
        if (db == null || !db.CloudBaseUrl.StartsWith("http://127.0.0.1")) return; // never the live server
        await db.RegisterUserAsync(user, pass, pass);
    }

    /// <summary>Signs in (debug/test helper; only used against a local test server).</summary>
    public async void DebugLogin(string user, string pass)
    {
        var db = DatabaseManager.Instance;
        if (db == null || !db.CloudBaseUrl.StartsWith("http://127.0.0.1")) return; // never the live server
        await db.LoginUserAsync(user, pass);
    }

    /// <summary>Signs out (debug/test helper).</summary>
    public void DebugSignOut() => DatabaseManager.Instance?.LogoutUser();

    /// <summary>What the game-over screen said about the last run recorded by DebugRecordRun; "" while it is being sent.</summary>
    public string DebugRunMessage { get; private set; } = "";

    /// <summary>Records a finished Normal run of the Wanderer as Game does (debug/test helper; local test server only).</summary>
    public async void DebugRecordRun(int floor, int kills, double seconds)
    {
        DebugRunMessage = "";
        var db = DatabaseManager.Instance;
        if (db == null || !db.CloudBaseUrl.StartsWith("http://127.0.0.1")) return; // never the live server
        var outcome = await db.RecordCompletedRunAsync(floor, 1, kills, 0, DifficultyMode.Normal, PlayerClass.Wanderer, false, seconds);
        DebugRunMessage = outcome.StatusMessage;
    }

    /// <summary>Starts the Daily Rite of a date (debug/test helper).</summary>
    public void DebugStartDaily(string date) => StartDailyRun(date);

    /// <summary>Records a Daily Rite that began in an older dungeon (debug/test helper; local test server only).</summary>
    public async void DebugRecordOldDaily()
    {
        DebugRunMessage = "";
        var db = DatabaseManager.Instance;
        if (db == null || !db.CloudBaseUrl.StartsWith("http://127.0.0.1")) return;
        var outcome = await db.RecordCompletedRunAsync(1, 1, 5, 0, DifficultyMode.Normal, DailyRite.Hero(DailyRite.Today).Class, false, 60.0,
            DatabaseManager.OldDaily, DailyRite.Seed(DailyRite.Today).ToString(), DailyRite.Today, 1);
        DebugRunMessage = outcome.StatusMessage;
    }

    /// <summary>Finishes today's Daily Rite of a version of the dungeon (debug/test helper; local test server only).</summary>
    public async void DebugRecordDaily(int floor, int contentVersion)
    {
        DebugRunMessage = "";
        var db = DatabaseManager.Instance;
        if (db == null || !db.CloudBaseUrl.StartsWith("http://127.0.0.1")) return;
        var outcome = await db.RecordCompletedRunAsync(floor, 1, 5, 0, DifficultyMode.Normal, DailyRite.Hero(DailyRite.Today).Class, false, 60.0,
            "daily", DailyRite.Seed(DailyRite.Today).ToString(), DailyRite.Today, contentVersion);
        DebugRunMessage = $"{outcome.GlobalRank}|{outcome.StatusMessage}";
    }

    /// <summary>"mode|synced|content version" of the newest run on this PC (debug/test helper).</summary>
    public string DebugLastRecordedRun() => DatabaseManager.Instance?.LastRecordedRun() ?? "";
    public int DebugContentVersion() => ContentVersion.Current;
    /// <summary>The next new run is one of an older dungeon (debug/test helper).</summary>
    public void DebugNextVersion(int version) => _debugVersion = version;
    private int? _debugVersion;
    /// <summary>The other face this run's boss has on a floor, "" for the known one (debug/test helper).</summary>
    public string DebugBossForm(int floor) => BossForms.Here(floor);
    /// <summary>Takes an item out of this run's pool (debug/test helper).</summary>
    public void DebugRemoveItem(string id) => ItemPool.Remove(id);
    public int DebugBestScore() => DatabaseManager.Instance?.CurrentUser?.BestScore ?? -1;

    /// <summary>Runs of the signed-in player that still wait for the cloud (debug/test helper).</summary>
    public int DebugQueuedRuns() => DatabaseManager.Instance?.QueuedRunCount() ?? -1;

    public bool DebugIsSignedIn() => DatabaseManager.Instance?.IsAuthenticated == true;

    /// <summary>"seed|heroSaveKey" of today's Daily Rite as the game computes it (debug/test helper).</summary>
    public string DebugDailyToday() => $"{DailyRite.Today}|{DailyRite.Seed(DailyRite.Today)}|{DailyRite.Hero(DailyRite.Today).SaveKey}";

    /// <summary>Last cloud progress sync: 1 ok, 0 failed, -1 none yet (debug/test helper).</summary>
    public int DebugLastSync() => ProgressionManager.Instance?.LastSyncOk switch { true => 1, false => 0, _ => -1 };

    /// <summary>Answers the guest-merge offer (debug/test helper; the menu shows a dialog).</summary>
    public void DebugResolveGuestMerge(bool merge) => ProgressionManager.Instance?.ResolveGuestMerge(merge);

    /// <summary>Turns the showcase demo profile on or off (debug/test helper; Ctrl+Shift+D on the menu).</summary>
    public void DebugSetDemoMode(bool on) => ProgressionManager.Instance?.SetDemoMode(on);

    /// <summary>Unlocks every hero, item and difficulty for the current profile (demo/jury helper).</summary>
    public void DebugUnlockAll() => ProgressionManager.Instance?.UnlockEverything();

    // ── Phase 7 (Soul Ash, Reliquary, Trials) test helpers ──
    public long DebugAsh() => ProgressionManager.Instance?.AshBalance ?? -1;
    public int DebugRunAsh() => ProgressionManager.Instance?.RunAshEarned ?? -1;
    public void DebugAwardAsh(int n) => ProgressionManager.Instance?.AwardAsh(n);
    public bool DebugBuy(string kind, string id, int cost) => ProgressionManager.Instance?.Buy(kind, id, cost) ?? false;
    public void DebugSetPref(string key, int value) => ProgressionManager.Instance?.SetPref(key, value);
    public bool DebugToggleSeal(string id) => ProgressionManager.Instance?.ToggleSeal(id) ?? false;
    public bool DebugConsecrate(string id) => ProgressionManager.Instance?.Consecrate(id) ?? false;
    public string DebugSkin(string heroId) => ProgressionManager.Instance?.SelectedSkin(heroId)?.Id ?? "";
    public string DebugVestment(string heroId) => ProgressionManager.Instance?.SelectedVestment(heroId)?.Id ?? "";
    /// <summary>The saved run's floor: 0 without one, -1 when it can't be read.</summary>
    public int DebugSavedFloor() => SaveManager.HasSavedRun() ? SaveManager.LoadRun()?.CurrentFloor ?? -1 : 0;
    /// <summary>Waits for the save being written, for tests that open the file themselves.</summary>
    public void DebugFinishSaving() => SaveManager.FinishWriting();
    public bool DebugRunWon() => RunWon;
    /// <summary>The Path the last run opened, "" for none (test helper).</summary>
    public string DebugPathOpened() => ProgressionManager.Instance?.PathOpened?.Id ?? "";
    public int DebugBosses() => ProgressionManager.Instance?.BossesThisRun ?? -1;
    /// <summary>The score of a run in this version of the game; the server has the same formula (debug/test helper).</summary>
    public int DebugRunScore(int floor, int rooms, int kills, int items, int mode, bool won) => DatabaseManager.CalculateRunScore(floor, rooms, kills, items, (DifficultyMode)mode, won);
    public void DebugBossDefeated(int floor) => GameEvents.RaiseBossDefeated("test", floor);
    public void DebugNamedBossDefeated(string name, int floor) => GameEvents.RaiseBossDefeated(name, floor);
    public void DebugOldCounter(string key, long value) => ProgressionManager.Instance?.DebugOldCounter(key, value);
    public void DebugCountDaily(string date) => ProgressionManager.Instance?.CountDailyDate(date);
    public bool DebugAnythingToBuy() => ProgressionManager.Instance?.AnythingLeftToBuy() ?? false;
    /// <summary>The next goals as "id|description" (test helper).</summary>
    public string[] DebugGoals(int n) => ProgressionManager.Instance?.NearestGoals(n).ConvertAll(g => $"{g.Id}|{g.Description}").ToArray() ?? System.Array.Empty<string>();
    public string DebugTrial() => ActiveTrial?.Id ?? "";
    public string DebugBestTitle() => ProgressionManager.Instance?.BestTitle() ?? "";

    /// <summary>A lifetime progression counter (debug/test helper).</summary>
    public long DebugCounter(string key) => ProgressionManager.Instance?.Profile.Counter(key) ?? -1;

    /// <summary>True if the profile has an achievement (debug/test helper).</summary>
    public bool DebugHasAchievement(string id) => ProgressionManager.Instance?.HasAchievement(id) ?? false;

    /// <summary>True if an unlock id is unlocked ("item:x", "char:x", "mode:hard") (debug/test helper).</summary>
    public bool DebugIsUnlocked(string id) => ProgressionManager.Instance?.IsUnlocked(id) ?? true;

    /// <summary>Adds to a progression counter as gameplay would (debug/test helper).</summary>
    public void DebugAddCounter(string key, int amount) => ProgressionManager.Instance?.Add(key, amount);

    /// <summary>Reloads progression from the database, as a restart would (debug/test helper).</summary>
    public void DebugReloadProfile() => ProgressionManager.Instance?.ReloadProfile();

    /// <summary>May an item appear in this run's pools? (debug/test helper)</summary>
    public bool DebugItemAvailableThisRun(string id) => ItemUnlocks.IsAvailable(id);

    /// <summary>Has the profile a completion mark, e.g. "bladesmith:Normal"? (debug/test helper)</summary>
    public bool DebugHasMark(string markId) => ProgressionManager.Instance?.Profile.Marks.Contains(markId) ?? false;

    /// <summary>Database schema version (debug/test helper).</summary>
    public int DebugSchemaVersion() => ProgressionStore.CurrentVersion();

    /// <summary>Every run stored on this PC, oldest first (debug/test helper).</summary>
    public string DebugLastResult() => RunHistory.Last?.FullResult();
    public void DebugSaveNow() { SaveManager.SaveCurrentRun(); SaveManager.FinishWriting(); }
    public bool DebugSavedRunIsWon() => SaveManager.LoadRun() is { IsWon: true };
    public Godot.Collections.Array<Godot.Collections.Dictionary> DebugRunHistory() => RunHistory.DebugAll();

    /// <summary>Makes the database one of an older version again and upgrades it anew (debug/test helper).</summary>
    public void DebugUpgradeFromVersion3() => UpgradeAgain("DROP TABLE RunDamage; DROP TABLE RunRelics; DROP TABLE RunHistory; PRAGMA user_version = 3;");
    /// <summary>Makes the database one of release 4 or 5 with its runs and upgrades it (debug/test helper).</summary>
    public void DebugUpgradeFromVersion4() => UpgradeAgain("""
        DROP TABLE RunDamage;
        ALTER TABLE RunHistory DROP COLUMN Burdens; ALTER TABLE RunHistory DROP COLUMN Synergies; ALTER TABLE RunHistory DROP COLUMN Attack;
        ALTER TABLE RunHistory DROP COLUMN GivenUp; ALTER TABLE RunHistory DROP COLUMN Partial; ALTER TABLE RunHistory DROP COLUMN Wards;
        ALTER TABLE RunHistory DROP COLUMN Coins; ALTER TABLE RunHistory DROP COLUMN Path; PRAGMA user_version = 4;
        """);
    /// <summary>Makes the database one of release 6 with its runs and upgrades it (debug/test helper).</summary>
    public void DebugUpgradeFromVersion5() => UpgradeAgain("ALTER TABLE RunHistory DROP COLUMN Path; PRAGMA user_version = 5;");
    public string DebugRunPath() => RunPath;
    /// <summary>The window's best of a single fight with the chosen hero, "" for none (debug/test helper).</summary>
    public string DebugBestText(string duel, int mode) => BossDuels.Instance.Best(BossDuels.Find(duel), CharacterCatalog.Selected, (DifficultyMode)mode) is { } b ? BossDuels.Text(b.Seconds, b.Hits) : "";
    public bool DebugPathOpen(string heroId) => ProgressionManager.Instance.IsPathOpen(heroId);

    /// <summary>Chooses burdens for the next run, separated by commas, and tells those of this one (debug/test helpers).</summary>
    public void DebugChooseBurdens(string ids) { ChosenBurdens.Clear(); ChosenBurdens.UnionWith(ids.Split(',')); }
    public string DebugRunBurdens() => string.Join(",", RunBurdens);
    public string DebugChosenBurdens() => string.Join(",", BurdenCatalog.Known(ChosenBurdens));
    public void DebugMakeUpRuns(int count) => RunHistory.DebugMakeUp(count);
    public long DebugLooseRunRows() => RunHistory.DebugLoose();
    public void DebugMoveGuestRuns(string to) => RunHistory.MoveGuestRuns(to);

    private static void UpgradeAgain(string back)
    {
        using (var conn = DatabaseManager.Instance.OpenSharedConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = back;
            cmd.ExecuteNonQuery();
        }
        ProgressionStore.Migrate();
    }

    /// <summary>All of the database and the profile in memory as text, and what the last run brought: two of them show whether anything was written (debug/test helper).</summary>
    public string DebugEverything()
    {
        var pm = ProgressionManager.Instance;
        pm.Flush();
        var all = new System.Text.StringBuilder();
        using var conn = DatabaseManager.Instance.OpenSharedConnection();
        var tables = new System.Collections.Generic.List<string>();
        using (var names = conn.CreateCommand())
        {
            names.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";
            using var row = names.ExecuteReader();
            while (row.Read()) tables.Add(row.GetString(0));
        }
        foreach (string table in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT * FROM \"{table}\";";
            using var row = cmd.ExecuteReader();
            var lines = new System.Collections.Generic.List<string>();
            while (row.Read())
            {
                var values = new object[row.FieldCount];
                row.GetValues(values);
                lines.Add(table + " " + string.Join("|", values));
            }
            lines.Sort(System.StringComparer.Ordinal);
            foreach (string line in lines) all.AppendLine(line);
        }
        var p = pm.Profile;
        foreach (var kv in p.Counters) all.AppendLine($"memory {kv.Key}={kv.Value}");
        all.AppendLine($"memory {p.Codex.Count} {p.Marks.Count} {p.Achievements.Count} {p.Unlocks.Count}");
        return all.AppendLine($"run {DebugRunEarned()} {pm.RunAshEarned} {DebugPathOpened()}").ToString();
    }

    /// <summary>Achievements earned this run, comma-separated (debug/test helper).</summary>
    public string DebugRunEarned()
    {
        var ids = new System.Collections.Generic.List<string>();
        if (ProgressionManager.Instance != null) foreach (var a in ProgressionManager.Instance.RunEarned) ids.Add(a.Id);
        return string.Join(",", ids);
    }

    /// <summary>Number of content errors (see ContentValidator); warnings are not counted.</summary>
    public int DebugContentErrorCount() => ContentValidator.ValidateAndReport();

    /// <summary>How many times a GameEvents event was raised ("EnemyKilled", "RunStarted", …).</summary>
    public int DebugEventCount(string eventName) => GameEvents.RaisedCount(eventName);

    /// <summary>Frees what finished fights left behind (debug/test helper).</summary>
    public void DebugCollectGarbage() { System.GC.Collect(); System.GC.WaitForPendingFinalizers(); }

    /// <summary>The run's seed as a decimal string (GDScript can't hold a full ulong).</summary>
    public string DebugRunSeed() => RunRng.Seed.ToString();

    /// <summary>Sets the next run's seed from a decimal string (debug/test helper).</summary>
    public void DebugSetNextSeed(string seed) => NextRunSeed = ulong.TryParse(seed, out var s) ? s : 0;

    /// <summary>Ids that can no longer appear this run, comma-separated (debug/test helper).</summary>
    public string DebugPoolRemoved() => string.Join(",", ItemPool.Removed);

    /// <summary>Draws n items from a fresh pool with a given seed, floor and luck, without touching
    /// the run; returns "id:quality,..." (debug/test helper for pool odds and determinism).</summary>
    public string DebugDrawSequence(string seed, int n, int floor, float luck)
    {
        var pool = new Items.ItemPool();
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(ulong.TryParse(seed, out var s) ? s : 1, "items") };
        var parts = new System.Collections.Generic.List<string>();
        for (int i = 0; i < n; i++)
        {
            pool.Draw(Items.ItemPools.Treasure, floor, luck, rng, out var relic, out var active);
            parts.Add(active != null ? $"{active.Id}:{active.Quality}" : $"{relic.Id}:{relic.Quality}");
        }
        return string.Join(",", parts);
    }

    /// <summary>Share of Rare rolls in n quality rolls at a floor and luck (debug/test helper).</summary>
    public float DebugRareShare(int n, int floor, float luck)
    {
        using var rng = new RandomNumberGenerator { Seed = 12345 };
        int rare = 0;
        for (int i = 0; i < n; i++) if (Items.ItemPool.RollQuality(rng, floor, luck) == Items.ItemQuality.Rare) rare++;
        return rare / (float)n;
    }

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
