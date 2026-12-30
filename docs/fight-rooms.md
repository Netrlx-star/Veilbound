# What a fight room does to a hero

Measured by `tests/bench_fight_rooms.gd`: a simple player with the real controls wins every fight of seeds 1 to 60 on Normal, without
relics. It aims badly and never dodges, so the numbers compare two versions of the rooms; they don't say how hard the game is for people.
"Not won" are fights that weren't over after 60 seconds, mostly because hero and foe stood on two sides of a stone.

## Before release 2 (five layouts, random foes)

| Hero | Floor | Fights | Foes | Hits taken | Seconds (median) | Not won |
| --- | --- | --- | --- | --- | --- | --- |
| Wanderer (ranged) | 1 | 220 | 2.88 | 0.08 ± 0.05 | 9.4 | 36 |
| Wanderer (ranged) | 2 | 221 | 3.39 | 0.64 ± 0.11 | 12.6 | 31 |
| Wanderer (ranged) | 3 | 256 | 4.47 | 5.06 ± 0.84 | 18.9 | 64 |
| Bladesmith (blade) | 1 | 220 | 2.88 | 0.01 ± 0.01 | 6.7 | 0 |
| Bladesmith (blade) | 2 | 221 | 3.39 | 0.49 ± 0.09 | 7.9 | 2 |
| Bladesmith (blade) | 3 | 256 | 4.47 | 0.63 ± 0.11 | 8.9 | 3 |

## After release 2 (18 layouts, 18 groups, foes that walk around stones)

The same 60 seeds.

| Hero | Floor | Fights | Foes | Hits taken | Seconds (median) | Not won |
| --- | --- | --- | --- | --- | --- | --- |
| Wanderer (ranged) | 1 | 225 | 2.89 | 0.47 ± 0.12 | 9.3 | 0 |
| Wanderer (ranged) | 2 | 241 | 3.51 | 1.55 ± 0.30 | 11.4 | 3 |
| Wanderer (ranged) | 3 | 270 | 4.51 | 3.33 ± 0.49 | 18.8 | 53 |
| Bladesmith (blade) | 1 | 225 | 2.89 | 0.12 ± 0.04 | 6.8 | 0 |
| Bladesmith (blade) | 2 | 241 | 3.51 | 0.41 ± 0.07 | 7.1 | 0 |
| Bladesmith (blade) | 3 | 270 | 4.51 | 0.63 ± 0.09 | 8.9 | 2 |

One fight of each floor added up: 5.35 hits instead of 5.78 for the Wanderer, 1.16 instead of 1.13 for the Bladesmith. **The design's goal
of 20% on each floor is not met:** for the Wanderer floors 1 and 2 hurt more and floor 3 hurts less. Split by cause (`BENCH_SPLIT=1`,
25 seeds), 36 of its 41 hits on floor 1 and 108 of 142 on floor 2 are Shooters' tears. Floor 1 had no Shooter before, and this
player never steps aside. If people struggle too, `watcher` and `cover` get a Fly in place of the Shooter.

| Group | Wanderer | Bladesmith |
| --- | --- | --- |
| `watcher` (floor 1) | 1.21 | 0.29 |
| `volley` (floor 2) | 3.47 | 0.71 |
| `siege` (floor 3) | 1.86 | 0.23 |
| `gauntlet` (floor 3, the hardest) | 6.42 | 1.26 |

Pots: a fight's pots hold 0.88 (floor 1) to 0.99 things (floor 3) on average; it was 1.12. In return every hero can break them now, not only
blades and bombs.

## Release 8: what the Bell and the dark way cost (2026-12-30)

The same fight twice, as it is and with the added danger, compared pair by pair (`BENCH_LIST=1`, `BENCH_CHAMPIONS=1` or `BENCH_DARK=1`). Seeds 1 to 52
for the Wanderer (1 to 78 on floor 3), 1 to 90 for the others. Only pairs won within 60 seconds count. A hit of the Tithe Warden is 3 coins.
The limits, written down before: a champion of the Bell more hits than none, a dark floor at least 25% more, both beyond chance.

