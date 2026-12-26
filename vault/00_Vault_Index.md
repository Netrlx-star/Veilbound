---
title: Veilbound Vault Index
tags:
  - index
active_step: "Release 1 (a fair start) is built and tested; the user plays it"
next_up: "an evening of play, then the first two friends; then release 2, rooms with a face (all seeds change once)"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-26)
- **Release 1, a fair start, is built** (`cd5040f` to `0a9b773`; plan: `reports/Veilbound whole game advancement.md`). No seed changed.
  - Nothing gets lost: questions before a run is deleted, a save with a good copy behind it, written in the background.
  - Left click attacks towards the pointer, right click dashes; arrows and F still work; the one pressed last wins.
  - Keys on the first floor, short hints, item cards before the pick-up, "Felled by ..." with a tip, text of at least 12 px.
  - Any win opens the Trials; 8 long goals with titles (51 achievements); old profiles catch up and are paid.
  - Frozen foes can't act; Plague leaves a cloud, Volatile swells before it bursts.
- **Before it:** effects plan phases 0 to 7, coins and shops, parry hint. Designs in `docs/superpowers/specs/2026-12-2*`.
- **Rules worth knowing:** enemy bullets leave with the room, a room's last kill slows the game for 0.4 s, a swarm of own shots is drawn softer.
- **Judged by the user (2026-12-23):** the new sounds are liked. If fights feel weaker, light hits get a 20 ms pause back.
- **Tests:** 84 of 84 suites pass; `first_use_3` only at the second try (boss 3 appears, see the roadmap) (`docs/test-results.md`).
- **Build:** `build/windows/Veilbound.exe` (2026-12-26) has everything up to `0a9b773`, starts with both drivers.
- **Not judged by a person yet:** release 1 in play, the guessing test in `build/hero-powers-test.html` (not in git), boss balance, hero powers,
  hit weight and movement, music in play.

## WIP
Nothing uncommitted from finished or half-done work. The user's own changes stay out of commits: `scripts/ui/HUD.cs`,
`.gitignore`, `vault/Welcome.md`.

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
