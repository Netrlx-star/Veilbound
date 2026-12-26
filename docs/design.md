# Veilbound design document

This document explains *why* Veilbound's content and progression are built the way they are. The
numbers (every hero's stats, every item's effect, every achievement's condition) live in the
generated [balance sheet](balance.md); the code structure is in [architecture.md](architecture.md);
the evidence behind each decision is in the research report
[Veilbound content expansion plan](../reports/Veilbound%20content%20expansion%20plan.md), whose
sources are linked below where a decision rests on them.

## 1. Pillars

1. **Grow sideways, not upwards.** New content should add *kinds* of play (a new rule, a new
   interaction), not bigger numbers. Players remember items that are a "difference in kind", like
   shots that come back, over "+10 damage" ([Escapist](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/)).
2. **Every unlock teaches.** The condition that unlocks something rehearses how it is played, so
   earning it is also the tutorial for it.
3. **Runs stay comparable.** Nothing earned between runs raises damage, health or speed. A win on
   the leaderboard is a statement about skill, and the Daily Rite is the same run for everyone.
4. **Cheap levers first.** One changed rule per hero, data-driven items, shared systems. A solo
   developer can keep adding content without each addition costing more than the last, and every
   addition is protected by automated tests (Dave Crooks' warning that interacting content gets
   harder to add, via [PC Gamer](https://www.pcgamer.com/au/games/roguelike/as-enter-the-gungeon-celebrates-its-10th-anniversary-its-creators-have-some-choice-words-for-the-modern-roguelike-were-seeing-it-mutate-to-the-version-of-itself-that-popularity-obfuscates/)).

## 2. Heroes: one changed rule each

Reference games build most of their character variety from cheap levers: Brotato's 74 characters
are mostly stat changes plus one rule ([Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)),
Nuclear Throne gives each mutant one active and one passive, and Isaac's The Lost is defined by a
single health rule. Veilbound follows that cost ladder:

| Hero | The changed rule | What it reuses | Unlocked by (what it teaches) |
|---|---|---|---|
| Wanderer | none: ranged tears, the baseline | | start |
| Bladesmith | melee arc that can parry projectiles | | start |
| Pyre Acolyte | tap for embers, hold for a fireball; every hit burns | Fire Wizard art, status system | **Kindling**: kill 20 burning enemies (fire as a tool) |
| Vow-Keeper | one heart that can never grow; protection from Wards that regenerate each room | the Bladesmith's arc | **Unscarred**: clear a floor without being hit (the Vow-Keeper's whole game) |
| Mummer | random attack mode, stats ±20%, two random relics and an active | both existing heroes | **Gatherer**: find 15 different relics (item variety is the Mummer) |
| Stormcantor | shots arc to a second enemy; the dash stuns | Lightning Mage art | **Chain Reaction**: 4 kills in 2 seconds (crowd clearing) |
| Tithe Warden | coins are health: a hit costs 3 coins | the Bladesmith's arc | **Hoarder**: hold 40 coins (valuing coins) |
| The Sundered | each dash swaps a ranged soul form and a melee body form | both attack systems | **Two Souls, One Road**: win with both starting heroes (play both styles) |

Two starting heroes and six to unlock matches the small starting rosters of the reference games
(Nuclear Throne 2, Risk of Rain 2 2 of 20, Brotato 5 of 74). Every condition is shown on the altar
as a locked silhouette with its hint, and can be met in roughly 1 to 6 runs by a player who tries.
Huge counters ("30 stages", "10,000 materials") and undiscoverable secrets are avoided because they
are the patterns players report as frustrating ([RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Challenges),
[Kotaku](https://kotaku.com/the-binding-of-isaac-s-biggest-secret-nearly-broke-the-1756915840)).

**Melee and ranged are balanced by risk, not by raw damage.** The Bladesmith's base damage per
second is about twice the Wanderer's, because it has to stand next to enemies and has a short
reach. The balance benchmark (section 7) measures the result in actual fights.

**Every hero has an element.** Colour, shot or slash shape, hit effect, dash trail, sounds and one power belong together, so a
player can tell who is fighting without reading a name. Before this, five blade heroes shared one cyan slash and one bleed.

| Hero | Element | Power |
|---|---|---|
| Wanderer | starlight, deep blue | **Bright Star**: every 4th attack hits for 1.25x and pierces one foe |
| Bladesmith | steel, silver | **Rupture**: the 3rd hit on a foe bursts for 12 |
| Pyre Acolyte | fire, orange | **Burn**: every hit burns |
| Vow-Keeper | frost, ice blue | **Icebreak**: the 4th hit on a foe deals 13 more and chills other foes close by |
| Mummer | foxfire, turquoise | **Wisp**: every 3rd attack that hits sends out a hunting flame |
| Stormcantor | lightning, cyan | **Grounding**: with no 2nd foe to arc to, the same foe takes 25% more |
| Tithe Warden | coin, jade | **Toll**: every 5th hit throws 3 jade coins at the nearest foes, 6 each |
| The Sundered | spirit and shadow, mist and black | **Reckoning**: both forms mark a foe; at 3 marks a body hit cuts for 12 |

- **Warning colours stay reserved.** Gold means "can be parried", violet "can be popped", red and pink mean danger, so no hero uses
  them. Orange belongs to fire alone. Enemy bullets are drawn above every hero effect. The heroes also differ in greyscale.
- **Hero sounds stay out of the way.** They last at most 0.12 s for an attack, are as loud as the old shot, never rise, and hold no
  clear tone above 1 kHz, where the parry and the gold cue live. A test measures this.
- **Powers count, they never roll dice**, so the same seed gives the same run. Their damage sets off no other power and no on-hit
  relic; a kill still counts as a kill.
- **Strength stayed put.** Median boss fights with the base kit on Normal are within 15% of the times before the powers (15 seeds
  each). The Stormcantor, the slowest hero on every boss, was made 14 to 27% faster on purpose.

## 3. Items: kinds, pools and opt-in drawbacks

**Counts.** 51 relics, 12 active items, 6 trinkets and 5 Omens. Large roguelites ship around 200
items, but the useful lesson is the *mix*: most new items change how attacks behave (pierce, bounce,
split, return, orbit, burst on landing) or add a companion, rather than adding a stat.

**Rarity rises with depth, items never repeat.** Common / Uncommon / Rare odds shift by floor
(70/25/5 on floor 1, 30/45/25 from floor 3), the way Gungeon shifts chest tiers by floor
([Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Chests)). As in Isaac, each room type has its
own pool and an item seen once is removed for the rest of the run
([Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Item_Pool)).

**Every item works for melee.** An item that changes projectiles also changes the Bladesmith's
arc (multishot widens it, range lengthens it, on-hit effects apply to sword hits), because every
hero's hit goes through the same combat pipeline.

**Active items differ by how they recharge**: rooms cleared (1 to 6), time, a cost (coins or half a heart) per use, or a
single use, like Isaac's active slot ([Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Active_items)).
Picking up a new active, trinket or Omen leaves the old one on the floor, so the swap is a choice.

**Drawbacks are opt-in.** Cursed relics (Pact of Hunger, Gambler's Eye, Bargain of Bones, Ember
Covenant, Dark Bargain) sit on a separate blood-red pedestal in secret rooms, beside a free item:
taking power with a price is always the player's decision, like Risk of Rain 2's Lunar items
([Pocket Tactics](https://www.pockettactics.com/risk-of-rain-2/lunar-items)).

**Proc guard.** Effects that deal damage (chain lightning, explosions, thorns) can trigger on-hit
items only to a depth of 2, which prevents infinite loops, the same job Risk of Rain 2's proc
coefficients do ([RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Proc_Coefficient)).

## 4. Synergies: named pairs and three-item sets

Gungeon signals synergies with a named pop-up and highlights partner items in its encyclopedia;
Isaac's transformations change the character's look after 3 items from a set
([Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Synergies), [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Transformations)).
Veilbound has both: **15 named pairs** (for example Caustic Flame, Frozen Hour, Usurer's Blade) and
**4 sets** (Mothkin, Ashbound, Bloodsworn, Ossuary) that activate with any 3 of their items and add
an aura and a visible change. Both are announced by a named banner, listed in the Codex with the
items they need, and recorded in the codex the first time they form. A trinket can be a set member
(Tolling Dusk needs the Cracked Bell), which makes the trinket slot part of build planning.

## 5. Achievements: unlock keys on a horizontal spine

In the reference games almost every achievement unlocks something (each of Isaac's 641 secrets is
also an achievement). Veilbound's **51 achievements** each unlock a hero, an item, a difficulty, a title or
the Trials. Their design follows Lucas Blair's advice
([Blair](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)):

- **Attainable early.** The first ones come from reaching floor 2, dying once, finding a secret
  room or forming a first synergy.
- **Visible, with progress.** Every achievement shows its condition (multi-step ones a progress bar); nothing is
  hidden. The run-end screen shows achievements just earned and the two nearest goals, so even a
  lost run shows progress.
- **Attentional.** Many hint at a strategy: Abstinent (no hearts for 3 floors), Glass Vow (win with
  4 hearts or fewer), Champion's Bane (kill champion enemies).
- **Completion marks** per hero for Normal, Hard and Nightmare wins, shown above the altar; each
  hero's mark unlocks a themed item, as Isaac's per-character marks do.
- **The difficulty ladder** is itself an unlock chain: a Normal win opens Hard, a Hard win opens
  Nightmare, like Slay the Spire's Ascension levels. The first win on any difficulty also opens the Trials: until
  December 2026 they waited for a win on Hard, and a player who had just won once had little new to do.
- **Goals don't run dry.** Eight long goals bring a title (floors 6, 9 and 12, Daily Rites on 3 and 7 different days, all
  Trials, each boss once without losing health, a Hard mark with every hero). When no counter is running, the run-end
  screen suggests the next mark, an open Trial or the next depth, so it is never empty.

## 6. Meta-progression: Soul Ash buys sideways options

Players disagree about permanent power: some feel it hides skill, others with little time enjoy
growing stronger ([discussion](https://scribe.disroot.org/comment/9255518)). Hades answers with
upgrades that each have a mutually exclusive alternative; Gungeon spends its currency on adding
items, modes and characters, never stats ([Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)).
Veilbound takes the Gungeon line because it has a ranked leaderboard.

**Soul Ash** is earned by every run in proportion to performance, not only by wins: 2 per floor,
3 per boss, 10 for a win, ×1.5 on Hard and ×2 on Nightmare, plus 5 per achievement and 15 for each
Trial's first win. It is spent in the **Reliquary**:

- **Vestments**: two alternate starting kits per hero, each trading something away (a bomb, a key,
  coins or the starting active) for an item. Sidegrades, not upgrades.
- **Skins**: palettes earned by Hard and Nightmare completion marks, or bought.
- **Pool curation**: seal up to 5 found items so they never appear, or consecrate a locked item
  to unlock it early. This answers the main complaint about large item pools, that the items you
  want get diluted.

**Trials** are six fixed-modifier runs (one heart and double damage; no shops; no map; no heart
drops; the Bladesmith without a dash; a fire build with its curse). They are never ranked.

**Fairness rules.** The Daily Rite (one seeded run per UTC day: same seed, same hero, Normal, the
full item pool) ignores vestments and seals; Trial and showcase-demo runs never reach a
leaderboard; the server checks Daily Rite seeds, heroes and dates and rejects implausible scores.

## 7. Balance method

Balance is checked four ways:

1. **The balance sheet** (`docs/balance.md`) is generated from the game's own data, so it cannot
   drift from what the game does: base damage per second for each hero, every item's numbers,
   synergy requirements and achievement thresholds.
2. **A benchmark** (`tests/game/test_balance_benchmark.gd`) puts every hero, with its base kit,
   against the same fixed wave of eight enemies from the same seed, three times with the wave
   rotated. A simple bot plays with the real controls: it walks toward the nearest enemy, lines up
   on the shooting axis and attacks (the Pyre Acolyte charges and releases). The test records the
   time to clear the wave and the damage taken, and fails if a hero cannot clear the wave or is
   more than 2.5 times slower than the median. The latest numbers are in
   [test-results.md](test-results.md).
3. **Layout checks**: 40 generated floors must each have a boss room, a treasure room, a shop and
   a secret room, and a key-locked shop must never be the only way to another room.
4. **Boss bots** (`tests/game/test_boss_fights.gd`) fight all three bosses, with and without items (section 8).

The benchmark measures the base kit against one wave on floor 1. It does not measure item builds,
later floors, bosses or player skill, so it is a guard against outliers, not a full balance model.

**Keys and shops.** A shop costs one key, once. Until December 2026 its door was only drawn locked and anyone could
walk in, so keys had no use. How often a run is short of a key was measured on 40 seeds per difficulty, floors 1 to 3,
clearing every ordinary room and picking up every key:

| Shops missed, of 120 | Normal | Hard | Nightmare |
|---|---|---|---|
| Hero with the usual starting key | 4 | 4 | 0 |
| The same, also breaking every pot | 0 | 1 | 0 |
| "No key" vestment | 20 | 15 | 5 |

So a normal hero can open almost every shop, and the "no key" vestments now have a real price. Nightmare drops the most
keys because it has more enemies. A shop on the way to other rooms is never locked: that was so on 164 of 1,200
generated floors, and on 101 of them a hero without a key would have been cut off from the boss.

**What it changed.** The first benchmark run showed the Wanderer, the default hero, clearing the
wave in about 25 seconds and losing about 4 hearts, against the Bladesmith's 10 seconds and 1
heart; a bot that kites with ranged heroes narrowed the damage gap but not the time. The final
balance pass therefore raised the Wanderer from 3.5 damage every 0.40 s to 4.0 every 0.36 s (about
+27% damage per second) and lowered the Bladesmith from 7.0 to 6.5 damage. The Sundered's soul
form and the Mummer's ranged roll are derived from the Wanderer's numbers, so they follow
automatically. After the change the Wanderer clears the same wave in about 17 seconds and loses
about 2.5 hearts, and every hero is within 2 times the fastest. Melee heroes are still faster against this wave, which is intended: they carry the
risk of standing next to enemies and of mistimed parries, which matters most against bosses.

## 8. Bosses: fair, readable, measured

**Every hit is announced.** An attack is data: a warning, then the damage, then a recovery. A checker
(`BossAudit`) steps through every attack at every difficulty tier and refuses one that breaks these rules:

| Rule | Limit | Why |
|---|---|---|
| First warning | at least 0.35 s, 0.40 s up close | people need about 0.3 s to react |
| Aim stops following the hero | at least 0.25 s before the strike | the last step aside always counts |
| Bullet fired from 60 px away | lands at least 0.6 s after its warning starts, at the fastest bullet speed | point-blank shots stay dodgeable |
| Ring gaps and spiral arms | wider than the hero, and never drift faster than the slowest hero walks | no wall of bullets without a way through |
| Signature moves | leave the boss Exposed for at least 1 s | the biggest threat is also the best opening |
| Parryable strikes | flash gold at least 0.2 s before | a parry is a decision, not a guess |

These limits are this project's own design rules, not an industry standard.

**Colour and sound carry meaning.** Gold can be parried, violet can be popped, and each attack family has
its own warning sound.

**Phases cannot be skipped.** Health stops at a phase's threshold until its transition has played, so a
strong build still sees the whole fight.

**Blades and tears have separate routes to the same reward.** A parry fills the Veil Break meter by 35, a
popped orb by 10, and damage dealt while the boss is Exposed fills it too.

**The guard.** The first measurements showed the Bladesmith killing the Goliath in about 9 seconds, and
typical item builds finishing most bosses in under 30. More health alone would have made the Wanderer's
fights drag. So a boss now weakens damage that comes in faster than a steady rate (never below 40% of it), and
drops that guard while it is Exposed or Broken. The openings are where burst damage pays.

**Measured, not guessed.** Bots with the real controls and a 0.25 s reaction time play every boss on Normal.
Median of 5 seeds, base kit, no items:

| Boss | Target (Wanderer) | Wanderer before | Wanderer | Bladesmith | Pyre Acolyte |
|---|---|---|---|---|---|
| Veil Goliath | 45-60 s | 34 s | 50 s | 18 s | 25 s |
| Shadow Weaver | 60-80 s | 71 s | 81 s | 26 s | 26 s |
| Veil Sovereign | 90-120 s | 60 s | 109 s | 49 s | 50 s |

- Base health went from 220 to 330 (Goliath) and from 330 to 480 (Sovereign); the Weaver kept 260.
- The no-dash bot wins every fight too, so nothing on Normal needs the dash.
- Standing still kills the Wanderer and, in most fights, everyone else, so the warnings matter. The exception is the
  Bladesmith, who can stand still against the Weaver (her tears die on the blade, but she doesn't die either) and
  usually against the Goliath.
- The bot's first version forgot a charge lane as soon as its warning ended and walked back into it. That looked
  like an unfair attack until every hit was traced: a bot's failure is a question, not yet an answer.

**A target that was missed.** The plan asked for the Bladesmith to need 0.6 to 1.1 of the Wanderer's time; it
needs about 0.32 to 0.45. The bot never flinches at arm's length, which a person does, and the Bladesmith's
damage is meant to pay for that risk. Closing the gap further is left to playtests.

**All heroes, difficulties and floors.** A second set of 1,680 fights (`docs/boss-measurements.md`) covers the rest.
Median time with the base kit, Normal and Nightmare:

| Boss | Wanderer | Stormcantor | Sundered | Pyre Acolyte | Bladesmith | Vow-Keeper | Tithe Warden |
|---|---|---|---|---|---|---|---|
| Veil Goliath | 50 / 84 s | 69 / 140 s | 33 / 40 s | 25 / 41 s | 18 / 25 s | 18 / 23 s | 19 / 30 s |
| Shadow Weaver | 81 / 133 s | 103 / 179 s | 68 / 97 s | 26 / 49 s | 26 / 33 s | 21 / 32 s | 29 / 40 s |
| Veil Sovereign | 109 / 176 s | 145 / 246 s | 54 / 162 s | 50 / 88 s | 49 / 59 s | 42 / 61 s | 49 / 77 s |

The Mummer is left out: its weapon changes with the seed. These fights are from before the hero powers (section 2). The times on
Normal since then are in `docs/superpowers/specs/2026-12-22-hero-elements-design.md`; Hard and Nightmare were not measured again.

- **The guard lets the same damage a second through on every difficulty.** At first its steady rate grew with all of
  the boss's health, so Hard and Nightmare gave their extra health back to anyone the guard was holding: Nightmare has
  1.75 times the health, but blade fights grew by only about 5 to 20%. Now they grow by about 20 to 60%. Normal fights
  and the Wanderer's and Stormcantor's base-kit fights kept their times. The price is some more danger: against the
  Goliath and the Sovereign the dodging bot died in 17 instead of 9 of 320 Hard fights, and in 24 instead of 17 of 320 on
  Nightmare.
- **The Weaver looked too hard, but the bot was playing her wrong.** At first the Stormcantor lived in 2 of 5 fights on
  Normal, and the Wanderer in 0 of 5 on Nightmare. A trace of every hit showed that most of the damage to heroes who
  shoot came from her flies: the bot only ever shot at the boss, and it crossed lattice threads just as they were
  plucked. A bot that shoots flies and egg sacs first and waits for the pluck lives in 5 of 5 of those fights, so the
  boss was left as she is. It times the pluck better than most people would, so a person will be hit more. Clearing
  the brood takes time: the Wanderer needed 81 s, just over the target. With the Bright Star it is 69 s, on target.
- **Endless bosses don't get longer.** With 2 relics a floor, the Wanderer's Goliath fight takes 40 s on floor 1,
  27 s on floor 4 and 23 s on floor 7 at Normal.
- **Standing still against the Weaver is a dead end for blade heroes, not a trick.** On Normal the three fixed blade
  heroes live, because their blades turn her tears away. But in 5 minutes they take only 8 to 26% of her health, and
  at 66% phase 2 brings the Loom Lattice, which always crosses the hero and can't be blocked. So she was left as she is.

## 9. What changed from the plan

| Plan | Built | Why |
|---|---|---|
| 6 new heroes | 6 new heroes (8 in total) | as planned |
| 58 new items | 74 items in total: 51 relics, 12 actives, 6 trinkets, 5 Omens | the trinket and Omen slots needed enough items to feel like real slots |
| 10 synergies, 4 transformations | 15 named pairs, 4 sets | new pairs were cheap once every hook was data-driven |
| 43 achievements | 51 achievements | 43 as planned; eight long goals followed, because a player who had won had nothing left to aim for. The hardest of the 11 titles owned is worn beside the account name and on the run-end screen |
| A floor always has a shop | fixed in Phase 8 | the generator placed the shop only at a dead end, so small floors with too few dead ends had no shop; the floor-layout test now covers this |
