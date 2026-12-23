---
title: Veilbound Vault Index
tags:
  - index
active_step: "Phase 3, movement with body, is built; the user's long play session comes next"
next_up: "After the play session: fix what felt wrong, then design phase 4"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-23)
- **Active step:** none in work. Phase 3, movement with body, is built with its two fairness changes (Shooter warning, safe room
  entry); design in `docs/superpowers/specs/2026-12-22-movement-with-body-design.md`. **Don't start phase 4 before the user has played.**
- **Built before it:** the hit weight, phases 0 to 2 of `reports/Veilbound effects and game feel.md`, design in
  `docs/superpowers/specs/2026-12-22-hit-weight-design.md`. One stated weight per hit decides pause, camera kick, pieces and sound.
- **Next up:** the user plays for a while and names the sounds that are fake (`build/sounds-before-and-now.html` plays old and new).
  If fights feel weaker or harder, light hits get a 20 ms pause back.
- **Tests:** 57 of 57 suites, with `-Heavy` and `-Cloud` (`docs/test-results.md`). Boss fights take as long as before.
- **Build:** `build/windows/Veilbound.exe` (2026-12-23) has everything up to `09c1a0e`.
- **Not judged by a person yet:** boss balance, hero powers, the hero sounds, all of the hit weight and the movement.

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
