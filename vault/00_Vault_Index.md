---
title: Veilbound Vault Index
tags:
  - index
active_step: "Release 9, another face (a win that stays, the Quenched Goliath and the Moulted Weaver), is built, reviewed, tested and in the Windows build"
next_up: "the user's yes to release 10 (see WIP); then the user meets both new faces, plays the strange rooms (five runs) and the three Paths (three runs each), then keeps or drops them, and talks to the supervisor (school from 4 January 2027); changes come after that talk. Still open: runs on Normal and with a sword, two friends (docs/playtest-guide.md), the weak laptop (docs/laptop-test.md)"
---

# Veilbound Vault Index

Top-down twin-stick roguelite (Godot 4.7.2 .NET, C#, Cloudflare Worker + D1, local SQLite), diploma project 2026.
Read this note first. Paths are relative to the repo root.

## State (2026-12-31)
- **Release 9, another face, is built** (`c3d4504` to `5b9cf84`; design `docs/superpowers/specs/2026-12-31-another-face-design.md`). Dungeon version 5; rooms and items of a seed stay.
  - A run is won when the boss of floor 3 falls and stays won however it ends (`GameManager.RunWon`). The end page names a Path that a first win opened.
  - One of the first two bosses has another face (`BossForms.cs`): Quenched Goliath (stones, a slab) or Moulted Weaver (a skin that hunts). Measured: `docs/boss-forms.md`.
  - **The user's stop rule:** a face met three times goes out if they can't say what differs or don't like it. Left out: the Sovereign's face, story, floor burdens.
- **Release 8, strange rooms, is built** (`9c5da24` to `90b41f5`; design `docs/superpowers/specs/2026-12-30-strange-rooms-design.md`). **All seeds changed, dungeon version 4.** Older runs keep theirs.
  - One guest room per floor (`GuestRooms.cs`): Bell of Trial, Wager, Swap Altar (first on floor 3). A dark way down to floors 2 and 3 (`FloorPlan.Darken`). Measured: `docs/fight-rooms.md`.
  - **After it** (`4a8dd8f` to `1962e4c`): a run with a late answer counts once (Worker deployed by the user on 2027-01-02), Hard measured, crash reports of test programs, README. **The rare crash is found and fixed** (`e494adc`): Godot deleted a volume while its sound thread was copying it.
  - **The user's stop rules:** an event they walk past after five runs goes out, and the dark way if nobody takes it.
- **Release 7, your hero another way, is built** (`a4d9f1d` to `7bed09c`; design `docs/superpowers/specs/2026-12-29-your-hero-another-way-design.md`). No seed changes. Local database version 6.
  - Paths, chosen in the Reliquary after the first win with that hero, not ranked: **Anvil** (Bladesmith), **Hanging Stars** (Wanderer), **Left Behind** (Sundered). `HeroPaths.cs`.
  - **The user's stop rules:** a Path goes out if it isn't fun after three runs, Anvil if one still just holds the button.
- **Release 6, the run is remembered, is built** (`986fa9b` to `20b660c`; design `docs/superpowers/specs/2026-12-28-the-run-is-remembered-design.md`). No seed changes. "YOUR RUN" beside the end screen; the Chronicle in the menu, every run on this PC; three burdens (Heavy Blows, Thin Blood, Lean Altar), open with Hard, not ranked. Local database version 5.
- **Release 5, a new foe and a real choice, is built** (`45f7a41` to `d5cd2ee`; design `docs/superpowers/specs/2026-12-27-a-new-foe-a-real-choice-design.md`). **All seeds changed, dungeon version 3.** Grave Guard, second rush, one of two items, damage relics as a share, half as many hearts.
- **Release 4, a hit costs something, is built** (`6651dad` to `80fa1c4`): steady Chasers, Rally earned, honest Hard, runs stored locally. No seed changes.
- **Release 3, show and check, is built** (`e4696cc` to `b76134d`; design `docs/superpowers/specs/2026-12-26-show-and-check-design.md`). No seed changes. Three stations (Ctrl+Shift+D or `Showcase.bat`), F5 starts again, F3 opens the Glass View.
- **Release 2, rooms with a face, is built** (`b7b3f1f` to `c03c85a`; design in `docs/superpowers/specs/2026-12-26-*`). All seeds changed once. The dungeon has a version number (now 5). **Changing rooms, foes, items or drops needs a new one** (`test_content_version`).
- **Release 1, a fair start** (`cd5040f` to `0a9b773`): no lost runs, mouse, hints, item cards before the pick-up, 51 achievements. Before it: effects plan phases 0 to 7, coins and shops, parry hint. Designs in `docs/superpowers/specs/2026-12-2*`.
- **Tests:** full run 142 of 142 (`docs/test-results.md`); frame-time suites sometimes need their second try while other programs run. Tests run only on the RX 6800 (user).
- **Build:** `build/windows/Veilbound.exe` (2026-12-31) has release 9.
- **Not judged by a person yet:** releases 1 to 9 in play, the guessing test in `build/hero-powers-test.html` (not in git), boss balance, hero powers, hit weight and movement, music in play.

## WIP
Release 10, face them again, is designed and waits for the user's yes: `docs/superpowers/specs/2027-01-02-face-them-again-design.md`. Nothing is built.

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
