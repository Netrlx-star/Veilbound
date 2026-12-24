# Plan from the diploma standpoint: a small whole, shown well, measured with people
Written 2026-12-24 at commit `5cb4ce9`. Code was read; nothing was built, run or played.
Marks: **[F]** read in our code or result files. **[C]** calculated here. **[G]** guess, to be settled by a test.
Effort: small, medium or large, compared with work already in the repo. No hours.
## 1. The idea in short
The game does not lack content for a diploma. It lacks four things that an examiner meets within 15 minutes:

1. **Nobody can simply pick it up.** By default the hero shoots only where he last walked, and no screen in the first minutes names the attack key [F].
2. **Floor 1 is the thinnest part, and everyone sees it.** Two foes that both look like slimes, five fixed layouts, 29% of the fights with one kind only [F].
3. **The strongest work is invisible.** Seeded runs, the fairness audit of boss attacks, bots and an offline queue run behind the picture. No view shows them.
4. **No person but the builder has judged it.** All numbers come from bots.

So: open the door, make 18 rooms worth remembering, build a demonstration that shows the technology live, and prove the changes with several small rounds of people. After that only one content phase, then stop.

**The hard cut.** New from now until hand-in: 13 layouts, 18 enemy groups, a choice of two relics, 2 floor rules, 1 enemy. No new hero, boss, mode, currency, item batch or online feature.

**Rules for every phase**
- Each phase ends in an exported build that could be handed in as it is. Work may stop after any phase.
- One change, one commit, one measurement. What is not ready on its stop date moves behind the line; the build does not wait.
- New suites go into `tests/run_tests.ps1`; the full test set runs before each export.
## 2. Overview

| Phase | The player notices | Effort | Seeds | When |
|---|---|---|---|---|
| 0 Baseline | nothing; we get "before" evidence | small | same | 24 to 27 December |
| 1 The open door | mouse aim, keys on the floor, honest labels, no lost runs | medium | same | to 27 December |
| 2 Eighteen rooms | no room twice in a run, foes that work together, a real choice of relic | large | **all change once** | to 1 January, freeze on 2 January |
| 3 The demonstration | a guided showcase and the "Glass View" | medium | same | to 3 January |
| 4 Round two | whatever the testers stumbled over is gone | medium | same or one step | January |
| 5 Three places | each floor has one rule of its own | large | all change once more | after round two |
| 6 Sealed | nothing breaks, on any PC | medium | same | before hand-in |

If time gets short, cut from the back: 5 first, then the choice of two in phase 2. Never cut 0, 1, 3, 4 or 6. If Christmas brings only half the work, phase 3 comes before phase 2: a shown game beats a larger one.
## Before 4 January 2027
### Phase 0: Baseline
**Goal:** evidence from the present build, before anything is improved. It cannot be collected later.
- **Round A:** 2 people who have never seen the game, 20 minutes each, on the build that exists (`bcc8569`). Screen recording, silence, no help until someone is stuck for three minutes. Use letters, not names. If only one person is there, one is enough to start.
- **Ten points, written down before the test**, each answered yes or no with a time:
  1. hits something within 60 s; 2. shoots one way while walking another; 3. leaves the first won room alone; 4. uses the dash once;
  5. can say what a taken relic does; 6. buys something, or refuses it knowingly; 7. can say what took the last heart;
  8. reaches the first boss; 9. blade: strikes at the gold flash; ranged: names a safe spot; 10. starts a second run unasked.
- **Weak laptop:** one Goliath fight with VSync off, four times: fullscreen or 1280x720 window, "Low Graphics" on or off. Write down the frame rate.
- **A safety video:** five minutes of the present game, so that a demonstration exists from today on.

