---
title: Veilbound Vault Index
tags:
  - index
active_step: "Release 4, a hit costs something, is built, tested and in the Windows build"
next_up: "the user reads the design of release 5 (docs/superpowers/specs/2026-12-27-a-new-foe-a-real-choice-design.md) and says yes or no; it changes all seeds. Nothing is built. Still open: runs on Normal and with a sword, two friends (docs/playtest-guide.md), the weak laptop (docs/laptop-test.md)"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-26)
- **Release 4, a hit costs something, is built** (`6651dad` to `80fa1c4`; design `docs/superpowers/specs/2026-12-26-a-hit-costs-something-design.md`). No seed changes.
  - Struck Chasers stand, Rally needs three swings or two shots, Hard's announced attacks cost a heart, the boss bar shows the guard, runs are stored locally.
  - Bots, health lost on Normal: Bladesmith 5.7 → 10.0 half hearts, 0.4 → 4.7 stay lost; Wanderer 23.8 → 21.9, 8.5 → 11.3 stay lost. Boss times are the same.
  - Two weak spots, no numbers changed: Vow-Keeper on Hard, Stormcantor on Normal ([[04_Roadmap]]).
- **Plan for releases 5 to 8:** repo `reports/Veilbound depth and challenge.md`, a proposal; ten decisions are open.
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
- **Tests:** full run 112 of 115 (`docs/test-results.md`). The three red ones were fixed (too many flashes with 17 relics, an old check of the database version) and pass.
- **Build:** `build/windows/Veilbound.exe` (2026-12-26) has release 4.
- **Not judged by a person yet:** releases 1 to 4 in play, the guessing test in `build/hero-powers-test.html` (not in git), boss balance, hero powers,
  hit weight and movement, music in play.

## WIP
Nothing.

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
