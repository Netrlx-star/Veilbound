# Boss and mini-boss variety over many runs

Compiled 2026-12-24. Tags on evidence:
**[primary]** developer, patch notes, platform statistics or a paper; **[wiki]** community wiki or guide, read; **[opinion]** player or reviewer;
**[snippet]** seen only in a search result, page not opened; **[own code]** read in this repo today, `file:line`; **[own data]** from `docs/boss-measurements.md`.
"Inferences" are my reasoning, not sourced facts. Telegraph timing, bullet patterns and phase craft are already covered in
`research_notes/Veilbound boss update plan/boss_design_patterns.md`; this note is about variety, elites and repetition.

## 0. Where our game stands

### Takeaway
A run always has the same three bosses in the same order, and endless play repeats that cycle. The machinery for variety (attacks as data, seeded decks, a fairness audit, fight bots) is already there. What is missing is content choice between runs.

### Findings
- The boss is `(floor - 1) % 3`: Goliath, Weaver, Sovereign, then again. No pool, no variant. [own code] `scripts/systems/RoomManager.cs:1308`
- Boss attack tier is 0, 1 or 2 and stops rising at floor 5; after that no attack changes, only numbers rise: health, bullet speed (+3% per floor, up to 1.45x) and damage in steps. [own code] `scripts/systems/DifficultyScaler.cs:327-334`, `SpineBoss.cs:105-108`
- Tier changes numbers only (pauses between moves, spiral spin, ring size), not the set of moves. [own code] `BossEnemy.cs:125`, `ShadowWeaverBoss.cs:146-147`, `VeilSovereignBoss.cs:135-136`
- Champions: 12% per enemy on floor 1, +1.5 points per floor and +3 at each milestone (so 18% on floor 3), cap 65%; +10 points on Hard, +25 on Nightmare. [own code] `DifficultyScaler.cs:208-214`; bonuses from the older `current_game_inventory.md`
- Four champion traits. Crimson = health and contact damage, Zephyr = speed, Volatile = bullets on death. **Plague only gives +20% health and a green tint**, although its comment promises a poison trail. None changes how an enemy attacks. [own code] `BaseEnemy.cs:5-12, 259-301`
- "Elite" (two traits) starts at floor 8 on Normal and Hard, floor 5 on Nightmare. The normal win is on floor 3, so most players will never see one. [own code] `DifficultyScaler.cs:220-231`
- Later bosses get shorter for a hero with items: Goliath 40.2 s on floor 1, 26.6 s on floor 4, 23.2 s on floor 7 (Wanderer, Normal). [own data, before the hero powers]
- Fight length on Normal, base kit: Goliath 18.0 s (Vow-Keeper) to 68.6 s (Stormcantor); Sovereign 39.6 s (Mummer) to 145.2 s (Stormcantor). [own data, before the hero powers]

---

## 1. How many bosses do comparable games have, and how is the boss chosen?

### Takeaway
Three or four choices per boss slot is the common size in the genre; Hades is the big exception and pays for it with an opt-in second version of each boss. The final boss is usually fixed.

