# Builds: relics, synergies, sets, active items and hero powers

Research date 2026-12-26, code read at `cd0377d`. The repo was only read: no build, no test, no game run.

**Marks.** [fact] = a page or our code says it. [opinion] = a player or reviewer. [guess] = mine. [sim] = my own simulation from the real item tables, not a measurement of play.
**How pages were read.** Through a fetch tool that summarises a page, so wording is paraphrased. [snippet] = only the search result was seen. Fan wikis and guides can lag behind patches.
**Already covered, not repeated here:** Gungeon's hidden weighting, Brotato's shop, rarity tables, choice overload, seeds. See `research_notes/Veilbound whole game advancement/build_variety.md` and `own_builds_items_economy.md`.

## 0. The short version

### Takeaway
Our relics add up instead of asking for decisions. A choice of two helps builds, but it also makes a damage-seeking player stronger, so the damage numbers must be tamed first or together with it. The best new content is relics that answer to the hero, and relics about position, time and space.

### Cited Findings
- 8 of our 51 relics are plain numbers, 25 are effects that work by themselves, and 18 (35%) change what the player does. My own sorting, table in section 6. [guess, based on `scripts/items/ItemData.cs`]
- Treasure rooms alone with a choice of two lift "any pair or set" from 10% to 20% of runs (treasure + boss relics), or from 30% to 39% (with the shop). The old report asked for exactly this number and set a gate of 8 points. **The gate is passed.** [sim]
- The same choice, used by someone who always takes the most damage, makes the median hero 23 to 24% stronger at boss 3 for the Wanderer and about 12% for the Bladesmith. The old report's limit was "bosses not more than 10% faster". **The limit is probably broken.** [sim, damage index, not fight time]
- A new profile is *stronger* than a complete one: median damage index at boss 3 for the Wanderer 2.25 against 1.66 (treasure, shop, boss). Its small pool is full of plain damage and extra shots. [sim]
- Two of the three hero-power relics planned for release 4 do little or nothing on many heroes (section 7). [fact, from `scripts/player/HeroPowers.cs`]

### Inferences
- "Too easy, the damage stacked up" fits the item math. It is one run, plus bots with random relics: weak evidence. Release 4 as written would make that worse, not better.
- Order I would take: (1) tame flat damage and extra shots, (2) choice of two with the "same role" rule, (3) hero-power relics with one line per hero, (4) six to eight relics about position, time, space and focus, (5) penances and Glutton's Oath, (6) hero rites and status reactions.

### Gaps
- Nobody has recorded real picks. The user's winning run had no Play Log, so its relics are unknown.

## 1. What share of items changes behaviour?

### Takeaway
There is no published figure. In the lists I could sort by hand, the rare "big" choices (weapon hammers) are a little more than half behaviour changes, while the ordinary upgrades are about one third. Our 35% is therefore normal for ordinary upgrades. We have the ordinary kind and almost no big kind.

