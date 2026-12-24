# Our own game: enemies, rooms and floors

Read on 2026-12-24 at commit `5cb4ce9`. Nothing was built, run or tested for this note.

**How to read it**
- **[F]** fact: read in the code, with file and line.
- **[M]** measured: a number from a simulation or from `docs/test-results.md`.
- **[R]** reading: my conclusion from facts. Not seen in play.
- **[G]** guess: needs a play test.

**The simulation.** `GenerateFloor`, `PickSpecialRoom`, the enemy counts and the layout choice were rewritten as a small script and
run for 20,000 floors per depth, on Normal. It uses another random generator than Godot, so it gives odds, not the content of a given
seed. "Combat room" means type 1 without the start room. The secret room is left out.

Short paths: `RM` = `scripts/systems/RoomManager.cs`, `Room` = `scripts/systems/Room.cs`, `DS` = `scripts/systems/DifficultyScaler.cs`,
`BE` = `scripts/enemies/BaseEnemy.cs`, `RLG` = `scripts/environments/RoomLayoutGenerator.cs`.

---

## 1. What a floor is

| Thing | Value | Where |
|---|---|---|
| Grid | 9×9, start in the middle | RM:19-20, 261 |
| Rooms | 6 to 10, evenly drawn, **the same on every floor** | RM:21-22, 267 |
| Always there | 1 start (empty), 1 boss, 1 treasure, 1 shop, 1 secret (on top of the 6 to 10) | RM:306-341 |
| What is left for fights | **2 to 6 rooms, 4.0 on average**, each number about 20% | [M] |
| Fewest fights between start and boss | 2.4 on average; **1 fight on 13% of floors**, 2 on 45%, 3 on 30% | [M] |
| Every room | one screen, 1280×720, walls 64 | Room:33-35 |
| Doors | middle of a wall, always | Room:418-424 |

- [F] The boss sits at the farthest dead end, else at the longest walk (RM:306-325). Treasure, then shop, take dead ends (RM:330-339).
- [F] Room types are bare integers: 1 normal, 2 boss, 3 treasure, 4 shop, 5 secret (RM:24-25). There is no challenge, elite, rest, event or
  mini-boss room.
- [F] Only the start room, treasure, shop and secret have no fight. Type 1 is the only room with ordinary enemies (RM:1253-1302).
- [R] Floor 9 is as small as floor 1. Depth adds enemies to a room, never rooms to a floor.

### Special rooms

| Room | Content | Changes with depth? |
|---|---|---|
| Treasure | one pedestal in the middle, nothing else (RM:555-558, 1283-1285) | only rarity odds, fixed from floor 3 (`docs/balance.md`:38-42) |
| Shop | heart, bomb, key, relic, Omen, one at half price (RM:1063-1128); a key opens it at a dead end (RM:1222-1238) | no |
| Secret | free relic, cursed relic, 5 coins, 1 bomb (RM:1006-1035); a crack gives it away (Room:430-442) | no |
| Boss | rotation of three (RM:1308), then trapdoor, from floor 3 also the portal (RM:1408-1419) | health, attack tier up to floor 5 |

- [F] Special rooms never get rocks or pots: the layout is only set for type 1 (RM:1272-1275).
- [F] Coins from fights are a fixed purse: 10 on floors 1 and 2, 16 on every later floor, 4 per boss (DS:267-268). [R] Enemy drops come on
  top, but the planned income stops growing at floor 3.
- [F] A won ordinary room drops a trinket in 7% and an Omen in 10% of cases (RM:693, 698-710). [M] That is about 0.7 drops per floor.

---

## 2. The six enemies

Base values on floor 1, Normal. The hero walks 190 to 225 units/s (`docs/balance.md`, Heroes).

