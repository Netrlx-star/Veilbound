---
title: Diploma Thesis Evidence
tags:
  - thesis
---

# Diploma Thesis Evidence

> [!warning] No thesis text
> The user names the day when work on the thesis text starts. Until then this note only collects evidence.

One line per topic: code file + diagram + test case. Diagrams are sections of `docs/architecture.md`; "to draw" means that none
exists yet. Suites are in `tests/game/`.

## Architecture and content
- [Thesis-Evidence] Data-driven content with permanent ids: `ContentValidator.cs` + "2. Data-driven content" + `test_content_foundation`
- [Thesis-Evidence] Event hub: `GameEvents.cs` + "3. One event hub" + `test_progression`
- [Thesis-Evidence] One hit pipeline and proc guard: `CombatPipeline.cs` + "4. Combat" + `test_combat_pipeline`, `test_projectile_rules`
- [Thesis-Evidence] Hero powers that count instead of rolling dice: `HeroPowers.cs` + to draw + `test_hero_elements`

## Algorithms
- [Thesis-Evidence] Floor generation, shops never block the way: `RoomManager.cs` + to draw + `test_floor_layout`, `test_shop_lock`
- [Thesis-Evidence] Named random streams (FNV-1a), proven for items: `RunRng.cs` + "5. Runs are seeded" + `test_combat_pipeline`
- [Thesis-Evidence] Seeded rooms, independent of the walking order: `RunRng.cs` (`ForRoom`), `RoomManager.cs` + "5. Runs are seeded" + `test_seeded_rooms`
- [Thesis-Evidence] Repeatable boss fights: `AttackSelector.cs`, `BossRng.cs` + "4b. Bosses" + `test_boss_patterns`, `test_boss_rules`
- [Thesis-Evidence] Fairness audit of attacks: `BossAudit.cs` + "4b. Bosses" + `test_boss_patterns`
- [Thesis-Evidence] Procedural animation: `scripts/bosses/rig/` + to draw + `test_boss_rig`

## Persistence and cloud
- [Thesis-Evidence] Offline queue that survives an expired sign-in: `DatabaseManager.cs` + to draw + `test_offline_queue`
- [Thesis-Evidence] Versioned save with random streams: `SaveManager.cs` + "5. Runs are seeded" + `test_save_continue`
- [Thesis-Evidence] SQLite migrations with a backup: `ProgressionStore.cs` + to draw + `test_progression`
- [Thesis-Evidence] Merge by union and maximum: `backend/src/index.js` + to draw + `tests/cloud/api_test.mjs`, `test_cloud_sync_game`
- [Thesis-Evidence] Daily Rite checked by the server: `DailyRite.cs`, `backend/src/daily.js` + to draw + `tests/cloud/api_test.mjs`

