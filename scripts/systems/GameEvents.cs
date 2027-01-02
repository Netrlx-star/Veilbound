using System;

namespace Veilbound.Systems;

/// <summary>
/// One place where gameplay announces what happened. Achievements, run statistics, unlocks and
/// item effects listen here instead of adding checks inside the player, enemies or rooms.
///
/// Rules:
/// - Gameplay code only calls the Raise… methods; it never knows who is listening.
/// - Listeners must unsubscribe when they are freed (or live for the whole game, like autoloads).
/// - A listener that throws is caught and logged, so a broken listener can't break gameplay.
/// </summary>
public static class GameEvents
{
    // ── Run lifecycle ──
    /// <summary>(hero, difficulty, continuedFromSave)</summary>
    public static event Action<CharacterDef, DifficultyMode, bool> RunStarted;
    /// <summary>(victory, floorReached)</summary>
    public static event Action<bool, int> RunEnded;
    /// <summary>(won) when a boss fought again from the menu, or the hero, has fallen. No run ends with it.</summary>
    public static event Action<bool> DuelEnded;
    /// <summary>(floor) after descending to a new floor.</summary>
    public static event Action<int> FloorReached;

    // ── Rooms ──
    /// <summary>(totalRoomsClearedThisRun)</summary>
    public static event Action<int> RoomCleared;
    /// <summary>(gridX, gridY, roomType) when the player walks into a room.</summary>
    public static event Action<int, int, int> RoomEntered;
    /// <summary>A secret room was blown open.</summary>
    public static event Action SecretRoomRevealed;

    // ── Combat ──
    /// <summary>(enemy) right as it dies; bosses included.</summary>
    public static event Action<Enemies.BaseEnemy> EnemyKilled;
    /// <summary>(bossName, floor)</summary>
    public static event Action<string, int> BossDefeated;
    /// <summary>(halfHeartsLost, died)</summary>
    public static event Action<int, bool> PlayerDamaged;
    /// <summary>(enemy, hit) before a player hit lands: listeners may change hit.Damage, add
    /// statuses or cancel it. Only raised for hits that may proc (see HitContext.CanProc).</summary>
    public static event Action<Enemies.BaseEnemy, Player.HitContext> PreHit;
    /// <summary>(enemy, hit) after a player hit landed — the hook for on-hit item effects.
    /// Effects that deal damage must use hit.Chain(...) so the proc guard can stop loops.</summary>
    public static event Action<Enemies.BaseEnemy, Player.HitContext> EnemyHit;

    /// <summary>(enemy, hit, damage, killed) for every hit that did damage: burn ticks, bombs and relics too.</summary>
    public static event Action<Enemies.BaseEnemy, HitInfo, float, bool> HitLanded;
    /// <summary>(place, direction, element or null, on a wall) when a hero's shot ends without a victim.</summary>
    public static event Action<Godot.Vector2, Godot.Vector2, HeroElement, bool> ShotEnded;
    /// <summary>(place, radius) of a bomb's blast.</summary>
    public static event Action<Godot.Vector2, float> BombExploded;
    /// <summary>(place, new direction) when the blade or the Mirror of Rebuke turns a bullet back.</summary>
    public static event Action<Godot.Vector2, Godot.Vector2> BulletReturned;
    /// <summary>(place) when a hit got through to the hero, whoever pays for it: health, a Ward or coins.</summary>
    public static event Action<Godot.Vector2> HeroStruck;
    /// <summary>Feet kick up dust: place, the way it flies (zero: to all sides), puffs.</summary>
    public static event Action<Godot.Vector2, Godot.Vector2, int> DustKicked;

    /// <summary>A hero's power went off (looks and sound only, see PowerSigns).</summary>
    public static event Action<PowerHit> PowerStruck;
    /// <summary>(hero, into the body) when the Sundered changes form.</summary>
    public static event Action<Godot.Node2D, bool> FormChanged;

    /// <summary>(what hurt or null, who paid, health left, most health) for every hit that got through.</summary>
    public static event Action<Player.HurtCause, string, int, int> HeroHit;
    /// <summary>(what healed, half hearts, health now, most health) whenever the hero gets health back.</summary>
    public static event Action<string, int, int, int> HeroHealed;
    /// <summary>(boss, attack id) when a blade parried a boss's strike.</summary>
    public static event Action<string, string> BossParried;
    /// <summary>(what) the hero chose in a guest room or at the stairs.</summary>
    public static event Action<string> GuestChoice;
    /// <summary>(boss) as it enters.</summary>
    public static event Action<string> BossBegan;
    /// <summary>(boss, phase from 1, phases) as a new phase begins.</summary>
    public static event Action<string, int, int> BossPhase;

