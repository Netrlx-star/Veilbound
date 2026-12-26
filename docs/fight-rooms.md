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
