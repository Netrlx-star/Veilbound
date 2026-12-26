---
title: Veilbound Vault Index
tags:
  - index
active_step: "Release 3 (show it and check it) is built and pushed; review, full test run and build check are open"
next_up: "finish release 3 (see WIP); then two runs by the user, then two friends (docs/playtest-guide.md)"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-26)
- **Release 2, rooms with a face, is built** (`b7b3f1f` to `c03c85a`; design in `docs/superpowers/specs/2026-12-26-*`). All seeds changed once.
  - 18 drawn rooms and 18 groups of foes, dealt by the seed, nothing twice on floors 1 to 3; two fights before each boss.
  - Foes walk around stones, Chasers are awake at once, shots break pots. New pictures for Fly and Turret, our own.
  - The dungeon has a version number (2). **Changing rooms, foes, items or drops needs a new one** (`test_content_version`).
- **Release 1, a fair start** (`cd5040f` to `0a9b773`): no lost runs, mouse, hints, item cards before the pick-up, 51 achievements.
- **Before it:** effects plan phases 0 to 7, coins and shops, parry hint. Designs in `docs/superpowers/specs/2026-12-2*`.
- **Rules worth knowing:** enemy bullets leave with the room, a room's last kill slows the game for 0.4 s, a swarm of own shots is drawn softer.
- **Judged by the user (2026-12-23):** the new sounds are liked. If fights feel weaker, light hits get a 20 ms pause back.
- **Tests:** 98 of 99 suites pass; `flashes_sovereign_reduced` only at the second try, its window died at the start (`docs/test-results.md`).
- **Build:** `build/windows/Veilbound.exe` (2026-12-26, 10:32) has everything up to `c03c85a`, starts with both drivers.
- **Not judged by a person yet:** releases 1 and 2 in play, the guessing test in `build/hero-powers-test.html` (not in git), boss balance, hero powers,
  hit weight and movement, music in play.

## WIP
Release 3 (`e4696cc` to `abaa76d`, design `docs/superpowers/specs/2026-12-26-show-and-check-design.md`): all five parts are committed, nothing uncommitted. Open:
- Review of `c8e4a9c..HEAD` for bugs: started, stopped without a result.
- Full test run (`-Cloud -Window -Heavy`, report to `docs/test-results.md`). Only the suites near each change ran, all passed.
- `build/windows` (2026-12-26, 11:11) has everything and `Showcase.bat`, but was never started. Try both drivers and the .bat without internet.
- Sealed items still count in a station (`IsItemAvailableThisRun`, minor).
- Vault: roadmap ticks with hashes, decisions, pitfalls, thesis evidence for release 3.

## Routing table: open only what the task needs

| Task | Read |
|---|---|
| Before editing input, enemies, HUD, audio, saves, cloud, tests or bosses | [[03_Pitfalls_And_Invariants]] |
| Why something is built this way | [[02_Decisions_ADR]], repo `docs/design.md` |
| What is done, open bugs, next work | [[04_Roadmap]] |
| Thesis evidence (no thesis text) | [[05_Diploma_Thesis]] |
| Folders, key files, autoloads, scene flow | [[Project Overview]] |
| Hits, heroes' powers, items | [[Combat and Items]], [[Heroes]], [[Items and Synergies]] |
| Bosses and enemies | [[Bosses]], [[Enemies and Bosses]] |
| Floors, rooms, seeds | [[Runs and Rooms]] |
| Saves, accounts, cloud | [[Persistence and Cloud]], [[Progression and Meta]] |
| Menus and HUD | [[UI]] |
| Tests, export, generated docs | [[Testing and Tools]] |
| The game in general | [[Game Overview]] |
| Old session logs | `90_Archive/` |

## Working rules
- **Commit at the end, one commit per change:** when the whole task is done, builds and passes its tests, make all its
  commits in one go. Each change still gets its own commit: two heroes' changes are two commits, never one combined.
- All other rules are in the repo's `CLAUDE.md`.
