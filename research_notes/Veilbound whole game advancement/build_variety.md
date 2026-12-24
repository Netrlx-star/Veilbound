# Build variety: relics, synergies, pools, choice, rerolls and bargains

Research date: 2026-12-24. Read-only for the game: no build, test or run was made.

**How far to trust a line**
- No mark: I read the page itself.
- **[snippet]**: only a search result was read, the page was not opened or was cut off. Weaker.
- **[opinion]**: a player, a reviewer or a forum.
- **[own]**: our own code, or a calculation of mine from it. Not a measurement of real play.
- Wiki numbers are written by fans and can lag behind patches.

Pages that did not open: the Fandom wikis (Hades, Slay the Spire) refuse automated reading; several PC Gamer and GamesRadar pages were cut off; the GDC video on Slay the Spire was only read through a third-party summary. An older note in this repo covers basics that are not repeated here: `research_notes/Veilbound content expansion plan/item_design_pools_synergies.md`.

## The short version

1. **Our weak point is meeting synergies, not the number of relics.** By my simulation of our real tables, a three-floor run that takes every treasure, shop and boss relic completes a named pair in about 1 of 3 runs and a set in about 1 of 50. [own]
2. **Offering two relics and letting the hero take one** lifts that to about 55% and 9%. It is also the main tool of nearly every game compared here. [own]
3. **Enter the Gungeon solves the same problem in secret:** items that fit what you hold are weighted up, about 1.8 to 6 times before the first synergy, then hardly at all.
4. **Flat bonuses are not only dull, they are uneven across our heroes:** +1.5 damage is +63% for the Stormcantor and +19% for the Vow-Keeper. [own]
5. **"Perfect balance" is not the goal the developers name.** They want no option that makes the others pointless. Rare, hard-to-build overpowered runs are welcome.

## 1. Where our game stands

### Takeaway
There are enough relics for a small game. But every item room shows a single relic, hints appear only at the last step, and sets are almost out of reach within three floors.

### Findings from our own code [own]
- 51 relics (45 ordinary, 6 curses), 12 active items, 6 trinkets, 5 Omens, 15 pairs and 4 sets of "any 3" (`scripts/items/ItemData.cs`, `SynergyData.cs`, `docs/balance.md`).
- Every floor has one treasure room, one shop relic, one secret room relic and one boss relic. Each is **one item, take it or leave it** (`RoomManager.cs`).
- 25% of pedestals hold an active item. There is one slot for those, so a second one replaces the first.
- 12 of the 45 ordinary relics are in no pair or set: Veil Tear, Soul Vessel, Wraithglass Lens, Heavy Reliquary, Winter's Hymn, Lucky Knucklebone, Returning Sickle, Lingering Shade, Bramble Mail, Gravedigger's Spade, Warden's Keyring, Spectral Blade. Two of them are Rare.
- The pedestal shows a synergy badge **only when the relic completes it now**. "1 of 3" and "pairs with X" appear only later, in the pause menu (`ItemPedestal.cs`, `PauseMenu.cs`).
- The only reroll in a run is the Rite Candle, a Rare active item from the secret pool.
- The random streams are seeded with FNV-1a and drawn from Godot's generator, separately per system and room (`RunRng.cs`). See section 6 for why that matters.

### Simulation [own]
I copied the draw rules of `ItemPool.cs` (rarity by floor, 25% actives, no repeats, fallback to the treasure pool) and drew 8,000 runs per row. "Choose 2" means two relics are shown and the player takes the one that helps a synergy most. "Weight" makes items that share a synergy with something held more likely within the rolled rarity.

Assumptions: everything unlocked, Luck 0, the player takes something every time and can always pay. Curses and trinkets are left out, so Tolling Dusk can't form. Real runs will have fewer relics, but real players also skip.

| Three floors | Relic pickups | At least one pair | At least one set |
|---|---|---|---|
| Treasure + boss, today's rules | 6 | 13% | 2% |
| Treasure + shop + boss, **today's rules** | 9 | **33%** | **2%** |
| the same, weight x2 | 9 | 45% | 5% |
| the same, weight x4 | 9 | 59% | 11% |
| the same, **choose 2** | 9 | **55%** | **9%** |
| the same, choose 2 and weight x2 | 9 | 68% | 17% |
| the same, choose 3 | 9 | 69% | 20% |
| with the secret room too, today's rules | 12 | 47% | 17% |
| with the secret room too, choose 2 | 12 | 72% | 42% |

