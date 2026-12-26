# World and story: giving the descent a meaning

Researched 2026-12-26. It continues `research_notes/Veilbound whole game advancement/story_and_world.md` (called "the first note" below) and does not repeat it.

Markers: **[page]** page opened and read through a summarising fetch tool. **[snippet]** only seen in a search result. **[Steam]** Steam's public achievement data, read 2026-12-26. **[code]** read in this repo. **[calc]** my arithmetic. **[guess]** my own judgement. "Player opinion" and "critic" are said where they apply.

**The Veil is not decided here.** Four premises are offered in question 7. The choice is the user's.

## 1. What does the game's own text say today?

### Takeaway
There is no missing text; there is one word doing six jobs. "Veil" is a border, a place, an eater, a boss's armour, a cloth and a job title. The best material is already there (hero subtitles, "Last Rite", the shop debt, "Death Is a Door"), and nothing picks it up.

### Cited Findings
All [code], read in this repo:

**"Veil" means six different things**

| Meaning | Where a player reads it |
|---|---|
| a border that wears out | "The veil thins", "The boundary cracks" (`DifficultyScaler.cs`), "The veil cracks open" (secret room, `RoomManager.cs`) |
| a place one enters | "A DESCENT THROUGH THE VEIL", "ENTER THE VEIL (SIGN IN)", "Welcome to the Veil" |
| something that eats | "The Veil Consumes", "hungers for gold as much as souls", "SUCCUMBED TO THE VEIL" |
| something that holds | pause title "THE VEIL HOLDS" |
| a boss's guard | the "VEIL BREAK!" text (`SpineBoss.cs`) |
| a cloth | Blindfold Veil; the Weaver's loom and threads |

It is also the Goliath's, the Sovereign's, the shop's, the map's and a relic's first name (Veil Goliath, Veil Sovereign, Veil Bazaar, Veil Cartography, Veil Tear).

**Texts that contradict each other or the game**
- The win screen says "THE VEIL CONQUERED" and "You ascended victorious from the abyss" (`GameOverScreen.cs`). But the way out stands beside a trapdoor that goes further down (`RoomManager.cs`, from floor 3), and the next run starts as if nothing had happened.
- The Broker speaks of "the Void", "the Bazaar", "this dungeon", "shattered timelines" and "the deep" within 12 lines (`VeilBrokerNPC.cs`). He calls every hero "wanderer", also the Bladesmith. His four annoyed lines come only when a projectile hits him; I found no reaction to a sword swing.
- The Goliath is "Titan of the Shattered Core", while floor 3 is "The Veil Core". No other text mentions a shattered core.
- The pause screen says "Time and shadows suspend in occult communion" beside "HERO TELEMETRY" and, when empty, "No Telemetry Signal...".
- The pause codex promises to "inspect its lore", but relics have no lore line, only an effect (`ItemData.cs`).

**Texts worth keeping, because they already ask a question**
- Hero subtitles in the pause menu: "Sworn to Never Bleed", "Wearer of Borrowed Faces", "Keeper of the Last Flame", "Voice of the Breaking Sky", "Keeper of the Last Coin", "Two Halves of One Oath" (`CharacterDef.cs`). Two are weaker: "Seeker of the Astral Shards" (no shards exist) and "Vanguard of the Sanguine Forge".
- The Sovereign's last phase: "LAST RITE", "It kneels" (`VeilSovereignBoss.cs`). A judge who kneels and performs a funeral is the strongest story moment in the game.
- The Goliath has a furnace in its chest ("THE FURNACE WAKES"). The Weaver has a loom ("THE LOOM TIGHTENS", "Matriarch of the Starless Loom"). The Sovereign is a "Gilded Judge" with a broken crown.
- Debt is a real rule: a ware on the tab, `Debt paid` when it is settled (`PlayerController.cs`, `ShopTab.cs`).
- Achievements: "Death Is a Door", "Two Souls, One Road", "First Rite of Union", and the capstone "Veilbound" (win with all eight heroes).
- Names with folk roots: the Mummer, Sermon Bell and Cracked Bell, the masks, the Weaver's threads, Lingering Shade, Witchfire, the moths.

