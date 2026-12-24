# Own game: technical limits, tests, open bugs, art stock

State: 2026-12-24, commit `5cb4ce9`. Read-only study: no build, test or game was run for it.
**Fact** = read in code, a file or a recorded measurement. **Reading** = my conclusion from facts. **Guess** = not proven.
Bot times come from `docs/`; they were not repeated.

## 1. Architecture limits

### What is easy to extend
- Fact: an animated actor is only an entry in `assets/art_manifest.json`; the loader slices it (`scripts/systems/ArtLibrary.cs:250-287`), reads files that were never imported (`:201-205`), and everything has a drawn fallback.
- Fact: relics, actives, heroes, vestments, Trials and achievements are C# catalogs, checked by `scripts/systems/ContentValidator.cs`. Stock: 51 relics, 12 actives, 6 trinkets, 5 Omens (74), 15 pair synergies and 4 sets (`scripts/items/SynergyData.cs:45-179`), 43 achievements, 16 vestments (`scripts/systems/MetaCatalog.cs:54-69`), 6 Trials (`:82-87`).
- Fact: bosses share `SpineBoss`; attacks are data and are audited by `BossAudit`.
- Fact: difficulty is one record per mode (`scripts/systems/DifficultyScaler.cs:90`), so modifiers can copy and change it.

### What is hard-wired
| Limit | Where | Effect |
|---|---|---|
| Enemies are no catalog: six scene fields, passed one by one | `RoomManager.cs:87-93, 109-114, 1256-1258`; `DifficultyScaler.cs:289-325` | each new enemy touches two files in about four places, and there is no weight, cost or role per enemy |
| Every enemy of a room is drawn evenly from the pool, at a random spot | `Room.cs:732-747` | no authored groups ("shooter behind two chargers"); no waves: all stand there at once |
| Only 5 layouts, drawn evenly on every floor | `RoomLayoutGenerator.cs:6-13`, `RoomManager.cs:1273-1275` | later floors have no layouts of their own |
| Only two obstacle types, Rock and Pot | `RoomObstacle.cs:5` | "PerimeterPits" places rocks (`RoomLayoutGenerator.cs:63-73`); no spikes, water, chests or doors as mechanics |
| Room = one screen of 1280x720, 28x15 cells of 36 units | `project.godot:27-30`, `RoomLayoutGenerator.cs:21-23` | no large or L-shaped rooms without camera work |
| Six room kinds: start, normal, boss, treasure, shop, secret | `RoomManager.cs:1253-1301` | no event, challenge or mini-boss room (0 hits in `scripts/`) |
| Boss = floor modulo 3 | `RoomManager.cs:1308-1328` | same order in every run; a fourth boss also needs `BossCatalog.cs:9-14` and `:17-23`; `BalanceSheet.cs` reads list position as floor |
| 6 to 10 rooms as the target on every floor | `RoomManager.cs:21-22, 267` | floors do not grow |
| Every floor from 3 on uses the same area weights | `RoomManager.cs:287-294` | endless floors look like floor 3 |

