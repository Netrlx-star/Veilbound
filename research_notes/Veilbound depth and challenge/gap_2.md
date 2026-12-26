# Gap 2: How hard is Normal for people other than the developer?

Made on 26 December 2026. The repo was only read; no game, build or test was run.

**Marks:** [F] fact, read in our code or files or on the linked page. [S] seen only in a search summary. [M] calculated by me. [O] opinion of the person named. [G] my guess.
Web pages were read through a tool that summarises them; the Sauro and Lewis paper I read in full.

**Status: still open.** No session has taken place (`docs/playtest.md`), and there is no log of any human run. Nothing below says how hard Normal is. It says what may be concluded today, how to get the most out of the first two friends, and what to do until then.

## 1. What do we know today?

### Takeaway
Nothing about strangers. More important: the "too easy" run and a friend's first run are **not the same game**. The user played a hero with extra items that a new profile can't even choose, and a new profile starts on the hero our bots find hardest.

### Cited Findings
- [F] One human result exists: the developer, Mummer, Normal, won in 7:48. The Play Log was off (`vault/04_Roadmap.md`). So hits taken, lowest health, relics and attack type are unknown.
- [F] The Mummer starts with 2 relics and 1 active, and is unlocked by picking up 15 different relics (`docs/balance.md`; `scripts/systems/AchievementCatalog.cs`, "gatherer"). On a fresh profile only the Wanderer and the Bladesmith are open.
- [F] Anything named as an achievement's reward is locked on a fresh save, among them 39 items. They are left out of the run's pools (`AchievementCatalog.cs:7-10`, `ProgressionManager.IsItemAvailableThisRun`). So a friend also meets a smaller set of items than the user. Whether it is weaker was not measured.
- [F] Hard is locked until the first win on any difficulty (`AchievementCatalog.cs:53-55`).
- [F] The menu's preselected hero is the **Wanderer**, the preselected difficulty Normal (`scripts/systems/GameManager.cs:33-34`). `docs/playtest-guide.md` asks for a fresh profile and says "play as you like". It doesn't say to note the hero as a condition of the result.
- [F, bots, from `own_power_curve.md`] The Wanderer loses 15.4 half hearts in a whole run with a bar of 6, the Bladesmith 5.3 with a bar of 8. Unbeaten: 11 of 12 and 24 of 24. On floor 3 the Wanderer loses 3.40 half hearts a fight, the Bladesmith 0.55. The room bot never dodges, and shoots four ways.
- [F] Bots track which levels are harder far better than how hard they are:
  - *Angry Birds Dream Blast*, 168 levels, 95,266 players: bot and human pass rates correlated at 0.80. The bot's rate still had to be fitted to human data, and was worst on the hardest levels ([Roohi et al. 2021](https://ar5iv.labs.arxiv.org/html/2107.12061)).
  - *Slay the Spire*: language-model bots tracked human difficulty at 0.87 in act 1 and 0.71 in act 2, but played worse than people and needed a stronger deck to be useful ([Xiao and Yang 2024](https://arxiv.org/html/2410.02829v1)).
- [O] Makers misjudge their own difficulty:
  - One designer put testers' complaints down to inexperience and changed the level only about a year later. In the first version players died without knowing why ([Freeland](https://gamedeveloper.com/design/designing-difficulty)).
  - Valve's Chet Faliszek describes designers first blaming the testers, then seeing that the design is at fault ([Game Developer](https://gamedeveloper.com/pc/valve-s-faliszek-playtesters-aren-t-idiots-it-s-you)).
  - Hobby developers say the same in forum posts, for example that a game which feels easy to its maker may be about right for new players ([itch.io](https://itch.io/post/7311900)) [S].
- I found **no study** that measures by how much makers misjudge.

### Inferences
- [G] A friend who presses New Run gets the Wanderer. If that friend finds Normal hard and the user finds it easy, both can be right. The likely finding is not "Normal is easy" or "hard" but "the sword is easy, the Wanderer isn't".
- [M] The user's run counts as one win in one try: by itself it fits a true win rate anywhere from 2% to 100%.
- Bot results are safe for "hero A against hero B" and "before against after", not for "X% of people win". This **confirms** the warnings in `challenge_and_power.md` and `check_sources.md`, now with outside evidence.

### Gaps
- How strangers do. No outside source can say.
- Which attack the user's Mummer had.

## 2. What can two friends prove, and what not?

### Takeaway
Two people can show that something is broken. They can't give a win rate. The test is lopsided: two first-run wins would be real news, two losses would say almost nothing.

### Cited Findings
- [F] For small samples Sauro and Lewis compared four interval methods with 10,000 samples per case. They recommend "Adjusted Wald" (add two successes and two failures) and warn against the plain textbook method below 100 people. With 4 of 5 successes the range is still about 37 to 98%. They also call it unwise to report 0% or 100% from a few people ([paper, 2005](https://lgreski.github.io/datasciencedepot/references/EstimatingCompletionRatesSauro-Lewis.pdf)).
- [M] Ranges for "wins the first run", exact method, 95%:

| Seen | True rate could be |
|---|---|
| 0 of 2 | 0 to 84% |
| 1 of 2 | 1 to 99% |
| 2 of 2 | 16 to 100% |
| 0 of 4 | 0 to 60% |
| 2 of 4 | 7 to 93% |
| 4 of 4 | 40 to 100% |

- [M] Chance of seeing a pattern if the true first-run win rate were:

| True rate | Both of 2 win | Neither of 2 wins | At least 3 of 4 win |
|---|---|---|---|
| 15% | 2% | 72% | 1% |
| 40% | 16% | 36% | 18% |
| 70% | 49% | 9% | 65% |

- [F] For comparison, about 16% of all runs at the base level are won in Slay the Spire 2, by its makers' numbers (source and link in `challenge_and_power.md`, section 4). That counts all runs, also by practised players, so first runs should be lower [G].
- [S] Several playtest guides warn that friends are kinder than strangers, and advise watching what people do ([overview by Wireframe](https://wireframe.raspberrypi.com/articles/how-to-playtest-your-game-on-a-budget), [PlaytestCloud, which sells testers](https://start.playtestcloud.com/blog/6-reasons-why-you-should-start-outsourcing-your-player-panel)). The project's guide already says this.

### Inferences
- **Two wins in two first runs** would speak strongly against a rate near 15%. Normal would then be easy for that kind of player.
- **Two losses are what a healthy roguelite looks like.** Never soften Normal because of them alone. Look at *where* and *why* they died.
- Runs of one person are not independent, because the person learns. Three runs by A and three by B are two people, not six samples.
- The richest numbers are not wins. One run gives about 12 fights, and each has hits, causes and seconds. Compare those with the bot tables, always per hero [G].

### Gaps
- The friends' experience with such games. Ask before the first run: it may matter more than any balance number [G].

## 3. How should the first two sessions run?

### Takeaway
Keep `docs/playtest-guide.md` and add five things: a question about experience, hero and input as conditions, one run with each attack type, one difficulty question per run, and rules written down **before** the first session.

### Cited Findings
- [F] The Play Log already writes hero, difficulty, seed, floors, rooms with layout and group, each hit with its cause and the health left, seconds per fight, relics taken or left, boss phases, parries, the end and its cause, and the time until the next run (`scripts/systems/PlayLog.cs`).
- [F] It does **not** write healing (Rally or hearts), health when a room ends, whether the mouse or the arrows were used, or what the Mummer rolled. The `attack mode` in it is only the setting, and the default "Hybrid" doesn't tell.
- [M] The lowest health can be read today from the "x of y left" lines. Healing can only be estimated: two hit lines with the same "left" mean that at least one hit was won back in between.
- [F] `own_power_curve.md` names Rally and hearts as the reason why a sword is safe. So the log misses exactly the number that would confirm or refute that in people.
- [F, from `challenge_and_power.md`, Juul 2009] Players who blamed their own mistake rated a game higher than those who called it too hard. So "why did you lose?" is worth more than "was it hard?".

### Inferences: the plan [G]

**Before**
1. Finish the log lines (idea 1), then freeze the build. Both friends get the same one.
2. The user plays two logged runs on a fresh profile, one Wanderer and one Bladesmith, on Normal. Without them there is nothing to compare the friends with: his Mummer run doesn't match anything they can play.
3. Choose, if possible, one friend who knows such games and one who doesn't. Ask: "Which games with runs and permanent death have you played, and for about how long?"

**During**, 30 minutes at most
1. Run 1: the friend chooses freely. Say nothing about heroes or difficulty. Write down hero, difficulty, mouse or arrows.
2. After every run, before any talk, ask: "Too easy, about right, or too hard?" and "What would you do differently next time?"
3. After about 20 minutes, if only one attack type was played, ask for one run with the other. This gives a comparison inside one person, which two people allow and a win rate doesn't. The later run profits from practice, so if A began with tears, it is good if B begins with the sword; don't force it.
4. A fresh profile can only play Normal until the first win. Hard runs after that don't count for the question about Normal, but choosing Hard at once is a good sign: write it down.

**Rules, fixed in advance.** They are agreements, not statistics:

| What is seen | What it means | What to do |
|---|---|---|
| Both win their first run | Easy for people like them | Do the danger step for the hero they played |
| Both lose, on different floors, and can say why | Healthy | Leave Normal alone |
| Both die on floor 1 twice or more | Too hard at the start | Look at the cause in the log. If it is the Shooter, put a Fly in its place in `watcher` and `cover` (already planned, new dungeon version) |
| Same cause for two or more deaths, and both name it wrongly | Unclear, not hard | Fix the warning, not the number |
| Sword loses far fewer half hearts than tears in **both** friends | The bots were right | Sword-only changes (steady foes, earned Rally) |
| Sword and tears about equal | The bots were wrong about people | Stop the sword changes and measure again |
| Somebody stops by themselves after a loss | Most serious result of all | Ask why, before any tuning |
| The two contradict each other | Two people aren't enough | Change nothing; ask a third |

**After**
- Write "1 of 2 won the first run (Wanderer, mouse)", never "50%".
- Change one thing, then ask the two **other** friends. The first two can judge "better or worse", but no longer "how hard is it at first".

### Gaps
- Consent for players under 18 is an open question to the supervisor (`docs/playtest-guide.md`). It comes before everything here.
- Which friends, and when, is unknown.

## 4. What should happen to Normal until then?

### Takeaway
Do nothing that makes the Wanderer's Normal harder. Changes that touch only swords are defensible without friends, because the user's run and the bots point the same way there. Test today's build first if a friend is free soon, but don't wait for weeks.

### Cited Findings
- [F, bots] Every blunt change (more foe health, stronger hits, fewer hearts, faster or more foes) hurts the Wanderer and not the sword (`own_power_curve.md`, section 6).
- [F, bots] Tears push foes too: 19 px today and under 2 px at the proposed resistance of 0.7. This was never measured on a ranged hero (`check_fit.md`). So "steady foes" as first proposed is **not** a sword-only change.
- [F] In a large experiment the easiest version motivated most when difficulty was simply assigned (link in `challenge_and_power.md`, section 4, confirmed in `check_sources.md`).

### Inferences
- The two mistakes don't cost the same [G]. If Normal stays too easy, a strong player wins once and has Hard open. If it becomes too hard, a friend or a juror doesn't see floor 2. For the diploma the second is worse.
- **Order I recommend** [G]:
  1. Log lines and the user's two runs.
  2. If a friend is free before 4 January: session on today's Normal, unchanged. It is the only chance for a true "before".
  3. If not: build the sword-only part, with resistance against sword pushes only, or a value that the bench shows to cost the Wanderer at most 15% more. Then test.
  4. Everything that raises danger for all heroes waits for the friends.
- This **agrees with** `check_fit.md` ("change Normal after the user's second run") and narrows it: that second run should be a Wanderer or a Bladesmith, not the Mummer.
- It **corrects** the target in `challenge_and_power.md` ("a stranger who knows roguelites wins for the first time in run 4 to 8"). Two people can't confirm it. Keep it as a wish, and use the table above for decisions.

### Gaps
- Whether players would accept foes that ignore a sword's push but not a tear's. It may look like a bug [G].

## 5. What to build for this

### Takeaway
Two small tools and one page. None changes a seed.

### Cited Findings
- [F] Nothing in the repo summarises Play Logs, and the whole-run bench lies only in a scratch folder (`own_power_curve.md`, section 8).

### Inferences
1. **Four more log lines.** `healed` with the amount and source (Rally, heart, other), health left on `cleared`, `aim mouse` or `aim keys` once per fight, and the rolled attack and numbers of the Mummer on `start`. Extend `tests/game/test_play_log.gd`. The log must go on drawing no random number. Small.
2. **A log reader.** A script that turns a folder of logs into one table: per run hero, difficulty, floor reached, end and cause, half hearts lost and won back, lowest health, hits per floor and cause, seconds per boss, relics at each boss; beside it the bot value for the same hero. It prints counts ("1 of 2"), never percentages. Small, and good proof for the thesis.
3. **Guide, one more section:** the experience question, hero and input, two questions after each run, and the rule table. Small.
4. **Whole-run bench into `tests/`,** so that "before" and "after" stay comparable with the friends' numbers. Medium.

### Gaps
- Whether the bench's half hearts and the log's hits count the same way (Wards and coins are logged as "paid by") must be checked when the reader is written.