| Enemy | HP | Speed | What it does | Warning | Own sound | Lines |
|---|---|---|---|---|---|---|
| Slime | 12 | 180 in the hop | squats 0.25 s, hops 0.45 s, waits 0.6 to 1.2 s (SlimeEnemy.cs:58-120) | squash | leap, land | 133 |
| Fly | 8 | 90; 45 when wandering | straight at the hero within 250 units (FlyEnemy.cs:15, 53-98) | none | none | 99 |
| Chaser | 15 | 60 | straight at the hero once within 400 units (ChaserEnemy.cs:11, 39-47) | none | none | 60 |
| Shooter | 12 | 50 | keeps 240 to 340 units away, one aimed shot each 1.8 s ± 0.3 (ShooterEnemy.cs:12-13, 64-96) | 0.3 s raised arm | warn, shot | 120 |
| Charger | 18 | 55; rush 430 | lines up on a row or column, 0.45 s "!", rush up to 1.4 s, dazed 0.9 s at a wall (ChargerEnemy.cs:14-19) | "!" and shudder | warn, rush, crash | 185 |
| Turret | 22 | 0 | cross of 4 orbs each 1.7 s, turned 22.5° each time (TurretEnemy.cs:14-16, 74-95) | 0.35 s glow | shot only | 97 |

### When they appear (DS:289-325)

| Floor | Normal | Hard | Nightmare |
|---|---|---|---|
| 1 | Slime, Fly | Slime, Fly | Slime, Fly, Chaser, Charger |
| 2 | + Charger | + Chaser, Charger | + Shooter, Turret (**all 6**) |
| 3 | + Chaser, Shooter, Turret (**all 6**) | + Shooter, Turret (**all 6**) | the same 6 |
| 4 and deeper | the same 6 | the same 6 | the same 6 |

- [F] Each enemy is drawn evenly from the pool (Room:734). No weights, no groups, no maximum per kind, no link to the room's layout or theme.
- [M] On floor 1, 29% of the fights have only one kind of enemy.
- [F] All enemies are placed in one call (Room:722-756). There are **no waves**: nobody arrives later.
- [F] No enemy heals, shields, summons, splits, hides, or works with another. Only the Weaver's boss fight spawns enemies, Flies as
  summons (`scripts/bosses/ShadowWeaverBoss.cs`:127, 689).
- [F] Nothing finds a path: there is no navigation class in `scripts/`. Chaser and Fly walk in a straight line, and rocks are on the
  layer they collide with (RoomObstacle.cs:159, `SlimeEnemy.tscn` mask 3). [R] A hero behind the rock block can hold them there.
- [R] Computed from the code: a Slime covers about 69 units in a hop and needs 1.5 to 2.1 s for a cycle, so it follows at **33 to 46 units/s**.
  Fly 90 and Chaser 60 are also under half of the hero's speed. On floor 9 (×1.40) the Fly reaches 126. **On Normal only the Charger's rush can catch
  a hero who walks away.** Pressure comes from bullets and from the walls, not from pursuit.
- [F] With the art packs, Slime, Fly and Turret are three colours of one slime pack, and Chaser, Shooter and Charger three vampires of one pack
  (`assets/art_manifest.json`, `enemy_*`). [R] A "Fly" that is a slime and a "Stone Eye Turret" that is a slime do not match their names, their
  hit sounds (wings, stone: FlyEnemy.cs:11, TurretEnemy.cs:12) or their movement.

### Champions (BE:5-12, 227-301, 851-909)

| Type | What it really does | Sure drop |
|---|---|---|
| Crimson | ×1.6 HP, +1 contact damage, bigger | heart |
| Zephyr | ×1.4 speed, smaller | 2 coins |
| Plague | **×1.2 HP and a green tint, nothing else** | bomb |
| Volatile | ×1.2 HP, 6 bullets when it dies | key |

- [F] **Plague is unfinished.** The comment promises a poison cloud or trail (BE:10). The word appears only at BE:10, 17, 147, 283 and 905: health,
  tint, reward. There is no cloud.
