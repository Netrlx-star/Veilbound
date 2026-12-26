# Make every hit cost something

*Written on 26 December 2026 at commit `cd0377d`. For this report nothing was built or changed in the project, and no new web search was made. It joins eight research notes, two checks, three follow-up studies and two draft plans.*

## Summary on one page

**Your run was most likely too easy because foes hardly reach a sword hero, and what they take comes back at once. Relics made the run faster. They did not make it safe.** A bot with a sword that never dodges in rooms won 24 of 24 whole runs on Normal, with relics and without them. It also won 24 of 24 on Hard and on Nightmare. On Normal it lost about 5 half hearts in a run and won all of them back [M].

So the plan does not start with fewer relics or tougher foes. It starts with foes that a sword can't simply push away, and with lost health that has to be earned back. Then come a new foe, a real choice of relics, a memory of your runs, and new ways to play your heroes.

| Release | What you will notice | Do the seeds change? | When |
|---|---|---|---|
| **4. A hit costs something** | Chasers keep coming, lost health must be earned back, Hard is really harder | no | before 4 January |
| **5. A new foe, a real choice** | The Grave Guard, one relic of two, the first Time and Space relics | **yes, once** | by 3 January if it is whole, otherwise in January |
| **6. The run is remembered** | A list of your past runs, an end page about your build, four burdens you choose yourself | no | January and February |
| **7. Your hero, another way** | Second ways to play the Bladesmith, the Wanderer and the Sundered | no | March, if exam work is on time |
| **8. Strange rooms (optional)** | An event room on each floor, a dark stair | yes, once more | only if 7 is skipped or finished early |

New content stops on 2 April. After that come only repairs, tests and practice for the defence.

**If only three things get built:** steady foes with earned healing (4.2), the Grave Guard (5.2), and the list of past runs (6.1).

**Three honest limits**

1. No single change that was tested made the sword bot lose on Normal. Normal will feel riskier, but it will not become deadly. Hard and the burdens must carry the real challenge.
2. All this rests on one won run by you and on bots. Nobody else has played. Bots can show that a hit costs more than before. They can't show that the game is more fun.
3. The Grave Guard, the new relic numbers and the burdens have never run in the game. Their numbers are first tries.

**What I need from you first:** may Normal get harder for sword heroes, may the game store your runs on this PC, and may all seeds change once more? All twelve decisions are near the end.

**How to read the marks**

| Mark | Meaning |
|---|---|
| **[F]** | Fact: read in our code or files, or on the linked page |
| **[M]** | Measured with bots, or calculated. True for the model, perhaps not for people |
| **[O]** | Opinion of a player, a critic or a developer |
| **[G]** | Guess, to be settled by a test |

A few words used often: a **seed** is the number from which a run's rooms, foes and items are made. **Rally** is our rule that you can win back lost health by hitting quickly. The **whole-run bot** plays complete runs, walks to the nearest foe and attacks. It never dodges in rooms and dodges well against bosses.

## Why it was too easy: safety, not relics

### What happened in your run

The log was off, but the seed could be recovered from the game's other files: `3921348585692978648` [M]. One candidate among about 3.7 billion fits all rooms you walked through, and the items fit too.

| | The Bladesmith | Your Mummer |
|---|---|---|
| Damage per swing | 6.5 | 5.85, then 6.35 with one relic |
| Health | 4 hearts | **5 hearts, then 6** |
| Time between swings | 0.30 s | 0.314 s |

You had a sword and the largest health bar the Mummer can roll. **Of your nine items only one raised the damage number all the time, by 8.5%** [M]. A second, Last Vigil, adds 30%, but only at one heart or less. The Mummer's own wisp added about 57% from the first room on. Two relics did nothing for you at all: Winter's Hymn needs a slowed foe, and you had nothing that slows. Shroud of Ash came after the last boss.

What felt like stacked damage was probably many sources at once: wisp, poison, ghosts, thorns and returned shots all show numbers [G]. So you were right that something piled up. It was the number of effects more than the size of them.

How much health you lost in total is not recorded anywhere. We only know that you were hit on every floor and lost at least one half heart to each boss [F].

### What the bots add

| Whole runs, Normal, all relics [M] | Bladesmith | Wanderer |
|---|---|---|
| Runs without dying | 24 of 24 | 33 of 36 |
| Half hearts lost in a run | 5.2 | 16.2 |
| Won back by Rally | all of it | 86% |

**Foes don't reach the sword.** Each swing throws foes back about 57 pixels, and a Chaser walks only 18 pixels before the next swing [M]. In 372 fights the sword bot was hurt by these foes:

| Cause | Hits on the Bladesmith | Foes of that kind met |
|---|---|---|
| Shooter's tear | 62 | 204 |
| Charger's rush | 55 | 197 |
| Turret's orb | 11 | 119 |
| Slime's leap | 2 | 292 |
| Fly | 1 | 366 |
| Chaser | 0 | 192 |

**What foes take comes back.** One swing returns one half heart, and it returns one for each foe it hits [F]. On top of that, about 14 hearts drop in a run [M]. Either one alone is enough to keep the sword safe.

**Relics matter at the last boss.** With the relics a seed really offers, the Sovereign falls in 32 seconds instead of 48 for the Bladesmith, and in 50 instead of 102 for the Wanderer [M]. The numbers you knew (48.1 > 34.7) came from two random relics a floor. Both are right, but they are different tests. The first two bosses hardly change for a sword.

**Hard doesn't keep its promise.** The menu says 1.25 times the damage. On floors 1 to 3 this is rounded away, so a normal hit still costs one half heart [F].

### Which cures failed in the test

| Change on Normal [M] | Bladesmith, 24 runs | Wanderer, 12 runs |
|---|---|---|
| Today | 24 won, 5.3 lost | 11 won, 15.4 lost |
| Foe health x1.3 / 1.6 / 2, boss health up too | 24 won, 7.4 lost | 9 won, 26.8 lost |
| Stronger hits on floors 2 and 3 | 24 won, 8.2 lost | **6 won**, 25.2 lost |
| Half as many foes again | 24 won, 8.5 lost (hearts doubled) | 7 won, 30.3 lost |
| Push of the sword nearly removed | 24 won, **11.8 lost** | not tried |

"Won" means runs without dying, "lost" means half hearts per run. This was an earlier and smaller test, so the row "Today" differs a little from the table above. **Every blunt change hurts the ranged hero and spares the sword.** That is why "more health" and "more foes" are not in this plan.

### How weak this evidence is

- One human run, by the person who built the game, with a lucky health roll. By itself it fits a true win rate anywhere from 2% to 100% [M].
- 24 of 24 means "at least about 88%", not "always". Differences of two or three runs between two rows are luck.
- The room bot shoots in four directions and never steps aside. With a mouse, ranged heroes should do better than the table says.
- The Pyre Acolyte and the Tithe Warden are missing from all whole-run numbers. The bot can't hold a charge and doesn't count lost coins.
- A new player starts as the **Wanderer**, not with your sword [F]. For a friend, Normal may already be hard.

