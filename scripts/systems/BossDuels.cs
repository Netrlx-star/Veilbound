using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>A boss that can be fought again from the menu, in one of its faces. The ids are permanent: records use them.</summary>
public sealed record BossDuel(string Id, string Name, int Floor, string Form);

/// <summary>
/// "Face them again": one boss in its own room, with the plain hero, as on its floor in a run. Such a fight leaves no trace: nothing is saved, counted
/// or sent, and a saved run waits untouched. Only the best time and the fewest hits are kept, and only on this PC.
/// Lives under GameManager and keeps running while the game is paused.
/// </summary>
public partial class BossDuels : Node
{
    public static BossDuels Instance { get; private set; }

    public static readonly IReadOnlyList<BossDuel> All = new BossDuel[]
    {
        new("veil_goliath", "The Veil Goliath", 1, ""),
        new("quenched_goliath", "The Quenched Goliath", 1, BossForms.Quenched),
        new("shadow_weaver", "The Shadow Weaver", 2, ""),
        new("moulted_weaver", "The Moulted Weaver", 2, BossForms.Moulted),
        new("veil_sovereign", "The Veil Sovereign", 3, "")
    };
    public static BossDuel Find(string id) => All.FirstOrDefault(d => d.Id == id);

    /// <summary>A boss opens with its floor, in both faces: nobody has to wait for the right seed.</summary>
    public static bool IsOpen(BossDuel duel) => ProgressionManager.Instance is { } pm && (pm.DemoMode || pm.Profile.Counter("max_floor") >= duel.Floor);
    public static bool AnyOpen => All.Any(IsOpen);
    /// <summary>The next difficulty the player may choose, or null.</summary>
    public static DifficultyMode? Harder(DifficultyMode mode) =>
        mode < DifficultyMode.Nightmare && ProgressionManager.Instance?.IsModeUnlocked(mode + 1) == true ? mode + 1 : null;
    /// <summary>"0:21 · 1 hit"</summary>
    public static string Text(int seconds, int hits) => $"{seconds / 60}:{seconds % 60:00} · {(hits == 0 ? "unhurt" : hits == 1 ? "1 hit" : $"{hits} hits")}";

    /// <summary>The fight being played, also while its end page is open; null in a run and in the menu.</summary>
    public static BossDuel Active => GameManager.Instance?.ActiveDuel;

    /// <summary>The boss fell and the hero lived. Decided at the blow, so whoever leaves while it falls apart has won.</summary>
    public bool Won { get; private set; }
    /// <summary>Blows that reached the hero, whoever paid for them: health, a Ward or coins.</summary>
    public int Hits { get; private set; }
    /// <summary>From the end of the boss's entrance to its fall, without pauses.</summary>
    public double Seconds => Math.Max(0, (IsInstanceValid(_boss) ? _boss.FightTime : _fellAt) - Bosses.BossBase.IntroSeconds);
    /// <summary>What was left of the boss, 0 to 1.</summary>
    public float BossLeft => BossFell ? 0f : IsInstanceValid(_boss) ? Mathf.Clamp(_boss.Health / _boss.MaxHealth, 0f, 1f) : 1f;
    /// <summary>Also true if the hero fell first, which is no win.</summary>
    public bool BossFell => _fellAt > 0;

    /// <summary>The boss fought last since the game started, for the window.</summary>
    public BossDuel Last { get; private set; }
    /// <summary>The menu opens the window again after this fight.</summary>
    public bool WindowWaits { get; set; }
    public bool HasRoll => _roll != 0;

    private readonly HashSet<string> _onPath = new();   // heroes who fight on their Path here; the Reliquary's choice is another one

    /// <summary>The Path this hero fights on here, null for the hero as ever. Open without the win a run asks for.</summary>
    public HeroPath PathOf(string heroId) => _onPath.Contains(heroId) && ProgressionManager.Instance?.DemoMode != true ? HeroPaths.Of(heroId) : null;
    public void SwitchPath(string heroId) { if (!_onPath.Remove(heroId)) _onPath.Add(heroId); }

    // ── The best of each fight, hero, Path and difficulty ──

    /// <summary>What the last win has beaten.</summary>
    public bool NewTime { get; private set; }
    public bool NewHits { get; private set; }