- [F] Zephyr does nothing useful on a Turret (speed 0, TurretEnemy.cs:33) and does not speed up a Charger's rush, which uses `_chargeSpeed`
  (ChargerEnemy.cs:47, 166).
- [F] The Volatile burst has no warning: 6 bullets at 220 units/s in the moment of death (BE:824-846). [R] A blade hero stands 54 units
  away (`docs/balance.md`), so the bullets arrive in about 0.25 s. The blade can turn bullets back (SwordSlashArc.cs:125-135), but this is still
  the ordinary enemy effect that is most unfair to blades. The colour orange is the only hint.
- [F] An Elite is a champion with a second trait, a pink tint and "★ ELITE" (BE:235-256). On Normal and Hard from floor 8, on Nightmare from floor 5 (DS:220-231).
- [F] A champion changes numbers and its death. **No champion changes how an enemy attacks.**

### Freeze does not stop three of the six

- [F] Freeze only sets `MoveSpeed` to 0 (StatusEffectManager.cs:207-212). `CanAct` stays true for ordinary enemies (BE:653). Nothing in
  `scripts/enemies` looks at Freeze before acting; only the picture stops (BE:375).
- [R] So a frozen Shooter and a frozen Turret go on shooting, and a frozen Charger still rushes at full `_chargeSpeed`. The status promises
  "cannot move" (StatusEffectManager.cs:13) and the Hourglass "Freeze all enemies for 4s" (`docs/balance.md`:107).
  Not checked in play. A test that breaks this rule on purpose would settle it.

---

## 3. Rooms: layouts, obstacles, hazards

Five layouts, chosen evenly (RM:1273-1274, RLG:6-13). None is turned, mirrored or varied; the generator is only used for what a stone hides (RLG:126).

| Layout | Pieces | Look |
|---|---|---|
| OpenArena | 4 pots | empty room, pots in the corners |
| CrossPillars | 16 rocks | four 2×2 blocks |
| CentralRockCluster | 8 rocks, 8 pots | one 4×4 chequered block |
| CornerObstacles | 8 rocks, 4 pots | small L in each corner |
| PerimeterPits | 22 rocks | two broken rows; **the name says pits, the code places rocks** (RLG:63-72) |

- [M] On **70% of floors** at least one layout comes twice. In a run of 3 floors (12 fights) 64% of players have seen all five.
- [F] Two obstacle kinds: Rock (bombs only) and Pot (any hit); 35% hide something (RoomObstacle.cs:140, 179-230). Both look the same in every theme
  (RoomObstacle.cs:167-169).
- [F] **There are no hazards.** No floor hurts, slows or moves the hero in an ordinary room. The only things of this kind belong to
  bosses: `WebZone`, `GoliathShockwave`, `LoomThread`, `LightPillar`, `VerdictLanes` in `scripts/bosses/`.
- [F] The grid of stones is not centred. It starts at (120, 90) with steps of 36 (RLG:21-25), so the middle block sits at (606, 324) while the room's middle is
  (640, 360): 34 units too far left and too high. On the right 124 units stay free, on the left 56. [G] Few players will name it; it may look careless.

### Three facts a player meets without knowing why

1. [F] **Rocks and pots are gone when you come back.** A cleared room skips `SpawnRoomContent` (RM:533-536), the only place that builds obstacles (RM:1275).
   Every room is freed when left (RM:477-481). Unbroken pots and what they hid are lost.
2. [F] **Hearts, bombs and keys left on the floor are gone too.** They are children of the room (BE:911-915), and the save holds pedestals, trinkets, Omens and
   swapped items, not pickups (RM:915-927). A hero at full health cannot come back later for a heart.