## Quality
- [Thesis-Evidence] Hit feedback from one stated weight: `HitWeight.cs`, `HitEffects.cs`, `SoundMix.cs` + to draw + `test_hit_weight`, `test_hit_effects`, `test_sound_voices`
- [Thesis-Evidence] Movement in the picture only, bodies untouched: `BodyMotion.cs`, `ActorVisual.cs` + to draw + `test_body_motion`
- [Thesis-Evidence] A sign and sound for every power that change nothing in play: `PowerSigns.cs`, `SignatureArt.cs` + to draw + `test_hero_signatures`
- [Thesis-Evidence] End-to-end tests in an isolated profile: `tests/run_tests.ps1` + to draw + `docs/test-results.md`
- [Thesis-Evidence] Balance measured by bots: `SpineBoss.cs` (`GuardFactor`) + to draw + `test_boss_fights`, `test_balance_benchmark`
- [Thesis-Evidence] Comfort settings that keep the parry cue: `SettingsManager.cs` + to draw + `test_boss_juice`
- [Thesis-Evidence] A staged kill that can't lose the reward: `BossFinale.cs`, `RoomManager.cs` + to draw + `test_boss_finale`, `test_way_down`
- [Thesis-Evidence] Economy planned from measured runs: `DifficultyScaler.cs`, `ShopTab.cs` + to draw + `test_coins_and_shops`
- [Thesis-Evidence] Music calculated in code that follows the game: `MusicMaker.cs`, `MusicDirector.cs` + to draw + `test_music`
- [Thesis-Evidence] Frame hitches traced to memory cleanup and shortened (35 to 9 ms in the measured boss fight): `Names.cs`, `ScreenFader.cs` + to draw + `test_first_use`
- [Thesis-Evidence] Fast flashes counted against WCAG 2.2 (no medical promise): `BaseEnemy.cs` (`FlashPause`) + to draw + `test_flashes`
- [Thesis-Evidence] Saves swapped in whole, with a good copy behind: `SaveManager.cs` (`WriteSafely`) + to draw + `test_nothing_lost`
- [Thesis-Evidence] Rooms dealt by a pure function and checked by rule: `FloorPlan.cs`, `RoomLayoutCatalog.cs` + to draw + `test_floor_plan`, `test_room_layouts`, `docs/fight-rooms.md`
- [Thesis-Evidence] A fingerprint that notices every change of the dungeon: `ContentVersion.cs` + to draw + `test_content_version`
- [Thesis-Evidence] Aiming compared by bots with a stated aiming error: `MouseAim.cs` + to draw + `test_boss_fights` (`mouse3`, `mouse8`), `test_mouse_aim`
- [Thesis-Evidence] Watching doesn't change the game: seeded fights off, off, on with equal checksums per tick: `GlassView.cs`, `PlayLog.cs` + to draw + `test_only_looking`
- [Thesis-Evidence] The game shows its own fairness limits live: `GlassView.cs`, `BossAudit.cs` + to draw + `test_glass_view`
- [Thesis-Evidence] A change traced to its cause: the game built after each step, 72 seeded runs on each: `tests/bench_whole_runs.gd` + to draw + `test_damage_shares`
- [Thesis-Evidence] Difficulty tuned against 24 fixed seeds per hero, with stop rules written down first: `tests/bench_whole_runs.gd`, `HeroPowers.cs` + to draw + `test_strike_back`, `test_honest_hard`
- [Thesis-Evidence] A bug of repeatability found by comparing the game with and without its art, 16 fights each: `BaseEnemy.cs` (`Roll`) + to draw + `test_foe_dice`
- [Thesis-Evidence] A run explained from its own data, five sources of damage: `RunTally.cs`, `RunPanel.cs` + to draw + `test_damage_sources`, `test_end_page`
- [Thesis-Evidence] An effect separated from its side effect by measuring it at 0, 15, 20 and 30%, 24 runs each: `LeftBehind.cs`, `tests/bench_whole_runs.gd` + to draw + `test_hero_paths`
- [Thesis-Evidence] A choice of risk measured fight by fight on the same seeds, and tests proved by 20 planted mistakes: `GuestRooms.cs`, `FloorPlan.cs`, `docs/fight-rooms.md` + to draw + `test_guest_room`, `test_dark_way`
- [Thesis-Evidence] A rare crash traced to one line of the engine from Windows' log, machine code and memory dumps, then brought about without pausing a thread (stress program: 29 of 32 crash without the fix, 0 of 28 with it; the old game crashes at the same line); found independently of Godot issue 124217, which names the same address: `MusicDirector.cs` (`SetVolume`), `Later.cs` + to draw + `test_music`, `test_room_flow`
- [Thesis-Evidence] A second form of a boss as data, measured on the same seeds with limits set before (whole runs 91 to 90 of 96, frames, fights), and a bot's habit told apart from a boss's fault: `BossForms.cs`, `BossEnemy.cs`, `docs/boss-forms.md` + "Another face" + `test_boss_forms`
- [Thesis-Evidence] A mode proved to leave no trace: every table, the saved run and the cloud compared before and after, and tests proved by 64 planted mistakes: `BossDuels.cs`, `GameManager.cs` + to draw + `test_boss_duel`, `test_duel_cloud`

**Careful:** the seed fixes floors, rooms, items and boss patterns. Foes roll their own seeded dice since `4429407`, but luck-based relics still differ, so don't
claim that a whole run repeats exactly.
