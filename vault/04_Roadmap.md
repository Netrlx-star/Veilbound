---
title: Roadmap
tags:
  - roadmap
---

# Roadmap

Done items carry the commit that finished them. Order in "Open" is priority.

## Next: Boss Change
**Outcome:** better boss fights to play and watch, for every hero and difficulty, still fair, seeded and tested.
**Scope (user, 2026-12-22):** effects, sounds, animation and everything around them, for the whole game and not only bosses.
Research and a proposal in 8 phases: repo `reports/Veilbound effects and game feel.md`.
**Direction (user):** "weight, then spectacle". **Waits on the user:** approval of the design for phases 0 to 2, repo
`docs/superpowers/specs/2026-12-22-hit-weight-design.md`. After phase 2 comes a long play session by the user.

It is done when the agreed changes can be seen in play or in the measurements, every attack passes `BossAudit`, the same seed
gives the same fight, nothing on Normal needs the dash, the Wanderer's times stay on target (or new targets are agreed), and
the full run is green with `-Heavy` and `-Cloud`.

Helpful: `FIGHT_TRACE=1` prints one line per hit in the boss-fight suite.

## Open: bugs and gaps
- [ ] **A run can be stored twice in the cloud:** if the server saves it but the answer takes longer than 3 s, the game sends
  it again later. Needs a run id that the Worker checks, so the user has to deploy. Found by reading the code.
- [ ] Burn and poison ticks replay the whole hit (slow motion, shake, sound). `StatusEffectManager.cs`, `BaseEnemy.TakeDamage`
- [ ] A "crit" is only "6 damage or more", so the Bladesmith and Vow-Keeper crit on every plain hit. `BaseEnemy.TakeDamage`
- [ ] A hit wipes the colour of a status effect, and the bomb blast is drawn as a square. `BaseEnemy.cs`, `BombEntity.cs`
- [ ] The low-health pulse runs all the time for the Vow-Keeper and the Tithe Warden (limit: 2 health). `HUD.cs`, the user's file.
- [ ] Hard, Nightmare and floors 4–9 were not measured again after the hero powers (`-BossMatrix`).
- [ ] Rare .NET crash while Godot closes, cause unknown. See [[03_Pitfalls_And_Invariants]].
- [ ] Out of date: `docs/architecture.md` section 7 (number of suites) and `README.md` section 3 (enemies and bosses).

## Open: waits on the user
- [ ] Playtest: boss balance (also the guard on Hard and Nightmare), hero powers, and the 18 hero sounds, by ear.
- [ ] Bladesmith boss fights take 0.28–0.47 of the Wanderer's time, planned was 0.6–1.1. Decide after a playtest.
- [ ] Register the tester account `Netrlx` in the game, and decide whether its runs may be ranked.
- [ ] Is the live Worker up to date? An old one drops Omen entries in the codex. Only the user deploys.
- [ ] Fill in `docs/QA_CHECKLIST.md`, and try the build on a PC without Godot and .NET.
- [ ] Endless bosses don't take longer than the first three. Is that wanted?

## Ideas
- [ ] The Crimson Prior, an optional mini-boss (phase 8 in `reports/Veilbound boss update plan.md`). First settle whether the
  CraftPix licence allows recoloured art. `BalanceSheet.cs` takes a boss's place in `BossCatalog.All` as its floor.
- [ ] More hero elements from novels, such as Space and Time.
- [ ] A smaller hurtbox for bullets only (about 14×16).
- [ ] Stacked modifiers above Nightmare.

## Done
- [x] First playable loop with the first boss (2026-10-22, `979e74b`)
- [x] Obstacles, bombs, settings (2026-10-29, `d2d4064`)
- [x] Bladesmith, minimap, save and continue (2026-11-05, `6b1ac16`)
- [x] Shop, parry, statuses, champions, active items (2026-11-13, `ac87e2b`)
- [x] UI and hit feel (2026-11-26, `af40e7a`)
- [x] Hard, Nightmare, accounts, leaderboard (2026-12-03, `c7e92f4`)
- [x] Runs can be won; Worker and D1 (2026-12-06, `5d416b9`)
- [x] Cloud and SQLite sync with offline fallback (2026-12-14, `519ecc0`)
- [x] Weaver, Sovereign, dash, secret rooms (2026-12-18, `0b3bc42`)
- [x] Windows export and QA checklist (2026-12-18, `05b8c63`)
- [x] Pixel art upgrade (2026-12-19, `08451f8`)
- [x] Gothic UI (2026-12-19, `126e8c4`)
- [x] Content phases 0–4 (2026-12-19, `c61b005`, `e36a681`)
- [x] Content phases 5–8: Daily Rite, 8 heroes, Soul Ash, test suites (2026-12-20, `034f8b2`, `0310e2b`, `9afb23c`)
- [x] Boss phases 0–2 (2026-12-20, `e3340ff`)
- [x] Boss phases 3–7 (2026-12-22, `0899efb`, `44b8543`)
- [x] Bosses measured in 1,680 fights; guard fixed (2026-12-22, `3400bc7`, `abbee26`)
- [x] Shops need a key (2026-12-22, `3efc690`)
- [x] Tester account and a figure for every hero (2026-12-22, `e56f15f`, `4f3df6e`)
- [x] An element, power and sounds for every hero (2026-12-22, `53b0d86`)
- [x] Offline runs survive an expired sign-in (2026-12-22, `81e137d`)
- [x] The same seed gives the same rooms, with a test for layouts too (2026-12-22, `bd44f42`)
- [x] Tab opens the stats, `M` the full map (2026-12-22, `051f392`); menus survive fast presses (`dc51a6a`)
