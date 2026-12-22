---
title: Handoff
tags:
  - handoff
  - project
date: 2026-12-22
---

# Handoff

State of `main` on 2026-12-22. All paths are relative
to the repo root, the folder that contains `project.godot`.

## Project Goal & Core Constraints

**Goal:** Veilbound, a dark gothic pixel-art, top-down twin-stick roguelite for Windows, made as a diploma project
(2026). Godot 4.7.2 .NET, C#, Compatibility renderer, 1280×720.

**Rules** for code, git, limits and the vault are in `CLAUDE.md` at the repo root. Details behind them:
- **Commit at the end, one commit per change:** when the whole task is done, builds and passes its tests, make all its
  commits in one go. Each change still gets its own commit: two heroes' changes are two commits, never one combined.
- `ContentValidator` checks content ids, which are snake_case strings.
- A boss is a `BossDef` registered in `BossCatalog`. The `BossAudit` limits are in `docs/design.md`, section 8.
- Boss animation is code-driven.
- The user's own uncommitted changes are `scripts/ui/HUD.cs` (whitespace only), `.gitignore` and `vault/Welcome.md`.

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
| `scripts/player/` | `PlayerController`, stats, projectiles, sword arc, the shared hit pipeline (`CombatPipeline.cs`), hero powers (`HeroPowers.cs`) and their drawings (`ElementArt.cs`) |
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
| `docs/` | `design.md`, `architecture.md`, `testing.md`, `QA_CHECKLIST.md`; generated: `balance.md`, `test-results.md`, `boss-measurements.md` |
| `reports/Veilbound boss update plan.md` | Boss research, design and roadmap |

**Vault:** [[index]] links every note. `Architecture/` covers code, `GDD/` covers design. Start with [[Bosses]],
[[Testing and Tools]] and [[Enemies and Bosses]].

**Commands** (`<godot>` is the Godot 4.7.2 .NET console executable)

```powershell
dotnet build Veilbound.csproj -nologo -v q
powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <godot> [-Filter name] [-Jobs 4] [-Heavy] [-BossMatrix] [-Cloud] [-Report docs/test-results.md]
powershell -ExecutionPolicy Bypass -File tools\export_windows.ps1 -Godot <godot>
```

Don't build while Godot is running tests, because the DLL is locked. Call C# from GDScript with every argument:
default values are not available there.

## Completed Work & Verified State

- **Content expansion, phases 0–8:** 8 heroes, 74 items (51 relics, 12 actives, 6 trinkets, 5 Omens), 43 achievements,
  Soul Ash and the Reliquary, Trials, Daily Rite and cloud sync.
- **Boss update, phases 0–7:** all three bosses rebuilt on the spine, with rigs, sounds, comfort settings, bots and
  balance.
- **Shops need a key** (2026-12-22): one key opens a shop for good, also after save and continue. Shops on the way to
  other rooms stay open. Key numbers are in `docs/design.md`, section 7.
- **Every hero has its own figure** (2026-12-22): knight for the Vow-Keeper, straw-coat ninja for the Tithe Warden,
  kitsune for the Mummer, monk and samurai for the Sundered's two forms. `ContentValidator` rejects shared figures.
  These sheets are side views, so the heroes face only left or right. `trim` and `offsetX` in `assets/art_manifest.json`
  cut spilled frame edges and centre the body. The outline shader reads only its own frame.
  Unused figures in the same packs: kunoichi, samurai archer and commander, two tengu, two more knights.
- **Every hero has an element** (2026-12-22): own colour, attack look, hit effect, dash trail, two sounds and one power,
  shown in the menu and the pause menu. Table in [[Heroes]]; how to add one is in [[Combat and Items]]; the design, its
  rules and the measured boss times are in `docs/superpowers/specs/2026-12-22-hero-elements-design.md`.
- **Tester account** (2026-12-22): signing in as `Netrlx` unlocks every hero, item and difficulty. The user registers
  the account in the game; the name is set in `ProgressionManager.cs`.
- **Tests:** 42 of 42 suites passed on 2026-12-22, including the cloud suites and `-Heavy`, after the hero elements.
  Details are in `docs/test-results.md`.