**The delivery**
- Broker: 4 greetings, 4 purchase lines, 4 "don't shoot me" lines, picked freely with `GD.Randi`. If a player visits three shops in one run, the chance that at least one greeting repeats *in the same run* is 1 − (4·3·2)/4³ = **62.5%** [calc].
- Banners stay 2.6 s plus fades, about 3.2 s (`HUD.cs`, `ShowEscalationBanner`). Characters per second a player must read [calc]: Chapter I 23, Chapter II 22, Chapter III **26** (84 characters), secret room 21, cursed room 18, Weaver phase 2 21.
- Netflix's limit for adult subtitles is 20 characters per second, for people who sit and watch — [Netflix, English style guide](https://partnerhelp.netflixstudios.com/hc/en-us/articles/217350977) [page]. **Our chapter banners are faster than that while the player is moving.** The Broker's lines are fine (about 14–15 per second).

### Inferences
- The first note's finding "missing agreement" holds. The new part is *where*: one overloaded word, about ten contradicting strings, and two screens (win, pause) that say things that are not true.
- Fixing the banners needs no story decision: hold time = the longer of 2.6 s and characters ÷ 17 + 0.3 s, or at most 50 characters in all [guess, from the Netflix figure].

### Gaps
- Nobody has been asked what they think the Veil is. This can be tested before anything is written (question 9).

## 2. How much do players read, and what makes them read?

### Takeaway
What lies on the path is seen by a third to nearly all of the players; optional collections by about 2 to 15%. I still found no study that measures reading itself. Put the premise in texts nobody has to look for.

### Cited Findings

New achievement data, all [Steam]. Compare inside one game only:

| Game | On the path | Optional or complete | What it suggests |
|---|---|---|---|
| Loop Hero | 77.7% started 10 expeditions; **35.5% read 50 different dialogues** | 27.8% unlocked one chapter of the encyclopedia | dialogue that comes to the player gets far; about as many reached 50 expeditions (28.4%) |
| Moonlighter | 35.7% beat the first boss, 13.1% solved the fifth door (the end) | **6.8% read all of Crazy Pete's notes** | about half as many as finished the game [calc] |
| Curse of the Dead Gods | 58.8% beat the first champion, **16.8% lifted the final curse** | 33.9% have 5 bestiary entries; **0.5%** the whole bestiary | a complete bestiary is for almost nobody |
| Inscryption | 93.3% first story step, 69.6% beat Leshy (end of act 1), **40.5% last story step** | 22.4% first Kaycee's Mod step | a story that changes the rules keeps 43% of its starters [calc] |
| Cult of the Lamb | 77.1% first bishop, 28.9% fifth boss | 1.8% "ALL_LORE" (internal name; meaning and date not checked) | same picture |
| Darkest Dungeon | 53.4% first boss | 4.6% "game_complete", 6.8% on the easier Radiant mode | loved for its narrator, though almost nobody sees the end |

