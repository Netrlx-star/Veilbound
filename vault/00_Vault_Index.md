---
title: Veilbound Vault Index
tags:
  - index
active_step: "none: the bugs found with the vault are fixed and pushed"
next_up: "Hit weight (repairs, sound, hits and kills): the user approves the design"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-22)
- **Active step:** none. The three bugs found while writing these notes are fixed: lost offline runs, rooms that did not
  follow the seed, and Tab with two jobs (the full map is on `M` now).
- **Next up:** the "Boss Change" became better effects, sound and animation for the whole game, see [[04_Roadmap]]. The proposal is in
  `reports/Veilbound effects and game feel.md`; the user chose "weight, then spectacle". The design of the first part waits for
  approval: `docs/superpowers/specs/2026-12-22-hit-weight-design.md`. Nothing of it is built.
- **Tests:** 45 of 45 suites, with `-Heavy` and `-Cloud` (`docs/test-results.md`).
- **Build:** `build/windows/Veilbound.exe` (2026-12-22, 14:15) has everything up to `53b0d86`; the bug
  fixes after it are not in the build yet.
- **Not judged by a person yet:** boss balance, hero powers, the 18 hero sounds.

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