The last point is important. In a large study of an educational game, the easiest version motivated players most when the difficulty was simply given to them. When they chose it themselves, medium motivated most ([TU Delft](https://repository.tudelft.nl/record/uuid:c8957097-737e-4587-9ec8-c42984c48957)) [F]. So Normal should not be tuned until *you* find it hard. The strong steps belong to things a player chooses.

## Chapter 1: Make a hit cost something

**Main point: hold two foes to the ground and make Rally cost three swings. This was tested. It costs the sword 8.2 half hearts instead of 5.2, and the Wanderer 18.2 instead of 16.2** [M].

Other games tie the push to the foe as well. In Isaac it is divided by the foe's weight ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Hidden_Attributes)) [F]. In Hades, foes with armour can't be pushed until a visible bar is gone ([wiki](https://hades.fandom.com/wiki/Unblockable), search summary only) [F]. The lesson is to *show* which foe stands firm.

An earned win-back is common too. In Dead Cells a hit returns 12% of its damage, and at most 20% of what was lost ([wiki](https://deadcells.wiki.gg/wiki/Mechanics)) [F]. That is about five hits. Ours needs one.

### Design: steady foes and earned Rally

| Part | Today | New | Why |
|---|---|---|---|
| Chaser, resistance to being pushed | 0 | **1.0** (can't be pushed) | below about 0.5 a sword notices nothing [M] |
| Slime, resistance | 0 | **0.7** | its leap hit twice in 292 meetings [M] |
| Slime, warning before the leap | 0.25 s | **0.35 s** | today it is the shortest warning in the game [F] |
| Charger, Fly, Shooter, champions | 0 | **0** | a Charger that can't be slowed doubled the Wanderer's losses to rushes and gave the sword nothing [M] |
| Rally | every hit on every foe pays | **3 swings or 2 shots that hit pay one half heart** | one count per attack, however many foes it hits |
| Rally, time to win back | 2.5 s | 2.5 s | unchanged |

The test covered the two foes and the first three points below. The longer Slime warning, the firm picture and the other special cases were not tested.

Details of the Rally rule:
- Only the hero's own attacks count. Echoes, shards and companions don't.
- A new hit on the hero starts the count again.
- A heart you pick up closes its share, so the same health isn't healed twice.
- A fully charged fireball pays at once [G].
- For the Sundered, a swing counts one third and a shot one half.
- With the Bloodsworn set it takes 2 swings, and the time stays 4 s.
- The Trial "Bloodtide" has no hearts and heals only by Rally [F], so this rule makes it clearly harder. Play it once, and give it the 2-swing rule if it is too much [G].
- The relic pair Bloodletter wins health back on its own path today [F]. It must follow the same rule.

**Keep the sword fun.** A Chaser that stands firm must not look like a miss. Its body stays, but its *picture* jolts back 4 to 6 pixels and returns. Dust rises at its feet, and the hit sounds duller. Flash and pieces stay. A killing blow still throws the body. The gold half heart on the screen fills in three or two steps.

**Two spare levers, not used at first** [G]. If the sword loses fewer than 7 half hearts on new seeds, a Charger's rush deals a whole heart from floor 2. If the Wanderer loses too much, the Shooter waits 2.1 s between shots instead of 1.8. One draft plan wanted both at once. I hold them back because they were never tested, and because two changes in one test can't be told apart.

### Design: Hard keeps its word

- On Hard, **announced attacks** deal at least a whole heart from floor 1: the Charger's rush, the Turret's orb, the Slime's leap and later the Grave Guard. On floors 1 to 3 a touch and a plain tear still cost half a heart; from floor 4 on they cost a whole one, as today [F]. A Crimson champion must not get weaker than today.
- The menu says exactly that instead of "1.25x damage".
- **Wards and coins.** Today one Ward or 3 coins stop a hit of any size [F]. On Hard and Nightmare a hit of a whole heart takes 2 Wards or 6 coins. One Ward left still stops the whole hit. Without this rule, the Vow-Keeper and the Tithe Warden would hardly notice the new Hard.

This repairs Hard, but it won't be enough for a good sword player. On Nightmare every hit already costs a whole heart, and the sword bot still won every run [M].

### Design: show the boss's guard

Bosses weaken fast damage outside their openings. Nothing on screen says so [F]. In Dead Cells, players argue about a limit they can't see ([thread](https://steamcommunity.com/app/588650/discussions/0/2727382174634432814)) [O].

- While the guard is up, the boss's health bar gets a grey steel edge. In an opening the edge turns bright white. It must not turn gold, because gold already means "parry now".
- One hint, shown once: "Its guard is up. Strike in the openings."
- No number changes. Don't make the guard tighter: a sword is already at its limit without a single relic [M].

## Chapter 2: Foes that ask a sword a question

**Main point: no ordinary foe has an announced blow at close range. One foe who does is worth more than any health number.**

The lead designer of Hyper Light Drifter says that ordinary foes shouldn't be clever alone, and that fights are puzzles of mixed foes. He cut a foe that deflected shots and parried, because nobody could handle it beside even simple foes ([Game Developer](https://gamedeveloper.com/design/how-i-hyper-light-drifter-i-balances-difficulty-with-fairness)) [F]. For the same reason our new foe has **no shield**. A shield would hurt ranged heroes most.

### Design: the Grave Guard

It asks: *are you standing too close?* All numbers are first tries [G].

| | Value | Reason |
|---|---|---|
| Health | 32 | three Bladesmith hits deal 31.5 in 0.6 s [M]. With 20, as once planned, it would die before it strikes |
| Speed | 65 | a little faster than a Chaser |
| Pushing | not possible; a hit doesn't stop its blow | otherwise a sword holds it off |
| Attack | within 84 px it plants its feet and warns for **0.65 s**. The aim is fixed for the last 0.25 s. The cone is 90 px long and 50 degrees wide to each side | from sword distance, stepping back 35 px takes about 0.18 s, plus 0.3 s to react. Right beside it, about 60 px take 0.32 s, so nearly the whole warning is used up [M, on paper]. If the test fails there, the warning becomes 0.75 s |
| Damage | half a heart on Normal, a whole heart on Hard | |
| Rest | 0.9 s, and it takes 1.5 times the damage | your reward for stepping out |
| Parry | not in the first version | ordinary foes have no parry code yet [F] |

- **For a blade:** step back, then punish.
- **For a ranged hero:** a slow wall that pushes you out of your corner. It blocks nothing.
- **Where:** it takes one Chaser's place in `hunt` and `press` on floor 2, and in `sentry`, `stampede` and `siege` on floor 3. That gives about 3 to 4 Guards in a run [M]. Never two in a room, so the foes that harder modes add to a group must never be Guards. Floor 1 has none on Normal and Hard, so a new player meets it later. Nightmare uses the groups of the next floor [F], so there it stands on floor 1 already.
- **Look:** our own drawn picture, like the new Fly and Turret. A bell-shaped helmet and a spade, so nobody takes it for the Bladesmith. No art pack and no licence question.

One draft plan wanted eight groups of foes per floor instead of six. I leave that for later. Replacing one Chaser keeps the fights comparable with today, so we can see what the Guard alone does.

### Small changes to the old foes

| Foe | New rule | Limit |
|---|---|---|
| Charger, floor 3 | after a *miss* it turns once and rushes again, 70% as far, with its full 0.45 s warning. Then it is dazed for 1.1 s (today 0.9 s after hitting a wall, 0.45 s after hitting nothing) | must be avoidable on foot |
| Zephyr champion | after being hit, one side step of 60 px with a 0.45 s mark, once in 3 s | not on Turrets |
| Plague champion | leaves a small pool every 3 s while alive | at most two pools, as today |
| Crimson champion | when an ally dies, it attacks next, with its full warning | |
| Volatile champion | as today | |

Path of Exile replaced bundled champion rules with single, clearly named ones, partly because the bundles were hard to understand ([forum](https://www.pathofexile.com/forum/view-thread/3322245)) [F]. So each champion gets one rule and shows its name.

**Hearts.** Ordinary foes drop a heart in 30% of cases when you are hurt (45% today) and 10% at full health (30% today). At most two fall per room. The chance for coins stays as it is, because our purse is fixed by an earlier decision. In a test, half as many hearts did no clear harm to either hero [M]. This is no cure by itself. It stops every later foe from paying for itself.

### Later foes and boss forms, in order

| Idea | Rule | Why later |
|---|---|---|
| **Thread Binder** | 14 health, keeps 220 px away. A visible thread to one ally, who takes half damage. Walk through the thread to cut it for 3 s | first in line if you want a second foe |
| **Quenched Goliath** | his landings raise stone blocks instead of embers. He throws them, and his next leap shatters them. The blocks are cover for both sides | the first boss form, from floor 4. Large. It must stand in `BossCatalog`, or `BossAudit` never checks it |
| Husk Bomber, Censer Lobber, Crypt Nest | a foe that bursts among its own, a thrower, a breeder | one new foe done well comes first |

A boss form is cheaper than a new boss, but not cheap. Hades needed changes to its bosses over several updates ([patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)) [F]. Your bosses are the strong part of the game. They can wait.

## Chapter 3: Relics that ask for a decision

**Main point: damage must become a share before you may choose between two relics. Otherwise the choice makes the game easier.**

### Why flat numbers run away

- Twin Prism gives the Wanderer a second full shot. That is up to 2.25 times the damage from one Uncommon relic. For a blade it adds almost nothing [M].
- Quickening Shard takes 0.10 s off for everybody. That is 50% more swings for the Bladesmith and 38% more shots for the Wanderer [M].
- **A new profile is stronger than yours.** Its small pool of relics is full of plain damage. The simulated damage value for the Wanderer at boss 3 is 2.25 on a new profile and 1.66 with everything unlocked (1.00 means a hero without relics) [M]. That is what a friend plays.

Isaac solves this with a curve: each plain damage bonus adds less than the one before ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Damage)) [F]. Astral Ascent removed most of about 40 weak upgrades, wrote about 250 new ones, and then had to raise foe health ([developer updates](https://astral-ascent.backerkit.com/hosted_preorders/project_updates?page=7)) [F]. The order here avoids that second step.

### Design: damage as a share

| Relic | Today | New, first try [G] |
|---|---|---|
| Veil Tear | +1.5 damage | +20% |
| Heavy Reliquary | +1, 10% slower | +25%, 10% slower |
| Ghost Needle, Death Scythe | +0.8, +1 | +12% each |
| Solar Core, Viper Fang, Wraithglass Lens | +0.8, +0.5, +0.3 | +5% each |
| Quickening Shard | -0.10 s | 20% less time between attacks |
| Twin Prism | 2 full shots | 2 shots at 70%. Blades: 30 degrees wider and +15% |
| Trinity Core | 3 full shots | 3 shots at 55%. Blades: 60 degrees wider and +20% |

The simulation used 65% and 50% for the last two and 15% for the Quickening Shard. It lowered the Wanderer from 1.66 to 1.36. I start a little higher because he is the weaker hero, so the real values will be higher too. The simulation should run again with these numbers before anything is built.

This does not make rooms harder. With 20% less damage the sword bot was hit about as often as before [M]. It is for the last boss, and it makes room for the choice.

**Repairs in the same family** (these don't change seeds and can go into release 4):
- **Winter's Hymn** brings its own weak slow: the first hit chills for 1 s, the third freezes, then the foe is immune for 4 s. It was an empty reward in your run.
- **Hourglass of Time** says "Freeze", but it only slows [F]. The text changes, not the item. A real freeze would make the game easier.

### Design: one relic of two

- A treasure room shows two relics **of the same role**: two for attack, or two of the rest. Take one and the other crumbles. Boss, shop and secret rooms keep one.
- Why the same role? With "one attack, one other", a player who wants damage gets an attack relic every time. The simulated value for the Wanderer rises to 2.86. With the same role it is 1.81, and with the simulation's lower shares 1.43 [M].
- Pairs or sets then appear in 41% of runs for a player who looks for them, and in 32% for one who only takes damage. Today it is 30% [M].

This is for *choice*. It would hardly have made your run harder.

### Design: four relics that change how you play

| Relic | Rule | What it asks |
|---|---|---|
| **The Second Hand** (Time, Rare) | every 4th attack happens again 0.9 s later, from where you stood, at 60% | where will you be a second from now? |
| **Folded Veil** (Space, Uncommon) | a shot that hits the outer wall comes back in on the opposite side, once, at 70%. For blades, the ghost blade of the Blade Echo does this | which angle? |
| **Impatient Rosary** (Uncommon) | the hero power comes sooner but smaller, with its own line for each hero | the same relic, eight effects |
| **Black Thread** (Uncommon) | the first foe you hit is bound: +40% to it, -20% to others. When it dies, the thread jumps to the next foe you hit. Bosses: +10% | which foe first? |

One relic with a different effect for each hero has worked before, for example Isaac's Birthright. Its page also shows how uneven the effects can be ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Birthright)) [F]. So every line needs its own test:

| Hero | Power today | With the Rosary [G] |
|---|---|---|
| Wanderer | every 4th attack, x1.25, pierces one foe | every 3rd, pierces two |
| Bladesmith | 3rd hit bursts for 12 | 2nd hit for 9 |
| Pyre Acolyte | fireball after 0.8 s, x3 | after 0.6 s, x2.5 |
| Vow-Keeper | 4th hit for 13 | 3rd for 10 |
| Mummer | every 3rd hit, 10 (or 30%) | every 2nd, 7 (or 20%) |
| Stormcantor | arc to one foe | arc to two foes for 35% each |
| Tithe Warden | every 5th hit, 3 coins of 6 damage | every 4th, 3 coins of 5 |
| Sundered | 3 marks for 12 | 2 marks for 9 |

Three new pairs come with them, because new relics without partners make pairs rarer: Folded Veil with Rubber Core, Second Hand with Hourglass, Black Thread with Executioner's Brand. None of the four relics rolls dice, and none can set off other relics.

The earlier report's Rosary ("one count less") would have done nothing for two heroes. Its relic `long_memory` would have done nothing for five of eight [F]. The first is rebuilt here, the second is dropped.

## Chapter 4: Heroes and elements, a second way to play

**Main point: change what the attack button asks of you, not how strong it is. Test Time and Space cheaply before building a ninth hero.**

Rogue Legacy 2 gave each class its own weapon, because the classes of the first game shared one sword. Its designer calls the balancing a huge challenge that needed constant feedback from players ([Nintendo interview](https://nintendo.com/whatsnew/indie-world-interview-rogue-legacy-2-game-designer-teddy-lee-talks-about-the-newly-available-heir)) [F]. The makers of Dead Cells say that a weapon must be played differently, not only deal different damage ([Game Developer](https://www.gamedeveloper.com/design/designing-each-of-the-50-weapons-in-i-dead-cells-i-to-feel-distinctive)) [F].

Our heroes look and sound different. But all powers except the Sundered's count normal attacks and go off by themselves [F]. Most heroes ask the same of you: hold the button and walk.

### Design: Paths

A **Path** is a second way to play a hero. You choose it beside the vestment. The normal hero stays as he is.

| Path | Rule [G] | What becomes the skill |
|---|---|---|
| **Bladesmith: Anvil** | a tap is a weak slash (0.7x). Hold 0.6 s and let go: a wide cut for 3x that ruptures a bleeding foe at once. You walk at 75% while holding. **Only the release returns shots** | the right moment |
| **Wanderer: Hanging Stars** (Space) | tears stop after 180 px and hang, at most 6, for 2.5 s. Stop firing for 0.25 s and they all fly back to you: 0.6x on the way out, 0.6x back | where you stand |
| **Sundered: Left Behind** (Time) | when you change form, the other form stays behind for 3 s. It repeats your next 3 attacks at 40% | where you left from |

Anvil answers something from your own run. Today every plain swing returns shots without any timing [F]. 30 of your 80 returned shots fell in the last 55 seconds [F]. Hanging Stars gives the first hero a new player sees a decision of his own.

Rules for all Paths: the Daily, the Trials and the show stations use the normal hero. Runs with a Path are not ranked at first. A release within 0.15 s of the full charge may give +15% with its own sound, but missing it costs nothing.

Ideas for the other five heroes are in the research notes (Backdraft, Oath of Return, Two Masks, Lightning Rod, Usury). Build them only if the first three are liked.

### Time and Space: what works and what to avoid

- **Rewind only the hero, never the world.** An early version of a League of Legends hero turned the whole game back. A developer remembers it as fun in tests and really bad for the game ([PC Gamer](https://pcgamer.com/what-does-it-take-to-build-a-league-of-legends-champion/4)) [F]. Isaac's Glowing Hourglass needed a limit on its uses ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Glowing_Hourglass)) [F].
- **Slow both the warning and the blow, or neither.** Otherwise players learn a false rhythm [G]. Today our Slow changes only a foe's walking speed, not its timers or shots [F].
- **An echo fits this game best.** It needs no slow motion and no random number.
- Colours and signs, drawn in code like the other elements: a dull bone for Time, dark ink with a pale rim for Space. Gold, violet, red and pink stay reserved for warnings.

**A Time hero as number nine?** Decide after you have played the Second Hand and Left Behind. A sketch: ranged, 3 hearts. Every 5th attack that hits is repeated after 1 s from where it was fired. Once in a room he steps back to where he was up to 3 s ago.

There is one technical hurdle. The Daily picks its hero by the *number* of heroes, in the game and on the server [F]. A ninth hero would change nearly every day's hero. If the game keeps a fixed list of the eight Daily heroes, the Daily may work without a server change [G, not tried]. But the server refuses every run of a hero it doesn't know [F]. So his runs would stay on this PC until you deploy, and that deploy must also keep the Daily at eight heroes.

## Chapter 5: Floors, events and secrets

**Main point: new rooms should sell danger or trade something. They must not hand out more relics.**

How quickly is today's game used up? A simple model with 4.2 fights a floor and even draws gives this [M]:

| Things never seen before | Run 1 | Run 3 | Run 5 | Run 10 | Run 30 |
|---|---|---|---|---|---|
| Groups of foes | 12.6 | 1.2 | 0.1 | 0 | 0 |
| Items offered | 9.0 | 6.6 | 4.8 | 2.2 | 0.1 |

**From about run 5 on, no group of foes is new.** Two more groups per floor would push that back by about two runs. So content can't carry the game to run 30. Rules that you choose yourself can. This is why the burdens in chapter 6 come before the event room.

### Design: the guest room (optional release 8)

One optional room on each floor, a dead end, never locked, with a sign on the door. It is placed last, by its own random generator, so the rest of the map stays as it was.

| Event | Rule [G] | What it costs |
|---|---|---|
| **Bell of Trial** | ring once: one more champion in the next fight, then an Omen. Ring twice: two champions, then one of two trinkets | safety |
| **Swap Altar** | give a relic, get one of the same rarity from another family. For 3 coins you see it first | a relic |
| **The Wager** | stake 3 coins and get double back if you take few enough hits in the next fight. Blades: none. Ranged heroes: 0 / 1 / 3 on floors 1 / 2 / 3 | the stake |
| **The Scales** | a heart container for 12 coins, or 8 coins for a container | both sides |

**Coins need one sum first.** Every floor pays a fixed purse, by an earlier decision: six more coins once made the Weaver fall 13% sooner. The Wager, the Scales, the Urns below and the burden Lean Altar (chapter 6) all pay coins. Add them up before building any of them.

Build the Bell and the Altar first and play them. If you walk past them, stop there. All numbers are visible before you choose. A price in health needs its own method that can never kill. The normal way would open Rally and use up Wards [F].

A second kind of guest room could be a **Trial fight**: one fight from the next floor's list, with a champion. The reward is one of two trinkets.

### Design: the dark stair (optional release 8)

After bosses 1 and 2 there are two ways down. The quiet one is today's floor. The dark one has two more champions on the floor and one more foe in each fight. In return, the next boss offers one relic of two. Both numbers stand on the sign. A good player buys danger, and a beginner never has to.

### Hazards such as bone grates: not now

The older plan had bone grates in release 5. I take them out. A check rejected the main argument that players like hazards: the achievement behind it only counts hours played. Grates probably help ranged heroes who run in circles [G], and nobody has measured them. If one hazard is built later, it should be this one, alone.

### One secret that costs little

**The Unbroken Urns.** Win a room with four or more pots without breaking one. One pot glows, then opens for 4 coins and a codex page. It works with every hero and changes no seed. It is a nice extra for release 6 if time is left. In Dead Cells, 77.3% of owners found a first secret area ([Steam](https://steamcommunity.com/stats/588650/achievements/)) [F], so small secrets do get found.

## Chapter 6: Reasons to come back

**Main point: remember the player's runs, then let the player make the game harder in a way that can still be lost.**

After the first win there must be a next step at once. In Balatro, only 61% of the winners win again one step higher, counted from its achievements ([Steam](https://steamcommunity.com/stats/2379780/achievements)) [M]. In Hades, 46.5% of owners won once and 23.2% finished the main story ([Steam](https://steamcommunity.com/stats/1145360/achievements/)) [F].

### Design: the Chronicle

A list of your past runs: date, hero, result, floor, time and relic icons in the order you took them.

- **Filter** by hero, difficulty, mode and result. **Group** by hero or month.
- The top line shows the win rate of the last 20 runs, your best time, your longest streak, and the relic that appears most often in winning runs. Below five runs with a relic, only the count is shown.
- One run opens its own page. You can delete one run or all of them.
- Guests get a list too. Today their runs are not stored at all [F].
- Everything stays on this PC.

Storing starts already in release 4, because old runs can't be filled in later.

### Design: the end page

- Your relics in order.
- Three bars for the biggest sources of damage. **This answers your question "what stacked up?" directly.**
- Health lost, won back by Rally and won back by hearts. Your lowest point and the room where it happened.
- The build gets a name: first complete set, else pair, else hero and most common family.
- After a won Normal run, one large button: **"Again, harder"**.

A code for friends must wait. Relics depend on what each profile has unlocked, so the same seed would not give a friend the same run [F].

### Design: four burdens

They open after the first win, in any mix. Each has an icon during the run. They are not ranked, because the live server doesn't know them.

| Burden | Rule [G] | Aims at |
|---|---|---|
| **Heavy Blows** | announced attacks take a whole heart on every floor; the Charger rushes twice from floor 1 | everybody, the sword most |
| **Thin Blood** | ordinary foes drop no hearts; Rally and Crimson champions still heal | careless play |
| **Lean Altar** | the first two bosses pay a few coins instead of a relic; how many is open | stacked relics |
| **Restless Ranks** | one more champion in two fights a floor | crowded rooms |

On Hard and Nightmare, Heavy Blows adds only the second rush, because the first half is already true there. The menu must say so.

**None of them raises foe health.** Hades lets players choose among 15 such conditions and pays more for faster foes than for tougher ones ([RPG Site](https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards)) [F]. Slay the Spire 2 shortened its ladder to 10 steps. It also dropped a planned top step that gave bosses new moves ([wiki](https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Ascension)) [F]. So there is no fixed rule that new moves belong at the end. Four clear burdens are enough to start.

The best number per hero is saved as a counter. The server already accepts counters, so no deploy is needed [F].

## Chapter 7: World and story

**Main point: "Veil" means six different things in the game's own texts. Choose one, clean up about a dozen lines, and write about 60 new ones.**

Today the Veil is a border, a place, an eater, a boss's armour, a cloth, and part of many names [F]. The victory screen says the Veil is conquered, but the next run starts as if nothing had happened. The banner of floor 3 needs 26 characters a second to read [M]. Netflix allows adults 20, and they sit still ([guide](https://partnerhelp.netflixstudios.com/hc/en-us/articles/217350977)) [F].

Optional texts reach few people. In Moonlighter, 6.8% of owners read all notes of one character ([Steam](https://steamcommunity.com/stats/606150/achievements/)) [F]. So the story belongs on the death screen, the victory screen and in the bosses' names.

**Four answers to "what is the Veil?"** The choice is yours alone. Read the last column aloud: which line makes you want to press "again"?

| Premise | In one sentence | Strong at | Line after the first win |
|---|---|---|---|
| **The Unpaid** | the debts of the dead have become a cloth | explains shop, coins and debt | "Your name is struck out. The page beneath it is not empty." |
| **The Held Hour** | somebody stopped one night and hung it over the crypt | best home for Time and Space; explains seeds and repeats | "Far above, a clock moves by one minute." |
| **The Stolen Veil** | the king stole the veil of a samodiva, a forest spirit | the most your own: Bulgarian folklore, dancing, masks, embers | "It weighs nothing. Now you know why he kept it on." |
| **The Wall** | the Veil is made of everyone who went down | explains why winning makes it harder | "The crown is still warm. It fits." |

My advice is the Held Hour if you want Time and Space heroes, and the Stolen Veil if you want something no other game has.

**The small set** (about 72 lines, 700 words, no seed changes): 12 contradicting texts cleaned up, 5 floor and pause lines, 30 death lines, 12 boss subtitles that remember you, 12 more lines for the Broker, and one text for the first win. Lines come from a shuffled bag, so none repeats before all were shown. The tip on the death screen stays, because it teaches.

Without your choice only the reading time of the banners gets repaired.

## Chapter 8: The diploma

**Main point: 30 of 100 points for the defence are for answers to questions. No point is for the amount of content.**

This comes from the national programme for your specialty ([programme](http://tcom-sf.org/schedules/files/nip_4810301-3spk-PP_251121-1.pdf)) [F]. It dates from 2021. A search found no newer one, which is no proof.

| Defence | Points | What this plan gives you |
|---|---|---|
| Answers to questions | 30 | in every release, one topic you must be able to explain |
| Goals against results | 20 | goals you can measure, see below |
| Structure and methods | 20 | bot tests before and after each change, rejected ideas with reasons |
| Presentation, demonstration included | 20 | the three stations, the Chronicle, two bar charts |
| Clear professional language | 10 | practice aloud |

The programme's example task names reading, deleting, **filtering and grouping** records. That is why the Chronicle ranks so high.

The practical part is judged separately, with another 100 points. Half of those are for the quality of the result [F].

**Four measurable goals this plan can prove:**
1. The same seed gives the same dungeon.
2. Every boss attack can be avoided.
3. A careless sword loses at least 1.5 times as much health as before.
4. A run survives without the server.

**Dates.** The theory exam is on 21 May 2027 ([ministry](https://www.mon.bg/nfs/2026/08/grafik-dzi-2026-2027-27082026-31082026.pdf)) [F]. Projects are due at least 20 days before the first exam date ([ordinance](https://www.mon.bg/nfs/2024/10/nrdb1-2020-prof-izpiti_akt2024_28102024.pdf)) [F]. That gives about 1 May, or about 12 May if the school counts from the defence [M]. **The school has not confirmed this.**

**Say openly that AI helped.** The ministry's guidelines ask pupils to cite AI tools openly ([guidelines](https://www.mon.bg/nfs/2024/02/nasoki-izpolzvane-ii_190224.pdf)) [F]. Your commits don't mention it, by your own rule. So the document must.

**What is still missing is people.** No playtest has taken place, and no weak laptop has been measured.

## All ideas sorted

### Build

| Idea | Step | Reason |
|---|---|---|
| Whole-run bot in the project, runs stored | 4.1 | without it nobody can say whether a change worked |
| Steady foes, earned Rally | 4.2 | the only tested change that costs the sword clearly more and the Wanderer only a little |
| Hard keeps its word | 4.3 | today it is an empty promise |
| Visible guard, honest texts, Winter's Hymn | 4.4 | small, and it explains hidden rules |
| "Again, harder" button | 4.5 | the next step after an easy win |
| Damage as a share | 5.1 | must stand before the choice |
| Grave Guard, second rush, fewer hearts | 5.2 | first question for a sword |
| One relic of two | 5.3 | a decision in every treasure room |
| Second Hand, Folded Veil, Rosary, Black Thread | 5.4 | cheap trial of Time and Space |
| One rule per champion | 5.5 | cheap variety; first to be dropped |
| Chronicle, end page, four burdens | 6.1 to 6.3 | memory, a goal, and the best thing to show |
| Small story set | 6.4 | only after you choose the premise |
| Safe win | 6.5 | only with your yes |
| Three Paths | 7 | deeper heroes without breaking anything old |

### Maybe later

| Idea | What would bring it back |
|---|---|
| Guest room, dark stair | you prefer them to the Paths, or time is left |
| Thread Binder, more groups of foes | you like the Grave Guard |
| Foes that take turns to strike ("attack tickets") | makes fights easier. Only if a bot that sidesteps gets hit twice at once with no way out |
| Quenched Goliath | after the hand-in, or if you prefer it to a Time hero |
| Time hero | both Time trials were fun |
| Space hero, five more Paths | Hanging Stars was fun |
| Effects for a hero with a fitting relic ("hero rites"), status reactions, Echoing Vow, Borrowed Mask | release 5 measured, and damage still under control |
| Bone grates | alone, as one test |
| Mini-boss | the Trial fight comes first. The art licence for the Crimson Prior is still open |
| Assist page (less damage, slower game) | a friend can't get past floor 1 |
| Gamepad, Bulgarian text | a friend or your supervisor asks |

### No

| Idea | Reason |
|---|---|
| More health for foes or bosses | measured: the sword barely notices, the Wanderer loses 11 more half hearts [M] |
| Fewer relics | longer and duller, but not more dangerous [M] |
| Stronger hits or more foes for everybody | cost the Wanderer 4 to 5 of 12 runs, the sword none [M] |
| Less damage for the sword, a tighter guard | no measurable gain, and it takes away the fun. A *slower* swing did cost health in the test (9.0 half hearts instead of 5.3 [M]), so it stays as the very last lever |
| Weakening the Mummer after one lucky run | one run is no reason |
| Difficulty that adapts in secret | breaks "same seed, same run" |
| A foe that blocks or reflects everything | hurts ranged heroes most |
| Second waves in a room | touches doors, coins, music and saving; more foes also mean more hearts |
| A second shot for the Shooter | hurts only ranged heroes |
| `long_memory`, Still Point, Crowded Psalm, Broken Sundial | do nothing for most heroes, reward what a sword does anyway, or add healing |
| Twelve events, ten burdens, 340 story lines | few players would see the last third, and you must test and explain every entry |
| Permanent power, daily streaks | permanent power is ruled out by your earlier decision; streaks punish people who stay away |

## The merged plan: four releases and one option

### How the two draft plans were joined

Both plans agreed on the start: measure, steady foes, earned Rally, Hard, Grave Guard, damage as shares, one of two. They differed in five places.

| Question | Draft for the maker | Draft for the player | Decision |
|---|---|---|---|
| Heroes or list of runs first? | runs first | heroes first | **Runs first.** The data is already collected, and it helps the exam |
| Full end page | release 6 | release 4 | **Release 6**, but the button "Again, harder" already in 4 |
| Guard placement | replaces a Chaser | six new groups | **Replaces a Chaser**, so before and after can be compared |
| Second change of seeds | none | yes, for strange rooms | **Optional.** Only as release 8 |
| Harder rush on Normal | at once | not at all | **Spare lever**, only if the first test is too weak |

### One yardstick for all steps

The same bot plays before and after, on **new seeds (37 to 60)**. The tested version was chosen on seeds 1 to 36, so new seeds are the fair exam.

| Normal, whole run | Today [M] | After release 4 [G] | After release 5 [G] | Alarm |
|---|---|---|---|---|
| Bladesmith, half hearts lost | 5.2 | 7 to 10 | 10 to 14 | under 7 |
| of these, not won back by Rally | 0 | 2 or more | 4 or more | under 2 |
| Wanderer, half hearts lost | 16.2 | at most 20% over today | same limit, not another 20% | above it |
| Any hero, runs without dying | 20 to 24 of 24 | at least 18 | at least 18 | fewer |
| Bot that sidesteps on foot, no dash (Wanderer) | 24 of 24 | 24 | at least 23 | unfair, stop |
| Sovereign with all relics | 32 s sword, 50 s Wanderer | same | at most 10% faster or 15% slower | outside |
| Hard, Bladesmith without dying | 24 of 24 | report only | 21 or fewer | still 24 |

Measure today's values again on the new seeds first. The Wanderer's losses differ between groups of seeds.

### Sizes

**S, M and L** compare with finished work: S is the parry hint, M the Play Log, L the 18 rooms and groups. Building is not the slow part. Release 3 went from its design to the tested build in 2 hours and 13 minutes [F, git times]. Taking that one case as a guide, I estimate for work that I do with my tools, tests included: S 15 to 20 minutes, M about 45 minutes, L 1.5 to 2 hours. This can be off by half. **Your evenings of play are what runs out.**

**Rules for every release**
- One change, one test, one commit. Numbers change only together with their measurement.
- `PlayerController`, `RoomManager`, `BaseEnemy` and `HUD` already have about 1,000 to 1,560 lines each [F]. New logic gets its own file.
- Every new foe, relic and Path gets its own sign and sound, made in code and prepared at launch (`EffectWarmup.cs`), so nothing depends on an art pack and no fight stutters. This is where you will see new effects.
- Each release ends with the full test run, a review, an export and one old bug.

### Release 4: a hit costs something (no seed changes)

*My estimate: about 3.5 hours for me, one evening for you.*

**4.1 Measure and remember (M to L).** Copy the whole-run bot into `tests/bench_whole_runs.gd` **first**. It is `gap3/whole.gd` in the temporary folder named at the end of the note `gap_3`, and that folder can vanish. Then store each run in two new local tables: hero, difficulty, seed, version, result, floor, time, cause of death, health lost and won back, relics in order. Add four lines to the Play Log: healing with its source, health left after a room, mouse or keys, the Mummer's roll. Add a start option for a fixed seed, never ranked. If it is easy, count damage by source.
- *Files:* `ProgressionStore.cs` (migration 4), new `RunHistory.cs`, `GameEvents.cs`, `PlayLog.cs`, `PlayerController.cs`, `GameManager.cs`.
- *Tests:* an old database upgrades and keeps a backup; a guest's run is stored; lost minus won back equals the change of health; demo runs store nothing; the log draws no random number.
- *Stop rule:* if the bot doesn't repeat its old values, find out why before going on. If damage doesn't pass through one place, leave that part out.

**4.2 Steady foes and earned Rally (M, plus a long measurement).** Design in chapter 1.
- *Files:* `ChaserEnemy.cs`, `SlimeEnemy.cs`, new `RallyCount.cs`, `CombatPipeline.cs`, `PlayerController.cs`, `PlayerStats.cs`, `BodyMotion.cs`, `ItemEffects.cs`, `HUD.cs` and `HudArt.cs` (the gold half heart), `GuideHints.cs`, `PauseMenu.cs`.
- *Tests:* a struck Chaser doesn't move, but its picture does; a volley and a swing through three foes count once; the third swing pays; a heart closes Rally; the slowest hero walks out of a corner between two Chasers and a Slime; the dungeon's fingerprint stays version 2.
- *Stop rule:* three rounds of numbers at most. If the Wanderer breaks his limit, use the slower Shooter, then a Chaser at 0.7. If a hit feels dead to you, take 0.7. If the sword stays under 7, try the harder rush once, then go on. The Guard is the next lever.

**4.3 Hard keeps its word (S).** Two commits: first the damage rule, then Wards and coins.
- *Files:* `DifficultyScaler.cs`, the foes' damage calls, `PlayerController.cs`, menu text. Also correct the comment that names floor 9; it is floor 8 [F].
- *Tests:* a table of every source on floors 1 to 9 in three modes.
- *Stop rule:* if the Wanderer survives fewer than 16 of 24 runs on Hard, the Turret's orb goes back to half a heart. If the Vow-Keeper survives fewer than 14, the Ward rule goes.

**4.4 Say what is true (S).** Visible guard, Hourglass text, Winter's Hymn, longer banners.
- *Files:* `BossBarOverlay.cs`, `SpineBoss.cs` (only to read the guard), `ActiveItemData.cs`, `ItemEffects.cs`, `HUD.cs`.
- *Tests:* a seeded boss fight is identical with and without the steel edge; all texts fit at each text size.

**4.5 "Again, harder" (S).** One button after a won Normal run, and one true line such as "Lowest: one heart, floor 3".
- *Files:* `GameOverScreen.cs`. *Test:* the button follows the unlocks and never appears for the Daily or a Trial.

**Old bug:** the Stormcantor fight that stands still for 45 seconds.
**You:** three logged runs with sound on: a Wanderer, a Bladesmith, and your old seed as the Mummer. Its items may differ now, because your win may have unlocked new ones [F].
**You must be able to explain:** why one hit goes through one place in the code, and why a sword was safe.
**If time runs out:** drop 4.5, then 4.4. Never drop the bot and 4.2.

### Release 5: a new foe, a real choice (dungeon version 3)

*My estimate: about 7 hours for me, one or two evenings for you. It goes out whole or not at all. If it isn't whole on 3 January, release 4 stays the current build.*

**5.1 Damage as a share (M).** Table in chapter 3. Move the simulation (`builds/sim3.js`, in the same temporary folder as the bot) into `tests/tools/` and run it with the new numbers first.
- *Files:* `ItemData.cs`, `StatBlock.cs`, `Projectile.cs`, `BalanceSheet.cs`.
- *Tests:* every relic is at least as good as none for every hero; the order of picking doesn't matter.
- *Stop rule:* two rounds. If the Wanderer gets more than 15% slower at the Sovereign, raise the two extra-shot shares.

**5.2 Grave Guard, second rush, fewer hearts (L).** Design in chapter 2. Hearts first, then the Guard, then the rush, one commit each.
- *Files:* new `GraveGuardEnemy.cs` and its scene, `EncounterCatalog.cs`, `FloorPlan.cs`, `Room.cs`, `ChargerEnemy.cs`, `BaseEnemy.cs`, `HurtCause.cs`, `EffectWarmup.cs`, sounds, codex.
- *Tests:* a hit neither moves the Guard nor stops its blow; the slowest hero (190 px/s) leaves the cone on foot; never two in a room; it reaches a moving hero around stones; no room drops three hearts from ordinary foes; a bot that sidesteps takes at most 1 blow in 20.
- *Go on when:* at least one in five of the Bladesmith's losses comes from the Guard.
- *Stop rule:* two rounds. Then ship it with 36 health. If the Wanderer suffers, take it out of `hunt`, where a Shooter stands beside it.

**5.3 One of two (L).** The room's item is spread over three lists with 27 lines in `RoomManager.cs` [F]. First commit: move them into a new `RoomOffers.cs`. Nothing visible changes, and the dungeon's fingerprint must still match. Second commit: the second relic, from its own random stream.
- *Files:* `RoomManager.cs`, `SaveManager.cs` (holds `SavedRunData`), `ItemPool.cs`, `ItemPedestal.cs`, `Minimap.cs`, `PlayerController.cs` (Rite Candle and Omen of Plenty).
- *Tests:* the same seed shows the same two; leave, save and continue shows the same two; both leave the pool; an old save opens.
- *Go on when:* a bot that always takes the most damage keeps the Sovereign row.
- *Stop rule:* if the first commit isn't green in one sitting, leave 5.3 out of this version.

**5.4 Four relics (L, one commit each).** Order: Second Hand, Folded Veil, Rosary, Black Thread.
- *Files:* `ItemData.cs`, `ItemEffects.cs`, `HeroPowers.cs`, `SynergyData.cs`.
- *Tests for each:* one blade, one ranged hero, the Pyre, the Vow-Keeper, the Tithe Warden; the same seed twice; save and continue.
- *Stop rule:* one round of numbers each. More than 15% faster at any boss with that relic alone, or no fun in one run of yours: out before the version is fixed. Dropped first: Black Thread, then the Rosary.

**5.5 Champions with one rule (M, optional).** *Files:* `BaseEnemy.cs`, `DeathRemains.cs`. *Test:* no rule acts while the foe is frozen. *Stop rule:* the Wanderer's losses on floor 3 rise by more than 15%. This step is dropped first.

**Version rule:** the number in `ContentVersion.cs` goes to 3 once, in the last commit, together with a new line in `test_content_version.gd`. A run saved before that can be continued: it keeps its old number, but uncleared rooms follow the new rules, and the game already shows a notice [F]. Until then nobody plays a signed-in Daily on an unfinished build. Export after 00:00 UTC.
**Old bug:** the slow frame when the Goliath dies.
**You:** five sword runs on Normal and three on Hard, with the log on.

| What the log says | What we do |
|---|---|
| Normal: one heart or less in at least 2 of 5 runs | right, leave Normal alone |
| Normal: never under 2 hearts, but Hard lost at least once | Normal is for beginners. You play Hard and burdens |
| Hard: won 3 of 3 without a close call | second rush from floor 2, then the Bladesmith's swing at 0.34 s instead of 0.30 |

**You must be able to explain:** what a dungeon version is, and why the clean-up commit needed the fingerprint.
**Smallest complete version 3:** 5.1, 5.2 and the Second Hand.

### Friends, round 1

Two friends play this build. If one has time earlier, he plays release 4 or today's build. Everybody plays only the current build, because you ruled out comparing two builds with testers.

Ask before: "Which games with runs and permanent death do you know?" Write down hero, mouse or keys. After each run ask: "Too easy, right, or too hard?" and "What would you do differently?"

| What you see | What it means |
|---|---|
| Both lose, on different floors, and can say why | healthy. Change nothing |
| Both win their first run | easy for people like them |
| Both die on floor 1 twice | too hard at the start. A Fly replaces the Shooter in `watcher` and `cover`, which needs a new version |
| The sword loses far less health than tears for both | the bots were right |
| Sword and tears lose about the same | the bots were wrong about people. Stop the sword changes |
| Somebody stops after a loss without a word | the most serious result. Ask why before you tune anything |

Write "1 of 2 won", never "50%". Two people can show that something is broken. They can't give a win rate. For friends under age, ask the school about consent first.

### Release 6: the run is remembered (no seed changes)

*My estimate: about 5 hours for me, two evenings for you.*

| Step | Size | Files | Tests | Stop rule |
|---|---|---|---|---|
| **6.1 Chronicle** | L | new `ChronicleModal.cs`, `RunHistory.cs` | 500 made-up runs open without a visible stop; each filter against a hand count; a guest sees only guest runs of this PC | drop grouping by month first |
| **6.2 End page** | M | `GameOverScreen.cs` | all numbers equal the stored run; no scrolling at any text size | drop time per floor first |
| **6.3 Four burdens** | M | new `BurdenCatalog.cs`, `GameManager.cs`, `SaveManager.cs`, menu | a run without burdens is unchanged; the same seed and burdens give the same run; Continue keeps them | each must cost a bot 25% more health or make the Sovereign last 15% longer. If the sword bot still survives more than 18 of 24 with all four, they aren't ready |
| **6.4 Story** | S to M | new `StoryLines.cs` | every place has a line for 8 heroes and 3 bosses; no line repeats before its group is used up | about 70 lines. Nothing without your choice |
| **6.5 Safe win** | M | `RoomManager.cs`, `GameManager.cs`, `VictoryPortal.cs` | the win is paid exactly once through portal, death, restart, new run, Daily and Trial | if a second paying place is needed, drop it |

**Old bug:** why the Weaver's fight differs without the art packs. It weakens the promise "same seed, same fight".
**Beside it:** README, `docs/architecture.md`, the QA checklist, the weak laptop. Two *other* friends play.
**Practice for you:** write one filter of the Chronicle alone, with a test. It is the best training for live questions.
**If time runs out:** 6.1 and 6.2 alone are a complete release.

### Release 7: your hero, another way (no seed changes)

*My estimate: 4 to 5 hours for me, two evenings for you. It starts only if the exam papers are on time.*

| Step | Size | Stop rule |
|---|---|---|
| **7.1** The frame for Paths, and Anvil | L | after three runs you still just hold the button, or rooms on floor 1 get more than 10% faster |
| **7.2** Hanging Stars | M | not fun in three runs of yours |
| **7.3** Left Behind | M | the same |

- *Files:* new `HeroPaths.cs`, `HeroPowers.cs`, `PlayerController.cs` (the charge code exists), `SaveManager.cs`, `MainMenu.cs`.
- *Tests:* normal heroes play exactly as before; an old save loads the normal hero; dashing keeps the charge; the echo sets off no relic and no power; boss times stay within 15% of the normal hero.
- Bots can't judge where you place the stars. For 7.2 and 7.3 only your runs count.
- After 7.3 you decide about a Time hero.

### Release 8, optional: strange rooms (dungeon version 4)

Guest room with Bell and Swap Altar (L), then Wager and Scales (M), then the dark stair (M).
- *Files:* new `GuestRooms.cs`, `RoomManager.cs`, `Room.cs`, `DoorArch.cs`, `Minimap.cs`, `SaveManager.cs`.
- *Tests:* 1,000 floors with and without the room agree in every other cell; no price can kill; save and load in the middle of each event; the quiet stair gives today's floor.
- *Stop rule:* after two events, stop if you walk past them. The dark way must cost the bot at least 25% more health.
- Don't build releases 7 and 8 both before the hand-in, unless 7 is finished by the end of February.

### Calendar

| When | Game | Beside it |
|---|---|---|
| 27 to 30 December | release 4 and your three runs | sound on: nobody has judged it in play yet |
| until 3 January | release 5, whole or not at all | |
| 4 January | nothing | questions for the supervisor |
| January | release 5 if it is late, friends, 6.1 | topic and measurable goals |
| 4 to 19 February | rest of release 6 | application for the exam ([dates](https://www.mon.bg/nfs/2026/08/grafik-dzi-2026-2027-27082026-31082026.pdf)) |
| March | release 7, or 8, or nothing | comparison with known games, 20 practice questions aloud |
| **2 April** | **no new content** | four weeks before the earliest likely hand-in |
| April | last new player, laptop, backup video, rehearsals | documents. The thesis text only from the day you name |

If the hand-in is earlier, release 7 goes first, then 6.5, 6.4 and 6.3.

### What became of the old releases 4 and 5

| Old item | Now |
|---|---|
| One of two relics | yes, but after the damage shares, and with two of the same role |
| "Bosses at most 10% faster" as the only test | not enough. Rooms were the easy part and now have their own numbers |
| Safe win | later, with your yes |
| Three relics for the hero power | the Rosary, rebuilt with a line per hero. `long_memory` dropped, `echoing_vow` later |
| Status reactions | not now |
| Grave Guard | yes, earlier, with 32 health instead of 20, and it can't be pushed |
| Bone grates | postponed |

The new evidence confirms three points of the earlier report: no secret adaptation, no second waves, and foe health last. It corrects one belief that came after it: relics are not why the sword is safe.

## Decisions only you can take

| # | Question | Needed before | My recommendation |
|---|---|---|---|
| 1 | May Normal get harder for sword heroes, and only slightly for others? | 4.2 | **Yes.** Judge it by feel after one evening |
| 2 | May the game store every run on this PC, for guests too? Nothing is sent | 4.1 | **Yes**, with a delete button |
| 3 | May all seeds change once more (version 3)? | 5 | **Yes, once.** Version 4 only if you choose release 8 |
| 4 | May known relics show percentages and weigh less, and may the relic you don't take be gone? | 5.1 | **Yes** |
| 5 | Which friends play, when, and are they of age? | end of 5 | One who knows such games and one who doesn't. Keep two others for later |
| 6 | In March: Paths for heroes, or strange rooms? | 7 | **Paths.** You like heroes most, and no seed changes |
| 7 | What is the Veil: debt, stopped hour, stolen cloth or wall? | 6.4 | Read the four lines aloud. The stopped hour fits Time and Space; the stolen cloth is the most your own |
| 8 | Does beating boss 3 secure the win? | 6.5 | **Yes**, but it can wait |
| 9 | May runs with burdens or Paths be ranked? | 6.3 | **No**, until the server knows them |
| 10 | A Time hero as number nine? | after 7.3 | Decide after playing both Time trials |
| 11 | One server deploy by you (against runs counted twice, version on the boards)? | February | Once, everything together, or not at all |
| 12 | Hand-in date, topic, may this project be the practical task, consent, AI help, first day for the thesis text? | 4 January | Your first questions to the supervisor. Name the thesis day soon after |

## Risks

| Risk | How likely [G] | Answer |
|---|---|---|
| Normal still feels easy after release 5 | high | Accept it. Hard, Heavy Blows and Thin Blood are for you |
| "My hit does nothing" against a steady Chaser | medium | picture jolt, dust and dull sound from the start; otherwise 0.7 |
| The Wanderer gets too hard for new players | medium | one shared limit for releases 4 and 5 together; slower Shooter in reserve |
| The good result was luck on known seeds | medium | exam on new seeds 37 to 60 |
| Release 5 isn't whole on 3 January | high | release 4 stays the current build; the smallest version 3 is written down |
| Friends show the opposite of the bots | medium | stop the sword changes and measure again |
| More content leaves no time for the defence | high | 2 April is fixed; every release has one topic you can explain |
| Runs before and after release 4 share one ranked board | certain, small | the deal is the same, only the fights are harder. The number rises with release 5 |
| The temporary bot files vanish | medium | copying them is the very first step |

## Conclusion

The research turned the question around. You felt the damage stack up. For a sword the damage was mostly the show, except at the last boss. The safety sat somewhere quieter: in a push of 57 pixels and in half hearts that came back with the next swing. Changing these two small rules will not make Normal deadly, but it is the base on which the Grave Guard and Hard can work.

It also shows what lasts. New rooms and foes are used up after about five runs, items after about twelve. What remains is what you decide yourself: which relic, which burden, which way to play a hero. That is good for one developer, because rules cost less than content. The strongest test is also the cheapest one: when somebody else sits down with the Wanderer, half of this report may turn out to be about you and your sword only. Find that out early.

## Sources and limits

**Our own evidence**, in `research_notes/Veilbound depth and challenge/`:

| Topic | Notes |
|---|---|
| Why it was too easy | `own_power_curve`, `gap_1` (your run), `gap_3` (steady foes and Rally, about 1,190 bot runs) |
| People | `gap_2`, `challenge_and_power` |
| Foes, relics, floors, heroes, story, return, exam | `bosses_and_foes`, `builds_and_items`, `floors_events_secrets`, `heroes_and_elements`, `world_and_story`, `replay_presentation_diploma` |
| Checks and draft plans | `check_sources`, `check_fit`, `plan_maker`, `plan_player` |

For this report I read these points in the code again: how Hard rounds damage, how Wards and coins stop hits, how Rally pays, how hearts drop, which foes resist being pushed, the 18 groups, how the Daily picks its hero, and the times of the commits. The other statements about the code come from the notes.

**Web pages** are linked where they are used. The researchers opened them on 26 December 2026, mostly through a tool that summarises pages. I did not open them again. A second check tested 34 of the main claims.

**What the checks changed**
- *Rejected:* "players like hazards because many pushed foes into pits". The number is right, but the conclusion isn't.
- *Weakened:* "good difficulty ladders keep new moves for the end". That is true only of the first Slay the Spire.
- *Corrected:* a resistance of 0.3 to 0.5, once advised for a start, does nothing against a sword. The Charger must stay pushable.
- *Corrected:* one note said the relics of your run were unknown. They are known now.
- *Left out:* a list of Hades II conditions, because its only source contradicts itself.

**Weakest points**
- One human run. No ranged run by a person exists.
- The Grave Guard, the shares, the burdens, the champion rules and the Paths have never run in the game. All their numbers are first tries.
- The relic simulation knows neither the boss's guard nor crowds nor defence. It is good for "how often is a pair met" and weak for "how strong is the hero".
- Game wikis are written by fans. Steam's shares count all owners, also those who hardly played.
- The art licence page could not be opened. Read it yourself before anybody recolours a pack.
- The exam dates are worked out from the ministry's papers. The school decides.
