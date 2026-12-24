# Story, atmosphere and world in roguelites with little text

Researched 2026-12-24. Markers used below:
- **[page]** = I read the page (through a summarising fetch tool). **[snippet]** = only the search result was seen, the page was blocked, truncated or not opened.
- **[Steam]** = Steam's public achievement percentages, read 2026-12-24. They move slowly over time. They count accounts Steam counts for that game, not "people who bought it and played seriously", so compare ratios inside one game rather than raw numbers between games.
- **[calc]** = my own arithmetic from cited numbers.
- **[code]** = seen in this repo.

## 1. How many players ever see the story? (the most useful numbers in this file)

### Takeaway
Most players never see a late ending. About half of those who win once go on to the "real" ending, and far fewer reach an epilogue or secret ending. Whatever the game must say has to be said before and during the first win, and in lost runs.

### Cited Findings

| Game | First win / main boss | "Real" ending | Last layer | Share of first winners who see the real ending [calc] |
|---|---|---|---|---|
| Hades | 46.6% cleared one escape | 23.3% finished the main story | 8.4% epilogue | 50% (epilogue 18%) |
| Hades 2 | 46.9% cleared Tartarus | 27.5% true ending | 9.6% epilogue | 59% (epilogue 20%) |
| Slay the Spire | 55.9% won with the first hero | 17.2% "Complete the Ending" with that hero | 7.3% Ascension 20 | 31% |
| Enter the Gungeon | 20.8% beat floor 5 | 14.0% one hero's past (the most-finished one) | 12.4% all four starting pasts | 67% |
| Dead Cells | 40.4% beat the Hand of the King | 5.8% beat the Collector (true ending) | – | 14% |
| Binding of Isaac: Rebirth | 65.5% beat Mom (short epilogue) | 39.1% eleven Mom's Heart kills (endings 1–11) | 23.2% beat Mother (ending 21) | 60% (Mother 35%) |

