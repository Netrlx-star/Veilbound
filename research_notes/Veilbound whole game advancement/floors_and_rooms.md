# Floors and rooms: identity, variety, routes, secrets, events

Research date: 2026-12-24.

**How to read the evidence marks**
- No mark: the page was opened (through a tool that summarises pages, so exact wording was not checked).
- **[S]**: rests on a search result snippet only; the page itself was not opened or could not be.
- **[T]**: my own tally or arithmetic from a page or from our code.
- **[Code]**: read in this repo on 2026-12-24, nothing was run.

## 1. Where our floors stand today

### Takeaway
Our floors have the right skeleton (boss, treasure, shop and secret on every floor), but the ordinary room has almost no identity: 5 obstacle patterns shared by all chapters, enemies placed at random, one wave, no hazard. The chapter only changes how a room looks.

### Findings
- A floor has 6 to 10 rooms on a 9x9 grid, plus one secret room. Start, boss, treasure and shop come out of those, so 2 to 6 rooms are fights, 4 on average. [Code: `RoomManager.GenerateFloor`] [T]
- There are 5 layouts: open arena, four pillars, central cluster, corner pieces, two rock rows (`PerimeterPits` holds rocks, not pits). One is drawn evenly for each fight, whatever the chapter, with no check against repeats. [Code: `RoomLayoutGenerator`, `RoomManager.SpawnRoomContent`]
- **Repeats are the normal case.** With 5 layouts, the chance that no layout repeats on a floor is 80% with 2 fights, 48% with 3, 19% with 4, 4% with 5 and 0% with 6: about 30% overall if room counts are even. A three-floor run has about 12 fights and shows on average 4.7 of the 5 layouts, so one run shows nearly everything. [T]
- Enemies are drawn one by one from the floor's pool and stand at even random positions. Normal floor 1 has Slime and Fly only; floor 2 adds the Charger; floor 3 adds Chaser, Shooter and Turret. No authored groups, no second wave. [Code: `DifficultyScaler.GetAvailableEnemyPool`, `Room.SpawnEnemies`]
- Enemies are placed **before** the rocks and nothing compares the two, so a spawn point can lie inside a rock. Whether that shows in play was not tested. [Code]
- A search of the enemy scripts found no navigation or obstacle avoidance. Layouts with pockets could hold enemies fast. [Code]
- `RoomThemeType` chooses the look, the decoration and the torches. I found no rule that depends on it. Floors 4 and up use the floor 3 weights and the same three bosses in turn. [Code]
- Already there and useful: `RunRng.ForRoom` (one generator per room and purpose), `DoorTargetType` (a door knows what is behind it), `StepOn`, `Trapdoor`, cursed rooms (only Nightmare from floor 5), saved room drops, and `GetFloorChapter` names. [Code]

### Inference
- The cheapest large gain is not more floors. It is more *authored* ordinary rooms, authored enemy groups, and one rule per chapter.

## 2. Handmade or generated rooms

### Takeaway
The successful room-based games checked here build rooms by hand and let the algorithm choose and connect them. Pure generation works for some solo developers, but mostly in games without tight room fights.