3. [F] **Enemies stand anywhere**, also beside the door and inside stones: x 104 to 1176, y 104 to 616, no test for hero or rocks, and the stones are placed
   after them (Room:742-747, RM:1270-1275). The answer so far is that touch is harmless for 0.5 s (Room:716).
   - [M] One enemy starts within 120 units of the entering hero in 4.8% of cases, within 80 in 2.3%. With 3 enemies that is 14% of rooms, with 6.5 (floor 9) 27%.
   - [M] One enemy of radius 17 overlaps a stone in 5.8% of cases, worst in PerimeterPits (9.5%). On floor 9 that is about 32% of rooms.
   - [G] The engine pushes them out. Whether one can stay stuck between stones (gaps of 10 units, `RoomObstacle.tscn` size 26, step 36) is not known.

---

## 4. Themes and floor identity

| Floor | Name on the banner (DS:346-356) | Themes of combat rooms [M] | Boss |
|---|---|---|---|
| 1 | The Sunken Crypt | 64% Crypt, 36% Ossuary | Goliath, tier 0 |
| 2 | Astral Sanctum | 79% Sanctum, 21% Crypt | Weaver, tier 0 |
| 3 | The Veil Core | 79% Blood Chapel, 21% Sanctum | Sovereign, tier 1 |
| 4 to ∞ | "Abyssal Depths", always the same | **the same as floor 3** (RM:292) | rotation |

- [F] Start, shop and boss rooms use the Crypt theme on every floor (RM:263, 324, 338). Only their light differs (RoomLighting.cs:24-37). [R] Floor 3 is announced as the
  throne of the Sovereign, and both its first room and the throne room have the walls of floor 1.
- [F] With the art packs all four themes use **one floor tile** (region 0,336,32,32) and one wall set in four tints
  (`art_manifest.json`:317-364, 462-464). What differs: tint, light, 5 to 8 small decorations, dust, torch colour and a quiet place sound (Room:206-332,
  `MusicMaker.cs`:83-108).
- [F] A theme changes **nothing in play**: no enemy, layout, obstacle, hazard or item looks at it. `room.Theme` is read for looks, light and place sound only
  (Room, RoomLighting.cs, MusicDirector.cs:323).
- [F] The music is the same on every floor: moods follow the state of the room, never the floor (MusicDirector.cs:187-212).
- [R] A floor's identity today is its boss and its colour.

---

## 5. Floors 1 to 9, exactly

Normal. The formulas are at DS:134-258; counts per floor are from the simulation.

| Floor | Per room | Per floor [M] | Champions [M] | HP | Speed | Bullets | Shot pause | Damage | New for the player |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 2-4 | 12.0 | 12.0%, 1.4 | ×1.00 | ×1.00 | ×1.00 | 1.80 s | 1 | Slime, Fly, Goliath |
| 2 | 2-5 | 13.9 | 13.5%, 1.9 | ×1.10 | ×1.05 | ×1.03 | 1.76 s | 1 | Charger, Weaver |
| 3 | 3-6 | 18.0 | 18.0%, 3.2 | ×1.31 | ×1.10 | ×1.06 | 1.71 s | 1 | Chaser, Shooter, Turret, Sovereign, portal |
| 4 | 3-6 | 18.0 | 19.5%, 3.5 | ×1.44 | ×1.15 | ×1.09 | 1.67 s | 1 | the Goliath's tier 1 |
| 5 | 4-7 | 22.0 | 24.0%, 5.3 | ×1.70 | ×1.20 | ×1.12 | 1.64 s | 1 | the Weaver's tier 2 |
| 6 | 4-7 | 21.9 | 25.5%, 5.6 | ×1.87 | ×1.25 | ×1.15 | 1.60 s | 1 | the Sovereign's tier 2 |
| 7 | 4-7 | 22.0 | 27.0%, 5.9 | ×2.06 | ×1.30 | ×1.18 | 1.57 s | 1 | the Goliath's tier 2 |
| 8 | 5-8 | 26.0 | 31.5%, 8.2 | ×2.42 | ×1.35 | ×1.21 | 1.53 s | **2** | Elites (25% of champions) |
| 9 | 5-8 | 26.0 | 33.0%, 8.6 | ×2.66 | ×1.40 | ×1.24 | 1.50 s | 2 | **nothing** |

