---
title: Handoff
tags:
  - handoff
  - project
date: 2026-12-22
---

# Handoff to Claude Opus 5.6

State of the repo at commit `44b8543` on `main` (2026-12-22), in sync with `origin/main`. All paths are relative
to the repo root, the folder that contains `project.godot`.

## Project Goal & Core Constraints

**Goal:** Veilbound, a dark gothic pixel-art, top-down twin-stick roguelite for Windows, made as a diploma project
(2026). Godot 4.7.2 .NET, C#, Compatibility renderer, 1280×720.

**Architecture rules**
- Content is data: heroes, items, synergies, achievements and boss attacks are C# catalogs and records, not `.tres`
  files. Ids are permanent snake_case strings; saves and the server refer to them. `ContentValidator` checks them.
- Every boss runs on the shared spine: a `BossDef` played by `SpineBoss`, registered in `BossCatalog`. Every attack
  must pass `BossAudit` (limits in `docs/design.md`, section 8).
- Boss code draws random numbers only from its `BossRng` streams, never from `GD.Rand*`. Run generation uses `RunRng`
  streams. The same seed must give the same run (Daily Rite).
- Only `TimeScaleService` changes `Engine.TimeScale`.
- Rigs and effects drive looks only. Attack timing lives in the attack data.
- Bosses must be fair to blade and ranged heroes, and nothing on Normal may need the dash.
- Designs are original, not copies of existing bosses. Animation is code-driven.
- GDScript is only used for tests. Use static typing there, and prefer signals to hardcoded `get_node()`.

**Project and vault rules**
- Read `vault/index.md` before searching the vault, and update it when notes are added or deleted. Never touch
  `vault/.obsidian/`. Game code never refers to vault files.
- Commit and push finished, building work to `main` without asking. Commits are the user's alone: no Claude
  attribution and no Co-Authored-By lines.
- Never commit or revert the user's own changes: `scripts/ui/HUD.cs` (whitespace only), `.gitignore`,
  `CLAUDE.md.txt`, `vault/Welcome.md`, `vault/index.mg.txt`. Stage files by name. HUD additions go in
  `scripts/ui/HudSkin.cs`.
- Never touch the branch `before-ui-update`.
- `assets/licensed/` is git-ignored and never pushed. Anything built on it needs a procedural fallback, so a clean
  clone still works. The user downloads art packs.
- The live backend is read-only for Claude: no test accounts, writes, remote D1 commands or deploys. Cloud tests use
  a local Worker. The user deploys.
- Tests never use the real save in `%APPDATA%\Godot\app_userdata\Veilbound`. `override.cfg` is temporary and never
  committed.
- The diploma thesis text is on hold until the user names a day for it.

## Current Vault / Codebase Map

**Code (`scripts/`)**

| Path | What it does |
|---|---|
| `scripts/Game.cs` | Wires the room manager, player and HUD for a run |
| `scripts/systems/GameManager.cs` | Autoload: run state, hero and difficulty, scene changes, debug helpers for tests |
| `scripts/systems/SettingsManager.cs`, `DatabaseManager.cs`, `AudioManager.cs` | The other autoloads: settings and keys; SQLite and cloud; synthesised sound |
| `scripts/systems/RoomManager.cs`, `Room.cs` | Floor layout, room contents, doors and moving between rooms |
| `scripts/systems/RunRng.cs`, `DailyRite.cs` | Seeded run streams; the daily seeded run |
| `scripts/systems/SaveManager.cs`, `ProgressionManager.cs` | Save and continue; achievements and unlocks |
| `scripts/systems/DifficultyScaler.cs`, `BalanceSheet.cs` | Floor and difficulty scaling; generates `docs/balance.md` |
| `scripts/player/` | `PlayerController`, stats, projectiles, sword arc and the shared hit pipeline (`CombatPipeline.cs`) |
| `scripts/items/` | Item, trinket and synergy catalogs, item effects and seeded pools |
| `scripts/enemies/` | `BaseEnemy`, six enemies, statuses, enemy bullets |
| `scripts/bosses/` | `BossBase.cs` and the three bosses: `BossEnemy.cs` (Goliath), `ShadowWeaverBoss.cs`, `VeilSovereignBoss.cs` |
| `scripts/bosses/spine/` | `BossData.cs` (records), `SpineBoss.cs` (phases, guard, Break), `AttackRunner`, `AttackSelector`, `BossAudit`, `BossCatalog`, `BossBulletPool` |
| `scripts/bosses/rig/`, `puppets/` | Procedural animation helpers; one rig per boss |
| `scripts/rooms/` | Doors and gates, secret wall, trapdoor, shopkeeper, victory portal |
| `scripts/ui/` | HUD, menus, windows |

**Everything else**