- Over six floors (treasure, shop, boss) today's rules give 84% and 23%. So **sets are a feature of endless mode, not of the normal run**.
- After floor 1 a pair exists in about 3% of runs. The first floor never shows what synergies are.
- With sets at 2 members instead of 3, 31% of runs would form one (choose 1) and 50% (choose 2).
- A **new profile** has 26 ordinary relics unlocked. There, 2.8 of 6.8 relics taken are plain stat relics (41%); with everything unlocked it is 1.8 (26%). **New players, and whoever judges the game after a few runs, see the dullest version of the pool.**

### Gaps
- Nobody has recorded what real players pick, skip or buy. Everything here assumes a player who takes all.

## 2. How other games compare

### Takeaway
Every game that is praised for its builds gives the player a way to steer: a choice of 3 or 4, a reroll, a lock, a weighting, or a trade. The Binding of Isaac steers least, and it pays for that with hundreds of items and with players who restart.

### Table

| Game | Choice per reward | Size | Rarity numbers | How the player or the game steers |
|---|---|---|---|---|
| **Binding of Isaac** (Repentance) | usually 1; always 2 on the alternative path, one of them hidden [T1] | item total grew 341 → 436 → 547 → 719 [U1] | hidden quality 0 to 4 [Q1]; most items have weight 1, weaker or stronger ones 0.5 or 0.2 [P1] | rerolls, deals for hearts, 16 transformations at 3 items of a group each, duplicates mostly count since Repentance [TR] |
| **Hades 1 and 2** | 3 or more, take 1 [H2] | not found | base odds not found; in the first game upgrades add up to +20% Epic [HM, snippet] | the door shows the next reward; duo and legendary boons need certain boons first [H1]; keepsakes pull a chosen god |
| **Slay the Spire** | card rewards show 3 [AN]; boss relic 1 of 3 [SR] | 180 relics (counted from the wiki list) [SR] | cards: 60 / 37 / 3, elites 50 / 40 / 10 [SC]; relics 50 / 33 / 17 from most sources, chests differ by size [SR] | skipping; the rare chance grows by 1% for each common card seen [SC] |
| **Enter the Gungeon** | chests: 1 | several hundred synergies listed [GS] | floor 1 chests D 42.5, C 35, B 15, A 5, S 2.5%; floor 5 0 / 10 / 42.5 / 35 / 12.5% (one of two tables, the page does not say clearly which applies) [GC] | hidden synergy weighting (section 3) |
| **Risk of Rain 2** | chest: 1 | wiki states 232 items and 46 equipment [RI] | small chest 79.2 / 19.8 / 0.99%, large chest 0 / 80 / 20% [RC] | item stacking without a limit; an optional mode lets you choose every item of the rolled rarity [RA] |
| **Nuclear Throne** | 4 mutations [NT] | 26 regular ones, 29 with special ones [NT] | none | usually 8 mutations in a run, then a special one for the character [NT] |
| **Vampire Survivors** | 3, or 4 with Luck [VS] | not looked up | Luck decides the 4th option [VS] | at most 6 weapons and 6 passives [VS]; reroll, skip, banish, up to 10 each [VG, snippet, maybe outdated] |
| **Brotato** | 4 shop slots, 35% weapons, 65% items; waves 1-2 guarantee 2 weapons, waves 3-5 one [B1] | 287 items [B2] | tier 4 from wave 8 on, +0.23% a wave, at most 8% [B1] | rerolls that get dearer, free locks, weapons of your own kind favoured [B1] |
| **Dead Cells** | swap weapons any time | 50 weapons at the time of the article [D1] | not found | shop rerolls: up to 5, free, but each raises prices [D2] |
| **Halls of Torment** | not found | store page: 74 abilities and upgrades, 30 artifacts, 1000+ traits [HT, snippet] | not found | traits on level-up |
| **BALL x PIT** (2025) | not found | 60+ balls [BP, snippet] | not found | any two maxed balls fuse, only certain ones evolve [BP, snippet] |
| **Ours** [own] | **1** | 45 relics, 6 curses, 12 actives | 70 / 25 / 5 → 50 / 35 / 15 → 30 / 45 / 25 | skip; 1 reroll item; one ware at half price; up to 5 relics sealed out of the pool with Soul Ash |