Sources: [Loop Hero](https://steamcommunity.com/stats/1282730/achievements/), [Moonlighter](https://steamcommunity.com/stats/606150/achievements/), [Curse of the Dead Gods](https://steamcommunity.com/stats/1123770/achievements/), [Inscryption](https://steamcommunity.com/stats/1092790/achievements/), [Cult of the Lamb](https://steamcommunity.com/stats/1313140/achievements/), [Darkest Dungeon](https://steamcommunity.com/stats/262060/achievements/). Hidden ones come from Steam's public feed, for example [Moonlighter](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v0002/?gameid=606150&format=json); there only internal names are given, so "fifth boss" and "last story step" are my reading of the names.

- Hades was read again today: 46.5% cleared a run, 23.2% reached the ending, 8.4% the epilogue [Steam]. **Confirms the first note.**
- Jon Ingold (Inkle): players do read; presentation and editing decide it, and they take any excuse to skip. 80 Days uses pieces of 100 words or fewer. Failbetter hands text out in small portions so that it feels like a reward — [Game Developer](https://www.gamedeveloper.com/design/how-to-remove-the-frustration-of-reading-in-games) [page]. This is developer experience; the article has no data.
- Two searches for a measured share of readers found nothing usable. **Confirms the gap in the first note.**

### Inferences
- Plan for three layers: *everybody* (death screen, win screen, banners, boss names), *a third* (the Broker), *under a tenth* (codex, complete sets). Write in this order, and never put the answer to "what is this place?" only in the third layer.
- Item lines are the cheapest text and the least read. They are a treat, not the backbone.

### Gaps
- An achievement shows that a text was opened, not that it was read.
- Counting story words in Steam reviews was tried. Steam's review address now leads to the shop's front page, so this was not done.

## 3. Which cheap forms work, game by game?

### Takeaway
Reaction, a rule that means something, and a changed picture are cheap and work. A voice carries a narrator; without the voice he is only more text.

### Cited Findings

| Game | Form | What it shows | For us |
|---|---|---|---|
| Bastion | reactive narrator | About 3,000 lines — [Game Informer](https://gameinformer.com/b/features/archive/2011/09/09/bastion-afterwords) [snippet]. Lines short, never repeated, never what the screen already shows, never a tutorial, no jokes for their own sake — [Supergiant](https://supergiantgames.com/blog/in-depth-writing-bastion) [page] | the *rules* are free; the narrator is not |
| Darkest Dungeon | voiced narrator, barks per hero and affliction | The voice is widely praised in player reviews — [review digest](https://vaporlens.app/app/262060/darkest_dungeon.md) [page, automatic summary]. One player tired of him after hearing everything "100 times" — [Metacritic users](https://legacy.prod.metacritic.com/game/pc/darkest-dungeon/user-reviews) [snippet, one opinion] | even the best voice wears out |
| Darkest Dungeon | rules as story | A critic: quirks and losses tell a silent story, players fill the gaps — [Game Developer](https://gamedeveloper.com/design/opinion-finding-meaning-in-i-darkest-dungeon-i-s-narrative-design) [page] | yes: debt, vows, coins as health |
| Children of Morta | narrator and home scenes | Critics are split: he makes runs feel purposeful, or he is too literal and intrusive — [OpenCritic](https://opencritic.com/game/8217/children-of-morta/reviews), [PC Gamer](https://pcgamer.com/children-of-morta-review) [snippet] | warning |
| Moonlighter | notes and safe places in the dungeon, town talk that shifts | A critic liked piecing it together, but missed the shopkeepers' motives — [RPGSite](https://rpgsite.net/review/7210-moonlighter-review) [page] | the Broker must *want* something |
| Curse of the Dead Gods | atmosphere and enemy texts | Some critics say that without a story hook it is hard to start another run — [GameSkinny](https://www.gameskinny.com/d0f1y/curse-of-the-dead-gods-review-the-temple-of-doom), [Game Rant](https://gamerant.com/curse-dead-gods-review/); others find the fighting makes up for it — [Nintendo Life](https://www.nintendolife.com/reviews/switch-eshop/curse_of_the_dead_gods) [all snippets] | the closest relative of this game today: gothic, three gods, little reason |
| Loop Hero | a premise that *is* the rule | The hero has lost his memory in a decaying world, and each lap brings back memories of the old one — [Inverse](https://www.inverse.com/gaming/loop-hero-interview) [page]. The loop came first, four core developers — [Postmortem](https://gamedeveloper.com/design/postmortem-loop-hero) [page]. A critic: characters rarely say more than at first, but leave an impression — [RPGamer](https://rpgamer.com/?p=89394) [snippet] | **best model**: rules first, then a premise that explains them |
| Cult of the Lamb | story layered on late | The narrative lead joined about ten months before release; until then the game lacked a clear hook — [ScreenHub](https://www.screenhub.com.au/news/features/cult-of-the-lamb-interview-jojo-zhou-2684125/) [snippet, page blocked] | adding story late is normal |
| Inscryption | rules carry the fiction | Literal symbols confused players, metaphors worked: enforce the metaphor — [Game Developer, GDC 2022](https://www.gamedeveloper.com/gdc2022/inscryption-s-journey-from-game-jam-joint-to-cult-classic) [page] | explain rules through the premise |
| Hades | remembering | Bosses can remember who won last time — [Game Developer](https://www.gamedeveloper.com/design/roguelikes-and-narrative-design-with-i-hades-i-creative-director-greg-kasavin) [page] | cheap: the subtitle slot exists |

Isaac, Dead Cells and hub costs are covered in the first note; nothing found contradicts it.

### Inferences

| Form | Lines needed | Seen by | Value | Verdict |
|---|---|---|---|---|
| death screen line | 30 | everybody | high | build first |
| first-win text | 1 of 3 sentences | winners | high | build first |
| boss subtitle with memory | 12 | everybody | high | build first |
| Broker who notices | 24 to 60 | most | high | build early |
| win text per hero | 8 | each hero's winner | high | second step |
| room objects | 12 pictures, 12 short lines | most | medium | third; art costs more than text |
| item lines | 30 to 93 | under a tenth | medium | second or third |
| bestiary | 9 | few | low to medium | only with a finished medium system |
| text narrator without a voice | 60 and more | everybody | low | no |
| walkable hub | 100 and more | everybody | low for the cost | no |

### Gaps
- The Loop Hero writing interview, the Aftermath interview on Hades II and the Darkest Dungeon narrator interview were cut off, blocked or behind a paywall.

## 4. How is repetition handled?

### Takeaway
Two tools: lines that only fit *now*, and a story small enough to survive a reset. For this game about 60 Broker lines give roughly 20 runs without a repeated greeting.

### Cited Findings
- Kasavin's target for Hades was 20 or 30 loops before a small line repeats; scenes may come in any order — [GeekDad](https://geekdad.com/2019/10/narrative-and-early-access-supergiants-greg-kasavin-discusses-hades-development/) [page].
- Emily Short on picking the most fitting line: start with a broad default set and add special cases one by one; there is no duty to cover everything. Dangers: hand-tuned scores are hard to reason about, some lines never appear, and story *events* picked this way can come out in a bad order — [Emily Short](https://emshort.blog/2016/04/12/beyond-branching-quality-based-and-salience-based-narrative-structures/) [page].
- A critic argues that Hades worked because a family story fits trying again, while Hades II's war needs lasting change that a loop cannot give — [Defector](https://defector.com/hades-ii-is-at-war-with-itself) [page, one opinion]. Hades II's new ending answered player feedback — [GamesRadar](https://www.gamesradar.com/games/hades/hades-2s-new-ending-was-was-created-in-response-to-player-feedback-not-part-of-supergiants-original-plan-for-the-roguelike) [headline only].

### Inferences
- **Scale rule:** the story must be about something that can stay unfinished for 50 runs: a debt, a night, a borrowed cloth, a wall. Not "save the world".
- **Shuffle bag instead of dice.** Four greetings in a bag already remove the 62.5% repeats inside a run. At three shops a run: 24 greetings last 8 runs, 60 last 20 runs [calc], which is Kasavin's lower target.
- **Fixed priority instead of scores:** 1 first time ever, 2 this hero and this event, 3 this event, 4 general. The first group with an unseen line wins. Story steps never go through this picker; they hang on counters.
- **Expiry:** a line about the last run dies with the next run.
- This must not use `RunRng` or `BossRng`. The Broker's global generator today is fine for text.

### Gaps
- No source gives a number for how often a line may repeat before players mind. 20–30 is one studio's aim.

## 5. How does a story tie to rules, and what should the first win reveal?

### Takeaway
The first win should answer "what is the Veil?", show in the same breath why the hero goes down again, and point at Hard or the trapdoor. Today it says the opposite: conquered, ascended, finished.

### Cited Findings
- Hades: the first escape reaches the mother, she explains that the hero cannot stay above, he dies and returns. The full end needs ten meetings — [CBR](https://www.cbr.com/hades-supergiant-endgame-explained/) [page].
- About half of Hades' first winners reach that end (46.5% and 23.2%) [Steam].
- The user won in the first full run, in 7:48 (brief of this task). One run, so weak evidence, but the first win may come *early* here, not after 20 deaths.
- [code] The first win unlocks Hard and the Trials (`veil_piercer` in `AchievementCatalog.cs`). "Safe win" is planned for release 4.

### Inferences
**Three steps of revealing** [guess, built on the numbers above]:

| Step | When | What is said | Size |
|---|---|---|---|
| 1 | first win, any hero | one answer (what the Veil is) and one new question; names Hard as the next step | 3 sentences |
| 2 | first win with each hero | what *this* hero went down for, and whether they got it | 3 sentences × 8 |
| 3a | third win, any heroes | the second answer (who the Sovereign is) | 3 sentences |
| 3b | "Veilbound", all 8 heroes | the end of the premise; new menu picture | 5 sentences |

- 3a needs three wins, not eight, because only about half of the first winners stay on. Dead Cells' hard gate kept 14% (first note).
- **The safe win is the best story moment of release 4.** Portal and trapdoor become a choice with a meaning: go home with what you have, or go on. In each premise below the two signs get other words. No new system is needed.
- **Difficulty as chapters.** Normal "The veil thins", Hard "Veil Fracture", Nightmare "The Veil Consumes" already read as cause and effect: winning damages the Veil, so the next step is harder. That gives a harder mode a reason, which helps a player who found Normal too easy.
- **Space and Time heroes** fit premises B (best), D and A; in C they feel foreign.

### Gaps
- No source measures whether a story reason makes players choose a harder mode.

## 6. What reads as empty gothic filler, and how is it avoided?

### Takeaway
Filler is a line that would fit any other dark game. The cure is a concrete thing, a person who wants something, and a source nobody else uses. For a Bulgarian student the last one is near at hand.

### Cited Findings
- PC Gamer (critic): fantasy games live off the same worn European folklore — [PC Gamer](https://pcgamer.com/videogame-fantasy-settings-are-staler-than-mouldy-bread-right-now) [snippet].
- Blasphemous took its dark world from the team's own region: Seville's religious images and Holy Week — [Siliconera](https://www.siliconera.com/blasphemous-developers-talk-sources-horrifying-religious-imagery/), [Frieze](https://frieze.com/article/how-video-game-blasphemous-embraces-catholic-gothic-tradition) [snippets].
- Supergiant's example: a hammer called the hero's lifelong friend gives history without describing the hammer — [Supergiant](https://supergiantgames.com/blog/in-depth-writing-bastion) [page].

**Bulgarian material that matches names already in the game:**
- *Samodiva:* a forest being whose veil or clothes hold her power; a man steals it and forces her to marry him; when she finds it she leaves. One name of the veil also means "shadow" — [Wikipedia, citing Georgieva and others](https://en.wikipedia.org/wiki/Samodiva_(folklore)) [page].
- *Shadow in the wall:* if a building kept falling down, a living person's shadow had to be walled into it — [Bulgarian National Radio](https://bnr.bg/en/post/100535197/building-a-drinking-water-fountain-for-the-village-traditional-beliefs-and-legends) [snippet]. The person dies within 40 days and becomes the building's guardian, the talasum — [Goodreads author blog](https://www.goodreads.com/author_blog_posts/23948559-the-walled-in-bride?tab=author) [snippet, popular source]. The older motif, a woman walled into a foundation, is well studied in Bulgarian culture — [Szwat-Gyłybow 2024](https://bazhum.muzhp.pl/media/texts/kultura-sowian-rocznik-komisji-kultury-sowian-pau/2024-tom-20/11_szwat-gyybow_kultura-sowian_20_2024.pdf) [snippet, abstract].
- *Kukeri, survakari:* masked mummers who scare off evil spirits in winter — [National Geographic](https://www.nationalgeographic.com/photography/article/bulgaria-surva-kukeri-festival) [page]; the Pernik custom is on UNESCO's list — [UNESCO](https://ich.unesco.org/en/RL/surova-folk-feast-in-pernik-region-00968) [page]. Costumes with bells — [snippet of the same search].
- *Nestinari:* people who walk on embers in a silent circle, led by a drum — [UNESCO](https://ich.unesco.org/en/RL/nestinarstvo-00191) [page].
- *Orisnitsi:* three women who come at night and set a newborn's fate; in some tales they spin — [Bulgarian National Radio](https://bnr.bg/en/post/100136843/a-child-is-born-bulgarian-folklore-rituals-performed-at-childbirth) [snippet].

### Inferences
**Five tests for every line** [guess, from the sources above]:
1. *Swap test:* would it fit another dark game unchanged? Then cut it.
2. *Thing test:* is there one thing you could draw? (a nail, a coin, a bed)
3. *Want test:* does the speaker want something?
4. *Screen test:* does it only say what the player sees? Then cut it.
5. *Word test:* at most one of these in a line: Veil, dark, shadow, void, abyss, occult, ancient, eternal, soul, doom, mortal.

| Today | Fails | Possible instead (fits several premises) |
|---|---|---|
| "I was ancient when this dungeon was dust." | 1, 2 | "I sold the mason his hammer." |
| "The Void offers, wanderer... if your coin is heavy." | 1, 5 | "Your last knife is on the shelf. Yes, that one." |
| "— Your journey ends in darkness —" | 1, 2 | "The candle you lit upstairs is still burning." |
| "Occult Relics Harvested: 9" | 1 | "Relics carried: 9" |
| "Time and shadows suspend in occult communion" | 1, 5 | cut it |

- Some of these heroes already match the folklore (Mummer and kukeri, Pyre Acolyte and nestinari, Sundered and the walled-in shadow, Weaver and the fate spinners). That is my observation; the code gives no sign that it was meant.

### Gaps
- The folklore was checked in English, mostly in popular sources. If premise C or D is chosen, check it in a Bulgarian ethnographic book (Georgieva and Marinov are the names Wikipedia cites). The student reads the originals more easily than any English source.

## 7. Four premises for what the Veil could be

### Takeaway
Four different answers: a **debt**, a **stopped hour**, a **stolen cloth**, a **wall made of people**. All fit the game's present text and none needs a new system. Everything in this question is original proposal, not research.

### Cited Findings
- Each builds on strings and rules listed in question 1 [code]. C and D also use the folklore sourced in question 6.

### Inferences

#### A. The Unpaid: the Veil is a debt
When somebody dies owing something, the debt stays. It hangs in the air below the old crypt, one thread for each broken promise, and so many people have died owing that the threads have become a cloth. That is the Veil. It does not hate anyone; it collects. Each hero goes down because something of theirs is on the books: a vow, a flame, a coin, half a soul. The Broker buys and sells what the dead still owed, and he has been waiting for one particular name. *(This grows out of the example in the first report.)*

| | Changes |
|---|---|
| Heroes | each has one debt: the Vow-Keeper a vow, the Tithe Warden taxes taken from the poor, the Mummer faces never given back, the Bladesmith a sword sold to the wrong man, the Sundered owes the debt to itself |
| Bosses | Goliath: the bailiff, who burns in his chest what cannot be paid. Weaver: the clerk, every thread an entry. Sovereign: the judge, "Gilded Judge" stays as it is |
| Floors | crypt = those who owed little; sanctum = the archive; core = the court; below = interest |
| Rules explained | coins, tab, curses as contracts, Soul Ash as part payment, prices |
| Ending | the debt is struck out. The Broker shows who paid part of it before you. Portal: "Paid"; trapdoor: "Pay for someone else" |
| Danger | closest to common "soul debt" stories; can turn dry |

1. Broker: "You still owe me for the last funeral. Yours."
2. Broker, after a debt is paid: "Paid in full. I hate that word."
3. Death: "Half paid. It will be asked for again."
4. Tithe Purse: "It was never his. That is why it is still full."
5. First win: "Your name is struck out. The page beneath it is not empty."

#### B. The Held Hour: the Veil is a night that was stopped
One night somebody could not bear what the next minute would bring, and stopped it. The Veil is that hour, hung over the crypt like a cloth over a mirror. Below it everything is still about to happen. Each descent enters the same night again, so what you killed stands up again, and so do you. Nobody down there is dead yet. That is the cruel part.

| | Changes |
|---|---|
| Heroes | each was there that night, or came too late: the Stormcantor's storm never broke, the Pyre Acolyte guards the last flame because it cannot go out, the Mummer was playing at the feast |
| Bosses | Goliath: the fire that would have taken the town. Weaver: holds the thread of the hour so that it cannot run. Sovereign: the one who stopped the night; "Last Rite" is the funeral it refuses to hold |
| Floors | crypt = the evening; sanctum = the stars standing still; core = the last minute; below = hours that never came |
| Rules explained | the same seed is the same night, the Daily Rite is one night for everyone, Hourglass, Frozen Hour, slow motion, "shattered timelines" |
| Ending | the first win lets the clock move **one minute**. Each hero who wins adds one. With all eight ("Veilbound") it strikes, and the menu shows dawn |
| Danger | time loops are familiar from Hades, Returnal and Loop Hero; needs one concrete night. Who died? |

1. Floor 1: "The supper upstairs is still warm."
2. Broker: "Take your time. There is only the one."
3. Death: "The bell has not struck. So you were never here."
4. Hourglass of Time: "Turn it over. Nothing falls."
5. First win: "Far above, a clock moves by one minute."

**Best home for Space and Time heroes:** one lives in the missing minutes, the other in the rooms between.

#### C. The Stolen Veil: the Veil is a real piece of cloth
It belonged to someone who danced in the forest and could leave whenever she liked, because her power was in her veil. A king took it so that she would stay. She did not stay; she withered, and he put the veil on. As long as he wears it, nothing in his house can leave: not the guests, not the servants, not the dead. Everything called "Veil" down there is a scrap of it. The eight go down to get it back. Not all of them mean to return it.

| | Changes |
|---|---|
| Heroes | the Mummer wears the mask that scares spirits off; the Pyre Acolyte walks on embers; the Sundered lost its shadow; the Wanderer once saw her dance; the Bladesmith forged the lock |
| Bosses | Goliath: the oven of the king's house, turned gatekeeper. Weaver: ordered to weave a second veil, every web a failed copy. Sovereign: the thief; wings and ribbons are not his |
| Floors | crypt = the cellar of the wedding house; sanctum = her room with a painted sky; core = the hall of the feast; below = the forest under the house |
| Rules explained | Veil Tear is a rip in it, Omen of the Veil a scrap that protects, "Veil Break" tears it off a boss, moths eat it (Mothkin) |
| Ending | a real choice: portal "Give it back", trapdoor "Put it on". Who puts it on goes deeper, which explains the endless floors |
| Danger | needs respect for the source and two or three changed names; the boss designs stay original, only their texts change |

1. Floor 1: "Forty chairs. The wedding was for two."
2. Broker: "A hand's width of it. Real. She has not asked for it back yet."
3. Carrion Moths: "They have eaten from it. Now they can leave."
4. Weaver, first meeting: "She has woven it a thousand times. It never flies."
5. First win: "It weighs nothing. Now you know why he kept it on."

**The most unusual of the four,** and the one that no other student or studio is likely to have.

#### D. The Wall: the Veil is made of those who went down
Under the crypt lies something that must stay there. The first builders walled it in, and each night the wall fell. Then they found out what a wall needs to stand: somebody inside it. The Veil is that wall. It is as thin as cloth because it is built of shadows, and each one who falls here is one more stone. It holds. It has always held. Nobody told you which side you are on.

| | Changes |
|---|---|
| Heroes | not chosen, but needed: each has a reason why nobody would look for them |
| Bosses | all three went down once like you. Goliath: the first mason. Weaver: mends the wall. Sovereign: the last one who won |
| Floors | crypt = foundation; sanctum = where the wall wears thin and one sees through; core = the capstone; below = the other side |
| Rules explained | "THE VEIL HOLDS", "Veilbound" (bound into it), Lingering Shade, cracked walls, "The boundary cracks" on Hard, why winning makes it harder |
| Ending | who wins takes the Sovereign's place. **In the next run the Sovereign's ribbons carry the colour of the last hero who won** (picture only). With all eight the wall needs nobody any more |
| Danger | the darkest; victory must still feel like one. A tinted Sovereign must avoid the warning colours gold, violet, red and pink |

1. Pause: "THE VEIL HOLDS", and below it, after five deaths: "Five of its stones are you."
2. Broker: "I don't sell doors. I have asked."
3. Death: "Somewhere the wall stands a little straighter."
4. Secret room: "Someone scratched from this side."
5. First win: "The crown is still warm. It fits."

#### Side by side

| | A Unpaid | B Held Hour | C Stolen Veil | D Wall |
|---|---|---|---|---|
| Fits today's text | very well | well | well (loom, wings, moths, tear) | very well |
| Explains why runs repeat | well | best | fairly | well |
| Explains the shop and coins | best | weakly | fairly | weakly |
| Is unlike other games [guess] | least | middle | most | much |
| Strings that must change | about 10 | about 12 | about 18 | about 10 |
| Extra art | none | menu clock, optional | table and chairs as decor, optional | tint on ribbons |
| Room for Space and Time | some | best | little | some |
| Tone | dry, bitter | sad, quiet | fairy tale, eerie | dark |

- They can be crossed, but one must rule: B's clock or D's colour change can be borrowed by the others.
- A quick way to choose: read only the four first-win lines aloud. Which one makes you want to press "again"?

### Gaps
- Not tested on anyone. Originality is my impression; only the listed games were compared.

## 8. What would a small, medium and large story system cost?

### Takeaway
Small is about 70 lines and 700 words and already gives a premise everyone sees. Medium, about 170 lines and 2,100 words, is the sensible ceiling before the school deadline is known.

### Cited Findings
All [code]:
- The hooks exist: `GameEvents.BossBegan`, `BossDefeated`, `RunEnded`, `HeroHit`, `ShopPurchase`, `RelicAcquired`; `HurtCause` names what killed the hero; `GetIntroSubtitle` gives each boss a subtitle; `ReliquaryModal` and the pause inspection show item texts.
- Missing: kill counters per boss (only `boss_floor1` and `untouched_*` exist) and "how the last run ended".
- **The server already accepts any counter name** made of a–z, 0–9 and `_` (`RE_ID` in `backend/src/index.js`), merged by the larger value, at most 500 per sync. So `beat_shadow_weaver` or `fell_to_veil_goliath` can sync **without a deploy**. This softens the first note's "must stay local": it is true for codex entries, not for counters.
- Two limits: no counter per line (it would eat the 500), and no bit masks (the larger value wins, so bits would be lost). "Line already seen" stays in the local save.

### Inferences

| | Small | Medium (adds) | Large (adds) |
|---|---|---|---|
| The private page (at most 300 words, not in the game) | 1 | | |
| Contradicting strings cleaned | 12 | | |
| Floor and pause lines | 5 | | 12 room objects with a line |
| Death lines | 30: 3 × 3 bosses, 2 × 6 foes, 9 general | | 24: hero with boss |
| Boss subtitle with memory (first, fell here, beaten, beaten often) | 12 | | 24: hero with boss |
| Broker | from 12 to 24 | to 60, with hero, debt, last death | to 100 |
| First win | 1 | 8 hero wins, 1 after three wins, 1 for all eight | 8 more after a second win |
| Item lines | | 40: the ones with the best names, 12 words each | the other 53 |
| Foes and bosses in the codex | | 9 | |
| Pages with a picture | | | 10 |
| **New lines in total** | **about 72** | **about 167** | **about 340** |
| **Words** | **about 700** | **about 2,100** | **about 4,500** |
| Effort for the code | small | medium | large |
| Seeds change | no | no | no, if objects are pictures only |

[calc and guess] Line counts add up from the rows; words are estimated at 8 to 12 a line and 40 to 60 for a win text.

**Design of the small system**
- `StoryLines.cs`: a catalog like the others. A line has a permanent id, a place (Death, Broker, Boss, Win), a condition and a text. `ContentValidator` checks unique ids, at most 90 characters (win texts 220), and that each place has a line without a condition.
- `StoryPicker`: groups by priority, a shuffle bag for each, "seen" in the local save. No use of `RunRng` or `BossRng`. A demo run doesn't mark lines as seen.
- Death screen: the tip stays, because it teaches. The story line goes under it, smaller. No extra key press.
- Boss subtitles: `BossDef` stays untouched, so fights and `BossAudit` do not change.
- Daily Rite and Trials: text only, so boards stay fair.

**Tests:** every place answers for all 8 heroes, 3 bosses and 13 causes of death; the same seed gives the same run with and without story; no line repeats before its group is used up.

**Order:** page, cleaning, death and first win, boss subtitles, Broker. Stop and let two people play. Then medium.

**Language:** the game is English, the diploma Bulgarian. Keep all new text in the one catalog, so that a Bulgarian version stays possible. Around 2,000 words are also small enough to print as an appendix.

### Gaps
- The school's rules on text written with AI help are unknown. Safest: the student writes the page, the first win and the last ending personally.

## 9. How can it be checked cheaply?

### Takeaway
Ask five people one question before writing and the same one after. If three can answer in one sentence, it works.

### Cited Findings
- No source gives such a threshold; the first note proposed three of five as its own suggestion.

### Inferences
1. **Before anything is written:** show the title and the four first-win lines. Ask "what is the Veil?" and "which one do you want to play again?"
2. **After the small system:** 20 minutes of play, nothing said about a story. Then: What is this place? What does the shopkeeper want? What did you read on the death screen? Which text annoyed you?
3. **Play Log:** it could write the id of each line shown and for how long the end screen stayed open. Under two seconds means nobody read it. Local, like the rest of the log.
4. **Banned words:** a test may list lines with two or more words from the word test. A hint for the writer, not a failure.

### Gaps
- With two to five testers this finds confusion. It proves nothing about how much players like it.

## 10. Where does this confirm or contradict the first report?

### Takeaway
The direction holds. Three points are sharper, one is corrected.

### Cited Findings
- **Confirmed:** agreement before amount; reaction before length; no hub, no voices. Hades' figures are the same today [Steam].
- **Confirmed with new data:** optional lore reaches few (Moonlighter 6.8%, Curse of the Dead Gods 0.5% for the whole bestiary) [Steam].
- **Sharper:** the bestiary and item lines go down in the order; the win screen, which contradicts the game, goes up [code].
- **Corrected:** progress for the story can sync now through counters, without a new server [code].
- **Changed count:** the first note planned 74 item lines. 40 good ones are enough for medium.

### Inferences
- The first note proposed one example premise (debt). It is premise A here, beside three others that are as well founded in the game's own text.

### Gaps
- None beyond those named above.
