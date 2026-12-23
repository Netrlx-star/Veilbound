---
title: Veilbound Vault Index
tags:
  - index
active_step: "Phase 7 (comfort and proof) is designed and waits for the user's approval"
next_up: "Build docs/superpowers/specs/2026-12-23-comfort-and-proof-design.md once approved"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-23)
- **Phase 6 is built:** each boss has its own sounds, shows its damage and falls apart in a staged kill; the room opens after it
  (`docs/superpowers/specs/2026-12-23-boss-blows-and-finale-design.md`).
- **Coins and shops are built:** a fixed purse per floor, one ware at half price, one on the tab
  (`docs/superpowers/specs/2026-12-23-coins-and-shops-design.md`). The item banner is small and closes at any key.
- **Phase 5 is built:** music and rooms (`docs/superpowers/specs/2026-12-23-music-and-rooms-design.md`). Five parts in two pieces follow the
  game and change over from time to time; short veil, sound of a place, one accent for the last kill, dark edge and heartbeat, bell after a death.
- **Two rules changed with it:** enemy bullets leave with the room, and a room's last kill slows the game for 0.4 s.
- **Phase 4 is built:** hero signatures (`docs/superpowers/specs/2026-12-23-hero-signatures-design.md`): every power has
  its own sign and sound, "the next one counts" is shown on the hero or the foe, and the Sundered's change of form is seen and heard.
- **Waits on the user:** the guessing test in `build/hero-powers-test.html` (not in git; goal 6 of 8 by ear and by eye).
- **Phase 3 is built:** movement with body, with the Shooter warning and the safe room entry
  (`docs/superpowers/specs/2026-12-22-movement-with-body-design.md`).
- **Built before it:** the hit weight, phases 0 to 2 of `reports/Veilbound effects and game feel.md`, design in
  `docs/superpowers/specs/2026-12-22-hit-weight-design.md`. One stated weight per hit decides pause, camera kick, pieces and sound.
- **Judged by the user (2026-12-23):** the new sounds on the page with buttons are liked; no list of fake sounds is needed. The user
  chose to start phase 4 without a report on how fights feel. If they feel weaker, light hits get a 20 ms pause back.
- **Tests:** 67 of 67 suites, with `-Heavy` and `-Cloud` (`docs/test-results.md`). Boss fights take as long as before.
- **Build:** `build/windows/Veilbound.exe` (2026-12-23) has everything up to `790f75f`.
- **Not judged by a person yet:** boss balance, hero powers and their signs, the feel of the hit weight and of the movement, music in play.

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