Sources: [T1](https://bindingofisaacrebirth.wiki.gg/wiki/Treasure_Room) · [U1](https://urflow.bearblog.dev/roguelites-the-binding-of-isaac) · [Q1](https://bindingofisaacrebirth.wiki.gg/wiki/Item_Quality) · [P1](https://bindingofisaacrebirth.wiki.gg/wiki/Item_Pool) · [TR](https://bindingofisaacrebirth.wiki.gg/wiki/Transformations) · [H1](https://hades.wiki.fextralife.com/Boons) · [H2](https://hades2.wiki.fextralife.com/Boon) · [HM](https://segmentnext.com/hades-mirror-of-night-upgrades-guide) · [AN](https://aeau.github.io/assets/papers/2023/andersson2023-cog03.pdf) · [SC](https://slaythespire.wiki.gg/wiki/Cards) · [SR](https://slaythespire.wiki.gg/wiki/Relics) · [GS](https://enterthegungeon.wiki.gg/wiki/Synergies) · [GC](https://enterthegungeon.wiki.gg/wiki/Chests) · [RI](https://riskofrain2.wiki.gg/wiki/Items) · [RC](https://riskofrain2.wiki.gg/wiki/Chests) · [RA](https://riskofrain2.wiki.gg/wiki/Artifacts) · [NT](https://idntg.pages.dev/mutations) · [VS](https://vampire.survivors.wiki/w/Level_up) · [VG](https://gamepur.com/?p=354223) · [B1](https://brotato.wiki.spellsandguns.com/Shop) · [B2](https://brotato.wiki.spellsandguns.com/Items) · [D1](https://www.gamedeveloper.com/design/designing-each-of-the-50-weapons-in-i-dead-cells-i-to-feel-distinctive) · [D2](https://dead-cells.com/patchnotes/19) · [HT](https://store.steampowered.com/app/2218750) · [BP](https://store.steampowered.com/app/2062430/BALL_x_PIT/)

### Inferences
- Our rarity curve is generous. Floor 1 is close to Slay the Spire's cards, floor 3 with 25% Rare is far above Gungeon's floor 3 or Brotato's cap of 8%. With only 7 Rare relics in the treasure pool this is fine for three floors, but endless mode uses them up.
- Total item count does not predict steering. Nuclear Throne gets by with 26 mutations because it shows 4 at a time: about 32 offers and 8 picks a run. Ours shows about 9 to 12 and offers no comparison.

## 3. Synergies: how games make sure they are met

### Takeaway
Hoping for luck is the exception. Gungeon weights fitting items in secret, Hades checks conditions and has raised the odds, and Brotato favours the weapon type you hold. All of them also tell the player.

### Cited findings
- Gungeon multiplies the loot weight of an item that fits something you hold. Before the first synergy it is about x6 on a fresh save, falling to about x1.8 as the player reaches later floors. After one synergy it is x1.12, after two x1.03. It works on top of quality. — [Gungeon wiki, Synergies](https://enterthegungeon.wiki.gg/wiki/Synergies)
- So the help is strongest for beginners and aims at **one** synergy a run, not at many. (My reading of the same table.)
- The same page reports a developer saying that synergies were deliberately given to weaker guns and items, to make finding those exciting. — [Gungeon wiki, Synergies](https://enterthegungeon.wiki.gg/wiki/Synergies)
- Dodge Roll added synergies because players found too many guns too simple or too alike. — [Hypertext interview](https://htxt.co.za/?p=163920)
- Gungeon shows an arrow over the hero when a synergy forms, and its item book outlines the items that fit together. — [Gungeon wiki, Synergies](https://enterthegungeon.wiki.gg/wiki/Synergies)
- The third big Hades 2 early-access patch said many duo boons and some legendary ones should be offered more often, after community feedback. No percentages were given. — [ComicBook on the patch notes](https://comicbook.com/gaming/news/hades-2-third-early-access-update-patch-notes/)
- Brotato: when a shop slot is a weapon, 20% are the same weapon you hold, 15% the same class, 65% anything. In waves 1 to 5 the class chance gets 15, 12, 9, 6 and 3 points on top. — [Brotato wiki, Shop](https://brotato.wiki.spellsandguns.com/Shop)
- Isaac asks for three items of a group for each of its 16 transformations (in the current Repentance versions duplicates count too, with two exceptions), and gives most of them a new look and a real power such as flight. — [Isaac wiki, Transformations](https://bindingofisaacrebirth.wiki.gg/wiki/Transformations)
- A 2025 paper defines synergy as a set worth something other than the sum of its parts, and warns that testing all sets by hand is impossible for big pools. It tells designers to pick a measure and test the likely sets first. It is a theory paper without players. — [Kritz and Gaina](https://arxiv.org/html/2502.10304v1)

### Against the popular view
- **"Synergies must be found by luck, or they aren't special."** Gungeon's hidden weighting and the Hades 2 patch say the makers themselves found luck alone too thin.
- **"More items means more variety."** One critic argues that every weak item added to a pool makes a good one rarer, and that Isaac players avoided unlocking things to keep the pool clean. [opinion] — [urflow blog](https://urflow.bearblog.dev/roguelites-the-binding-of-isaac). Dead Cells players have asked for years to switch unlocked items off. [opinion, snippet] — [Steam thread](https://steamcommunity.com/app/588650/discussions/3/1621724915796861021)
- **But cutting the pool is no answer either:** Mega Crit tried a smaller card pool for Slay the Spire 2 and playtesters rejected it. [headline and pull quote only] — [PC Gamer](https://www.pcgamer.com/games/roguelike/slay-the-spire-2-dev-says-an-early-idea-was-to-actually-reduce-the-card-pool-but-players-hated-it-we-need-new-stuff/)

### Inferences
- We have 45 relics and one offer at a time, so new relics **lower** the chance of any given pair. New content should come with links to what exists, or with better steering first.

### Gaps
- No source states in how many runs a synergy forms in any of these games. My 33% can't be compared with a real figure from elsewhere.

## 4. Choice, drafting and rerolls

### Takeaway
A choice of 2 to 4 is normal and safe. Rerolls work when they cost something that rises. Full free choice makes runs alike.

### Cited findings
- **More choice is not automatically worse.** A meta-analysis of 50 experiments (5,036 people) found an average choice-overload effect near zero. — [Scheibehenne et al. 2010, snippet](https://abcwest.cogs.indiana.edu/pmwiki/pdf/scheibehenne.options.2010.pdf)
- A later one (99 observations, 7,202 people) found that it does appear under certain conditions, and that the overall effect is significant once these are taken into account: complex options, a hard decision, unsure preferences, and the goal of the choice. — [Chernev et al. 2015, snippet](https://www.kellogg.northwestern.edu/faculty/research/detail/2015/when-product-assortment-leads-to-choice-overload-a-conceptual)
- Both are mostly about consumer goods, not games. For us they say: two or three **short, readable** options are no risk; long texts for unsure beginners could be.
- Brotato's rerolls start at 0.75 x wave plus a step of 0.40 x wave (rounded down, at least 1), and each further one costs one step more. Locked wares keep their price. — [Brotato wiki, Shop](https://brotato.wiki.spellsandguns.com/Shop). A search excerpt showed other factors (1.0 and 0.5), probably an older version.
- Dead Cells made shop rerolls free up to 5 times, but each one raises the prices by 40% of the base price (update 19, May 2020). — [Dead Cells patch notes](https://dead-cells.com/patchnotes/19)
- Hades 2 players complained that weapon upgrades, the strongest and rarest choice, could not be rerolled; a run gets only about two. Others answered that free rerolls there would make runs too easy. Suggested middle way: a higher price. [opinion] — [Steam thread, 52 comments](https://steamcommunity.com/app/1145350/discussions/0/4358999171577648319)
- **Total choice flattens runs.** Risk of Rain 2 has an optional mode in which you choose every item of the rolled rarity. Some players call those runs samey or trivially easy, others their best run. [opinion, snippet] — [Steam](https://steamcommunity.com/app/632360/discussions/0/2141966124563908123), [TV Tropes](https://tvtropes.org/pmwiki/pmwiki.php/GameBreaker/RiskOfRain2)
- Isaac's alternative path shows two relics but hides one behind a question mark: known against unknown. — [Isaac wiki, Treasure Room](https://bindingofisaacrebirth.wiki.gg/wiki/Treasure_Room)
- Slay the Spire's developers moved nearly all randomness to **before** the decision because luck after it felt bad, and they give a starting bonus only to those who reached the first boss last time, against restarting. — [Andersson et al. 2023](https://aeau.github.io/assets/papers/2023/andersson2023-cog03.pdf)

### Bad-luck protection
- Slay the Spire: the rare chance starts 5 points **below** its base, rises by 1 point per common card seen, and falls back after a rare. — [Slay the Spire wiki, Cards](https://slaythespire.wiki.gg/wiki/Cards)
- Isaac's critics name the opposite as its main flaw: a strong start against a weak one can differ by half an hour or more, so people restart. [opinion] — [urflow blog](https://urflow.bearblog.dev/roguelites-the-binding-of-isaac)

### Inferences
- A pair of relics with a take-one rule is the right size for us. Three would give more synergies (69% against 55%) but would use the 45 relics up quickly: at 3 offers from 3 sources a floor, 27 leave the pool in three floors.

## 5. Dull numbers

### Takeaway
A number is fine if it changes what the player does. Good games either curve the numbers, make them conditional, or tie a price to them.

### Cited findings
- An essay gives a usable test: a higher number is worth having only if it changes how you play, for example when a foe suddenly dies in one hit instead of two. Counterexample: foes whose health rises along with your damage. [opinion] — [Escapist](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/)
- Players in several forums call bare stat upgrades the most boring kind. [opinion, snippet, no survey] — [r/roguelites](https://redlib.reallyaweso.me/r/roguelites/comments/17u524f/i_really_hate_meta_progression_in_modern/k91vvvx/?context=3), [Rogue Core thread](https://steamcommunity.com/app/2605790/discussions/0/4358997997658938531)
- Isaac puts damage bonuses under a square root: from 3.50, the first +1 gives about 5.19 and the second about 6.45. The third is worth less again. — [Isaac wiki, Damage](https://bindingofisaacrebirth.wiki.gg/wiki/Damage)
- Risk of Rain 2 uses three curves. Attack speed is linear (+15% each). Block chance is hyperbolic: 1 - 1/(1 + 0.15 x n), so one copy is 13% and ten are 60%. Shaped Glass is exponential: each copy doubles damage and halves health. — [RoR2 wiki, Item Stacking](https://riskofrain2.wiki.gg/wiki/Item_Stacking)
- Dead Cells changed damage mutations from flat to percent so that they stay useful, and gave each damage-over-time effect its own role (not proven: not found when the page was checked again). It also lowered the chance of bonus-damage affixes because everything seemed to fit with everything. — [Dead Cells patch notes](https://dead-cells.com/patchnotes/19)
- Hopoo starts each item with a purpose and looks for a decision in it. Example: healing orbs that lie on the ground, so the player chooses when to fetch them. — [Game Developer](https://www.gamedeveloper.com/disciplines/how-moving-from-2d-to-3d-shaped-the-design-of-i-risk-of-rain-2-i-)
- In Brotato most items carry a drawback or a copy limit: 210 of the 264 items visible on the page, by a rough automatic count. — [Brotato wiki, Items](https://brotato.wiki.spellsandguns.com/Items)

### Against the popular view
- **Stat items are not useless.** Brotato is built almost entirely from them and works, because each is a trade and you buy dozens. In a game with about 9 pickups a run, like ours, one plain number uses up a ninth of the build.
- Isaac's own makers wanted visible growth from boss rewards that raise stats. — [Isaac postmortem](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-)

### Our heroes [own]
Bonuses are added flat to the base value (`StatBlock.cs`), so Veil Tear's +1.5 damage means:

| Hero | Base damage | Gain |
|---|---|---|
| Stormcantor | 2.4 | +63% |
| Pyre Acolyte, Sundered | 3.0 | +50% |
| Wanderer | 4.0 | +38% |
| Tithe Warden | 5.5 | +27% |
| Bladesmith | 6.5 | +23% |
| Vow-Keeper | 8.0 | +19% |

The same relic is worth three times as much to one hero as to another, and the ranged heroes gain most. This is about hits only; powers and shot count shift it further. A mix, such as +0.5 flat and +20%, would narrow it: about 45% for the Stormcantor, 28% for the Vow-Keeper.

## 6. Dominant builds and testing

### Takeaway
Aim for "nothing makes the rest pointless", measure picks **and** wins, and read the numbers with care.

### Cited findings
- Mega Crit tracked how often a card is picked when offered, what it was picked over, and how often it is in winning decks. Rarely picked means it might as well not exist; too often in winning decks means too strong. They adjusted by feel, not by formula. — [Game Developer 2018](https://gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder)
- They also said that data doesn't show how something feels. — same article
- A trap from the GDC talk: the card Madness looked overpowered only because people got it late, in runs that were already going well. [third-party summary] — [talk summary](https://briefread.pages.dev/en-GB/summary/slay-the-spire-metrics-driven-design)
- The same summary: overpowered combinations are fine in a single-player game if they are rare and hard to assemble.
- For Slay the Spire 2 (2026) they compare the win rate of decks containing a card with the average, welcome "broken" finds, and weaken a card when its synergy makes other plans pointless. — [Automaton, Japanese](https://automaton-media.com/articles/newsjp/slay-the-spire-2-20260227-424878/)
- LocalThunk (Balatro): an overpowered joker hides the strategies next to it, a weak one gives no reason to pick it; most fixes are one number such as cost or rarity. — [Rogueliker interview](https://rogueliker.com/balatro-interview/)
- Dead Cells' 2021 balance update aimed at a meta in which more than a small part of the weapons works. [snippet] — [Nintendo Life](https://www.nintendolife.com/news/2021/08/dead_cells_whats_the_damage_update_is_now_live_on_switch_and_other_consoles). An earlier one lifted weak weapons and only slightly lowered the top ones (not proven: the page shows single buffs and nerfs, no such stated aim). — [Dead Cells patch notes](https://dead-cells.com/patchnotes/19)
- **Ranged against melee:** unlimited arrows made Dead Cells players stay far away until everything was dead. The first fix made bows too weak against bosses, and it had to be fixed again. — [Game Developer 2017](https://gamedeveloper.com/design/how-watching-people-play-i-dead-cells-i-incorrectly-influenced-its-designers)
- **Removing broken combinations has a price.** Isaac: Repentance did that on purpose; the nerfs were a common complaint, and some were partly taken back within days. [snippet] — [Game Rant](https://gamerant.com/binding-isaac-repentances-nerfs-make-sense-now/)
- The opposite pole: Megabonk's developer promoted his game in 2025 as being about breaking it. — [Felczak, DiGRA 2026](https://dl.digra.org/index.php/dl/article/download/2981/2965/3024)

### Luck and skill
- A study of 16,638 Slay the Spire runs found a win rate of about 9%. The sample is narrow: only the Ironclad, only runs **with Ascension**, November 2020, level 20 being the most common level. So 9% is not the win rate of all players. Winners' decks held 1.82 times the share of cards with random effects, but the share among the cards they *chose* was about the same as for losers (5%), and no correlation was strong. The study shows no cause. — [Andersson et al. 2023](https://aeau.github.io/assets/papers/2023/andersson2023-cog03.pdf)
- One rating of 200 expert runs says that the cards and relics picked explain only 5 to 15% of winning or losing. Informal, one player. [snippet] — [community document](https://docs.google.com/document/d/1EQA--5Dcf_J5uToEdkrwnncGWkywNEPA/)
- So a "best relic" list from win rates will mostly measure who plays well.

### Seeds
- Slay the Spire 2 seeded its generators with `seed + hash(name)` in C#'s `System.Random`. That made them move together: one card could never appear in one place, and first-fight potions dropped in 76% or 4% of runs depending on the act. This was the v0.107.0 beta; a reader's comment says the next patch changed the generator (not proven). The author recommends a non-linear generator such as PCG. — [tck.mn](https://tck.mn/blog/correlated-randomness-sts2/)
- We hash seed and name together and use Godot's generator, so the described fault should not hit us. I read the code but ran no test. [own] **Never use `System.Random` for anything in a run.**

## 7. Bargains and curses

### Takeaway
Three forms work: pay health now, suffer for a few rooms and then gain, or live with a permanent trade. We have only the third.

### Cited findings
- **Pay now.** Isaac's deals cost 1 or 2 heart containers each, and taking one closes the way to angel rooms for the run. A floor without red-heart damage adds 99 points to the chance, a boss without it 35. — [Isaac wiki, Devil Room](https://bindingofisaacrebirth.wiki.gg/wiki/Devil_Room)
- A critic calls that a snowball: whoever plays well gets more, whoever struggles restarts. [opinion] — [urflow blog](https://urflow.bearblog.dev/roguelites-the-binding-of-isaac)
- **Suffer, then gain.** Chaos in Hades 2 gives a curse for 2 to 5 encounters, which then turns into a blessing for the rest of the run. Examples: attacks cost health for 3 encounters, no gold for 3 to 4. [fan guide, May 2026] — [Switchblade Gaming](https://www.switchbladegaming.com/hades-2/chaos-gates-guide/)
- **Live with it.** Risk of Rain 2 lists 20 lunar items and 5 pieces of lunar equipment. — [RoR2 wiki, Items](https://riskofrain2.wiki.gg/wiki/Items)
- Slay the Spire 2 puts a big choice at the start of every act instead of boss relics, some with a clear drawback: one turns the whole map into a single path, one makes basic cards cheaper but impossible to remove. — [PCGamesN](https://www.pcgamesn.com/slay-the-spire-2/ancients)

### Inferences
- "Suffer, then gain" suits us best. It asks for skill for a few rooms, it can't ruin a run, and it needs a room counter rather than new art.
- Our curses sit only in secret rooms, one per floor. Many runs never see one.

### Fairness limits for us
- A curse must not take the dash away or make it necessary on Normal, and must hurt blade and ranged heroes alike. "Your shots cost health" would hit one group; "each room starts with one Ward less" hits heroes with Wards. Check each one against the Vow-Keeper (one heart) and the Tithe Warden (coins are life).

## 8. What makes runs play differently, beyond numbers

### Cited findings
- Dead Cells wants players to change weapons during a run. It gives each weapon a hook, such as a dagger that crits from behind, and lets difficulty make the first weapon insufficient. — [Game Developer](https://www.gamedeveloper.com/design/designing-each-of-the-50-weapons-in-i-dead-cells-i-to-feel-distinctive)
- One reviewer finds that Nuclear Throne's mutations mostly strengthen what you already do instead of making strange combinations. [opinion, snippet; one of two PC Gamer texts, I could not tell which] — [PC Gamer article](https://pcgamer.com/why-nuclear-throne-is-still-the-best-roguelike-around), [review](https://pcgamer.com/nuclear-throne-review)
- In Hades, players ask for fewer but bigger weapon upgrades, and complain about useless ones, such as three upgrades for a special attack in a build that doesn't use it. [opinion, snippet] — [Steam 2020](https://steamcommunity.com/app/1145360/discussions/2/2641874742486183742)
- Patrick Casey: a small pool is enough if every item does several things with the world, instead of one. — [Game Developer](https://www.gamedeveloper.com/design/roguelike-item-orthogonality)

### Inferences
- We already have the strongest source of difference: eight heroes with one changed rule each and their own power. **But no relic knows about those powers.** The powers count every 3rd, 4th or 5th hit, so a relic that changes counting would feel different on each hero.

## What this means for a game like ours

Sorted by value against effort. Effort is a rough guess for the work with the agent, tests included: S = up to half a day, M = one to two days, L = more. Percentages come from my simulation and must be checked in the real game.

| # | Idea | Value | Effort | Notes |
|---|---|---|---|---|
| 1 | **Show the partial match on the pedestal:** "Mothkin 1/3", "pairs with your Solar Core" | high | S | The data and texts exist in the pause menu. It changes no balance and no seed |
| 2 | **Two relics in the treasure room, take one** | very high | M | Pairs 33% → 55% if treasure, shop and boss all do it; treasure alone gives less. Start with the treasure room. The second relic needs its own seed (as `ForRoom` does for curses), both must leave the pool, and saves must know both. Relics per run stay equal, so the score's 150 points per relic do too |
| 3 | **Percent instead of flat damage** on plain relics, or a mix | high | S | Fixes the +63% against +19%. Needs the boss measurements for all heroes, since balance shifts |
| 4 | **Give the 12 relics without any link a pair or a place in a set** | high | M | Strengthen weak ones first, as Gungeon did. About 5 or 6 new pairs cover them. Returning Sickle and Spectral Blade are Rare and link to nothing |
| 5 | **Paid reroll in the shop** at a rising price, such as 3, 5, 8 coins | high | S to M | The Rite Candle code does most of it. Every reroll removes a relic from the pool, so limit it. The purse of 10 to 16 coins makes it a real choice |
| 6 | **"The next one counts" relics for the hero powers:** counts one hit sooner; the power hits a second foe; counts never fade | very high | M | One relic, eight different effects. Best use of what is already built. Goes through `HeroPowers`; check the proc guard and the stronger blade heroes |
| 7 | **Curse that turns into a blessing** after 3 won rooms | high | M | Three to five to begin with. New kind of decision, and no permanent damage to a run |
| 8 | **Record locally what is offered, taken and skipped,** and whether the run was won | high | S to M | In the local database only; the live backend stays untouched. Without it every later balance change is a guess. Watch the Madness trap: note the floor of each pickup |
| 9 | **Make sets reachable:** a small bonus at 2, the full transformation at 3 | medium to high | M | A bonus at 2 would appear in 31 to 50% of runs. Do it after number 2 and simulate again |
| 10 | **Gentle hidden weighting** (x2) towards the first synergy of a run, none after it | medium | S | 33% → 45% alone, 55% → 68% with number 2. Offers then depend on what is held, so two players on the same daily seed see different relics after different choices. **I would leave the daily run out,** or skip this idea if number 2 is enough |
| 11 | **Better unlocks at the start:** swap two or three plain stat relics of the first pool for relics that change attacks | medium to high | S | New profiles get 41% stat relics today. Nobody may lose something already unlocked |
| 12 | **Bad-luck protection for Rares:** the chance rises with every Common shown | low to medium | S | Our curve is already generous. Keep the counter in the save |
| 13 | **Boss reward: one of three, themed on the boss** | medium | M to L | A strong moment after the new boss finale. Uses the pool up quickly, needs around 6 to 9 new relics |
| 14 | **20 or more new relics** | low on their own | L | Without numbers 1, 2 and 4 they make synergies rarer. After those, 8 to 12 good ones are plenty |
| 15 | **A mode with free choice of all relics** | low | S to M | Fun for showing the game, but not ranked. Known to make runs alike |

### Order I would take
1. Numbers 1, 3 and 8: small, and they make everything later visible and measurable.
2. Numbers 2 and 4 together, then play for a few days.
3. Numbers 6 and 7: the new content with the most difference per relic.
4. Number 5, then decide on 9, 10 and 13 from what was recorded.

### Rules to keep
- **Same seed, same run:** each new random decision gets its own named stream. Adding relics to a catalog changes what old seeds give, so do that in one batch and not in the middle of a day's daily run.
- **Ids stay.** Changing a relic's numbers is fine, reusing its id for something else is not.
- **Fair to blade and ranged:** every new relic is tried with one hero of each kind, a charge hero, and the two whose life works differently.
- **More choice means stronger heroes.** Use the limit from the coin design: if boss fights get more than 10% shorter, lower the relics, don't raise the bosses.
- **A test for each pair:** the paper is right that not all sets can be tested, but 15 to 21 pairs and 4 sets can.

### Don't
- Don't copy Isaac's single blind pedestal on the grounds that it worked there. It has over 700 items to draw from.
- Don't remove strong combinations until one crowds out the others in the recorded picks.
- Don't make rerolls free or unlimited.

### What stays open
- Real behaviour of players in our game: nothing is recorded yet.
- Base rarity odds of Hades, trait odds of Halls of Torment, and synergy rates in any game: not found in a source I could open.
- Whether two relics feel better than one **here**. Only play can answer that. Number 2 is easy to test with a switch.

## Fact check

Done on 2026-12-24 by a second reader. The note is complete, it does not break off. "Holds" means the source was opened again and says this.

| Claim | Result |
|---|---|
| Gungeon's hidden weighting, x6 falling to x1.8, then x1.12 and x1.03 | holds; the steps depend on which floors a save has visited more than twice |
| Weak Gungeon items got more synergies on purpose | holds (Brent Sodman, quoted on the wiki) |
| Brotato: 35/65, tier 4 from wave 8, +0.23%, at most 8%, 20/15/65, reroll price | holds; early waves guarantee weapons, added |
| Slay the Spire: 60/37/3, elites 50/40/10, rare chance starts 5 points lower and grows by 1 | holds |
| Isaac: three **different** items for a transformation | **corrected**: duplicates count since Repentance |
| Isaac's deals: 99 and 35 points, 1 or 2 heart containers, angel rooms closed | holds |
| Study of 16,638 runs: 9% wins, factor 1.82 | numbers hold; **corrected**: narrow sample, and "winners simply added more cards" is not what the paper concludes |
| Choice overload: near zero (50 experiments, 5,036 people); conditions (99 observations, 7,202) | holds by the abstracts in search results only |
| Slay the Spire 2 seeds: 76% against 4% | holds for one beta version |
| Risk of Rain 2's three curves | holds |
| Chaos curses last 2 to 5 encounters | holds, one fan guide |
| Dead Cells update 19 | rerolls, percent damage and rarer affixes hold; two further statements marked not proven |
| Isaac's square root, and the hero table (+63% to +19%, mix 45% / 28%) | recalculated, correct. The mix is meant as (base + 0.5) x 1.2 |

**Not checked:** the simulation (33% / 55% and so on) was not run again. It is the base of ideas 2, 9 and 10, so repeat it before building on it. No other game's synergy rate exists to compare it with.
