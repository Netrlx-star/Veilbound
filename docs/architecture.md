# Veilbound architecture

How the game is put together: the systems, how they talk to each other, and where data lives.
Diagrams use Mermaid (GitHub renders them). Engine: Godot 4.7 (.NET, C#), Compatibility renderer.

## 1. Overview

```mermaid
flowchart TB
    subgraph Autoloads["Autoloads (live for the whole game)"]
        GM[GameManager<br/>run state, scene changes]
        SM[SettingsManager]
        DB[DatabaseManager<br/>SQLite + cloud API]
        AM[AudioManager<br/>procedural SFX]
        PM[ProgressionManager<br/>achievements, unlocks]
        SF[ScreenFader]
        GM --- PM
        GM --- SF
    end

    subgraph Menu["Main menu scene"]
        MM[MainMenu<br/>hero altar, difficulty ladder]
        MOD[Settings / Leaderboard / Account /<br/>Achievements / Reliquary / Credits windows]
    end

    subgraph Run["Game scene (one run)"]
        G[Game]
        RM[RoomManager<br/>floor layout, rooms, pedestals]
        P[PlayerController<br/>hero from CharacterDef]
        HUD[HUD + GameOverScreen]
        E[Enemies and bosses]
    end

    MM -->|StartNewRun / Continue| GM
    GM -->|fade + change scene| G
    G --> RM & P & HUD
    RM --> E
    DB <-->|HTTPS JSON| CW[(Cloudflare Worker + D1)]
    DB <--> SQL[(veilbound.db)]
    PM <--> SQL
```

## 2. Data-driven content

Heroes, items, synergies and achievements are typed C# tables with permanent snake_case ids.
Saves, synergies, pools and unlocks refer to ids, never display names. `ContentValidator` checks
the tables at startup (debug builds) and in the tests.

```mermaid
flowchart LR
    CD[CharacterCatalog<br/>8 heroes] --> PC[PlayerController]
    ID[ItemData / ActiveItemData<br/>53 relics, 12 actives<br/>rarity · pools · tags] --> POOL[ItemPool<br/>seeded draws]
    TO[TrinketData / OmenData<br/>6 trinkets, 5 Omens] --> PC
    SY[SynergyData<br/>pairs + 3-of-a-set transformations] --> PC
    AC[AchievementCatalog<br/>51 achievements] --> PM[ProgressionManager]
    PM -->|ItemUnlocks.IsAvailable| POOL
    POOL --> PED[Pedestals]
    PED --> PC
    CV{{ContentValidator}} -.checks.-> CD & ID & SY & AC
```

## 3. One event hub

Gameplay code only announces what happened (`GameEvents.Raise…`). Item effects, achievements and
run statistics listen. Each listener runs isolated, so one failure cannot break gameplay.

```mermaid
flowchart LR
    subgraph Raised by gameplay
        A1[PlayerAttacked / PlayerDashed]
        A2[PreHit / EnemyHit]
        A3[EnemyKilled / BossDefeated]
        A4[RoomEntered / RoomCleared / FloorReached]
        A5[RelicAcquired / SynergyActivated / ShopPurchase]
        A6[RunStarted / RunEnded / PlayerDamaged / WardBroken]
    end
    GE((GameEvents))
    A1 & A2 & A3 & A4 & A5 & A6 --> GE
    GE --> IE[ItemEffects<br/>on-hit, on-kill, familiars, auras]
    GE --> PM[ProgressionManager<br/>counters → achievements → unlocks]
    GE --> T[Tests<br/>RaisedCount]
```

## 4. Combat: one hit pipeline for every hero

Tears, the sword arc, the Blade Echo and item procs all go through `CombatPipeline.HitEnemy`, so an
on-hit relic works for ranged and melee heroes alike. A proc guard (coefficient + chain depth ≤ 2)
stops effects from triggering each other forever.

```mermaid
flowchart LR
    T[Tear] --> HC
    S[Sword arc] --> HC
    BE[Blade Echo<br/>carries projectile behaviours] --> HC
    PR[Item procs<br/>arcs, bursts, moths] --> HC
    HC[HitContext<br/>damage, statuses,<br/>proc coefficient, depth] --> PRE[PreHit listeners<br/>e.g. Executioner's Brand]
    PRE --> DMG[Damage + knockback + statuses]
    DMG --> POST[EnemyHit listeners<br/>Stormglass, Rosary, Hymn]
    POST -.chained hit, depth+1.-> HC
```

Projectiles carry a list of small behaviour objects (`IProjectileBehaviour`: pierce, bounce, split,
homing, spectral, swell, fire burst). Player stats are a modifier stack (`StatBlock`):
`(base + Σflat) × (1 + Σ%) × Π(1 + mult%)`, clamped, recomputed only when something changes.

## 4b. Bosses: attacks as data

All three bosses run on the shared spine: they derive from `SpineBoss` (`scripts/bosses/spine/`). A boss is a `BossDef`: its
attacks (`AttackDef`: a list of steps) and its phases (HP threshold, deck of attack ids, rest,
transition). An `AttackRunner` plays one attack on the physics tick: **telegraph** (a floor decal or
the boss's own visual; aimed warnings lock before firing; parryable ones flash gold) →
**damage** (emitter bursts from `PatternMath`, or a boss-specific custom step such as a charge) →
**recovery**, whose first seconds leave the boss **Exposed** (+25% damage). No wall-clock timers,
so attacks can be stepped in tests and slowed by statuses (Freeze halves their speed).

```mermaid
flowchart LR
    SEL[AttackSelector<br/>seeded shuffle bag] -->|next attack| RUN[AttackRunner]
    RUN -->|telegraph / emit / custom| HOST[SpineBoss + boss subclass]
    HOST --> POOL[BossBulletPool]
    HOST --> DEC[TelegraphDecal]
    HIT[TakeDamage] -->|ModifyIncomingDamage| LOCK[phase lock · Exposed · Broken]
    LOCK --> BRK[Veil Break meter]
    AUD[BossAudit] -.checks.-> DEF[BossDef data]
```

- **Seeded and position-independent:** each fight has its own streams (`BossRng`: deck, params,
  fx) from the run seed, boss and floor. The deck is a shuffle bag; a move out of range is skipped
  without using randomness, and every attack draws a fixed number of parameters, so the same seed
  gives the same fight wherever the player stands (Daily Rite).
- **Phase lock:** HP stops at a phase threshold until the transition (invulnerable, bullets
  cleared, banner) has played; burst damage cannot skip a phase.
- **Guard:** outside openings, damage above `MaxHealth / GuardSeconds` a second is weakened, but never below 40%
  (`SpineBoss.GuardFactor`). The rate leaves out the difficulty's share of the health, so it is the same on every
  difficulty. Exposed and Broken bosses have no guard. `BaseHealth` and `GuardSeconds` are part
  of `BossDef`, so the generated balance sheet shows them.
- **Veil Break meter:** a parry adds 35, popping a fragile bullet 10, damage while Exposed 1 per 1%
  of max HP; full = 2.5 s Broken at +50% damage, then a 12 s lock. Blade and ranged heroes both
  have a way to fill it.
- **Bullets** come from a per-fight pool (256); kinds are normal, fragile (popped by tears and
  blades) and parryable (deflected by blades).
- **Fairness is checked, not assumed:** `BossAudit` steps every attack and fails the content
  validator if a warning is under 0.35 s (0.40 s for melee), an aim locks later than 0.25 s
  before firing, damage starts during a warning, a bullet reaches 60 px less than 0.6 s after its
  warning starts at the fastest possible bullet speed, a signature move leaves under 1 s of
  opening, a ring gap is narrower than the hero, a drifting gap moves faster than the slowest
  hero can walk, or a spiral's arms leave no room for the hero between them.
- **Readable in any light:** enemy bullets and boss warnings are drawn unlit (`RoomLighting.Unlit`),
  because their colour carries a meaning: gold can be parried, violet can be popped.

### Rig toolkit: procedural animation without an animator

`scripts/bosses/rig/` holds small, engine-light helpers that every boss rig shares. They drive
**looks only**: windups, aim locks and strike frames still come from the attack data on the
physics tick, so a spring that overshoots can never change when damage happens.

| Helper | What it does |
|---|---|
| `SecondOrderDynamics` (+ `2` for Vector2) | a spring with frequency, damping and initial response (a negative response first moves the wrong way: free anticipation); stays stable on slow frames |
| `TwoBoneIk` | knee or elbow from the law of cosines; clamps unreachable targets, bends to a chosen side |
| `VerletChain` | a rope (silk thread, cape) pinned at one end; never stretches, may go slack |
| `LegStepper` + `LegGait` | planted feet that step on a 0.18 s arc once pulled past a threshold, landing a little ahead; groups of legs alternate, steps get quicker at speed, a teleport re-plants the feet |
| `AfterimagePool` | up to 8 reused, fading Sprite2D copies for fast moves (no particle trails in Compatibility) |
| `PixelSnap`, `RigLayers` | whole-pixel positions, stepped rotations and pre-rotated frame choice; the Root → Attack → HitReact → Parts node stack so motions never overwrite each other |

The Veil Goliath's rig (`GoliathPuppet`) uses the same helpers: its body sprite is cut without
forearms or fists, and the rig adds two-bone IK arms drawn on the art's 2 px grid, fist sprites
that follow their pose targets through springs, a squash spring with anticipation (feet kept on
the floor), a separate hit-react spring, a three-step jaw and a furnace glow. The boss only sets
targets, so attacks and hits never overwrite each other's motion. Arms stretch up to half their
length on a big swing and the fist stops there, so it never leaves its arm; poses of a move hold
until the move sets the next one, because a timer would run out early under Freeze.

Fairness rules its landing follows: the landing spot is always inside the room, the shockwave
(`GoliathShockwave`) glows for 0.35 s before it moves or hurts and ends with its attack (Break,
phase change, death), and a hero under the landing can hit the boss at once while it doesn't touch
them until they step off.

The Shadow Weaver's eight legs (`WeaverPuppet`) keep their feet planted on the floor while the body
moves over them and step in a spider's tetrapod gait (four legs at a time), with two-bone IK knees
bending the way the drawn legs do. Her abdomen is a sprite of its own on a loose spring, the eyes and
spinneret glow, a `VerletChain` thread trails behind her, and a taut one holds her when she hangs.

Her fight is about the floor. What she leaves on it can always be removed or read:

- **Breakable silk** (`IBreakable`): one slash or explosion cuts a web or an egg sac; a sac also bursts
  under one tear, a web under three (tears fired from inside it don't count). At most 4 webs lie at
  once and at most 4 brood (flies and unhatched sacs together); brood drops nothing and counts as no kill.
- **Loom Lattice** (`LoomThread`): threads cross the room at right angles, one of each set through the
  hero, parallel ones at least 136 px apart, so shelter is always a few steps away. They hurt only when plucked.
- **Veil Step:** she can be hit while she fades and is untouchable for 0.25 s; a Break or phase change at
  any point brings her back whole, and she doesn't touch a hero she arrives on until they step off.
- A phase change and her death clear every web and sac.

The Veil Sovereign (`SovereignPuppet`) has two IK arms, two blades taken from 32 pre-drawn directions (so
they stay crisp at any angle), two `VerletChain` ribbons, crown shards that orbit faster while a move
winds up, and a second set of textures for the eclipse at 40%. The sweep's cone (`SovereignSweep`) has no
clock of its own: the boss sets its `Progress`, so Freeze slows warning and blades together.

- **Blade Charge** goes through the hero, hurts once and doesn't push; only a wall in front stops it, which
  leaves the boss Exposed for longer than a miss does.
- **Verdict Wall** (`VerdictLanes`): feathers cross the whole room in two waves with one 110 px lane left free
  in each. The lanes are on the floor from the moment it glides to the wall. No other attack starts until
  the last wave has passed the hero, so nothing ever overlaps it.
- **Last Rite** (last 10%): it kneels in the middle of the room, Exposed for +50% damage, and repeats one move.
- Its tears are ember orange and the lance circles orange-red: gold is kept for "parry this", violet for "pop this".

The looks the drawn parts of all three rigs copy from the body's shader (hit flash, dissolve) come from `ShaderLook`.

### Impact, sound and comfort settings

- **Item timers** (Bramble Mail, Hourglass, Shadowstep) count `GameManager.GameTimeUsec`, never the PC's clock: it stops
  while paused, slows with the game, and keeps the same seed giving the same run on a busy PC.
- **Freezes** go through `TimeScaleService` (real seconds): parry 0.12 s, phase change 0.15 s, kill 0.2 s and
  then 1 s at 0.35 speed. Ordinary hits on a boss never freeze the game.
- **Big moments** also send out a ring (`BossWave`) and one pale full-screen pulse (`ScreenFlash`): at most
  0.18 alpha, never red, never two within half a second.
- **A sound per attack family.** Every `TelegraphDef` names its `Cue`; sweeps, charges, leaps, fans, rings,
  spirals, falling things, silk, teleports and the Verdict Wall each have their own, played without pitch
  variance. `BossAudit` rejects a warning without one. When an aimed warning stops following, it ticks and
  its edge turns white.
- **A sound that plays changes its volume in one place** (`MusicDirector.SetVolume`), under the lock of the sound
  thread: Godot 4.7 deletes the old value while that thread may still be copying it, a rare crash until December 2026
  (`docs/sound-crash.md`).
- **A timer with something to do** is made by `GetTree().After` (`Later.cs`), which lets go of its caller once it has fired.
- **States have shapes:** a turning broken ring while a phase change makes the boss untouchable, a ring while
  Exposed, a wide double ring while Broken.
- **Settings:** Screen Shake (0-100%, read by `CameraShaker`), Screen Flashes (off, reduced, full, through
  `SettingsManager.FlashStrength`) and Boss Damage Numbers. The gold flash before a parryable strike is
  information, so no setting dims it and hit flashes don't draw over it.

### Another face

`BossForms` deals one of the first two bosses of every three floors a second form (the Quenched Goliath, the Moulted Weaver); floors 4 to 6
turn the choice around. It is on from dungeon version 5, also in the Daily Rite, and off in Trials, at the stations and in older runs. A form is an entry of its own in
`BossCatalog` with its own `BossDef`, so `BossAudit` checks it like a boss, and its own random streams, so the known fights stay as they
were. Records, marks and achievements keep the known boss's name; only what the player reads changes (`ScreenName`).
Measured: `docs/boss-forms.md`.

### One boss alone

BOSSES in the menu starts a single fight (`BossDuels`): one room, one boss in either form, the hero with the plain kit. It is a run that leaves
nothing behind: `GameManager.ActiveDuel` is set from the start until the menu is built again, and as long as it is, `SaveManager.Off` stops every save and
`ProgressionManager.Counting` every counter, goal, achievement and upload. The boss enters when the fade has gone, the time runs without its entrance, and a
win counts from the blow if the hero lives. The end has a signal of its own (`GameEvents.DuelEnded`), so the end of a run is never touched. The only
thing written is the best time and the fewest hits, as preferences that stay on this PC (`pref_duel_...`), one pair for each boss, hero, Path and difficulty.
`test_boss_duel` compares every table and the saved run before and after.

## 5. Runs are seeded

```mermaid
flowchart LR
    SEED[Run seed] --> FNV[FNV-1a per stream name]
    FNV --> F[floors stream → layout]
    FNV --> I[items stream → pedestal items]
    FNV --> M[mummer stream → random hero kit]
    SEED --> R["one generator per room (floor + cell)<br/>enemies · obstacles · drops · shop · curse"]
    F & I & M --> SAVE[(Save file v3:<br/>seed + stream states +<br/>removed items + room items)]
```

The same seed gives the same floors, rooms and items. What is in a room comes from its own generator
(`RunRng.ForRoom`), seeded with the run seed, the floor and the cell, so the order in which the hero
walks doesn't matter; each enemy gets its own seed for its champion roll, start values and drop. A trinket or curse
appears once a run, so one that was already found is replaced by another.
Only moment-to-moment behaviour (wandering, luck-based relics) and looks use Godot's global generator. Unlocks are read when a run starts, so earning
something mid-run never changes that run. The showcase demo (Ctrl+Shift+D) uses a fixed seed and
planned floor-1 items.

## 6. Persistence

| Data | Where | Notes |
|---|---|---|
| Settings, key bindings | `user://settings.cfg` (SettingsManager) | per device |
| The win | `GameManager.RunWon`, saved with the run | true when the boss of floor 3 falls and the hero lives; counted once, when the run ends in any way |
| Run in progress | `user://veilbound_run_*.json` | version 3: item ids, seed, pool state; v1/v2 still load |
| Accounts, run scores | SQLite `veilbound.db` (Users, RunScores) | legacy schema = v0; a run that couldn't be sent waits with `Synced = 0`, and its `PlayedAt` names it, so the server counts it once |
| Progression | SQLite (Profiles, Unlocks, Achievements, StatCounters, CodexSeen, CompletionMarks) | per profile: `guest`, `user:<id>`, `demo`; schema v6 via `PRAGMA user_version` migrations, file backed up first |
| Run history (the Chronicle) | SQLite (RunHistory, RunRelics, RunDamage) | this PC only, also for guests; never synced |
| Cloud progress | D1 (ProgressUnlocks, ProgressAchievements, ProgressCounters, ProgressCodex, ProgressMarks) | `POST /api/progress/sync` after sign-in and every run end; guest progress can be merged into an account once |
| Leaderboards | Cloudflare Worker + D1 (RunScores with `Mode`, `Seed`, `DailyDate`) | standard board and one Daily Rite board per day (best run per player); hero whitelist in `backend/src/heroes.js`; light plausibility checks |

Progress rows only grow (unlocks/achievements inserted once, counters keep the larger value), so saving
is idempotent and the cloud merge is conflict-free: the server keeps the union of every set and the
maximum of every counter, and returns the merged state, whatever order devices sync in.

**Soul Ash and the Reliquary:** every run earns Soul Ash (floors x2, bosses x3, a win +10, x1.5 on
Hard and x2 on Nightmare; +5 per achievement; +15 the first time a Trial is won). It is stored as two
counters that only grow, `ash_earned` and `ash_spent`, so the balance survives the max-of-counters
cloud merge. It buys only sideways options (`MetaCatalog.cs`): two **vestments** per hero (an
alternate starting kit that trades a bomb, key, coins or the starting active for an item), **skins**
(palettes from Hard/Nightmare completion marks, or bought), and **pool curation** (seal up to 5 found
items out of the pools; consecrate a locked item to unlock it early). Choices (equipped vestment,
skin, seals) are `pref_*` counters that can go down and are never synced. Nothing raises damage,
health or speed, so ranked runs stay comparable; the Daily Rite ignores vestments and seals.

**Trials:** six fixed-modifier runs unlocked by a Hard win (Glass Pilgrimage, Pauper's Road,
Lightless Descent, Bloodtide, Oath of Steel, Ember Rite). `GameManager.ActiveTrial` is saved with
the run; each rule is one check (`TrialIs(id)`) at the place it changes. Trial runs are never ranked.

**Daily Rite:** one seeded run per UTC day for everyone: seed = FNV-1a of the date, hero of the day
rotating through the roster, Normal, every item in the pool. Game (`DailyRite.cs`) and server
(`backend/src/daily.js`) compute the same values; the server rejects daily runs whose seed, hero,
date or difficulty don't match.

## 7. Testing

`tests/run_tests.ps1` runs more than 100 suites that drive the real game in an isolated user folder
(`override.cfg` → `VeilboundTest`, no server). A full run (140 suites on 30 December 2026) adds `-Heavy` (long boss
fights), `-Window` (suites that need a picture: flashes, first-use hitches) and `-Cloud` (the Worker API and the
game against a local throw-away Worker). It never touches the player's save or the live server.

- Feature suites: content data, combat pipeline, heroes with their elements, powers and Paths, progression,
  meta-progression, run history, save and continue, floors, fight rooms and guests, secret rooms, enemies, bosses
- `test_content_version` keeps a fingerprint of the dungeon: rooms can't change without a new version
- A smoke tour: every hero with every relic, active, trinket and Omen, three floors
- A balance benchmark: every hero against the same fixed wave (clear time, damage taken)
- `docs/balance.md` is generated from the same tables (`BalanceSheet`) on every test run
- A program that crashes leaves a report in `%TEMP%\veilbound-tests\crashes`, which shows the place

Details and coverage: [testing.md](testing.md); latest results: [test-results.md](test-results.md).

## 8. Folder map

| Folder | Contents |
|---|---|
| `scripts/systems` | GameManager, RoomManager, Database/Progression, GameEvents, RunRng, CharacterDef, validators |
| `scripts/player` | PlayerController, PlayerStats + StatBlock, CombatPipeline, Projectile + behaviours, HeroPowers, ElementArt |
| `scripts/items` | Item tables, ItemPool, ItemEffects (+ familiars), pedestals, pickups |
| `scripts/enemies`, `scripts/bosses` | Enemies, status effects, bosses |
| `scripts/ui` | Menus, HUD, windows, theme, pixel glyphs |
| `backend/` | Cloudflare Worker (accounts, scores, leaderboards, progress sync, Daily Rite) |
| `tests/` | Test suites (`game/`, `cloud/`), the runner and the balance-sheet generator |
| `docs/` | Design document, architecture, balance sheet, testing and test results |
| `assets/` | Art manifest, fonts, icons; licensed packs in `assets/licensed` (not in git) |