**Files, tests:** none in the game; the result table goes where the user wants it (question 6). **Risk:** nobody has time over the holidays; then phase 1 starts anyway and round A is lost as "before" evidence.
**Left out:** questionnaires. Two people can't carry them.
### Phase 1: The open door
**Goal:** a stranger starts, aims, hits and understands, with nobody beside them. Nothing here changes a seed.
#### 1a. Free aim, one mode that accepts everything
(the most important single change)
- New value at the end of `ShootingControlMode`: `Free` = 3. Order of priority: arrow keys, then the left mouse button towards the cursor, then F in the walking direction. Nobody has to choose a mode, and keyboard-only play stays complete.
- Right mouse button = active item; Shift, E and Q stay. A small drawn crosshair in the hero's element colour.
- The Pyre holds and releases the left button as he now does with F. The blade swings towards the cursor.
- `Free` becomes the default. A settings file written on first launch already contains the old default [F: `LoadSettings` saves it], so the stored value says nothing about a choice. Add a key `ShootingModeChosen`; without it, the old default is read as `Free` once.
- The bots stay on `Hybrid` (`SetShootingMode(2)`) [F], so all old measurements remain comparable.
- **Fairness note:** free aim helps ranged heroes most and blades hardly at all, because a blade already covers its sides. That narrows the present gap (Bladesmith 17.1 s, Wanderer 46.7 s against the Goliath) [F]. No hero's numbers are touched until this is measured in phase 4.
#### 1b. "First Steps": the keys stand on the floor
- The start room is empty and safe [F]. Four faint carvings on its floor: *Move*, *Strike*, *Dash*, *Map*. Each shows the real key through `GetActionKeyName`.
- Each fades for good once its action was used. All four done, or three runs finished: they never return. Model: `ParryHint` and its `[Hints]` settings.
#### 1c. Labels that say what happens

| Now | New |
|---|---|
| SANCTUARY CODEX | SETTINGS |
| SURRENDER TO VOID (menu / pause) | QUIT GAME / SAVE & EXIT TO MENU |
| CRUCIBLE OF DREAD | DIFFICULTY |
| ▼ FLOOR 4 (beside the portal) | ▼ ENDLESS DEPTHS · the win is only in the portal |
| floor 1 subtitle | "Three floors down, the Veil Sovereign waits" |
#### 1d. No silent losses
- Starting a new run, a Daily Rite or a Trial, and restarting from the pause, ask first if a run would be lost. The dialog exists for guest progress and is copied.
- The account window no longer opens by itself. Its button stays in the menu. A guest's scores are kept locally as before.
- The run file is written to a second file and swapped, the last good one is kept. An unreadable save says so instead of doing nothing.
- Bosses beaten are saved with the run, so Soul Ash is right after Continue (today 19 instead of 25 in the worked example).
#### 1e. Items and hits can be read
- A free relic shows its name and one line of effect within 52 px, as shop wares already do.
- Movement and attack keys no longer close the item banner; every other key still does, as the user asked.
- **"Felled by":** each hit names its source. The end screen says "Felled by the Horned Charger's rush" and gives one tip that fits the source. A second method `TakeHitFrom(int amount, HitSource source)` sets the source and calls the old `TakeDamage`, so existing test calls keep working. About ten places in `scripts/` deal damage to the hero [F].
#### 1f. Two promises kept
- Freeze stops ordinary foes. Today a frozen Shooter still shoots, because `CanAct` is always true [F by reading; prove it with a failing test first]. Bosses override `CanAct` and keep their own rule.
- The Plague champion gets its cloud: 0.6 s mark after death, then a pool of radius 48 for 3 s that hurts once per second. At most two pools at a time.
#### 1g. The run log
- One JSON-lines file per run under `user://runlogs/`, off by default, switched on by a tick "Playtest log (stays on this PC)" in the settings.
- Lines: run (random id, tester letter, build, seed, hero, difficulty, mode), room (type, foes, time, health in and out), hit (source, amount, paid with health, Ward or coins, place), choice (offered, taken, coins), boss (start, phase, end, hearts lost, parries, dashes), end (won, felled by, left).
- Wards and coins return early in `TakeDamage` and never raise `PlayerDamaged` [F], so the hit line needs its own event, `HitTaken`, raised before those branches.
- The log draws no random numbers. Each line is written at once, so a crash loses nothing.

**Files:** `PlayerController.cs`, `SettingsManager.cs`, `SettingsMenu.cs`, `project.godot`, `MainMenu.cs` and `.tscn`, `PauseMenu.cs` and `.tscn`, `GameManager.cs`, `SaveManager.cs`, `ProgressionManager.cs`, `ItemPedestal.cs`, `ItemBannerCloser.cs`, `GameOverScreen.cs`, `GameEvents.cs`, `BaseEnemy.cs`, `EnemyProjectile.cs`, `BombEntity.cs`, the three boss scripts and `GoliathShockwave.cs`, `Trapdoor.cs`, `VictoryPortal.cs`, `DifficultyScaler.cs` (text); new `scripts/ui/FirstSteps.cs`, `scripts/systems/RunLog.cs`, `scripts/player/HitSource.cs`. `HUD.cs` is not touched; additions go through `HudSkin.cs`.