    // ── Player actions ──
    public static event Action KeyUsed;
    public static event Action BombPlaced;
    /// <summary>(direction) each time the player attacks (a volley of tears, a slash, a fireball).</summary>
    public static event Action<Godot.Vector2> PlayerAttacked;
    /// <summary>(from, to) when the player dashes.</summary>
    public static event Action<Godot.Vector2, Godot.Vector2> PlayerDashed;
    /// <summary>A Ward absorbed a hit instead of health.</summary>
    public static event Action WardBroken;
    /// <summary>A sword slash knocked an enemy shot back.</summary>
    public static event Action ProjectileDeflected;
    /// <summary>A rock, pot or other obstacle was destroyed.</summary>
    public static event Action<Environments.RoomObstacle> ObstacleDestroyed;

    // ── Meta-progression ──
    public static event Action<AchievementDef> AchievementEarned;
    /// <summary>Progress was merged with the cloud.</summary>
    public static event Action ProgressSynced;

    // ── Items and economy ──
    public static event Action<Items.ItemData> RelicAcquired;
    public static event Action<Items.ActiveItemData> ActiveItemAcquired;
    public static event Action<Items.ActiveItemData> ActiveItemUsed;
    public static event Action<Items.TrinketData> TrinketAcquired;
    public static event Action<Items.OmenData> OmenUsed;
    public static event Action<Items.SynergyData> SynergyActivated;
    /// <summary>(name, price or 0, seconds its card was read) when the hero takes what stands on a pedestal.</summary>
    public static event Action<string, int, float> ItemTaken;
    /// <summary>(what, price) — what is an item id or a pickup type ("heart", "bomb", …).</summary>
    public static event Action<string, int> ShopPurchase;
    /// <summary>(pickupType, value) for hearts, coins, bombs and keys.</summary>
    public static event Action<Items.ConsumableType, int> PickupCollected;