### Findings
- **Dead Cells:** the lead designer describes six steps: fixed world layout, handmade room tiles, a graph per biome, random tiles that satisfy the graph, enemies by density (his invented example: 250 combat tiles at 1 per 5 tiles gives 50 monsters), loot. The team began with handmade levels; a generated prototype then gained replay value, but its level design became chaotic. His principle is to keep the algorithm's part small. — [Game Developer, 2017](https://www.gamedeveloper.com/design/building-the-level-design-of-a-procedurally-generated-metroidvania-a-hybrid-approach-)
- **Enter the Gungeon:** 4 to 8 floor graphs ("flows") per stage; nearly 300 rooms in the first stage's pool; the same room is avoided twice; special rooms are injected with a chance and conditions; secret rooms appear with 90%. — [Boris the Brave](https://www.boristhebrave.com/2019/07/28/dungeon-generation-in-enter-the-gungeon)
- The team said handmade rooms were more fun and fairer than generated ones, and that the generator came from trial and error. — [Game Developer Q&A](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)
- **The Binding of Isaac (original):** 174 normal rooms for the Basement, in easy, medium and hard pools; the first floor of a chapter draws easy and medium, the second medium and hard. — [Boris the Brave](https://www.boristhebrave.com/2020/09/12/dungeon-generation-in-binding-of-isaac)
- **Repentance:** the wiki lists 5,000+ new room designs. — [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Repentance) This is the scale of a long-lived series, not a target for one student.
- **Spelunky, the best example of much from little:** each of 4 room types has about 8 to 16 templates of 10x8 tiles. Inside are chance tiles (50% block, 33% spike, 25% push block), slots of 5x3 filled from a second small list, and random left-right mirroring. — [Kazemi](https://www.tinysubversions.com/spelunkyGen2/index.html)
- **Hades:** handmade chambers; the map is flipped so that you enter from the side you left by; small chambers come early in a biome and large ones late; foes prefer spawn points that match their type. — [level designer's thread](https://threadreaderapp.com/thread/1311777010239193088)
- **Rift Wizard (solo developer), the counterexample:** fully generated from 3 tile types, 1 to 5 seed steps, 0 to 10 modifiers, then a check for interest and one for connection. Beta players found the maps more interesting and more varied. — [Game Developer](https://gamedeveloper.com/design/generating-cool-levels-for-rift-wizard) It is a turn-based game, so this transfers only partly.
- **Nuclear Throne** uses a random walk that carves floors, according to other developers. — [IndieDB devlog](https://www.indiedb.com/news/devlog-221) [S]. Vlambeer's own post could not be opened.
- **Unexplored** builds floors from loops: 24 cycle types and about 5,000 rewrite rules. Much of the variety is hand-coded cases. — [Boris the Brave](https://www.boristhebrave.com/2021/04/10/dungeon-generation-in-unexplored/)
- **Why more randomness is not more variety:** a paper building on Kate Compton's "oatmeal" idea argues that random combination makes the output space huge at no cost while adding no design knowledge, and names templates mixed with small randomness as a remedy. — [arXiv 2305.02131](https://ar5iv.labs.arxiv.org/html/2305.02131)
- **Templates have a limit too:** The Dungeoning's developer writes that players come to recognise a finite set of templates over many sessions. — [Game Developer](https://gamedeveloper.com/design/procedural-level-generation-in-the-dungeoning)
- **Subaeria:** every room has 4 entry points; curated enemy groups beat pure chance; every room must be solvable by movement alone; test tools early. — [Game Developer](https://gamedeveloper.com/design/rogue-like-and-level-design)
- **Monolith:** the same room plays differently by entry side and weapon, so rooms and builds multiply each other. — [Game Developer](https://gamedeveloper.com/design/mixing-bullet-hell-shmup-with-roguelike-in-team-d-13-s-i-monolith-i-) [S]

### Inferences
- Pool size matters against the number of rooms *seen*. If a run shows 12 fights, 5 layouts give about 4.7 different ones, 20 give 9.2 and 40 give 10.5; with a "not twice per run" rule, 20 or more always give 12. [T]
- 15 to 20 layouts per chapter, mirrored, with chance tiles and 2 or 3 slots, is a realistic Spelunky-sized goal. Hundreds are not needed.
- Our rooms all have centred doors, so mirroring on both axes is safe and turns an asymmetric layout into 4.

### Gaps
- No official number of Hades chambers. One fan page says about 30 layouts per biome without a source: [saschb2b](https://saschb2b.github.io/game-mechanics/games/hades/chamber-and-paths). Treat as unconfirmed.

## 3. Biomes with their own rules, and hazards

### Takeaway
A biome is remembered for one rule that changes how you move or fight. Good hazards are neutral, readable and secondary to the enemies. Developers repeatedly soften them after release.

### Findings
- **Hades, one idea per biome:** Tartarus is walled in, which is forgiving and feeds wall slams; Asphodel is islands in magma; Elysium is about things that come back (pillars, traps, foes); Styx is small single-wave rooms in wings where you push your luck. — [designer's thread](https://threadreaderapp.com/thread/1311777010239193088)
- In the same thread: traps are neutral, supplement the encounter and never carry it. In Asphodel they start calm and grow as waves fall. The hard part was letting every enemy cross the magma; in the end each got its own way.
- Hades' traps hurt enemies much more than the hero. — [Hades wiki](https://hades.fandom.com/wiki/Unblockable) [S]
- Hades later reduced magma damage *to foes* in Asphodel. — [High Speed Update notes](https://supergiantgames.com/blog/hades-the-high-speed-update-patch-notes) So a neutral hazard can also become too strong a weapon.
- Hades II lowered the magma damage rate at 1.0 ([Deltia's Gaming](https://deltiasgaming.com/?p=355960) [S]) and later lengthened the visual warning before magma and fire hurt ([Maxroll](https://maxroll.gg/hades-2/news/warsong-update-patch-notes) [S]).
- A critic names the lava as a big part of why Asphodel's setups annoy. — [Destructoid](https://www.destructoid.com/?p=280761) [S]
- **Dead Cells:** the same basic hazards recur, and the biome's shape does the work: the Sewers are tight and limit jumping, the Ramparts are linear. — [Game Developer](https://www.gamedeveloper.com/design/building-the-level-design-of-a-procedurally-generated-metroidvania-a-hybrid-approach-). By the wiki's table, spikes occur in most biomes, toxic pools in the sewers, darkness in the Sepulcher, lava in the Cavern. — [Dead Cells wiki](https://deadcells.wiki.gg/wiki/Biomes)
- **Isaac's Downpour:** water in every room, hidden enemies seen by reflection, 23 enemy kinds, two items in the treasure room with one unknown. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Downpour) **Mines:** rail carts that carry enemies, thrown bombs, falling rocks. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Mines)
- **Gungeon:** tables to flip, barrels to roll, chandeliers to drop; later coffins and carts. — [Q&A](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-). 18.4% of owners have knocked 100 enemies into pits. — [Steam statistics](https://steamcommunity.com/stats/311690/achievements/)
- **Boss places:** in Hades one boss room shrinks as the fight goes on. — [designer's thread](https://threadreaderapp.com/thread/1311777010239193088)

### Evidence against "more hazards make better floors"
- **Curse of the Dead Gods** is built on traps, light and routes, yet one review finds the traps become predictable and the enemies blur together. — [RPGFan](https://rpgfan.com/review/curse-of-the-dead-gods) [S]
- **Isaac's floor curses:** forum players call the one that removes the map the most annoying, because it lengthens the run without challenge. — [Steam discussion](https://steamcommunity.com/app/250900/discussions/0/3068614788759140796) [S, a few voices]. At most a curse hits 1 floor in 5 on Normal and 1 in 3 on Hard. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Curses)
- **Brotato** has one rectangular arena. A review calls the missing variety a bummer but scores it 7.5/10 and cites about 2 million sales. — [CGMagazine](https://www.cgmagonline.com/review/game/brotato-pc-review/) Place variety is not a condition for success when builds carry the game. Ours is a room crawler, so its players look at rooms more.

### Inferences
- One hazard per chapter, done well, beats six. Split it into trigger, effect and recovery so the parts can be reused.
- Hazards that take away *information* (map, health, item names) are disliked; hazards that change *position* are the ones players use.

## 4. Routes and alternative floors

### Takeaway
A route choice works when both sides are visible, differ in kind and cost something. A free branch with a known best side is learned once and then ignored.

### Findings
- **Slay the Spire:** a 7x15 grid, 6 paths drawn upward, no crossing; floor 9 always treasure, floor 15 always rest; no elites or rests below floor 6; from a fork, the next rooms must differ in type. Monsters are 53% and elites 8%. From Ascension 1 the guide says 45% and 16% (not proven): the [wiki](https://slaythespire.wiki.gg/wiki/Elites) says elites become about 60% more common, which would be about 13%. — [fan guide](https://kosgames.com/slay-the-spire-map-generation-guide-26769/)
- **Does the path matter?** A study of 20,000 runs found that winners' paths held more uncertainty, in acts 2 and 3 but not in act 1. It is a correlation, and no effect size is given: with this many runs even a tiny difference is significant. — [arXiv 2504.03918](https://arxiv.org/html/2504.03918v1)
- **Slay the Spire 2:** each act slot draws one of two versions that differ in place, enemies, events and bosses; the studio's stated reason is more variety between runs. Only act 1 was to have both at the start of early access (a plan from September 2025; today's state was not checked). — [Mega Crit newsletter, Sept 2025](https://megacrit.com/news/2025-9-11-neowsletter-issue-14/)
- A 2026 patch prunes duplicate paths and straightens the map so that choices can be read. — [fan site on v101](https://sts2-calculator.pages.dev/v101-map-system-changes)
- **Isaac's alternative path** opens after the boss and costs a key ([Downpour](https://bindingofisaacrebirth.wiki.gg/wiki/Downpour)), then 2 bombs, then 2 full hearts ([Mines](https://bindingofisaacrebirth.wiki.gg/wiki/Mines)). It pays with a second item to choose from in treasure rooms. The price is a resource you already manage, and it rises.
- **Dead Cells:** 15 main and 4 boss biomes in the base game; a run visits one per level, so most of the content is unseen in any run. Timed doors reward speed (2 min early, 8 and later 26 min cumulative). — [wiki](https://deadcells.wiki.gg/wiki/Biomes)
- **What players reach:** 81.5% of owners have ever visited the Ramparts, but 52.3% the Ossuary and 42.2% the Ancient Sewers, which are alternatives at the same enemy tier. — [Steam statistics](https://steamcommunity.com/stats/588650/achievements/) Some routes need unlocks, so this measures access as well as taste.
- **Hades** has a fixed biome order: 81.7% escaped Tartarus, 72.0% Asphodel, 58.6% Elysium. — [Steam statistics](https://steamcommunity.com/stats/1145360/achievements/) Fixed order did not keep people away.
- **Hades II changes the structure, not only the look:** the Fields have a few huge chambers with several rewards ([Gamepressure](https://www.gamepressure.com/hades-2/fields-of-mourning/z01146d)); Ephyra is a hub with 7 to 9 paths and closes after six pylons, so you choose which rewards to skip ([Gamepressure](https://www.gamepressure.com/hades-2/city-of-ephyra/z611479)).
- **Absolum (2025), the warning:** one review says players learn the best path and never leave it, and that a secret chest always in the same place loses its joy ([AOL](https://www.aol.com/articles/absolum-review-130000097.html) [S]). Another reports new enemy groups and hazards in the same areas ([Gaming Trend](https://gamingtrend.com/reviews/absolum-review-the-pros-and-cons-of-immortality/) [S]).
- **Risk of Rain 2:** 16 main environments, each with three or more variations, most of which change one thing such as an open door. Some appear only after looping. — [wiki](https://riskofrain2.wiki.gg/wiki/Environments)

### Inferences
- An alternative version of floor 1 or 2 is worth more than a floor 4, because every run passes floor 1 and few reach late floors. Gungeon shows the drop: 20.8% of owners beat the fifth chamber's boss. — [Steam statistics](https://steamcommunity.com/stats/311690/achievements/)
- The cheapest honest fork is "two ways down after the boss": each shows its rule and its reward.

## 5. Special rooms, events, secrets

### Takeaway
Few room types with a clear price create most of the stories. The price is best paid in something the player already guards: health, keys, safety. Show the stakes.

### Findings: special rooms
- **Isaac's chances:** curse room 1/4 per floor (1/7 before Repentance), sacrifice or dice room 1/7 rising to about 36% at full health, library 1/20, mini-boss 1/4 (1/2 on floor 1), super secret room always. — [Level Generation](https://bindingofisaacrebirth.wiki.gg/wiki/Level_Generation) So a floor has fixed rooms plus a changing guest.
- **Curse room:** the door hurts on the way in and out; 31 standard layouts. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Curse_Room)
- **Sacrifice room:** a public ladder of rewards. The first two steps give nothing or a coin, the 6th can lead to an angel room, the 9th and 11th start a boss fight. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Sacrifice_Room)
- **Planetarium:** 1% base, about +20% for each skipped treasure room. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Planetarium) Giving something up becomes a plan.
- **Devil room:** deals cost 1 or 2 heart containers; not being hurt by the boss adds 35% to the chance, a floor without red damage 99%. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Devil_Room) Skill opens the offer.
- **Challenge room:** three waves (two in the boss version), and you must be healthy to be let in. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Challenge_Room)
- **Gungeon shrines:** each is one sentence. One heart container for +25% damage; three waves for a chest; one random good and one random bad effect. — [wiki](https://enterthegungeon.wiki.gg/wiki/Shrines)
- **Risk of Rain 2:** the mountain shrine costs nothing, adds 100% boss budget and one more item per player. — [wiki](https://riskofrain2.wiki.gg/wiki/Shrine_of_the_Mountain) The blood shrine turns 50% health into gold. — [wiki](https://riskofrain2.wiki.gg/wiki/Shrines)

### Findings: events
- Slay the Spire's list holds 51 events, 14 of them possible in every act [T]. — [Events List](https://slaythespire.wiki.gg/wiki/Events_List)
- **Big Fish:** heal a third, or +5 max health, or a relic with a curse. — [wiki](https://slaythespire.wiki.gg/wiki/Big_Fish)
- **Golden Idol:** take the relic, then pay with an injury card, 25% of max health as damage, or 8% max health for good. — [wiki](https://slaythespire.wiki.gg/wiki/Golden_Idol_(Event))
- **Dead Adventurer:** search up to three times; the elite returns with 25%, 50%, 75%. All three searches succeed 9.4% of the time. — [wiki](https://slaythespire.wiki.gg/wiki/Dead_Adventurer)
- "Unknown" rooms raise the chance of what has not come up and reset it when it does. — [wiki](https://slaythespire.wiki.gg/wiki/Map_Location) A simple guard against dry spells.

### Findings: secrets
- **Isaac:** the secret room usually touches 3 or 4 rooms, so a player can *work out* where it is. 39 standard layouts, 33 for the super secret room. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Secret_Room)
- **Gungeon:** a hidden floor needs 2 keys and a fireplace put out with water; an item from there opens the next hidden floor. — [guide](https://bloxodes.com/articles/enter-the-gungeon-secret-floors-guide), [wiki](https://enterthegungeon.wiki.gg/wiki/Abbey_of_the_True_Gun) [S]
- **Nuclear Throne:** 8 secret areas, opened by behaviour: open every chest before killing much, carry a cursed weapon, repair a car. — [fan wiki](https://idntg.pages.dev/areas/secret)
- **Hades' designers dropped** gold behind shiny walls and big rooms with scattered doors, since they fought the art and the pace; discovery moved into troves, wells, fishing and gates. — [designer's thread](https://threadreaderapp.com/thread/1311777010239193088) Only 25.0% of owners have fished in every region. — [Steam statistics](https://steamcommunity.com/stats/1145360/achievements/)

### Findings: walking back
- Dead Cells puts rewards in dead ends and portals along the way; Unexplored closes loops so the way back is new. — [Game Developer](https://gamedeveloper.com/design/unexplored-s-secret-cyclic-dungeon-generation-)

### Inference
- Secrets are cheap only when they reuse existing verbs (bomb, key, stand, wait). A whole secret floor is for the few who already love the game.

## 6. Comparison

| Game | Places | Rooms per floor | Authored rooms | What makes a place different | Routes | Risk rooms and events |
|---|---|---|---|---|---|---|
| **Ours** [Code] | 3 chapters, then the third again | 6–10 + secret | 5 layouts for all | look only | none | secret room with a cursed bargain; cursed room on Nightmare from floor 5 |
| Binding of Isaac | chapters with variants and 1.5–4.5 side chapters ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Alt_path)) | about 3.33 x depth + 5 or 6, at most 20 ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Level_Generation)) | 174 in the original Basement; 5,000+ added in Repentance | enemies, obstacles, water, carts | side path for a key, bombs, hearts | about 10 types with chances |
| Enter the Gungeon | 5 floors + secret ones | about 20 ([Wikipedia](https://en.wikipedia.org/wiki/Enter_the_Gungeon) [S]) | nearly 300 on stage 1 | objects to use, traps | hidden floors | 14 shrines [T] |
| Dead Cells | 15 + 4 boss (base) | graph per biome | tiles per biome, number not published | shape, density, enemies | one biome per level | cursed chests, timed doors |
| Hades | 4 regions | about 14 in Tartarus (fan figure) | not published | one principle each | doors show rewards | chaos and Erebus gates, troves |
| Hades II | 2 routes | Fields: a few huge ones; Ephyra: 7–9 paths | not published | the *structure* changes | two routes | similar |
| Slay the Spire | 3 acts + 1 | 15 floors per act | fights and events, not rooms | enemies, events | 6 drawn paths | 51 events [T] |
| Spelunky | 4x4 grid | 16 | 8–16 per room type | tiles, traps | path by digging | dead ends with treasure |
| Nuclear Throne | 7 areas + 8 secret | 3 or 1 levels per area ([wiki](https://idntg.pages.dev/areas) [S]) | none, random walk | enemies, openness | secret areas | vaults |
| Risk of Rain 2 | 16 main | open maps | 3+ variations each | one feature per variant | portals | about 12 shrines |
| Brotato | 1 arena | – | 1 | – | – | – |
| Halls of Torment | 6 stages ([Steam](https://store.steampowered.com/app/2218750) [S]) | open arenas | handmade | usable traps | – | – |

**Newer games as a warning (2025):** Steam reviewers of Rogue Loops tie the feeling of repetition to few enemies and few rooms per loop ([review summary](https://vaporlens.app/app/3275010/rogue_loops)); Deadzone: Rogue is criticised for recycled room and enemy layouts ([review summary](https://vaporlens.app/app/3228590/deadzone_rogue) [S]), while Game Informer still praises it for its shooting ([review](https://gameinformer.com/review/deadzone-rogue/rewarding-repetition) [S]). Both summaries are made by an automatic service.

## 7. How small teams get much from little

1. **Two-level templates.** Room plus slots plus chance tiles plus mirroring (Spelunky). 20 layouts x 4 mirrors x 3 slots with 5 fillings are 10,000 combinations on paper [T], but the player still feels about 20 rooms, so the 20 have to be good.
2. **Rooms times enemy groups.** The same layout with "two turrets and slimes" or "three chargers" is another problem. Subaeria's developer says random enemies, environments and weapon sets together make one level equal to more than 50; he names it as a testing burden ([source](https://gamedeveloper.com/design/rogue-like-and-level-design)).
3. **One rule per place** that touches everything already built.
4. **Variants that change one thing** (Risk of Rain 2).
5. **Bags instead of dice:** no repeats until the bag is empty, rising chances for what is missing.
6. **Special rooms as a price and a reward**, not as new mechanics.
7. **Unseen content:** draw one of two versions for a slot (Slay the Spire 2).

## 8. What this means for a game like ours

Value and effort are my judgement. S = small, about one commit; M = several commits with tests; L = a project of its own.

| # | Idea | Value | Effort | Why |
|---|---|---|---|---|
| 1 | **Room catalog:** 45–60 authored layouts as text grids in C# with permanent ids, chapter, difficulty, mirroring, chance tiles, spawn marks; never the same twice in a run | very high | M | 5 layouts are the weakest number in the comparison |
| 2 | **Safe spawns:** place rocks first, then enemies on free marks away from the door | high | S | today nothing stops an enemy from starting inside a rock |
| 3 | **Enemy groups:** 20–30 named groups by floor and theme, some rooms with a second wave | very high | M | multiplies with idea 1, needs no new art |
| 4 | **One rule per chapter** (below) | very high | M | chapters differ only in looks |
| 5 | **A guest room per floor** from a bag: trial, blood altar, gambler's shrine, quiet well | high | M | one surprise per floor with a clear price |
| 6 | **Two ways down** after the boss: each shows one rule and one reward | high | M | routes without a new map screen |
| 7 | **Endless floors remixed:** the seed picks chapter look, rule and one twist from floor 4 on | high | S–M after 4 | floors 4+ all look like floor 3 |
| 8 | **Events:** 10–12 short choices with visible odds | medium–high | M | much variety for text and one screen |
| 9 | **Doors that tell more:** a sign for trial, altar, champion | medium | S | `DoorTargetType` exists already |
| 10 | **A second version of floor 1** with its own rule, rooms and groups | high | L | every run passes floor 1; do it after 1, 3 and 4 |
| 11 | **Behaviour secrets:** 3–5 that reuse bomb, key, standing still | medium | S each | good stories, few see them |
| 12 | Fake room shapes with inner walls | medium | S in 1 | no camera work |
| 13 | Truly large rooms or an open hub floor | medium | L | camera, doors, minimap, saves, enemy ranges |
| 14 | A secret floor chain | low now | L | few players would reach it |

**Leave out:** curses that hide the map, health or items; full tile generation; loop grammars; permanent damage floors around enemies.

### Chapter rules to try (original proposals)
Each is neutral, slow, announced, and works against foes too.

- **Sunken Crypt, bone grates:** marked tiles rattle, then spikes rise briefly. Teaches luring. Calm at the start, awake after the first kill or wave.
- **Astral Sanctum, falling stars:** a circle on the floor, then an impact that hurts everyone and leaves a rock for a while. New cover for ranged heroes, a wall to pin foes for blades.
- **Veil Core, the tide:** a slow veil crosses the room on a fixed beat. Inside it, everyone deals and takes a little more. A choice of position instead of plain damage.

### Fairness rules that a test can check
- **Every layout, every door combination:** all doors, spawn marks and the centre connect by a path wide enough for the hero, without the dash.
- **Blade and ranged:** no turret or slow foe stands where a blade must stand in a hazard to reach it. No layout gives a ranged hero a spot that no foe can reach or shoot.
- **Normal:** each hazard can be left at walking speed within its warning time. Calculate it with the slowest hero.
- **Enemies without path finding:** use only convex rock groups at first, no U shapes. Add simple steering before mazes.
- **Hazards hurt foes more than the hero**, but not enough to clear a room alone. Hades had to correct both directions.
- **Not during bosses:** keep chapter hazards out of boss rooms, so `BossAudit` and the measured balance stay valid.
- **"Calm Picture"** must also cover hazard flashes.

### Seeds, saves, coins
- Draw layouts, groups and hazards from their own `RunRng.ForRoom` purposes ("layout", "squad", "hazard"), so that a later change in one doesn't move the others.
- Any change here gives old seeds other rooms. Room content is drawn on entry, so a run saved before an update would continue with new rooms. Save layout ids, or accept this once and say so. Release it at a UTC day change, or one Daily Rite would mix two versions.
- New room types need new grid numbers from 6 up; saves store the numbers, so they are permanent like ids.
- `RoomShare` divides the floor's purse by the rooms of type 1. A guest room that replaces a fight changes everyone's share. Add guest rooms on top of the fights, and keep at least 2 fights per floor.
- More rooms make runs longer. Isaac's early floors have 7 or 8 rooms in the original, so our 6–10 is already in the right range. Raise variety, not count.

### Suggested order until 4 January
1. Safe spawns, room catalog and its connection test (ideas 1, 2, 12).
2. Enemy groups and second waves (3), then measure the time per room again, since balance was tuned on random groups.
3. One chapter rule, the Crypt's, played by the user before the other two (4).
4. If there is time: one guest room (the trial) and the remix of the endless floors (5, 7).

Routes, events and a second floor 1 come after that. They multiply good rooms, and they can't hide weak ones.

### How to tell that it worked
- No layout twice in a run, over 1,000 generated runs.
- Shown a grey picture without colours, a player names the chapter from its rooms and rule.
- Foes killed by hazards per run: above zero for blade and ranged heroes, but a small part of all kills.
- Damage taken by blade and ranged heroes in each layout stays within an agreed distance. Layouts outside it are fixed or dropped.

## 9. Gaps and doubts
- No published numbers for how often players choose each route. The Steam achievement figures count owners who *ever* did something, and mix taste with unlocks.
- No official room counts for Hades, Hades II or Dead Cells. The Hades wiki could not be opened, nor could Vlambeer's post on level generation.
- Sources disagree on the first "unknown room" odds in Slay the Spire: shop 3% and treasure 2% in the [community analysis](https://lr.eu.psf.lt/r/slaythespire/comments/7w51qz/almost_everything_about_question_mark_nodes) [S]; the [paper](https://arxiv.org/html/2504.03918v1) lists 10, 2, 3, 20 and 65%, with elites included, which normal play doesn't have.
- Player opinions on curses, lava and route order come from a few posts. The [thread asking for alternative routes in Hades II](https://steamcommunity.com/app/1145350/discussions/0/4358998752032395437) is one person without replies.
- I found no study that measures how many room templates players need before they stop noticing repeats. The number of 45–60 is a judgement from the comparison.
- Nothing in our game was run: the spawn overlap, enemies stuck at rocks and the repeat rates come from reading code and arithmetic.
- Not checked: whether the server compares game versions for the Daily Rite.

## Fact check (2026-12-24)

A second pass tried to refute the claims that a plan would rest on. The note is complete; it does not break off.

| Claim | Result |
|---|---|
| 6 to 10 rooms, 5 layouts drawn evenly, rocks placed after the enemies | Correct: read again in the code |
| Repeat chances (80 / 48 / 19 / 4 / 0%) and 4.7 of 5 layouts per run; 9.2 of 20 and 10.5 of 40 | Correct: recalculated |
| Gungeon: 4 to 8 flows, nearly 300 rooms on stage 1, secret room 90% | Correct |
| Isaac: 174 Basement rooms, easy / medium / hard pools | Correct, for the original game |
| Isaac room chances | Correct for Repentance; the curse room was 1/7 before. **Clarified** |
| Spelunky: 8 to 16 templates of 10x8, chance tiles, 5x3 slots, mirroring | Correct. The source adds that the mirroring often goes unnoticed, because most rooms are symmetrical |
| Dead Cells: six steps, small part for the algorithm | Correct, but the history of the first version was wrong. **Corrected** |
| Hades: one idea per biome, neutral traps, own way across magma, shrinking boss room | Correct: thread by level designer Ed Gorinstein |
| Slay the Spire map rules | Correct in the fan guide, except that its 16% elites clash with the wiki. **Marked (not proven)** |
| 20,000 runs, uncertainty of paths | Correct; not proof that route choice causes wins |
| Slay the Spire 2: two versions per act | Correct as announced before release |
| Steam shares for Gungeon, Hades, Dead Cells | Correct: all read again on the pages |
| Risk of Rain 2: 16 environments, 3+ variations | As the wiki states, but its own stage lists show more entries than 16 |
| Subaeria: one level equals 50 | Not about enemy groups alone. **Corrected** |

**For the plan:** 15 to 20 layouts per chapter and 45 to 60 in all are judgements; no source gives a number at which players stop noticing repeats. The Spelunky point means that mirroring only helps if our layouts are asymmetric. Claims marked [S] and not listed here were not checked again.
