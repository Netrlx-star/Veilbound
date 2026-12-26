---
title: Veilbound Vault Index
tags:
  - index
active_step: "Release 3 (show it and check it) is built, reviewed and pushed; the frame-time suites need a quiet PC"
next_up: "two runs by the user, then two friends (docs/playtest-guide.md) and the weak laptop (docs/laptop-test.md)"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-26)
- **Release 3, show and check, is built** (`e4696cc` to `b76134d`; design `docs/superpowers/specs/2026-12-26-show-and-check-design.md`). No seed changes.
  - Three stations on the demo profile (Ctrl+Shift+D or `Showcase.bat`), F5 starts again, F3 opens the Glass View; demo runs leave save and settings alone.
  - Play Log (Settings, off by default) writes one text file per run to `user://playlog`. Pages for people: `docs/show-day.md`, `docs/playtest-guide.md`.
- **Release 2, rooms with a face, is built** (`b7b3f1f` to `c03c85a`; design in `docs/superpowers/specs/2026-12-26-*`). All seeds changed once.
  - 18 drawn rooms and 18 groups of foes, dealt by the seed, nothing twice on floors 1 to 3; two fights before each boss.
  - Foes walk around stones, Chasers are awake at once, shots break pots. New pictures for Fly and Turret, our own.
  - The dungeon has a version number (2). **Changing rooms, foes, items or drops needs a new one** (`test_content_version`).
- **Release 1, a fair start** (`cd5040f` to `0a9b773`): no lost runs, mouse, hints, item cards before the pick-up, 51 achievements.
- **Before it:** effects plan phases 0 to 7, coins and shops, parry hint. Designs in `docs/superpowers/specs/2026-12-2*`.
- **Rules worth knowing:** enemy bullets leave with the room, a room's last kill slows the game for 0.4 s, a swarm of own shots is drawn softer.
- **Judged by the user (2026-12-23):** the new sounds are liked. If fights feel weaker, light hits get a 20 ms pause back.
- **Tests:** 103 of 110 suites pass (`docs/test-results.md`). Six `first_use_*` suites had single frames of 33 to 70 ms while another game ran on
  the PC; `c03c85a`, green before, fails the same way under that load. `flashes_build_full` failed after 3 s, passed when run again.
- **Build:** `build/windows/Veilbound.exe` (2026-12-26, 12:52) has everything up to `b76134d`, starts with both drivers and through `Showcase.bat`.
- **Not judged by a person yet:** releases 1 to 3 in play, the guessing test in `build/hero-powers-test.html` (not in git), boss balance, hero powers,
  hit weight and movement, music in play.

## WIP
Nothing uncommitted. Open: run `-Window -Filter first_use` again while no other game runs.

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