| Path | What it is |
|---|---|
| `scenes/` | Scenes by type. The main scene is `scenes/ui/MainMenu.tscn` |
| `assets/art_manifest.json` | Maps game art to files. Licensed packs are in `assets/licensed/` |
| `resources/` | Empty: content lives in C# |
| `backend/` | Cloudflare Worker and D1: accounts, leaderboards, progress sync, Daily Rite |
| `tests/run_tests.ps1` | Test runner. Suites are in `tests/game/` and `tests/cloud/` |
| `tools/export_windows.ps1` | Exports `build/windows/Veilbound.exe` (git-ignored) |
| `docs/` | `design.md`, `architecture.md`, `testing.md`, `QA_CHECKLIST.md`; generated: `balance.md`, `test-results.md` |
| `reports/Veilbound boss update plan.md` | Boss research, design and roadmap |

**Vault:** [[index]] links every note. `Architecture/` covers code, `GDD/` covers design. Start with [[Bosses]],
[[Testing and Tools]] and [[Enemies and Bosses]].

**Commands** (`<godot>` is the Godot 4.7.2 .NET console executable)

```powershell
dotnet build Veilbound.csproj -nologo -v q
powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <godot> [-Filter name] [-Jobs 4] [-Heavy] [-Cloud] [-Report docs/test-results.md]
powershell -ExecutionPolicy Bypass -File tools\export_windows.ps1 -Godot <godot>
```

Don't build while Godot is running tests, because the DLL is locked. Call C# from GDScript with every argument:
default values are not available there.

## Completed Work & Verified State

- **Content expansion, phases 0–8:** 8 heroes, 74 items (51 relics, 12 actives, 6 trinkets, 5 Omens), 43 achievements,
  Soul Ash and the Reliquary, Trials, Daily Rite and cloud sync.
- **Boss update, phases 0–7:** all three bosses rebuilt on the spine, with rigs, sounds, comfort settings, bots and
  balance.
- **Tests:** 40 of 40 suites passed on 2026-12-22, including the cloud suites and `-Heavy`. Details are in
  `docs/test-results.md`.
- **Build:** the Windows export from the same day starts headless with exit code 0 and no errors in its log.

Boss fights on Normal, measured by bots (median of 5 seeds, no items):

| Boss | Base health | Target (Wanderer) | Wanderer | Bladesmith | Pyre Acolyte |
|---|---|---|---|---|---|
| Veil Goliath (floor 1) | 330 | 45–60 s | 50 s | 18 s | 25 s |
| Shadow Weaver (floor 2) | 260 | 60–80 s | 69 s | 26 s | 26 s |
| Veil Sovereign (floor 3) | 480 | 90–120 s | 109 s | 49 s | 50 s |

The no-dash bots won and survived every one of these fights.

**Not verified:** how the new boss balance feels to a person, and boss balance on Hard, Nightmare and the endless
floors. The other five heroes are not part of the boss-fight suite.

## Active Problems / Open Bugs

- **Locked shops open without a key.** `Room._PhysicsProcess` (`scripts/systems/Room.cs`) moves the hero through any
  door they overlap and never checks the door's `locked` flag. Fixing it changes the game's economy, so the user has to
  decide first. They have been asked and have not answered.
- **Bladesmith fights are shorter than planned:** 0.37–0.45 of the Wanderer's time, against a planned 0.6–1.1. The
  Bladesmith can also stand still against the Weaver without being hurt. Waiting for a playtest.
- **The boss-fight suite refuses the Vow-Keeper and the Tithe Warden** (heroes 3 and 6), because they die before the
  suite can refill their health.
- **Backend deploy not confirmed:** `backend/src/index.js` accepts Omen ids in the codex (`RE_CODEX`). Whether the live
  Worker has that version has not been checked.
- **Vault:** the only broken link is `[[create a link]]` in the user's default `Welcome.md`. `index.mg.txt` is an old
  draft of the index. `CLAUDE.md.txt` has a `.txt` ending, so Claude Code does not load it as `CLAUDE.md`.

## Immediate Next Step ("Boss Change")

**Outcome:** the Crimson Prior, the optional mini-boss and the last open phase (8) of the boss update, is playable, fair
and tested, and the three existing bosses behave as they do now.

It is done when:
- It appears in a "desecrated chapel" side room on floor 2 or later, at most once per run, and the same seed always
  gives the same result. Save and continue keeps the room's state.
- It has one phase with an upgrade at 50% health, and its three planned moves: Sanguine Lash (parryable), Rosary Fling
  (beads that can be shot) and Blood Step (a blink with a warning at the destination).
- A Wanderer without items beats it in about 25–35 s on Normal, measured with the boss bots. The plan's starting point
  is about 60% of a floor boss's health.
- It is told apart from the regular vampire enemies at a glance, and works in a clean clone without the licensed art.
- It passes `BossAudit`, has its own suite, and the full test run stays green. Docs and vault notes match.

**Known constraints**
- Specification: `reports/Veilbound boss update plan.md`, "An optional mini-boss that reuses the vampire art
  responsibly".
- All three vampire variants are already regular enemies. Their Walk sheets and `Parts/` layers are unused.
- Whether the CraftPix licence allows recolouring is not confirmed. Settle that before shipping recoloured art.
- `BalanceSheet.cs` treats a boss's position in `BossCatalog.All` as its floor, which will not hold for a mini-boss.

Related: [[index]] · [[Bosses]] · [[Enemies and Bosses]] · [[Testing and Tools]]