### Large files and frozen parts
- Fact: 41,627 lines of C#. Largest: `AssetGenerator.cs` 2026, `PlayerController.cs` 1480, `RoomManager.cs` 1457, `DatabaseManager.cs` 1357, `HUD.cs` 1202.
- Fact: `HUD.cs` is off limits (user's own re-indent); new parts go to `HudSkin.cs` (`vault/03_Pitfalls_And_Invariants.md:38-39`).
- Reading: room content is the part that needs a small rebuild before a lot of content is added: an `EnemyCatalog` and a list of encounter templates. Items and heroes do not need one.

### Rules that cost time when extending (all in `vault/03_Pitfalls_And_Invariants.md`)
- 12: a new input action must also be added for old settings files. 23: fixed order in `BaseEnemy._Ready`.
- 63-64: a new id prefix for progress needs a Worker change and a deploy by the user. 65-66: a new hero needs the same place in `backend/src/heroes.js`, and the deploy comes before the release. 67-68: never edit a shipped migration.
- 93-97: everything that decides a run takes a seeded generator, is drawn once per cell and saved.
- 113: `BossAudit` cannot see inside a `CustomStep`. 116: orange round shots are reserved for enemies.
- 118: packs order their direction rows differently. 131: 90 or more rooms in one frame take minutes to free. 140: a new kind of drawing must go into `EffectWarmup`.
- Reading: enemies, layouts, traps, room kinds and bosses need no deploy as long as no new id prefix appears. Heroes do.

### Input
- Fact: all 15 game actions in `project.godot` have key events only; there is no joypad event, no mouse aim (`GetGlobalMousePosition`: 0 hits) and no rumble (0 hits). `ItemBannerCloser.cs:78-79` is the only script that names a pad.
- Fact: `PlayerController.cs:1131-1158` knows three modes: one key that shoots where the hero last walked, four arrow keys (four directions, no diagonals), or both. The one-key mode is the default (`SettingsManager.cs:54, 74`).
- Reading: that is not yet twin-stick. In the one-key mode a hero cannot walk back and shoot forward, which costs ranged heroes more than blades and may be one reason for their weak numbers in play (the bots aim by other means or not: not checked).

## 2. Tests

- Fact: recorded run of 2026-12-23: 86 of 88 suites passed, 2,011 checks in the table (`docs/test-results.md:5`; sum of its rows). The two failures are `first_use_heroes_angle` (line 87) and `first_use_3_angle` (line 90), 3 of 4 checks each. `vault/00_Vault_Index.md` says both passed when run alone; commit `16f45e5` says "87 of 87". The files disagree; I did not rerun them.
- Fact: summed suite time 3,963 s (66 min). `docs/testing.md:27-30` gives about 15 min for a full run, half that with `-Jobs 4`. Reading: the 15 min predate the flash and first-use suites (about 1,740 s together) and no longer cover a run with everything.
- Fact: `-BossMatrix` is 1,680 fights in 72 suites, 11,720 s (195 min) summed (`docs/boss-measurements.md`, 2026-12-22). It is older than the hero powers (`vault/04_Roadmap.md:35`), and nothing fails on its numbers.

### Gaps
- Declared (`docs/testing.md:83-98`): rendering and feel, line coverage, items that only change a stat, balance beyond the first three bosses, whether a boss is fun, the live server.
- Fact: `test_enemies` covers Charger and Turret with 6 checks (`docs/testing.md:60`). The other four are only met in tours and the benchmark.
- Fact: The Mummer is not in the balance benchmark (`tests/run_tests.ps1:128-129`). Normal boss fights use 3 of 8 heroes (`:124-126`).
- Fact: `docs/QA_CHECKLIST.md` has no ticked box.
- Reading: no bot plays a full run with real choices, so run length, coin flow and item luck are unproven.

### What the bots say about balance
Wave of eight, base kit (`docs/test-results.md:104-110`):

| Hero | Clear, s | Hearts lost |
|---|---|---|
| Vow-Keeper | 9.2 | 0.5 |
| Bladesmith | 11.2 | 0.5 |
| Tithe Warden | 12.1 | 1.0 |
| Wanderer | 16.5 | 3.5 |
| Stormcantor | 17.0 (one trial 45.0 = limit) | 2.5 |
| Pyre Acolyte | 19.9 | 2.5 |
| Sundered | 20.3 | 4.0 |

Bosses, dodge bot, base kit, Normal (seconds; `docs/test-results.md`, "Boss fights"):

| Boss | Wanderer | Bladesmith | Pyre |
|---|---|---|---|
| Goliath | 46.7 | 17.1 | 24.7 |
| Weaver | 69.2 | 26.0 | 28.1 |
| Sovereign | 110.7 | 48.1 | 50.4 |

- Fact: every one of these fights was survived 5 of 5, with a median loss of 0 to 0.5 hearts; Veil Breaks are 0 in nearly all.
- Fact: a Bladesmith who stands still for 60 s against the Weaver loses 0.0 hearts and lives 5 of 5; so do Vow-Keeper and Tithe Warden (`docs/boss-measurements.md:221, 249, 291`; older than the hero powers).
- Fact: bosses do not get longer in endless (`docs/boss-measurements.md:91-115`): Wanderer against Goliath on Hard 53.8 s (floor 1), 36.3 (4), 28.9 (7).
- Reading: blades are fast and safe, ranged heroes slow and hurt, in the wave and at bosses. A steady bot is not a player, so this shows direction, not size.

## 3. Performance

- Fact: measured only on a Radeon RX 6800 (`docs/superpowers/specs/2026-12-23-comfort-and-proof-design.md:6-19`). Before the fix the ANGLE path froze 4.0 to 4.8 s at the first run start and about 1 s at phase changes. `EffectWarmup` now prepares effects at launch; the test limit is 33 ms per frame.
- Fact: all effects together cost 0.05 ms per frame more than before (`vault/00_Vault_Index.md:16`); 208 draw calls instead of 330 (`vault/02_Decisions_ADR.md:131`). Memory hitches fell from 35 to 9 ms (`vault/05_Diploma_Thesis.md:46`).
- Fact: worst flash moment 14,336 px, 66% of the WCAG area (same spec, "Flashes"). Not measured: a full build with many relics, bombs, other settings.
- Fact: bullet pool 256, target at most 120 in the air (`docs/architecture.md:140`); the most seen in the normal fights was 63.
- Fact: no weak or old PC was ever measured (`vault/04_Roadmap.md:28`). The effects report warns that the colour grade copies the whole screen each frame (`reports/Veilbound effects and game feel.md:15`).
- Fact: `build/windows` holds an exe of 109 MB and a pck of 5.2 MB. Reading: more art does not threaten the size.

## 4. Open bugs (`vault/04_Roadmap.md`)

| Line | Bug | Would a player notice? (reading) |
|---|---|---|
| 28 | speed on a weak laptop unknown | yes, if it is slow |
| 29 | a run can be stored twice in the cloud (answer after 3 s; `CloudApiClient.cs:119`; the insert at `backend/src/index.js:289-294` has no run id) | on the leaderboard; needs a deploy |
| 31 | Stormcantor's third trial stands still to 45 s with foes left | bot or real soft lock: unknown |
| 33 | the Weaver's fight differs without the art packs (7 of 16; one 58 s instead of 91) | no, but it breaks "same seed, same run" between a clone and the build |
| 35 | Hard, Nightmare, floors 4-9 not measured since the hero powers | possibly |
| 36 | rare .NET crash at close | seldom |
| 37 | `docs/architecture.md` section 7 and `README.md` section 3 out of date | no |

Waiting on the user, lines 40-51: length of the kill, coins, music, playtest, hero balance, tester account, live Worker, QA checklist, endless bosses.

**New, not on the roadmap:**
- Fact: enemies get a random place without a look at the obstacles, which are set afterwards (`Room.cs:742-747`, then `RoomManager.cs:1270-1275`). `GenerateLayout` gets no enemy positions. Guess: an enemy can start inside a rock; the turret has speed 0 (`TurretEnemy.cs:33`), so it would stay there. This could also be a cause of line 31. To be checked in play.
- Fact: enemies wander with `GD.RandRange` (`ChargerEnemy.cs:72-74`, `SlimeEnemy.cs:120`, `ShooterEnemy.cs:95`, `FlyEnemy.cs:78-94`). The seed fixes who stands where, not how they move. The notes know and accept this (`vault/05_Diploma_Thesis.md:49`).
- Fact: achievements grant "title" rewards (`AchievementCatalog.cs:73, 127, 129`), but no script outside the catalog, the validator and the reward text reads them. Reading: the player earns a title that is never shown.

## 5. Art stock in `assets/licensed/`

Measured: 1,183 PNG, 11 TMX, 17.0 MB. The manifest uses about 104 of the PNG. I looked at contact sheets of the packs, not at every single file.

### Licence, as the README there puts it
- Lines 3-5: may be used in the game and the exe; raw files may not be redistributed, so the folder is git-ignored.
- Lines 18-27 (CraftPix): free, also commercially, no credit, no redistribution; line 18 also excludes AI training.
- Line 22 (Szadi): called public domain, but "do not resell", so kept out of git.
- Lines 37-38: export inside the build is allowed.
- Open: whether recoloured art is allowed. The pack files only link to craftpix.net/file-licenses. The game already tints at run time.

### Used
- Heroes: Knight_1, Ninja_Monk, Ninja_Peasant, Samurai, Kitsune, three wizards, Swordsman_lvl3.
- Enemies: Vampires 1/2/3 = chaser, shooter, charger. **Slimes 1/2/3 = slime, fly and turret.** So a "fly" and a "Stone Eye Turret" look like slimes, and floor 1 on Normal holds only slime and fly (`DifficultyScaler.cs:300-301, 303-320`): two foes, both slimes.
- Floors: all four areas use one tile of `walls_floor.png` (region 0,336,32,32) with a tint; the walls of the other three are the dungeon walls with a tint (manifest, `textures` and `walls`).
- Undead pack: 15 of 240 single objects, as decals. Szadi pack: 0 of 19 files.

### Unused characters
"4" = down, left, right, up. "1" = drawn facing right only; mirrored for left. Numbers are frames.

| Character | Dirs, size | Moves |
|---|---|---|
| Swordsman_lvl1 (bare chest, plain sword) | 4, 64 px | idle 12 (up only 4), walk 6, run 8, attack 8, walk attack 6, run attack 8, hurt 5, death 7 |
| Swordsman_lvl2 (dark trousers, brighter blade) | 4, 64 px | same |
| Knight_2, Knight_3 (recolours of the Vow-Keeper's figure) | 1, 128 px | idle 4, walk 8, run 7, attacks 5/4/4, run attack 6, defend 5, protect 1, hurt 2, jump 6, dead 6 |
| Kunoichi (chain whip) | 1, 128 px | idle 9, walk 8, run 8, attacks 6/8, cast 6, eating 9, hurt 2, jump 10, dead 5 |
| Samurai_Archer | 1, 128 px | idle 9, walk 8, run 8, attacks 5/5/6, **shot 14**, arrow, hurt 3, jump 9, dead 5 |
| Samurai_Commander (back banner) | 1, 128 px | idle 5, walk 9, run 8, attacks 4/5/4, protect 2, hurt 2, jump 7, dead 6 |
| Karasu_tengu (crow head, wings, sword) | 1, 128 px | idle 6 and 5, walk 8, run 8, jump/flight 15, attacks 6/4/3, hurt 3, dead 6 |
| Yamabushi_tengu (red mask, white hair, wings) | 1, 128 px | same, attacks 3/6/4 |

- Reading: only the two swordsmen match today's enemies in view and pixel size (64 px at scale 2). The rest are side-view figures with the finer grid of the heroes (128 px at scale 1). They would fit as mini-bosses, rivals or shopkeepers; mixed into a normal wave they would show a second pixel size.
- Reading: seven new figures (nine with the recolours) are more than the enemy cast has today.

### Unused sheets of figures already in the game
- Fire Wizard: Flame_jet 14. Lightning Mage: Light_charge 13 (a beam), Light_ball 7, Attack_1 10. Wanderer: Magic_sphere 16, Magic_arrow 6, Attack_2 9.
- Peasant: Shot 6, **Disguise 9** (a straw cloak: a mimic), Dart. Monk: Attack_1/2, Blade, Kunai. Kitsune: Fire_1, Fire_2.
- Samurai: Attack_2, Protection, Jump. Knight_1: Attack 1, Defend, Protect, Run+Attack. Swordsman_lvl3: Run_Attack, Walk_Attack.
- All walk sheets; separate layers for body, head, sword and shadow of slimes, swordsmen and vampires (`Parts/`).

### Unused rooms and props
- **Dungeon pack** (10 of 11 sheets unused): opening doors, lever and chest (160x192), spike trap in 5 states (144x400), fire and candles, crates, barrels, stairs and ladders (384x96), animated water with coasts, cracks in floor and walls.
- **Undead pack:** ground and cliff edges in two kinds (496x592), a giant crowned skeleton rising from the ground, skull shrines and a portal with green flames (6 frames), dripping dead trees, rib cages, ruins, thorns, crystals, tombstones, water.
- **Szadi catacombs:** crypt walls in brick and stone (1024x640), more than 24 floor tiles in 3 colours, barred gates, stairs, sarcophagi, urns with broken forms, chains, torch 4 frames, candles 4 frames in 2 kinds, spikes 5 frames.
- Reading: undead ground for floor 2 or endless and Szadi stone for a third place would give three real places without a new download. The wall slicing (`walls` in the manifest: tile 16, scale 2) is made for the dungeon sheet, so new corners must be measured.

## 6. Proposals in the four older reports that were never built

Checked by searching `scripts/` for the names given; "0 hits" is a fact, "not built" follows from it.

| Report | Proposal | Check |
|---|---|---|
| HD pixel art, line 92 | normal maps through CanvasTexture | 0 hits |
| HD pixel art, line 78 | glow through WorldEnvironment | 0 hits |
| HD pixel art, line 32 | physics interpolation | 0 hits in scripts and `project.godot` |
| HD pixel art, line 56 | own tilesets for each area | one tinted tile for all four |
| HD pixel art, lines 53, 66, 168 | bought Golem ($4.90) for the Goliath | the boss is a code-drawn rig |
| HD pixel art, line 30 | true 640x360 base | still 1280x720 |
| HD pixel art, line 99 | palette swap for champions | 0 hits; tint only |
| Boss update, lines 200, 269 | Crimson Prior mini-boss | 0 hits; `vault/04_Roadmap.md:54` |
| Boss update, line 115 and roadmap 57 | smaller hurtbox for bullets | 0 hits |
| Boss update | Bladesmith at 0.6 to 1.1 of the Wanderer's time | 0.28 to 0.47 (`vault/04_Roadmap.md:47`) |
| Content, line 341 | stacked modifiers above Nightmare | not found; roadmap 58 |
| Content, lines 303, 321 | gilded and daily portrait frames | 0 hits; titles are granted but not shown |
| Content, line 402 | engine-free core with xUnit tests | the project has one package, SQLite; no such project |
| Content, line 353 | vestment and item ids sent with a run | the insert has no such columns (`backend/src/index.js:289-294`) |
| Effects, line 323 | name strip at a phase break | 0 hits (optional in the report) |
| Effects, phase 7 (line 329) | proof on an old PC | not done |
| Effects, line 190 | blind comparison | dropped by the user (`vault/02_Decisions_ADR.md:149`) |

- Correction to a likely assumption: the Codex **is** built, as the tab "CODEX & POOL" with synergy hints (`ReliquaryModal.cs:73, 242-300`). It covers items and synergies only; there is no page for enemies or bosses.
- The Daily Rite is built without a changing modifier (`DailyRite.cs:5-10`): always Normal, always every item.

## 7. The ten weakest points a player would feel

The order is my reading, not a measurement.

1. **Too few foes, and they look alike.** Six kinds, three drawn as slimes; floor 1 on Normal has two kinds, both slimes. (`DifficultyScaler.cs:289-325`, manifest)
2. **Rooms repeat.** Five layouts of rocks and pots for every floor, no traps, no groups, no waves. (`RoomLayoutGenerator.cs:6-13`, `Room.cs:732-747`)
3. **No surprise between the start and the boss.** No events, no challenge room, no mini-boss. (`RoomManager.cs:1253-1301`)
4. **Every run meets the same three bosses in the same order.** (`RoomManager.cs:1308-1328`)
5. **Endless has nothing new after floor 3.** Same look, same three bosses, and fights that get shorter with items; only numbers, champions and, from floor 8 on (Nightmare 5), dual-trait elites are added. (`RoomManager.cs:287-294`, `boss-measurements.md:91-115`)
6. **All places are one tile in four tints.** (manifest `floor_*`, `walls`)
7. **No gamepad and no mouse aim.** In the one-key mode shots go only where the hero walks. (`project.godot`, section `[input]`; `PlayerController.cs:1131-1158`)
8. **Blades are much stronger than ranged heroes** at bosses: 17 to 48 s against the Wanderer's 47 to 111 s. (`docs/test-results.md`, "Boss fights")
9. **Rewards without anything to see.** Titles are never shown; the 4 skins are tints (`MetaCatalog.cs:74-77`); the Veil Break hardly ever happens in bot fights.
10. **Unknown on weak PCs, and one fight that stood still.** (`vault/04_Roadmap.md:28, 31`)

## 8. The cheapest places to extend

Effort is a guess: S = up to a day, M = 2 to 4 days, L = a week or more, each with tests.

| What | Why it is cheap | Effort | Watch out |
|---|---|---|---|
| Swordsman_lvl1 and lvl2 as two humanoid foes (guard, runner) | art, view and size fit; manifest entry, scene, class | S each | direction rows; the Bladesmith is the same figure, so tint or helmet needed |
| `EnemyCatalog` with role, cost and first floor, then encounter templates | replaces the parameter list; makes every later foe cheaper | M | seeds give other rooms afterwards; saved runs and the Daily Rite change |
| 10 to 15 more layouts, with a first floor for each | pure grid data | S | keep doors and enemy places free; test that paths exist |
| Spike trap, 5 states | art in two packs | S-M | seeded rhythm; no dash needed on Normal; a trap that hurts foes too is fairer to blades |
| Chests, lever and doors | art in the dungeon pack; pickups exist | M | contents drawn once per cell and saved |
| Second and third tileset (undead ground, Szadi stone) | manifest, no code or little | M | corners must be measured; readability of bullets on the floor |
| Own look and foes for floors 4 and up | one `switch` (`RoomManager.cs:287-294`) | S after the tileset | - |
| Mini-boss from a tengu or the Samurai_Commander on `SpineBoss` | rig-free sheet with 3 attacks, flight and hurt frames; audit exists | L | own design, own name; blade and ranged must both work |
| Samurai_Archer as an elite shooter | 14 frames of drawing the bow are a ready warning | M | finer pixel grid than the other foes |
| Gamepad and mouse aim | actions exist | S-M | old settings files (pitfall 12); shots are thought for four directions; test at bosses |
| Stacked modifiers above Nightmare, and one a day for the Daily Rite | profile record and Trials exist | M | the daily one must be computed by the server too, so a deploy |
| Show titles; Codex page for foes and bosses | data or tab exists | S | a new id prefix such as `foe:` needs a deploy, or stays local |

Suggested order (reading): layouts and the two swordsmen first, since they are seen in the first five minutes; then the catalog with encounters, a trap and a real second tileset; then the mini-boss. Measure a weak PC and look into the fight that stood still before any of it.

## 9. Not certain
- Bot numbers for Hard, Nightmare, endless and standing still are older than the hero powers.
- "Never built" rests on searches by name; a part under another name could be missed.
- Frame counts were measured from sheet widths and looked at on contact sheets, not played as animations.
- Whether recoloured sheets are allowed is not settled by the files in the folder.
- Whether an enemy can really start inside a rock was read from the code, not seen.