One point of damage is half a heart. Crimson champions deal 2 from floor 1 and 3 from floor 5.

- [F] The comment at DS:168 says 2 damage begins on floor 9. The formula gives 1 + 7 × 0.075 = 1.525 on floor 8, which rounds to 2 (DS:174-182).
  **It begins on floor 8**, together with Elites and the bigger count. [R] Floor 8 is the steepest step of the game, and nothing announces the damage
  (its banner names Elites and swarms, DS:341).
- [F] Enemies per room stop growing at floor 8 (5 to 8; DS:238-239). Shot pause stops at floor 13, speed at 14, bullet speed at 16, champions at 65%. **Health
  and damage grow for ever.**
- [F] Nightmare adds cursed rooms from floor 5: 30% of combat rooms, one enemy more, one sure champion, red torches (DS:253, 276-279; RM:1264-1270).
  [R] It is the only room variant that exists, and players on Normal and Hard never see it.
- [F] The boss tier ends at 2 (DS:327-334), so floors 8, 9, 10 repeat 5, 6, 7 with more health.
- [M] Bosses do not get longer with depth: the Goliath takes the Wanderer 40 s, 27 s and 23 s on floors 1, 4 and 7 (`docs/design.md`, "Endless bosses").

### How often things repeat

| | Floors 1-3 | Floors 1-9 |
|---|---|---|
| Combat rooms [M] | 12.0 | 35.9 |
| Enemies [M] | 43.9 | 179.8 |
| Champions [M] | 6.6 | 43.6 |
| Each layout [M] | 2.4 times | **7.2 times** |
| Slimes, computed from the pool | 14 | **36** |
| Each of the other five on floors 3-9 | | about 26 |
| Each boss | 1 | 3 |

- [R] **The last new enemy comes on floor 3, the last new boss move on floor 7, the last new thing of all on floor 8.**
- [M] The benchmark wave of 8 enemies takes the Wanderer 16.5 s and the Bladesmith 11.2 s (`docs/test-results.md`, Balance benchmark).
  [G] So the fights of floor 1 last perhaps 25 s together, about half as long as its boss (46.7 s for the Wanderer). Walking, choosing and shopping come on
  top. Real floor times have not been measured.

---

## 6. What one addition costs

### Rules that hold for every addition
- [F] **Seeds.** A room's stream draws in this order: curse, count, enemies, layout, stones (RM:1259-1275). Whatever changes a draw changes everything after it.
  Boss, drop, shop, sale and secret have streams of their own (RunRng.cs:48-52) and stay the same.
- [F] **The same seed on two versions of the game.** The Worker checks the Daily Rite's seed, not the content (`backend/src/index.js`:273-274). [R] After any
  change of content, two players with different builds play different Daily Rites on one board. Release between two UTC days.
- [F] **Saves.** The run file holds the grid, themes and items (SaveManager.cs:18-24, 58-64), **not** the enemies, layouts or stones. A room that is not cleared
  is made again from the seed. [R] So a saved run gets new content in the rooms it has not cleared; it does not break.
- [F] No backend change for enemies, layouts, hazards or themes. The score knows only floors, rooms, kills, items and victory (`index.js`:478-479).
- [F] `ContentValidator.cs` and `BalanceSheet.cs` contain nothing about ordinary enemies: no start-up check and no generated table covers them.

### One enemy
Measured example: commit `1881647` added Charger **and** Turret: 10 files, 465 lines, 2 of them pictures. That was before sounds, hit weight and body movement.