    /// <summary>Kept as preferences: they may go down, and never leave this PC. One more than the value, because 0 is none.</summary>
    private static string Key(BossDuel duel, CharacterDef hero, string path, DifficultyMode mode, string what) =>
        $"duel_{duel.Id}_{hero.Id}_{(path == "" ? "plain" : path)}_{mode}_{what}";

    /// <summary>Best time in seconds and fewest hits, perhaps of two fights; null before the first win.</summary>
    public (int Seconds, int Hits)? Best(BossDuel duel, CharacterDef hero, DifficultyMode mode)
    {
        if (ProgressionManager.Instance is not { DemoMode: false } pm) return null;
        string path = PathOf(hero.Id)?.Id ?? "";
        long seconds = pm.GetPref(Key(duel, hero, path, mode, "seconds")), hits = pm.GetPref(Key(duel, hero, path, mode, "hits"));
        return seconds > 0 && hits > 0 ? ((int)seconds - 1, (int)hits - 1) : null;
    }

    private void Win(BossDuel duel)
    {
        Won = true;
        if (ProgressionManager.Instance is not { DemoMode: false } pm) return;
        var gm = GameManager.Instance;
        bool Better(string what, int value)
        {
            string key = Key(duel, CharacterCatalog.Selected, gm.RunPath, gm.SelectedDifficulty, what);
            long best = pm.GetPref(key);
            if (best > 0 && value + 1 >= best) return false;
            pm.SetPref(key, value + 1);
            return true;
        }
        NewTime = Better("seconds", (int)Seconds);
        NewHits = Better("hits", Hits);
    }

    private Action _wish;   // asked for while the screen was fading
    private ulong _roll;    // the Mummer's seed: the same kit in every fight, or two faces would be compared with two weapons
    private Bosses.BossBase _boss;
    private double _fellAt;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        GameEvents.HeroHit += (_, _, _, _) => { if (Active != null) Hits++; };
    }

    // ── Starting, again, leaving ──

    public void Start(BossDuel duel) => Do(() => Begin(duel));
    public void Again() { if (Active is { } duel) Start(duel); }
    public void Leave(bool toWindow) => Do(() =>
    {
        WindowWaits = toWindow;
        GetTree().Paused = true;   // the fade lets go again
        GameManager.Instance.ReturnToMenu();
    });

    /// <summary>The fader drops what is asked for while it is busy; here the wish is kept and carried out once.</summary>
    private void Do(Action what)
    {
        _wish = UI.ScreenFader.Busy ? what : null;
        if (_wish == null) what();
    }

    public override void _Process(double delta)
    {
        if (_wish != null && !UI.ScreenFader.Busy) Do(_wish);
    }

    private void Begin(BossDuel duel)
    {
        var gm = GameManager.Instance;
        if (Active != null) GetTree().Paused = true;   // the old room does nothing to the new fight any more; the fade lets go again
        Last = duel;
        Won = NewTime = NewHits = false;
        Hits = 0;
        _boss = null;
        _fellAt = 0;
        bool rolls = CharacterCatalog.Selected.RandomKit;
        if (rolls && gm.NextRunSeed == 0) gm.NextRunSeed = _roll;
        gm.StartDuel(duel);
        if (rolls) _roll = RunRng.Seed;
    }

    /// <summary>The Mummer's next fight comes with another kit.</summary>
    public void RollAnew() => _roll = 0;

    /// <summary>The menu is about to be built, and will look for a saved run.</summary>
    public void BackInMenu()
    {
        _wish = null;
        GameManager.Instance?.EndDuel();
    }

    // ── The fight ──

    /// <summary>The boss of the fight enters.</summary>
    public void Watch(Bosses.BossBase boss)
    {
        var gm = GameManager.Instance;
        int run = gm.RunNumber;
        var duel = Active;
        _boss = boss;
        Hits = 0;   // the old room may have gone on for a moment behind the fade
        boss.EnemyDied += () =>
        {
            _fellAt = boss.FightTime;
            // At the end of this tick: a hero who falls in the same moment has not won
            Callable.From(() => { if (gm.RunNumber == run && Player.PlayerController.Instance is { Stats.CurrentHealth: > 0 }) Win(duel); }).CallDeferred();
        };
        boss.FinaleEnded += () => { if (gm.RunNumber == run) gm.FinishDuel(); };
    }

    // ── For tests ──
    public void DebugStart(string id) => Start(Find(id));
    public string DebugActive() => Active?.Id ?? "";
    public static string[] DebugIds() => All.Select(d => d.Id).ToArray();
}
