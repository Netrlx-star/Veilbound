# What the bosses' other faces cost a hero

Measured on 31 December 2026 with bots, on the same seeds with the other faces and without them. The bots don't know what to be afraid of, so
the numbers compare two versions of the game; they don't say how hard it is for people.

## Single fights
Base kit, Normal, floor 1 or 2; 5 fights each for 8 heroes, with dashes and without: 80 fights with each face.

| Boss | Bot | Length against the known face | Hearts lost: known, other face | Deaths |
|---|---|---|---|---|
| Moulted Weaver | dodges and dashes | 1.06x | 0.18, 0.29 | 0, 0 |
| Moulted Weaver | never dashes | 1.08x | 0.15, 0.30 | 0, 0 |
| Quenched Goliath | dodges and dashes | 1.02x | 0.63, 0.63 | 0, 1 |
| Quenched Goliath | never dashes | 1.04x | 0.91, 0.73 | 0, 0 |

One hero stands out: the Sundered with dashes needs 1.43 times as long for the Quenched Goliath (30 seeds). The reason is the bot. It changes the hero's form
only when it dashes out of danger. The Quenched Goliath fires fewer tears to dodge, so it holds the slower weapon more often. When it swaps by itself, as a player does, it
needs 22.9 s instead of 21.8 s.

## Single fights on Hard
Measured on 2 January 2027 for the BOSSES window, which offers every fight on Hard: all five bosses, base kit, 5 fights each for 8 heroes, with dashes and
without: 400 fights. Measured only, nothing was changed after it. "Won" is of 40.

| Boss | Won: with dashes, without | Median length | Hearts lost |
|---|---|---|---|
| Veil Goliath | 38, 40 | 31 s, 34 s | 0.80, 1.11 |
| Quenched Goliath | 37, 38 | 31 s, 32 s | 1.05, 1.51 |
| Shadow Weaver | 40, 40 | 38 s, 37 s | 0.30, 0.26 |
| Moulted Weaver | 40, 40 | 42 s, 43 s | 0.35, 0.39 |
| Veil Sovereign | 40, 39 | 73 s, 71 s | 0.20, 0.71 |

The Goliath's two faces cost most, as on Normal. Five of the eight lost fights are the Vow-Keeper's, all against the Goliath. The length depends on the hero more than on the
boss: the Wanderer and the Stormcantor need about 100 s for the Weaver and 140 s for the Sovereign, a Bladesmith 31 and 57 s. So best times are kept for each hero.

## Whole runs
24 seeds for each hero, floors 1 to 3. "Won" is a run without a death. "Attacks only" is the bot that never steps aside in rooms and takes every relic; "careful" steps aside.

| Hero | Attacks only, Normal: known, other face | Careful, Normal | Attacks only, Hard |
|---|---|---|---|
| Wanderer | 23, 23 | 24, 24 | 16, 15 |
| Bladesmith | 24, 24 | 24, 24 | 22, 22 |
| Vow-Keeper | 23, 23 | 24, 24 | 9, 8 |
| Tithe Warden | 20, 21 | 24, 24 | 1, 1 |
| **Together** | **90, 91 of 96** | **96, 96** | **48, 46** |

The limit was 5 wins fewer for a hero and 8 fewer together on Normal.

## Frame times
Window of 1280 x 720 on a Radeon RX 6800 without a frame limit. The longest single frame, with the limit at 33 ms:

| Moment | Quenched Goliath | Moulted Weaver |
|---|---|---|
| The boss appears (known faces: 28 and 17 ms) | 18 ms | 16 ms |
| Slab or skin, warning to end | 10 ms | 3 ms |
| Landing that shatters stones, or the skin broken | 4 ms | 2 to 12 ms |
| The kill | 7 to 11 ms | 10 ms |

The first boss kill after the program starts takes 26 to 36 ms, for the known Goliath too. Most of it is one call, not drawing.