| Step | File |
|---|---|
| Behaviour (60 to 185 lines so far) | new `scripts/enemies/XEnemy.cs` |
| Scene (22 lines, copy) | new `scenes/enemies/XEnemy.tscn` |
| Field, load, pass on | RM:88-93, 109-114, 1256-1258 |
| Floor and difficulty | DS:289-325 (one more parameter) |
| Drawn picture, needed without the packs | `AssetGenerator.cs` (a builder), `PlaceholderSprite.cs`:25-30 |
| Pack art, optional | `art_manifest.json`, `enemy_x`; look at the row order first (vault pitfall `b30946e`) |
| Material | one of 6 in `SoundMix.cs`:7, else also a colour and shape in `HitEffects.cs`:114-118 |
| Sounds, 0 to 3 | the **end** of `SfxType` (AudioManager.cs), a recipe in `HitSounds.cs`, a priority in `SoundMix.cs`:16-46 |
| Test lists to extend | `test_body_motion`:294 (and 493 if it shoots), `test_first_use`:120, `test_smoke_tour`:34, `test_flashes`:226, `test_sound_voices`:11-15 for sounds |
| Behaviour test | `test_enemies.gd`: covers only 2 of the 6 today |
| Save | nothing |
| Seeds | every ordinary room on the floors where it can appear. **If it starts on floor 4, floors 1 to 3 keep their seeds** |

- [R] The balance benchmark uses a fixed wave (`test_balance_benchmark.gd`), so it neither breaks nor notices a new enemy.
- [F] Must stay true: base stats in `EnemyReady`, scaled ones in `OnDifficultyScaled` (vault pitfalls); no shot in the first 0.5 s, tested at floor 40.

### One champion trait
One file, five places in `BaseEnemy.cs`: enum, list (144-149), trait (259-301), death or act, reward (899-909). [F] No save, no art. Seeds: the kind of champion
changes in every seeded room, the enemies and places do not, since each enemy has its own seed (Room:736). **Giving Plague its cloud changes no seed at all.**

### One layout
**One file**: a value at the end of the enum and a `case` in `RLG`. [F] `RM:1273` takes every enum value by itself, and no test names a layout. No art, sound or save.
Seeds: layouts and hidden things change in all rooms on all floors; enemies stay, because they are drawn before.
- [R] Mirroring the five left-right and up-down costs a few lines in the same file. CornerObstacles and PerimeterPits gain most from it; CrossPillars hardly changes.
- [F] Keep the door lanes free: the hero enters 119 units from the wall (Room:897). No test checks this today; it should come with the first new layout.

### One hazard
There is no base for it, so the first one costs most.

| Step | File |
|---|---|
| The thing itself; `WebZone.cs` (163 lines) is a working model with warning, active time, slow and break | new `scripts/environments/RoomHazard.cs` |
| A letter in the layout grid | `RLG`:117-133 (today everything that is not 'P' becomes a rock) |
| Tell the seed test about it | `Room.DebugContent`:759-768 |
| Slow the hero | exists: `PlayerController.ApplySlow`:51 |
| Off when the room is won | `Room.ClearRoom`:783 |
| Sound: a warning on the cue bus, a strike | `SfxType`, `HitSounds.cs`, `SoundMix.cs` |
| Tests | new suite plus its line in `run_tests.ps1`; `test_first_use`, `test_flashes` if it blinks |
| Save | nothing |

- [R] Decide first: does it hurt enemies too? That is more fun, but Chaser and Fly would walk straight in, because nobody finds a path.
- [R] A **pit** is the dearest hazard: walkers cannot go round it. Spikes with a rhythm, embers or webs need no path finding.
- [R] Fairness: a hazard must leave blade heroes a way to stand beside every enemy, also beside a Turret, which never moves. So a hazard needs a placing rule, or Turrets one.

### One room type