| Hero | Danger | Floor | Pairs | Hits as it is | With it | More | Difference |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Wanderer | one champion | 1 | 192 | 0.42 | 0.59 | 42% | 0.18 ± 0.09 |
| Wanderer | one champion | 2 | 207 | 1.43 | 1.83 | 28% | 0.41 ± 0.19 |
| Bladesmith | one champion | 1 | 354 | 0.37 | 0.63 | 71% | 0.26 ± 0.07 |
| Bladesmith | one champion | 2 | 366 | 1.23 | 1.53 | 25% | 0.31 ± 0.08 |
| Vow-Keeper | one champion | 1 | 354 | 0.52 | 0.65 | 26% | 0.13 ± 0.05 |
| Vow-Keeper | one champion | 2 | 365 | 1.27 | 1.34 | 6% | 0.07 ± 0.06 |
| Tithe Warden | one champion | 1 | 354 | 0.57 | 0.67 | 16% | 0.09 ± 0.06 |
| Tithe Warden | one champion | 2 | 365 | 1.21 | 1.39 | 15% | 0.18 ± 0.08 |
| Wanderer | dark floor | 2 | 206 | 1.42 | 2.20 | 55% | 0.79 ± 0.19 |
| Wanderer | dark floor | 3 | 249 | 3.20 | 4.04 | 26% | 0.84 ± 0.30 |
| Bladesmith | dark floor | 2 | 366 | 1.23 | 1.66 | 35% | 0.43 ± 0.09 |
| Bladesmith | dark floor | 3 | 391 | 1.54 | 1.96 | 27% | 0.41 ± 0.09 |
| Vow-Keeper | dark floor | 2 | 366 | 1.27 | 1.65 | 30% | 0.39 ± 0.08 |
| Vow-Keeper | dark floor | 3 | 391 | 1.61 | 2.05 | 27% | 0.44 ± 0.09 |
| Tithe Warden | dark floor | 2 | 366 | 1.20 | 1.69 | 40% | 0.48 ± 0.10 |
| Tithe Warden | dark floor | 3 | 389 | 1.77 | 2.22 | 26% | 0.45 ± 0.11 |

On floor 3 the added foe is close to the limit for everyone. For the Wanderer 93 of 342 pairs are missing, because the bot didn't finish one of the
two fights; with every fight counted, finished or not, seeds 1 to 52 say 22% more. For the Vow-Keeper the Bell is nearly free on floor 2, as the design expected.

Whole runs on Normal without the dash, 24 seeds each (`tests/bench_whole_runs.gd`), with the first of the two relics taken:

| Hero | Unbeaten: no dark floor | floor 2 dark | floors 2 and 3 dark | Last boss, seconds | floor 2 dark | both dark |
| --- | --- | --- | --- | --- | --- | --- |
| Wanderer | 23 | 21 | 21 | 72.8 | 69.3 | 70.5 |
| Bladesmith | 24 | 24 | 24 | 33.0 | 32.8 | 32.3 |
| Vow-Keeper | 23 | 23 | 22 | 32.5 | 31.8 | 31.8 |
| Tithe Warden | 20 | 18 | 16 | 38.0 | 38.5 | 38.3 |

The last boss falls 5% sooner at most (limit 10%), so the relics can stay relics.

## Whole runs on Hard (2026-12-30)

`tests/bench_whole_runs.gd`, 24 seeds, both ways down light, no dash. This bot never steps aside in rooms, so it takes every rush and every marked blow.
The three versions have different seeds from release 5 on, so a difference of three or four runs can be chance.

| Hero | Unbeaten: before release 5 | before release 8 | now | now, stepping aside |
| --- | --- | --- | --- | --- |
| Wanderer | 16 | 15 | 16 | |
| Bladesmith | | | 22 | |
| Pyre Acolyte | | | 8 | 20 |
| Vow-Keeper | 11 | 5 | 8 | 21 |
| Mummer | | | 14 | |
| Stormcantor | | | 15 | |
| Tithe Warden | 5 | 1 | 3 | 21 |
| Sundered | | | 14 | |

- **Release 8 costs nothing on Hard** as long as nobody takes its risks: 16, 8 and 3 runs instead of 15, 5 and 1.
- **Release 5 made Hard harder:** the Wanderer loses 40 instead of 32 half hearts a run. Most deaths come from a Charger's rush and a Grave Guard's blow, both announced.
- **Stepping aside is what Hard asks for.** The three weakest heroes go from 19 to 62 of 72 runs with it, so no number was changed. The dark way was not measured on Hard.
