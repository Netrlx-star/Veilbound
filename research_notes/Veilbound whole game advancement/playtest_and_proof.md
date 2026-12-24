# Playtesting and proof with 2 to 10 people

Researched 2026-12-24. Marks: **[read]** = the page or paper was opened; **[snippet]** = only a search summary was seen; **[calc]** = own calculation; **[repo]** = checked in this project.
Developer talks and interviews report what a studio says about itself. Reviews and blogs are opinion.

**Short answer**
- 2 to 10 people are enough to find problems and to check that a fix worked. They are not enough to prove "fun", a win rate or hero balance.
- Best plan (a recommendation, not a tested result): small rounds of 2 to 3 new people, fix, test again. Watch silently, record the screen, talk afterwards over the recording.
- Bots can carry balance comparisons ("which boss is harder"). They can't predict how often people win.
- The convincing proof is a chain: problem seen, change made, problem gone with new people. Plus one honest table with ranges.

## 1. How many people are enough, and for what?

### Takeaway
Five or six people find most of the *common* problems. Any percentage from ten people is so vague that it should be shown as a count with a range.

### Cited findings
- Faulkner drew 100 simulated groups from a larger test. Five users found 85% of the problems on average, but the worst group found only 55%. With ten users the average was 95% and the worst 82%. — [Human Factors International on Faulkner 2003](https://humanfactors.com/newsletters/enough_is_enough.asp) [read; secondary source, the [paper's abstract page](https://pubmed.ncbi.nlm.nih.gov/14587545/) could not be opened]
- The "5 people find 80%" rule holds only for problems that hit about 31% of users or more. Rarer ones need more people. — [Medlock et al. 2002](https://jpattonassociates.com/wp-content/uploads/2015/04/rite_method.pdf) [read]
- A games user researcher advises per kind of player: 6 to find problems (one may not show up), 12 to understand who the players are, 100 to measure opinions (about 10% margin of error). — [Bromley](https://gamesuserresearch.com/how-many-players-do-i-need-for-a-playtest/) [read]
- The same author says a test with only two or three people should still be run. — [Bromley](https://gamesuserresearch.com/how-many-players-do-i-need-for-a-playtest/) [snippet]
- In academic human-computer papers (CHI 2014) the most common sample size was 12, in a range from 1 to 916,000. — [Caine 2016](https://open.clemson.edu/computing_pubs/28) [read, abstract]
- For small groups, a 95% range for a rate should use the "adjusted Wald" method (add about two successes and two failures). — [Sauro and Lewis 2005](https://lgreski.github.io/datasciencedepot/references/EstimatingCompletionRatesSauro-Lewis.pdf) [snippet]
- A review of games research at CHI PLAY found that significance tests are often misused on exploratory questions, which risks false positives. — [Vornhagen et al. 2020](https://acris.aalto.fi/ws/portalfiles/portal/44527123/NHST_at_CHI_PLAY_CameraReady.pdf) [snippet]

### Tables [calc]

Chance to see a problem at least once, by how many players it affects (1 - (1 - p)^n):

| People | hits 10% | hits 20% | hits 31% | hits 50% |
|---|---|---|---|---|
| 2 | 19% | 36% | 52% | 75% |
| 3 | 27% | 49% | 67% | 88% |
| 5 | 41% | 67% | 84% | 97% |
| 8 | 57% | 83% | 95% | 100% |
| 10 | 65% | 89% | 98% | 100% |

What a count really says (adjusted Wald, 95%):

| Seen | True rate may be |
|---|---|
| 5 of 5 | 51 to 100% |
| 6 of 8 | 40 to 94% |
| 0 of 8 | 0 to 37% |
| 10 of 10 | 68 to 100% |
| 5 of 10 | 24 to 76% |
| 20 of 20 | 81 to 100% |
| 50 of 100 | 40 to 60% |
| 200 of 400 | 45 to 55% |

When each person tries both versions and names the better one (two-sided sign test): 6 of 6 gives p = 0.031, 8 of 9 gives 0.039, 9 of 10 gives 0.021. But 5 of 5 (0.063), 7 of 8 (0.070) and 8 of 10 (0.109) miss the usual 0.05 line.

### Inferences
- "Before and after" with different people can't be proven with ten testers unless the effect is huge. "Each person tries both, in mixed order" can.
- Ten runs by one person are not ten independent results. Report per person first, then runs.

### Gaps
- No study was found on how many players a *roguelite* test needs. The figures come from software usability.

## 2. How to watch

### Takeaway
Silent watching plus a talk over the recording probably fits a fast action game best (not proven; experts disagree, and two of the best-known tests below had players talk while playing). Thinking aloud is said to disturb play. The builder in the room makes people kinder than they are.

### Cited findings
- **Age of Empires II (tutorial), the best documented small test:** 16 people, none with experience in the genre. The first change came after person 1. Of 31 problems, 30 got a fix (97%). Six fixes failed and had to be fixed again. The last six people met no fixed problem again; the authors work out that this makes it 88% likely that problems hitting 30% of players are fixed, but only 47% for those hitting 10%. — [Medlock et al. 2002](https://jpattonassociates.com/wp-content/uploads/2015/04/rite_method.pdf) [read]
  - The method, as the paper describes it, has people **think aloud** while they play. This test is therefore no evidence for silent watching.
  - Its table gives 6 re-fixes of 36 fixes as "20%"; 6 of 36 is 17%. Cite the counts, not the percentage.
  - The team wrote down *before* the test what every player must be able to do, and counted failures (could not go on) apart from errors (confused).
  - Errors sometimes rose after a fix, because people then got further into the game.
  - The authors' own warning: a problem seen with 1 to 3 people may be a one-off. Fix at once only if cause and solution are obvious. Their first guess at a wording problem was wrong and failed with the very next person.
- **Valve (Left 4 Dead, Team Fortress 2):** designs are treated as guesses and playtests as experiments. The slides value what people do above what they say, and warn that an observer in the room biases results. — [Ambinder, GDC 2009](https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ValvesApproachToPlaytesting.pdf) [read]
  - On thinking aloud: good for "why" questions, but it gets in the way of play and is inaccurate.
  - On group talks: people follow each other. Valve's order is survey, then single talk, then group.
  - On surveys: 1 to 7 difficulty ratings per enemy and ranking the weapons, not open questions.
  - The slides say these tests are for fun, not for balance or bugs.
- **Left 4 Dead:** watching showed that players could not find teammates in trouble; outlines through walls were the answer. — [Game Watch on the talk](https://game.watch.impress.co.jp/docs/news/080132.html) [snippet]
- **Portal:** testing began after about one week, with one half-finished room. — [Game Maker's Toolkit](https://gmtk.substack.com/p/valves-secret-weapon) [snippet]
- **Halo 3:** about 20 people every two weeks, some 600 people and 3,000 hours in all. A box asked every few minutes how engaged or frustrated they were, and players spoke their thoughts aloud. — [Wired 2007, copy](https://wirednews.pages.dev/2007/08/ff-halo-2) [read on a mirror, not on wired.com]
  - Fixes from data: steps against walking back where players got lost; the aiming mark turns red in range because people wasted ammunition; a limit on the tank's barrel because people blew themselves up.
- **Talking over the recording:** the player plays undisturbed for up to 30 minutes, then comments on the video. The researcher asks only what they were doing and what they felt, and tells them not to guess. The pilot had just four people and still gave about 90 minutes of comments. The authors warn that long, repetitive sessions blur in memory. — [Gow et al. 2010](https://www-users.york.ac.uk/~pc530/pubs/Gow_cgat2010.pdf) [read]
- **Politeness, measured:** in 450 interviews people were about 2.5 times more likely to prefer a technology they believed the interviewer had made, even when both were identical. With a foreign interviewer and a translator it was 5 times. — [Dell et al. 2012](https://www.microsoft.com/en-us/research/?p=162695) [abstract read; the count of 450 is snippet]. It was done in Bangalore with phone videos, so the direction carries over, not the number.

### Evidence against popular opinions
- **"Do what players ask for."** Dead Cells is quoted for changes from player feedback (40 to 50% in early access, the designer's estimate). — [Game Developer](https://www.gamedeveloper.com/design/how-player-criticism-helped-make-i-dead-cells-i-the-game-it-is-today) [snippet]. The same studio saw players shoot from far away, limited ammunition, and made bows too weak against bosses. A second repair was needed. — [Game Developer](https://gamedeveloper.com/design/how-watching-people-play-i-dead-cells-i-incorrectly-influenced-its-designers) [read]
  - Lesson: watching finds the problem. The first solution still needs a test, above all for ranged against blade.
- **"Five users are enough."** True on average, but one group of five missed 45% (part 1).
- **"Friends are useless as testers."** They are poor judges of *fun*. Whether they find the door, notice the parry sign or die to the same attack can't be polite. (Inference from the sources above.)

### Gaps
- No controlled study was found that measures how much thinking aloud hurts play in an *action* game. The advice rests on experts (Valve) and theory.

## 3. Which questionnaire?

### Takeaway
Use the Player Experience Inventory (PXI). Avoid the Game Experience Questionnaire (GEQ), although it is popular. With under ten people show each answer as a dot and don't test for significance.

### Cited findings

| Tool | Length | Evidence | Verdict here |
|---|---|---|---|
| GEQ | long | 73 papers reviewed, own check with 633 people: the seven claimed parts were not found; never formally published. [Law et al. 2018](https://edoc.unibas.ch/66987) [snippet] | avoid |
| PXI | 33 items, 10 parts plus enjoyment | checked with 529 players; free to use with credit. [PXI site](https://playerexperienceinventory.org/) [read] | best for one final round |
| PXI in German | 33 items | checked with 506 people, ten parts confirmed. [Graf et al. 2022](https://dl.gi.de/handle/20.500.12116/39221) [snippet] | use it if testers speak German |
| miniPXI | 11 items, English only on the site | reliability .51 to .83, average .68; valid for 9 of 11 parts. [Haider et al. 2022](https://www.researchportal.be/en/publication/minipxi-development-and-validation-eleven-item-measure-player-experience-inventory) [snippet] | good for short rounds |

- Same people, same game, three weeks later (100 people, spread over four games, miniPXI): enjoyment .70, progress feedback .65, clear goals .62, looks .63 were moderate. Challenge .42, mastery .45, control .48 and immersion .37 were poor. — [Haider et al. 2024](https://arxiv.org/html/2407.19516v1) [read]
- One question about recommending the game to a friend was steadier (.79). The authors warn that it does not describe the experience. — [same](https://arxiv.org/html/2407.19516v1) [read]
- Rules for PXI: a 7-point scale from -3 to +3, right after playing, average the three items of each part. Changing the scale breaks comparison with the site's benchmark data. — [PXI guide](https://playerexperienceinventory.org/docs) [read]

### Inferences
- A home-made translation of the miniPXI is no longer the checked tool. Say so if it is used.
- Challenge and mastery matter most in a roguelite and are exactly where single questions are weak. Take those from the run log instead (deaths, damage, tries per boss).

### Gaps
- The benchmark page gave no readable numbers, so there is no reference score for a comparable game.
- The PXI guide names no minimum sample.

## 4. What to log in a run

### Takeaway
Log choices and causes, not only totals: what was offered and refused, and which attack did the damage. Start with a few questions and write the log for those.

### Cited findings
- **Slay the Spire (two full-time developers):** from the prototype on, a server stored every decision. Main measures: how often a card is taken *when offered*, over which others, how often it is in winning decks, and average damage taken per enemy. It began with three graphs and grew to at least 90. — [Game Developer 2018](https://gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder) [read]
  - Limits they name: data shows what people do, not how it feels, and you need a question first. One well-argued post was worth more than many calls for a nerf.
  - They changed a card, saw it become too strong, and changed it again. The method was trial and error.
- **Halo 3 and Team Fortress 2:** maps of where players die showed unfair sides of a level. — [Wired copy](https://wirednews.pages.dev/2007/08/ff-halo-2), [Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ValvesApproachToPlaytesting.pdf) [read]
- Valve's warning on statistics: averages hide extremes, and one can see patterns that aren't there. — [Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ValvesApproachToPlaytesting.pdf) [read]
- **Summoners Fate (small team, trade fair):** start, end, result and time of each activity went into a *local* SQLite file because there was no internet. 64% finished a 10 to 15 minute demo. Players who lost the last boss never saw the sign-up page, which only the log made visible. One day's data was damaged by a bug and only partly recovered. — [Game Developer](https://gamedeveloper.com/business/marketing-and-session-data-for-summoners-fate-at-pax-west) [read]

### How far do players of known games get? (Steam, share of players who ever did it, read 2026-12-24)

| Game | Early step | Middle | First full win |
|---|---|---|---|
| [Hades](https://steamcommunity.com/stats/1145360/achievements) | first region 81.7% | second 72.0%, third 58.6% | 46.5% |
| [Dead Cells](https://steamcommunity.com/stats/588650/achievements) | reached the Promenade 92.0% | Concierge 72.2%, Time Keeper 55.7% | Hand of the King 40.4% |
| [Slay the Spire](https://steamcommunity.com/stats/646570/achievements) | - | - | 55.9% with the first hero, 25.9% with the last |

- These are "ever", after many hours, not per run. They are not a target for a 20-minute test. The *shape* is useful: Hades and Dead Cells lose about 10 to 20 percentage points per listed step, with no cliff. (Dead Cells has more stages between the listed ones.)

### What this project has [repo]
- `GameEvents.cs` already announces run start and end, floors, rooms, kills, damage, dashes, relics, synergies, shop purchases, pickups and boss defeats. A log can listen without touching the fight code.
- Missing for good questions: `PlayerDamaged` carries only the amount and whether the hero died, not *who* hit. No event says what was offered and left, or that a boss fight began. A run abandoned by closing the game has no event of its own in the list.
- The table `RunScores` stores only totals per finished run.

### Gaps
- No published first-run win rate was found for Hades, Dead Cells or Slay the Spire.

## 5. Bots for balance

### Takeaway
Bots rank difficulty well if they play somewhat like people. They are poor at absolute win rates. The stronger bot is not automatically the better measuring tool.

### Cited findings
- **Slay the Spire, bots against data from over 75 million human runs:** a step-by-step language model reached a correlation of .87 (act 1) and .71 (act 2) with human boss difficulty, 20 trials per boss. A rule-based expert bot survived almost as well but correlated only .74 and .48. A random bot reached .23 and .29. — [Xiao and Yang 2024](https://arxiv.org/pdf/2410.02829) [read]
  - Limits: one hero with one fixed deck. With an average deck the language models won under 5% of the fights, so they got a stronger one. Each act has only a handful of bosses, so the correlation describes a ranking of very few fights.
  - The authors advise against using such bots for one isolated challenge or for predicting a human win rate. Comparing *relative* difficulty is what they recommend.
  - Remaining health was the finer measure than won or lost.
- **Candy Crush:** a network trained on human moves predicted the success rate of new levels better than a searching bot (mean errors of all models tested: 4.0 to 6.6 percentage points). Under a minute per level instead of 7 days of human tests for 15 levels. — [Gudmundsson et al. 2018](https://www.gwern.net/doc/reinforcement-learning/imitation-learning/2018-gudmundsson.pdf) [read]. It needed the moves of about 1% of all players, far beyond a student project.
- **Different skill levels:** Zook et al. gave a search bot more or less thinking time to imitate good and weak players. — [Zook et al. 2015](https://faculty.cc.gatech.edu/~riedl/pubs/zook-fdg15.pdf) [snippet; board and card games, not action]
- **One developer's bot:** a few hundred seeded runs without graphics showed a 65% win rate for a strong team; two number changes brought it to 31%, near his goal of one in three. — [solodevstack](https://solodevstack.com/blog/balancing-roguelike-headless-harness) [read; own claim, one bot, no ranges]
- Valve names "not game balancing" as the purpose of its human playtests, which fits splitting the work: people for feel, numbers for balance. — [Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ValvesApproachToPlaytesting.pdf) [read]

### What this means for the existing bots [repo]
- The Normal boss table says "survived 5 of 5". That allows a true survival rate anywhere from 51 to 100% [calc]. With 20 of 20 the lower end is 81%, with 100 of 100 it is 96%.
- Survival is at its ceiling for all heroes, so it can't tell them apart. Time can. Hearts lost can hardly do it either on Normal: in 68 of the 96 dodge-bot rows of `docs/boss-measurements.md` the median damage is 0 hearts, and it never passes 1.5. Hard and Nightmare spread more (survival below 5 of 5 in 17 and 29 of 96 rows), and so would a weaker bot.
- Bots find that the Bladesmith kills bosses in roughly a third to a half of the Wanderer's time. That is a claim to *check with people*, not a result about people.

### Gaps
- No study was found that compares dodge bots with people in a real-time action game. For this genre the check has to be done here.

## 6. How a student project convinces

### Takeaway
Graders in the examples look for visible iteration, reasons for rejected ideas, and a demo that works without explanation. Rules at the user's own school decide; none of these examples replaces them. (Two university courses are a thin base for "graders look for".)

### Cited findings
- **University of Washington, game capstone 2023:** 30% for builds and progress, 13% final pitch, 10% demo day, 8% trailer (under 1.5 minutes) and key picture, 7% talks on playtests and planned changes, 5% weekly logs. — [Course page](https://courses.cs.washington.edu/courses/cse481d/23wi/deliverables) [read]
- **Carnegie Mellon, game rubric:** four lines: playable without confusion, mechanics support the intended feeling, originality, and process. Top marks for process need the *rejected* ideas with reasons. Confused players count as a sign of too little playtesting. — [Rubric](https://www.cmu.edu/teaching/assessment/examples/courselevel-bycollege/cfa/tools/rubricsplayables.pdf) [read]
- **MIT game design 2014:** change logs were used to judge how teams took up playtest feedback. — [MIT OpenCourseWare](https://ocw.mit.edu/courses/cms-608-game-design-spring-2014/pages/instructor-insights/assessment-design) [snippet]
- **AI help, one example of school rules (Austria, ministry paper of November 2023):** AI tools are allowed as support. The work must stay attributable to the student. Tool and prompts must be identifiable, and work log and aids documented without gaps. Unmarked use counts as deception. The talk may include questions on AI use. — [Ministry PDF](https://www.bmb.gv.at/dam/jcr:3bc6eb26-f4b1-499c-a601-675e7fd6fa0f/ki_abarb.pdf) [read; it may have been replaced, and the user's school may have other rules]
- **Demo lessons:**
  - A built-in tutorial was nearly useless in a noisy hall and the early game too slow. The team loaded visitors into a mid-game save and explained the keys in person. A picture-sync bug appeared on the spot and was solved with a new build. — [Anisoptera, PAX 2014](https://www.anisopteragames.com/pax-prime-2014-postmortem) [read]
  - A demo of 10 to 15 minutes was finished by 64%; the author wanted an easier last boss with retries. — [Summoners Fate](https://gamedeveloper.com/business/marketing-and-session-data-for-summoners-fate-at-pax-west) [read]

### Inferences
- A strong proof for a panel has four layers: automatic tests (works), bots with ranges (balanced on paper), watched people (understood), and one question at the end (liked). Each covers what the others can't.
- Showing a wrong guess that testing corrected is more believable than ten perfect scores. The AoE II paper reports its failed fixes for the same reason.
- With an AI coding agent, the student's own part is easiest to show in decisions: what was tested, what was seen, why something was changed or rejected. The dated decision notes and commits already hold much of this.

### Gaps
- The user's school, its rubric and the hand-in date are unknown. Ask the supervisor for the rubric before planning the final demo.
- No study was found that compares how convincing different kinds of evidence are to examiners.

## The games side by side

| Game | People or runs | Method | What it changed | Limit |
|---|---|---|---|---|
| Age of Empires II | 16 people | fix after nearly each person | 30 of 31 problems | tutorial only |
| Halo 3 | ~600 people, 3,000 h | death maps, question every few minutes | terrain, aiming mark, tank | a publisher's lab |
| Left 4 Dead | not stated | watching, ratings per enemy | teammate outlines | snippet |
| Slay the Spire | thousands of hours in prototype, later 75 million+ runs | pick and win rates | cards, a boss | needs masses of data |
| Dead Cells | 730,000 sold in early access | forum, watching | ranged weapons, skill system | first fix overshot |
| Candy Crush | ~1% of players as training data | human-like bot | level difficulty | huge data |
| Summoners Fate | one trade fair | local SQLite log | plan for an easier boss | one day damaged |

Dead Cells sales: [Game Developer](https://gamedeveloper.com/business/tuning-i-dead-cells-i-to-appeal-to-players-both-fast-and-slow) [read]. All other sources are in the parts above.

## What this means for a game like ours

Sorted by value against effort. Effort: S = small, M = medium, L = large. All of this is a recommendation built on the findings above.

| # | Do | Value | Effort | Why |
|---|---|---|---|---|
| 1 | **Watch 2 to 3 new people now**, on the current build, 20 to 30 minutes each, silently, with screen recording | very high | S | Nobody but the builder has judged the game; three people meet a problem that hits half of all players with 88% chance |
| 2 | **Write 8 to 10 "must be able to" points first** (list below) | very high | S | Turns opinions into counts that a grader can check |
| 3 | **Local run log**, one file per run, no upload | very high | S to M | The event hub exists; shows causes instead of totals |
| 4 | **Fix, then test with 2 to 3 other people**; keep a table: problem, seen by, change, commit, seen again? | very high | S per round | This table is the strongest single proof; no one can be a first-time player twice |
| 5 | **Give bot tables ranges and 20+ fights**, compare time, and hearts lost on Hard or with a weaker bot (6), not survival | high | S to M | "5 of 5" proves little, and on Normal the dodge bot mostly loses no hearts at all |
| 6 | **A weak and a normal bot** (slower reaction, some missed dodges) besides the steady one | high | M | A better bot is not a more human one; without it 5 and 7 have almost no spread on Normal |
| 7 | **Check bots against people**: rank the three bosses by hearts lost for both | high | S after 3 and 6 | No example was found in this genre. With three bosses it is an illustration, not a statistic |
| 8 | **Demo path**: existing showcase mode, 5 to 10 minutes, a boss within reach, one key to reset, offline, plus a recorded video | high | S to M | Tutorials fail in noisy rooms; crashes and network trouble are normal |
| 9 | **PXI in one last round** of 6 to 10 people, dots instead of averages alone | medium | S | A checked tool looks better than home-made questions, but can't prove fun |
| 10 | **A/B test of one disputed setting**: each person plays both, in mixed order | medium | M | Works with 6 to 10 people if nearly all agree |
| 11 | Death map per room | low now | M | Needs far more runs; rooms change with the seed |
| 12 | Online telemetry, trained bots, win-rate promises | leave out | L | Privacy, server changes, and too few players |

### Protocol for one session (about 45 minutes)
1. Ask what they play and how often. Say that the game is being tested, not them, and that harsh comments help most. Let someone else host if possible, or at least don't say "I made this boss".
2. Hand over the game at the title screen. No explanation. Same build and same seed for everyone in a round.
3. Play 20 to 30 minutes. Stay silent, write times and facts ("died to the charge, looked at the wrong side"). Help only after three minutes stuck, and note it as a failure.
4. Rate each boss and enemy met for difficulty and fairness, 1 to 7. Then the miniPXI or PXI if it is used.
5. Watch three or four moments of the recording together: "What were you doing here? What did you feel?" No guessing.
6. Last: would they start another run now? If time allows, let them, and note whether they really do.

Mix the people: at least two who play action games often and two who don't, and half start with a blade and half with a ranged hero. Under-age testers need the consent the school asks for. Use letters (A, B, C) instead of names.

### Points every new player should manage (to adjust before round 1)
- start a run without help and hit something within a minute;
- aim apart from walking, or notice that the one-key mode doesn't allow it;
- see which enemy or attack took the last heart;
- find the way out of a cleared room and use the map once;
- explain what a picked-up relic does;
- buy or knowingly refuse something in a shop;
- a blade hero: strike at the gold flash once;
- a ranged hero: name one safe spot against the first boss;
- start a second run without being asked.

### Fields for the run log
- **Run:** random run number, tester letter, build commit, seed, hero, difficulty, control mode, settings that calm the picture.
- **Room:** floor, type, enemies, time in, time out, health in and out.
- **Damage:** time, *source and attack name*, amount, position. This needs one more value in the damage event.
- **Choice:** what was offered, what was taken, coins at that moment. Needs a new event.
- **Boss:** start, phase changes, end, hearts lost, dashes and parries used.
- **End:** won, died to what, or closed the game. Write each line at once, so that a crash loses nothing.

Keep it off by default or behind a tester setting, stored only on this PC. Logging must not draw random numbers, or the same seed would give another run.

### Claims that ten testers can and can't carry

| Can be said | Can't be said |
|---|---|
| "7 of 8 new players found the exit alone; after the change 3 of 3" with the range | "95% understand the game" |
| "Both bots and testers lost most hearts against boss X" | "Boss X has a win rate of 40%" |
| "All six preferred version B" | "Players find B more fun" from three people |
| "No fixed problem came back with the last four people" | "The game has no usability problems" |

### Until 4 January
- Round 1 with 2 to 3 people between the holidays, using the build that exists. Only a screen recording and the list are needed.
- Then the run log and the fixes, then round 2 with other people.
- Save at least three people who have never seen the game for the final round. New eyes are the scarcest resource in this plan.

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off. 10 claims were tested against their sources, and part of the tables was recalculated.

**Held**
- Faulkner: 85% on average and 55% at worst with five users, 95% and 82% with ten (from the same secondary article; the paper was not opened).
- Age of Empires II: 16 people who had never played the genre, 31 problems, 30 fixed, 6 of 36 fixes redone, first change after person 1. The paper does print "20%" for 6 of 36.
- Both calculated tables and the sign-test values are right.
- Slay the Spire bots: .87 / .71, .74 / .48, .23 / .29, 20 trials per boss, 75 million+ human runs.
- miniPXI stability (enjoyment .70, challenge .42, recommendation question .79); PXI rules and languages.
- GEQ: 73 papers and 633 people, claimed structure not found (abstract and search result only).
- Dead Cells ranged weapons, Slay the Spire's measures, the Hades and Dead Cells achievement figures, the course percentages, the Carnegie Mellon rubric on rejected ideas.
- The Bladesmith needs 32 to 45% of the Wanderer's time per boss on Normal (own measurements file).

**Corrected**
- "Compare hearts lost, not survival" does not work on Normal with today's bot, because it mostly loses none. A weaker bot or Hard is needed first.
- The Age of Empires and Halo 3 tests are not examples of silent watching.
- Limits of the bot study added; the lost day of Summoners Fate was partly recovered.

**Not proven**
- That silent watching beats thinking aloud in an action game.
- miniPXI reliability .51 to .83 and "valid for 9 of 11": the page refused access (403), only the study's existence and size were confirmed.
- The factor 2.5 in the politeness study appears in the author's own announcement; the paper was not read. Not checked again: the Candy Crush, Zook, Gow and Austrian ministry entries.