**Tests:** `test_free_aim` (priority of the three inputs, eight cursor angles, old settings file, Pyre release), `test_first_steps`, `test_no_silent_loss`, `test_run_log` (same seed with and without the log gives the same rooms; every damage source has a name), `test_enemies` extended (frozen Shooter, Turret and Charger do nothing), `test_save_continue` extended (bosses beaten, broken file). `test_item_banner`, `test_first_use` and `test_flashes` need small changes.

**Effort:** medium, like coins and shops, but spread over more files.
**Risks:** a mouse click on a menu must not fire a shot on closing; new input needs the three places named in the vault pitfall. The run log could grow into a system: fixed list above, nothing more.
**Left out:** gamepad (phase 4, if one is at hand), translation, assist mode, colour-blind modes, lasting sign-in.
### Phase 2: Eighteen rooms ("content 2")
**Goal:** in a normal run no room and no enemy group appears twice, and each floor feels planned.

The number is not taste. A floor has at most 10 rooms; without start, boss, treasure and shop that is at most 6 fights [F]. **Six layouts and six groups per floor therefore guarantee zero repeats in a three-floor run [C]**, with 18 instead of the 45 to 60 the genre comparison suggests.
#### 2a. `ContentVersion` first
- One constant, one field in the save, one local database column as a new migration, and the fingerprint test: hash of grid, relics, rooms and drops for three seeds and one Daily date. If the hash changes and the number does not, the test fails. The number goes from 1 to 2 with this phase.
- A Daily Rite continued across versions is not ranked, and says so. The game may send the number at once; the Worker in the repo ignores unknown fields until the user deploys a new one [F].
#### 2b. `RoomLayoutCatalog`: 18 layouts as text grids with permanent ids
- Five exist and keep their shapes; 13 are new. The grid is re-centred: origin (154, 108) instead of (120, 90), which is 34 and 18 units off today [C].
- Signs: `R` rock, `P` pot, `s` place for a foe, `t` place for a Turret, `g` grate (used in phase 5, empty until then). At least 12 places per layout.

| Floor | Character | Layouts (`*` exists today) |
|---|---|---|
| 1 Sunken Crypt | open, few stones, readable | `open_arena`*, `corner_stones`*, `two_graves`, `long_aisle`, `broken_ring`, `urn_garden` |
| 2 Astral Sanctum | pillars and lines of sight | `cross_pillars`*, `orbit`, `crescent`, `twin_columns`, `star_map`, `split_nave` |
| 3 Veil Core | lanes and islands | `stone_rows`* (now PerimeterPits), `heart_stone`* (cluster), `three_lanes`, `throne_steps`, `four_islands`, `narrow_waist` |
- Each is dealt with one of four mirrorings. The layouts are dealt to the cells when the floor is made, from the stream `layout`, so the walking order cannot matter.
- From floor 4 on all 18 are shuffled for each floor, with no repeat inside a floor.
#### 2c. `EncounterCatalog`: 18 groups
(S Slime, F Fly, H Shooter, A Chaser, C Charger, T Turret)

| Floor 1 | Floor 2 | Floor 3 |
|---|---|---|
| `first_steps` 2S | `bull` C 2F | `sentry` T 2A |
| `swarm` 3F S | `hunt` 2A H | `battery` T H 2F |
| `watcher` H S | `crossing` 2C S | `stampede` 2C 2A |
| `cover` H 2F | `press` 2A 2S | `siege` 2T 2S A |
| `hop` 2S F | `volley` 2H C | `gauntlet` 2H 2C S |
| `crowd` 2S 2F | `flock` 4F H | `court` T C H 3F |
| 3.0 foes on average | 3.5 | 4.5 |
- The averages of the six groups equal today's (floor 1 lands slightly lower, because `first_steps` always appears) [C], so score, coins and length should stay close. The kinds per floor become 3, 5, 6 instead of 2, 3, 6: the Shooter comes to floor 1, alone among ranged foes.
- `first_steps` always goes to the fight room nearest the start; the others are dealt at random from the stream `squad`.
- Normal uses the table as written. On Hard, on Nightmare (which takes the table of the next floor) and from floor 4 on, foes of the group's own kinds are added until today's `GetEnemyCount` is reached.
#### 2d. Fair places
- Stones first, then foes on marked places. A place counts only if it is at least **220 units from every door of the room** and 60 from the next foe. All doors are checked, not only the one used, so the walking order cannot matter.
- Today one foe in 20 starts within 120 units of the hero, and places can lie inside stones [F].
#### 2e. Six foes that look like six
- The Fly gets drawn wings and floats; the Turret gets a stone base and an eye. Both are code-drawn parts above the existing sheet, so the names, sounds and pictures finally match. The licensed files stay unchanged.
#### 2f. The choice of two
(comes last in this phase; first to be dropped)
- The treasure room shows two relics 200 units apart. Taking one makes the other crumble in 0.4 s.
- The first is drawn as today. The second comes from the stream `choice`; at most one of the two may be a plain number relic. Both leave the pool.
- Under each name stands what it leads to: "Mothkin 1 of 3", "pairs with your Solar Core". The pause menu already has these texts.
- Boss, shop and secret rooms keep one relic. If median boss time with a build drops by more than 10%, the relics are lowered, not the bosses raised.

