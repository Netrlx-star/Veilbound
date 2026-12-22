---
title: Project Overview
tags:
  - architecture
---

# Project Overview

**Engine:** Godot 4.7.2 .NET, C# (assembly `Veilbound`), **Compatibility** renderer, 1280×720
viewport, stretch mode `canvas_items`. Main scene: `scenes/ui/MainMenu.tscn`.

## Folders
| Folder | What is in it |
|---|---|
| `scenes/` | 27 `.tscn` scenes: `Game`, `Main`, player, projectile, 6 enemies + enemy bullet, 3 bosses, items (pedestal, heart, bomb), room obstacle, trapdoor, UI screens |
| `scripts/` | ~120 C# files (~32k lines), split into `player/`, `enemies/`, `bosses/` (+ `puppets/`, `spine/`), `items/`, `rooms/`, `environments/`, `systems/`, `ui/` |
| `resources/` | empty (`.gdkeep`); content is defined in C# catalogs, not `.tres` files |
| `assets/` | art manifest, fonts, icons; licensed packs in `assets/licensed/` (git-ignored, procedural fallback) |
| `backend/` | Cloudflare Worker + D1 (accounts, leaderboards, progress sync, Daily Rite) |
| `tests/`, `tools/` | headless test suites and runner, Windows export script — see [[Testing and Tools]] |
| `docs/`, `reports/` | architecture, design, balance sheet, testing; research reports |

## Key files
| Path | What it does |
|---|---|
| `scripts/Game.cs` | Wires the room manager, player and HUD for a run |
| `scripts/systems/GameManager.cs` | Autoload: run state, hero and difficulty, scene changes, debug helpers for tests |
| `scripts/systems/SettingsManager.cs`, `DatabaseManager.cs`, `AudioManager.cs` | The other autoloads: settings and keys; SQLite and cloud; synthesised sound |
| `scripts/systems/RoomManager.cs`, `Room.cs` | Floor layout, room contents, doors and moving between rooms |
| `scripts/systems/RunRng.cs`, `DailyRite.cs` | Seeded run streams; the daily seeded run |
| `scripts/systems/SaveManager.cs`, `ProgressionManager.cs` | Save and continue; achievements and unlocks |
| `scripts/systems/DifficultyScaler.cs`, `BalanceSheet.cs` | Floor and difficulty scaling; generates `docs/balance.md` |
| `scripts/player/` | `PlayerController`, stats, projectiles, sword arc, the shared hit pipeline (`CombatPipeline.cs`), hero powers (`HeroPowers.cs`) and their drawings (`ElementArt.cs`) |
| `scripts/items/` | Item, trinket and synergy catalogs, item effects and seeded pools |
| `scripts/enemies/` | `BaseEnemy`, six enemies, statuses, enemy bullets |
| `scripts/bosses/` | `BossBase.cs` and the three bosses: `BossEnemy.cs` (Goliath), `ShadowWeaverBoss.cs`, `VeilSovereignBoss.cs` |
| `scripts/bosses/spine/` | `BossData.cs` (records), `SpineBoss.cs` (phases, guard, Break), `AttackRunner`, `AttackSelector`, `BossAudit`, `BossCatalog`, `BossBulletPool` |
| `scripts/bosses/rig/`, `puppets/` | Procedural animation helpers; one rig per boss |
| `scripts/rooms/` | Doors and gates, secret wall, trapdoor, shopkeeper, victory portal |
| `scripts/ui/` | HUD, menus, windows |

## Autoloads
`GameManager` (run state, hero/difficulty selection, debug helpers), `SettingsManager`
(settings, key bindings), `DatabaseManager` (SQLite + cloud), `AudioManager`.
Other singletons (`ProgressionManager`, `RoomManager`, `HUD`) expose a static `Instance`.

## Scene flow
`MainMenu` (hero altar, difficulty, Daily Rite, Reliquary, windows) → `GameManager.StartNewRun()`
→ `Game.tscn` (`Game.cs` wires `RoomManager`, player and `HUD`) → floors through trapdoors →
death, or a win through the Victory Portal (floor 3+) → `GameOverScreen` summary → back to the
menu. Scene changes go through
`ScreenFader`.

## Design principles
- **Data-driven content:** heroes, items, synergies, achievements, vestments and Trials are C#
  catalogs/records, as are the attacks of all three bosses.
  `ContentValidator` checks them at startup in debug builds and in the tests.
- **One event hub** (`GameEvents`) feeds item effects, achievements and stats.
- **Seeded runs** (`RunRng` streams) — see [[Runs and Rooms]].

Related: [[Combat and Items]] · [[UI]] · repo `docs/architecture.md`
