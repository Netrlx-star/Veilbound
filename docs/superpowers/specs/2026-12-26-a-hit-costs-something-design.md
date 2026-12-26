# Release 4: a hit costs something

From the report `reports/Veilbound depth and challenge.md`, chapter "Release 4". Approved by the user on 26 December 2026: Normal gets harder for sword heroes and
only a little for the others, and the game remembers every run on this PC. Seeds stay as they are (dungeon version 2).

## Why
The user won their first logged run without trouble. The bots show the same: a Bladesmith loses 5 half hearts (HH) in a whole run and wins all of them back, because every hit on
every foe pays half a heart and a struck Chaser flies out of reach. Hard's "1.25× damage" is rounded away on floors 1 to 3.

## 1. Measure and remember
- `tests/bench_whole_runs.gd`: a bot plays whole runs with real health.
- `RunTally` counts health lost and won back at the one place where it changes (`PlayerStats.CurrentHealth`), so lost and won always explain the health that is left.
  It is saved with the run.
- `RunHistory` stores each finished run in the local database, per profile, also for guests (migration 4: `RunHistory`, `RunRelics`). Nothing is sent. A showcase stores nothing.
  A run that is given up isn't stored. The list and a delete button come with release 6.
- Play Log: healing with its source, health left after a fight, how often the mouse or the keys aimed, the Mummer's roll.
- `--seed=N` starts every plain run with that seed; it is stored, but never ranked.
- Left out: damage by relic. Damage passes one place (`BaseEnemy.TakeHit`), but it doesn't know which relic sent it.

## 2. Steady foes and earned Rally
- Chaser: knockback has no effect. Slime: 40% of it (30% planned, changed after measuring), Shooter: a tear every 2.1 s instead of 1.8 s (added after measuring), and its wind-up lasts 0.35 s instead of 0.25 s. All others as before. The picture still jolts and dust flies at the feet, the hit sounds
  duller, the killing blow still throws the body.
- Rally: half a heart costs 3 swings or 2 shots that hit. A fully charged fireball pays at once. One attack counts once, however many foes it hits. Echoes, shards and companions
  don't count. The window stays 2.5 s, a new hit on the hero starts the count again, any healing takes its share out of Rally.
- Counted in sixths, so the Sundered can mix: swing 2, shot 3, full fireball 6. Bloodsworn: a swing is 3. Bloodletter: each bleed counts as one more swing.
- The next gold half heart fills up on the HUD.
- **Numbers to reach** (Normal, seeds 37 to 60, against today's game on the same seeds): Bladesmith loses 7 to 10 HH and at least 2 of them stay lost; Wanderer at most 20% more than today; every
  hero wins at least 18 of 24; a Wanderer bot that sidesteps wins 24 of 24. At most three rounds of numbers.

## 3. Hard keeps its word
- From floor 1 on Hard an announced attack (Charger's rush, Turret's orb, Slime's leap) costs a whole heart. Touch and plain tears cost half a heart on floors 1 to 3, a whole one from floor 4.
  Never less than today.
- On Hard and Nightmare a hit of a whole heart takes 2 Wards or 6 coins. One Ward left still stops the whole hit.
- Stop: Wanderer under 16 of 24 on Hard: the orb goes back to half a heart. Vow-Keeper under 14 of 24: the Ward rule goes. **It went:** 4 of 24, so one Ward stops any hit again; the coins stay.

## 4. Say what is true
- The boss bar has a steel edge while the guard is up and a white one in openings; one hint, once.
- Hourglass of Time says "slow". Winter's Hymn works alone: the first hit chills for 1 s, the third freezes, then the foe can't be frozen by it for 4 s.
- Banners stay as long as their text needs.

## 5. "Again, harder"
After a won Normal run the end screen offers the next difficulty, if it is unlocked, and says how close it was ("Lowest: one heart, floor 3"). Never for the Daily Rite, a Trial or a showcase.

## Order
One commit each: bot, run history, log and seed option, steady foes and Rally, Hard's damage, Wards and coins, guard edge, item texts, banners, "Again, harder", Stormcantor benchmark.
Then review, full tests, export.