### Cited findings
- **The Binding of Isaac: Rebirth**: the wiki counts 102 bosses and 20 mini-bosses. Chapter 1 alone has 14 base-game entries plus expansion ones; a floor draws from its chapter's pool. [wiki] — [Bosses](https://bindingofisaacrebirth.wiki.gg/wiki/Bosses)
- **Enter the Gungeon**: exactly 3 bosses on each of the first four main floors and 1 fixed boss (High Dragun) on the fifth, plus 7 secret ones. [wiki] — [Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses). At launch the developers counted 21 bosses. [primary] — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)
- **Dead Cells**: Boss Rush shows the final pool: 12 bosses in 3 tiers, 4 per tier. Most alternatives came with paid expansions. The player picks the route, so picks the boss. [wiki] — [Boss Rush](https://deadcells.wiki.gg/wiki/Boss_Rush), [Bosses](https://deadcells.wiki.gg/wiki/Bosses)
- **Slay the Spire**: 3 bosses for each of acts 1 to 3, shown on the map from the start of the act, then a fixed Heart. [wiki] — [Bosses](https://slaythespire.wiki.gg/wiki/Bosses)
- **Slay the Spire 2** (early access): act 1 exists in two versions with 3 bosses each; acts 2 and 3 have 3 each, so 12. Other guides count 10 or 16. [snippet, sources conflict] — [Mobalytics](https://mobalytics.gg/slay-the-spire-2/encounters/bosses)
- **Star of Providence** (closest relative: top-down shooter, small team): 35 bosses in all, 4 each on floors 1 to 4, 1 on floor 5. [wiki] — [Bosses](https://starofprovidence.wiki.gg/wiki/Bosses)
- **Brotato**: 2 bosses per zone (6 in all), one drawn at random for wave 20; 24 elites. [wiki] — [Enemies](https://brotato.wiki.spellsandguns.com/Enemies)
- **Nuclear Throne**: 4 bosses before the loop; looping adds Mom, Hyper Crystal, Technomancer and Throne II. [wiki] — [Main areas](https://idntg.pages.dev/areas/main)
- **Hades**: 4 boss slots in fixed order; the first is one of three Furies. Critics say only that first boss changes. [opinion] — [Steam thread, page 2](https://steamcommunity.com/app/1145360/discussions/0/3805031043422111924/?ctp=2)
- **Seeing everything first.** A decompiled excerpt shows Slay the Spire forcing an unseen act 3 boss while one exists, then a seeded shuffle. The daily run ignores this and always shuffles all three. [wiki-grade: code quoted by a player] — [Steam thread](https://steamcommunity.com/app/646570/discussions/0/4362376451749932902/)
- Pure chance feels unfair: players report the same Spire boss six runs in a row. [snippet, opinion] — [Steam thread](https://steamcommunity.com/app/646570/discussions/0/1694914735994408363)

### Inferences
- Average number of runs until a player has met every boss of a slot, with equal chances: 3 runs for a pool of 2, 5.5 for 3, 8.3 for 4 (coupon-collector arithmetic). A pool of 2 already makes 2 × 2 × 2 = 8 line-ups out of today's 1.
- "Unseen first" conflicts with our rule that the same seed gives the same run, because it depends on the profile. The Spire solves this by switching it off for the daily. Safer for us: choose only from seed and floor.

### Gaps
- Exact weights in Isaac's pools are not on the pages read. Fandom wikis (Hades, Nuclear Throne) refuse automated reading.

---

## 2. Same boss, second version: how games rework what they have

### Takeaway
The strongest cheap method is one clear rule change per boss: a partner, a new arena, starting in the late phase. Games that only raise numbers get complaints. Rework is usually opt-in and paid with extra reward.

### Cited findings
**Hades, "Extreme Measures"** (opt-in difficulty, one more region per rank)
- The Furies fight together instead of one at a time, and the Hydra's arena changes. The author argues variation keeps fights from turning into formalities, but only delays mastery. [opinion, designer blog] — [Game Developer](https://www.gamedeveloper.com/design/boss-fights-will-never-be-the-same)
- Theseus gets a chariot. [snippet] — [TrueAchievements walkthrough](https://www.trueachievements.com/game/Hades/walkthrough/7)
- Creative director Greg Kasavin says it transforms every boss fight "quite dramatically"; the final boss version is optional and the hardest fight in the game. [primary] — [Game Rant](https://gamerant.com/hades-interview-early-access-release-dlc-covid/)
- The three-sister fight got one listed timing fix (patch 039). Patch 036 concerns, as I read it, the normal draw: once the other sisters appear, chance can no longer keep one of them away forever, so Hades guards its boss draw against long gaps. The same update made the normal Hydra faster **with one phase fewer**. [primary] — [Long Winter patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)

**Hades II, "Vow of Rivals"** (four ranks, 2 / 3 / 3 / 4 Fear, 12 together)
- Cost per rank [snippet] — [Mobalytics](https://mobalytics.gg/hades-2/wiki/oath-of-the-unseen-vows); total of 12 confirmed [wiki] — [RogueRanker](https://rogueranker.com/hades-2-vow-of-rivals/)
- What changes, all from [TheGamer](https://www.thegamer.com/hades-2-vow-of-rivals-changes-explained-unrivaled-boss-guide/) [wiki]:
  - partner who cannot be hit: Polyphemus with Medea (and a smaller square arena with poison and curing pools);
  - partner who can: Prometheus with Heracles; a fourth band member for Scylla;
  - other arena: Eris (small, no pillars), Cerberus (shrunk for the first half), Hecate (added pillars);
  - extra phase: Chronos and Typhon (Typhon also gets Chronos as a partner who cannot be hit).

**Dead Cells, Boss Rush modifiers** (12 bosses, one modified version each) [wiki] — [Boss Rush](https://deadcells.wiki.gg/wiki/Boss_Rush)
- Twin joins: Concierge. Starts in phase 3: Hand of the King, perhaps the Giant (the wiki marks this as unconfirmed). All helpers at once: Servants. New sweep directions: Mama Tick. More projectiles: Dracula, Scarecrow, Death. Heals to full at phase 3: Time Keeper.
- Four trials: 3 bosses, 3 modified, 5, 5 modified; then a free mode where the player chooses bosses and versions.

**Isaac, champion bosses** (variants made of existing parts) [wiki] — [Champions](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)
- Grey Monstro: +25% health, fires more often, cannot leave the screen. Red Monstro: always a pair, each with 55% less health and 20% smaller. Black Dingle: different helpers, 8 shots in fixed directions, one longer dash instead of several.
- They only appear after Satan has been beaten once. — [Bosses](https://bindingofisaacrebirth.wiki.gg/wiki/Bosses)

**Gungeon, jammed bosses**: from 7 Curse 20%, at 9 30%, from 10 on 50%; health × 1.2 + 100 and every hit costs a full heart; same behaviour. [wiki; the table's column heads were damaged, so the 20/30% are likely, not certain] — [Curse](https://enterthegungeon.wiki.gg/wiki/Curse)

**Doubling the boss at the end**: Slay the Spire at Ascension 20 puts a second, different act 3 boss right after the first. [wiki] — [Bosses](https://slaythespire.wiki.gg/wiki/Bosses). Brotato's highest danger spawns both bosses at 75% health, but its +40% health modifier brings each back to about 105% of the base value. [wiki] — [Enemies](https://brotato.wiki.spellsandguns.com/Enemies)

**Loops**: Nuclear Throne spawns loop × 2 Big Bandits and opens loop-only bosses in formerly empty areas. [wiki] — [Main areas](https://idntg.pages.dev/areas/main)

**A final boss made of old bosses**: Isaac's Delirium turns into bosses met in that run and keeps its own health bar. [wiki] — [Delirium](https://bindingofisaacrebirth.wiki.gg/wiki/Delirium). Players call it random and at times impossible to dodge, mainly because of its teleporting. [snippet, opinion] — [Steam thread](https://steamcommunity.com/app/250900/discussions/0/3104647961262642680)

**When reworks disappoint**: Elden Ring Nightreign's "Everdark" bosses. PC Gamer found the second one nearly without challenge after an acclaimed first; others disliked that they were only available for a while. [snippet, opinion] — [PC Gamer](https://www.pcgamer.com/uk/games/rpg/elden-ring-nightreigns-sentient-pest-is-the-second-everdark-boss-to-fall-short-of-expectations-set-by-gaping-jaw-theres-almost-no-challenge/), [GamesRadar](https://www.gamesradar.com/games/action-rpg/elden-ring-nightreign-kicks-off-big-boy-season-with-its-first-souped-up-everdark-sovereign-boss-but-not-everyone-loves-their-limited-availability-not-permanent-are-we-for-f-ng-real)

**Production**: Psychonauts 2 built bosses late with a small team from shared telegraph-attack-recovery units, reused across bosses and tuned per phase, with light randomisation inside set limits. [primary, GDC 2023 report] — [Game Developer](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)

### Inferences
- Reworks fall into six kinds, roughly by rising cost: (1) start in a later phase, (2) other deck from existing moves, (3) arena rule, (4) move with another after-effect, (5) partner, (6) extra phase. Kinds 1 to 4 fit our `BossDef` data.
- Each good example can be told in one sentence. That is a useful test: if the player cannot name the difference afterwards, it is a number, not a variant.
- Partners are the most visible kind and probably the riskiest for fairness, because two warnings overlap. They need a shared "whose turn" rule.

---

## 3. Elites and mini-bosses

### Takeaway
Elites are the cheapest variety a small team can buy, but only if the affix changes what the player does. Mini-bosses work as a visible choice with a guaranteed good reward. Random stat elites are weak on both counts.

### Cited findings
**Elites as an affix on a normal enemy**
- Risk of Rain's elites began as a workaround: too many enemies strained the engine, so instead of a fifth enemy of one type the spawner buys one elite. Its designer called it a merge of function and design. [primary via Wikipedia, which cites Rock Paper Shotgun 2016] — [Risk of Rain](https://en.wikipedia.org/wiki/Risk_of_Rain)
- Risk of Rain 2, tier 1: 6 × the spawn price, 3 to 5 × health, 2 × damage. Tier 2: 36 × price, 18 × health, 6 × damage, only from stage 6. [wiki] — [Directors](https://riskofrain2.wiki.gg/wiki/Directors)
- Its affixes act in space: fire trail, ice blast at the corpse, delayed blasts, healing others, blocking healing, hiding others. [wiki] — [Monsters](https://riskofrain2.wiki.gg/wiki/Monsters)
- An affix can fail: a critic says the later "Twisted" elites were sold as priority targets but only throw back attacks made near them. [snippet, opinion] — [Cookiejar](https://cookiejarwp.wordpress.com/2024/12/29/how-and-why-risk-of-rain-2-seekers-of-the-storm-misunderstood-its-own-game/)
- Isaac: base champion chance 5% today; Hard used 20% before Repentance; 75% in The Void. Over 20 colours, from common to about 20 × rarer. [wiki] — [Champions](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)

**Elites as own creatures**
- Brotato: elite or horde waves appear from danger 2 (one) and danger 4 (three), at waves 11-12, 14-15 and 17-18. The first two are 60% elite, 40% horde; the third is always elite. No elite twice per run; the shop screen announces them; reward is a legendary item and 100 HP. [wiki] — [Elite Wave](https://brotato.wiki.spellsandguns.com/Elite_Wave)
- Most Brotato elites change form at a health share **or** after a time, whichever is first, often 60% or 25 s. [wiki] — [Enemies](https://brotato.wiki.spellsandguns.com/Enemies)
- Slay the Spire: 3 elites per act, never the same twice in a row; reward is a relic, 25-35 gold and a card. A "burning" elite gets one of 4 buffs and holds a key to the true ending. Ascension 1 makes elites about 60% more common, Ascension 18 gives them harder moves. [wiki] — [Elites](https://slaythespire.wiki.gg/wiki/Elites)

**Mini-bosses**
- Star of Providence: 1 per floor on floors 1-2, 2 on 3-4, 3 on 5-7; 4 kinds per floor, some shared with the next. All must die before the boss door opens; reward is ammo or 1 HP by choice. [wiki] — [Minibosses](https://starofprovidence.wiki.gg/wiki/Minibosses)
- Hades reuses its Elysium boss Asterius as an earlier mini-boss in the same region. [snippet] — [Gamepressure](https://www.gamepressure.com/hades/elysium/z0ebb7)
- Isaac turns early bosses into ordinary enemies or weaker versions on later floors. [wiki] — [Bosses](https://bindingofisaacrebirth.wiki.gg/wiki/Bosses)

**Do players profit from taking elites?**
- In 1,008,636 Slay the Spire runs supplied by the developers, winners fought more elites than losers: act 1 1.85 against 1.32, act 2 1.68 against 1.00, act 3 1.59 against 1.03. [primary data, bachelor thesis] — [Porenius & Hansson 2021 (PDF)](https://www.diva-portal.org/smash/get/diva2:1565751/FULLTEXT02.pdf)
  - Correlation only: runs that end early pass fewer rooms, as the authors say, and strong decks can afford elites. (The thesis prints a 10.186% win rate; its own counts, 93,242 of 1,008,636, give 9.2%.)
- Optional fights fail when the reward is not better: a review of Absolum calls its optional bosses not really worth doing, since easy paths often pay more. [opinion] — [Introvert's Gaming Guide](https://www.introvertsgamingguide.com/post/absolum-review-a-great-beat-em-up-with-a-terrible-structure)

### Inferences
- Our champion rate (12% on floor 1) is above Isaac's 5%, yet the traits ask for less. Better affixes matter more than more champions.
- An elite should be **announced and chosen** (a marked door) or **rare and rule-changing**. Today's elite is neither, and comes after the win.

---

## 4. Optional bosses, secret bosses, final boss

### Takeaway
Good games fix the final boss, make a harder true ending optional, and show the way to it. The numbers say that a large share of players never gets that far, so main-path variety pays first.

### Cited findings
- Steam, share of owners [primary, read 2026-12-24]:
  - Hades: Tartarus cleared 81.7%, Asphodel 72.0%, Elysium 58.6%. — [stats](https://steamcommunity.com/stats/1145360/achievements)
  - Hades II: Erebus 69.2%, Oceanus 62.1%, Fields 58.0%, Tartarus 46.9%; surface Summit 36.9%. — [stats](https://steamcommunity.com/stats/1145350/achievements)
  - Dead Cells: Concierge 72.2%, Time Keeper 55.7%, Hand of the King 40.4%. — [stats](https://steamcommunity.com/stats/588650/achievements)
  - Gungeon: fifth-chamber boss 20.8%, all four pasts 12.4%. — [stats](https://steamcommunity.com/stats/311690/achievements)
  - Slay the Spire: a boss without damage 56.4%, Ascension 20 7.3%. — [stats](https://steamcommunity.com/stats/646570/achievements)
- The Spire's Heart needs one act 3 win with each of three characters, and a double elite fight guards it. [wiki] — [Bosses](https://slaythespire.wiki.gg/wiki/Bosses), [Elites](https://slaythespire.wiki.gg/wiki/Elites)
- One Step From Eden chooses the last boss by whether the player spared or killed the earlier ones. [snippet; the exact wiki page behind it is uncertain] — [Fandom](https://onestepfromeden.fandom.com/wiki/File:ManaRegen.png)
- Risk of Rain 2's Mithrix takes the player's items in phase 4. [snippet] — [PC Gamer](https://www.pcgamer.com/risk-of-rain-2-mithrix-boss-guide)
- Bad example: Absolum's secret boss first removes one life, so arriving without spare lives ends the run at once; the reviewer calls that unfair. [opinion] — [Introvert's Gaming Guide](https://www.introvertsgamingguide.com/post/absolum-review-a-great-beat-em-up-with-a-terrible-structure)

**Rewards for playing a known boss well**
- Gungeon: no hit on a main-floor boss gives a Master Round and double credits. — [Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses)
- Dead Cells: no hit gives a random legendary item. — [Bosses](https://deadcells.wiki.gg/wiki/Bosses)
- Risk of Rain 2: a Shrine of the Mountain gives the boss event 100% more spawn credits and 100% more items. — [Teleporter](https://riskofrain2.wiki.gg/wiki/Teleporter) (all three [wiki])

### Inferences
- A no-hit or no-dash reward makes an old boss new for good players without new content, and does not hurt weak ones. This is the best value in the whole list.
- A run-dependent finale (what you did changes the last fight) is memorable, but multiplies test cases. For us one visible consequence is enough.

---

## 5. Fair to blade and ranged heroes

### Takeaway
In top-down games the usual failure is a boss that punishes standing close with fast area hits. Fairness needs guaranteed close-range openings, and safe spots that exist near the boss too.

### Cited findings
- Critique of Hades II: many bosses pair fast melee with area effects, so the middle distance is best almost everywhere; one boss's shockwave also hits behind him, faster than some combos recover. [opinion, detailed] — [nex-3](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- Players argue both ways: ranged torches feel safest, others answer that builds and melee aspects decide. [opinion] — [Steam thread](https://steamcommunity.com/app/1145350/discussions/0/591759013796925679)
- Halls of Torment, Ember Grounds boss: a player says uncapped orbs leave melee builds one opening per 15-20 minutes, while others won with archers or movement speed. [opinion, surely exaggerated, but the mechanism is clear] — [Steam thread](https://steamcommunity.com/app/2218750/discussions/0/3803902423385764213/)
- Dead Cells balanced weapons by risk: about 2 s per kill for a standard sword, about 4 s for a safe bow, about 1 s for risky close weapons. [primary] — [PlayStation LifeStyle](https://www.playstationlifestyle.net/2018/08/17/dead-cells-weapons-were-balanced-by-a-2-second-rule/)
- Cuphead study (41 participants; 4 bosses modelled): fairness was rated the most important part of a good boss, then challenge and test of strategy; sound and presentation far less. Favourite bosses were rated medium on all scales, the least liked ones hard to avoid. Health did not predict how long a fight felt, judged from only 4 bosses (not proven in general). [primary, small sample] — [Wood & Summerville 2019 (PDF)](https://exagworkshop.institutedigitalgames.com/archive/wood2019battles.pdf)
- Damage caps: Gungeon limits boss damage per floor (25 to 70 per second in classic mode, over 3 s windows). [wiki] — [Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses). Some players say it cancels strong builds and hurts short-range burst weapons most; others like that weak guns stay viable. [opinion] — [Steam thread](https://steamcommunity.com/app/311690/discussions/0/154641879448377341/)

### Inferences
- Blade heroes finishing faster is accepted practice (risk is paid with speed: 1 s against 4 s in Dead Cells). Our Bladesmith at 0.37 of the Wanderer's time against the Goliath (18.4 s against 50.0 s) lies inside that 1 : 4 range (a target for normal enemies, so for bosses this is only our judgement). The other end is the outlier: the Stormcantor's 145 s against the Sovereign.
- Our guard is a softer form of Gungeon's cap. The same complaint can come: it should be visible that the guard is working, or an Exposed window should be obviously better.
- New audit rules worth having for variants:
  1. Melee-range opening: at least one Exposed window reachable on foot in every full bag of the deck.
  2. No two damaging warnings from different sources within about 0.6 s, unless a tested safe spot remains.
  3. Something to hit all the time: a partner that cannot be hurt must not block access to the boss.
  4. Every lasting hazard has a cap (count and seconds).
  5. An escape on foot at 190 px/s, both from 96 px (blade stance) and from far away.

---

## 6. What keeps a repeated boss fresh? And evidence against "more bosses"

### Takeaway
Variety helps, but quantity alone is not what people praise. Build variety, readable mastery and optional harder forms carry a small roster a long way.

### Cited findings
**For more variety**
- Hades threads: complaint that the same bosses return each run; one poster would take more merely good bosses over four repeated ones, another says 2-3 variants in fixed order get stale because so many clears are needed. [opinion] — [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/3805031043422111924)
- Absolum's review: levels and rewards almost the same each run, so it goes stale after a few; it asks for harder boss versions. [opinion] — [review](https://www.introvertsgamingguide.com/post/absolum-review-a-great-beat-em-up-with-a-terrible-structure)

**Against it**
- Same Hades thread: four very well designed bosses with opt-in upgraded forms beat many rare ones; weapon choice changes the fight more than the boss does. [opinion] — [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/3805031043422111924)
- A player finds Gungeon's bosses on one floor too alike to justify their number. [snippet, opinion] — found through the search on boss repetition; page not opened, no reliable link
- A roguelike developer doubts closed-arena bosses in the genre at all: one enemy offers fewer decisions than a group, so a win feels repetitive and a loss like an unfair skill check. He wants an ending built from the normal game, only heightened. [opinion, traditional roguelikes] — [gridbugs](https://www.gridbugs.org/boss-fights-in-traditional-roguelikes/)
- Supergiant removed a Hydra phase while making it faster: "faster though deadlier" in their words; that players liked it better is (not proven). [primary] — [patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- Hades is among the most acclaimed games here with the smallest roster in the table, so roster size is clearly not the deciding factor (my reading of the table).

### Inferences
- Order of effect per hour of work for us: opt-in mastery rewards → boss variants → elites with real affixes → a second boss per slot → mini-boss room → secret final boss.
- Randomness should sit **between** fights (which boss, which variant), not inside them. Delirium shows the cost of random form changes during a fight; our fixed decks and locked aim are right.

### Gaps
- I found no controlled study on boss variety and replay, no developer data on it, and no talk by Edmund McMillen, Vlambeer or Motion Twin on boss pools. The evidence here is practice plus opinion.
- Vampire Survivors: no reliable count or minute table could be opened. Bosses can drop a chest, and Death ends the run at 15 or 30 minutes. [snippet] — [Enemies](https://vampire-survivors.fandom.com/wiki/Enemies), [Pocket Gamer](https://www.pocketgamer.com/vampire-survivors/red-death)
- Halls of Torment: 4 bosses in each of three halls in an older guide; it has grown since. [snippet] — [PC Invasion](https://www.pcinvasion.com/?p=380733)

---

## 7. Comparison table

Sources as linked above. "?" = not found.

| Game | Boss slots per run | Choices per slot | Final boss | Second version of a boss | Elites / mini-bosses | Extra reward for skill or risk |
|---|---|---|---|---|---|---|
| Isaac: Rebirth (all DLC) | about 6-10, by route (my estimate, no source) | about 15-20 in chapter 1 | several fixed endings | champion colours after first Satan win; two bosses in one room | 5% champions, 20 mini-bosses | devil or angel room may open |
| Hades | 4 | 3 / 1 / 1 / 1 | fixed | Extreme Measures, 4 ranks | a few mini-bosses per region, optional or by chance | heat rewards |
| Hades II | 4 per route, 2 routes | 1 each | fixed per route | Vow of Rivals, 2+3+3+4 Fear | not researched | fear rewards |
| Enter the Gungeon | 5 | 3 / 3 / 3 / 3 / 1 | fixed, then optional pasts and Lich | jammed (health and damage only) | jammed enemies up to 50% | Master Round for no hit |
| Dead Cells | 2-3 (4 on some routes) | up to 4 | by route; true one at 5 cells | Boss Rush: one modified form for each of 12 | elites exist, not researched | legendary for no hit |
| Slay the Spire | 3 (+1 Heart) | 3 | seeded, then fixed Heart | second boss at Ascension 20 | 3 elites per act, 1 burning | relic per elite |
| Star of Providence | 5 | 4 / 4 / 4 / 4 / 1 | fixed | loop bosses | 1-3 required mini-bosses per floor | +2 HP or +5% damage |
| Nuclear Throne | 4, more in loops | 1 | fixed | loop × 2 Big Bandits, 4 loop bosses | ? | ? |
| Risk of Rain 2 | 1 per stage | pool per stage | fixed | elite bosses | tier 1: 3-5 × health; tier 2: 18 × | shrine: +100% items |
| Brotato | 1 (2 on danger 5) | 2 per zone | random of 2 | both at once, each about 105% of base health after the danger modifier | 24 elites, up to 3 per run | legendary crate |
| **Our game** | 3, then endless | **1** | fixed | numbers only | 4 traits, 1 without effect; elites from floor 8 | none |

---

## 8. What this means for a game like ours

All proposals are original inferences from the above. Effort is relative to this code base: **S** up to about half a day with the agent, **M** one to two days, **L** three days and more, including tests and measuring. These are estimates, not measured.
Free time ends on 4 January, so the realistic basket is the first block plus one or two items from the second.

### Rules for all of them
- The choice comes from seed and floor only, through a **new named** `RunRng` stream, so existing streams do not shift. Never from the profile ("unseen first") or from unlocks, otherwise shared seeds and the Daily Rite differ between players.
- Changing the boss for an existing seed changes old runs. Save the chosen boss and variant id with the run, so Continue keeps it. Switch at a UTC day change and check whether the leaderboard needs a version mark. The server cannot be deployed by the agent.
- Boss ids are permanent; a variant gets its own permanent id (`veil_goliath.quenched`) for codex, stats and `BossRng`.
- `BalanceSheet.cs` reads a boss's place in `BossCatalog.All` as its floor. Give a boss an explicit floor slot before adding a fourth entry.
- Every variant passes `BossAudit` at all tiers and the bots with and without dash. On Normal, show variants only after the first win, or only from floor 4: a beginner needs the plain version first. Tie this to the run's mode, not to the profile, to keep seeds equal.

### High value, low effort: do first
| # | Idea | Effort | Why |
|---|---|---|---|
| 1 | **Unscathed reward.** Beat a boss without losing health: a small fixed extra (coins or a better pedestal), a line on the end screen, a codex mark per hero and boss. 3 bosses × 8 heroes = 24 goals | S | Gungeon and Dead Cells both do it; no new content; works for daily and endless |
| 2 | **Make champions real.** Give Plague its missing effect (a fading puddle with a cap). Turn Crimson and Zephyr from numbers into behaviour, for example a short warned lunge | S-M | Today one trait does nothing; Risk of Rain's affixes act in space |
| 3 | **Bring elites into the normal run.** One guaranteed two-trait elite on floor 2 or 3, announced, with a relic choice or key as reward; not on floor 1 | S-M | Now nobody sees them before floor 8; Brotato and the Spire announce and pay |
| 4 | **Endless bosses with one seeded "burden".** From floor 4 each boss carries one rule named on the intro card. Safe starters from existing parts: starts in phase 2; last move leaves a capped hazard; other deck order; longer Exposed but shorter rests | M | After floor 5 only numbers rise. Changes a rule, not a number |

### High value, medium effort: the core of real variety
| # | Idea | Effort | Why |
|---|---|---|---|
| 5 | **One alternative form per boss** (3 forms → 8 line-ups in a normal run). Each changes one sentence of the fight. Drafts: **Quenched Goliath**: the furnace is out; landings raise slag blocks instead of embers. They give cover from his fans, and his next leap shatters them. **Moulted Weaver**: leaves a husk that repeats her last move one beat later, with its own warning; breaking the husk feeds the Break meter. **Uncrowned Sovereign**: the crown hangs in the room as a second, slow source of rings; blades can parry it back, shots can push it | M each | Same method as Hades II and Dead Cells at a fraction of a new boss. Existing rigs, decks and sounds stay |
| 6 | **Vow of the bosses**, opt-in on Hard and Nightmare or as a run modifier: guarantees the alternative forms for more Soul Ash or score | S after 5 | Opt-in is how Hades gets hard variants accepted |
| 7 | **Marked elite room**: visible door sign, one elite with two helpers, one relic from two. Never on the only way to the boss | M-L | The Spire's 1 M runs fit "risk pays"; needs grid, both maps, generator and pinned seeds |
| 8 | **Boss trial** in the menu: any met boss and form, any hero, best time, no rewards that skip a run | M | Dead Cells' free mode; also a quick way to show the bosses at a presentation |

### Good, but expensive: one at most, after a playtest
| # | Idea | Effort | Why / risk |
|---|---|---|---|
| 9 | **A second boss for floor 1** (pool of 2). Floor 1 is played most often: all runs start there, and only a part reaches floor 3 | L | Existing bosses are about 650-930 lines plus 320-460 for the rig. Must play differently, e.g. a boss that holds ground and is circled, against the leaping Goliath |
| 10 | **The mini-boss already planned** (Crimson Prior): 25-35 s, single phase, own reward | L | The plan said 4 days; the art licence is open. With a drawn body it is safe |
| 11 | **Pair fight in endless** (floor 6 or 9): two weakened bosses with one shared "turn", so only one may start a warning at a time | L | Memorable, but overlapping warnings are hard to tune; Supergiant adjusted the timings of its version in a later patch |
| 12 | **Hidden last form of the Sovereign**, opened by a visible condition such as three Unscathed marks in one run; victory already counts before it | L | Small audience: only 20.8% of Gungeon owners have beaten the regular last boss. Never take life as an entrance fee |

### Do not do
- Random transformations during a fight (Delirium), or bosses chosen by the player's profile.
- Elites that reflect damage, cannot be hurt, or drain: they punish one half of the heroes.
- Variants made of more health. Our later fights are short, but longer is not better: Supergiant cut a phase, and in the small Cuphead study (4 bosses) health did not predict felt length.
- Ten shallow bosses. Three bosses with two honest forms each beat that for the same time.

### How to know it worked
- Bots: each form within ±25% of its base form's time, no-dash bot still alive on Normal, Unscathed possible for all 8 heroes (at least one clean bot run in 20).
- People: after three runs, ask "what was different about the boss?" If fewer than half can say it, the variant is only a number.
- Measure floors 4 to 9 again first. The existing numbers predate the hero powers.

### Suggested basket until 4 January
1, 2 and 3, then 5 for the Goliath alone. Playtest it, and only then make the other two forms, 4 and 6.

## 9. Fact check (2026-12-24)

A second pass tried to refute the claims that a plan would rest on. The note is complete; it does not break off.

| Claim | Result |
|---|---|
| Boss order, attack tiers, fight times (18.0 to 68.6 s, 39.6 to 145.2 s, 40.2 / 26.6 / 23.2 s) | Correct: code and `docs/boss-measurements.md` read again |
| "After floor 5 a boss only gains health" | Wrong: bullet speed and damage rise too. **Corrected** |
| Champion chance +1.5 points per floor | Incomplete: milestones add 3 points each. **Corrected** |
| Hades patched its three-sister fight several times | Wrong: patch 036 is, by its wording, about which sister appears in normal runs. Only one fix for the joint fight is listed. **Corrected** |
| Brotato: both bosses at 75% health | Misleading: +40% on that danger level gives about 105%. **Corrected** |
| Gungeon: 3 / 3 / 3 / 3 / 1 bosses, 7 secret, damage cap 25 to 70 over 3 s, Master Round | Correct. The 7 leave out the bosses of the character pasts. The cap is higher (30 to 80) in the current version |
| Gungeon jammed bosses 20 / 30 / 50% | Correct on a second reading of the table |
| Dead Cells Boss Rush: 12 bosses, 3 tiers, modified forms | Correct. Dracula counts twice (two forms); the Giant's start in phase 3 is unconfirmed. **Marked** |
| Hades II Vow of Rivals: changes per boss | Correct. The total of 12 Fear is agreed; the split 2 / 3 / 3 / 4 rests on one guide (not proven) |
| Slay the Spire: elites of winners and losers, 1,008,636 runs | Numbers correct: read in the thesis, table III. Correlation only |
| Slay the Spire: 3 bosses per act, two at Ascension 20, 3 elites, never twice in a row | Correct |
| Dead Cells: 2 s / 4 s / 1 s per kill | Correct. It is a target for normal enemies, not for bosses |
| Cuphead study: 41 people, fairness first | Correct: read in the paper. The part on health rests on 4 bosses. **Weakened** |
| Star of Providence: 35 bosses, 4 / 4 / 4 / 4 / 1 | Correct |
| Steam shares | Correct: all read again. They show who has *won* or done something, not who reached it |

**For the plan:** the claim that blades may win up to four times faster borrows a rule for normal enemies; for bosses it is our own judgement. Hades is now evidence for a boss draw with a guard against long gaps, which can be built from the seed alone within one run. Claims marked [snippet] and not listed here were not checked again.
