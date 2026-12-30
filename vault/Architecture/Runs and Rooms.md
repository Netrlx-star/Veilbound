---
title: Runs and Rooms
tags:
  - architecture
---

# Runs and Rooms

## Run lifecycle
- `GameManager` holds the run: selected hero (`SelectedClass`, a `PlayerClass`; `CharacterDef.Selected`
  gives its definition), difficulty, floor, Daily Rite /
  Trial flags, the item pool. `StartNewRun`, `ContinueSavedRun`, `NextFloor`, `EndRun`.
- `DifficultyScaler` scales enemy/boss HP, speed, damage and projectile speed by floor and mode
  (Normal / Hard / Nightmare) and sets the boss attack tier (0-2).

## Floors (`RoomManager`, `Room`)
- 9×9 grid; rooms grow from the start room. Room types: **normal** (combat), **boss**,
  **treasure**, **shop** (Veil Broker; costs one key the first time), **secret** (hidden behind a faintly cracked wall; a bomb blows it open).
- Every floor has a boss, treasure, shop and secret room (special rooms fall back to a quiet
  ordinary room when dead ends run out). A shop is locked only at a dead end: on the way to other rooms it
  stays open, or a hero without a key could be cut off from the boss (`RoomManager.CheckDoorLockState`).
- Room state: visited/cleared rooms, pedestal items, room drops (trinkets, Omens, the secret
  room's cursed bargain) and items left on the floor — all saved with the run.
- Boss room → trapdoor to the next floor; from floor 3 on, also a **Victory Portal** (win, +2,000 bonus).
- Fights are dealt by `FloorPlan.Make` (seed, floor, map, mode): a drawn room from `RoomLayoutCatalog`, a group from `EncounterCatalog`, fair places.
  Nothing comes twice on floors 1 to 3. At least two fights lie before the boss.
- **A change of rooms, groups, items or drops needs a new `ContentVersion.Current`** and a line in `test_content_version`.
- **Guest room** (type 6, dungeon version 4, `GuestRooms.cs`): one per floor, bell, wager or altar, each once in three floors. Not counted by the plan. Its promises are due when the next ordinary fight is won; gifts lie at `RoomPlan.GiftPlace`.
- **Dark way** after bosses 1 and 2: `GameManager.Descend(true)`, `FloorPlan.Darken` over the finished plan; two relics of role Rest after the last fight.
- `RoomLayoutGenerator`, `RoomObstacle` (destructible), `DoorArch` (solid while its gate is down), `SecretWallCrack`, `Trapdoor`.

## Seeds (`RunRng`)
- One run seed (shareable base-36 code); named FNV-1a-hashed streams (`floors`, `items`…)
  so systems don't disturb each other. Stream states are saved for Continue.
- What is in a room (enemies, champions, obstacles, drops, shop wares, the secret room's curse) comes from
  `RunRng.ForRoom`: seed + floor + cell, so the walking order doesn't matter. Each enemy has a `SpawnSeed`.
- Bosses have their own per-fight streams (`BossRng`) — see [[Bosses]].
- **Daily Rite:** seed = hash of the UTC date, hero of the day rotates; server checks it.

## Events (`GameEvents`)
Static hub: run started/ended, room cleared, enemy killed, boss defeated, item/trinket acquired,
Omen used, projectile deflected, obstacle destroyed… Listeners are isolated (one failing listener
doesn't stop others); `RaisedCount` lets tests check events fired.

Related: [[Persistence and Cloud]] · [[Game Overview]]
