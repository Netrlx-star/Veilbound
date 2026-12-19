# Technical architecture for data-driven items, effects, characters, achievements and persistent unlocks (Godot 4.7 .NET / C#)

Context observed in the repo (local evidence, not web sources):
- `scripts/items/ItemData.cs`: a plain C# class with fixed stat fields (`DamageBonus`, `FireRateReduction`, `SpeedBonus`, `MaxHealthBonus`, `RangeBonus`, `MultishotBonus`, `GrantsPiercing`, `GrantsBouncing`, `InflictsStatus`) and a `static readonly List<ItemData> ItemCatalog`. Items have no stable `Id`; identity is the display `Name`.
- `scripts/items/ActiveItemData.cs`: actives are an `enum ActiveItemType` plus a static catalog (`MaxCharges`, `ItemColor`); behaviour presumably lives in a switch elsewhere.
- `scripts/items/SynergyData.cs`: pair synergies (`ItemA`/`ItemB`) referenced **by display name strings** ("Viper Fang", "Solar Core"), with a stable `Id` on the synergy.
- `scripts/systems/SaveManager.cs`: mid-run save is JSON via `System.Text.Json` to a Godot `FileAccess` path; it stores `RelicNames` and `SynergyIds`.
- `scripts/systems/DatabaseManager.cs`: `Microsoft.Data.Sqlite` 8.0.11 (net8.0), `CREATE TABLE IF NOT EXISTS Users/RunScores` plus ad-hoc `ALTER TABLE` column checks, and a cloud backend (`CloudBaseUrl`, `backend/` folder).
- Implication: the codebase is a "C# registry" approach today, keyed by display names. Any expansion should first introduce stable string IDs (e.g. `"viper_fang"`), because saves, synergies, unlock tables and achievements will all reference items by ID.

## 1. Data-driven item definitions: Resources (.tres) vs JSON vs C# registries

### Takeaway
Godot 4 `[GlobalClass]` C# Resources give editor-integrated, typed data assets, but for a solo dev whose code is mostly written by an AI assistant, a C# registry (or C# registry plus a thin data layer) is the most refactor-safe and diff-friendly choice; `.tres` is best kept for art-heavy or designer-tuned data, and JSON for data that must be shared with the Cloudflare backend.