| Step | File |
|---|---|
| A number, at most 9: `DebugLayout` writes one digit per cell | RM:25, 639-644 |
| Place it | RM:327-341, before the secret room |
| Content, clearing, coming back | RM:533-583, 1253-1301 |
| Coins and drops, if it is a fight | RM:541, 701, 1390 all ask for type 1 and would leave it out |
| Door colour and sign | Room:605-611, 633-661 |
| Light, torches, air | RoomLighting.cs:25-30, Room:284-324 |
| Two maps, legend | `Minimap.cs`:124-176, `TacticalMapOverlay.cs`:152-158, 386-445 |
| Music, if not walk or fight | MusicDirector.cs:187-199 |
| Tests | `test_floor_layout`, `test_seeded_rooms`:61-97 (its tables know only 1, 2, 4, 5); `test_first_use`:229 already walks into types up to 9 |
| Save | the grid takes any number; a choice made inside needs a new field |
| Old build, new save | falls to `default: SetCleared()` (RM:1298): an empty open room, no crash |

- [M] The hidden price: each new special room takes one of the 2 to 6 fights. With 6 rooms only one fight would be left. So `MinRooms` must go up too,
  and that **changes every floor of every seed**.
- [F] That would touch the showcase seed 11, whose comment asks for a new check (GameManager.cs:125-127), and suites with pinned seeds, such as `test_secret_room`
  (seed 4242 needs a secret with 2 neighbours).
- [R] **The way round it: a variant of type 1.** The cursed room does exactly that: a flag, a banner, a light, no new number (Room:44, 700-713). An ambush, an
  elite room or a dark room fits the same way without touching grid, maps, save or purse. It lacks one thing: the player cannot see it from the door.

### One floor theme

| Step | File |
|---|---|
| A value at the **end** of the enum: the save holds the number | Room:7-13, SaveManager.cs:196 |
| Six switches: floor, two decals, dust, torches, walls | Room:156, 206, 214, 305, 326, 507 |
| Light | RoomLighting.cs:31-37 |
| Which floors, and the look of its treasure and secret room | RM:287-295, 404-409 |
| Name and line of text | DS:346-356 |
| Three drawn pictures: floor, wall, decal | `AssetGenerator.cs` |
| Pack: tint of floor and walls, decals | `art_manifest.json`:317-380, 462-464 |
| Place sound: `Places` from 4 to 5 and a case | `MusicMaker.cs`:12, 83-108 |
| Tests | `test_music`:155 expects 3 silent places of 4; `test_first_use` visits only floors 1 to 3 |
| Seeds | none change, if the list of themes keeps its length of 5 |

- [F] Without the place sound nothing breaks: the theme is only silent (MusicDirector.cs:323-326).
- [R] A theme that is only a tint costs little and is hardly felt. A theme is felt when it brings its own enemy mix, one hazard and its own stones.

---

## 7. The ten weakest points a player would feel

1. **Nothing new after floor 3** in ordinary rooms: the same six enemies for ever (DS:299-324), and nothing at all after floor 8.
2. **Five fixed layouts**, never turned: 70% of floors repeat one, 7 times each by floor 9 [M].
3. **Floors have no character of their own in play.** A theme changes colour, not enemies, stones or dangers. From floor 4 on every floor is floor 3 again (RM:292, DS:354).
4. **Floor 1 is thin**: Slimes and Flies only, 2 to 4 at a time, both slower than half the hero's speed. 29% of its rooms have a single kind [M]. It is the floor every
   new player and every examiner sees first.
5. **Rooms ask no question.** No hazards, no waves, no enemies that need each other, no choice. The answer is always: walk back and shoot.
6. **Enemies get tougher, not smarter.** Depth is health ×2.66 and damage; no attack changes. Champions are tints with numbers, and Plague has no power at all (BE:283-287).
7. **Floors do not grow.** On average four fights on floor 1 and on floor 9; on 13% of floors the boss is one fight away [M]. The size of a floor is pure luck: 2 or 6 fights.
8. **Special rooms are a single pedestal.** Treasure is walk in, take, walk out. Between fights there is no risk to choose except the secret room's bargain.
9. **Rooms forget.** Stones, pots, hearts, bombs and keys vanish when the hero leaves (RM:477-481, 533-536). It feels like a bug, and it punishes leaving a heart for later.
10. **Unfair small moments**: enemies beside the door in 14 to 27% of rooms [M], a Volatile burst in a blade hero's face, a frozen Shooter that still shoots, and damage that
    doubles on floor 8 without a word.

