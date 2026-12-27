# Release 5: a new foe, a real choice

From the report `reports/Veilbound depth and challenge.md`, chapters 2 and 3, checked against the code on 27 December 2026. Approved by the user on 27 December 2026; changes come after the talk with the supervisor in January 2027. Built differently: the Guard's arc reaches 40° to each side, not 50°, because the slowest heroes couldn't leave 50° with a step to the side.
It changes every seed once (dungeon version 3).

## Why
- No ordinary foe has an announced blow at close range, so a sword never has to step back (user, 2026-12-26: "too easy").
- "We got many relics and the damage really got stacked up." Flat bonuses do that: +1.5 damage is 19% for the Vow-Keeper and 63% for the Stormcantor.
- A treasure room asks nothing: there is one relic and you take it.

## What the simulation says
Damage at the last boss, 1.00 = no relics; everything unlocked / new profile. A crude model of open damage, not a fight. "New" is a player who always takes damage from the choice.

| | Today | New | Change |
|---|---|---|---|
| Wanderer | 1.66 / 2.25 | 1.50 / 1.81 | -10% / -20% |
| Bladesmith | 1.45 / 1.71 | 1.43 / 1.64 | -1% / -4% |
| Vow-Keeper | 1.61 / 1.91 | 1.68 / 1.99 | +4% / +4% |
| Tithe Warden | 1.67 / 2.04 | 1.68 / 1.99 | 0% / -2% |
| Sundered (soul form) | 1.74 / 2.40 | 1.50 / 1.81 | -14% / -25% |
| **Stormcantor** | 2.04 / 3.10 | 1.51 / 1.87 | **-26% / -40%** |

The report had only looked at the first two heroes. The Stormcantor is already the weakest on Normal (bot: 14 of 24), so shares alone would hurt them most; section 1 pays it back.
The Pyre Acolyte and the Mummer aren't in the model; the bots measure them.