**Files:** new `scripts/environments/RoomLayoutCatalog.cs`, `scripts/enemies/EncounterCatalog.cs`, `scripts/systems/ContentVersion.cs`; `RoomLayoutGenerator.cs`, `Room.cs` (`SpawnEnemies`), `RoomManager.cs` (dealing at floor creation, treasure room, `RerollPedestals`), `DifficultyScaler.cs`, `SaveManager.cs` (`RoomPlans`, `RoomChoices`), `ContentValidator.cs`, `ProgressionStore.cs`, `DatabaseManager.cs`, `ItemPedestal.cs`, `ActorVisual.cs`.

**Tests**
- `test_room_catalog`: for all 18 layouts, 4 mirrorings and all door sets, every door and place connects through free cells for the hero's 24x28 body, no foe place inside a stone or near a door, enough places for 10 foes, the most a room can hold.
- `test_encounters`: 1,000 three-floor runs without a repeated layout or group; averages as in the table; same seed gives the same plan walked forwards and backwards.
- `test_relic_choice`: one taken, one gone, Continue shows the same two, the Rite Candle rerolls both.
- `test_seeded_rooms`, `test_showcase_demo` and the suites on seed 4242 are checked again. The grid does not change, so seed 11 should keep its rooms.
- Balance benchmark plus `watcher`, `volley` and `siege` with one blade and one ranged hero.

**Effort:** large, like the hit-weight package. **Freeze: 2 January.** Export after 00:00 UTC; nobody plays a signed-in Daily Rite from an unfinished build.
**Risks:** foes have no path finding, so stones are placed in convex blocks only, never as pockets. A Shooter on floor 1 may be too much for beginners: round B decides; replacing it means `H` to `F` in two lines.
**Left out:** waves, elite rooms, hazards, new room types, larger rooms, new tilesets.
### Phase 3: The demonstration
**Goal:** 15 minutes that cannot fail, and a view that makes the engineering visible.
#### 3a. Showcase stations
The demo profile exists: Ctrl+Shift+D, seed 11, planned relics that form synergies, nothing recorded [F]. It gets a menu entry **SHOWCASE** and a list of stations, reachable at any time with F1:

| Station | Starts with | Shows |
|---|---|---|
| 1 The Crypt | Wanderer, floor 1, seed 11 | first fight, the choice of two, the synergy Glass Requiem |
| 2 The Goliath | Bladesmith at the boss door | parry, Break, staged kill |
| 3 The Sovereign | Wanderer with a fixed build of six relics | the richest fight, ranged play |
| 4 Eight heroes | a room of 6 foes, F2 changes the hero | eight ways to play in one minute |
| 5 Same seed | station 1 built twice in a row | both fingerprints side by side, equal |
- F5 restarts a station at once. In the showcase a fallen hero stands up again after 1 s, so a fight always reaches its end; a sign on screen says so. All of it works offline.
#### 3b. The Glass View (F3, showcase only)
A thin layer over the running game, no menu:
- **Room:** seed, layout id, mirroring, group id, hash of the room.
- **Boss:** current attack, time to the strike in ms, the marked danger area, next attack in the seeded deck, and the smallest warning time that `BossAudit` accepts beside the actual one.
- **Technology:** frame time, draw calls, bullets in the pool, runs waiting in the offline queue.
- It only reads: the same seed gives the same fight with and without it.
#### 3c. The script for 15 minutes