- **Build:** the Windows export in `build/windows/` (2026-12-22) has everything above, including the hero elements. It
  starts headless with exit code 0 and no errors in its log.

Boss fights on Normal with the hero powers, measured by bots (median of 15 seeds, no items):

| Boss | Base health | Target (Wanderer) | Wanderer | Bladesmith | Pyre Acolyte |
|---|---|---|---|---|---|
| Veil Goliath (floor 1) | 330 | 45–60 s | 47 s | 18 s | 24 s |
| Shadow Weaver (floor 2) | 260 | 60–80 s | 69 s | 20 s | 26 s |
| Veil Sovereign (floor 3) | 480 | 90–120 s | 102 s | 48 s | 51 s |

The no-dash bots of the test suite won and survived their fights (Wanderer, Bladesmith, Pyre Acolyte).

**Not verified:** how the new boss balance feels to a person, including the tighter guard on Hard and Nightmare. How the
hero sounds and effects feel: the sounds are only measured (length, loudness, pitch), nobody has listened to them yet.
Hard and Nightmare were not measured again with the hero powers.

**Measured on 2026-12-22, before the hero powers:** all 8 heroes, Normal, Hard and Nightmare, floors 1-9 (1,680 fights, `-BossMatrix`).
Table in `docs/boss-measurements.md`, reading of it in `docs/design.md`, section 8.

## Active Problems / Open Bugs

- **Bladesmith fights are shorter than planned:** 0.28–0.47 of the Wanderer's time, against a planned 0.6–1.1. Waiting
  for a playtest.
- **Backend deploy not confirmed:** `backend/src/index.js` accepts Omen ids in the codex (`RE_CODEX`). Whether the live
  Worker has that version has not been checked.
- **Rare crash while Godot closes:** a test suite can pass every check and still be marked FAIL, with "RID allocations
  leaked" and `Fatal error` in its log. It is a .NET crash (0xc000001d) during shutdown, seen three times on 2026-12-22, twice before
  the hero figures. Rerun the suite; the cause is not known.
- **Vault:** the only broken link is `[[create a link]]` in the user's default `Welcome.md`.

## Immediate Next Step ("Boss Change")

**Outcome:** the bosses as a whole are taken further than phase 7 left them: better fights to play and watch, for every
hero and difficulty, and still fair, seeded and tested. The user asked for overall advancement of the bosses and has not
named specific changes, so agree on the scope with them first.

**What the files show is still open**
- No playtest of the new balance is recorded. The user's impressions of the three fights should lead the choices.
- Blade heroes' fights are still much shorter than the Wanderer's. The guard was tightened for Hard and Nightmare only;
  Normal is unchanged and waits for a playtest. Standing still against the Weaver
  is safe for blades but wins nothing (at most 26% of her health in 5 minutes), so it needs no fix.
- The Weaver is not too hard: earlier numbers that said so came from a bot that ignored her flies and egg sacs. The
  Wanderer's fight takes 69 s, inside the 60–80 s target.
- To see what causes damage in a fight, run the boss-fight suite with `FIGHT_TRACE=1` (one HIT line per hit).
- Endless bosses don't take longer to kill than the first three.
- The Crimson Prior, an optional mini-boss, is the only unbuilt phase (8) of the boss update. Its specification is in
  `reports/Veilbound boss update plan.md`, "An optional mini-boss that reuses the vampire art responsibly".

**It is done when**
- The agreed changes are in the game, and each one can be seen in play or in the measurements.
- Every boss attack passes `BossAudit`, the same seed gives the same fight, and nothing on Normal needs the dash.
- The Wanderer's fight times stay on target, or the user has agreed to new targets.
- The full test run is green, with `-Heavy` and `-Cloud`, and the docs and vault notes match the game.

**Known constraints if the mini-boss is included**
- All three vampire variants are already regular enemies. Their Walk sheets and `Parts/` layers are unused.
- Whether the CraftPix licence allows recolouring is not confirmed. Settle that before shipping recoloured art.
- `BalanceSheet.cs` treats a boss's position in `BossCatalog.All` as its floor, which will not hold for a mini-boss.

Related: [[index]] · [[Bosses]] · [[Enemies and Bosses]] · [[Testing and Tools]]
