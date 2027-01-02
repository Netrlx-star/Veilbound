using Godot;
using System.Collections.Generic;
using System.Linq;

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
    /// <summary>The Path that the last run opened with its hero's first win, or null.</summary>
    public HeroPath PathOpened { get; private set; }

    private HashSet<string> _runUnlocks;   // snapshot taken at run start
    private HashSet<string> _runSeals;
    private int _bossesThisRun;
    /// <summary>Bosses beaten in this run; saved with it, because each pays Soul Ash at the end.</summary>
    public int BossesThisRun => _bossesThisRun;
    /// <summary>What closing the game does to them (debug/test helper).</summary>
    public void DebugForgetBosses() => _bossesThisRun = 0;

    private HashSet<string> CurrentSeals()
    {
        var set = new HashSet<string>();
        foreach (var kv in Profile.Counters) if (kv.Key.StartsWith("pref_seal_") && kv.Value > 0) set.Add(kv.Key[10..]);
        return set;
    }

    // Dirty rows waiting for Flush()
    private readonly HashSet<string> _dirtyCounters = new(), _dirtyUnlocks = new(), _dirtyAchievements = new(),
                                     _dirtyCodex = new(), _dirtyMarks = new();

    // Per-floor/run tracking
    private bool _hitThisFloor, _heartThisRun, _healthLostInRoom;
    private readonly Queue<ulong> _recentKills = new();
    private double _coinPoll;
    private readonly HashSet<Vector2I> _secretsThisFloor = new();

    // In-run toast queue
    private readonly Queue<(string Title, string Subtitle, Color Color)> _toasts = new();
    private double _toastCooldown;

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
        GameEvents.PlayerDamaged += (lost, _) => { _hitThisFloor = true; if (lost > 0) _healthLostInRoom = true; };
        GameEvents.WardBroken += () => _hitThisFloor = true;
        GameEvents.RelicAcquired += OnRelicAcquired;
        GameEvents.ActiveItemAcquired += a => { if (Counting) SeeCodex("active:" + a.Id); };
        GameEvents.SynergyActivated += OnSynergyActivated;
        GameEvents.ShopPurchase += (_, _) => Add("purchases");
        GameEvents.ProjectileDeflected += () => { if (Counting) Add("deflects"); };
        GameEvents.ObstacleDestroyed += _ => { if (Counting) Add("obstacles"); };
        GameEvents.ActiveItemUsed += a => { if (Counting && a.Type == Items.ActiveItemType.BloodRitual) Add("dagger_uses"); };
        GameEvents.TrinketAcquired += t => SeeCodex("trinket:" + t.Id);
        GameEvents.OmenUsed += o => SeeCodex("omen:" + o.Id);
        GameEvents.PickupCollected += (type, _) => { if (type == Items.ConsumableType.Heart) _heartThisRun = true; };
        GameEvents.RoomCleared += _ => { if (Player.PlayerController.Instance?.Stats.CurrentHealth == 1) Add("last_breath"); };
    }

    /// <summary>A boss fought again from the menu brings nothing. Asked where play is counted, not in Add: the cloud's answers and purchases use that too.</summary>
    private static bool Counting => BossDuels.Active == null;

    public override void _ExitTree() => Flush();

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Flush();
    }

    public override void _Process(double delta)
    {
        // Hoarder: the most coins held at once
        _coinPoll -= delta;
        if (_coinPoll <= 0)
        {
            _coinPoll = 0.25;
            if (Counting && GameManager.Instance?.IsRunActive == true && Player.PlayerController.Instance?.Stats is { } ps) SetMax("max_coins", ps.Coins);
        }
        if (_toastCooldown > 0) _toastCooldown -= delta;
        if (_toastCooldown > 0 || _toasts.Count == 0) return;
        if (GameManager.Instance?.IsRunActive != true) { _toasts.Clear(); return; } // outside a run: the cards/window show it
        var hud = UI.HUD.Instance;
        if (hud == null || !IsInstanceValid(hud) || !hud.IsInsideTree()) return; // keep it for the next run screen
        var (title, subtitle, color) = _toasts.Dequeue();
        hud.ShowEscalationBanner(title, subtitle, color);
        AudioManager.Instance?.PlaySfx(SfxType.ItemFanfare, 0.0f, -6.0f);
        _toastCooldown = UI.HUD.BannerSeconds(title, subtitle) + 0.8;   // with the fades
    }

    // ══════════════════════════════════════════════
    //  PROFILE
    // ══════════════════════════════════════════════

    /// <summary>
    /// Showcase demo: a separate "demo" profile with everything unlocked, so presenting the game never
    /// touches the player's real progress, and demo runs aren't recorded on the leaderboards.
    /// </summary>
    public bool DemoMode { get; private set; }
    public event System.Action DemoModeChanged;

    public void SetDemoMode(bool on)
    {
        if (on == DemoMode) return;
        Flush();
        DemoMode = on;
        LoadProfile();
        if (on) UnlockEverything();
        if (on) SettingsManager.Instance?.BeginDemo(); else SettingsManager.Instance?.EndDemo();
        DemoModeChanged?.Invoke();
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
            if (kv.Key != "grandfathered" && !kv.Key.StartsWith("guest_merge") && !kv.Key.StartsWith("pref_")) dto.Counters[kv.Key] = kv.Value;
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
        CountDerived();
        _merging = false;
        PayOwedAsh();   // after the counters: the larger total of two devices must not swallow it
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
        if (merge)
        {
            MergeIn(ToDto(ProgressionStore.Load("guest")));
            RunHistory.MoveGuestRuns(Profile.ProfileKey);
        }
        SetMax("guest_merge_done", 1);
        Flush();
        if (merge) SyncWithCloud();
    }

    /// <summary>Reloads the profile from the database (after a sign-in, or in tests).</summary>
    public void ReloadProfile() { Flush(); LoadProfile(); }

    /// <summary>The developer's testing account: signing in to it unlocks every hero, item and difficulty.</summary>
    private const string TesterAccount = "Netrlx";

    private void LoadProfile()
    {
        GameManager.Instance?.ChosenBurdens.Clear();   // another player
        Profile = ProgressionStore.Load(CurrentProfileKey());
        Grandfather();
        // Rewards can change between versions: earned achievements always grant their current rewards
        foreach (var id in new List<string>(Profile.Achievements.Keys))
            if (AchievementCatalog.Find(id) is { } a) foreach (var r in a.Rewards) Unlock(r);
        // Whoever won before the achievements existed has Hard without "Veil Piercer"
        if (Profile.Unlocks.Contains("mode:hard")) Unlock("mode:trials");
        CatchUp();
        if (!DemoMode && TesterAccount.Equals(DatabaseManager.Instance?.CurrentUser?.Username, System.StringComparison.OrdinalIgnoreCase))
            UnlockEverything();
        Flush();
    }

    private int _owedAsh;   // for achievements earned quietly, which no other device has paid

    private void PayOwedAsh()
    {
        int owed = _owedAsh;
        _owedAsh = 0;
        AwardAsh(owed);
    }

    /// <summary>Achievements added after a profile reached their target: earned at the next start and paid, without a
    /// pop-up and not as part of a run (a counter is otherwise only checked when it changes).</summary>
    private void CatchUp()
    {
        _merging = true;
        CountDerived();
        foreach (var key in _byCounter.Keys) CheckAchievements(key);
        _merging = false;
        PayOwedAsh();
    }

    /// <summary>Counters that follow from other saved things: marks, won Trials, untouched bosses.</summary>
    private void CountDerived()
    {
        int normal = 0, hard = 0, trials = 0, untouched = 0;
        foreach (var h in CharacterCatalog.All)
        {
            if (HasMark(h.Id, DifficultyMode.Normal)) normal++;
            if (HasMark(h.Id, DifficultyMode.Hard)) hard++;
        }
        foreach (var t in MetaCatalog.Trials) if (Profile.Counter("trial_" + t.Id) > 0) trials++;
        foreach (var b in BossIds.Values) if (Profile.Counter("untouched_" + b) > 0) untouched++;
        SetMax("normal_marks", normal);
        SetMax("hard_marks", hard);
        SetMax("trials_won", trials);
        SetMax("bosses_untouched", untouched);
        if (Profile.Counter("daily_runs") > 0) SetMax("daily_days", 1);   // from before days were counted
    }

    private static readonly Dictionary<string, string> BossIds = new()
    {
        [Bosses.BossEnemy.BossName] = "veil_goliath",
        [Bosses.ShadowWeaverBoss.BossName] = "shadow_weaver",
        [Bosses.VeilSovereignBoss.BossName] = "veil_sovereign",
    };

    /// <summary>A Daily Rite counts once per date. The last date is kept as days since 1970, because the
    /// server caps counters at ten million (20261226 would be cut).</summary>
    public void CountDailyDate(string date)
    {
        if (!System.DateTime.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var day)) return;
        long n = (long)(day - System.DateTime.UnixEpoch).TotalDays;
        if (n <= Profile.Counter("daily_last")) return;
        SetMax("daily_last", n);
        Add("daily_days");
    }

    /// <summary>A profile from an older version: the counter is there, but nothing was checked (test helper).</summary>
    public void DebugOldCounter(string key, long value)
    {
        Profile.Counters[key] = value;
        _dirtyCounters.Add(key);
        Flush();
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

    public bool IsUnlocked(string unlockId) => !LockedByDefault.Contains(unlockId) || Profile.Unlocks.Contains(unlockId)
        || (unlockId.StartsWith("item:") && Profile.Counter("consecrated_" + unlockId[5..]) > 0);

    // ══════════════════════════════════════════════
    //  SOUL ASH AND THE RELIQUARY
    // ══════════════════════════════════════════════

    /// <summary>Soul Ash to spend. Stored as two totals that only grow (earned, spent), so syncing
    /// between devices can never create or destroy Ash out of order.</summary>
    /// <summary>The best title earned (shown beside the account name), or null.</summary>
    public string BestTitle()
    {
        foreach (var id in AchievementCatalog.TitlesBestFirst)
            if (Profile.Unlocks.Contains("title:" + id)) return AchievementCatalog.TitleName(id);
        return null;
    }

    public long AshBalance => Profile.Counter("ash_earned") - Profile.Counter("ash_spent");

    /// <summary>Soul Ash earned by the last finished run (shown on the run-end screen).</summary>
    public int RunAshEarned { get; private set; }

    public void AwardAsh(int amount) { if (amount > 0) Add("ash_earned", amount); }

    public bool TrySpendAsh(int cost)
    {
        if (cost < 0 || AshBalance < cost) return false;
        Add("ash_spent", cost);
        Flush();
        return true;
    }

    public long GetPref(string key) => Profile.Counter("pref_" + key);

    /// <summary>A local choice (vestment, skin, seal): may go up or down; not synced.</summary>
    public void SetPref(string key, long value)
    {
        Profile.Counters["pref_" + key] = value;
        _dirtyCounters.Add("pref_" + key);
        Flush();
    }

    public bool IsBought(string kind, string id) => Profile.Counter($"bought_{kind}_{id}") > 0;

    /// <summary>Buys a Reliquary entry once (vestment or skin). False if already owned or too poor.</summary>
    public bool Buy(string kind, string id, int cost)
    {
        if (IsBought(kind, id) || !TrySpendAsh(cost)) return false;
        SetMax($"bought_{kind}_{id}", 1);
        Flush();
        return true;
    }

    /// <summary>The vestment chosen for a hero (null = the standard kit). Only owned vestments count.</summary>
    public VestmentDef SelectedVestment(string heroId)
    {
        var list = MetaCatalog.VestmentsFor(heroId);
        long i = GetPref("vest_" + heroId);
        if (i < 1 || i > list.Count) return null;
        var v = list[(int)i - 1];
        return IsBought("vest", v.Id) ? v : null;
    }

    /// <summary>The hero's Path may be walked: after the first win with them. The jury's profile plays the plain heroes.</summary>
    public bool IsPathOpen(string heroId) => !DemoMode && (HasMark(heroId, DifficultyMode.Normal) || GetPref("paths_open") > 0);
    /// <summary>The Path chosen for a hero, null for the hero as ever.</summary>
    public HeroPath SelectedPath(string heroId) => GetPref("path_" + heroId) > 0 && IsPathOpen(heroId) ? HeroPaths.Of(heroId) : null;

    public bool IsSkinAvailable(string heroId, SkinDef skin) =>
        skin.Id == "default" || (skin.RequiredMark is { } m ? HasMark(heroId, m) : IsBought("skin", skin.Id));

    /// <summary>The palette chosen for a hero (Default if the choice isn't available).</summary>
    public SkinDef SelectedSkin(string heroId)
    {
        long i = GetPref("skin_" + heroId);
        if (i < 0 || i >= MetaCatalog.Skins.Count) return MetaCatalog.Skins[0];
        var s = MetaCatalog.Skins[(int)i];
        return IsSkinAvailable(heroId, s) ? s : MetaCatalog.Skins[0];
    }

    // ── Pool curation: seal up to 5 unlocked items out of the pools, or consecrate a locked one ──
    public bool IsSealed(string itemId) => GetPref("seal_" + itemId) > 0;

    public int SealCount()
    {
        int n = 0;
        foreach (var kv in Profile.Counters) if (kv.Key.StartsWith("pref_seal_") && kv.Value > 0) n++;
        return n;
    }

    /// <summary>Seals or unseals an item (max 5 sealed). Returns the new state.</summary>
    public bool ToggleSeal(string itemId)
    {
        if (IsSealed(itemId)) { SetPref("seal_" + itemId, 0); return false; }
        if (SealCount() >= MetaCatalog.MaxSeals) return false;
        SetPref("seal_" + itemId, 1);
        return true;
    }

    /// <summary>Pays Soul Ash to unlock a locked item early.</summary>
    public bool Consecrate(string itemId)
    {
        if (IsUnlocked("item:" + itemId) || !TrySpendAsh(MetaCatalog.ConsecrateCost)) return false;
        SetMax("consecrated_" + itemId, 1);
        Flush();
        return true;
    }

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
        // Sealed items stay out (not in the Daily Rite, which ignores curation)
        if ((_runSeals ?? CurrentSeals()).Contains(itemId)) return false;
        if (!LockedByDefault.Contains(key)) return true;
        return (_runUnlocks ?? Profile.Unlocks).Contains(key) || Profile.Counter("consecrated_" + itemId) > 0;
    }

    public bool HasAchievement(string id) => Profile.Achievements.ContainsKey(id);

    /// <summary>(current, target) for an achievement's counter, current capped at target.</summary>
    public (long Current, long Target) Progress(AchievementDef a)
    {
        long cur = HasAchievement(a.Id) ? a.Target : System.Math.Min(a.Target, Profile.Counter(a.CounterKey));
        return (cur, a.Target);
    }

    /// <summary>What to do next, for the run-end screen: the unearned achievements closest to done (by share
    /// of target), then a hero's next mark, an open Trial, the next depth. Never empty.</summary>
    public List<AchievementDef> NearestGoals(int count)
    {
        var open = new List<AchievementDef>();
        foreach (var a in AchievementCatalog.All)
            if (!HasAchievement(a.Id) && a.ShowsProgress && Profile.Counter(a.CounterKey) > 0) open.Add(a);
        open.Sort((x, y) => (Progress(y).Current / (double)y.Target).CompareTo(Progress(x).Current / (double)x.Target));
        foreach (var goal in Suggestions())
        {
            if (open.Count >= count) break;
            if (goal != null && !open.Exists(o => o.Id == goal.Id)) open.Add(goal);
        }
        if (open.Count > count) open.RemoveRange(count, open.Count - count);
        return open;
    }

    private IEnumerable<AchievementDef> Suggestions()
    {
        yield return NextMark();
        yield return NextTrial();
        long deepest = System.Math.Max(1, Profile.Counter("max_floor"));
        AchievementDef depth = null;
        foreach (var a in AchievementCatalog.All)
            if (a.CounterKey == "max_floor" && !HasAchievement(a.Id) && (depth == null || a.Target < depth.Target)) depth = a;
        yield return depth ?? new AchievementDef { Id = "goal_depth", Name = "Deeper", Description = $"Reach floor {deepest + 1}", Brings = "your deepest descent" };
        foreach (var a in AchievementCatalog.All) if (!HasAchievement(a.Id)) yield return a;
    }

    /// <summary>The first missing mark, for the chosen hero if possible, on a difficulty that is open.</summary>
    private AchievementDef NextMark()
    {
        var chosen = CharacterCatalog.Get(GameManager.Instance?.SelectedClass ?? PlayerClass.Wanderer);
        var heroes = new List<CharacterDef> { chosen };
        foreach (var h in CharacterCatalog.All) if (h != chosen) heroes.Add(h);
        for (var mode = DifficultyMode.Normal; mode <= DifficultyMode.Nightmare; mode++)
        {
            if (!IsModeUnlocked(mode)) break;
            foreach (var h in heroes)
            {
                if (!IsHeroUnlocked(h) || HasMark(h.Id, mode)) continue;
                if (mode == DifficultyMode.Normal && AchievementCatalog.Find(h.Id + "_mark") is { } first && !HasAchievement(first.Id)) return first;
                string skin = null;
                foreach (var s in MetaCatalog.Skins) if (s.RequiredMark == mode) skin = s.Name;
                string hero = AchievementCatalog.RewardName("char:" + h.Id);
                return new AchievementDef { Id = "goal_mark", Name = $"{hero}'s {mode} Mark", Description = $"Win on {mode} as {hero}",
                                            Brings = skin != null ? $"the {skin} skin for this hero" : "a mark above the altar" };
            }
        }
        return null;
    }

    private AchievementDef NextTrial()
    {
        if (!IsUnlocked("mode:trials")) return null;
        TrialDef next = null;
        foreach (var t in MetaCatalog.Trials)
            if (Profile.Counter("trial_" + t.Id) == 0 && (next == null || t == GameManager.Instance?.ActiveTrial)) next = t;
        return next == null ? null : new AchievementDef { Id = "goal_trial", Name = $"Trial: {next.Name}", Description = next.Description, Brings = $"+{next.AshReward} Soul Ash" };
    }

    /// <summary>Is there still something in the Reliquary that Soul Ash can buy?</summary>
    public bool AnythingLeftToBuy()
    {
        foreach (var v in MetaCatalog.Vestments) if (!IsBought("vest", v.Id)) return true;
        foreach (var s in MetaCatalog.Skins) if (s.Cost > 0 && !IsBought("skin", s.Id)) return true;
        foreach (var u in LockedByDefault) if (u.StartsWith("item:") && !IsUnlocked(u)) return true;
        return false;
    }

    /// <summary>The most burdens a hero has won with, on Normal and on Hard or above.</summary>
    public static string BurdenCounter(string heroId, DifficultyMode mode) => (mode == DifficultyMode.Normal ? "burdens_" : "burdens_hard_") + heroId;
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
        foreach (var kv in Profile.Counters) if (kv.Key.StartsWith("consecrated_") && kv.Value > 0) _runUnlocks.Add("item:" + kv.Key[12..]);
        _runSeals = CurrentSeals();
        // The Daily Rite is the same run for everyone: every item is in its pool, no curation
        if (GameManager.Instance?.IsDailyRun == true) { _runUnlocks.UnionWith(LockedByDefault); _runSeals.Clear(); }
        if (GameManager.Instance?.ActiveStation != null) _runSeals.Clear();   // a station is the same on every PC
        if (!Counting) return;   // what the waiting run has earned so far stays on its end page
        _bossesThisRun = continued ? GameManager.Instance?.CachedSavedRun?.BossCount() ?? 0 : 0;
        if (!continued) RunAshEarned = 0;
        _hitThisFloor = continued; // a continued floor might already have been hit
        _secretsThisFloor.Clear();
        _recentKills.Clear();
        if (!continued) { RunEarned.Clear(); PathOpened = null; _heartThisRun = false; }
        else _heartThisRun = true; // unknown for a continued run: don't award Abstinent
    }

    private void OnFloorReached(int floor)
    {
        _hitThisFloor = false;
        _secretsThisFloor.Clear();
        SetMax("max_floor", floor);
        if (floor == 3 && !_heartThisRun) Add("abstinent_runs");
        Flush();
    }

    private void OnRoomEntered(int x, int y, int type)
    {
        _healthLostInRoom = false;
        if (!Counting) return;
        SetMax("max_floor", GameManager.Instance?.CurrentFloor ?? 1);
        if (type == RoomManager.SecretRoomType && _secretsThisFloor.Add(new Vector2I(x, y))) Add("secrets_found");
    }

    private void OnEnemyKilled(Enemies.BaseEnemy enemy)
    {
        if (!Counting) return;
        Add("kills");
        if (enemy?.StatusManager != null && enemy.StatusManager.HasEffect(Enemies.StatusEffectType.Burn)) Add("burning_kills");
        if (enemy != null && enemy.Champion != Enemies.ChampionType.None) Add("champion_kills");
        // Chain Reaction: 4 kills inside 2 seconds
        ulong now = Time.GetTicksMsec();
        _recentKills.Enqueue(now);
        while (_recentKills.Count > 0 && now - _recentKills.Peek() > 2000) _recentKills.Dequeue();
        if (_recentKills.Count >= 4) Add("chain4");
    }

    private void OnBossDefeated(string bossName, int floor)
    {
        if (!Counting) return;
        _bossesThisRun++;
        if (floor == 1)
        {
            Add("boss_floor1");
            if ((GameManager.Instance?.RunElapsedSeconds ?? 999) <= 240.0) Add("swift_floor1");
        }
        if (!_hitThisFloor) Add("unscarred_floors");
        if (!_healthLostInRoom && BossIds.TryGetValue(bossName, out var boss)) { SetMax("untouched_" + boss, 1); CountDerived(); }
        Flush();
    }

    private void OnRelicAcquired(Items.ItemData item)
    {
        if (!Counting) return;
        SeeCodex("relic:" + item.Id);
        if ((item.Tags & Items.ItemTags.Curse) != 0) Add("bargains");
    }

    private void OnSynergyActivated(Items.SynergyData syn)
    {
        if (!Counting) return;
        SeeCodex("syn:" + syn.Id);
        if (syn.IsTransformation) Add("transformations");
    }

    private void OnRunEnded(bool victory, int floor)
    {
        _toasts.Clear();
        PathOpened = null;
        var gm = GameManager.Instance;
        if (gm == null) return;
        Count(new RunFacts(CharacterCatalog.Get(gm.SelectedClass), gm.SelectedDifficulty, floor, _bossesThisRun, victory, gm.Ending == RunEnding.Fell, gm.ActiveTrial,
            gm.RunBurdens.Count, Player.PlayerController.Instance?.Stats.MaxHealth ?? 99, gm.IsDailyRun ? gm.DailyDate : null));
    }

    /// <summary>A won run that waited as a save gives way to a new one. What it unlocks is told in the new run.</summary>
    public void CountLeft(SavedRunData d)
    {
        System.Enum.TryParse<PlayerClass>(d.PlayerClass, out var hero);
        System.Enum.TryParse<DifficultyMode>(d.Difficulty, out var mode);
        int told = RunEarned.Count;
        PathOpened = null;
        Count(new RunFacts(CharacterCatalog.Get(hero), mode, d.CurrentFloor, d.BossCount(), true, false, MetaCatalog.FindTrial(d.TrialId),
            BurdenCatalog.Known(d.Burdens).Count, d.MaxHealth, d.Mode == "daily" ? d.DailyDate : null));
        if (PathOpened is { } path) _toasts.Enqueue(("A PATH IS OPEN", PathNews(path), HeroPaths.Color));
        foreach (var a in RunEarned.GetRange(told, RunEarned.Count - told)) Tell(a);
    }

    public static string PathNews(HeroPath path) => $"{HeroPaths.Label(path.Id)}: another way to play the {RunRecord.NameOf(CharacterCatalog.All.First(h => h.Id == path.HeroId))}.\nChoose it in the Reliquary.";

    /// <summary>What counts about a run that is over.</summary>
    private sealed record RunFacts(CharacterDef Hero, DifficultyMode Mode, int Floor, int Bosses, bool Won, bool Fell, TrialDef Trial, int Burdens, int MaxHealth, string DailyDate);

    private void Count(RunFacts run)
    {
        // Soul Ash for the run (performance, not only wins), plus a Trial's reward
        int ash = MetaCatalog.RunAsh(run.Floor, run.Bosses, run.Won, run.Mode);
        if (run.Won && run.Trial is { } trial)
        {
            if (Profile.Counter("trial_" + trial.Id) == 0) ash += trial.AshReward; // first completion
            SetMax("trial_" + trial.Id, 1);
        }
        RunAshEarned += ash;
        AwardAsh(ash);
        SetMax("max_floor", run.Floor);
        Add("runs");
        if (run.Won)
        {
            var (hero, mode) = (run.Hero, run.Mode);
            bool pathWasOpen = IsPathOpen(hero.Id);
            Add("wins");
            Add("wins_" + hero.Id);
            if (mode >= DifficultyMode.Hard) Add("wins_hard");
            if (mode >= DifficultyMode.Nightmare) Add("wins_nightmare");
            // Completion marks: a higher mark also awards the lower ones
            for (var m = DifficultyMode.Normal; m <= mode; m++) Mark($"{hero.Id}:{m}");
            if (!pathWasOpen && IsPathOpen(hero.Id)) PathOpened = HeroPaths.Of(hero.Id);
            if (run.Burdens > 0) SetMax(BurdenCounter(hero.Id, mode), run.Burdens);
            CountDerived();   // marks and Trials
            if (Profile.Counter("wins_wanderer") > 0 && Profile.Counter("wins_bladesmith") > 0) SetMax("both_starters", 1);
            if (run.MaxHealth <= 4) Add("glass_wins");
        }
        if (run.Fell) Add("deaths");
        if (run.DailyDate != null) { CountDailyDate(run.DailyDate); Add("daily_runs"); }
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
        int relics = 0, syns = 0, items = 0;
        foreach (var e in Profile.Codex)
        {
            if (e.StartsWith("relic:")) { relics++; items++; }
            else if (e.StartsWith("active:") || e.StartsWith("trinket:")) items++;
            else if (e.StartsWith("syn:")) syns++;
        }
        SetMax("relics_distinct", relics);
        SetMax("synergies_distinct", syns);
        SetMax("codex_items", items);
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
        if (_merging) { _owedAsh += MetaCatalog.AshPerAchievement; Flush(); return; }   // not from play: no pop-up, not "this run"
        AwardAsh(MetaCatalog.AshPerAchievement);
        RunAshEarned += MetaCatalog.AshPerAchievement;
        RunEarned.Add(a);
        GameEvents.RaiseAchievementEarned(a);

        // Pop-ups only during play; run-end achievements appear on the run-end cards instead
        if (GameManager.Instance?.IsRunActive == true) Tell(a);
        Flush();
    }

    private void Tell(AchievementDef a)
    {
        var rewards = new List<string>();
        foreach (var r in a.Rewards) rewards.Add(AchievementCatalog.RewardName(r));
        _toasts.Enqueue(($"ACHIEVEMENT · {a.Name.ToUpper()}",
                         $"{a.Description}\nUnlocked: {string.Join(", ", rewards)}",
                         new Color(1.0f, 0.82f, 0.35f)));
    }

    private void Unlock(string unlockId)
    {
        if (Profile.Unlocks.Add(unlockId)) _dirtyUnlocks.Add(unlockId);
    }

    /// <summary>Unlocks every hero, item and difficulty without awarding achievements (demo/jury profile, tester account).</summary>
    public void UnlockEverything()
    {
        foreach (var u in LockedByDefault) Unlock(u);
        if (!DemoMode) SetPref("paths_open", 1);   // only on this PC: the server knows no Paths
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