## 1. Damage as a share
| Relic | Today | New |
|---|---|---|
| Veil Tear | +1.5 | +20% |
| Hollowed Heart | +2, one heart less | +35%, one heart less |
| Heavy Reliquary | +1, shots fly 10% slower | +25%, shots fly 10% slower |
| Ghost Needle, Death Scythe | +0.8, +1 | +12% each |
| Solar Core, Viper Fang, Wraithglass Lens | +0.8, +0.5, +0.3 | +5% each |
| Gilded Edge | +0.1 a step, at most +2 (+3 with Usurer's Blade) | +1.5% a step, at most +30% (+45%) |
| Quickening Shard | 0.10 s off | 20% less time between attacks |
| Prism Storm (pair) | 0.03 s off, one more shot | 8% less time, one more shot |
| Twin Prism | 2 full shots, +0.5 | 2 shots of 70%; blade 30 degrees wider, +15% |
| Trinity Core | 3 full shots, 0.04 s off | 3 shots of 55%; blade 60 degrees wider, +20% |
| both (always Prism Storm) | 5 full shots | 5 shots of 40%; blade +35% |

- Damage shares add up, time shares multiply. The order of picking never matters.
- The share per shot is applied where the tears are made, never to the hero's damage: familiars and the Bloodbound Dagger keep theirs. A blade's bonus goes to the swing and its Blade Echo.
  The charged fireball stays one shot and gets the blade's bonus (Trinity Core did nothing for it until now).
- Hero numbers that pay it back, first tries: Stormcantor 2.4 → 2.8 damage; the Sundered's soul form 85% → 91% of the Wanderer's. The bots decide.
- The cards show the shares. Old saves are rebuilt from the relic ids, so they get the new numbers.

## 2. Fewer hearts
An ordinary foe drops a heart in 30% of cases when a heart would be of use (today 45%), otherwise 10% (30%). At most two in a room; the limit counts per room, also after leaving it.
"Of use" includes the Vow-Keeper's Wards and the Tithe Warden's coins. Hard and Nightmare keep their factors. Coins, bombs and keys keep their chances. Bosses and champions stay as they are.

## 3. The Grave Guard
It asks: are you standing too close?

| | Value |
|---|---|
| Health, speed | **40** (planned 32: the Bladesmith with one damage relic would kill it before its first blow), 65 px/s. Can't be pushed, a hit doesn't stop its blow |
| Blow | from 84 px: plants its feet, warns **0.65 s**, the aim is fixed for the last **0.35 s**. It hits when the hero's centre is within 50 degrees of the aim and 100 px |
| Damage | half a heart, a whole one on Hard (announced) |
| Rest | 0.9 s, takes 1.5 times the damage |
| Where | in place of one Chaser in `hunt`, `press`, `sentry`, `stampede`, `siege`: about three in a run. **Never two in a room**, also not among the foes that harder modes add. None on floor 1, except on Nightmare |

- With an aim fixed only 0.25 s before, a hero in a corner couldn't get out on foot. With 0.35 s all can, except a Mummer who rolled a very slow body, in a corner at the edge of its reach.
- A sword without range relics has to step back 3 to 16 px. With Ghost Needle it may strike from outside: a fair reward.
- The cone lies on the floor in the orange-red of the boss marks and fills. No gold, gold means parry. It goes away when the Guard dies or freezes; frozen, it starts its warning again.
- The blow goes over stones, like the hero's blade, or there would be a place that is safe for ever.
- Our own picture, a bell-shaped helmet and a spade; own sounds for warning and blow; two own lines on the end screen (touch, blow).
- **Charger from floor 3 on:** after a rush that never touched the hero it may rush once more, with its full 0.45 s warning and at most 0.98 s long, but only if the hero is more than 60 px
  away in its row or column. Then, or if not, it is dazed for 1.1 s.

## 4. One of two
- A treasure room shows **two items of the same role**: attack (raises or adds damage) or the rest. Take one and the other crumbles. Boss, shop and secret room keep one.
- Every relic and active gets a fixed role in the catalog; `ContentValidator` fails when one is missing.
- The pedestals stand 90 px left and right of the centre and 60 px above the middle line: the straight way from any door touches neither, so nobody takes one by accident.
- The second item is drawn when the floor is made, after all first items, from its own stream (`second`, floor, cell). Both leave the pool. If a role has run out, the room shows one item.
- The save gets a second list; an old save shows its one item. Rite Candle rerolls both and keeps the role. Omen of Plenty gives one, showcases keep their planned single items.

## 5. Two relics that change how you play
- **The Second Hand** (Time, Rare): every 4th attack happens again 0.9 s later from where you stood, at 60%. The echo counts as no attack: no Rally, no hero power, no other relic, and a
  copied blade returns no shots and breaks no boss's guard. It is gone when you leave the room. *Pair with Hourglass of Time: every 3rd attack.*
- **Folded Veil** (Space, Uncommon): a shot that hits the outer wall goes on from the opposite wall, once, at 70% and with its full range again (with only what is left of its range it would
  hardly ever arrive). For a blade, the Blade Echo does it. After the fold it pays no Rally and no hero power. *Pair with Rubber Core: it folds first, then bounces, and keeps 100%.*
- Neither rolls dice. They are the first test of the user's idea of Time and Space.

## Not in this release
Impatient Rosary (eight effects, one for each hero), Black Thread and new champion rules. Each is one more unproven number, and we couldn't tell what helped. New relics always change the
seeds, so these would wait for a version 4, if there is one.

## Known limit
The server isn't touched, so somebody who still plays the old exe shares the Daily board. In the game, a Daily of version 2 that waits offline is not sent any more, and the local Daily rank
counts only its own version.

## Numbers to reach
Bots on seeds 37 to 60 against release 4, one item per treasure room (the first; a second series takes the one with more damage). First the bot learns to step out of the Guard's cone 0.3 s
after the warning starts. At most two rounds of numbers for each part.

| | Release 4 | Aim | Stop |
|---|---|---|---|
| Bladesmith on Normal, half hearts lost | 10.0 | 10 to 14 | under 9 |
| of these from the Guard | | at least one in five | less: 46 health |
| Bladesmith that sidesteps, blows of the Guard | | at most 1 in a run | more: the warning lasts 0.75 s |
| Wanderer on Normal, half hearts lost | 21.9 | at most 24 | above: no Guard in `hunt` |
| Any hero on Normal, runs won | 14 to 24 of 24 | at least 18 | fewer than in release 4 |
| Sovereign with all relics | | at most 10% faster or 15% slower | outside: other shares |

## Order
One commit each; nothing is exported before the last.
1. Room offers into their own file. Nothing visible changes, the fingerprint is still version 2's.
2. Shares and hero numbers.
3. Hearts; here the dungeon version goes to 3, because drops are content. The later content commits each write the new fingerprint.
4. Grave Guard. 5. Second rush. 6. The second item. 7. The Second Hand. 8. Folded Veil.

Then review, full tests, export. **If it isn't whole on 3 January, release 4 stays the build.** Smallest whole version 3: steps 1 to 4 and 7. If the first step isn't green in one sitting, one of two is left out.
