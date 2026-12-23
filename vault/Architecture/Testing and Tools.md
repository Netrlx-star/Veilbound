---
title: Testing and Tools
tags:
  - architecture
  - testing
---

# Testing and Tools

## Tests (`tests/`)
End-to-end GDScript suites in `tests/game/` that drive the real game headless (content, combat,
both hero waves, progression, meta, save/continue, floor layout, secret rooms, enemies, bosses,
projectile rules, smoke tour of every hero and item, balance benchmark), plus `tests/cloud/`
(Worker API and game-against-server, local Worker only).

```powershell
powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <Godot console exe> [-Filter name] [-Jobs 4] [-Heavy] [-BossMatrix] [-Cloud] [-Window] [-Report docs/test-results.md]
```

The runner builds, imports, regenerates `docs/balance.md`, then runs each suite in its own
isolated profile (a temporary `%APPDATA%` plus `override.cfg` → `VeilboundTest`, deleted
afterwards) with no server (`VEILBOUND_API_URL=http://127.0.0.1:1`). `-Jobs` runs suites side by
side. `-Heavy` adds 225 bot fights against the bosses (they run faster than real time, `--fixed-fps 60`).
`-BossMatrix` runs only the 1,680 boss measurement fights; report them to `docs/boss-measurements.md`.
Every test script refuses to run outside that profile.

## Export
```powershell
powershell -ExecutionPolicy Bypass -File tools\export_windows.ps1 -Godot <Godot console exe>
```
Builds `build/windows/Veilbound.exe` with dotnet's build servers disabled (otherwise Godot hangs
after exporting).

## Docs (`docs/`)
`design.md` (why things are built this way), `architecture.md`, `balance.md` (generated),
`testing.md`, `test-results.md`. Research: `reports/` (content expansion plan, boss update plan,
HD pixel art upgrade).

Related: [[Project Overview]] · [[Persistence and Cloud]]
