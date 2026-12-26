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