### Cited Findings
- **Hades 2, Daedalus Hammers:** a guide lists 44. About 25 (a bit over half) change shape, target, movement or rhythm, such as strikes from behind, blades that return, or a held attack that disables the charged one. The sorting is mine, the list is an early-access state. — [GameRiv](https://gameriv.com/hades-2-all-daedalus-hammer-upgrades) [fact for the list, guess for the share]
- **Nuclear Throne:** of 26 ordinary mutations about 9 (a third) change what you do, e.g. damage by touching foes, fire rate that rises as health falls, breaking walls. One, Throne Butt, upgrades the character's own ability and so differs for every character. — [idntg mutations list](https://idntg.pages.dev/mutations) [fact for the list, guess for the share]
- **Isaac, Birthright:** one single item with a different effect for each character, usually strengthening what that character is about (one gets a choice of two on each item, one a wider beam, one a higher damage cap). — [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Birthright) [fact]. Together with Throne Butt this is a precedent in two games for "one relic, eight effects".
- **Ravenswatch 1.6 (October 2026):** the makers replaced talents that reset cooldowns because they were not exciting and overlapped with magical objects that do the same. More than 50 talents were changed. — [patch notes, copied by Perfectly Nintendo](https://www.perfectly-nintendo.com/?p=628588) [fact]
- **Astral Ascent (2023):** after hearing that varied builds were hard to make, the team removed about 40 auras with little synergy, wrote about 250 new ones and added new elemental effects. — [developer updates on BackerKit](https://astral-ascent.backerkit.com/hosted_preorders/project_updates?page=7) [fact]
- **Gungeon:** synergies came because players found too many guns too simple or too alike. — [Dave Crooks, htxt](https://htxt.co.za/?p=163920) [fact]
- A player of Deep Rock Galactic: Rogue Core asks for unique upgrades instead of small percentages. — [Steam thread](https://steamcommunity.com/app/2605790/discussions/0/4358997997658938531) [opinion, snippet]
- Patrick Casey: a small pool is enough when each item meets the world in several ways, and good items should have a possible downside. — [Game Developer](https://www.gamedeveloper.com/design/roguelike-item-orthogonality) [opinion of a developer]

### Inferences
- Aim for about half of the relics changing decisions, with at most three pure numbers. That can be done mostly by *changing* Commons, so the pool hardly grows.
- Ravenswatch gives a useful test: no hero-power relic may do what an ordinary relic already does.

### Gaps
- My shares are rough counts and depend on where one draws the line. A second person would get other numbers.

## 2. How do games offer choice, and what does it do to run power?

### Takeaway
Three options, take one, is the common form. Choice raises power for players who look for power. Games that add choice or synergies therefore also raise foe health, make rerolls dearer, or attach a drawback.

### Cited Findings
- Hades 2: a god shows three or more boons, you take one; one boon per slot, and a new one for a used slot replaces the old. — [Fextralife wiki](https://hades2.wiki.fextralife.com/Boon) [fact]. The slot rule itself limits stacking.
- Slay the Spire: a boss offers three relics, you take one. — [wiki](https://slaythespire.wiki.gg/wiki/Relics) [fact]
- **Astral Ascent raised enemy health to balance its new synergies**, halved a bonus for four matching gambits from +100% to +50%, and cut gambit drops and slot unlocks. — [developer updates](https://astral-ascent.backerkit.com/hosted_preorders/project_updates?page=7) [fact]. This is the closest parallel to our situation.
- Dead Cells made shop rerolls free, up to 5, each raising prices by 40% of the base price. — [patch 19](https://dead-cells.com/patchnotes/19) [fact]
- Risk of Rain 2: about the Shrine of Order, which reshuffles items, a player warns that a reliable version would become the default purchase and end in an unkillable hero; others like the rare gamble. — [Steam](https://steamcommunity.com/app/632360/discussions/0/1693843461182418622) [opinion]
- Hades 2 raised the offer rate of duo boons after feedback. — [ComicBook on the patch notes](https://comicbook.com/gaming/news/hades-2-third-early-access-update-patch-notes/) [fact]. A guide gives a 12% base chance, 20% in some encounters, and says you must already hold a fitting boon from both gods. — [RogueRanker](https://rogueranker.com/hades-2-duo-boons/) [fan guide; other guides give other numbers]

**Our own simulation** [sim]. Real tables from the source, 8,000 to 20,000 runs per row, three floors, Luck 0, the player takes everything, the third boss's relic not counted. "Power" is a rough single-target damage index (1.00 = bare hero) when entering boss 3. It ignores the boss guard, defence, crowds and aim. Hit shares are my guesses (second parallel shot 90%, spread shots 50%, returning sickle x1.6).

| Treasure + shop + boss relics, all unlocked | Any pair or set | Wanderer, median (top 10%) | Bladesmith, median |
|---|---|---|---|
| one item, as today | 30% | 1.66 (2.9) | 1.45 |
| choice of 2 in treasure rooms, player looks for pairs | 39% | 1.72 (3.0) | not run |
| the same, player looks for damage | 31% | 2.05 (3.8) | 1.62 |
| the same, "one attack relic and one other" | 35% | **2.86 (5.1)** | **1.97** |
| the same, **both of the same role** | 32% (41% looking for pairs) | **1.81 (3.4)** | **1.56** |
| choice of 2 also from bosses, not two stat relics, looks for pairs | 48% | 1.73 | not run |
| same role, treasure and boss, looks for damage | 33% | 1.90 (3.6) | 1.64 |

- With treasure and boss relics only: 10% today, 20% with a choice in treasure rooms, about 30% with a choice in both. The one-item rows match the two older simulations (10%, and 30% against their 33%), which supports the copy of the tables.

### Inferences
- **Don't offer "one attack, one utility".** The project's older note suggested it (`research_notes/Veilbound content expansion plan/item_design_pools_synergies.md`, Inferences, "choice of 2"). It guarantees an attack relic in every pair, and a damage seeker takes it every time.
- **Offer two relics of the same role** (two attack, or two of the rest). The question becomes "which kind of attack?" and pairs still rise by about 11 points.
- Even so the damage rises by 8 to 9% at the median. That needs the numbers in section 5.
- Two is still right for our pool. Three in treasure rooms gave the Wanderer 2.40 at the median.

### Gaps
- No game publishes what a third option does to win rates. Real players are between "looks for pairs" and "looks for damage".

## 3. How is a build made visible and namable, and how are synergies discovered?

### Takeaway
Name it at the moment it forms, show partners before the pick, and link a relic to the hero, whom the player already "has".

### Cited Findings
- Gungeon shows a blue arrow over the hero and the synergy's name at pickup, and its book outlines partners of the chosen item. — [wiki](https://enterthegungeon.wiki.gg/wiki/Synergies) [fact]
- Isaac's 16 transformations need three items of a group and many change the body or grant flight. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Transformations) [fact]
- Hades 2 has Infusion boons that switch on once enough boons of one element are held; one guide's example needs 3 of Fire. — [Maxroll](https://maxroll.gg/hades-2/guides/hades-2-boons-and-gods-guide) [snippet]. Another guide stresses that elements do nothing until such a boon is held. — [Dot Esports](https://dotesports.com/hades/news/how-elemental-essences-work-in-hades-2) [snippet]
- Astral Ascent: the upgrades' icons became visible even while closed, to make building faster, and an upgrader improves the *same* aura instead of giving a random one. — [developer updates](https://astral-ascent.backerkit.com/hosted_preorders/project_updates?page=7) [fact]
- Noita: a reviewer praises the freedom to combine spells but says the game explains it badly, so learning is slow. — [GameSpot](https://www.gamespot.com/reviews/noita-review/1900-6417589/) [opinion, snippet]
- **Ours:** since release 1 the card near a free item names the pairs and the sets it would help (`ItemPedestal.cs`, `CardFor`). The report's weakness 5 is therefore solved. What is missing is the hero: no pair names one. [fact]

### Inferences
- **Hero rites** (section 8, C) are the cheapest way to more synergies, because half of the pair is always owned and the name can stand on the hero's page from the start.
- A rite tied to one Uncommon relic would be met in only 6% of runs (11% with a choice of two). **With three possible partners it is 17%, and 27% with a choice of two** [sim]. So let each rite accept any of three relics.
- Name the build on the death and victory screen: the first completed set, else the last pair, else the rite, else hero plus the most common tag ("a Frost Wanderer"). Small, no balance risk. [guess]

### Gaps
- I found no developer source on how many Gungeon or Hades players ever notice a synergy.

## 4. Which trade-off and cursed items do people really take?

### Takeaway
People take a price they can plan around and avoid one that takes control away or grows by itself. Clear, one-sentence trades work best.

### Cited Findings
- **Slay the Spire:** 12 of 30 boss relics have an explicit drawback, 11 of the 19 open to every class. The pattern is nearly always the same: +1 energy, and one part of the game is closed (no gold, no potions, no resting, foes' plans hidden, six cards a turn). — [wiki relic list](https://slaythespire.wiki.gg/wiki/Relics_List) [fact, my count]
- **Risk of Rain 2 lunar items:** one author would take Shaped Glass (double damage, half health, only one copy) and Gesture of the Drowned (equipment twice as often, but it fires by itself), and avoids Egocentrism (eats your other items) and Purity (makes every roll worse). — [games.gg](https://games.gg/risk-of-rain-2/guides/risk-of-rain-2-all-lunar-items-the-full-list-of-25-and-which-id-take/) [opinion]. A search overview adds that one guide calls Shaped Glass risky for close fighters and that one review finds Gesture not worth it; it did not make clear which page says the first. [opinion, snippet, exact source not verified]
- Its stacking is exponential: a second copy gives four times the damage. — [wiki](https://riskofrain2.wiki.gg/wiki/Item_Stacking) [fact]
- **Curse of the Dead Gods:** curses come by themselves as corruption fills, and a boss kill removes one. A reviewer finds them more important for builds than weapon perks, but uneven and sometimes frustrating. — [Inverse](https://www.inverse.com/gaming/curse-of-the-dead-gods-review) [opinion]
- A guide recommends curses with a use: enemies that explode in chains, a longer dodge window without stamina back, less damage paid in gold. — [Gameranx](https://gameranx.com/features/id/302133/article/curse-of-the-dead-gods-curses-you-need-to-use/) [opinion]
- **Dead Cells:** players of 2017 and 2018 called the cursed chest and sword not worth one-hit death, partly because the reward was weak then. — [GameSkinny](https://www.gameskinny.com/tips/dead-cells-opening-the-cursed-chest-isnt-worth-it/), [Steam](https://steamcommunity.com/app/588650/discussions/0/1742229167227855401) [opinion, snippet, old]

### Inferences
- Ours: Bargain of Bones, Blindfold Veil and Ember Covenant follow the good pattern. Hollowed Heart is only a number, and free for the Vow-Keeper and Tithe Warden because their hearts are locked (`own_builds_items_economy.md`, 4.5).
- A price that makes the *game* harder instead of the hero weaker fits "too easy" best: see Glutton's Oath.
- Never "your shots cost health": it hits one attack style and the two heroes with almost no health.

### Gaps
- No pick-rate data for any of these games was found. The evidence is guides and reviews, written by experienced players.

## 5. What are the pitfalls of stacking, and what does it mean for our numbers?

### Takeaway
Additive bonuses that each multiply with the next kind (damage x rate x shots) run away. Games use curves, one bonus per slot, and shorter status effects. Our two largest leaks are extra shots at full damage and flat damage on small base values.

### Cited Findings
- **Isaac** puts ordinary damage-ups under a square root: 3.50 becomes 5.19 with one +1 and 6.45 with two. Its x1.5 multipliers don't stack with each other. — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Damage) [fact]
- **Risk of Rain 2** uses 1 - 1/(1 + a·n) for block chance, so ten copies of a "15%" item give 60%. — [wiki](https://riskofrain2.wiki.gg/wiki/Item_Stacking) [fact]
- **Dead Cells 19** lowered the chance of bonus-damage affixes, because every item seemed to have three or four status synergies; it allowed at most two such affixes per item, gave each of four damage-over-time effects its own job, and added diminishing returns on freeze, stun and slow. — [patch notes](https://dead-cells.com/patchnotes/19) [fact]
- **Mega Crit** compares the average win rate of decks with a card against the overall average, enjoys broken finds, but weakens a card when its synergy makes other plans pointless. — [Automaton on the team's Reddit AMA](https://automaton-media.com/articles/newsjp/slay-the-spire-2-20260227-424878/) [fact]. For the first game, endless turns are what they work hardest to keep rare. — [Game Developer](https://gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder) [fact]
- **LocalThunk:** a too strong joker eats the strategies next to it; most fixes are one number. — [Rogueliker](https://rogueliker.com/balatro-interview/) [fact]
- **Ours** [fact, computed]: Twin Prism gives the Wanderer 2 shots of 4.5 instead of one of 4.0, so x2.25 if both land, from an *Uncommon*. For a blade it only widens the arc by 30 degrees and adds 0.5 damage. Quickening Shard takes 0.10 s off 0.36 s, which is +38% rate. Foes gain about 31% health by floor 3.

**Proposed numbers** (ids stay, only values change):

| Relic | Today | Proposed |
|---|---|---|
| Veil Tear | +1.5 damage | +20% damage (section 8 adds a rule) |
| Heavy Reliquary | +1 damage, shots 10% slower | +25% damage, attacks 10% slower |
| Ghost Needle | +0.8 damage, +120 range | +12% damage, +100 range |
| Death Scythe | +1 damage, pierce | +12% damage, pierce |
| Solar Core, Viper Fang, Wraithglass Lens | +0.8, +0.5, +0.3 | +5% each |
| Quickening Shard | -0.10 s | -15% delay |
| Twin Prism | 2 shots at full damage, +0.5 | 2 shots at 65% each; blades: arc +30 degrees and +15% damage |
| Trinity Core | 3 shots at full, -0.04 s | 3 shots at 50% each; blades: arc +60 degrees and +20% damage |
| Both (Prism Storm) | 5 shots, faster | 4 to 5 shots at 45% each, no extra rate |

[sim] Effect on the damage index at boss 3, treasure + shop + boss:

| | Wanderer today | proposed | Bladesmith today | proposed |
|---|---|---|---|---|
| all unlocked, one item | 1.66 (top 10%: 2.9) | 1.36 (1.9) | 1.45 | 1.32 |
| new profile, one item | 2.25 (4.6) | 1.56 (2.3) | 1.72 | 1.43 |
| all unlocked, choice of 2, same role, damage seeker | 1.81 (3.4) | 1.43 (2.0) | 1.56 | 1.42 |
| new profile, the same | 2.72 (5.5) | 1.71 (2.5) | 1.88 | 1.57 |

### Inferences
- With both changes a player who chooses well is still weaker than a player who takes what comes today, and the gap between tears and blades nearly closes. That is the strongest argument for doing them together.
- Then foe health can be judged on its own. This note does not propose foe or boss health; another researcher covers that.
- Guard rails for every new relic: damage as a share of the hero's damage, never flat; proc coefficient 0; counts instead of chance; a visible cap; nothing that multiplies with *all three* of damage, rate and shots.
- The new Twin Prism and Trinity values for blades (+15%, +20%) and the extra rules of section 8 (first hit, wall, distance) are not in the simulation, so the "proposed" columns are a little too low, most of all for blades.

### Gaps
- All of this must be measured with the boss bots. The index is not a fight time: against the bots' Sovereign (46 > 26 s with relics) even the guard changes the result.

## 6. Our 51 relics, one by one

### Takeaway
The dull ones are mostly the Commons, which are also what new players and the shop show. The build-defining ones are often blade-blind or never named. Whole roles are empty: hero power, parry and near misses, bombs as a weapon, holding back, focus against spread, and choice between rooms.

### Cited Findings
From `scripts/items/ItemData.cs`, `ItemEffects.cs`, `ProjectileBehaviours.cs` and `docs/balance.md`. N = number, A = works by itself, D = changes decisions. The verdicts are mine. [guess]

| Relic | Kind | Verdict |
|---|---|---|
| Veil Tear | N | Dull. Give it a rule (R1) |
| Quickening Shard | N | Keep as one of three pure numbers, in percent. Nothing for the Pyre's fireball: let it cut the charge by 10% |
| Astral Boots | N | Keep. Half of Wind Walker and Veilwalker |
| Soul Vessel | N | Keep. Does nothing for the two heroes with locked hearts |
| Heavy Reliquary | N | Dull. Give it the wall (R2) |
| Ghost Needle | N | Dull. Reward distance (R3) |
| Lucky Knucklebone | N | Nearly invisible, about 0.4 Rares a run. Change (R4) |
| Hollowed Heart | N, curse | The dullest curse, and free for two heroes. For them the price should be 1 Ward or 10 coins |
| Twin Prism | A | Strongest per rarity for tears, weak for blades. Section 5 |
| Trinity Core | A | The same |
| Death Scythe | A | Solid, carries three links |
| Hollow Comet | A | Makes aiming easier, so good for beginners. Keep |
| Splinterglass | A | Fine. Bone and glass theme, nothing against a lone boss |
| Viper Fang | A | A weaker Solar Core. Let the poison jump on death; that is its job in Dead Cells too |
| Solar Core | A | Fine, the centre of the fire builds |
| Frost Needle | A | Fine, but it alone enables Hymn and Lance |
| Thorned Rosary | A | Wasted on the Bladesmith, whose blade already bleeds. Rite fixes it |
| Stormglass Vial | A | Wasted against a lone boss; half wasted on the Stormcantor |
| Witchfire Wick | A | Good, visible |
| Carrion Moths | A | Good, visible |
| Ossuary Drum | A | 10% is hardly noticed. Every 6th kill instead: same rate, can be planned |
| Bloodlust Sigil | A | Ends with the room, so it never helps at a boss. Fine as it is |
| Executioner's Brand | A | Good for bosses, no decision |
| Vampiric Thorn | A | Weak next to Rally: about two half hearts in a run of 49 kills, one of them late |
| Candle Ward | A | Strong and simple. Keep |
| Bone Cage | A | Fine |
| Gargoyle Pup | A | +35% damage at every range. Strongest familiar |
| Lingering Shade | A | Fine, unlinked. Pair with Gravecall Horn |
| Grave Moth | A | Comfort |
| Lantern Wisp | A | Too weak for a secret room. Move it to the shop |
| Sermon Bell | A | Good and loud. Shows its count nowhere |
| Warden's Keyring | A | Two keys and nothing to open. Change (R5) |
| Pact of Hunger | A, curse | Fair trade, but dead for heroes with locked hearts |
| Rubber Core | D | Walls become tools. Defines a build |
| Wraithglass Lens | D | Shoot from behind stones. Better since rooms have drawn stones. Unlinked |
| Swelling Ember | D | Rewards distance |
| Returning Sickle | D | Rewards moving to steer the way back. Rare without a link |
| Gravebloom Seed | D | Rewards missing on purpose. Odd, good |
| Winter's Hymn | D | Good focus relic. **Ignores the Vow-Keeper's own chill** (`HasRelicSlow`), so the frost hero can't use the frost relic alone |
| Orbiting Skull | D | Positioning, blocks shots. Good |
| Spectral Blade | D | Rewards closeness. Rare without a link |
| Bramble Mail | D | Asks for contact, but contact costs half a heart. Works with Wards only |
| Shroud of Ash | D | The only dash relic for everyone |
| Last Vigil | D | A build of its own, but always on for the Vow-Keeper and Tithe Warden |
| Gilded Edge | D | Needs 75 coins for +1.5. Change with R6 |
| Tithe Purse | D | Can't earn back its price in three floors. Change (R6) |
| Gravedigger's Spade | D | Good. Needs bombs to be more than keys to walls |
| Blindfold Veil | D, curse | Defines a build |
| Gambler's Eye | D, curse | Good for the coin build |
| Bargain of Bones | D, curse | Good, needs better active items |
| Ember Covenant | D, curse | Good. On the Pyre only the price is new |

Sum: 8 N, 25 A, 18 D.

- **Build-defining today:** Rubber Core, Returning Sickle, Gravebloom, Blindfold Veil, Last Vigil, Frost Needle with Ghost Needle, Solar Core with the fire family.
- **Empty roles:** hero power 0 relics; near miss, parry 0; bomb as a weapon 0; waiting before a strike 0; "one foe" against "many foes" 0; time 1 active item, space 0; a price paid by harder foes 0.
- **Active items:** most are emergency buttons. The Hourglass still says "freeze" (`ActiveItemData.cs`), which the earlier note found to be a slow.

### Inferences
- Every one of the plain Commons can carry one rule without becoming longer than one sentence.

### Gaps
- Judged from code. Which of these feel good can only be answered by playing.

## 7. Is release 4 of the old report still right?

### Takeaway
Yes in direction, no in detail. Step 4.1 needs a step before it and another pair rule. Step 4.3 must be redesigned.

### Cited Findings
- **4.1, one of two:** its gate (8 points more runs with a pair) is met: +9 to +10 [sim]. Its limit (10% faster bosses) is probably not: +23% damage index for a Wanderer who takes the stronger item, +12% for a Bladesmith [sim]. "At most one only raises a number" does not help against that: the free choice and this rule both gave about 2.05 to 2.08.
- **4.2, the win is safe:** nothing found against it. It has no effect on builds. Keep it as its own commit, with the user's yes.
- **4.3, `impatient_rosary` ("one count less")** [fact, computed from `HeroPowers.cs`]: the Stormcantor and the Pyre have no count, so nothing happens. Wanderer +2% damage. Bladesmith +19%, Vow-Keeper +10%, Tithe Warden +10%, Mummer with a blade +17%. So: nothing for ranged heroes, a lot for blades.
- **4.3, `long_memory` ("counts don't fade")**: only Rupture, Icebreak and Reckoning count on foes (`CountsOnFoes`). For five of eight heroes it does nothing.
- **4.3, `echoing_vow`**: good idea. It adds nothing against a lone boss, so it doesn't feed "too easy".
- **Status reactions:** agreed, with cooldowns (section 8, D). Dead Cells' trouble with "everything fits everything" is the warning. — [patch 19](https://dead-cells.com/patchnotes/19)
- **"Many new relics" were rejected because they thin out pairs.** Confirmed: 11 new treasure relics without links lower pairs or sets from 39-40% to 35% (choice of two); nine new pairs bring it back to 41% [sim]. So new relics are fine if links come with them.

### Inferences
New shape of release 4:

| Step | Content | Size | Seeds |
|---|---|---|---|
| 4.0 | Percent damage, shares for extra shots, repairs (Hymn, Last Vigil, Hollowed Heart). Measure with the bots | small to medium | same items, but fights end differently |
| 4.1 | Two relics of the same role, the other crumbles | medium | break |
| 4.2 | Safe win | medium | no |
| 4.3 | Four hero-power relics with a line per hero | large | break, together with 4.1 |
| 4.4 | Six to eight relics from section 8, nine pairs | large | the same break |
| 4.5 | Penances, Glutton's Oath, hero rites, reactions | large, in parts | second break only if the pool changes |

Release 4.1, 4.3 and 4.4 change the pool or the draws. One dungeon version for all of them keeps the number of seed breaks at one.

### Gaps
- Whether the choice also makes the *median* bot faster is unknown until the bots get a chooser.

## 8. Concrete designs

### Takeaway
26 designs (11 of them changes to existing items, 15 new), eight hero rites, three reactions and nine pairs. Four are Time or Space, as the user wished. None needs the dash on Normal, none uses chance during a fight.

### Cited Findings
Nothing in this section is sourced except where noted. All of it is my design [guess], checked against the code for a place to hook in. Shares are of the hero's damage. "Boss" says what a lone boss feels, because that is where relics stacked up. Effort S = up to half a day, M = one to two days, L = more, with tests.

**A. Changes to existing relics (ids stay)**

| # | Relic | New rule | Boss | Effort |
|---|---|---|---|---|
| R1 | Veil Tear (C) | +20% damage. Your first hit on a foe at full health deals +50% | +20%, once more | S |
| R2 | Heavy Reliquary (C) | +25% damage, attacks 10% slower. A foe you push into a wall or stone takes 60%, once a second per foe | only +25% -10% | M |
| R3 | Ghost Needle (U) | +12% damage, +100 range. +25% to foes more than 200 px away; blades: to foes in the outer third of the arc | yes, if you keep the distance | S |
| R4 | Lucky Knucklebone (C) | Luck +2, and one of the two treasure relics is always Uncommon or better | none | S, after 4.1 |
| R5 | Warden's Keyring (C, shop) | +2 keys. Once per treasure room, a key changes both relics. Seeded: `items_reroll`, floor, room | none | M, after 4.1 |
| R6 | Tithe Purse (C, shop) | Each relic you leave behind pays 3 coins, a Rare 6. Usurer's Blade: 5 and 9 | none | S, after 4.1 |
| R7 | Twin Prism, Trinity Core | Shares of damage, section 5 | less than today | S |
| R8 | Winter's Hymn (U) | The Vow-Keeper's chill counts too. Third hit freezes 1.5 s, then that foe is immune for 4 s | own freeze rule stays | S |
| R9 | Ossuary Drum (U) | Every 6th kill explodes, 150%, 72 px. The skull icon shows the count | none | S |
| R10 | Last Vigil (C) | At 1 heart or less **and with no Ward, or under 8 coins for the Tithe Warden** | as today | S |
| R11 | Hourglass of Time (active) | Text tells the truth: "slows all foes for 4 s". No stronger effect | - | S |

**B. New relics and items**

| # | Name, proposed id | Rarity, pool | Rule | Serves | Boss | Effort |
|---|---|---|---|---|---|---|
| 1 | **Impatient Rosary** `impatient_rosary` | U, Treasure | The hero power comes sooner, but smaller. One line per hero, table below | all eight | about 0 to +5% | M |
| 2 | **Echoing Vow** `echoing_vow` | U, Treasure | The power also strikes the nearest other foe within 120 px for half | all eight | nothing | M |
| 3 | **Bated Breath** `bated_breath` | U, Treasure | Hold your attack for 1.2 s: the next one sets the power off at once. A glow shows it. At most every 3 s | all; rewards stepping back and reading a warning. Replaces `long_memory` | small, it costs attacks | M |
| 4 | **Borrowed Mask** `borrowed_mask` | R, Treasure | On each floor you also carry another hero's power, at half strength, with its colour and sound. The seed picks it, never twice the same in a run | everyone who likes heroes and elements; the showpiece | +5 to 10% | L |
| 5 | **Beads of the Near Miss** `near_miss_beads` | U, Treasure | A foe's shot that passes within 28 px without hitting adds a bead. At 6 beads the next attack rings out: 100% damage in 90 px, and shots inside vanish. Only from shots that fly on their own, one bead each | blades and tears alike; the brave | about +5% | M |
| 6 | **Saint of Powder** `powder_saint` | U, Treasure and Shop | A bomb's blast sets off your hero power on each foe it hits. If it kills two or more, you get it back, once a room | bombs as a weapon; every hero | one power per bomb | M |
| 7 | **The Second Hand** `second_hand` (Time) | R, Treasure | Every 4th attack happens again 0.9 s later, from where you stood, at 60% | plan your steps, crossfire | up to +15% if the boss stays there | M |
| 8 | **Folded Veil** `folded_veil` (Space) | U, Treasure | A shot that hits the room's outer wall comes back in on the opposite side, once, at 70%. Blades: through the Blade Echo | Wanderer, Stormcantor, Sundered | misses may hit | M |
| 9 | **Still Point** `still_point` (Space) | U, Treasure | A kill leaves a well for 1.5 s that draws foes within 90 px. One at a time, every 3 s. Never pulls bosses or Turrets, never through stones | blades, Pyre, all bursts | nothing | M |
| 10 | **Broken Sundial** `broken_sundial` (Time, active) | R, Treasure and Secret, 4 rooms | Press: a mark stays where you are. Press again within 5 s: you are back there with the health you had, at most one heart more than now. No return: nothing happens, the charge is spent | a safe try at something risky | saves up to one heart | M |
| 11 | **Black Thread** `black_thread` | U, Treasure | The first foe you hit in a room is bound: +40% to it, -20% to all others. When it dies the thread jumps to the next one you hit. Bosses: +10% | focus; Bladesmith, Vow-Keeper, Winter's Hymn | +10% | S |
| 12 | **Crowded Psalm** `crowded_psalm` | C, Treasure | +6% damage for each living foe beyond the first, at most +30% | the opposite of 11: leave the small ones alive | nothing alone | S |
| 13 | **Penance of Lead** `penance_of_lead` | U, Shrine | Three won fights at -15% speed. Then for good: the dash holds two charges | movers | none | M |
| 14 | **Penance of Ash** `penance_of_ash` | U, Shrine | Three won fights without Rally. Then Rally lasts 5 s. Tithe Warden: coins lost to hits can be won back for 5 s | blades, Bloodsworn | survival | M |
| 15 | **Glutton's Oath** `gluttons_oath` | U, Shrine | You may take **both** relics of a treasure pair. Each time, every foe and boss from then on has +12% health, at most +36%. The HUD shows the sum | exactly those who like stacking: they pay for it with a harder game | pays for itself | M, after 4.1 |

Impatient Rosary, line per hero (today's value first):

| Hero | Today | With the relic |
|---|---|---|
| Wanderer | every 4th attack, x1.25, pierces 1 | every 3rd, pierces 2 |
| Bladesmith | 3rd hit bursts for 12 | 2nd hit for 9 (+5% in all) |
| Pyre Acolyte | fireball after 0.8 s, x3 | after 0.6 s, x2.5 |
| Vow-Keeper | 4th hit for 13 | 3rd for 10 |
| Mummer | every 3rd hit, 10 (or 30%) | every 2nd, 7 (or 20%) |
| Stormcantor | arc to one foe, else 25% more | arc to two foes for 35% each, alone still 25% |
| Tithe Warden | every 5th hit, 3 coins of 6 | every 4th, 3 coins of 5 |
| Sundered | 3 marks for 12 | 2 marks for 9 |

Echoing Vow needs two readings: Burn jumps to the nearest foe that isn't burning, once per foe; the Stormcantor's arc goes on to a third foe for half.

**C. Hero rites** (hero + any one of three relics; shown on the hero's page and the item card)

| Hero | Relics | Rite | Effect |
|---|---|---|---|
| Wanderer | Splinterglass, Hollow Comet, Folded Veil | Falling Stars | the Bright Star breaks into 3 small homing stars of 20% |
| Bladesmith | Thorned Rosary, Bloodlust Sigil, Black Thread | Open Vein | a Rupture leaves one bleed stack on the nearest other foe |
| Pyre Acolyte | Frost Needle, Swelling Ember, Witchfire Wick | White Steam | the fireball's burst wipes out foes' shots within 80 px |
| Vow-Keeper | Winter's Hymn, Frost Needle, Candle Ward | Black Ice | a broken Ward chills all foes within 120 px for 2 s, bosses excepted |
| Mummer | Carrion Moths, Lingering Shade, Lantern Wisp | Masquerade | every 3rd wisp is a ghost ally for 3 s |
| Stormcantor | Stormglass Vial, Rubber Core, Sermon Bell | Thunderhead | the 5th arc in a row without being hit strikes all foes within 100 px for 50% |
| Tithe Warden | Gilded Edge, Tithe Purse, Gambler's Eye | Blood Money | a kill by a thrown coin gives 1 coin back, at most 3 a room |
| Sundered | Returning Sickle, Spectral Blade, Shroud of Ash | Two Halves | a form change makes the next hit count as both forms |

**D. Status reactions** (every hero can meet them; a reaction never sets off another; proc coefficient 0; 3 s wait per foe, 8 s per boss)

| Name | Needs | Effect |
|---|---|---|
| Scald | burn on a foe slowed by a relic or chill | both end, 120% damage in 60 px |
| Blight | third bleed on a poisoned foe | besides the Rupture, the poison spreads within 90 px at its remaining time |
| Shatterbolt | a lightning arc on a frozen foe | the ice ends, the arc jumps on to two more foes for 50% |

**E. New pairs** (needed so that new relics don't thin out synergies): Folded Veil + Rubber Core "Endless Hall" (the first bounce goes through the wall and keeps its bounce) · Second Hand + Hourglass "Stopped Clock" (during the Hourglass every attack repeats) · Still Point + Ossuary Drum "Mass Grave" (the Drum's 6th kill always leaves a well first) · Black Thread + Executioner's Brand "Sentence" (the bound foe is executed from 30%; bosses stay at 20%) · Near Miss + Mirror of Rebuke "Returned Prayer" (6 beads also give the Mirror a charge, once a room) · Saint of Powder + Gravedigger's Spade "Quarry" (stones blown up throw 6 shards of 40%) · Returning Sickle + Spectral Blade "Harvest Moon" (the ghost sword flies out with every 5th shot) · Lingering Shade + Gravecall Horn "Long Procession" (ghosts stay twice as long, still at most 6) · Crowded Psalm + Carrion Moths "Swarm Song" (each living moth counts as a foe for the Psalm).

### Inferences
- **First batch, the best value:** 4.0 numbers, choice of two with the same role, then Black Thread, Crowded Psalm, Folded Veil, Second Hand, Echoing Vow, Impatient Rosary and Glutton's Oath. They cover focus, crowd, space, time, power and price. Crowded Psalm, Echoing Vow and Impatient Rosary give a lone boss almost nothing; Black Thread and the Second Hand are the two to watch (+10% and up to +15%).
- **Second batch:** Bated Breath, Still Point, Near Miss, Saint of Powder, penances, rites. **Last, if there is time before the hand-in:** Borrowed Mask, Sundial, reactions.
- The Borrowed Mask uses effects, colours and sounds of all eight heroes that already exist. It is also the best single thing to show an examiner. The hard part: `HeroPowers` reads one element per attack, and counts must be kept apart and saved.
- Checks per relic: one blade, one ranged hero, the Pyre, the Vow-Keeper, the Tithe Warden; same seed twice; a bot fight with and without; save and continue with a running penance, thread or bead count.
- Existing items still roll on Godot's global random stream (`GD.Randf` in `ItemEffects.cs`, for the Rosary, Drum, Moths and Cracked Bell). New ones should count instead. R9 removes one of these rolls.

### Gaps
- None of the numbers has been tried. Percentages for bosses are arithmetic, not bot fights.
- Folded Veil and Still Point could confuse the eye in full rooms. Try them first with the two effect settings the game has.
- Near-miss detection for up to 120 bullets each frame should be cheap, but the frame limit on the weak laptop is not measured.

## 9. What stays uncertain

### Takeaway
The direction is well supported by other games. The size of every number is not.

### Cited Findings
- "Too easy" rests on one winning run without a log and on bots that take two random relics a floor. [fact, `vault/04_Roadmap.md`]

### Inferences
- The simulation is good at "how often is a pair met" (it repeats two older ones) and weak at "how strong is the hero" (my hit shares, no guard, no crowd, no defence).

### Gaps
- Pages that refused reading: Fandom, Prima, Destructoid, Game8, Mobalytics. The PC Gamer text on Hades 2's reworked boons was cut off. For Curse of the Dead Gods, Astral Ascent and Ravenswatch I found no design talk, only updates, patch notes, reviews and guides.
- No developer source on Risk of Rain 2's stacking intent was found, only the wiki's formulas.
- Not found anywhere: share of runs with a synergy, pick rates of cursed items, effect of a second option on win rate.
- The simulation scripts are in the session scratchpad (`C:/Users/nsarh/AppData/Local/Temp/claude/s/725961786906/scratchpad/builds/`, `sim.js` to `sim3.js`) and will be cleaned up. They read the catalogs from the source, so they can be run again or moved to `tests/`.
