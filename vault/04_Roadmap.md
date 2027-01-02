---
title: Roadmap
tags:
  - roadmap
---

# Roadmap

Done items carry the commit that finished them. Order in "Open" is priority.

## Next: the whole game
Research and one plan (2026-12-24): repo `reports/Veilbound whole game advancement.md`, 13 decisions for the user in it. School starts on 4 January 2027.
- [x] Release 1, a fair start: nothing gets lost `49a37fe`, cause of death `65ea414`, text before taking `6cf1bd4`, keys and hints `9c0f96b`,
  more goals `3903c55`, mouse `7e38587` (no seed changes)
- [x] Release 2, rooms with a face (2026-12-26): measured `b7b3f1f`, dungeon version `e23619d`, foes and stones `1b0a3a2`, 18 layouts, 18 groups and
  two fights before each boss `22dd12a`, Fly and Turret `0096f09`, review `eb181a7`, `a563ce9`, `6457b64` (all seeds changed once)
- [x] Release 3, show and check, what could be built (2026-12-26): demo runs leave save, settings and hints alone `e4696cc`, three stations `00948be`,
  Glass View `e6951bf`, Play Log `66f0b59`, pages for laptop, playtest and show day `abaa76d`, review `6dc2394` (no seed changes)
- [ ] Release 3, what needs people: two + two friends, weak laptop, backup video, supervisor's answers; then hero numbers
- [x] Release 4, a hit costs something (2026-12-26, no seed changes): run history `0424075`, steady foes and earned Rally `c4de25d`, "Again, on Hard" `a23b8d9`,
  guard on the boss bar `5b314e8`, true item texts `b662bf1`, banners `e8d5abb`, honest Hard `5d0aab2` `8576753` `bf3e09f`, review `f8fdc14` to `ddae7b4`, flashes `80fa1c4`
- [x] Release 5, a new foe and a real choice (2026-12-27, all seeds changed): room offers `45f7a41`, shares `98ceca0`, fewer hearts `7ad443c`, Grave Guard `05efee3`,
  second rush `cee3a22`, one of two `9e7acde`, The Second Hand `0a98534`, Folded Veil `64f3b1c`, review `ed9c5e8` `d5cd2ee`
- [x] Release 6, the run is remembered (2026-12-28, no seed changes): damage by source `986fa9b`, end page `b7d41ca`, Chronicle `bd16b57`, burdens `91783ae` `e6435a0`,
  the Weaver without art `4429407`, review `67e3556`, bots `ac9117a`, crowds of numbers `20b1be8`
- [x] Release 7, your hero another way (2026-12-29, no seed changes): Paths `a4d9f1d`, Anvil `6ae263b`, Hanging Stars `1042735`, Left Behind `0a44d07`, review `dfe9fa1`, bots and flashes `7bed09c`
- [ ] The user plays each Path three times: keep it or take it out.
- [ ] Changes after the talk with the supervisor (from 4 January 2027): the user brings notes.
- [x] Release 8, strange rooms (2026-12-30, all seeds changed): guest rooms and the Bell `9c5da24`, Wager `e3c698b`, Swap Altar `1ca04f7`, dark way `066c0ad`, review `1b97b53` `90b41f5`
- [ ] The user plays five runs with the strange rooms: what they walk past goes out. No new content after 2 April 2027.
- [x] Release 9, another face (2026-12-31, dungeon version 5): continue in a boss fight `ae38dc6`, a win stays `c3d4504`, Path on the end page `6d30ee0`, Moulted Weaver `0b52ce0`, Quenched Goliath `14e7056`, review `dc6b053` `5b9cf84`
- [x] Release 10, face them again (2027-01-02, no seed changes): a fight without a trace `8429152`, BOSSES window and end page `640252b`, Paths and bests `a08855b`, review `eb034a0`, Hard measured `f4e1bac`
- [ ] The user fights each new face three times: one they can't tell apart or don't like goes out. BOSSES goes if they don't use it by themself in ten fights.

## Before it: Boss Change
**Outcome:** better boss fights to play and watch, for every hero and difficulty, still fair, seeded and tested.
**Scope (user, 2026-12-22):** effects, sounds, animation and everything around them, for the whole game and not only bosses.
Research and a proposal in 8 phases: repo `reports/Veilbound effects and game feel.md`.
**Direction (user):** "weight, then spectacle". Phases 0 to 7 are built (designs in `docs/superpowers/specs/`: `2026-12-22-hit-weight-design.md`,
`2026-12-22-movement-with-body-design.md`, `2026-12-23-hero-signatures-design.md`,
`2026-12-23-music-and-rooms-design.md`, `2026-12-23-boss-blows-and-finale-design.md`, `2026-12-23-comfort-and-proof-design.md`).
**Waits on the user:** can they name the hero from the sound or the grey picture (goal 6 of 8, `build/hero-powers-test.html`)?
How the hit weight and the movement feel in play has not been reported.