---

## 8. The cheapest places to extend, in order

Cost in files and in what it breaks. "Seeds" means which old seeds change.

| # | What | Files | Seeds | Helps with |
|---|---|---|---|---|
| 1 | Themes in turn from floor 4 (Crypt, Sanctum, Chapel) and three or four names instead of one | RM:287, 404; DS:346 | none | 3 |
| 2 | Give Plague its cloud, and Volatile a short warning before the burst | BE | none | 6, 10 |
| 3 | Freeze really stops ordinary enemies (one line at `CanAct`, then a test) | BE:653 | none; check the balance of Hourglass and dash stun | 10 |
| 4 | Six to ten new layouts, all mirrored at random, plus a test that doors stay free | RLG, one test | layouts on all floors, enemies stay | 2, 5 |
| 5 | Enemies never within 120 units of the entry, nor in a stone (draw again, with a limit) | Room:742, RM:1270 | enemies in all rooms | 10 |
| 6 | Enemy pool by theme: weights instead of an even draw | DS:289, RM:1256 | floors where it holds | 1, 3 |
| 7 | More rooms from floor 4 on, for example 8 to 12 | RM:21, 267 | **only floors 4 and deeper** | 7 |
| 8 | Room variants after the pattern of the cursed room, on Normal too: ambush in two waves, elite duel, darkness | DS:276, RM:1261, Room:700 | rooms on those floors | 5, 8 |
| 9 | A seventh and eighth enemy, one from floor 2 or 4, chosen for a **new question** (a shield carrier, a healer, a layer of traps) | see section 6 | floors where they appear | 1, 5 |
| 10 | The first hazard, slow or timed, with one theme only | see section 6 | floors where it appears | 3, 5 |

Notes
- [R] **Do 4, 5, 6 and 9 in one release.** Each changes seeds; together they do it once.
- [F] Number 5 must draw the place of the stones first, or test against the chosen layout: today stones come after the enemies. That changes the order of the draws.
- [F] Number 8, two waves: `SpawnEnemies` **sets** `EnemiesRemaining` (Room:730) and the room is won at 0 (Room:773-781). A second wave needs a count of waves to come, or the
  doors open in between. The music counts the foes once, at the door (MusicDirector.cs:151).
- [R] Number 7 needs no new coin rule: the purse is per floor, not per room (DS:267, decision `5af46dc`). But 120 points per room (`index.js`:479) lift the scores of deep runs.
- [R] Bringing stones back into won rooms (weak point 9) is not among the cheapest: broken pots would have to be saved, or pots could be broken for loot again and again. A middle way
  without a save field: stones return without loot, broken or not.
- [R] A new room type and a mini-boss room come last. They are the only entries that need the grid, both maps, the generator and the pinned test seeds at once.

---

## 9. Not known

- Whether an enemy can get stuck between stones for good. The roadmap has an open report of a benchmark fight that stands still for 45 s with foes left
  (`vault/04_Roadmap.md`); its cause is unknown, and the benchmark may have nothing to do with stones.
- How long a real floor takes a person, and how many players go past floor 3. The game was not run for this note, and no such numbers were found in the notes read.
- Whether the frozen Shooter, Turret and Charger behave in play as the code reads.
- Whether players see the difference between the four themes. A test: four grey screenshots, ask which floor.
- Balance on floors 4 to 9: the roadmap says bosses there were not measured again after the hero powers, and **ordinary rooms there were never found measured** in `docs/`.