    // ── Raise helpers (null-safe, exception-safe) ──
    public static void RaiseRunStarted(CharacterDef hero, DifficultyMode mode, bool continued) => Each(RunStarted, h => h(hero, mode, continued));
    public static void RaiseRunEnded(bool victory, int floor) => Each(RunEnded, h => h(victory, floor));
    public static void RaiseDuelEnded(bool won) => Each(DuelEnded, h => h(won));
    public static void RaiseFloorReached(int floor) => Each(FloorReached, h => h(floor));
    public static void RaiseRoomCleared(int total) => Each(RoomCleared, h => h(total));
    public static void RaiseRoomEntered(int x, int y, int type) => Each(RoomEntered, h => h(x, y, type));
    public static void RaiseSecretRoomRevealed() => Each(SecretRoomRevealed, h => h());
    public static void RaiseEnemyKilled(Enemies.BaseEnemy enemy) => Each(EnemyKilled, h => h(enemy));
    public static void RaiseBossDefeated(string name, int floor) => Each(BossDefeated, h => h(name, floor));
    public static void RaisePlayerDamaged(int lost, bool died) => Each(PlayerDamaged, h => h(lost, died));
    public static void RaisePreHit(Enemies.BaseEnemy enemy, Player.HitContext hit) => Each(PreHit, h => h(enemy, hit));
    public static void RaiseEnemyHit(Enemies.BaseEnemy enemy, Player.HitContext hit) => Each(EnemyHit, h => h(enemy, hit));
    public static void RaisePlayerAttacked(Godot.Vector2 dir) => Each(PlayerAttacked, h => h(dir));
    public static void RaisePlayerDashed(Godot.Vector2 from, Godot.Vector2 to) => Each(PlayerDashed, h => h(from, to));
    public static void RaiseHeroHit(Player.HurtCause cause, string paidBy, int left, int most) => Each(HeroHit, h => h(cause, paidBy, left, most));
    public static void RaiseHeroHealed(string source, int amount, int left, int most) => Each(HeroHealed, h => h(source, amount, left, most));
    public static void RaiseBossParried(string boss, string attack) => Each(BossParried, h => h(boss, attack));
    public static void RaiseGuestChoice(string what) => Each(GuestChoice, h => h(what));
    public static void RaiseBossBegan(string boss) => Each(BossBegan, h => h(boss));
    public static void RaiseBossPhase(string boss, int phase, int phases) => Each(BossPhase, h => h(boss, phase, phases));
    public static void RaiseKeyUsed() => Each(KeyUsed, h => h());
    public static void RaiseBombPlaced() => Each(BombPlaced, h => h());
    public static void RaiseItemTaken(string name, int price, float seen) => Each(ItemTaken, h => h(name, price, seen));
    public static void RaiseWardBroken() => Each(WardBroken, h => h());
    public static void RaiseProjectileDeflected() => Each(ProjectileDeflected, h => h());
    public static void RaiseObstacleDestroyed(Environments.RoomObstacle what) => Each(ObstacleDestroyed, h => h(what));
    public static void RaiseHitLanded(Enemies.BaseEnemy enemy, HitInfo hit, float damage, bool killed) => Each(HitLanded, h => h(enemy, hit, damage, killed));
    public static void RaiseShotEnded(Godot.Vector2 at, Godot.Vector2 dir, HeroElement element, bool wall) => Each(ShotEnded, h => h(at, dir, element, wall));
    public static void RaiseBombExploded(Godot.Vector2 at, float radius) => Each(BombExploded, h => h(at, radius));
    public static void RaiseBulletReturned(Godot.Vector2 at, Godot.Vector2 dir) => Each(BulletReturned, h => h(at, dir));
    public static void RaiseDustKicked(Godot.Vector2 at, Godot.Vector2 way, int puffs) => Each(DustKicked, h => h(at, way, puffs));
    public static void RaiseHeroStruck(Godot.Vector2 at) => Each(HeroStruck, h => h(at));
    public static void RaisePowerStruck(PowerHit hit) => Each(PowerStruck, h => h(hit));
    public static void RaiseFormChanged(Godot.Node2D hero, bool toBody) => Each(FormChanged, h => h(hero, toBody));
    public static void RaiseAchievementEarned(AchievementDef a) => Each(AchievementEarned, h => h(a));
    public static void RaiseProgressSynced() => Each(ProgressSynced, h => h());
    public static void RaiseRelicAcquired(Items.ItemData item) => Each(RelicAcquired, h => h(item));
    public static void RaiseActiveItemAcquired(Items.ActiveItemData item) => Each(ActiveItemAcquired, h => h(item));
    public static void RaiseActiveItemUsed(Items.ActiveItemData item) => Each(ActiveItemUsed, h => h(item));
    public static void RaiseTrinketAcquired(Items.TrinketData t) => Each(TrinketAcquired, h => h(t));
    public static void RaiseOmenUsed(Items.OmenData o) => Each(OmenUsed, h => h(o));
    public static void RaiseSynergyActivated(Items.SynergyData syn) => Each(SynergyActivated, h => h(syn));
    public static void RaiseShopPurchase(string what, int price) => Each(ShopPurchase, h => h(what, price));
    public static void RaisePickupCollected(Items.ConsumableType type, int value) => Each(PickupCollected, h => h(type, value));

    // How often each event has been raised this session (tests / a future debug overlay),
    // keyed by the event name taken from the Raise… method that raised it.
    private static readonly System.Collections.Generic.Dictionary<string, int> _raised = new();

    /// <summary>Times an event ("EnemyKilled", "RelicAcquired", …) was raised since the game started.</summary>
    public static int RaisedCount(string eventName) => _raised.TryGetValue(eventName, out int n) ? n : 0;

    /// <summary>Calls every listener separately, so one failing listener doesn't stop the others.</summary>
    private static void Each<T>(T handlers, Action<T> call, [System.Runtime.CompilerServices.CallerMemberName] string raiser = "") where T : Delegate
    {
        string name = raiser.StartsWith("Raise") ? raiser.Substring(5) : raiser;
        _raised[name] = RaisedCount(name) + 1;
        if (handlers == null) return;
        foreach (var d in handlers.GetInvocationList())
        {
            try { call((T)d); }
            catch (Exception ex) { Godot.GD.PushError($"[GameEvents] A listener failed: {ex}"); }
        }
    }
}
