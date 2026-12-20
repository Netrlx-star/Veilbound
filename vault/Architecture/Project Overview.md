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
  catalogs/records, as are the boss attacks of spine bosses (so far the Sovereign, in progress).
  `ContentValidator` checks them at startup in debug builds and in the tests.
- **One event hub** (`GameEvents`) feeds item effects, achievements and stats.
- **Seeded runs** (`RunRng` streams) — see [[Runs and Rooms]].

Related: [[Combat and Items]] · [[UI]] · repo `docs/architecture.md`