### Cited Findings
- Adding `[GlobalClass]` to a C# class registers it with the editor; registered classes appear in the "Add Node" and "Create Resource" dialogs. For a Resource-based global class, the inspector lets you create and load instances. — [Godot 4.7 docs: C# global classes](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_global_classes.html)
- The C# file name must match the class name, case-sensitively; the registered global class name equals the type name. — [Godot 4.7 docs](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_global_classes.html)
- An exported property typed as a global class restricts assignment in the inspector to that class or derived classes (useful for `[Export] EffectDef[] Effects` polymorphic lists); a non-global custom class is restricted only to its Godot base type. — [Godot 4.7 docs](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_global_classes.html)
- `[Icon("res://...")]` with `[GlobalClass]` sets an editor icon. Class names beginning with "Editor" are hidden from create dialogs. — [Godot 4.7 docs](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_global_classes.html)
- Community-reported pitfall: loading a C# custom `.tres` from an editor plugin/tool script threw `InvalidCastException` until `[Tool]` was added to the resource class (workaround, not official). — [Godot Forum: Custom resources in C#](https://forum.godotengine.org/t/custom-resources-in-c/55910)
- The Type Object pattern ("types become objects in memory") lets new kinds be defined as data without recompiling, and definitions can be loaded from files like JSON; drawbacks are manual lifetime management and that type-specific *behaviour* is hard to express in data (options: pick from predefined behaviours via function pointers, or an Interpreter/Bytecode). Parent-type inheritance can be resolved dynamically or by "copy-down" at construction. — [Game Programming Patterns: Type Object](https://gameprogrammingpatterns.com/type-object.html)
- Godot's saving tutorial: JSON is human-readable and easy to debug but cannot directly store `Vector2`, `Color`, etc. (convert first); binary `store_var/get_var` is smaller; `ConfigFile` is recommended for user configuration rather than game state. The page contains no guidance about Resource files for saves. — [Godot docs: Saving games](https://docs.godotengine.org/en/stable/tutorials/io/saving_games.html)

### Inferences
- **Tradeoff matrix for this project (engineering judgment):**
  | Criterion | C# registry (current) | `[GlobalClass]` .tres | JSON |
  |---|---|---|---|
  | Typos in IDs/refs caught | Compile time if IDs are `const`/`nameof`; runtime otherwise | Runtime (broken `ExtResource` path or missing field silently defaults) | Runtime only |
  | Refactor (rename field) | IDE rename updates everything | Renamed `[Export]` silently drops stored values in every .tres | Must grep JSON |
  | AI-assistant editing | Best: one language, full type checking via `dotnet build` | OK (text format), but `uid://`/`ExtResource` ids are noisy and AI can corrupt them | Good, but no type checking without a schema |
  | Diff-friendliness | Good | Fair (one file per item, ids/uids churn) | Good |
  | Editor preview/tuning in Godot | None | Best (inspector, icons, texture pickers) | None |
  | Share with Worker backend (e.g., validate item IDs server-side) | Needs export | Needs export | Native |
- **Recommended hybrid:** keep item/character/achievement definitions as C# records in static registries, but (a) give every entry a stable `string Id` (snake_case), (b) reference items from synergies/pools/achievements by Id constants, not display names, (c) add a startup **validation pass** (and a unit test) that asserts: unique IDs, every referenced Id exists, every pool entry is unlocked-or-unlockable, every icon path exists via `ResourceLoader.Exists`. This keeps the "compiler catches it" benefit and still makes items purely declarative. Use `.tres` only for things where the inspector matters (sprite frames, particle presets, audio).
- If moving to `.tres` later, keep a single `ItemDatabase` autoload that scans `res://data/items/` with `DirAccess` and `ResourceLoader.Load<ItemDef>()`, and run the same validation. Note exported builds remap resources (`.tres` may become `.res`/`.remap`), so scanning must tolerate those suffixes (gap: not verified in this research).
- Sketch (registry style, effect list composed from reusable components):
```csharp
public enum ItemKind { Passive, Active, Consumable, Trinket, Curse }
public enum ItemQuality { Q0 = 0, Q1, Q2, Q3, Q4 }

[Flags] public enum ItemTag : ulong {
    None = 0, Damage = 1, Tears = 2, Speed = 4, Health = 8, Poison = 16, Fire = 32,
    Frost = 64, Blood = 128, Holy = 256, Undead = 512, Orbital = 1024, Homing = 2048,
    Pierce = 4096, Bounce = 8192, Split = 16384, Greed = 32768, Cursed = 65536 /* ... */ }

public sealed record ItemDef(
    string Id, string Name, string Description, ItemKind Kind, ItemQuality Quality,
    ItemTag Tags, string[] Pools, IReadOnlyList<IItemEffect> Effects,
    string IconPath = null, string UnlockId = null, int MaxCharges = 0);

public static class Items {
    public const string ViperFang = "viper_fang";
    public static readonly ItemDef[] All = {
        new(ViperFang, "Viper Fang", "Tears poison", ItemKind.Passive, ItemQuality.Q1,
            ItemTag.Poison | ItemTag.Tears, new[]{ Pools.Treasure },
            new IItemEffect[]{ new StatMod(Stat.Damage, ModOp.Flat, 0.5f),
                               new OnHitApplyStatus(StatusEffectType.Poison, chance: 0.25f) }),
    };
}
```

### Gaps
- No official Godot doc found (in this pass) listing C# `[Export]` support for `Godot.Collections.Array<T>` of custom resources or behaviour of renamed exports; verify in the "C# exported properties" doc page.
- Godot 4.7-specific changes to resource UID handling were not researched.

## 2. Effect systems: stat stacks, event hooks, effect components, projectile pipelines, proc guards, tags

### Takeaway
The proven model is (1) a per-stat modifier stack with deterministic ordering (flat, then summed additive %, then multiplicative %) recalculated lazily via dirty flags, like Isaac's cache-flag re-evaluation; (2) a small fixed set of typed gameplay events that item effects subscribe to; (3) projectiles carrying a list of composable behaviour components instead of boolean flags; and (4) a proc depth/coefficient on every damage event to stop infinite chains, as Risk of Rain 2 does with proc coefficients.

### Cited Findings
- **Stat stack design (Kryzarel's widely used tutorial):** each `StatModifier` has `Value`, `Type` (`Flat`, `PercentAdd`, `PercentMult`), `Order` and `Source`. Default orders `Flat=100`, `PercentAdd=200`, `PercentMult=300`; list is sorted by Order on insert. Flat adds; consecutive PercentAdd values are summed then applied as `*= 1 + sum`; each PercentMult applies `*= 1 + value`. A dirty flag (plus `lastBaseValue`) triggers lazy recalculation; `RemoveAllModifiersFromSource(source)` removes everything an item granted. — [Kryzarel, "Character Stats (aka Attributes) System" tutorial, Unity Discussions](https://discussions.unity.com/threads/tutorial-character-stats-aka-attributes-system.504095/)
- **Isaac's recalculation model:** `MC_EVALUATE_CACHE` fires once per `CacheFlag` that needs re-evaluation; items declare affected stats in `items.xml` (`cache="damage firedelay"` triggers once for `CACHE_DAMAGE` and once for `CACHE_FIREDELAY`); vanilla stats are applied before modded callbacks; `AddCacheFlags` + `EvaluateItems` forces re-evaluation (for per-frame effects). — [IsaacDocs: ModCallbacks (Repentance)](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)
- **Isaac's event hooks** relevant as a template: `MC_POST_FIRE_TEAR`, `MC_POST_TEAR_INIT/UPDATE`, `MC_PRE_TEAR_COLLISION`; `MC_ENTITY_TAKE_DMG` (runs before damage applies; returning non-nil stops later callbacks, i.e., can cancel/modify); `MC_POST_ENTITY_KILL` (before death animation) and `MC_POST_NPC_DEATH` (after); `MC_POST_NEW_ROOM`; `MC_PRE_SPAWN_CLEAN_AWARD` (room clear, can skip reward); `MC_PRE_PICKUP_COLLISION`; `MC_USE_ITEM` (return value controls discharge/removal/animation); `MC_POST_PLAYER_UPDATE`, `MC_POST_PEFFECT_UPDATE`. — [IsaacDocs: ModCallbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)
- **Isaac tear modifiers as bit flags:** mods typically OR flags onto `tear.TearFlags` inside a `POST_FIRE_TEAR` callback (e.g., adding slow); the TypeScript typings renamed the enum `TearFlags` to `TearFlag`. — [IsaacDocs AB+ guide](https://wofsauge.github.io/IsaacDocs/oldDocs/index.html); [isaac-typescript-definitions TearFlag.ts](https://cdn.jsdelivr.net/npm/isaac-typescript-definitions@43.0.6/src/enums/flags/TearFlag.ts)
- **Risk of Rain 2 proc coefficient:** a per-skill/per-hit multiplier scaling an item's trigger chance and/or effect/duration. Tri-Tip Dagger's 10% bleed chance becomes 6% on a 0.6-coefficient attack and 30% on a 3.0 attack; bleed duration scales the same way (3 s x 0.6 = 1.8 s). Crit chance is unaffected. DoTs like Bleed/Burn/Collapse have coefficient 0.0 and never trigger other effects; other 0.0 sources include Gasoline, Sticky Bomb and Kjaro's Band. — [Risk of Rain 2 Wiki: Proc Coefficient](https://riskofrain2.wiki.gg/wiki/Proc_Coefficient)
- RoR2 modding tracks chains via a proc-chain mask of `ProcType`s; R2API provides a module for reserving new ProcTypes. Mods like ProcSolver cap chains (per its settings, 3 links when started by a skill, 1 when started by an item) and recommend item rolls use a "proc rate" not the raw coefficient, otherwise chains can extend past the cap. — [Thunderstore: R2API_ProcType](https://thunderstore.io/package/RiskofThunder/R2API_ProcType/); [Thunderstore: ProcSolver](https://thunderstore.io/c/riskofrain2/p/RiskOfBrainrot/ProcSolver/); [Thunderstore: ArtifactOfTheUnchained changelog](https://thunderstore.io/c/riskofrain2/p/LordVGames/ArtifactOfTheUnchained/changelog)
- Type Object guidance: behaviour that can't be data is best chosen "from predefined behaviours" referenced by data. — [Game Programming Patterns: Type Object](https://gameprogrammingpatterns.com/type-object.html)

### Inferences
- **Stat system for Veilbound:** replace fixed bonus fields with `StatModifier { Stat, ModOp, Value, Order, object Source }`. Keep `CharacterStat` with dirty flag; have `PlayerStats.Recalculate(Stat)` only for stats an item declares (Isaac-style `AffectedStats` derived automatically from the item's `StatMod` effects). Also support "final" clamps (min fire delay, max speed) as a last stage, and explicit overrides like Isaac-style damage multipliers as `PercentMult`. Fire rate should be modelled as "shots per second" (bigger = better) internally to avoid the current inverted `FireRateReduction` semantics.
```csharp
public enum Stat { Damage, FireRate, Speed, Range, ShotSpeed, Luck, MaxHealth, Multishot, DashCooldown }
public enum ModOp { Flat = 100, PercentAdd = 200, PercentMult = 300, Override = 400 }
public sealed record StatModifier(Stat Stat, ModOp Op, float Value, object Source, int Order = -1);

public sealed class StatBlock {
    readonly Dictionary<Stat, float> _base = new();
    readonly List<StatModifier> _mods = new();
    readonly Dictionary<Stat, float> _cache = new();
    readonly HashSet<Stat> _dirty = new();
    public event Action<Stat, float> Changed;
    public void Add(StatModifier m) { _mods.Add(m); _dirty.Add(m.Stat); }
    public void RemoveFrom(object src) { foreach (var m in _mods.Where(x => x.Source == src)) _dirty.Add(m.Stat); _mods.RemoveAll(x => x.Source == src); }
    public float Get(Stat s) { if (_dirty.Remove(s) || !_cache.ContainsKey(s)) { _cache[s] = Compute(s); Changed?.Invoke(s, _cache[s]); } return _cache[s]; }
    float Compute(Stat s) {
        float v = _base.GetValueOrDefault(s), addPct = 0;
        foreach (var m in _mods.Where(x => x.Stat == s).OrderBy(x => x.Order < 0 ? (int)x.Op : x.Order)) {
            if (m.Op != ModOp.PercentAdd && addPct != 0) { v *= 1 + addPct; addPct = 0; }
            switch (m.Op) { case ModOp.Flat: v += m.Value; break; case ModOp.PercentAdd: addPct += m.Value; break;
                            case ModOp.PercentMult: v *= 1 + m.Value; break; case ModOp.Override: v = m.Value; break; }
        }
        return StatRules.Clamp(s, v * (1 + addPct));
    }
}
```
- **Event bus:** a plain C# (not Godot signal) `GameEvents` hub with strongly typed event structs; plain C# events avoid marshalling and are unit-testable without the engine. Use mutable "context" classes for pre-events so effects can modify/cancel (mirrors Isaac `MC_ENTITY_TAKE_DMG` returning non-nil):
```csharp
public sealed class HitContext { public Node2D Source, Target; public float Damage; public float ProcCoefficient = 1f;
    public int ProcDepth; public ulong ProcMask; public bool Cancelled; public ItemTag DamageTags; }
public interface IRunEvents {
    event Action<ShotContext> Shoot;          // after projectiles are built, before spawn
    event Action<HitContext> PreHit, Hit;     // PreHit may mutate Damage / cancel
    event Action<KillContext> Kill;
    event Action<DamagedContext> PlayerDamaged; // may be cancelled (shields, holy mantle-like)
    event Action<RoomContext> RoomEnter, RoomClear;
    event Action<PickupContext> Pickup;
    event Action<ItemDef> ItemAcquired, ItemRemoved;
    event Action<ActiveUseContext> ActiveUsed;
    event Action<float> Tick;                 // only for effects that truly need it
}
```
- **Effect components:** `IItemEffect { void Attach(RunContext ctx, ItemInstance src); void Detach(...); }`. Concrete reusable effects: `StatMod`, `OnHitApplyStatus(chance)`, `OnKillSpawn(pickup, chance)`, `OnRoomClearHeal`, `ProjectileBehaviourGrant<T>`, `OrbitalSpawn`, `AuraDamage`, `OnDamagedRetaliate`, `ChanceOnShoot(effect)`. A unique item that cannot be expressed by composition gets its own small `IItemEffect` class (the "predefined behaviour" escape hatch from Type Object). Stacking duplicates: pass `stackCount` into the effect so chance/values scale (RoR2-style linear stacks).
- **Projectile pipeline:** replace `GrantsPiercing/GrantsBouncing` booleans with `List<IProjectileBehaviour>` on each projectile, built at shoot time from the player's granted behaviours, sorted by a `Priority`. Hooks: `OnSpawn`, `OnPhysicsTick(delta)` (homing steers velocity), `OnHit(target, ref HitResult)` (pierce sets `Consume=false` with remaining count; bounce reflects; split spawns children), `OnExpire` (split/explode). Children spawned by split must copy behaviours **minus** the splitting behaviour (or with `Generation+1`, max 1) to prevent exponential spawning. Isaac's bit-flag approach is simpler but cannot carry parameters (bounce count, homing strength), which is why components scale better for many items.
- **Proc guard:** every `HitContext` carries `ProcCoefficient`, `ProcDepth` and a `ProcMask` (bit per proc-capable item); item-triggered hits inherit `depth+1`, set their own bit, and use reduced coefficient. Rules: an item never procs if its bit is already in the mask; global `MaxProcDepth = 2-3` (ProcSolver-like cap); DoT ticks use coefficient 0. Also keep an event re-entrancy counter in the bus (e.g., abort and log if nesting > 8) as a safety net.
- **Tags** (`[Flags] ulong` or `HashSet<string>`) serve three jobs: synergy/transformation counting, pool filtering ("no Fire items for this character"), and damage-type routing (`DamageTags` on hits so "+50% damage vs burning" effects don't need item-specific code).

### Gaps
- Unreal Gameplay Ability System (attributes, GameplayEffects, GameplayTags, modifier aggregation order) was not fetched; it would be a useful reference for "GameplayTag" hierarchies and "modifier channels" but no source is cited here.
- No authoritative source found for exactly how Isaac orders its internal damage formula (the community-known sqrt-based damage formula was not verified).
- RoR2 `ProcChainMask` internals were not read from source code; the description above is from mod pages only.

## 3. Synergy detection: tags, explicit sets, transformations

### Takeaway
Use three declarative synergy types evaluated from a single "inventory changed" event: explicit item sets (current pair system, generalized to N items), tag-count thresholds (Isaac-style transformations: "own 3 items tagged Undead"), and conditional pairs (item + tag). Store them with stable IDs and reference items by ID.

### Cited Findings
- Isaac's modding model re-evaluates player state on item acquisition via cache flags and `EvaluateItems`, i.e., derived bonuses are recomputed when inventory changes rather than checked ad hoc. — [IsaacDocs: ModCallbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)
- Veilbound's existing `SynergyData` already detects pairs on passive pickup ("Checked every time a passive relic is picked up") but keys on display names. — local file `scripts/items/SynergyData.cs`

### Inferences
```csharp
public abstract record SynergyRule(string Id, string Name, string Description, IReadOnlyList<IItemEffect> Effects);
public sealed record SetSynergy(string Id, string Name, string Description, string[] RequiredItemIds, IReadOnlyList<IItemEffect> Effects) : SynergyRule(Id, Name, Description, Effects);
public sealed record TagThreshold(string Id, string Name, string Description, ItemTag Tag, int Count, IReadOnlyList<IItemEffect> Effects, bool IsTransformation = true) : SynergyRule(Id, Name, Description, Effects);

public sealed class SynergyTracker {
    readonly HashSet<string> _active = new();
    public void Reevaluate(Inventory inv, RunContext ctx) {
        foreach (var rule in Synergies.All) {
            bool met = rule switch {
                SetSynergy s => s.RequiredItemIds.All(inv.Has),
                TagThreshold t => inv.CountTag(t.Tag) >= t.Count,
                _ => false };
            if (met && _active.Add(rule.Id)) { Attach(rule, ctx); ctx.Events.RaiseSynergy(rule); }
            else if (!met && _active.Remove(rule.Id)) Detach(rule, ctx); // items can be lost (curses, rerolls)
        }
    }
}
```
- Count duplicates once for tag thresholds (Isaac-like transformations normally count distinct items) to stop "stacking one cheap item" exploits; make that a per-rule option.
- Transformations should be **sticky** once achieved (do not detach if an item is later removed) to feel rewarding; set synergies can be non-sticky.
- Synergies should also be surfaced to the achievement system ("discover 10 synergies") and to a codex (meta-progression "seen synergies" set persisted in SQLite).
- Validation test: every `RequiredItemIds` entry exists; every TagThreshold tag is present on at least `Count` items in the unlocked pool (otherwise impossible).

### Gaps
- No primary source was retrieved on Isaac's transformation counting rules (distinct vs duplicates) or on other roguelites' synergy implementations; the above is design judgment.

## 4. Item pools, weighted selection, quality tiers, removal, unlock filtering, seeded RNG

### Takeaway
Model pools as named lists of `(itemId, weight)`; at run start, build a per-run mutable copy filtered by unlocks and character restrictions; draw with weighted random from a run-seeded RNG stream dedicated to item generation; remove items when taken (or seen, per design) and fall back to a filler item when empty.

### Cited Findings
- No external sources were fetched specifically for this question in this pass (budget). Relevant local fact: current catalog is a single `ItemCatalog` list ("Pool of items available in treasure rooms") with no weights or quality tiers. — local file `scripts/items/ItemData.cs`

### Inferences
- **Separate RNG streams per subsystem**, derived from one run seed, so that, e.g., an extra enemy spawn does not shift item outcomes (key to reproducible seeds and daily runs). Use Godot's `RandomNumberGenerator` (has `Seed`/`State`, saveable in the run save) or `System.Random(int)`; note `System.Random`'s seeded algorithm is documented as possibly changing across .NET versions (gap: not verified this pass), so `RandomNumberGenerator` with a stored `State` or a tiny hand-written PCG/xorshift is safer for cross-version determinism.
```csharp
public sealed class RunRng {
    public readonly ulong Seed; readonly Dictionary<string, RandomNumberGenerator> _streams = new();
    public RunRng(ulong seed) => Seed = seed;
    public RandomNumberGenerator Stream(string name) {
        if (!_streams.TryGetValue(name, out var r)) { r = new RandomNumberGenerator { Seed = Seed ^ (ulong)StableHash(name) }; _streams[name] = r; }
        return r; }
    static long StableHash(string s) { unchecked { long h = 1469598103934665603; foreach (char c in s) h = (h ^ c) * 1099511628211; return h; } } // FNV-1a, not string.GetHashCode (randomized per process)
}

public sealed class ItemPool {
    readonly List<(string Id, float Weight)> _entries;
    public ItemPool(IEnumerable<(string, float)> e) => _entries = e.ToList();
    public string Draw(RandomNumberGenerator rng, Func<ItemDef, bool> filter, float[] qualityWeights) {
        var cands = _entries.Where(e => filter(Items.Get(e.Id))).ToList();
        if (cands.Count == 0) return Items.FillerId;        // e.g. "breakfast"-style fallback
        float total = cands.Sum(c => c.Weight * qualityWeights[(int)Items.Get(c.Id).Quality]);
        float roll = rng.Randf() * total;
        foreach (var c in cands) { roll -= c.Weight * qualityWeights[(int)Items.Get(c.Id).Quality]; if (roll <= 0) return c.Id; }
        return cands[^1].Id; }
    public void Remove(string id) => _entries.RemoveAll(e => e.Id == id);
}
```
- Pools: `treasure`, `shop`, `boss_reward`, `secret`, `curse_room`, `devil_like`, `trinket`, `consumable`. Quality weights per floor (e.g., more Q3/Q4 deeper). Filter = `Unlocks.IsUnlocked(item.UnlockId) && !character.BannedTags.HasAny(item.Tags) && !run.Owned(item)`.
- Remove on **take** (and optionally on "seen and left") ; persist the pool's removed set in the run save (`SaveManager` already persists `RelicNames`; switch to IDs plus `RemovedFromPools` and RNG states).
- Avoid `string.GetHashCode()` for seeding: .NET randomizes it per process.

### Gaps
- No sources were gathered on Isaac's item pool weights or on .NET `System.Random` determinism guarantees; verify before promising "shareable seeds".

## 5. Character definitions and isolating hero-specific code

### Takeaway
Define heroes as data (`CharacterDef`: base stats, starting items, health type, banned tags, attack mode id, unlock id), and isolate behaviour in a Strategy (`IAttackMode`) plus a list of passive `IItemEffect`s, so a character is "a starting loadout of effects" and adds no `if (hero == X)` checks across the codebase.

### Cited Findings
- Type Object: shared per-type data lives in a type object referenced by instances; behaviour that differs is best chosen from predefined behaviours referenced by the data; parent-type inheritance via dynamic lookup or copy-down. — [Game Programming Patterns: Type Object](https://gameprogrammingpatterns.com/type-object.html)
- Isaac applies vanilla (character/base) stats before modded item callbacks in cache evaluation, i.e., the character supplies base values and items layer on top. — [IsaacDocs: ModCallbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)

### Inferences
```csharp
public sealed record CharacterDef(
    string Id, string Name, string Lore, string SpriteFramesPath,
    IReadOnlyDictionary<Stat, float> BaseStats, int StartHearts, HealthKind Health,
    string AttackModeId, string[] StartingItemIds, string StartingActiveId,
    IReadOnlyList<IItemEffect> Passives, ItemTag BannedTags, string UnlockId);

public interface IAttackMode {           // Strategy
    void Attach(Player p, RunContext ctx);
    void Process(Player p, Vector2 aimDir, bool firePressed, double delta);   // charge, burst, beam, melee...
    IReadOnlyList<ProjectileSpec> BuildShot(Player p, ShotContext ctx);       // items modify via ShotContext
    void Detach(Player p);
}
public static class AttackModes { public static IAttackMode Create(string id) => id switch {
    "tears" => new TearAttack(), "charge" => new ChargeAttack(), "melee_arc" => new MeleeArcAttack(), "beam" => new BeamAttack(),
    _ => throw new ArgumentException(id) }; }
```
- Items that change attack type (Isaac-like "Brimstone") can swap the attack mode via an `AttackModeOverride` effect with a priority, keeping the character's default as fallback.
- Character-specific item interactions should be expressed via tags/flags on the character (e.g., `Character.Traits` contains "no_red_hearts") consumed by generic effects, not by type checks.
- Character unlocks and "completion marks" (beat boss X with character Y) belong to the achievement/unlock layer (section 6), referenced by `UnlockId`.

### Gaps
- No external examples of Godot C# roguelite character systems were retrieved.

## 6. Achievements engine

### Takeaway
Drive achievements from the same gameplay event bus via a single `AchievementService` that maps events to persistent counters/stat keys, evaluates data-defined conditions, and grants unlocks; this avoids scattered checks and is unit-testable by replaying synthetic events.

### Cited Findings
- The Observer/event approach is already the model used by Isaac's mod API (game raises callbacks such as `MC_POST_ENTITY_KILL`, `MC_PRE_SPAWN_CLEAN_AWARD`, `MC_USE_ITEM`, and listeners react). — [IsaacDocs: ModCallbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)
- Type Object guidance that definitions (here, achievements) can be pure data loaded or declared without new code per type. — [Game Programming Patterns: Type Object](https://gameprogrammingpatterns.com/type-object.html)

### Inferences
- Three layers:
  1. **Stat tracker**: increments named persistent counters from events (`kills_total`, `kills_by:{enemyId}`, `bosses_killed:{bossId}`, `runs_won_by:{charId}`, `items_picked`, `synergies_found`, `damage_taken_run` (per-run), `coins_spent`). Two scopes: `lifetime` (persisted) and `run` (reset at run start).
  2. **Condition definitions** (data):
```csharp
public abstract record Condition;
public sealed record CounterAtLeast(string Key, long Value) : Condition;            // lifetime or run counter
public sealed record EventMatch(string EventType, Func<object, bool> Predicate) : Condition; // "win a run with no damage"
public sealed record AllOf(params Condition[] Parts) : Condition;
public sealed record AnyOf(params Condition[] Parts) : Condition;

public sealed record AchievementDef(string Id, string Name, string Description, string IconPath,
    Condition Condition, string[] UnlocksIds, bool Hidden = false, int MetaCurrencyReward = 0);

public static class Achievements { public static readonly AchievementDef[] All = {
    new("first_blood", "First Blood", "Defeat 100 enemies", "res://...", new CounterAtLeast("kills_total", 100), new[]{ "item:viper_fang" }),
    new("untouchable", "Untouchable", "Clear a floor without taking damage", "res://...",
        new EventMatch("FloorCleared", e => ((FloorClearedEvent)e).DamageTakenOnFloor == 0), new[]{ "char:wraith" }),
}; }
```
  3. **AchievementService**: subscribes to events, updates counters, and re-checks only achievements whose condition references the changed key (index `key -> achievements`), then persists, grants unlocks (`UnlockService.Grant(id)`), queues a toast (UI), and records `unlocked_at`.
- Unlock IDs namespaced: `item:<id>`, `char:<id>`, `active:<id>`, `pool:<id>`, `mode:<id>`. Item pools consult `UnlockService` at run start only (so unlocking mid-run does not alter current seed determinism).
- **Batching writes**: accumulate counter deltas in memory and flush to SQLite at room clear / run end / quit (one transaction), not per kill.
- **Testing**: since the service consumes plain C# events, tests construct an in-memory `IProgressStore`, fire synthetic events (`Kill x100`) and assert unlocks. Add a validation test that every `UnlocksIds` target exists and each locked item/character is unlocked by at least one achievement (no orphan locked content).
- Steam-independence: keep the achievement IDs stable and engine-owned; if Steam is later added, a thin adapter maps IDs to Steam API calls on unlock.

### Gaps
- No sources were fetched on GDC talks or articles specifically about achievement-engine architecture; the design above is engineering judgment built on Observer/Type Object.

## 7. Persistent progression save data: SQLite schema, migrations, corruption, cloud sync, anti-tamper

### Takeaway
Store meta progression in the existing local SQLite DB with numbered migrations driven by `PRAGMA user_version`, WAL mode, and transactions; sync to the Cloudflare Worker using monotonic, merge-friendly data (set-union of unlocks, max of lifetime counters, sum-free) so offline-first conflicts resolve deterministically; use D1 `batch()` for atomic server writes; keep anti-tamper light (server-side plausibility checks, HMAC optional) since a client-trusted game cannot be made cheat-proof.

### Cited Findings
- `user_version` is an integer at header offset 60 "available to applications to use however they want"; SQLite makes no use of it. `schema_version` is maintained by SQLite and must not be written ("may cause ... database corruption"). — [SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)
- Common migration pattern: read `user_version`, refuse if newer than the build supports, then apply numbered migrations consecutively, no gaps or reordering; `PRAGMA user_version` does not accept bound parameters, so format a validated integer into the SQL. — [rusqlite_migration docs](https://docs.rs/crate/rusqlite_migration/latest); [Coddy: SQLite migrations with user_version](https://coddy.tech/docs/sqlite/migrations)
- Sources conflict on transactionality: one claims `user_version` is not transactional and must be set after commit; another wraps each migration plus `PRAGMA user_version = N` in one transaction. — [Coddy](https://coddy.tech/docs/sqlite/migrations); contradicted by [rusqlite_migration source](https://docs.rs/crate/rusqlite_migration/2.6.0/source/src/lib.rs). (Note: user_version lives in the database header page, which is written through the normal pager/journal, so setting it inside a transaction is widely used by libraries like rusqlite_migration; the official pragma page does not state either way.)
- `PRAGMA integrity_check` returns a single row `ok` if no errors; it does not find foreign key errors (use `foreign_key_check`). `quick_check` is O(N) vs O(N log N) and skips UNIQUE/index verification. — [SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)
- WAL mode is persistent once set; `journal_mode` cannot change during an active transaction. Durability: WAL + `synchronous=NORMAL` is always consistent but a committed transaction "might roll back following a power loss"; WAL + `FULL` is ACID; `synchronous=OFF` risks corruption on OS crash/power loss. — [SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)
- `PRAGMA foreign_keys` is a no-op inside a transaction (must be set per connection, outside transactions). — [SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)
- Cloudflare D1: `batch()` "runs the statements in order in one SQLite transaction and commits them together"; if any statement fails, none take effect. D1 rejects explicit `BEGIN TRANSACTION` in `prepare()`, `batch()` and `exec()`; use `batch()` for atomicity. Use `bind()` with `?` placeholders. `exec()` is for maintenance/migrations only. An `UPDATE` matching no rows does not roll back a batch. — [Cloudflare D1 Worker API](https://developers.cloudflare.com/d1/worker-api/d1-database/)
- Veilbound already uses `Microsoft.Data.Sqlite` and has ad-hoc `ALTER TABLE` column checks rather than versioned migrations. — local file `scripts/systems/DatabaseManager.cs`

### Inferences
- **Schema (local SQLite, profile-scoped so guest and each logged-in account have separate progress):**
```sql
-- migration 1
CREATE TABLE profile (id INTEGER PRIMARY KEY, cloud_user_id TEXT UNIQUE, created_at INTEGER NOT NULL,
                      meta_currency INTEGER NOT NULL DEFAULT 0, meta_currency_earned_total INTEGER NOT NULL DEFAULT 0,
                      meta_currency_spent_total INTEGER NOT NULL DEFAULT 0, updated_at INTEGER NOT NULL);
CREATE TABLE unlock (profile_id INTEGER NOT NULL REFERENCES profile(id), unlock_id TEXT NOT NULL,
                     unlocked_at INTEGER NOT NULL, source TEXT, PRIMARY KEY (profile_id, unlock_id));
CREATE TABLE achievement (profile_id INTEGER NOT NULL, achievement_id TEXT NOT NULL, unlocked_at INTEGER NOT NULL,
                          PRIMARY KEY (profile_id, achievement_id));
CREATE TABLE stat_counter (profile_id INTEGER NOT NULL, key TEXT NOT NULL, value INTEGER NOT NULL DEFAULT 0,
                           PRIMARY KEY (profile_id, key));
CREATE TABLE codex_seen (profile_id INTEGER NOT NULL, kind TEXT NOT NULL, ref_id TEXT NOT NULL, first_seen INTEGER NOT NULL,
                         PRIMARY KEY (profile_id, kind, ref_id));          -- items/enemies/synergies discovered
CREATE TABLE completion_mark (profile_id INTEGER NOT NULL, character_id TEXT NOT NULL, mark_id TEXT NOT NULL,
                              achieved_at INTEGER NOT NULL, PRIMARY KEY (profile_id, character_id, mark_id));
CREATE TABLE sync_state (profile_id INTEGER PRIMARY KEY, last_pushed_at INTEGER, last_pulled_at INTEGER, dirty INTEGER NOT NULL DEFAULT 0);
PRAGMA user_version = 1;
```
- **Migration runner (C#, Microsoft.Data.Sqlite):**
```csharp
static readonly string[] Migrations = { /*1*/ Sql.V1, /*2*/ Sql.V2_AddCompletionMarks /* never edit old entries */ };
void Migrate(SqliteConnection c) {
    Exec(c, "PRAGMA journal_mode=WAL;"); Exec(c, "PRAGMA synchronous=FULL;"); Exec(c, "PRAGMA foreign_keys=ON;");
    long v = Scalar<long>(c, "PRAGMA user_version;");
    if (v > Migrations.Length) throw new InvalidOperationException("Save is from a newer game version");
    if (v < Migrations.Length) BackupFile($"veilbound_v{v}_{DateTime.UtcNow:yyyyMMddHHmmss}.db"); // before migrating
    for (int i = (int)v; i < Migrations.Length; i++) {
        using var tx = c.BeginTransaction();
        Exec(c, Migrations[i], tx);
        Exec(c, $"PRAGMA user_version = {i + 1};", tx);   // integer formatted, not bound
        tx.Commit();
    }
}
```
  The existing `Users/RunScores` tables become "migration 0 baseline" (detect legacy DB with `user_version = 0` but tables present, then mark as baseline).
- **Corruption protection:** WAL + `synchronous=FULL` for the small progression DB (writes are rare, cost negligible); run `PRAGMA quick_check` at startup and on failure restore the most recent rotating backup (keep 3, made with `VACUUM INTO 'user://backups/...'` or file copy when no connection is open); the cloud copy is the final fallback. Keep mid-run JSON save (`SaveManager`) separate; write it atomically (write `*.tmp` then rename).
- **Cloud sync (offline-first, merge rather than overwrite):** make all progression data monotonic so merge is commutative/idempotent (CRDT-like "grow-only" sets and max-registers):
  - unlocks, achievements, codex, completion marks: **set union** (keep the earliest `unlocked_at`).
  - lifetime counters: **max** per key (not sum, because both sides may already include the other's past) unless you track per-device contributions (G-Counter: `{deviceId: value}`, total = sum of per-device max), which is the correct CRDT for counts that grow on several devices.
  - meta currency (can go down when spent): store `earned_total` and `spent_total` as two grow-only counters (per-device G-Counters if multi-device play matters), derive `balance = earned - spent`; never sync the balance directly.
  - Flow: on login/app start and run end, `POST /progress/sync` with the full local snapshot (small: hundreds of rows), Worker merges with server state in one D1 `batch()` (`INSERT ... ON CONFLICT DO UPDATE SET value = MAX(value, excluded.value)` for counters; `INSERT OR IGNORE` for unlocks), returns merged snapshot; client applies with the same merge locally. Guest progress can be merged into an account on first login (ask the player).
  - D1 tables mirror the local ones with `user_id` instead of `profile_id`.
- **Anti-tamper (student-project level):** client-side data is always editable by a determined user; aim only at casual edits and leaderboard sanity: (1) server-side plausibility checks (counters cannot grow by more than X per sync interval; achievement prerequisites consistent; run score bounded by run duration), (2) leaderboard submissions include run seed, character, duration and item IDs so outliers can be flagged, (3) optionally store a local HMAC of the progression snapshot to detect naive DB edits (key embedded in the client, so it deters, not prevents). Do not spend effort on obfuscation.
- **Steam-independent achievements:** the local DB is the source of truth; cloud is a mirror; a future Steam adapter only mirrors IDs.

### Gaps
- No article on CRDT/offline-first merging specifically for game saves was fetched; the G-Counter/union reasoning is standard CRDT theory but uncited here.
- D1 batch size limits and Worker CPU limits were not covered by the fetched page.
- Whether `VACUUM INTO` is available in the SQLite version bundled by Microsoft.Data.Sqlite 8.0.11 (SQLitePCLRaw bundle) was not verified (`VACUUM INTO` requires SQLite 3.27+).

## 8. Testing patterns for these systems in Godot C#

### Takeaway
Keep item/stat/synergy/pool/achievement logic in pure C# (no `Node` dependency) so it can be tested by a plain xUnit/NUnit test project via `dotnet test`, and reserve GdUnit4 (with Godot runtime) or headless test scenes for integration tests that need nodes, physics or resources.

### Cited Findings
- The GdUnit4 C# setup page URL tried returned 404, so no current GdUnit4 package/attribute details are cited from primary docs in this pass. — attempted [gdUnit4 docs](https://mikeschulze.github.io/gdUnit4/latest/csharp_project_setup/csharp-setup/)
- Isaac's API demonstrates how much item logic can be expressed as reactions to engine callbacks, i.e., logic separated from engine entities via an event surface, which is what makes headless testing feasible. — [IsaacDocs: ModCallbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html)

### Inferences
- **Project layout:** `Veilbound.csproj` (Godot) + `Veilbound.Core` (class library, net8.0, no Godot reference: stats, effects interfaces, pools, synergies, achievements, merge logic) + `Veilbound.Tests` (xUnit referencing Core). Where Core needs Godot types (`Vector2`, `Color`), either use `System.Numerics` in Core or keep those in the Godot layer. If splitting projects is too much churn, an alternative is to keep files in the Godot project but write them engine-free and link them into the test project via `<Compile Include="..\scripts\core\**\*.cs" />`.
- **Highest-value tests:**
  - Stat stack ordering/clamps (flat then additive% then multiplicative%) with table-driven cases.
  - Data validation: unique IDs; all references (synergies, pools, starting items, unlocks, achievements) resolve; no orphan locked content; every icon path exists (this last one needs Godot, do it at game startup in debug builds with `ResourceLoader.Exists` and `GD.PushError`).
  - Pool determinism: same seed produces same item sequence; removed items never reappear; empty pool returns filler.
  - Proc guard: an on-hit item that deals damage cannot recurse past `MaxProcDepth`; a split projectile does not split again.
  - Achievements: replay synthetic events, assert unlocks and counter persistence through an in-memory store; achievements unlock exactly once.
  - Sync merge: property-style tests that `Merge(a,b) == Merge(b,a)`, `Merge(a,a) == a`, and `Merge(Merge(a,b),c) == Merge(a,Merge(b,c))`.
  - Migrations: open an in-memory SQLite (`Data Source=:memory:`), apply all migrations, assert `user_version`; also migrate a checked-in fixture of an old-version DB.
- **Integration/headless:** a `tests/` scene that spawns the player with a list of item IDs and fires N shots, run via `godot --headless` in CI or manually; or GdUnit4 for scene-level assertions (verify current package names/attributes in GdUnit4 docs before adopting).

### Gaps
- GdUnit4 current (2025-2026) package names, `[RequireGodotRuntime]`-style attributes, and `dotnet test` adapter support were not verified because the docs page 404'd; check the GdUnit4 GitHub README (godot-gdunit-labs / MikeSchulze) directly.
- No source checked on running Godot 4.7 `--headless` with C# test scenes in CI.
