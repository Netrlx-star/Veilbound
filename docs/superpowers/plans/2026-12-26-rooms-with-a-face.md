# Rooms with a face: build plan

**Goal:** release 2 of the plan: 18 layouts, 18 groups of foes, fair places, two fights before each boss.
**Spec:** `docs/superpowers/specs/2026-12-26-rooms-with-a-face-design.md`. Branch `rooms`, one commit per task, merged to `main` as a whole.

**Architecture:** `RoomLayoutCatalog` and `EncounterCatalog` hold the content. `FloorPlan.Make` is pure and deals them to the fights of a
floor. `RoomManager` asks the plan when a room is entered; `Room` only puts down what it is given.

**Global constraints:** same seed, same run; ids are permanent; content is C#; GDScript only in tests; numbers of the heroes don't change;
no write to the live server; nothing on Normal needs the dash.

## Tasks
- [x] **1. Measure today.** `tests/bench_fight_rooms.gd`, numbers in `docs/fight-rooms.md` ("before").
- [x] **2. Version.** `ContentVersion.Current`; `GameManager.RunContentVersion` (set by StartNewRun, restored by ContinueSavedRun, missing = 1);
  `SavedRunData.ContentVersion`; migration 3 `RunScores.ContentVersion`; a Daily across versions is stored as `daily_old`, Synced = 1, and
  never sent; notice from `Game.cs`. Tests: `test_content_version.gd`, schema 3 in `test_progression.gd` and `test_cloud_sync_game.gd`.
- [x] **3. Foes and stones.** `BaseEnemy.Toward(target, delta)`: the way to the hero, sideways along a stone after 0.5 s without progress; used
  by Chaser, Slime, Fly. Chasers awake from the start. Turret 34.4 degrees. `Projectile.OnBodyEntered` breaks a pot. Test:
  `test_foes_and_stones.gd`.
- [x] **4. Layouts.** `RoomLayoutCatalog.All` (Id, Floor, Grid), `RoomLayoutGenerator.Build(room, layout, flipX, flipY, rng)`, origin (154, 108),
  three pots with something inside. Rules in `ContentValidator`. Test: `test_room_layouts.gd`.
- [x] **5. Groups and dealing.** `EncounterCatalog.All`, `FloorPlan.Make(seed, floor, grid, mode)` gives per fight: layout, flips, foes with
  places, cursed. `Room.SpawnEnemies(plan)`. Reward on the nearest free place. Test: `test_floor_plan.gd`, fingerprint in
  `test_content_version.gd`.
- [x] **6. Way to the boss.** `GenerateFloor` draws again until two fights lie on the shortest way, at most 20 times.
- [x] **7. Looks.** Fly with wings, Turret of stone with an eye, banner of floor 3.
- [x] **8. Proof.** "After" numbers, fixed seeds of old tests, full run, review, Windows build, merge, vault.

## Review focus
- An old save with a grid of the old version, open fight, Continue twice.
- A mirrored layout: places, reward and Turrets must be mirrored with it.
- Nightmare floors 2 and 3 share a table; a floor with six fights uses all six groups.
- A foe pushed by knockback or slowed by frost must not count as stuck.
- A Fly held behind a pot that breaks in that moment.