Sources, all [Steam]: [Hades](https://steamcommunity.com/stats/1145360/achievements/), [Hades 2](https://steamcommunity.com/stats/1145350/achievements/), [Slay the Spire](https://steamcommunity.com/stats/646570/achievements/), [Enter the Gungeon](https://steamcommunity.com/stats/311690/achievements/), [Dead Cells](https://steamcommunity.com/stats/588650/achievements/), [Isaac](https://steamcommunity.com/stats/250900/achievements/). Hidden achievements (epilogues, pasts, Collector, Heart, Mother) come from Steam's public data feed, for example [Hades](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v0002/?gameid=1145360&format=json). What the Isaac numbers mean: [Isaac wiki, achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements) [page].

- Dead Cells' true ending needs the hardest difficulty step (5 Boss Cells) and then the Collector — [Dead Cells wiki](https://deadcells.wiki.gg/wiki/The_Collector_(5_BSC)) [page]. The Collector is also only in the Rise of the Giant DLC (free, but on some platforms not installed automatically). Top difficulty is probably the main reason why only about 1 in 7 first winners get there, but the DLC plays a part too (cause not proven).
- Hades needs ten successful escapes before the main story closes; the epilogue then needs strong bonds with several gods (guides say five or six of nine) — [Shacknews](https://shacknews.com/article/121621/how-to-unlock-the-epilogue-hades) and [We Got This Covered](https://wegotthiscovered.com/?p=1694749) [snippet].
- Even in the most story-led roguelite, one criticism is that many distinctive story beats come only after 30 to 50 deaths — [game-mechanics notes on Hades](https://saschb2b.github.io/game-mechanics/games/hades/death-as-narrative) [page, a hobby site, secondary].
- Collectible story does get picked up when it lies on the main path: in Returnal 65.2% collected 10 scout logs, 83.6% scanned a xenoglyph, but only 36.0% completed a set of archives — [Steam, Returnal](https://steamcommunity.com/stats/1649240/achievements/) [Steam].

### Inferences
- In these six games a second ending behind *repetition or variety* (Hades, Isaac) keeps about half to 60% of first winners. Behind harder play the result is mixed: Dead Cells 14%, Slay the Spire 31%, but Gungeon's pasts 67%. So "a skill wall loses most of the audience" is a fair warning, not a rule (not proven).
- With three floors, our first win is comparatively near, but plan for perhaps a third to a half of testers never winning. A teacher or examiner will probably play one or two runs and lose. The world has to work for that person.
- Picked up is not the same as read. No percentage here proves reading.

### Gaps
- I found no published telemetry on what share of players reads in-game lore. The only number found (63% read most or all documents) is a [community poll](https://leveluptalk.com/news/game-lore-engagement-players-overlook/) [snippet] and should not be used as evidence.
- No roguelike-specific story motivation data from Quantic Foundry was found.

## 2. How do the well-known games tell it, and how much does it cost them?

### Takeaway
There are three price classes: a full script (hundreds of thousands of words, a studio of about 25 people), a written archive (hundreds of short entries), and a premise plus pictures (almost no text). Only the last, with a small slice of the second, fits one student.

### Cited Findings

| Game | Main channel | Amount | Hub | Gate to the end | Fits a solo developer? |
|---|---|---|---|---|---|
| Hades | voiced talk that reacts to the last run | 305,433 words, 21,020 voice lines | House, refilled after each death | about 10 clears | No; the *idea* of reacting does |
| Hades 2 | same | over 400,000 words, about 30,000 lines | Crossroads | true ending 27.5% | No |
| Children of Morta | narrator + home scenes | about 60,000 words, 11 languages | family house | linear chapters | No |
| Risk of Rain 2 | logbook found as drops | 426 lore entries | none | – | A tenth of it |
| Slay the Spire 2 | timeline of unlocks with picture + mini story | about 66 epochs, 30–100 words each | menu screen | by score, wins, achievements | **Yes, as a pattern** |
| Enter the Gungeon | book of entries, hub that fills, one short "past" per hero | about two dozen hub NPCs or groups; 8 past levels | The Breach | bullet + gun quest | Partly |
| Binding of Isaac | short wordless endings, item names, imagery | 22 numbered endings + epilogue | none | repeated kills, then new bosses | **Yes, as a pattern** |
| Dead Cells | wall writing, props, small rooms, loading texts | count not found | small start area | 5 Boss Cells | **Yes, as a pattern** |
| Nuclear Throne | loading lines, character design | almost none | campfire select screen | reach the throne, loop | **Yes** |
| Loop Hero | sparse talk and lore at bosses | small team of four | camp | – | Partly |
| BALL x PIT | premise + city to rebuild | over 70 buildings, next to no plot | New Ballbylon | – | Premise yes, city no |
| Vampire Survivors | stage and creature texts, running joke | short; story modes added later | none | – | Yes |

- **Hades:** 21,020 voice lines and 305,433 words, per a Supergiant infographic, which the studio itself called approximate — [GoNintendo](https://gonintendo.com/stories/374811-supergiant-shares-voiceover-stats-for-hades-reveals-characters-w) [snippet]. Hades 2: over 400,000 words and 30,000 lines, about 50% more — [GamesRadar](https://www.gamesradar.com/games/hades/hades-2-has-an-epic-script-of-over-400-000-words-and-30-000-voice-lines-around-50-percent-more-than-the-original-roguelike) [page, truncated]. A GDC summary gives "more than 22,000 lines" for Hades — [GDC](https://gdconf.com/news/dive-dialogue-hades-gdc-2021) [snippet], so sources differ slightly.
- **Team behind it:** about 25 people on Hades 2 — [Supergiant FAQ](https://supergiantgames.com/blog/hades2-faq) [page]. That page gives no number for Hades 1; "about 20" or "a few less" is (not proven).
- **Children of Morta:** about 60,000 words into 11 languages; planned as six months, took about five years, 5 to 18 people. Late on, the team saw the story "was not really about a family" and paid for a rewrite — [Postmortem](https://www.gamedeveloper.com/design/postmortem-children-of-morta) [page].
- **Risk of Rain 2:** 426 lore entries — [wiki, Logbook](https://riskofrain2.wiki.gg/wiki/Logbook) [page]. Monster logs drop at 1% (3% for champions); environment logs are found with a radio scanner — [wiki, Monsters](https://riskofrain2.wiki.gg/wiki/Monsters) [page]. One update added 93 entries — [dev post](https://devtrackers.gg/risk-of-rain/p/6bce2d8a-risk-of-rain-2-anniversary-update-march-25-2021) [snippet].
- **Slay the Spire 2:** the Timeline has about 66 epochs in 10 groups. Each has art, a text of roughly 30–100 words (mostly 150–500 characters) in changing forms (narration, report, diary, talk) and unlocks content; chapter order and in-world order differ — [wiki, Timeline](https://slaythespire.wiki.gg/wiki/Timeline) [page, truncated].
- **Isaac:** 22 numbered endings plus an epilogue; the first 11 come one per Mom's Heart kill, most have little or no speech, and some are only one image — [wiki, Endings](https://bindingofisaacrebirth.wiki.gg/wiki/Endings) [page]. The original took about three months part-time and started in a one-week jam; the author says its endings can be read in many ways — [Postmortem](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-) [page].
- **Gungeon:** each hero has their own past level — [wiki, The Past](https://enterthegungeon.wiki.gg/wiki/The_Past) [page]. Rescued people move into the hub and heroes' belongings gather there — [wiki, The Breach](https://enterthegungeon.wiki.gg/wiki/The_Breach) [page]. An entry's text opens only after you have held the item or killed the enemy — [wiki, Ammonomicon](https://enterthegungeon.wiki.gg/wiki/Ammonomicon) [page]. The base lore was roughed out over a lunch — [Q&A with Dave Crooks](https://www.gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-) [page].
- **Dead Cells:** the team first avoided story because it slowed the die-and-retry cycle. Early-access players were curious about the world, so a light story was added and kept vague, with one internal document holding the full truth — [Engadget, GDC 2019](https://www.engadget.com/2019-04-03-dead-cells-story-lore-interview-gdc-2019.html) [page]. Channels: loading texts, scratched walls, objects, a clock-tower room with a sword collection, the hero's remarks — [wiki, Lore](https://deadcells.wiki.gg/wiki/Lore) [page, stub].
- **Nuclear Throne:** Rami Ismail says the studio are not really storytellers; they build worlds and hide stories in fiction and play — [Anait, 2014](https://www.anaitgames.com/noticias/rami-ismail-gamelab-2014-nuclear-throne-english) [page]. In the game itself the only lore source is said to be the loading screens — [TV Tropes](https://tvtropes.org/pmwiki/pmwiki.php/Trivia/NuclearThrone) [snippet, fan site].
- **BALL x PIT (2025):** 95% positive of 16,363 English reviews; premise is a fallen city over a pit, with over 70 buildings — [Steam page](https://store.steampowered.com/app/2062430/BALL_x_PIT/) [page]. A reviewer found next to no narrative — [review collection, e.g. Noisy Pixel](https://noisypixel.net/ball-x-pit-review/) [snippet; exact outlet of that remark not checked].
- **Vampire Survivors:** no vampire ever appears although stage texts promise one; small story modes ("Adventures") came later — [PCGamesN](https://www.pcgamesn.com/vampire-survivors/animated-series) and [GamesRadar](https://gamesradar.com/roguelike-darling-vampire-survivors-is-hopping-on-a-hot-new-gaming-trend-called-having-a-story) [snippet].

### Inferences
- Story volume does not predict success: a game with 400,000 words and a game with a two-line premise both did very well. What they share is one clear image (escape from hell; a pit where a city was).
- Isaac and Gungeon give a second use to each hero: one small ending each. That multiplies story by content that already exists.
- Slay the Spire 2 joined three things that were separate before: unlock screen, picture, story. The player reads because the page is also the reward.

### Gaps
- Exact number of Dead Cells story rooms, Gungeon entries and Halls of Torment or Brotato text: not found in a reliable source.
- No interview found that names who wrote the Risk of Rain 2 logs or how long they took.

## 3. What works, and what annoys players?

### Takeaway
Reaction beats amount. Players forgive few words and vague words; they do not forgive waiting, lines that contradict what they just did, or a narrator repeating the screen.

### Cited Findings
**Reaction and repetition**
- Hades picks lines by run state (for example low health on meeting a character) and aims to take the pain out of dying — [Game Developer](https://www.gamedeveloper.com/design/how-supergiant-weaves-narrative-rewards-into-i-hades-i-cycle-of-perpetual-death) [page]. Kasavin's aim was that a line may not repeat until 20 or 30 passes — [GeekDad, 2019](https://geekdad.com/2019/10/narrative-and-early-access-supergiants-greg-kasavin-discusses-hades-development/) [page].
- Players report that each character starts only about one talk per run, so story comes in small pieces — [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/1864993478905115348) [snippet; which thread carried the remark was not checked].
- Even there it breaks: players complain that characters ask about places they passed long ago — [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/2987539784417139179) [page]. **Late lines need an expiry condition.**
- Valve's method (Left 4 Dead 2): each line has conditions, the line with the most specific match wins, general lines are the fallback — [Emily Short on Elan Ruskin's GDC 2012 talk](https://emshort.blog/2012/03/16/gdc-2012-talk-on-dynamic-dialogue/) [page]. The system can also remember history — [GDC Vault](https://gdcvault.com/play/1015528/AI-driven-Dynamic-Dialog-through) [snippet].

**Waiting**
- In Star Renegades players name enemy death lines, click-through talk at each new world and camera pans as wasted time; one defends the pauses — [Steam thread](https://steamcommunity.com/app/651670/discussions/0/2948125678384039835) [page].
- FTL critique: text events you cannot skip become a burden after many hours — [PopMatters](https://popmatters.com/181508-ftl-and-the-failure-of-text-narratives-in-roguelikes-2495663555.html) [snippet].

**Narrator**
- Darkest Dungeon: the voice was hired for a trailer, then written into the whole game; Sigman calls it one of their best decisions — [Road to the IGF](https://www.gamedeveloper.com/audio/road-to-the-igf-red-hook-studios-i-darkest-dungeon-i-) [page].
- Counter-example: Children of Morta's narrator is pleasant but mostly says what is on the screen — [PC Gamer](https://pcgamer.com/children-of-morta-review) [page].

**Item texts**
- Brian Reynolds: such text should "seep in by osmosis" and hint at more than it says; Alexis Kennedy: players only glance, so forcing them is pointless — [Game Developer](https://www.gamedeveloper.com/design/-it-should-seep-in-by-osmosis-devs-discuss-what-makes-great-flavor-text) [page].
- Practical advice: effect line and story line separate, one or two lines at most — [flavor-text post, FLARE](https://flarerpg.org/2013/02/07/20130207/) [snippet, small open-source project].

**Endings**
- Hades 2's true ending was criticised as a rushed change of heart — [OpenCritic](https://opencritic.com/news/21830/hades-2-ending-is-upsetting-some-fans) [page]. The first patch (23 October 2025 coverage) added context — [PC Gamer](https://www.pcgamer.com/games/action/hades-2s-first-post-launch-update-attempts-to-fix-the-true-ending-that-nobody-really-liked) [page, truncated] — with more clears required, revised scenes and a way to replay it — [GamesHub](https://www.gameshub.com/news/article/hades-2-patch-ending-2835832/) [snippet].

**Hub**
- Sproggiwood (three part-timers, two years): a town builder plus dungeon crawler felt like building two games, and the town ended as an underused upgrade shop despite its art; the theme stayed buried for most players — [Postmortem](https://www.gamedeveloper.com/design/design-postmortem-story-driven-roguelike-sproggiwood) [page].
- A player review of a hub game complains of walking a large field to find who has something to say — [Backloggd](https://backloggd.com/u/Modkiq/review/1155703) [snippet; which of several reviews carried it was not checked].

### Evidence against popular opinions
1. **"A good roguelite now needs a story like Hades."** Slay the Spire, Nuclear Throne and BALL x PIT got by on almost none. And of Hades' own players only 23.3% finished the main story (section 1).
2. **"Vague lore is just laziness."** Dead Cells and Isaac are vague by plan, and Dead Cells kept a full internal document. Vague outside, exact inside.
3. **"Vague is always enough."** Slay the Spire 2's epochs were called more tease than payoff — [FinalBoss](https://finalboss.io/40-hours-into-slay-the-spire-2-and) [page, one early-access opinion]. Hints need at least one real answer.
4. **"More endings are better."** An ending most players never see mostly serves the wiki. Several cheap endings seen early beat one expensive hidden one.
5. **"A hub makes the world feel alive."** Only if people in it react and it is quick to leave; otherwise it is a slower menu.

### Gaps
- PopMatters, GameSpot's piece on Kasavin's method, and the Aftermath interview on the Hades 2 ending (paywall) could not be read.
- No controlled study comparing a roguelite with and without story was found. Section 3 is developer testimony and player opinion.

## 4. What can one student afford?

### Takeaway
About 3,000 to 4,000 words, no voices, no walkable hub, still pictures instead of cutscenes. Writing is cheap; the real costs are checking consistency, screen space and translation.

### Cited Findings
- Translation costs about 9–12 euro cents per word for common languages (2019 price of one agency, in its own article; freelancers are described there as usually cheaper) — [Game Developer](https://www.gamedeveloper.com/programming/how-much-does-game-localization-cost-) [page]. For 3,500 words that is about 315–420 euros per language [calc].
- Children of Morta names localisation among the badly underestimated tasks — [Postmortem](https://www.gamedeveloper.com/design/postmortem-children-of-morta) [page].
- Dialogue systems are hard to add at the last minute; test with rough lines first — [Anna Kipnis, Double Fine](https://www.gamedeveloper.com/audio/q-a-double-fine-s-anna-kipnis-digs-into-the-mechanics-of-good-dialog) [page].
- If the game ever goes on Steam, AI-made content that players see must be disclosed; narrative and localisation are named explicitly. Development-only efficiency tools are not the focus — [Steamworks, Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) [page].

### Inferences
- For a school project the same question will come from the examiners: who wrote the text? The student should decide the premise and the last lines personally, and the origin of the rest should be recorded.
- A line catalog in C# fits the project's rule "content is catalogs with permanent ids" and can be tested (length limit, no missing ids, no unreachable line).

### Gaps
- School rules on AI-written text are unknown and must be asked.

## What this means for a game like ours

### What is already there [code]
The game has more story surface than it uses:
- Chapter titles with subtitles (Sunken Crypt, Astral Sanctum, Veil Core, Abyssal Depths), three boss subtitles per boss by attack tier, hero subtitles that already hint at a past ("Two Halves of One Oath", "Sworn to Never Bleed", "Wearer of Borrowed Faces"), and strong item names (Winter's Hymn, Last Vigil, Pact of Hunger).
- A shopkeeper with 12 lines in three random groups that know nothing about the run (`VeilBrokerNPC.cs`).
- A codex that shows effect and rarity only, with no enemies, bosses or heroes (`ReliquaryModal.cs`).
- One victory text and one death text for all heroes and all causes (`GameOverScreen.cs`).

**The main problem is not missing text but missing agreement.** Tears, astral shards, shattered timelines, a Void, a Bazaar, a Veil, an abyss, an oath and a debt are all mentioned, and nothing says what the Veil is, why eight people go down, or what winning changes. The win screen says you ascended while the portal stands beside a trapdoor that goes on down.

### Suggested approach: "exact inside, vague outside"
1. One private page with the truth: What is the Veil? What do the three bosses guard? What does the Broker want? What happens to someone who dies? Why does the descent never end? At most 300 words, decided by the student.
2. One image that explains the systems already in the game. Example only, not a decision: *the Veil keeps what is owed to the dead; each hero goes down because of a debt or a broken oath; the Broker buys what heroes leave behind; Soul Ash is what remains of a lost run.* That would explain coins, tab, Tithe Warden, Vow-Keeper, Reliquary, curses and endless floors without a new system.
3. Then every text either supports that page or is cut.

### Ideas, sorted by value against effort
Effort is relative for one developer with an AI agent: S = up to a day, M = two to four days, L = a week or more. These are my estimates, not sourced.

| # | Idea | Value | Effort | Learned from | Notes for this game |
|---|---|---|---|---|---|
| 1 | **The one-page truth**, then clean up contradicting words | very high | S | Dead Cells, Morta's late rewrite | Do first. Change display text only, never ids. |
| 2 | **Death line that fits**: who killed you, on which floor, as which hero; one sentence on the existing screen | very high | S | Hades | Everybody sees it, most of all people who lose. About 40 lines. No extra click. |
| 3 | **Broker who notices**: hero, debt on the tab, last boss killed, last death, low health, first visit | very high | S–M | Hades, Valve's rule: most specific line wins | Raise 12 lines to about 60. Each line has an id, conditions, an *expiry*, and is not repeated until its group is used up. Never blocks buying. |
| 4 | **Story line under the effect in the codex** | high | S | Gungeon, Souls | 74 entries × up to 15 words = about 1,100 words. In the codex, **not** in the pickup banner, which must stay short. |
| 5 | **One win ending per hero**: one still picture (hero figure, light, two or three sentences), skippable | high | M | Isaac, Gungeon pasts | 8 endings × about 50 words. Pictures from existing sprites. Shown at the first win with that hero, so it also rewards trying others. |
| 6 | **Boss subtitle that changes** after the first meeting and the first kill | high | S | Hades | The subtitle slot exists. Bosses stay silent, no pause before the fight. |
| 7 | **Bestiary: 6 enemies, 3 bosses**, text opens after the first kill | medium–high | M | Gungeon, Risk of Rain 2 | About 40 words each. Unlock by certainty, not by a 1% drop. |
| 8 | **Shared ending** when several heroes have won (e.g. 4 of 8), giving one real answer | medium–high | M | Hades, Isaac | Gate by variety, not by Nightmare: the hardest gate in the table did worst (Dead Cells 14%; cause not proven). The unlock "win with both starting heroes" already points this way. |
| 9 | **Traces in rooms**: scratched wall, empty throne, a dead hero's lantern; 6–10 props without collision | medium | M | Dead Cells | Choice of prop must not consume `RunRng` draws that change the run. Needs a fallback without the licensed art. |
| 10 | **Your own last death as a trace**: a faint figure in the room type where you last fell | medium | M | emergent story; [Kill Screen](https://www.killscreen.com/irresistible-appeal-roguelike-storytelling/) argues players build their own story from clues | Off in the Daily Rite, purely visual. |
| 11 | **Menu altar that remembers**: a candle per hero who has won, one object per boss killed | medium | M | Gungeon's hub filling up | Gives the feeling of a home without a walkable hub. |
| 12 | **Achievements as a timeline** with 30–60 words each | medium | L | Slay the Spire 2 | Only for 8–10 key ones, not all 43. |
| 13 | Text narrator with sparse lines at special moments | low–medium | M | Darkest Dungeon | Overlaps with 2, 3 and 6. Unvoiced it loses most of its strength. |
| 14 | Walkable hub with characters | low for us | L | Sproggiwood as a warning | **Do not build.** Adds steps between runs; the menu already does the job. |
| 15 | Voices, long dialogue, cutscenes, playable pasts | low for us | L+ | Hades 2 team of about 25 | **Do not build.** |

### Recommended package
Ideas 1 to 6, then 7 and 8 if time remains. Text budget [calc]: death lines 500 + Broker 600 + codex 1,100 + endings 400 + boss subtitles 100 + bestiary 360 + shared ending 150 = **about 3,200 words**, or 1% of Hades. Order matters: after idea 1, build 2 and 3 on one small line picker, then test on people, before writing the rest.

### Rules to hold on to
- Never stop the player to read. No text during a fight, no camera pan, everything closes with any key.
- Say what the screen does not show.
- A line about an event needs a condition and an expiry.
- One sentence of up to about 90 characters in play, 15 words in item texts, 50 words on an ending [my limits, not sourced].
- Text choice must never touch `RunRng` or `BossRng`; the same seed must still give the same run. The Broker uses the global generator for his greeting today, which is separate from the run.
- Saved progress "line seen" should be a set that can be merged, like the codex.
- **Cloud limit:** the server's codex rule accepts only `relic`, `active`, `trinket`, `omen` and `syn` ids (`backend/src/index.js`, `RE_CODEX`). Enemy, boss or story entries therefore need to stay local, or need a server change that only the user deploys. Check how the client behaves with an unknown kind before adding one.

### How to test it cheaply
Give five people the game for 20 minutes and ask nothing about story beforehand. Afterwards ask: What is this place? Why is your hero there? What does the shopkeeper want? Did any text annoy you? If fewer than three can answer the first question in one sentence, the premise is not visible enough. (Threshold is my suggestion.)

### Open decisions for the student
- What the Veil is (idea 1). Nobody else should decide this.
- Which language or languages. All text is hard-coded in English today; a second language should be decided *before* 3,000 words are added.
- Who writes the final wording, and what the school wants declared.

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off.

| # | Claim | Result |
|---|---|---|
| 1 | Steam percentages in the table of section 1 (six games) and for Returnal | **Holds.** Read again from Steam's own data; all match |
| 2 | Dead Cells' true ending is rare because of the difficulty | **Corrected.** It also needs a DLC, so the cause is not proven |
| 3 | A skill wall loses most players, repetition keeps half | **Weakened.** Gungeon (67%) speaks against it. Six games, no experiment |
| 4 | Hades: ten escapes; the epilogue needs more | **Holds**, made more exact (search results only) |
| 5 | Hades 305,433 words and 21,020 lines; Hades 2 over 400,000 and 30,000 | **Holds** in several outlets (search results only); approximate by the studio's own words |
| 6 | Team of Hades 2 about 25, Hades 1 about 20 | First part **holds**; the number for Hades 1 is **not proven** and was removed |
| 7 | Children of Morta: 60,000 words, 11 languages, six months became five years, 5 to 18 people | **Holds** |
| 8 | Slay the Spire 2: about 66 epochs in 10 groups | **Holds** on the wiki; the game is in early access, so it can change |
| 9 | Risk of Rain 2: 426 lore entries | **Holds** on the wiki |
| 10 | Translation 9–12 cents a word; Steam asks for AI text to be declared | Both **hold**; the price is one agency's own |

Not checked again: the reviews, forum threads and interviews in section 3. They are opinions and should be used as such.