| Minute | What | If it goes wrong |
|---|---|---|
| 0 to 1 | What it is, title screen, sound on | video of the title |
| 1 to 4 | Station 1, played | F5 |
| 4 to 6 | Station 2, parry and kill | the hero stands up again |
| 6 to 8 | An examiner plays station 1; mouse and four carvings suffice | station 4 instead |
| 8 to 11 | Station 3 with the Glass View on | video |
| 11 to 12 | Station 5: same seed, same room | the test result as a table |
| 12 to 15 | Problem, change, result: the table from the rounds, with one wrong guess that testing corrected; then reserve | printed page |

**Files:** new `scripts/systems/Showcase.cs`, `scripts/ui/GlassView.cs`, `scripts/ui/StationList.cs`; `GameManager.cs`, `MainMenu.cs`, `RoomManager.cs`, `SpineBoss.cs` and `BossAudit.cs` (read access). Ctrl+Shift+U, which unlocks everything on the real profile without a question [F], is restricted to the demo profile.
**Tests:** `test_showcase_demo` extended (each station starts, ends and restarts ten times; nothing recorded, no real progress touched), `test_glass_view` (identical boss trace with and without the view).
**Effort:** medium, like comfort and proof. **Risks:** the view invites feature creep: three blocks, no graphs. Function keys may be taken over by the laptop, so every key also has a button in the pause menu.
**Left out:** a boss trial mode for players, replays, recording inside the game.

**State on 4 January:** a build in which a stranger can play, a run without repeated rooms, a rehearsed demonstration, one baseline round.
## After 4 January 2027 (school runs; smaller steps, nothing urgent)
### Phase 4: Round two, then the numbers
- **Round B:** 3 new people on the new build, same ten points, now with the run log. Fix what was seen, then **round C** with 2 or 3 more. Keep 3 people unspoiled for the end.
- **One table is the proof:** problem, seen by, change, commit, seen again. Results as counts with their range: "5 of 5" means 51 to 100%, and the table says so.
- **Bots learn to aim freely:** 0.25 s delay, spread of 3 and 8 degrees as a good and a weak player, with the test's own seeded numbers. At least ten trials per hero instead of three.
- **Then heroes, one change at a time:** in the wave each hero within 0.7 to 1.4 times the median (the test allows 2.5 today); against the Goliath the Bladesmith at least half the Wanderer's time (today 0.37). Heroes first, foes' health last.
- **Two open bugs settled:** the Stormcantor's fight that stands still for 45 s, and the Weaver's fight that differs without the art packs. Both contradict claims the project makes, so they come before any content.
- **Gamepad**, only if one is at hand for testing: left stick walks, right stick aims and fires, triggers dash and use the item. Without a pad it stays out and the game is described as mouse and keyboard.

**Files:** `test_boss_fights.gd`, `test_balance_benchmark.gd`, `CharacterDef.cs`, `HeroPowers.cs`, whatever the rounds point at. **Tests:** the bench itself; `-BossMatrix` once, at the end.
**Effort:** medium. **Risk:** people are scarcer than time, so one round per finished build. **Left out:** online telemetry, significance tests, claims about "fun".
### Phase 5: Three places (the only content phase)
One rule per floor. All are slow, announced, harmless at walking speed and off during boss fights. Hazards strike foes too, but take at most 40% of a foe's health and never its last point: they help and never clear a room alone.
- **Floor 1, bone grates.** One or two grates of 3x3 cells in half of the rooms. Rattle 0.9 s, spikes 0.5 s, rest 2.6 s; the first strike comes no earlier than 2 s after entry. The slowest fixed hero (190 units/s; the Mummer can roll a little less) leaves the middle in 0.36 s [C]. It teaches luring. No grate lies within 120 units of a Turret's place, so a blade can always stand there.
- **Floor 2, falling stars.** Every 5 s a circle of radius 60 glows for 1.1 s, then a star strikes and leaves a stone for 6 s: cover for ranged heroes, a wall for blades. Places come from a seeded list, never from the hero's position, and never lie in a door lane. Walking out takes 0.39 s [C].
- **Floor 3, the Lamplighter** (new enemy, 16 health, speed 45, one per room). It keeps away and ties a visible thread of light to the nearest foe, which then takes half damage. Never full immunity, never on champions. The thread breaks for 3 s when the Lamplighter is hit, or when the hero walks or dashes through it. It asks for a target order: the ranged hero shoots the lamp, the blade cuts the thread. It replaces one foe in three floor 3 groups.
- Floors 4 and deeper take the three places in turn, instead of repeating floor 3. The look follows the same turn.

