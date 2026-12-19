using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Meta-progression: lifetime counters, achievements, unlocks, codex and completion marks for the
/// current profile (guest or signed-in account). Listens to GameEvents, so no gameplay code knows
/// about achievements. Writes are batched (room clear, floor change, run end, quit); achievements
/// and unlocks are saved at once.
///
/// Unlocks only change what a run can contain at the next run start (a snapshot is taken when a
/// run begins), so earning something mid-run never changes that run's seeded items.
/// </summary>
public partial class ProgressionManager : Node
{
    public static ProgressionManager Instance { get; private set; }

    public ProfileProgress Profile { get; private set; } = new();

    /// <summary>Achievements earned during the current/last run (for the run-end cards).</summary>
    public List<AchievementDef> RunEarned { get; } = new();

    private static readonly HashSet<string> LockedByDefault = AchievementCatalog.LockedByDefault();
    private readonly Dictionary<string, List<AchievementDef>> _byCounter = new();
    private HashSet<string> _runUnlocks;   // snapshot taken at run start

    // Dirty rows waiting for Flush()
    private readonly HashSet<string> _dirtyCounters = new(), _dirtyUnlocks = new(), _dirtyAchievements = new(),
                                     _dirtyCodex = new(), _dirtyMarks = new();

    // Per-floor/run tracking
    private bool _hitThisFloor;
    private readonly HashSet<Vector2I> _secretsThisFloor = new();

    // In-run toast queue
    private readonly Queue<(string Title, string Subtitle, Color Color)> _toasts = new();
    private double _toastCooldown;
    public const double ToastGap = 3.4;

    public override void _Ready()
    {
        Instance = this;
        foreach (var a in AchievementCatalog.All)
        {
            if (!_byCounter.TryGetValue(a.CounterKey, out var list)) _byCounter[a.CounterKey] = list = new();
            list.Add(a);
        }

        ProgressionStore.Migrate();
        LoadProfile();
        if (DatabaseManager.Instance != null)
            DatabaseManager.Instance.AuthStateChanged += OnAuthChanged;

        GameEvents.RunStarted += OnRunStarted;
        GameEvents.RunEnded += OnRunEnded;
        GameEvents.FloorReached += OnFloorReached;
        GameEvents.RoomCleared += _ => Flush();
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.BossDefeated += OnBossDefeated;
        GameEvents.PlayerDamaged += (_, _) => _hitThisFloor = true;
        GameEvents.WardBroken += () => _hitThisFloor = true;
        GameEvents.RelicAcquired += OnRelicAcquired;
        GameEvents.ActiveItemAcquired += a => SeeCodex("active:" + a.Id);
        GameEvents.SynergyActivated += OnSynergyActivated;
        GameEvents.ShopPurchase += (_, _) => Add("purchases");
        GameEvents.ProjectileDeflected += () => Add("deflects");
    }

