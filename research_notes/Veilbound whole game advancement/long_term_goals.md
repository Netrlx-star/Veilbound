# Meta progression and long-term motivation

Researched 2026-12-24. Every claim carries its URL. Marks used:
- **[data]** = numbers I pulled myself today from a public Steam or SteamSpy page.
- **[snippet]** = the page did not open for me (or only its headline did); the claim rests on a search result's extract.
- **[opinion]** = player or critic opinion.
- **[inference]** = my own conclusion, not a source's.
- **[repo]** = read in this project's own code today.

## 0. The short version

1. Many players stop before or at the first win. In 6 of the 10 games in section 1, 20-52% of Steam players ever reach the main win marker; in the other four (Isaac's mid-point, Slay the Spire, Balatro, Brotato) it is 66-73%. The hardest ladder step or full completion is mostly reached by 1-12%; Brotato's Danger 5 (36.7%) is the big exception.
2. The best supported design for a ranked, skill-based game is what this game already has: unlocks that add variety, not power. What it lacks is something **after** the first Hard and Nightmare wins.
3. That short ladders hold players better is **not proven**. Brotato's five extra steps end with 36.7% of players and Slay the Spire's twenty with 7.3%, but Dead Cells' five end with only 8.6%. How hard a step is, and whether one win with any hero opens the next, matter as well. What is certain: Slay the Spire 2 has 10 steps instead of 20.
4. Stories told over several wins (Hades: 10 clears; Cobalt Core: 18) give a reason to go on **and** a point to stop. Hades keeps half of its first-time winners until the tenth win.
5. Research supports competence feedback and choice, but the evidence is weaker than designers claim: two pre-registered experiments found that the balance of difficulty and skill did not change enjoyment or play behaviour.
6. Harms are real but small on average: streaks and time-limited rewards go with a feeling of obligation; stat grinding hides skill.
7. **[repo]** Soul Ash runs out of things to buy: everything on sale costs 265, one-time awards alone pay 305. After that the currency means nothing.

## 1. What holds players at 20, 50 and 100 runs?

### Takeaway
No public source gives retention by run number, so achievement rates and playtimes are the best stand-in. They show three walls: the first win, the first two or three harder steps, and full completion. Each needs a different reason to continue.

### How many players get how far [data]
Share of a game's Steam players who own the achievement, read 2026-12-24. Sources: the public pages `steamcommunity.com/stats/<appid>/achievements` and Steam's `GetGlobalAchievementPercentagesForApp`.

| Game | Early marker | Main win | Middle goal | Deep goal | Near everything |
|---|---|---|---|---|---|
| [Isaac: Rebirth](https://steamcommunity.com/stats/250900/achievements) | - | 65.6% beat Mom (a mid-point, not the end) | 39.2% beat Mom's Heart 11 times ("It Lives!") | 4.6% all Hard marks, all characters | 3.6% Dead God |
| [Hades](https://steamcommunity.com/stats/1145360/achievements) | 81.7% clear area 1 | 46.5% first clear | 23.2% main story (10 clears) | 12.3% / 7.3% first / second Skelly trophy (Heat) | 8.4% epilogue |
| [Hades II](https://steamcommunity.com/stats/1145350/achievements) | 69.2% clear area 1 | 46.9% clear Tartarus (lower route); 36.9% the Summit | 27.4% "Death to Chronos" | 12.2% all Arcana at maximum | 9.6% epilogue; 4.2% all achievements |
| [Slay the Spire](https://steamcommunity.com/stats/646570/achievements) | 84.8% beat the Guardian | 66.2% unlock Ascension | 14.8% Ascension 10 | 7.3% Ascension 20 | - |
| [Dead Cells](https://steamcommunity.com/stats/588650/achievements) | 72.2% beat the first boss | 40.4% beat the Hand of the King | 23.0% second Boss Cell, 15.2% third | 11.8% fourth | 8.6% fifth |
| [Enter the Gungeon](https://steamcommunity.com/stats/311690/achievements) | 84.3% tutorial | 20.8% beat the fifth chamber's boss | 12.4% all four main pasts | 10.5% clear chamber 5 ten times | 4.5% win in Challenge Mode |
| [Nuclear Throne](https://steamcommunity.com/stats/242680/achievements) | 78.3% reach 2-1 | 20.2% reach the Throne | 14.6% loop | 5.2% loop with every character | 1.0% all unlocks |
| [Risk of Rain 2](https://steamcommunity.com/stats/632360/achievements) | 87.0% one teleporter | 52.1% beat the game | 23.7% win on Monsoon | about 11-30% per survivor on Monsoon | - |
| [Balatro](https://steamcommunity.com/stats/2379780/achievements) | 89.7% Ante 4 | 71.3% win a run | 43.5% Red Stake, 30.1% Black Stake | 12.2% Gold Stake | 0.9% rarest achievement |
| [Brotato](https://steamcommunity.com/stats/1942280/achievements) | 88.5% first challenge | 72.8% win on Danger 0 | 60.8 / 54.6 / 48.7 / 42.4% Danger 1-4 | 36.7% Danger 5 | 6.2% on the sixth, newer step |

Cautions: the percentages include people who hardly played; free weekends, bundles, mods and achievements added later distort them; "main win" means different things. Some rows use internal achievement names (for example `chal_difficulty_5`, `AchReachedEpilogue`, `EXPLO_GETBOSSRUNE_FIFTH`) whose meaning I read from the name. Hades' trophies stand at 8, 16 and 32 Heat ([DualShockers](https://www.dualshockers.com/hades-beating-pact-of-punishment-32-heat-run-guide/)) [snippet].

### Median and mean hours [data]
SteamSpy's estimates in hours, `steamspy.com/api.php?request=appdetails&appid=<id>`, read 2026-12-24. SteamSpy estimates from samples, so use them for rank, not precision.

| Game | Median | Mean | Mean / median | What it offers between runs |
|---|---|---|---|---|
| [Slay the Spire 2](https://steamspy.com/api.php?request=appdetails&appid=2868840) | 50.4 | 103.0 | 2.0 | variety unlocks, 10-step ladder |
| [Isaac: Rebirth](https://steamspy.com/api.php?request=appdetails&appid=250900) | 29.8 | 151.6 | 5.1 | 641 secrets, almost no power |
| [Hades II](https://steamspy.com/api.php?request=appdetails&appid=1145350) | 27.7 | 44.8 | 1.6 | much power, story |
| [Slay the Spire](https://steamspy.com/api.php?request=appdetails&appid=646570) | 26.7 | 72.1 | 2.7 | few unlocks, 20-step ladder |
| [Balatro](https://steamspy.com/api.php?request=appdetails&appid=2379780) | 21.6 | 42.6 | 2.0 | variety unlocks, stakes |
| [Risk of Rain 2](https://steamspy.com/api.php?request=appdetails&appid=632360) | 19.8 | 58.9 | 3.0 | variety unlocks, co-op |
| [Megabonk](https://steamspy.com/api.php?request=appdetails&appid=3405340) (2025) | 19.2 | 28.6 | 1.5 | unlocks through quests |
| [Vampire Survivors](https://steamspy.com/api.php?request=appdetails&appid=1794680) | 18.6 | 33.7 | 1.8 | power shop and many unlocks |
| [Hades](https://steamspy.com/api.php?request=appdetails&appid=1145360) | 16.2 | 31.5 | 1.9 | much power, story |
| [Dead Cells](https://steamspy.com/api.php?request=appdetails&appid=588650) | 14.8 | 33.1 | 2.2 | weapons, forge, 5-step ladder |
| [Brotato](https://steamspy.com/api.php?request=appdetails&appid=1942280) | 14.1 | 46.4 | 3.3 | characters, 5-step ladder |
| [Halls of Torment](https://steamspy.com/api.php?request=appdetails&appid=2218750) | 10.1 | 22.8 | 2.2 | quests that give power |
| [Enter the Gungeon](https://steamspy.com/api.php?request=appdetails&appid=311690) | 6.7 | 23.6 | 3.5 | variety only |
| [Nuclear Throne](https://steamspy.com/api.php?request=appdetails&appid=242680) | 5.2 | 21.7 | 4.1 | variety only |

- GameDiscoverCo sampled public Steam profiles across the top 250 games per tag: twin-stick shooters have a median near **2.2 hours**, close to the bottom; roguelites are above 5.4 hours — [GameDiscoverCo](https://newsletter.gamediscover.co/p/which-game-genres-get-the-most-playtime).
- A study of more than 3,000 Steam games found that total playtime follows one skewed curve (Weibull): many short players, few very long ones — [Game Developer](https://www.gamedeveloper.com/business/the-playtime-principle-mining-5-billion-hours-of-play-on-steam) [snippet].

### Inferences
- **Two shapes [inference].** Isaac, Nuclear Throne and Gungeon have a mean 3.5-5 times the median: a few devotees, many who leave early. Hades and Hades II sit under 2: most stay for the story, then finish. Genre, price and bundles also differ, so this is a pattern and not a proof.
- **The twin-stick shooters without power growth are lowest [inference].** Gungeon and Nuclear Throne show the weakest medians and only about 20% reach the end. This speaks *against* the popular view that pure skill is simply better. It could also be their difficulty: Isaac has no power growth either and holds far more people.
- **Loss per ladder step [inference, computed from the first table].** Brotato keeps about 87% of players per step, Slay the Spire about 86% (Ascension 0 to 10), Dead Cells roughly 56-78% (Boss Cells). Losses multiply, so the number of steps **and** the loss per step decide how many see the last one: Dead Cells loses about as many in 5 steps as Slay the Spire in 10.

| Stage | What holds players there | Evidence |
|---|---|---|
| Runs 1-20 | frequent, visible, reachable unlocks; first boss kills; a loss that still gives something | heavy progression motivates sooner ([Åslund 2026](https://his.diva-portal.org/smash/get/diva2:2072480/FULLTEXT01.pdf)) |
| About 20-50 | the first win opens something new: a second goal, story, new heroes, a first harder step | Hades 46.5% to 23.2%, Brotato 72.8% to 54.6% |
| About 50-100 | chosen difficulty, marks per hero, challenges that force another play style | 7-15% reach the middle of long ladders |
| 100+ | self-set goals, leaderboards, full collection; a small minority | 1-5% full completion |

The run numbers are my grouping, not measured limits.

### Gaps
- No developer publishes retention by number of runs. I found no figure for "runs until quitting" in any of these games.
- Slay the Spire 2 returns no achievement data yet.

## 2. Permanent upgrades or pure skill?

### Takeaway
Both work, for different people. Power growth motivates early but hides skill; variety-only makes wins feel earned but starts slowly. For a game with a leaderboard, variety-only is the consistent choice, and its weakness (nothing seems to happen after a loss) can be repaired without power.

### Cited findings
- A 2026 master's thesis compared Hades II (heavy) with Isaac (minimal): ten recorded hours per game plus roughly 15-20 Reddit threads each. Heavy progression keeps up motivation sooner but can hide mastery; minimal progression makes the achievement feel more personal but takes longer; without upgrades, unfair moments hurt more. One researcher, a fan of the genre, and a small sample — [Åslund, University of Skövde](https://his.diva-portal.org/smash/get/diva2:2072480/FULLTEXT01.pdf).
- The same thesis: Hades II players describe the start as the hardest part, later find it too easy and raise the difficulty themselves; feelings of earned mastery return around 32-40 Fear. Isaac threads split about 60/40 between "player error" and "unfair". Some Isaac players lost interest where the next big milestone was hundreds of hours away; one was hooked only after understanding how much there was to complete — [same source](https://his.diva-portal.org/smash/get/diva2:2072480/FULLTEXT01.pdf).
- Ball x Pit's lead developer Kenny Sun said of his own 2025 hit that skill levels off early and that it is about "pretending that you're getting better by getting better stats" — [Kotaku, citing Game File](https://kotaku.com/ball-x-pit-vampire-survivors-balatro-roguelike-2000642155) [snippet]. The game still [passed $10M on Steam](https://appmagic.rocks/blog/BallxPit-10M-Steam) [snippet]. So stat growth sells; it does not teach.
- Gungeon's programmer Brent Sodman: progression adds events, items, rooms, weapons and enemies to later runs, not a stronger character — [GameRevolution](https://www.gamerevolution.com/originals/463743-enter-the-gungeon-developer-what-makes-good-roguelike-interview) [snippet].
- Gungeon's currency: bosses drop 1-3 on floor 1 up to 2-5 on floors 3-4, doubled for a kill without damage; it buys items for later runs, shortcuts, modes and characters — [Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit). The doubling pays skill, not time.
- McMillen left out a difficulty menu in Isaac: harder content was added as players progressed, and good play earned items for later runs. It started with about 100 items and 5 characters — [postmortem](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-). Repentance+ has 641 secrets — [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements).
- Risk of Rain Returns' co-founder Paul Morse did not want all the fun locked away; many unlocks come from normal play, others are to be hunted with knowledge — [Game Developer](https://gamedeveloper.com/design/risk-of-rain-interview) [snippet].
- Forum players mostly accept sideways unlocks and dislike permanent stats, since the win then feels bought — [ResetEra](https://www.resetera.com/threads/do-you-like-meta-progression-in-your-roguelikes-roguelites.1341955/) [snippet, opinion]. Forums over-represent experts.

### Against the popular opinions
- "Grind keeps people": Rogue Legacy 2's first patch after release made growth *cheaper* (living-safe converter 700 to 375, gold-chest ore bonus 150% to 200%) to speed up the early, middle and late game — [GamingBolt](https://gamingbolt.com/rogue-legacy-2-patch-v1-0-1-buffs-ore-scaling-skills-living-safe-and-much-more). Hades II's first big update after release lowered decoration prices, refunded the difference, and made character prophecies unfold faster — [RPG Site](https://www.rpgsite.net/news/18865-hades-2-new-patch-true-ending-events-change-switch-2-pc-steam), [PCGamesN](https://www.pcgamesn.com/hades-2/patch-notes-true-ending-update).
- "More unlocks are always better": a new item can make the pool worse. A Dead Cells guide advises unlocking only the weapons you like — [TrueAchievements](https://www.trueachievements.com/game/Dead-Cells/walkthrough/2) [snippet, opinion]. This game's five seals already answer that.
- "Easier is worse": in a randomised experiment in a free puzzle game with over 300,000 players, those at risk of leaving were randomly given easier levels or not; the first group played about one more day and ten more rounds within a month (about 20% more engagement) and also spent more — [Ascarza, Netzer, Runge 2025](https://www.columbia.edu/~on2110/Papers/Personalized_games.pdf) (sample of about 330,000 and effect size checked in the paper). It is a mobile match-3 game, so only the direction carries over.

## 3. Difficulty ladders: ascension, heat, boss cells

### Takeaway
There are two models: a fixed line (one step at a time, easy to understand) and a menu (choose your own handicaps, much more variety per unit of work). New games shorten the line. Good steps change behaviour; bad steps only raise numbers.

| Game | Model | Size | Tracked | Pays | What the steps change |
|---|---|---|---|---|---|
| [Slay the Spire](https://slaythespire.wiki.gg/wiki/Ascension) | line, stacking | 20 | per character | prestige | elites 60% more often (1), damage (2-4), healing (5), health (7-9), new enemy moves (17-19), two final bosses (20) |
| [Slay the Spire 2](https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Ascension) | line, stacking | 10 | per character | prestige | elites, healing, gold, potion slot, curse, prices, card quality, health, damage, double boss |
| [Hades](https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards) | menu | 15 conditions, 1-5 ranks each; maximum 63 Heat ([TheGamer](https://www.thegamer.com/hades-heat-pact-punishment-trivia/) [snippet]) | per weapon | boss rewards become available again at each new Heat step | enemy damage +20% to +100%, timer, new boss versions, fewer choices |
| [Dead Cells](https://deadcells.wiki.gg/wiki/Boss_Stem_Cell) | line | 5 | per save | better gear, new areas; the real ending belongs to the fifth | fewer healing points until none, more dangerous enemies, malaise |
| [Risk of Rain 2 Eclipse](https://riskofrain2.wiki.gg/wiki/Eclipse) | line, stacking | 8 | per survivor | icon only | start stages at half health, half healing, enemies 40% faster, cooldowns halved, permanent damage |
| [Brotato](https://brotato.wiki.spellsandguns.com/Dangers) | line | 0-5, plus a newer step | best level shown per character, but one win with **any** character opens the next step for all ([Steam thread](https://steamcommunity.com/app/1942280/discussions/0/6975585154581530066) [snippet]) | a character per step | new enemies (1), elites or hordes (2, 4), +12/26/40% health and damage (3-5), two bosses (5) |
| Balatro | line, stacking | 8 stakes ([Dot Esports](https://dotesports.com/indies/news/all-balatro-stakes-in-unlock-order) [snippet]) on 15 decks | per deck and per joker | stickers | rules such as perishable jokers |

### Cited findings
- Slay the Spire 2 moved its steps around for over a year (level 10 itself was added in September 2025 and reworked three times until January 2026) before landing on 10 with the double boss — [wiki change history](https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Ascension).
- In spring 2026 its makers called the base difficulty very hard and began to widen the gap: low steps easier, high ones not — [PCGamesN](https://www.pcgamesn.com/slay-the-spire-2/update-patch-notes-ironclad-neow). Review bombing followed one balance beta, and the studio replied that no change is necessarily permanent — [GamesRadar](https://www.gamesradar.com/games/roguelike/slay-the-spire-2-devs-respond-to-a-flurry-of-bad-steam-reviews-aimed-at-its-first-balance-patch-this-progress-will-not-be-linear-and-no-change-is-necessarily-permanent/) [snippet].
- Hades pays per step and per weapon, so a jump to Heat 5 gives up the rewards of 1-4; the guide advises raising it by one at a time — [RPG Site](https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards). That pulls players up in small steps and across weapons.
- Filling Eclipse for a whole roster means 104 wins with 13 survivors — [mod page](https://thunderstore.io/package/Nuxlar/EasierEclipseClimb/) [snippet]. That someone made a mod to shorten it shows the cost of multiplying steps by characters.
- Mega Crit tuned by logged data (from three graphs to at least 90) but still valued a single well-argued post — [Game Developer](https://www.gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder).

### Inferences
- With 8 heroes, a 20-step ladder per hero is 160 wins and a 10-step one 80. Tracking the best level per hero is fine; *requiring* all of them is not.
- **[repo]** Hard and Nightmare mostly raise numbers (health 1.35x / 1.75x, damage 1.25x / 1.5x, speed 1.15x / 1.3x), plus champions, hearts and shops. Steps that change behaviour are the unused space, and the two-boss idea shows how to reuse existing bosses.

### Gaps
- Hades' ranks in the RPG Site table add up to about 61, not 63; one rank there is probably wrong. I found no developer statement on why Ascension was added.

## 4. Help for weaker players

- God Mode in Hades: 20% damage resistance at once, +2% per death, up to 80%; it can be switched at any time. Enemies stay unchanged so that players learn real patterns. Kasavin doubts that it fits other games as it is — [Inverse](https://inverse.com/gaming/hades-god-mode-interview).
- Dead Cells' Assist Mode does not block achievements or Boss Cells, but hides Daily Challenge scores — [Prima Games](https://primagames.com/tips/dead-cells-breaking-barriers-assist-mode-explained) [snippet]. That is a clean rule: help everywhere, not on the board.
- Rogue Legacy 2's House Rules change enemy health and damage and can switch off contact damage — [Steam page](https://store.steampowered.com/app/1253920/Rogue_Legacy_2/) [snippet].
- **[inference]** Since in 5 of the 10 games more than half of the owners never win once (46.5% do in Hades, *with* God Mode), helping people to the first win reaches more of them than anything built for run 100.

## 5. Endings and story as a reason to go on

- Hades: the first ending comes after one clear, the true one after ten — [RPG Site](https://www.rpgsite.net/feature/10275-hades-how-to-get-the-true-ending) [snippet]. Half of the first-time winners get there (46.5% to 23.2%, section 1).
- The epilogue after it depends partly on chance; one guide speaks of 30 clears or more — [Gameranx](https://gameranx.com/features/id/209933/article/hades-how-to-reach-the-epilogue-one-for-the-ages-achievement-guide/) [snippet]. Only 8.4% see it. A goal with hidden, random conditions loses people.
- Cobalt Core: 6 crew members with 3 memories each, one per win; all 18 open the finale. The writer's argument: without an ending there is no clear reason to go on after the first win, and a real ending also tells players they are *done* — [analysis](https://12oi3.github.io/article/2026-01-19-CobaltCore-GameLog%233/) [opinion].
- Isaac's original had 13 endings; the first ten mostly presented new unlocks, the last three hinted at the story — [Wikipedia](https://en.wikipedia.org/wiki/The_Binding_of_Isaac_(video_game)) [snippet].
- Warning from Hades II: many found the true ending disappointing after the long way there; the first big patch reworked it, required more clears and added a way to replay it — [RPG Site](https://www.rpgsite.net/news/18865-hades-2-new-patch-true-ending-events-change-switch-2-pc-steam), [PC Gamer](https://www.pcgamer.com/games/action/hades-2s-first-post-launch-update-attempts-to-fix-the-true-ending-that-nobody-really-liked) [snippet]. The longer the wait, the higher the expectation.

## 6. What the research says

### Takeaway
Feeling capable and free to choose goes with enjoyment. Informative feedback helps; expected rewards for merely taking part can hurt. The famous "perfect balance of difficulty and skill" failed in recent strict tests, while novelty and progress look more important than thought.

### Cited findings
- **Self-determination theory:** four studies found that in-game autonomy and competence go with enjoyment, preference and well-being after play; in an online game, autonomy, competence and relatedness each predicted enjoyment and future play — [Ryan, Rigby, Przybylski 2006](https://link.springer.com/article/10.1007/s11031-006-9051-8) [snippet]. Mostly self-reports.
- **Blocked competence:** seven studies found that games or controls that impede the feeling of competence raise aggressive feelings, whether or not the content is violent, and that competence went with motivation to play. Samples such as 99 and 101 students — [Przybylski et al. 2014](https://selfdeterminationtheory.org/wp-content/uploads/2014/07/2014_PrzyDeciRigbyRyan_JPSP1.pdf). Unclear deaths and poor controls frustrate, not difficulty alone.
- **Against flow and balance:** a pre-registered study (n = 311) set difficulty through an AI opponent; the ratio of difficulty to skill had no significant effect on enjoyment or engagement — [Cutting et al. 2023](https://www.ncbi.nlm.nih.gov/pmc/articles/PMC9890114/) [snippet]. The follow-up (n = 309) found no effect on play behaviour and no inverted U; the authors suggest appraisal, novelty and progress instead — [Deterding and Cutting 2023](https://spiral.imperial.ac.uk/entities/publication/a565b0e3-1e01-4814-a842-635dac144d23). Short sessions of one board-like game, so not a proof for months of play.
- **Novelty:** in a survey of 390 players, novelty was separate from the three classic needs and predicted concentration, satisfaction and commitment by itself — [Kosa and Uysal, summary](https://www.universityxp.com/research/2026/4/14/exploration-of-novelty-as-part-of-the-player-experience-of-need-satisfaction-in-games). A survey shows no cause.
- **Rewards:** a meta-analysis of 128 experiments, measured by what people do freely afterwards: rewards for taking part d = -0.40, for finishing -0.36, for performance -0.28; **unexpected** ones 0.01 (no effect); **positive feedback +0.33** — [Deci, Koestner, Ryan 1999](https://depts.washington.edu/techdocs/papers/deciExtrinsicRewardsAndIntrinsicMotivation99.pdf). These were mostly real prizes in laboratories, not unlocks inside a game.
- **The other side:** Cameron and Pierce concluded in 1994 that rewards do not harm motivation overall. Their later work still finds harm for interesting tasks when rewards are tangible, promised and loosely tied to performance — [Cameron, Banko, Pierce](https://link.springer.com/doi/10.1007/BF03392017) [snippet].
- **Points, levels, leaderboards:** in an online image-tagging experiment they raised output but changed neither competence nor intrinsic motivation — [Mekler et al. 2017](https://glassmanlab.seas.harvard.edu/annotated_works/mekler17.pdf) [snippet]. Critics note that the task was dull to begin with — [Gamification Research](https://gamification-research.org/2014/08/gamification-absolved-2/) [snippet].
- **Leaderboards for low ranks:** results conflict. Some studies find discouragement, others more effort; showing only close neighbours is proposed as gentler but little tested — [LSE](https://researchonline.lse.ac.uk/id/eprint/115983), [Emerald](https://emerald.com/insight/content/doi/10.1108/INTR-12-2021-0897) [search summary only; not checked which result belongs to which paper].
- **Head start:** with two stamps already on a card, 34% finished it against 19%, for the same number of purchases — [Nunes and Drèze 2006](https://ideas.repec.org/a/oup/jconrs/v32y2006i4p504-512.html) [snippet]. A car wash, but it supports showing goals that are already partly done.

### Inferences
- The run-end screen (earned achievements, two nearest goals **[repo]**) is on the right side of this: it is feedback and shows started goals.
- Prefer rewards that say something about skill, or that surprise. Avoid pay for mere attendance.

## 7. Known harms

- **Obligation:** in a survey of 178 players about daily and seasonal rewards most were positive, but some felt it was a chore or a job, and missing out or breaking a streak annoyed them. Playing *only for* such rewards went with obsessive passion, a small to medium effect (a correlation, no proof of cause). Advice: optional bonuses, and a second way to earn what was missed — [Frommel and Mandryk 2022](https://research-portal.uu.nl/ws/files/140472596/3549489.pdf).
- **Regulators' view:** the German consumer federation lists prompting people to play daily as a manipulative pattern — [vzbv 2025](https://www.vzbv.de/sites/default/files/2025-04/25-03-11_Additional_information_vzbv_manipulative_design_online-games.pdf) [snippet].
- **Playtime itself is not the harm:** 38,935 players of seven games, with playtime logs: little to no causal effect of time on well-being. Playing because one wants to went with better well-being, playing because one feels one must with worse — [Vuorre et al. 2022](https://pmc.ncbi.nlm.nih.gov/articles/PMC9326284) [snippet].
- **Grind hiding skill:** section 2. **Pool dilution:** section 2. **Endless checklists:** Dead God is owned by 3.6%, and the thesis found players lost in the long gap before it.
- **Front-loaded costs:** a developer blog reports a sharp drop at 5-7 hours in an early-access roguelike, blamed on early progression prices — [Wayline](https://www.wayline.io/blog/roguelike-early-access-retention-postmortem) [snippet; game not verifiable, weak source].

## 8. Challenges, dailies, collections

- **Dailies reach a minority even in big games [data]:** 23.8% have won a Slay the Spire daily, 23.2% finished one daily run in Dead Cells, 7.8% reached 7-3 on a Nuclear Throne daily (pages in section 1). A daily is an extra, not the backbone.
- Balatro's maker put in challenges and achievements to get players to explore the design, as an optional to-do list — [GamesRadar](https://www.gamesradar.com/games/roguelike/balatro-dev-says-solitaire-exists-at-the-peak-of-game-culture-and-was-debatably-the-most-important-inspiration-for-his-poker-roguelike) [snippet]. 13.9% have completed any one challenge [data].
- Risk of Rain 2 gives each survivor two to four challenges that unlock another skill or a skin — [Epic Games](https://store.epicgames.com/news/the-most-rewarding-challenges-in-risk-of-rain-2?lang=ja) [snippet]. The challenge teaches the hero, and the reward is a new way to play that hero.
- Brotato pays out through its characters: about 60 of its challenges are held by 12-25% of players each [data]. Many small goals at a similar level keep far more people busy than one giant goal.

## 9. What this means for a game like ours

### Where the game stands [repo]
- 43 achievements, each unlocking a hero, item, mode or title. Marks for 8 heroes on Normal, Hard and Nightmare. 6 Trials. Daily Rite. Nothing raises damage, health or speed. The research supports this base; do not replace it.
- **The road ends early.** The last structured goals are one win on Hard, one on Nightmare, and a Normal mark with all 8 heroes ("Eternal Veilbound"). A Nightmare win also grants the lower marks, so 8 wins can fill all 24. Hard and Nightmare marks give a skin; nothing rewards the full set. Beyond floor 4 no achievement exists for the endless floors.
- **Soul Ash runs dry.** On sale: 16 vestments at 15 = 240, and the Spectral skin at 25 (bought once for all heroes) = 265. One-time income: 43 achievements x 5 = 215 and 6 Trials x 15 = 90 = 305. A won Normal run adds 25 more. Only consecrating (30 each) remains, and it gets pointless as achievements unlock the same items. (Computed from `scripts/systems/MetaCatalog.cs` and `ProgressionManager.cs`.)
- **The past Daily Rite is lost** once the day is over. Also: the hero of the day is "days modulo number of heroes", so adding a ninth hero changes the hero of every past and future date, and the server must change at the same time.

### Ideas, best value for the effort first
Effort is relative: S = data and small UI, M = a new system with tests, L = new content and balancing. All reasons are inferences from the sections above.

| # | Idea | Value | Effort | Why | Watch out for |
|---|---|---|---|---|---|
| 1 | **Give Soul Ash a purpose or an end.** Either say "everything is yours", or add sideways goods: a third vestment per hero, more seals, a practice fight against a boss already beaten, colours for trails | high | S | a currency without use turns every run's reward into noise (2) | no stats; do not raise prices to stretch it (7) |
| 2 | **Goals for the marks already tracked:** all Hard marks, all Nightmare marks, floors 5 / 7 / 9 in the endless part, each with a title, frame or palette | medium-high | S | fills the empty 50-100 stretch with existing data (1) | cosmetic only; endless bosses get shorter instead of longer today, so settle that first |
| 3 | **Chronicle and better run end:** personal bests per hero, "first time you beat X", progress against your own earlier runs, one suggested next goal | medium-high | S-M | feedback about skill is the reward type with the best evidence (6); it also repairs the weakness of variety-only progression: losses that seem to give nothing | keep it short; no shaming |
| 4 | **Open archive of past Daily Rites,** playable any time, unranked | medium | S | removes the fear of missing out, the main documented harm (7); the seed already comes from the date | fix the hero rotation against roster changes first; no streaks, ever |
| 5 | **A menu of vows above Nightmare or Hard** (the roadmap's "stacked modifiers"): 8-10 conditions with 1-2 ranks each, a visible sum, best sum saved per hero, a small reward at about 3, 6 and 10 | very high | M | the most long-term play per piece of work; choice serves autonomy; Hades' model fits 8 heroes better than a line (3) | conditions should change behaviour, not only numbers; each must be fair to blade and ranged; seeds must stay stable; unranked, or a board of its own later, since the server is not to be touched |
| 6 | **A story over about 8 wins:** the first win with each hero shows one short memory, all eight open a final scene | very high | M | gives winners a reason to go on and a clear end (5); uses marks that exist; asks for variety, not repetition | write it as short text with existing art; show "3 of 8"; no hidden or random conditions; make the last scene worth it (Hades II) |
| 7 | **Optional help mode:** some damage resistance that grows a little per death | high for new players | S-M | in many games most owners never win (1, 4) | off by default, off the leaderboard, still earns achievements; Normal stays as it is |
| 8 | **Two mastery challenges per hero** that teach the hero's own power, rewarding another version of that power or a vestment | high | M-L | best way to give 8 heroes depth (8) | up to 16 variants to balance and to make clear by sound and sight; start with two heroes |
| 9 | **A two-boss finale as the top vow** | medium-high | M | used by both Slay the Spire games as the last step; reuses the three bosses | readable telegraphs with two bosses; fairness for blade heroes; must pass the boss checks |
| 10 | **A real final boss behind the memories** | high | L | strongest ending | new boss with art, sound and tests; only if the hand-in date allows |

**If only three things are built: 1, 6 and 5, in that order.** Together they cover runs 1-20 (Ash means something), 20-50 (a story with an end) and 50-100 (chosen difficulty).

### What not to do
- No permanent damage, health or speed: it would break the leaderboard and the fairness promise, and hide skill.
- No login streaks, limited-time rewards or weekly chores.
- No 20-step ladder per hero, and no goal that needs every step with every hero.
- No more "kill 10,000" counters. Existing ones are enough; they pay attendance.
- No large new batch of locked items without looking at pool dilution.

### A plan by stage
| Stage | Reason to start another run | Built from |
|---|---|---|
| 1-20 | unlocks from losses, new heroes, help mode, first win | exists, plus 3 and 7 |
| 20-50 | memories of the 8 heroes and the final scene, Hard, Trials | 6, 1 |
| 50-100 | vows, Nightmare marks, hero challenges | 5, 2, 8 |
| 100+ | own records, leaderboard, daily and archive, endless | 4, 2 |

### How to check whether it works
- A single tester cannot show retention. Ask 5-10 players after their first win one question: "What would you do next?" If they have no answer, the goal is not visible.
- Useful local counts: runs until the first win, runs after the first win, share of runs with a hero other than the favourite, unspent Ash.

## 10. Open questions and weak spots
- Run-by-run retention does not exist in public; sections 1 and 9 use stand-ins.
- Pages that did not open (Fandom wikis, Kotaku, GameRevolution, PubMed Central) are marked [snippet]. Verify them before quoting any of them in the thesis.
- I found no peer-reviewed study that tests permanent upgrades against pure skill in roguelites. The closest is one student thesis.
- Game choice is biased towards successes; failed games with the same systems are missing.
- The length of a run and the real win rate of human players in this game are unknown to me, so the reward steps in idea 5 and the 8 wins in idea 6 need a play test.

## Fact check

Done on 2026-12-24 by a second reader. The note is complete, it does not break off. "Holds" means the source was opened again and says this.

| Claim | Result |
|---|---|
| Steam shares in section 1 | read again from Steam's public interface for nine of the ten games (not Isaac); the values compared agree within 0.1 points |
| "7 of 8 games, 20-52%" | **corrected**: the table has ten games and six of them are in that range |
| "Short ladders hold players better" | **not proven**: Dead Cells' five steps end at 8.6% |
| Brotato's ladder is tracked per character | **corrected**: one win with any character opens the next step. It is therefore far cheaper to climb than Slay the Spire's, which counts per character |
| "Half or more never win once" | **corrected**: 5 of 10 games |
| SteamSpy hours | all 14 rows read again, all agree. They remain estimates |
| Twin-stick median 2.2 hours, roguelites above 5.4 | holds (article of August 2025) |
| Slay the Spire 2: 10 steps, moved for over a year, double boss last | holds (October 2024 to April 2026) |
| God Mode: 20%, +2% a death, up to 80%, Kasavin's doubt | holds |
| Hades' true ending after 10 clears; half of the first winners get there | holds; several guides agree on ten |
| Cobalt Core: 6 x 3 memories, one per win | holds in two guides [snippet]; "18 wins" is the product, no guide states it |
| Rewards: 128 studies, -0.40 / -0.36 / -0.28 / 0.01 / +0.33 | holds, read in the paper |
| Balance of difficulty and skill: n = 311 and n = 309, no effect | second study holds (abstract read); the first rests on search results, its page was blocked |
| Daily rewards: 178 players, chore, obsessive passion | holds, read in the paper |
| Easier levels in a puzzle game | holds, now read in the paper |
| Rogue Legacy 2: 700 to 375, 150% to 200% | holds by search results that quote the patch notes |
| Soul Ash: 265 on sale, 305 from one-time awards | recalculated from the code (16 x 15 + 25; 43 x 5 + 6 x 15), correct |

**What this changes for the plan:** the menu of vows (idea 5) still stands on choice and variety, not on "short ladders work". If a ladder is built, let one win with any hero open the next step.