It is done when the agreed changes can be seen in play or in the measurements, every attack passes `BossAudit`, the same seed
gives the same fight, nothing on Normal needs the dash, the Wanderer's times stay on target (or new targets are agreed), and
the full run is green with `-Heavy` and `-Cloud`.

Helpful: `FIGHT_TRACE=1` prints one line per hit in the boss-fight suite.

## Open: bugs and gaps
- [ ] The Vow-Keeper on Hard: bots win 11 of 24, 14 when they step aside, and 24 before release 4. Rushes and leaps kill a hero with one heart. User (2026-12-27): leave it until it has been played.
- [x] The Stormcantor's bot won 14 of 24 on Normal; with 2.8 damage it wins 19 `98ceca0`
- [ ] **The Wanderer pays most for release 5** (bots, Normal, 72 runs): unbeaten in 52 instead of 60, last boss 71 s instead of 52. The shares do it; milder shares or 10% more
  damage didn't bring the wins back. Pyre Acolyte 64 (67), Vow-Keeper 66 (68), Sundered 58 (60) are within chance. Decide after playing.
- [x] Hard measured with releases 5 and 8 (2026-12-30, `docs/fight-rooms.md`): release 8 costs nothing, release 5 did. Weakest without stepping aside: Tithe Warden 3 of 24, Pyre Acolyte and Vow-Keeper 8; with it 20 or 21. Nothing changed. The dark way on Hard isn't measured.
- [x] Rare crash in play `e494adc`: three bot programs ended with exit 139 (26 December 17:30 and 18:47, 30 December 17:31; "release 7, floor 3" was the first of them). Each step of a fade gives a playing sound a new volume; Godot deletes the old one a frame later, even while its sound thread is copying it. Proof without pausing anything: with the sound mixed about 7 times as often the unchanged old game crashed by itself with the same log entry (2 of 24 programs in 6 to 7 minutes each, 0 of 8 new ones), and of the stress programs with 200 sounds 29 of 32 crashed at the same place within 50 s, 0 of 28 with the lock. Known at Godot since October (issue 124217: the same address in another project), still in 4.8. `docs/sound-crash.md`
- [x] Two dangers of the same kind, never seen in the game: a timer that has fired stayed connected to its node until .NET's clean-up thread cut it (crashed a stress program in seconds; all 18 now use `GetTree().After` `1962e4c`), and the sound buses were added while the sound thread read their list `29bcb79`
- [ ] The frame in which the Goliath dies is at the limit through ANGLE: 34 to 40 ms in some runs, 33 allowed; on 30 December also once with normal drawing (41 ms) and in the first fight room (35 ms). The first boss kill after a start takes 26 to 36 ms, any boss (one call, not drawing). Alone they take 27 to 31 ms, before and after `e494adc`. Older than release 3 (`c03c85a` too). 2 January, in full runs on a busy PC: 37 to 51 ms, any boss; alone under 33 in 3 of 3 runs, before and after release 10.
- [x] A frozen Shooter still shot and a frozen Charger still rushed `cd5040f`
- [x] New Run, Daily, Trial and Restart deleted a saved run without asking `49a37fe`
- [x] After Continue the Soul Ash of bosses beaten before was lost `49a37fe`
- [ ] Speed on a weak laptop without a graphics card is not measured, only estimated. Four short fights with the Play Log: `docs/laptop-test.md`.
- [x] A run could be stored twice in the cloud if the answer took longer than 3 s `4a8dd8f`
- [x] The user deployed the Worker with that fix (2027-01-02, code of `4a8dd8f`); the live server answers. Then Wrangler 4 `863f91f`; `npm audit` names `ws`, used only by the local test server, as with version 3.
- [x] The Stormcantor's benchmark no longer stands still: 24 of 24 trials ended in 14 to 22 s, 12 of them in real time (since foes walk around stones, `22dd12a`?)
- [x] The Weaver's fight depended on the art packs: 8 of 16 fights differed, now none `4429407`
- [ ] Thin Blood takes 14% of what the Wanderer wins back, 15% was the aim; left so on purpose. `flashes_build_reduced` ended early once: Godot crashed in the test's thread pool, no longer used `7eddf55`. Runs from before release 4 that were finished later may show incomplete health.
- [ ] Nightmare and floors 7–9 were not measured again after the hero powers (`-BossMatrix`). Floors 1–6 were, in whole bot runs on 2 January 2027: without a death on Normal 85 of 96, on Hard 46 of 96 (table in the design of release 11).
- [ ] Six .NET crashes of short test programs on 22 December, cause unknown, none since: five while they closed (0xc000001d), one on .NET's clean-up thread (20:13). The other December entries in Windows' log are explained: `e494adc`, threads in a test `7eddf55`, objects left at exit `249f36e`, a time limit. See [[03_Pitfalls_And_Invariants]].
- [x] Continue in an open fight could put the hero into stones; now at a door. Its pots are empty, or they would pay twice `a563ce9`

