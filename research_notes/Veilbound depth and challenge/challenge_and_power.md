# Challenge and power

Researched on 2026-12-26. The repo was only read; no game run, build or test. Small sums were made with a script outside the repo.

**Labels.** [F] fact stated by the linked source, or read in our code or result files. [P] player opinion. [M] calculated by me. [G] my guess. [S] taken from a search summary, page not opened.
Most pages were read through a tool that summarises them, so numbers come from its summary and not from my own eyes on the page. Game numbers come mostly from fan wikis, not from the developers. Quotes are avoided on purpose.

**The answer in short**
1. The win on 26 December fits our numbers. On Normal nothing an ordinary foe does hurts more on floor 3 than on floor 1, and a blade hero needs the same 2 to 4 hits for nearly everything all run long.
2. Good games let the build win against health, and ask for skill somewhere else: more foes at once, new moves, elites, less healing. Flat health is the weakest lever and here it would hurt the wrong heroes (bare ranged ones).
3. The person who said "too easy" built the game. That is a reason to give veterans a better Hard and a ladder, and **not** yet a reason to harden Normal for strangers.
4. New bug-like find: Hard advertises 1.25x damage, but on floors 1 to 3 every 1-damage hit still deals 1.

## 1. How do foe health and hero power grow in other games, and in ours?

### Takeaway
Gungeon roughly doubles foe health over five floors, Isaac adds a small fixed amount per stage, Risk of Rain 2 grows with time and never stops. Ours grows 31% by floor 3, about half of Gungeon's step (60%). But the count of hits matters more than the percentage, and ours hardly moves.

### Cited findings: curves

