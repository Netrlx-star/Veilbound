# Player and developer evidence: reception, content amounts, scope mistakes

Researched 2026-12-24. How strong each kind of source is:
- **Strong:** Steam store data read directly on that day, a developer's own postmortem or interview, peer-reviewed studies (read here through press reports, because the paper itself did not open).
- **Medium:** VaporLens pages. These are automatic summaries of Steam reviews; the "weight" is an importance score that the page shows as a percentage, not a share of reviews. The summaries used here cover at most about 500 reviews each, and many themes rest on only 4 to 20 of them. Good for ranking themes, not for exact shares.
- **Opinion:** single reviews and forum posts.
- **[snippet]** means the page itself was not read, only a search result.

## 1. What do players complain about, and when do they decide?

### Takeaway
Players complain about design far more than about bugs, and in small-team roguelites the commonest design complaint is sameness: runs, rooms, enemies and bosses that repeat. The median negative review comes after 6.6 hours (all genres, data from 2016). That the variety met in the first evenings matters more than the depth at hour 50 is a conclusion from it (not proven).

### Cited Findings
**Large studies (all genres)**
- About 10.95 million reviews of 6,224 Steam games were analysed (games collected in March 2016, so this is ten years old) — [PC Gamer](https://pcgamer.com/steam-study-finds-users-leave-negative-reviews-more-quickly-than-positive-ones)
- 57% of negative reviews mention bad game design, 17% mention bugs. Over all reviews it is 34% and 8%. Even 29% of the positive reviews name bad design ([PC Games Insider](https://www.pcgamesinsider.biz/news/67005/report-bad-design-is-the-no1-complaint-of-steam-user-review-authors/)), so a design complaint alone does not mean a lost player — [Game Developer](https://gamedeveloper.com/business/steam-reviews-study-suggests-bad-design-not-bugs-irks-players-most)
- 42% of the reviews that mention bugs are still positive; bugs that block progress are the ones tied to negative reviews — [Game Developer](https://gamedeveloper.com/business/steam-reviews-study-suggests-bad-design-not-bugs-irks-players-most)
- Median play time before a review: 13.5 hours overall, 15.5 for positive, 6.6 for negative — [PC Games Insider](https://www.pcgamesinsider.biz/news/67005/report-bad-design-is-the-no1-complaint-of-steam-user-review-authors/)
- A 2026 study (559,290 English reviews, 60 titles, 12 genres) puts peak satisfaction near 50 hours. Between 2 and 200 hours under 20% of reviews are negative, after 200 hours 28.24%. Negative reviews by such long-time players are common in competitive live games (24.66% of War Thunder's reviews) and nearly absent in Hades (0.19%; this figure is only in the Korean version of the article) — [GameMeca](https://www.gamemeca.com/en/view.php?gid=1779303)

**Review themes of 15 roguelites, mostly by small teams.** My own count over the VaporLens pages linked in the table: does the theme appear among the 5 most frequent praises or the 8 most frequent complaints?

| Complaint | Games of 15 | Praise | Games of 15 |
|---|---|---|---|
| Repetition, or too little content or variety | 13 | Art or visuals | 11 |
| Difficulty spikes or poor balance | 12 | Variety of heroes, weapons or builds | 9 |
| Grindy, slow or pointless permanent progress | 8 | Co-op | 4 |
| Useless, random or dull items and upgrades | 7 | Story and characters | 2 |
| Bugs and crashes | 7 | | |
| Boss trouble (sponges, repeats, spikes) | 6 | | |
| Bullets, spikes or enemies hard to see | 4 | | |
| Effects or items not explained | 3 | | |
| Development seen as slow or abandoned | 3 | | |

| Game | Most frequent praise | Most frequent complaints | Source |
|---|---|---|---|
| Brotato | hero and weapon variety 0.54 | repetitive loop 0.37, balance 0.29 | [VaporLens](https://vaporlens.app/app/1942280/brotato) |
| Halls of Torment | art style 0.53, hero roster 0.32 | crashes 0.25, monotony 0.22, 30-minute runs too long 0.16 | [VaporLens](https://vaporlens.app/app/2218750/halls_of_torment) |
| Tiny Rogues | roguelike design 0.49, replay value 0.25 | no Chinese 0.48, slow updates 0.40, no save in a run 0.33, no glossary 0.32 | [VaporLens](https://vaporlens.app/app/2088570/tiny_rogues) |
| 20 Minutes Till Dawn | fun 0.53 | PC version abandoned 0.51, gets repetitive 0.26 | [VaporLens](https://vaporlens.app/app/1966900/20_minutes_till_dawn) |
| ScourgeBringer | fast combat 0.32, game feel 0.25 | lack of variety and depth 0.34, repetition 0.30 | [VaporLens](https://vaporlens.app/app/1037020/scourgebringer) |
| Revita | art and music 0.42 | cramped rooms, poor items, long bosses, hidden spikes (about 0.10 each) | [VaporLens](https://vaporlens.app/app/1175460/revita) |
| Neon Abyss | weapon variety 0.29 | abandoned, repetitive, buggy (0.20 each), useless items 0.18 | [VaporLens](https://vaporlens.app/app/788100/neon_abyss) |
| Ember Knights | co-op 0.49 | repetitive levels and bosses 0.16, relic randomness 0.13 | [VaporLens](https://vaporlens.app/app/1135230/ember_knights) |
| UnderMine | fun 0.99 | difficulty and grind 0.71, weak relics 0.28 | [VaporLens](https://vaporlens.app/app/656350/undermine) |
| Going Under | art 0.73, story 0.46 | clunky combat 0.30, repetition 0.27 | [VaporLens](https://vaporlens.app/app/1154810/going_under) |
| Star of Providence | bullet hell mix 0.37, music 0.30 | high difficulty 0.38, weak meta progress 0.37 | [VaporLens](https://vaporlens.app/app/603960/star_of_providence) |
| Archvale | challenge 0.61 | uneven difficulty 0.32, final boss 0.28, weak melee 0.15 | [VaporLens](https://vaporlens.app/app/1296360/archvale) |
| Children of Morta | hero mechanics 0.56, story 0.53 | grind 0.22, repetition 0.20 | [VaporLens](https://vaporlens.app/app/330020/children_of_morta) |
| Sephiria | build variety 0.45, co-op 0.43 | boss health 0.20, weapon balance 0.18, content 0.14 | [VaporLens](https://vaporlens.app/app/2436940/sephiria) |
| Day of the Shell | overall 0.29, looks and sound 0.24 | weak meta upgrades 0.33, little content 0.31, repetition 0.28 | [VaporLens](https://vaporlens.app/app/3008340/day_of_the_shell) |

**The ten most helpful negative English reviews of three games, read on Steam (opinion)**
- **Wizard of Legend:** about 8 of 10 name repetition or thin content: the same stage layout with another tileset, few enemy types, bosses with one pattern, near-duplicate spells. Median play time shown is about 9 hours — [Steam](https://steamcommunity.com/app/445980/negativereviews/?browsefilter=toprated&filterLanguage=english)
- **ScourgeBringer:** about 6 of 10 say runs are the same; 4 say upgrades are small stat boosts that do not change play; 2 lose track of enemies in the effects — [Steam](https://steamcommunity.com/app/1037020/negativereviews/?browsefilter=toprated&filterLanguage=english)
- **Revita:** 6 of 10 dislike paying for items with health, because a hit then also costs the build; 3 name cramped rooms — [Steam](https://steamcommunity.com/app/1175460/negativereviews/?browsefilter=toprated&filterLanguage=english)

**Permanent progress**
- Forum players mostly object to stat upgrades the balance depends on, and object less to unlocking new content. Others defend stat progress when it is balanced (opinion) — [r/roguelites](https://redlib.reallyaweso.me/r/roguelites/comments/17u524f/i_really_hate_meta_progression_in_modern/k91vvvx/?context=3), [Lemmy](https://scribe.disroot.org/post/7032582/9265281) [snippets]

### Inferences
- "Repetitive" also appears for games rated 95% and higher (Brotato, Halls of Torment, Tiny Rogues). It is the normal complaint of the genre and does not sink a game by itself. That it hurts mainly when nothing strong stands against it, as in Day of the Shell (68%), is a guess from one game, and a turn-based one (not proven).
- Good feel does not make up for sameness. ScourgeBringer is praised for exactly what was just finished here (feel, polish), and its main complaint is still lack of variety.
- Numbers-only upgrades count as "no variety" to players, however many there are.

### Gaps
- No study of roguelite reviews alone was found.
- The Lin et al. paper did not open (HTTP 503); its numbers come from press reports.
- Steam's review interface could not be queried, so 30 reviews were read, not a random sample. The hours shown may include play after the review was written.

## 2. How much content do such games have, and how does it relate to reviews?

### Takeaway
Content amounts vary widely among well-rated games, so there is no magic number. Of the well-rated games below, only three state an enemy count (60+ to 70+, one of them counting variations), and four state a boss count (9 to 40+). Against those, six normal enemy kinds and three bosses is low; eight heroes is not. Most games in the table state no enemy count at all.

### Cited Findings
**Steam numbers, read 2026-12-24.** "Positive" is Steam's figure, usually for English reviews only. "Reviews" is the total from Steam's public app data. Content is what the store page states **today**, not at release.

| Game | Positive | Reviews | Stated content |
|---|---|---|---|
| [Vampire Survivors](https://store.steampowered.com/app/1794680/) | 98% | 255,001 | no counts read |
| [Slay the Spire](https://store.steampowered.com/app/646570/) | 97% | 196,169 | 350+ cards, 200+ items, 50+ combat encounters |
| [Brotato](https://store.steampowered.com/app/1942280/) | 96% | 117,085 | dozens of heroes, 6 weapons at once, runs under 30 min |
| [Enter the Gungeon](https://store.steampowered.com/app/311690/) | 95% | 79,952 | no counts read |
| [Halls of Torment](https://store.steampowered.com/app/2218750/) | 95% | 31,268 | 6 stages, 11 heroes, 35+ bosses, 70+ monsters, 60 items, 500 quests |
| [Nuclear Throne](https://store.steampowered.com/app/242680/) | 96% | 15,247 | no counts read |
| [Sephiria](https://store.steampowered.com/app/2436940/) | 97% | 14,078 | 6 chapters, 60+ enemies, 10+ bosses, 6 weapons |
| [Nova Drift](https://store.steampowered.com/app/858210/) | 96% | 13,091 | 200+ upgrades |
| [Tiny Rogues](https://store.steampowered.com/app/2088570/) | 96% | 10,385 | 20+ floors, 40+ bosses, 34 classes, 400+ weapons |
| [Windblown](https://store.steampowered.com/app/1911610/) | 92% | 9,328 | 7 biomes, 9 bosses, 28 weapons, 5 difficulty levels |
| [Ember Knights](https://store.steampowered.com/app/1135230/) | 95% | 6,163 | 60+ monsters **and variations**, 7 weapons with 9 modifications each, 100+ relics |
| [Star of Providence](https://store.steampowered.com/app/603960/) | 96% | 3,224 | 13 weapon types with 50+ modifiers, 2,000+ room layouts |
| [Wizard of Legend](https://store.steampowered.com/app/445980/) | 91% | 17,379 | 100+ spells and items |
| [UnderMine](https://store.steampowered.com/app/656350/) | 89% | 9,325 | no counts read |
| [ScourgeBringer](https://store.steampowered.com/app/1037020/) | 88% | 2,676 | no counts read |
| [Neon Abyss](https://store.steampowered.com/app/788100/) | 86% | 19,752 | no counts read |
| [Revita](https://store.steampowered.com/app/1175460/) | 83% | 1,753 | no counts read |
| [Day of the Shell](https://store.steampowered.com/app/3008340/) | 68% | 390 | no counts read |

**Content at first release**
- **Hades** started early access with two areas, Tartarus and Asphodel — [Tom's Guide](https://www.tomsguide.com/us/hades-early-access-review-supergiant,review-6046.html) [snippet]. Early access ran from December 2018 to September 2020 — [Supergiant](https://www.supergiantgames.com/blog/hades-faq/)
- **Dead Cells** started early access with roughly 30 to 40% of its content — [PC Gamer](https://pcgamer.com/dead-cells-is-a-perfect-example-of-early-access-done-right) [snippet]
- **Nova Drift** started without most bosses and several modes, yet had 219 reviews in its first month and stayed at 98 to 100% positive for years. It sold 396,218 copies by August 2024, after about 10 years of work — [How To Market A Game](https://howtomarketagame.com/?p=4144)
- **Brotato** (one-person studio, Godot) took nine months from early access (27 September 2022) to 1.0 — [Wikipedia](https://en.wikipedia.org/wiki/Brotato). At 1.0 it had 40+ heroes, a $5 price and 2 million sales — [press release](https://www.gamespress.com/Brotato-10-Release). Wikipedia's "one million by September 2022" cannot fit its own start date and is not used here.
- **Wizard of Legend** is the closest match in structure: three element sections of three floors, each ending in a boss, then a final boss. It sold over 500,000 copies in under three months — [Wikipedia](https://en.wikipedia.org/wiki/Wizard_of_Legend). Critics liked the combat; Rock Paper Shotgun warned it can "slip into monotony" — [Wikipedia](https://en.wikipedia.org/wiki/Wizard_of_Legend)

**Content alone does not sell**
- **I Am Overburdened** (solo, 190 full-time days): 10 dungeon sets, 18 monsters, 120+ items; about 650 copies in two months — [Game Developer](https://www.gamedeveloper.com/business/i-am-overburdened-recap-and-numbers)
- **Dungeons of Edera** (13 months): 1,824 copies in 7 days, median play time 52 minutes, about 20% refunds, 79% positive; its author calls the launch build messy — [Game Developer](https://www.gamedeveloper.com/game-platforms/post-mortem-on-our-launch-of-dungeons-of-edera-an-endlessly-replayable-dark-souls-roguelike)
- 608 of 20,282 games released on Steam in 2025 reached 1,000 reviews — [GamesRadar](https://www.gamesradar.com/games/a-terrifying-20-282-games-were-released-on-steam-in-2025-and-just-608-managed-to-get-1-000-reviews-expert-finds-we-might-be-in-a-bit-of-an-indie-golden-age) [snippet]. 22 of the 2025 hits were tagged roguelike, rank 6 among genres — [How To Market A Game](https://howtomarketagame.com/2026/01/27/what-the-hell-happened-in-2025/)

### Inferences
- Counts multiply through variation. Ember Knights openly counts "variations", and Star of Providence gets depth from 13 weapons times 50+ modifiers. That is the affordable route for one person.
- Wizard of Legend shows that a structure of three bosses can succeed on combat feel, and also what the most helpful negative reviews then say.
- The table contains mostly survivors. It cannot show that more content causes better ratings; the many failed games with a lot of content are missing.

### Gaps
- Exact counts at first release were not found for most games.
- Review totals grow with price cuts, age and marketing, so they are not a quality measure.

## 3. What do developers say went wrong?

### Takeaway
The repeated mistakes are scope without a cut list, features added in the last week, systems that all interact until every addition breaks something, and late work on the interface. What helped was a short list of core elements polished well, frequent outside play tests and data on real runs.

### Cited Findings
| Game | Team and time | What went wrong or right |
|---|---|---|
| [Loop Hero](https://gamedeveloper.com/design/postmortem-loop-hero) | 4 core people, about 1.5 years | Right: few core elements, each polished; a beta after the jam brought hundreds of responses. Wrong: weeks of crunch without weekends. The bandit enemies were added the week before release, after testing, and caused many bugs |
| [Children of Morta](https://gamedeveloper.com/design/postmortem-children-of-morta) | planned 6 months, took about 5 years; 5 to 18 people | No interface designer in the first half, interface rebuilt at least three times; focus tests mostly showed that players did not understand the systems; online co-op added mid-way and missed the launch; hand-drawn frames made new weapons per hero unaffordable |
| [Enter the Gungeon](https://www.pcgamesinsider.biz/indie-interview/68862/why-dodge-roll-has-decided-to-part-ways-with-enter-the-gungeon/) | about 5 years with updates [snippet] | Nearly everything interacts at runtime, so new guns became slow and fragile to add. Main lesson: plan better |
| [20XX](https://gamedeveloper.com/business/making-20xx-listening-well-and-lucking-out) | 2 full-time, 4 years | Cutscenes took 14 months and went over budget. 31% of English negative reviews were about it being a roguelike at all, which the author calls a failure of messaging. About 14% of the negative reviews were technical: roughly half of these about controllers being detected wrongly, the other half from weak computers, which the author could not help |
| [Mobsteroids Vendetta](https://neexis.itch.io/mobsteroids-vendetta/devlog/328529/mobsteroids-vendetta-postmortem) | apparently solo, short project; twin-stick | Scope too big; linked systems made each fix cause new bugs; levels made late and weak; uneven difficulty |
| [I Am Overburdened](https://www.gamedeveloper.com/business/i-am-overburdened-recap-and-numbers) | solo, planned 4 months, took 8 | Found out at month 3 that the game was not fun |
| [Against the Storm](https://gamedeveloper.com/production/here-s-how-the-small-team-behind-against-the-storm-kept-project-scope-in-check) | small team | Compared city builders of all sizes, concluded it could not beat them by talent, and took one small studio's process as its model. Asked for a 25% "safety net" in every **publishing deal**: money for expected delays, not a share of a schedule |
| [Inkbound](https://www.gamedeveloper.com/production/postmortem-inkbound-s-journey-in-early-access) | from 2021, early access May 2023 | Serving solo and co-op equally split the feedback; about 60% of runs were solo. Top refund reason was missing Chinese |

**Feedback and data**
- **Slay the Spire** logged every choice from the prototype on. Two numbers did most of the work: how often a card is picked and how often it is in winning decks. The team also says numbers do not show how something feels — [Game Developer](https://gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder)
- **Dead Cells:** 40 to 50% of early access changes came from feedback. Its weapon upgrade system was rebuilt because it pushed players to stay with a few strong weapons, although most fans liked it — [Game Developer](https://www.gamedeveloper.com/design/how-player-criticism-helped-make-i-dead-cells-i-the-game-it-is-today)
- **Windblown:** a co-op rule that let enemies kill in one hit was the main complaint and was fixed ahead of the plan. About 5 to 6% of players cared strongly about endless mode, but adding it exposed problems that short runs had hidden — [PCGamesN](https://www.pcgamesn.com/windblown/too-extreme)
- **Slay the Spire 2:** over 9,000 negative reviews in one day after a card nerf that was only in the beta — [PC Gamer](https://pcgamer.com/games/roguelike/slay-the-spire-2-players-leave-over-9-000-negative-steam-reviews-in-one-day-over-a-card-nerf-that-hasnt-even-gone-live-yet-but-chinas-steam-restrictions-might-bear-some-of-the-blame). Players objected mainly to lost infinite combos and a harder boss — [Kotaku](https://kotaku.com/slay-the-spire-2-steam-review-bomb-balance-patch-prepared-doormaker-2000680603) [snippet]

### Inferences
- An AI coding agent makes code cheap. It does not remove the limits in these postmortems: art per hero and weapon, tuning, play testing and interacting systems.
- Endless mode serves a small group but is a good stress test for balance and memory.

### Gaps
- No postmortem of a school or diploma roguelite with numbers was found, and none about building with an AI agent.
- Postmortems are self-reported and written mostly by people who finished.

## 4. Popular opinions that the evidence does not fully support

### Takeaway
"More content", "bugs kill games" and "players hate meta progress" are each only half true.

### Cited Findings
- **"More content means better reception."** Nova Drift launched without most bosses and stayed above 98% — [How To Market A Game](https://howtomarketagame.com/?p=4144); I Am Overburdened had a fair amount and sold about 650 copies — [Game Developer](https://www.gamedeveloper.com/business/i-am-overburdened-recap-and-numbers)
- **"Bugs ruin reviews."** Bugs are in 17% of negative reviews, design in 57%; blocking bugs are the exception — [Game Developer](https://gamedeveloper.com/business/steam-reviews-study-suggests-bad-design-not-bugs-irks-players-most)
- **"Players hate meta progress."** UnderMine is praised for satisfying progress and criticised for grind at the same time — [VaporLens](https://vaporlens.app/app/656350/undermine). Star of Providence is criticised because its meta progress is too weak — [VaporLens](https://vaporlens.app/app/603960/star_of_providence)
- **"A dodge with invulnerability must be mandatory."** Enter the Gungeon built patterns to force the roll — [Game Developer](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-) [snippet]. ScourgeBringer's dash without invulnerability is a named complaint — [VaporLens](https://vaporlens.app/app/1037020/scourgebringer)
- **"Listen to the majority."** Dead Cells changed a system most fans liked, because a small group had seen a real problem — [Game Developer](https://www.gamedeveloper.com/design/how-player-criticism-helped-make-i-dead-cells-i-the-game-it-is-today)

### Inferences
- The question that matters is how different run 5 feels from run 2, not how long the item list is.

### Gaps
- All of this is correlation and testimony; no controlled comparison was found.

## What this means for a game like ours

Sorted by value against effort, best first. These are my conclusions from the evidence above, not sourced facts. Effort is relative: S small, M medium, L large. Check each point against the project's own notes first, since some of it may already exist.

| # | Step | Why | Effort |
|---|---|---|---|
| 1 | **Watch 3 to 5 people play their first hour, without helping them.** Repeat after the enemy work | Focus tests showed Children of Morta that its systems were not understood; negative reviews come early. (Loop Hero used an open beta with hundreds of written answers, which is a different method) | S |
| 2 | **Look at pick rate and win rate per relic and hero,** from local logs or read-only data, with simulated runs kept separate | The two numbers Slay the Spire relied on; finds dead relics and weak melee. A small player base gives hints, not proof | S |
| 3 | **Check every relic for "does this change how I play?"** Rework the plain stat ones and show exact effects in the game | Dull or useless items (7 of 15 games), unexplained effects (3 of 15) | S to M |
| 4 | **More normal enemies: from 6 towards 12 to 15,** with a different job each, plus floor variants of existing ones. Let floors introduce them step by step | Sameness is the commonest complaint (13 of 15). That more enemy kinds are the best cure, and the target of 12 to 15, are guesses: only three compared games state an enemy count (not proven) | M |
| 5 | **Make each floor differ in rules, not only in tiles:** one hazard, one room type and an own enemy mix per floor | Exactly what Wizard of Legend's negative reviews miss | M |
| 6 | **Smooth the difficulty curve and test it with blade and ranged heroes.** Look for spikes at bosses and for health sponges | 12 of 15 games; weak melee is a named complaint in Archvale (only 4 reviews) and in Tiny Rogues | M |
| 7 | **Readability pass:** enemy bullets, floor hazards and enemies must stay visible under full effects | 4 of 15 games, and a risk after a big effects upgrade | S |
| 8 | **Permanent progress mostly as new options,** not as stats the balance depends on; no required grind | 8 of 15 games | S to M |
| 9 | **A second variant for each boss** (new phase or attack order, original design) before a completely new boss; then one or two new bosses | Fewer than comparable games, but a boss is the most expensive content | M, then L |
| 10 | **Saving inside a run,** if it is missing | Third complaint in Tiny Rogues. It must respect fixed seeds and the leaderboard | M |

**Leave out for now**
- **Online co-op:** praised where it exists, but it was late in Children of Morta and split Inkbound's feedback. Too large for this project.
- **More heroes:** eight is already close to Halls of Torment's eleven. New heroes also multiply art and balance work.
- **Long cutscenes:** 14 months in 20XX.
- **Health as the only currency:** the main complaint about Revita. A single optional trade is different.

**Working rules for the days until 4 January**
1. Pick two or three of the steps above, not all ten. Order them so that stopping after any one leaves a finished game.
2. Keep about a quarter of the time as reserve. This borrows the figure from Against the Storm, where it was a share of the publishing money.
3. No new system in the last days. Only fixes, tuning and play tests; Loop Hero's bandits show why.
4. Prefer content that uses existing rules over new rules that touch everything; Enter the Gungeon shows the cost.
5. Compare with solo and small-team games, not with Hades.

**How sure is this?** High that sameness is the genre's main complaint and that players judge early. Medium that enemy variety is the best next investment: it rests on three published enemy counts and on review themes, not on tests with this game. Step 1 is the cheapest way to check it. Low for any prediction about sales or ratings.

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off. 10 claims were tested against their sources.

**Held**
- Review study: 57 / 17 / 34 / 8 / 42% and 13.5 / 15.5 / 6.6 hours. Read in two press reports; the paper itself was not opened.
- Theme table: the lists stored in all 15 VaporLens pages were read out and recounted. Repetition or thin content in 13 of 15, difficulty or balance in 12, bugs in 7 and poor visibility in 4 are right. The weights that were compared match.
- Store pages of Halls of Torment, Sephiria, Tiny Rogues and Windblown state the counts given here.
- Nova Drift (219 reviews in month one, 396,218 copies), Wizard of Legend (structure, 500,000 copies by the end of July 2018), Inkbound (60% solo runs), Dead Cells (40 to 50%, the designer's own estimate), Loop Hero's late bandits.

**Corrected**
- Against the Storm: the 25% was a budget line in publishing deals, not reserved time, and the studio did look at large competitors too.
- Loop Hero did not find its problems by watching players.
- "18 to 70+ enemy kinds" mixed in a game that sold about 650 copies. Only three well-rated games state a number.
- 20XX: what the controller figure means.
- What the VaporLens weight is, and how few reviews stand behind single themes.

**Not proven**
- That new enemy kinds help more than other variety (rooms, relics, bosses), and the number 12 to 15.
- That early variety matters more than late depth; the study measures when reviews are written, not why.
- Not checked again: the review totals, the three sets of ten Steam reviews, and everything marked [snippet].