    public override void _ExitTree() => Flush();

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Flush();
    }

    public override void _Process(double delta)
    {
        if (_toastCooldown > 0) _toastCooldown -= delta;
        if (_toastCooldown > 0 || _toasts.Count == 0) return;
        if (GameManager.Instance?.IsRunActive != true) { _toasts.Clear(); return; } // outside a run: the cards/window show it
        var hud = UI.HUD.Instance;
        if (hud == null || !IsInstanceValid(hud) || !hud.IsInsideTree()) return; // keep it for the next run screen
        var (title, subtitle, color) = _toasts.Dequeue();
        hud.ShowEscalationBanner(title, subtitle, color);
        AudioManager.Instance?.PlaySfx(SfxType.ItemFanfare, 0.0f, -6.0f);
        _toastCooldown = ToastGap;
    }

    // ══════════════════════════════════════════════
    //  PROFILE
    // ══════════════════════════════════════════════

    /// <summary>
    /// Showcase demo: a separate "demo" profile with everything unlocked, so presenting the game never
    /// touches the player's real progress, and demo runs aren't recorded on the leaderboards.
    /// </summary>
    public bool DemoMode { get; private set; }

    public void SetDemoMode(bool on)
    {
        if (on == DemoMode) return;
        Flush();
        DemoMode = on;
        LoadProfile();
        if (on) UnlockEverything();
    }

    public static string CurrentProfileKey()
    {
        if (Instance?.DemoMode == true) return "demo";
        var user = DatabaseManager.Instance?.CurrentUser;
        return user != null ? $"user:{user.Id}" : "guest";
    }

    private void OnAuthChanged()
    {
        if (CurrentProfileKey() == Profile.ProfileKey)
        {
            // Same profile, but the cloud may have just come online: sync once per session
            if (!_syncedThisSession) SyncWithCloud();
            return;
        }
        Flush();
        LoadProfile();
        _syncedThisSession = false;
        OfferGuestMerge();
        SyncWithCloud();
    }

    // ══════════════════════════════════════════════
    //  CLOUD SYNC AND GUEST MERGE
    // ══════════════════════════════════════════════

    private bool _syncing, _syncedThisSession, _merging;

    /// <summary>Result of the last sync attempt (null = none yet). For the account window and tests.</summary>
    public bool? LastSyncOk { get; private set; }

    /// <summary>Offered once per account on this device when guest progress exists: (achievements, runs).</summary>
    public event System.Action<int, long> GuestMergeOffered;

    /// <summary>
    /// Two-way merge with the cloud: sends everything this profile has, receives the union from all
    /// devices. Signed-in accounts only (not guests or the demo profile). Values only grow, so a failed
    /// or repeated sync is harmless; the next run end or sign-in tries again.
    /// </summary>
    public async void SyncWithCloud()
    {
        var db = DatabaseManager.Instance;
        if (_syncing || DemoMode || db?.CurrentUser == null || !db.IsCloudConfigured || string.IsNullOrEmpty(db.CloudSessionToken)) return;
        _syncing = true;
        Flush();
        string key = Profile.ProfileKey;
        var res = await CloudApiClient.SyncProgressAsync(db.CloudBaseUrl, db.CloudSessionToken, ToDto(Profile));
        _syncing = false;
        LastSyncOk = res.Success;
        if (!res.Success || res.Payload?.Progress == null || Profile.ProfileKey != key) return;
        _syncedThisSession = true;
        MergeIn(res.Payload.Progress);
        GameEvents.RaiseProgressSynced();
    }

    private static CloudProgressDto ToDto(ProfileProgress p)
    {
        var dto = new CloudProgressDto
        {
            Unlocks = new List<string>(p.Unlocks),
            Codex = new List<string>(p.Codex),
            Marks = new List<string>(p.Marks),
            Achievements = new Dictionary<string, string>(p.Achievements),
        };
        foreach (var kv in p.Counters)
            if (kv.Key != "grandfathered" && !kv.Key.StartsWith("guest_merge")) dto.Counters[kv.Key] = kv.Value;
        return dto;
    }

    /// <summary>Adds another copy of progress into this profile: union of sets, larger counter values.
    /// Merged achievements grant their rewards but don't pop up or count as earned this run.</summary>
    public void MergeIn(CloudProgressDto other)
    {
        if (other == null) return;
        _merging = true;
        foreach (var kv in other.Achievements ?? new())
            if (AchievementCatalog.Find(kv.Key) is { } a && !HasAchievement(a.Id))
            {
                Profile.Achievements[a.Id] = kv.Value;
                _dirtyAchievements.Add(a.Id);
                foreach (var r in a.Rewards) Unlock(r);
            }
        foreach (var u in other.Unlocks ?? new()) Unlock(u);
        foreach (var m in other.Marks ?? new()) Mark(m);
        foreach (var c in other.Codex ?? new()) SeeCodex(c);
        foreach (var kv in other.Counters ?? new()) SetMax(kv.Key, kv.Value);
        _merging = false;
        Flush();
    }

    private void OfferGuestMerge()
    {
        if (DemoMode || !Profile.ProfileKey.StartsWith("user:") || Profile.Counter("guest_merge_done") > 0) return;
        var guest = ProgressionStore.Load("guest");
        long runs = guest.Counter("runs");
        if (guest.Achievements.Count == 0 && runs == 0) return;
        GuestMergeOffered?.Invoke(guest.Achievements.Count, runs);
    }

    /// <summary>Answer to the guest-merge offer: merge (or not) and never ask again for this account.</summary>
    public void ResolveGuestMerge(bool merge)
    {
        if (merge) MergeIn(ToDto(ProgressionStore.Load("guest")));
        SetMax("guest_merge_done", 1);
        Flush();
        if (merge) SyncWithCloud();
    }

    /// <summary>Reloads the profile from the database (after a sign-in, or in tests).</summary>
    public void ReloadProfile() { Flush(); LoadProfile(); }

    private void LoadProfile()
    {
        Profile = ProgressionStore.Load(CurrentProfileKey());
        Grandfather();
    }

    /// <summary>Players who already won before the ladder existed keep Hard / Nightmare.</summary>
    private void Grandfather()
    {
        if (Profile.Counter("grandfathered") > 0) return;
        var user = DatabaseManager.Instance?.CurrentUser;
        if (user != null)
        {
            var (anyWin, hardWin) = DatabaseManager.Instance.GetVictoryHistory(user.Id);
            if (anyWin) Unlock("mode:hard");
            if (hardWin) Unlock("mode:nightmare");
        }
        SetMax("grandfathered", 1);
        Flush();
    }

    // ══════════════════════════════════════════════
    //  QUERIES
    // ══════════════════════════════════════════════

    public bool IsUnlocked(string unlockId) => !LockedByDefault.Contains(unlockId) || Profile.Unlocks.Contains(unlockId);

    public bool IsHeroUnlocked(CharacterDef hero) => hero == null || IsUnlocked("char:" + hero.Id);

    public bool IsModeUnlocked(DifficultyMode mode) => mode switch
    {
        DifficultyMode.Hard => IsUnlocked("mode:hard"),
        DifficultyMode.Nightmare => IsUnlocked("mode:nightmare"),
        _ => true
    };

    /// <summary>May this item appear in the current run's pools? Uses the run-start snapshot.</summary>
    public bool IsItemAvailableThisRun(string itemId)
    {
        string key = "item:" + itemId;
        if (!LockedByDefault.Contains(key)) return true;
        return (_runUnlocks ?? Profile.Unlocks).Contains(key);
    }

    public bool HasAchievement(string id) => Profile.Achievements.ContainsKey(id);

    /// <summary>(current, target) for an achievement's counter, current capped at target.</summary>
    public (long Current, long Target) Progress(AchievementDef a)
    {
        long cur = HasAchievement(a.Id) ? a.Target : System.Math.Min(a.Target, Profile.Counter(a.CounterKey));
        return (cur, a.Target);
    }

    /// <summary>The unearned achievements closest to done (by share of target), for the run-end screen.</summary>
    public List<AchievementDef> NearestGoals(int count)
    {
        var open = new List<AchievementDef>();
        foreach (var a in AchievementCatalog.All)
            if (!HasAchievement(a.Id) && a.ShowsProgress && Profile.Counter(a.CounterKey) > 0) open.Add(a);
        open.Sort((x, y) => (Progress(y).Current / (double)y.Target).CompareTo(Progress(x).Current / (double)x.Target));
        if (open.Count > count) open.RemoveRange(count, open.Count - count);
        return open;
    }

    public bool HasMark(string heroId, DifficultyMode mode) => Profile.Marks.Contains($"{heroId}:{mode}");

    /// <summary>"Kill 20 burning enemies (7/20)" — how to unlock a locked hero.</summary>
    public string HeroUnlockHint(CharacterDef hero)
    {
        var a = AchievementCatalog.GrantingAchievement("char:" + hero.Id);
        if (a == null) return "";
        var (cur, target) = Progress(a);
        return a.ShowsProgress ? $"{a.Description} ({cur}/{target})" : a.Description;
    }

    public string ModeUnlockHint(DifficultyMode mode)
    {
        var a = AchievementCatalog.GrantingAchievement(mode == DifficultyMode.Hard ? "mode:hard" : "mode:nightmare");
        return a?.Description ?? "";
    }

    // ══════════════════════════════════════════════
    //  EVENT HANDLERS
    // ══════════════════════════════════════════════

    private void OnRunStarted(CharacterDef hero, DifficultyMode mode, bool continued)
    {
        _runUnlocks = new HashSet<string>(Profile.Unlocks);
        // The Daily Rite is the same run for everyone: every item is in its pool
        if (GameManager.Instance?.IsDailyRun == true) _runUnlocks.UnionWith(LockedByDefault);
        _hitThisFloor = continued; // a continued floor might already have been hit
        _secretsThisFloor.Clear();
        if (!continued) RunEarned.Clear();
    }

    private void OnFloorReached(int floor)
    {
        _hitThisFloor = false;
        _secretsThisFloor.Clear();
        SetMax("max_floor", floor);
        Flush();
    }

    private void OnRoomEntered(int x, int y, int type)
    {
        SetMax("max_floor", GameManager.Instance?.CurrentFloor ?? 1);
        if (type == RoomManager.SecretRoomType && _secretsThisFloor.Add(new Vector2I(x, y))) Add("secrets_found");
    }

    private void OnEnemyKilled(Enemies.BaseEnemy enemy)
    {
        Add("kills");
        if (enemy?.StatusManager != null && enemy.StatusManager.HasEffect(Enemies.StatusEffectType.Burn)) Add("burning_kills");
    }

    private void OnBossDefeated(string bossName, int floor)
    {
        if (floor == 1)
        {
            Add("boss_floor1");
            if ((GameManager.Instance?.RunElapsedSeconds ?? 999) <= 240.0) Add("swift_floor1");
        }
        if (!_hitThisFloor) Add("unscarred_floors");
        Flush();
    }

    private void OnRelicAcquired(Items.ItemData item)
    {
        SeeCodex("relic:" + item.Id);
        if ((item.Tags & Items.ItemTags.Curse) != 0) Add("bargains");
    }

    private void OnSynergyActivated(Items.SynergyData syn)
    {
        SeeCodex("syn:" + syn.Id);
        if (syn.IsTransformation) Add("transformations");
    }

    private void OnRunEnded(bool victory, int floor)
    {
        _toasts.Clear();
        SetMax("max_floor", floor);
        Add("runs");
        if (victory)
        {
            var gm = GameManager.Instance;
            var hero = CharacterCatalog.Get(gm?.SelectedClass ?? PlayerClass.Wanderer);
            var mode = gm?.SelectedDifficulty ?? DifficultyMode.Normal;
            Add("wins");
            Add("wins_" + hero.Id);
            if (mode >= DifficultyMode.Hard) Add("wins_hard");
            if (mode >= DifficultyMode.Nightmare) Add("wins_nightmare");
            // Completion marks: a higher mark also awards the lower ones
            for (var m = DifficultyMode.Normal; m <= mode; m++) Mark($"{hero.Id}:{m}");
        }
        else Add("deaths");
        if (GameManager.Instance?.IsDailyRun == true) Add("daily_runs");
        Flush();
        SyncWithCloud();
    }

    // ══════════════════════════════════════════════
    //  COUNTERS, ACHIEVEMENTS, UNLOCKS
    // ══════════════════════════════════════════════

    public void Add(string key, long amount = 1) => SetCounter(key, Profile.Counter(key) + amount);

    public void SetMax(string key, long value)
    {
        if (value > Profile.Counter(key)) SetCounter(key, value);
    }

    private void SetCounter(string key, long value)
    {
        Profile.Counters[key] = value;
        _dirtyCounters.Add(key);
        CheckAchievements(key);
    }

    private void SeeCodex(string entry)
    {
        if (!Profile.Codex.Add(entry)) return;
        _dirtyCodex.Add(entry);
        // Distinct-discovery counters follow the codex
        int relics = 0, syns = 0;
        foreach (var e in Profile.Codex)
        {
            if (e.StartsWith("relic:")) relics++;
            else if (e.StartsWith("syn:")) syns++;
        }
        SetMax("relics_distinct", relics);
        SetMax("synergies_distinct", syns);
    }

    private void Mark(string markId)
    {
        if (Profile.Marks.Add(markId)) _dirtyMarks.Add(markId);
    }

    private void CheckAchievements(string counterKey)
    {
        if (!_byCounter.TryGetValue(counterKey, out var list)) return;
        long value = Profile.Counter(counterKey);
        foreach (var a in list)
            if (!HasAchievement(a.Id) && value >= a.Target) Earn(a);
    }

    private void Earn(AchievementDef a)
    {
        Profile.Achievements[a.Id] = System.DateTime.UtcNow.ToString("o");
        _dirtyAchievements.Add(a.Id);
        foreach (var r in a.Rewards) Unlock(r);
        if (_merging) { Flush(); return; }   // came from another device: no pop-up, not "this run"
        RunEarned.Add(a);
        GameEvents.RaiseAchievementEarned(a);

        var rewards = new List<string>();
        foreach (var r in a.Rewards) rewards.Add(AchievementCatalog.RewardName(r));
        // Pop-ups only during play; run-end achievements appear on the run-end cards instead
        if (GameManager.Instance?.IsRunActive == true) _toasts.Enqueue(($"ACHIEVEMENT · {a.Name.ToUpper()}",
                         $"{a.Description}\nUnlocked: {string.Join(", ", rewards)}",
                         new Color(1.0f, 0.82f, 0.35f)));
        Flush();
    }

    private void Unlock(string unlockId)
    {
        if (Profile.Unlocks.Add(unlockId)) _dirtyUnlocks.Add(unlockId);
    }

    /// <summary>Unlocks every hero, item and difficulty without awarding achievements (demo/jury profile).</summary>
    public void UnlockEverything()
    {
        foreach (var u in LockedByDefault) Unlock(u);
        _runUnlocks = null;
        Flush();
    }

    /// <summary>Writes every changed row to the database.</summary>
    public void Flush()
    {
        if (_dirtyCounters.Count + _dirtyUnlocks.Count + _dirtyAchievements.Count + _dirtyCodex.Count + _dirtyMarks.Count == 0) return;
        ProgressionStore.Save(Profile, _dirtyUnlocks, _dirtyAchievements, _dirtyCounters, _dirtyCodex, _dirtyMarks);
        _dirtyCounters.Clear(); _dirtyUnlocks.Clear(); _dirtyAchievements.Clear(); _dirtyCodex.Clear(); _dirtyMarks.Clear();
    }
}