| Game | Foe health | Second lever | Source |
|---|---|---|---|
| Enter the Gungeon | x1 / 1.3 / 1.6 / 1.85 / 2.1 by main chamber; Bullet Kin 15 base | bosses cap damage per second | [wiki](https://enterthegungeon.wiki.gg/wiki/Cult_of_the_Gundead) [F] |
| Binding of Isaac: Rebirth | base + stage bonus, full for stages 1 to 4, nothing at 5, then 0.8 of it a stage up to 10. A Dip goes 4 to 9.4 between Basement I and Womb II. Only some foes have the bonus | armour on late bosses | [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Stage_HP) [F] |
| Risk of Rain 2 | +30% of base per foe level, damage +20% per level; level follows time, and x1.15 per stage | never stops | [wiki](https://riskofrain2.wiki.gg/wiki/Difficulty) [F] |
| Hades | Tartarus: Brute 160 health; the elite Brute has the same 160 plus 480 armour. Room budget 30 + 11 per depth; at most floor(2.3 + 0.35 x depth) foes at once, limit 8; three waves share the budget 30/15/55 | budget and elites, not health | [another project's data notes](https://raw.githubusercontent.com/hbombheart1230-dotcom/haneol-heroes/main/docs/research/hades_data.md), second-hand [F] |
| Nuclear Throne | only +5% a loop for normal foes; bosses x(1+0.05 L)(1+0.33 L) | the number of foes: portals count double in a loop, and each loop adds police portals | [wiki](https://nuclear-throne.fandom.com/wiki/Enemies) [S] |
| 20 Minutes Till Dawn | patch notes once lowered health between minutes 10 and 18 for a smoother ramp | more spawns | [patch notes](https://steamdb.info/patchnotes/8961941) [S] |
| Slay the Spire | raises health slowly; power comes from choices | elites, move sets | [essay](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/) (critic's view) |
| **Ours, Normal** | x1 / 1.10 / 1.31 / 1.44 / 1.70 / 1.87 for floors 1 to 6; bosses x1 / 1.22 / 1.58 | count, champions 12 / 13.5 / 18% | `DifficultyScaler.cs` [F], [M] |

- Dead Cells: bosses have fixed stats, normal foes depend on the area's level ([wiki](https://deadcells.wiki.gg/wiki/Enemies)) [F]. I found no reliable factor per tier. Its designer describes a house rule that a fight lasts about two seconds, used to balance all weapons ([Game Developer](https://gamedeveloper.com/business/tuning-i-dead-cells-i-to-appeal-to-players-both-fast-and-slow)) [F].
- A critic's test for a number: it matters only when it changes what you do, for example when a foe falls in one hit instead of two. If foes grow exactly with the weapon, as he says of Conan Chop Chop, stronger weapons feel no better ([Escapist](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/)) [opinion].
- Players of other genres call foes that follow the player's level a treadmill that cancels progress ([Diablo IV forum](https://us.forums.blizzard.com/en/d4/t/level-scaling-isnt-good/4375?page=2), [Remnant II](https://steamcommunity.com/app/1282100/discussions/0/3807282428860286290/?ctp=2)) [P, S]. So a floor curve known in advance is safer than one that looks at the build.

### Cited findings: what our own files say
- **Hits to kill a foe** [M] from the health values and `GetEnemyHpMultiplier`. Powers, crits and statuses are left out, champions too.

| Attack | Floor | Fly | Slime, Shooter | Chaser | Charger | Turret |
|---|---|---|---|---|---|---|
| Bladesmith bare (6.5) | 1 | 2 | 2 | 3 | 3 | 4 |
| | 3 | 2 | 3 | 4 | 4 | 5 |
| Bladesmith + one Veil Tear (8.0) | 1 | 1 | 2 | 2 | 3 | 3 |
| | 3 | 2 | 2 | 3 | 3 | 4 |
| Wanderer bare (4.0) | 1 | 2 | 3 | 4 | 5 | 6 |
| | 3 | 3 | 4 | 5 | 6 | 8 |

- So **one common relic takes back almost the whole health growth of three floors for a blade**. A Bladesmith's third hit also bursts for 12 (`docs/balance.md`), so for that hero nearly every foe on floor 3 dies by the third or fourth hit whatever we do to health [M].
- **Damage taken does not grow on Normal.** `ScaleIntegerDamage` rounds: foe hits of 1 stay 1 up to floor 7 and become 2 on floor 8 [M] (the comment in the code says floor 9). Speed grows 5% a floor, shots 3%, firing pace 2.5% [F].
- **A bot that never dodges**, over the fight rooms of one three-floor run, takes about **4.9 hits as Bladesmith and 23 as Wanderer** ([M] from `docs/fight-rooms.md`: hits per fight times fights per run; no relics, no healing). The Bladesmith has 8 half hearts. A blade hero can nearly walk through the rooms without defending. This is the strongest single number behind "too easy".
- **Bosses barely threaten a bot that dodges.** Sovereign on floor 3, Normal: median damage 0.0 hearts for all eight heroes, with and without relics, and 0.0 to 0.5 on Hard (`docs/boss-measurements.md`, 2026-12-22, 5 fights each, before the hero powers) [F]. The bot reacts in 0.25 s every time, so people will do worse.
- **What relics do to boss time differs by hero** (same table, Normal, Sovereign, bare > 2 relics a floor): Stormcantor 145 > 57 s (-61%), Wanderer 109 > 53 (-52%), Mummer 40 > 26 (-35%), Tithe Warden 49 > 32 (-34%), Bladesmith 49 > 35 (-29%), Vow-Keeper 42 > 36 (-13%), Pyre Acolyte 50 > 46 (-9%), Sundered 54 > 49 (-8%) [M]. The sample is tiny.
- The Mummer starts with 2 relics and 1 active (`docs/balance.md`). The user began the run one floor's worth of relics ahead, with an attack rolled up to 20% up or down [F]. The roll is unknown because the log was off.

### Inferences
- "Relics stacked up" and "foes gain only 31% health" are both true, but raising health is a poor cure alone. At x1.6 on floor 3 a bare Wanderer needs 5 / 6 / 8 / 9 hits instead of 4 / 5 / 6 / 8, a strong blade one more [M]. The Wanderer's floor 3 rooms already take 18.8 s against the blade's 8.9 s, and 53 of 270 were not won inside 60 s.
- A careful step exists. **x1 / 1.20 / 1.44** leaves a bare Bladesmith's floor 3 hit counts exactly as they are, but a blade with +1.5 damage needs 3 instead of 2 for Slime and Shooter and 4 instead of 3 for Charger. It costs the bare Wanderer one more hit on Slime, Shooter, Chaser and Charger [M]. That cost is why it should follow a small help for bare ranged heroes, or not be done.

### Gaps
- No developer document with curves was found for Hades, Dead Cells or Gungeon. The Hades II health per region was not found.
- What the user's run looked like in detail (hits taken, lowest health) is unknown.

## 2. Armour and damage caps: why do players hate or accept them?

### Takeaway
Caps are common, even in loved games, and complaints are about waste and secrecy more than about the boss living longer. Our guard is already gentler and smarter than Gungeon's cap. Its fault is that nobody can see it. Don't tighten it; show it.

### Cited findings
- **Gungeon:** boss cap of 30 / 42 / 60 / 70 / 78 damage a second by chamber, over a 3 second window; one shot can deal at most three times the cap; five weapons and shots over 1,000 damage ignore it; Boss Rush has none. The later update raised all values (from 25 / 35 / 50 / 58 / 65) ([wiki](https://enterthegungeon.wiki.gg/wiki/Bosses)) [F].
- Reactions there: for it, because bosses should not melt and skill should still count; against it, because fast guns waste ammunition and a flat cap makes fights alike. Many just want it higher ([thread](https://steamcommunity.com/app/311690/discussions/0/1743346190274433318)) [P]. Others enjoy breaking it as a trick ([thread](https://steamcommunity.com/app/311690/discussions/0/1843566500522641194)) [P].
- **Isaac:** soft cap a second = health / armour value, over the last 4 seconds, at worst 9% of the damage gets through. Of the many bosses, only the late ones have it, for example Isaac 2,000 health and cap 100, Mother 2,222 and about 25 ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Damage_Scaling)) [F]. So the early game never punishes a lucky build [M: from that list].
- **Risk of Rain 2:** adaptive armour gives 30 armour per 1% of maximum health dealt, at most 400, falling by 40 a second ([wiki](https://riskofrain2.wiki.gg/wiki/Armor)) [F]. 400 armour means 20% of the damage passes [M]. In his last phase Mithrix instead steals the players' items and returns them as he is hurt ([wiki](https://riskofrain2.wiki.gg/wiki/Mithrix)) [F]. The theft, not the armour, is what I found threads against ([list of threads](https://steamcommunity.com/app/632360/discussions/0/3110278728376966726)) [P, S].
- **Dead Cells:** its developers confirmed in patch notes that a boss damage cap exists, while they removed the limit of one item ([patch notes](https://dead-cells.com/patchnotes/14)) [F]. Players could not agree whether it was 5% a hit or a second, and feared for heavy weapons ([thread](https://steamcommunity.com/app/588650/discussions/0/2727382174634432814)) [P]. Good evidence that a hidden cap breeds rumours.
- **Hades** puts the protection on elites as a visible second bar; breaking it stuns them ([search summary](https://hades.fandom.com/wiki/Unblockable)) [S].
- **Ours:** outside openings, damage above a steady rate is weakened, never below 40%; no guard while Exposed (x1.25) or Broken (x1.5); rates 11.0 / 11.3 / 12.7 a second [F: `SpineBoss.cs`, `docs/balance.md`].

### Inferences
- What makes a cap acceptable [G, from the reactions above]: (a) it can be seen, (b) it has an answer the player can carry out, (c) more damage is always at least a little better, (d) it doesn't make one weapon type useless. Ours has b, c and d. It lacks a.
- What our guard does to a build [M]: at 20 steady damage a second about 12.7 pass on floor 3, at 40 it is 16, at 60 it is 24. So doubling damage from 20 to 40 gives a player only a quarter more, unless they strike in openings. A player who isn't told will think relics "do nothing" against bosses, or not notice the reward for timing at all.
- Against *more* cap: the Vow-Keeper and Pyre already get only 9 to 13% from a build. A tighter guard would push the other blades there too.

### Gaps
- No study of damage caps was found; the evidence is forum threads, which attract complaints.

## 3. Ascension and heat: what are the steps?

### Takeaway
Ladders change one readable thing at a time, start with *more* or *harder-hitting*, and keep new moves for the end. Pure health is a minority of the steps. Our Hard changes about eight things at once and one of the advertised ones does not work before floor 4.

### Cited findings

| Ladder | Steps in order | Source |
|---|---|---|
| Slay the Spire (20, stacking) | 1 about 60% more elites; 2 to 4 more damage (foes, elites, bosses); 5 to 6 less healing, start hurt; 7 to 9 more health; 10 a curse; 11 to 16 economy and events; **17 to 19 new move sets**; 20 two final bosses | [wiki](https://slaythespire.wiki.gg/wiki/Ascension) [F] |
| Hades Heat (choose any) | damage +20% x5; healing -25% x4; prices +40% x2; foes +20% x3; **new boss techniques** x3 (later a 4th); health only +15% x2; elite perks; speed +20% x2 at 3 Heat each; fewer choices; region timers | [RPG Site](https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards) [F] |
| Hades II Fear | the same idea: health at most +30%; new: 10/25% of foes come from the next region; slain foes may return; bosses' stronger forms cost most | [fan guide](https://findingdulcinea.com/all-vows-in-hades-2-ultimate-fear-guide/), single weak source [F] |
| Risk of Rain 2 Eclipse (8, stacking) | start at half health; smaller zone; worse falls; foe speed +40%; healing -50%; gold -20%; foe cooldowns -50%; permanent damage. **No step adds foe health or damage** | [wiki](https://riskofrain2.wiki.gg/wiki/Eclipse) [F] |
| Brotato Danger (0 to 5) | 1 new foes only; 2 one elite round; 3 +12% health and damage; 4 three elite rounds, +26%; 5 two bosses, +40% | [wiki](https://brotato.wiki.spellsandguns.com/Dangers) [F] |
| 20 Minutes Till Dawn (15, stacking) | spawns +25%; health +25%; elites +50%; bosses +50%; elites and bosses double damage; speed; one choice less; and at the end bosses attack 80% more often | [wiki](https://20minutestilldawn.wiki.gg/wiki/Darkness) [F] |

- A shorter ladder is the newer taste: Slay the Spire 2 went from 20 to 10 levels. The first game's steps are described as often marginal ([article](https://allthings.how/slay-the-spire-2-ascension-explained-every-level-and-how-it-differs-from-the-original/)) [S].
- Supergiant prices Forced Overtime (speed) at 3 Heat a rank and health at 1 (RPG Site table above) [F]. I read that as: speed is felt far more than health [G].
- **Our Hard and Nightmare:** Hard is x1.35 health, x1.25 damage, x1.15 speed, +8% pace, +8% shot speed, +10% champions, -25% hearts, one ware less [F].
- **The damage of Hard is lost in rounding** [F: `ScaleIntegerDamage`; M]: a base hit of 1 becomes 1.25, 1.34 and 1.44 on floors 1 to 3 and rounds to 1. It turns into 2 on floor 4. Only the 2-damage sweeps go up to 3. The menu promises "1.25x DMG". On Nightmare 1 becomes 2 from floor 1. So the real step from Hard to Nightmare is a doubling, and the step from Normal to Hard is mostly health and speed.

### Inferences
- Hard must be repaired before anyone judges it. A readable rule beats a factor: "On Hard, champions and charged attacks take a whole heart".
- For us a menu of burdens (Heat) fits better than a line of 20: one student, short runs, eight heroes. Six burdens with a test each is the size to aim for [G].
- **Agrees with the earlier report** (`long_term_goals`, Ascension and Heat tables) and adds the order of the steps. Its note that Hades' ranks don't add up to 63 stays open; an additional fourth Extreme Measures rank explains part of it ([search summary](https://goombastomp.com/?p=277901)) [S].

### Gaps
- No statement by Mega Crit on why Ascension has this order was found.

## 4. When do people win first, how long is a run, and what if they win early?

### Takeaway
A first win usually takes many losses: about one run in six in Slay the Spire 2 at the base level, and by players' own accounts 20 to 50 attempts in Hades. A win on an early run is rare elsewhere. Evidence on what it does to people is thin, but it points one way: never having failed lowers the rating.

### Cited findings
- **Slay the Spire 2** (official): 25% of 240 million runs were won, about 16% at level 0 and 17% at level 10; the first game had 9% and 3% ([Mega Crit](https://megacrit.com/news/2026-5-22-neowsletter-issue-22/)) [F]. Its co-creator has said low average win rates are intended ([Destructoid / PC Gamer coverage](https://pcgamer.com/slay-the-spire-designer-discusses-new-characters-and-card-game-inspirations)) [S].
- **Hades:** players name 20 to 30 attempts as usual for the first escape, single cases 39 ([Steam](https://steamcommunity.com/app/1145360/discussions/0/4039232105227494708/)) [P]; other threads say 25 to 60 ([Reddit copy](https://libredd.it/r/HadesTheGame/comments/oq38t4/average_number_of_runs/?sort=confidence)) [P, S]. No official number. Hades also makes the hero stronger between runs; ours does not, so the numbers can't be copied.
- In the same game 81.6% of Steam owners left the first region and 72.0% the second ([Steam](https://steamcommunity.com/stats/1145360/achievements)) [F]. The first boss is a gate for a fifth of the owners, not a formality.
- **The best study found:** Juul let 85 people play a small game online. Average rating: not finished 3.9, finished after losing lives **4.8**, finished without losing any 4.0. The effect just missed the usual limit (p = 0.06). People who said "I made a mistake" rated it 4.9, people who said "too hard" 3.9 (significant). Those who called it too easy missed challenge (36%) or never had to rethink their plan (27%) ([Juul 2009](https://jesperjuul.net/text/fearoffailing/)) [F]. Small, one puzzle-like game, mostly men from a blog.
- **Barely winning** kept players playing most in a large experiment with an educational game, and where difficulty was simply assigned, easy versions motivated most ([CMU](https://hcii.cmu.edu/news/chi-preview-researchers-hcii-believe-difficulty-can-be-overrated-games), [record](https://repository.tudelft.nl/record/uuid:c8957097-737e-4587-9ec8-c42984c48957)) [F]. Tension and difficulty are not the same thing.
- Single voices: one reviewer won a roguelite on the first attempt in 75 minutes and lost any wish to restart ([Backloggd](https://www.backloggd.com/u/Hexxproof/review/515117/)) [P, S; page blocked, game not verified]. Another player lost interest after finally beating Hades ([Push Square](https://www.pushsquare.com/forums/ps5/hades?start=100)) [P, S].
- From the earlier notes (`run_structure.md`, not repeated here): Balatro and Brotato have about 70% winners among owners and are loved; only 61% of Balatro's winners win again one stake higher.

### Inferences
- An early win is not deadly by itself: Balatro and Brotato live from it because the next, harder step is offered at once. What is dangerous is an easy win **with no offer after it** [G].
- Run length: 7:48 is short beside the 20 to 45 minutes in `run_structure.md`. That is good for a demonstration. Short runs also allow more losses per evening: six runs are under an hour.
- **Target for us** [G]: a stranger who knows roguelites wins Normal for the first time in run 4 to 8 (30 to 60 minutes); a stranger who doesn't gets past the first boss within three runs; the developer wins Normal most times and Hard about one time in three. Nobody can check this without the two friends.
- The developer has fought these bosses for weeks. Tuning Normal so that *he* finds it hard would very likely shut strangers out.

### Gaps
- No data set links "won on run N" to "kept playing". Only the opinions above.

## 5. Blade against ranged

### Takeaway
Other games pay the melee hero for the risk of standing close, or limit the safety of shooting. Ours pays the blade several times over (about twice the damage, more health, parry, shots destroyed by the sword) and then sends foes that hardly punish standing close.

### Cited findings
- Dead Cells first gave bows endless arrows, and players stayed far away until everything was dead. Ammunition that comes back from the dead foe fixed it, bows were then too weak against bosses, and a second change was needed ([Game Developer](https://gamedeveloper.com/design/how-watching-people-play-i-dead-cells-i-incorrectly-influenced-its-designers)) [F]. Lesson: change one side, then measure rooms **and** bosses.
- Risk of Rain 2: the melee Mercenary and the ranged Railgunner share 110 health and 12 damage, but the Mercenary has 20 armour and the Railgunner none ([wiki](https://riskofrain2.wiki.gg/wiki/Mercenary)) [F]. 20 armour is 17% less damage [M]. One compensation, not four.
- A Supergiant developer is reported as saying first clears were even across weapons in the first Hades, measured with anonymous data ([PC Gamer](https://www.pcgamer.com/a-journey-through-early-access-helped-make-hades-a-masterpiece)) [S]. No figures.
- **Ours:** Bladesmith 21.7 base damage a second and 4 hearts, Wanderer 11.1 and 3 hearts. Goliath 18.4 against 50.0 s, Sovereign 48.7 against 109.4 s [F: `docs/`].

### Inferences
- The measure to balance is *hits taken per run* next to *time per fight*. Today the blade wins both: 4.9 against 23 hits, half the time.
- The weak spot is foe design. Slime, Fly and Chaser come to the blade and die on arrival. The Grave Guard (release 5) is the right foe, and this makes it more urgent than I read in the old plan.
- **Contradicts one point of the earlier plan:** "foes' health last" was right, but the Bladesmith band ("at least half the Wanderer's time against the Goliath") measures only time. Add hits taken.

### Gaps
- Aim skill changes the ranged numbers a lot (mouse 37.3 s, arrows 46.7 s on the Goliath). No human data for either.

## 6. Adaptive difficulty

### Takeaway
Hidden adaptation is wrong here (same seed, same run; ranked Daily) and its evidence is weak. The useful parts are the *rhythm* idea and an open, chosen offer.

### Cited findings
- Left 4 Dead's director estimates each player's stress, builds up threats until a peak, holds it 3 to 5 seconds, then keeps threats minimal for 30 to 45 seconds or until the team has moved on. Reason given: constant fighting tires, long quiet bores ([Booth, Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)) [F, read by me].
- For: in a 30-person test weaker players' enjoyment rose from 5.8 to 8 of 10 with adaptation ([Colwell and Glavin](https://arxiv.org/pdf/1806.04471)) [S]. Against, or neutral: with 40 players most preferred to choose difficulty themselves, and the experience was not notably different ([Smeddinck et al. 2016](https://research.tue.nl/en/publications/how-to-present-game-difficulty-choices-exploring-the-impact-on-pl/)) [S]. One author warns that players may lose a true sense of challenge ([Denisova](https://openaccess.city.ac.uk/id/eprint/21352/1/Adaptation%20in%20Digital%20Games.pdf)) [S].
- Hades' God Mode is open and optional: 20% less damage, 2% more for each death, up to 80%; foes stay the same so that people still learn the patterns ([Inverse](https://inverse.com/gaming/hades-god-mode-interview)) [F].

### Inferences
- **Confirms the earlier report's "no".** New: build the rhythm into the *seeded plan*. Our floors have 3.75 to 4.5 fights; order them light, medium, light, heavy before the boss instead of any order.
- An open offer respects both rules: a burden after an easy win, a candle after repeated deaths.

### Gaps
- Nothing found on adaptive difficulty in a roguelite.

## 7. What makes a win feel earned?

### Takeaway
Failing by one's own fault, understanding it, seeing the boss's whole fight, and a visible close call. A strong build should shorten the fight, not hide it.

### Cited findings
- Own mistake beats bad luck or "too hard" (Juul, section 4) [F]. Dead Cells' designer names the same rule: players should understand why they failed ([Game Developer](https://gamedeveloper.com/business/tuning-i-dead-cells-i-to-appeal-to-players-both-fast-and-slow)) [F].
- Close wins motivate (Lomas, section 4) [F].
- Supergiant changed boss *content* for harder play: Megaera's sisters join, Theseus gets new moves and armour ([GameGrin](https://www.gamegrin.com/articles/better-on-hard-hades)) [S]. In early access it also moved boss health both ways within one week: Hydra up, Theseus, the Minotaur and the final boss down ([patch notes](https://supergiantgames.com/blog/hades-big-bad-update-patch-notes)) [F]. Even they did not hit it at the first try.
- Mega Crit removed a finished boss in 2026 for being too complex ([Mega Crit](https://megacrit.com/news/2026-5-22-neowsletter-issue-22/)) [F].

### Inferences
- With a 26 s fight and four phases the Mummer sees the Sovereign for roughly 8 s in each of the first three phases, about two or three attacks [M]. The signature may never appear, because moves come from a shuffled bag. **Show the signature first in each phase** and even a fast kill has met the boss.

### Gaps
- No research on "earned" wins in roguelites was found.

## 8. Concrete designs

All numbers are starting values [G] unless marked. "Seeds" means that the same seed gives another run, so `ContentVersion` must rise. Put all seed-breaking steps into **one** release.

### Order I recommend
1. Repair Hard. 2. The user plays Hard with the log on. 3. Two strangers play Normal **unchanged**. 4. Only then the changes to Normal, one at a time.

### A. Hard keeps its word (small, first)
- In `DifficultyScaler`, replace the rounded factor on floors 1 to 3 by a rule: on Hard a hit of 1 stays 1, but **champions and announced attacks (Charger's rush, Turret's shot)** deal 2. Nightmare stays at 2 for all.
- Until built, the menu text must not say 1.25x damage for floors 1 to 3.
- Test: damage table for each source, floors 1 to 4, three modes. Check that no Hard fight hurts the Vow-Keeper (Wards) more than others.

### B. The threat sheet (small, before any tuning)
- One page from the existing benches: per hero and floor *hits taken*, *seconds*, *hits to kill*, and for bosses *time with 0 / 2 / 3 relics a floor*, plus *attacks seen per phase*.
- Bands to argue about: rooms of one run cost a careless blade 8 to 12 hits (now 4.9) and a careless ranged hero 15 to 20 (now 23). A build shortens the Sovereign by at most 45% (Wanderer now -52, Stormcantor -61) and at least 15% (Pyre now -9).

### C. Floor 3 foes learn one new move (large, seeds) - the main idea
Slay the Spire's steps 17 to 19 and Hades' Extreme Measures, but on Normal's last floor, as the answer to a finished build. Same foe, same first warning, one more question:

| Foe | From floor 3 | Warning | Answer on foot |
|---|---|---|---|
| Slime | second, shorter hop after landing | 0.35 s squash | step sideways, hit after the second |
| Fly | circles once at 90 px before it dives | 0.4 s | blade: strike the dive; ranged: easy shot while it circles |
| Shooter | two shots 0.25 s apart, the second at the new place | the present one | keep walking or change direction |
| Chaser | two Chasers come from two sides | visible way | don't stand still |
| Charger | after missing, one more rush at 70% length | 0.45 s | wait for the second, then punish 1.1 s |
| Turret | every third shot is a fan of three with 40 degree gaps | 0.6 s eye glow | stand in the gap |

- Start with **Slime, Charger and Shooter**. Floor 1 stays as it is, floor 2 gets none. Nightmare uses them from floor 2.
- Risk: the Shooter already causes most of the ranged bot's hits (36 of 41 on floor 1, 108 of 142 on floor 2, `docs/fight-rooms.md`). If floor 3 hits for the Wanderer rise by more than 15%, drop the Shooter's.

### D. One marked champion fight a floor (medium, seeds)
- From floor 2 one fight has a red door sign and one certain champion of a kind that fits the group. It pays 6 coins and a better chance of a rare relic at the next treasure (+10 points). The player can see it before entering and may leave it if the map allows.
- Why: "more elites" is step 1 in Slay the Spire and early in Brotato, always with a reward. It lets a strong build show off by choice.
- Risk: more rewards mean more power. Keep it to coins if the threat sheet shows bosses falling faster.

### E. Late arrivals (medium to large, seeds)
- Hades spreads its budget over waves, Nuclear Throne adds portals after a share of kills. For us: in two of the six groups of floor 3, two foes rise from marked tombs 1.0 s after half of the first foes are dead. Places and kinds come from the plan. A tomb never moves to another place because of the hero, or the seed would lose its meaning; if the hero stands within 120 px it waits until they step away.
- **Against the earlier report**, which rejected second waves as risky for everything that waits for the last foe. New from the code: `Room.SpawnEnemies` sets `EnemiesRemaining` from the plan's count, and the room is won only at zero. If late foes are counted from the start, doors, coins, music and slow motion need no second path [G, not tried]. The old warning still holds for poison clouds and a save inside a fight.
- Only after C. If C is enough, don't build E.

### F. The guard you can see (small)
- While the guard is stiff the boss health bar gets a grey steel edge and hits make the existing dull sound; in an opening it turns gold. One hint, once: "Its guard is up. Strike when it is open." No number changes.
- Test: the picture follows `GuardFactor < 1`; fights stay identical with and without it.

### G. Signature first (small; changes boss fights for a seed)
- Each phase begins with its signature, then the shuffled bag as now. Check the first attack after a phase change against `BossAudit` and against a hero who stands close: the Goliath's leap warns 1.45 s, the lattice 1.9 s, both fine on paper.
- Expect fights to change by a few seconds, because signatures open the boss. Measure all heroes; if blades get more than 10% faster, drop it.

### H. Foe health x1 / 1.20 / 1.44 (small, seeds not affected in layout, but fights change)
- Now x1 / 1.10 / 1.31. Effect in section 1: nothing for a bare blade on floor 3, one more hit for an improved one, but also one more for a bare Wanderer.
- **Do it last, or not at all,** together with +0.5 damage for the bare ranged heroes only if B shows they suffer. No boss gets more health: the Stormcantor's bare Sovereign is already 145 s.

### I. Burdens (medium; no seeds for runs without burdens)
Opens after the first win on Normal. Choose any; each shows one line in the menu and one icon in the run. No server write rule changes, so **these runs are unranked** until the user deploys.

| Burden | Ranks | Weight |
|---|---|---|
| Restless Dead: more foes a fight | +1 / +2 | 1 each |
| Crowned: champions more often | +15 / +30 points | 1 each |
| Dry Chalice: healing | -50% / none except Rally | 1 / 2 |
| Second Lesson: the floor 3 moves already on floor 1 (needs C) | 1 | 2 |
| Quick Blood: foe speed | +15% | 3 |
| One Hand: treasure offers one relic (needs release 4) | 1 | 1 |

- Reward: a mark per hero at total weight 3 and 6, a title at 10 with all heroes. No Soul Ash per step, or people grind the cheapest one.
- This replaces "stacked modifiers above Nightmare" in the roadmap. Hard and Nightmare stay.

### J. The next offer after a win, and the close call (small)
- End screen after a win: one button "Again, harder" with the next open step (Hard, then a burden). Balatro's 61% shows many stop there.
- One line of pride with real data: "Lowest: half a heart, room 11", "Sovereign: 26 s, 3 openings used". The Play Log's events already carry hits and health.
- After three deaths on the same floor: an open offer "Take a candle?", one Ward a floor, unranked, off by default.

### K. Blade upkeep (small experiment, only after the log)
- If two people as well as the bots show the gap: Bladesmith delay 0.30 to 0.34 s (21.7 to 19.1 damage a second [M]), nothing else. **Not** the parry and not the shot-cutting, which are the fun.
- Better first: the Grave Guard from release 5, because it asks the blade a question instead of taking something away.

### What not to do
- Foe health or guard that reads the player's relics: it cancels what the player found, and it is hidden.
- A tighter guard on Normal.
- Nerfing relics because of one run. Repentance's removal of game-breaking combinations met resistance ([Game Rant](https://gamerant.com/binding-isaac-repentances-nerfs-make-sense-now/)) [S, page gone]. Our relics barely change floors 1 and 2 at all.
- Hardening floor 1 for strangers.

## 9. Against the earlier report

| Earlier | Now |
|---|---|
| No hidden adaptive difficulty | Confirmed |
| Heroes' numbers before foes' health | Confirmed, with hit counts as the reason |
| Limit "bosses at most 10% faster" for the choice of two relics | Too narrow alone: floors 1 and 2 are easy without relics. Judge room hits too |
| Second waves rejected | Worth a second look, but after new moves |
| Three bosses are enough, forms are cheaper | Confirmed by Hades' Extreme Measures and Spire's steps 17 to 19; "signature first" is cheaper still |
| Grave Guard in release 5 | Should come earlier, it answers the blade's ease |
| Win secured at boss 3 | Not touched here |

## 10. Weakest points of these notes
- One human run, no log. Bots dodge perfectly at bosses and never in rooms: neither is a person.
- The large boss table is from 22 December, before the hero powers; its Mummer row mixes rolls.
- Wikis are fan work; Hades II's list comes from one weak guide; Hades' data come second-hand.
- Failed games are missing. Everything here comes from hits.
- I did not test any design. Section 8 is a proposal to measure, not a result.