## Open: waits on the user
- [ ] User's first run with release 3 (2026-12-26): **won**, Mummer on Normal, 7:48, 15 rooms, 49 kills; "pretty good". No Play Log (it was off) and the
  master volume was 0 at the end, so sounds and music are still not judged. One more run with log and sound.
  The user: too easy, relics stacked up. Bots (10 seeds, Normal): with 2 relics a floor the Bladesmith needs 18.4 > 18.3 s (Goliath), 22.1 > 20.6 (Weaver),
  48.1 > 34.7 (Sovereign). So floors 1 and 2 are easy because of the sword itself, and relics matter on floor 3. No number changed.
  Whole runs by a bot say the same: 24 of 24 won with a sword, with and without relics, on Hard and Nightmare too.
- [ ] First run with release 4 (2026-12-27): Mummer on **Hard**, lost on floor 3 to a Chaser after 3:29, 9 rooms, 7 hearts lost, 4 won back. The user: "good and normal for game like roguelike", the death was fair. Play Log off, volume 0. Still open: a run on Normal (was "too easy") and one with a sword.
- [ ] Release 2 in play: two runs, then describe one room from memory (the design's test). Is the Shooter on floor 1 too much? Against a hero who never steps aside floors 1 and 2 hurt more than before and floor 3 less (`docs/fight-rooms.md`); if so, a Fly takes its place.
- [ ] When boss 3 appears one frame takes about 31 ms (21 before release 1, limit 33; once 38): a memory cleanup of 10 ms falls into it.
- [ ] An evening of play with release 1, then the first two friends. Which friends, and when is the diploma handed in?
- [ ] With the mouse the Wanderer's bot beats the Goliath in 37.3 s (3 degrees off, 15 fights), just under the planned 38 to 72; arrows, or 8
  degrees off, 46.7 s. No hero numbers were changed. Is it too easy in play?
- [ ] Phase 6 and coins in play: is the kill too long, do the bosses' sounds fit, are 10 coins on floor 1 enough, is the tab understood?
- [ ] Phase 5 by ear and in play: does the music fit, does it disturb after an hour, are heartbeat and dark edge too much?
- [ ] Playtest: boss balance (also the guard on Hard and Nightmare), hero powers, and the 18 hero sounds, by ear.
- [ ] Wave of eight after the hit weight: 2.3% longer in all; the Tithe Warden takes 1.0 more damage (0.8 to 1.8) and the Sundered needs
  1.2 s more (9 trials each). Do they feel weaker? Then light hits get a 20 ms pause back.
- [ ] After phase 3 the wave of eight takes 98.9 s instead of 100.3 s with about the same damage taken, and boss fights are identical in
  100 pairs. Do the Shooter's warning (`08046dd`) and the safe half second (`9b5632b`) feel right? Each can be undone alone.
- [ ] Bladesmith boss fights take 0.28–0.47 of the Wanderer's time, planned was 0.6–1.1. Decide after a playtest.
- [ ] Register the tester account `Netrlx` in the game, and decide whether its runs may be ranked.
- [x] The live Worker is up to date (2027-01-02). Only the user deploys.
- [ ] Fill in `docs/QA_CHECKLIST.md`, and try the build on a PC without Godot and .NET.
- [ ] Endless bosses don't take longer than the first three (the Sovereign 63 s on floor 3, 61 s on floor 6). Is that wanted? Idea against stacked relics: the Toll, a burden that takes one relic away.

## Ideas
- [ ] The Crimson Prior, an optional mini-boss (phase 8 in `reports/Veilbound boss update plan.md`). First settle whether the
  CraftPix licence allows recoloured art. `BalanceSheet.cs` takes a boss's place in `BossCatalog.All` as its floor.
- [ ] More from novels: Space and Time have one relic each since release 5; a hero element is still an idea.
- [ ] A smaller hurtbox for bullets only (about 14×16).
- [ ] Stacked modifiers above Nightmare.

## Done
- [x] First playable loop with the first boss (2026-10-22, `979e74b`)
- [x] Obstacles, bombs, settings, Bladesmith, minimap, save and continue (2026-10-29 `d2d4064`, 2026-11-05 `6b1ac16`)
- [x] Shop, parry, statuses, champions, active items (2026-11-13, `ac87e2b`)
- [x] UI and hit feel (2026-11-26, `af40e7a`)
- [x] Hard, Nightmare, accounts, leaderboard (2026-12-03, `c7e92f4`)
- [x] Runs can be won; Worker and D1 (2026-12-06, `5d416b9`)
- [x] Cloud and SQLite sync with offline fallback (2026-12-14, `519ecc0`)
- [x] Weaver, Sovereign, dash, secret rooms (2026-12-18, `0b3bc42`)
- [x] Windows export and QA checklist (2026-12-18, `05b8c63`)
- [x] Pixel art upgrade, Gothic UI (2026-12-19, `08451f8`, `126e8c4`)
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
- [x] Hit weight: ticks no longer disturb the game, status colours stay, low health for every hero (2026-12-22, `74730b4`, `d232fa5`)
- [x] Hit sounds by weight and material, warnings never drowned, sounds for silent events (2026-12-22, `2a2d46f`, `05f80f5`)
- [x] Pieces for hits, kills, walls and bombs; victims stop and jump (2026-12-22, `68d78e3`, `be055a2`), reviewed (`09895e4`, `b2db4f2`, `57a0325`)
- [x] A floor whose rooms form a ring (about 1 in 4000) had no boss and no way on (2026-12-22, `9b91636`)
- [x] Movement with body: heroes (2026-12-22, `946a4c2`), enemies (`1f112b3`), Shooter warning (`08046dd`), safe room entry (`9b5632b`),
  reviewed twice (2026-12-22, `8ac4f91`, `939d1ae`, `d9cdf2f`; 2026-12-23, `16d5787`)
- [x] Enemies look at the hero; the packs' direction rows were mixed up (2026-12-22, `b30946e`)
- [x] Hero signatures (2026-12-23): Bladesmith `11d6b7c`, Wanderer `168e876`, Pyre Acolyte `692828d`, Vow-Keeper `90108b4`, Mummer `2769c6b`, Stormcantor `0b805ee`,
  Tithe Warden `ef039f4`, Sundered `2e47789`; "the next one counts" `e18adfd`; change of form `c43434f`
- [x] No textures left when the game closes; new sounds had made the old gap visible (2026-12-23, `249f36e`)
- [x] Three suites no longer fail when the PC stutters (2026-12-23, `4c0554d`, `09c1a0e`)
- [x] A death during a restart no longer ends or silences the new run (2026-12-23, `90f983b`)
- [x] Phase 5, music and rooms: bullets (`8af9728`), music (`72492aa`), changing parts (`b878169`), veil (`f0a9b6e`), places (`4ecb852`), last kill (`889b924`),
  hurt and low health (`5b2d2e2`), death (`46ae1bd`), pickups (`34ab3d7`) (2026-12-23)
- [x] The way down is there after returning and takes nobody who stood there (2026-12-23, `68e0d62`); shop prices after Continue (`2608dce`)
- [x] Coins and shops: purse `5af46dc`, sold wares `52d5bc0`, tab `0486200`, sale `40c637b` (2026-12-23)
- [x] Phase 6: sounds of the Goliath `91b778d`, the Weaver `62d3e2a`, the Sovereign `808150f`, bullets `7bbc737`; dust and wall `9709e54`,
  strikes on time `fd2cb38`, dark floor `eee6476`, damage on their bodies `3087659`, `4fcaa9b`, `cc5e7c3`, the kill `c0dbeac` (2026-12-23)
- [x] The item banner is small and closes at any key (2026-12-23, `790f75f`)
- [x] Blade heroes are told how to parry, until their first parry (2026-12-23, `bcc8569`)
- [x] Phase 7: effects prepared at launch `a0d3e91`, "Hit Effects" and "Calm Picture" `0918a6d`, fewer fast flashes `654a982`,
  no long memory cleanups `20c4f6f` `06229e1`,
  window tests `b9fc7b4`, proof `39ca233` (2026-12-23)