**Order:** grates, played by the user; then the Lamplighter; stars last. Each may be the last one.
**Files:** new `scripts/environments/RoomHazard.cs`, `BoneGrate.cs`, `FallingStar.cs`, `scripts/enemies/LamplighterEnemy.cs` with scene; `RoomLayoutCatalog.cs` (`g`), `EncounterCatalog.cs`, `RoomManager.cs`, `Room.cs` (off when won), `AssetGenerator.cs` (drawn fallbacks), `HitSounds.cs`, `SoundMix.cs`, `EffectWarmup.cs`, `ContentVersion.cs` (3).
**Tests:** `test_hazards` (warning longer than the walk out for the slowest hero without the dash; same rhythm for the same seed; no foe dies of a hazard; "Calm Picture" is respected), `test_enemies` (thread halves, breaks, never binds a champion), `test_first_use`, `test_flashes`, and the benchmark with a blade and a ranged hero in each place.
**Effort:** large; the first hazard costs most. **Risk:** foes walk blindly into hazards, which can look silly; the 40% rule keeps it from being strong.
**Left out:** new tilesets, a mini-boss, boss forms, guest rooms. The best candidate if much time remains is a second form of the Goliath, but only after round C.
### Phase 6: Sealed
- **Stop date for content:** four weeks before hand-in. After it only faults, numbers and rehearsals.
- **Clean PC:** the build runs without Godot and .NET, on the weak laptop with at least 60 frames in a boss fight; if phase 0 showed less, Low Graphics switches itself on after slow frames.
- **One deploy by the user:** run id against runs stored twice, plus the content version. Everything is prepared and tested against the local Worker; the user runs the migration first, then the Worker.
- **A fresh clone works:** with drawn fallback art, build and tests from the README alone. README, `docs/architecture.md` section 7 and `docs/QA_CHECKLIST.md` are brought up to date.
- **Last round:** the 3 saved people, the same ten points, one question about recommending the game to a friend.
- **Three rehearsals** of the 15 minutes on the real machine and projector, one of them with the network cable out.

**Tests:** full run with `-Heavy` and `-Cloud`, `-BossMatrix` once. **Effort:** medium. **Risk:** the deploy is the only step that cannot be tried on the live system; the game works without it.
## 3. What is left out, and why

| Idea | Why not |
|---|---|
| New bosses, heroes, relics | a boss costs about 1,000 lines with its rig, plus sound and audit; eight heroes are plenty; more relics make synergies rarer |
| Waves, guest rooms, routes, events | good ideas that multiply rooms; first the rooms must be good |
| Vows above Nightmare, more Soul Ash goods | serve run 50; examiners and testers play run 1 |
| Story, second language | much text, little to see; to be reconsidered if the school asks for its language |
| Assist mode | only if round B shows that beginners never see the first boss |
## 4. How we know it worked
- **People:** points 1 and 2 pass for all testers of round B; what they say killed them matches the log; two of three can describe one room afterwards.
- **Rooms:** zero repeats in 1,000 generated runs. **Demonstration:** three rehearsals in a row under 15 minutes without a repair.
- **Honesty:** at least one change in the table that testing proved wrong.
## 5. To ask the user
1. **When is the hand-in, and is there a rubric?** The stop date for content depends on it. Also: how long is the demonstration, and on whose PC?
2. **Who can play?** Two people before 28 December, about ten different ones by the end. Is anyone under age, so that consent is needed?
3. **Free aim as default:** may the mouse become the standard, also for existing settings?
4. **The win at the trapdoor:** only say it clearly (planned), or let the win count as soon as the third boss falls? The second changes scores on the board.
5. **Changing all seeds once** on 2 January, and once more in phase 5: agreed?
6. **Where should test results live** in the repo, and may the anonymous numbers be used later as evidence?
7. **Choice of two relics:** wanted, although runs become a little stronger?
8. Is there a **gamepad** and a **weak laptop** at hand? Can the user open the **art licence** page once and keep a dated copy?
9. When would a **deploy** suit, and is the live Worker up to date?
## 6. What is uncertain
- No feeling was tested. Free aim, a Shooter on floor 1 and the choice of two are the three changes most likely to need a second try.
- The frozen Shooter and foes inside stones were found by reading. Each gets a failing test before its fix.
- The group averages match today's on paper. Mixed groups may still be harder than random ones, which only the benchmark and round B can show.
- Whether phase 2 fits before the freeze is a guess. Its order (version, layouts, places, groups, looks, choice) is chosen so that it can stop after each step.
