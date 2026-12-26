# Floors, events and secrets

Written on 2026-12-26. This goes on from `reports/Veilbound whole game advancement.md` and doesn't repeat it.

**How to read the marks**

- **[fact]**: a developer's statement, a wiki rule, a counted number, or something read in our code.
- **[opinion]**: what players or reviewers say.
- **[guess]**: my own conclusion or a starting number. Every number in the design part is a guess unless it says otherwise.
- **(S)**: I saw only the search result's snippet, not the page. Treat it as weaker.
- Steam shares are the share of owners who *ever* did a thing, not a share of runs. They were read on 2026-12-26.

**What the design has to answer.** One won run (7:48, 15 rooms, 49 kills) felt too easy because relics piled up. The bots agree that relics matter most for ranged heroes on the last boss (92 s without relics, 52 s with two a floor). One run and bots are weak evidence. Still, it gives one clear rule for this topic: **new rooms should sell danger or trade something, not hand out more relics.**

## What makes floors distinct for players?

### Takeaway
A floor is remembered for one rule that changes how you stand and move, more than for its colours. Three floors need three rules: one about *when*, one about *where*, one about *speed*.

### Cited Findings
- [fact] A Hades level designer gives each area its own shape of play: Tartarus is walled and forgiving with 1 or 2 exits, Asphodel is open with 2 or 3 exits and dangers that wake as the waves fall, Styx has single-screen rooms where you push your luck. Each foe also got its own way of crossing magma. [Designer's thread](https://threadreaderapp.com/thread/1311777010239193088)
- [fact] Spelunky's designer gives each monster and area simple, distinct behaviour and gets complexity from the combinations. [Game Developer](https://gamedeveloper.com/design/how-i-spelunky-i-s-designer-set-out-to-create-complexity-with-simplicity)
- [opinion] Curse of the Dead Gods has three temples and many traps, yet a reviewer found that the traps become predictable and the loop ages quickly. [Game Informer](https://www.gameinformer.com/review/curse-of-the-dead-gods/curse-of-the-dead-gods-review-a-roguelite-lesson-in-greed-and) Another names repetition after about ten hours (S). [RPGFan](https://rpgfan.com/review/curse-of-the-dead-gods)
- [opinion] Cult of the Lamb's crusades are criticised as short and alike (S). [Game8](https://game8.co/articles/reviews/9476), [Windows Central](https://windowscentral.com/gaming/pc-gaming/cult-of-the-lamb-review)
- [fact] Fewer owners reach each later area. Hades clears by area: 81.6, 72.0, 58.6, 46.5%. [Steam](https://steamcommunity.com/stats/1145360/achievements/) Cult of the Lamb bosses: 77.1, 54.0, 39.9, 33.9%. [Steam](https://steamcommunity.com/stats/1313140/achievements/)

### Inferences
- This confirms the earlier note (one idea for each area) and adds a condition: **foes must take part in the rule.** A hazard that only the hero notices is decoration with damage.
- More kinds of traps don't prevent sameness. The rule has to meet different foe groups and different stones.
- Floor 1 is what everybody sees, so it gets its rule first.

### Gaps
- No study was found that measures how players tell floors apart.

## Which hazards do players like, and which do they hate?

### Takeaway
Liked: hazards you can use against foes. Hated: hazards that are hard to see, that you must wait for, or that catch you at the end of a move you already chose.

### Cited Findings
- [fact] In Gungeon 18.3% of owners have knocked 100 foes into pits, close to the 20.8% who beat the fifth boss. [Steam](https://steamcommunity.com/stats/311690/achievements/)
- [fact] In Hades traps are neutral and a supplement, never the centre of a room. [Designer's thread](https://threadreaderapp.com/thread/1311777010239193088) They hurt foes more than the hero (S). [PC Gamer](https://www.pcgamer.com/hades-guide-tips-and-tricks) Supergiant later lowered what lava does to foes, so the balance needed work. [Patch notes](https://supergiantgames.com/blog/hades-the-high-speed-update-patch-notes)
- [fact] Curse of the Dead Gods' traps kill foes too, according to the developers' tips (S). [PlayStation Blog](https://blog.playstation.com/?p=346485)
- [opinion] Lava is a named annoyance in Hades because it catches dashes; others say it can be learned (S). [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/1744517765720175197) In another thread I opened, only two posts were about lava, one against and one for, so this is thin evidence. [Steam thread](https://steamcommunity.com/app/1145360/discussions/0/3035978213223178874/?ctp=1)
- [opinion] Skilled Spelunky 2 players complain about waiting for lava to flow (S). [PC Gamer](https://pcgamer.com/heres-what-some-of-the-best-spelunky-players-are-still-struggling-with-in-its-sequel) The first area was also felt to be too hard, and its foes and traps were toned down (S). [Destructoid](https://www.destructoid.com/spelunky-2-is-getting-an-update-to-tone-down-the-traps-and-enemies-in-dwelling/)
- [opinion] Traps that are hard to see and used too often are a complaint about StormEdge (S, an automatic summary of reviews). [VaporLens](https://vaporlens.app/app/2321350/storm_edge.md) Players of Slasher's Keep like using traps on foes (S, same kind of source). [VaporLens](https://vaporlens.app/app/598060/slashers_keep)
- [opinion] Several Isaac mods remove the floor curses that hide things (S). [Steam thread](https://steamcommunity.com/app/250900/discussions/0/1735463620083576171)

### Inferences
Seven rules for every hazard in this game [guess]:
1. It is marked on the floor for at least 0.9 s before it hurts.
2. The slowest hero (190 px/s) can walk out of it in less than half the warning time.
3. It hurts foes too, but never takes a foe's last point, so waiting never wins a fight.
4. A room without foes has no live hazard. Nobody waits.
5. One kind of hazard in a room, never in the first fight of a run, never in a boss room.
6. Nothing within 160 px of the four door places.
7. It stops when the room is won.

### Gaps
- No poll or telemetry on enjoyment of hazards was found. The dislike is known only from threads and reviews.

## Do door previews and a choice of ways matter?

### Takeaway
A choice counts only if the player sees a difference before choosing. Our floor doesn't need a drawn map with routes. It needs door signs, optional rooms, and one real fork: **two ways down after bosses 1 and 2.**

### Cited Findings
- [fact] Hades' doors show the kind of reward, not its quality (S). [GamesRadar](https://www.gamesradar.com/hands-on-with-hades-supergiants-devilishly-stylish-underworld-dungeon-crawler)
- [fact] The Golemancer developer found that players couldn't see behind doors, so all ways looked alike and choices meant nothing. The fix: fixed fights at set rooms, short visible branches between them, and two bosses to choose from. [Devlog](https://brian-nether.itch.io/golemancer/devlog/984062/making-an-even-better-map)
- [fact] The Cryptical Path team named a preset path with rewards they didn't need as a pain point. In their paper prototype, players enjoyed planning the way as much as playing it. They threw away more than ten versions before it worked. [Unity blog](https://unity.com/blog/old-skull-games-cryptical-path-developing-a-roguelike)
- [fact] Slay the Spire 2 changed its map generator because too many early ways held little but ordinary fights. [PCGamesN](https://www.pcgamesn.com/slay-the-spire-2/patch-notes-regent-buffs)
- [opinion] In a Dead Cells thread, the visible comments were 5 to 3 for changing one timed door, mostly because its fixed time didn't fit the way people had taken. [Steam thread](https://steamcommunity.com/app/588650/discussions/0/2592234299542475852)
- [fact] In Dead Cells 81.5% of owners reached the Ramparts, 52.3% the Ossuary and 42.2% the Ancient Sewers. [Steam](https://steamcommunity.com/stats/588650/achievements/)

**What our own floors look like [fact, with a limit].** I rebuilt the rules of `DrawFloor` in a small script and drew 100,000 floors. It uses another random generator, so it shows shares, not our real seeds.

| Measure | Result |
|---|---|
| Rooms on a floor (without the secret room) | 8.2 on average |
| Fights | 4.2 on average; 13% of floors have only 2 |
| Fights on the shortest way to the boss | 2.6 on average |
| Fights off that way | 1.6 on average; 23% of floors have none |
| Floors with a circle in the map | 0.1% |

### Inferences
- The floor is a tree. There is almost never a second way to the boss; the choice is only "do I also go into this side room?". That is a fair choice for a small game if the door says what is inside.
- A Slay the Spire map would replace the grid, the secret room rule, the minimap and many tests. Cost large, gain unproven.
- Timed doors don't fit: they punish reading, and our seed and Daily would have to agree on a clock.

### Gaps
- No developer's reason for Hades' door signs was found, and no measured gain from route maps.

## What gives an event a real trade-off?

### Takeaway
Both sides must cost something, the player must see the numbers, and a good player should choose differently in different runs. Slay the Spire 2 gives a way to measure this: how players split.

### Cited Findings
- [fact] Official shares from Slay the Spire 2, April 2026: Lantern Key 56 to 44%, Byrdonis egg 51 to 49%, Room Full of Cheese 63 to 37%, War Historian Repy 88 to 12%. [Mega Crit](https://megacrit.com/news/2026-4-17-neowsletter-issue-21/)
- [fact] Mega Crit avoids options that do nothing, varies events by act and by the player's state, and lets some events have no good option. [Mega Crit](https://megacrit.com/news/2025-6-12-neowsletter-issue-11/)
- [fact] Two of their examples: pay health to change which card you lose, and one key with two different uses. [PCGamesN](https://www.pcgamesn.com/slay-the-spire-2/events-redesign)
- [fact] Gungeon has 14 shrines, each told in about one sentence, for example a heart container for 25% more damage, or three waves for a chest. [Wiki](https://enterthegungeon.wiki.gg/wiki/Shrines)
- [fact] Isaac's sacrifice room changes its reward with each use on the floor: the first two give nothing or a coin, later ones a chest or an angel item, the eighth only bombs. [Wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Sacrifice_Room)
- [fact] In 20,000 Slay the Spire runs, winners' ways had more uncertainty in acts 2 and 3, but not in act 1. The study gives no effect sizes. [arXiv](https://arxiv.org/html/2504.03918v1)
- [opinion] Guides to Hades II's Chaos say the temporary curse is the real decision, not the later blessing (S). [GameSpot](https://www.GameSpot.com/articles/hades-2-chaos-boons-guide/1100-6523316/)

### Inferences
- **This partly contradicts the usual free "leave".** Here the free "no" is not entering the room, or walking out. No menu needs a "leave" button that competes with the real options.
- **Goal [guess]:** no option above 75% after 30 uses in our Play Log. 88 to 12 is a warning. With so few players this is a hint, not proof.
- **A trap in our code [fact]:** a price in health must not go through `TakeDamage` or `HurtBy`. That path gives safe time after a hit, spends Wards and coins, can trigger the Gallows Reprieve, opens the Bloodbound's Rally so he wins the price back, and can kill. Events need their own `PayHealth` that never kills and refuses when the hero can't pay.

### Gaps
- No win rates for event options were published.

## How many events and room kinds are enough?

### Takeaway
Ten or so events are enough for this game, if one appears on each floor and none repeats within a run. Build four first.

### Cited Findings
- [fact] Slay the Spire 2 has more than 50 events. [Mega Crit](https://megacrit.com/news/2025-6-12-neowsletter-issue-11/) Gungeon has 14 shrines. [Wiki](https://enterthegungeon.wiki.gg/wiki/Shrines)
- [fact] In Curse of the Dead Gods 44.3% of owners started a Special Event and 1.0% did ten different ones. [Steam](https://steamcommunity.com/stats/1123770/achievements/) I could not check whether these are rooms or limited-time modes, so don't lean on it.

**My arithmetic [fact for the simple model of three events a run, drawn evenly]:**

| Events in the pool | Runs until all were seen | Chance that an event in run 2 is new | In run 4 |
|---|---|---|---|
| 6 | 4.4 | 50% | 13% |
| 8 | 6.9 | 63% | 24% |
| 10 | 9.6 | 70% | 34% |
| 12 | 12.6 | 75% | 42% |
| 20 | 25.8 | 85% | 61% |

### Inferences
- A tester or an examiner plays perhaps one to five runs. From 6 to 10 events the gain is clear; from 12 to 20 it is mostly unseen work.
- Room kinds today: fight, boss, treasure, shop, secret. One more slot, the **guest room**, with changing contents, is enough.

### Gaps
- No source says how many events suffice. The table is about repetition, not about fun.

## How do secrets spread, and what does that mean here?

### Takeaway
Big games rely on a crowd. This game has no crowd, so each secret must be solvable by one person from signs in the room and tellable in one sentence.

### Cited Findings
- [fact] Isaac's designer wanted the mystery of the old Zelda, where friends had to share what they found. [Postmortem](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-)
- [opinion] He was disheartened when data miners laid Rebirth's secrets open soon after release (S). [Siliconera](https://www.siliconera.com/edmund-mcmillen-disheartened-dataminers-exposing-binding-isaac-rebirth-secrets-already/)
- [opinion] Spelunky 2's designer didn't expect hidden things to last long either (S). [GamesRadar](https://gamesradar.com/spelunky-2-is-so-ambitious-that-even-derek-yu-doesnt-know-what-players-will-find-in-its-darkest-depths)
- [fact] Dead Cells: 77.3% of owners found a first secret zone. [Steam](https://steamcommunity.com/stats/588650/achievements/) Spelunky 2: 48.0% brought two turkeys to Yang, 12.2% got into the palace's VIP room, 3.3% filled the journal. [Steam](https://steamcommunity.com/stats/418530/achievements/)
- [fact] A Gungeon floor has a 90% chance of a secret room. Shooting the wall leaves cracks, and the wall's colour differs a little. [Wiki](https://enterthegungeon.wiki.gg/wiki/Secret_Rooms)

### Inferences
- Small secrets with a known action are found by most; chains with several hidden steps by few. Make 3 easy, 1 medium, and none that needs a file or a website.
- Reward knowledge and looks (a codex page, a colour), with little power. Otherwise the player who knows them gets an even easier run.

### Gaps
- No telemetry on secret rooms was found.

## What pace should a run have, and where does rest belong?

### Takeaway
There is room for one quiet or strange moment on each floor. A rest should be a choice, not a free heal, because the run is already too easy.

### Cited Findings
- [fact] Our floor has a boss at the farthest dead end, one treasure and one shop. The known run had 15 rooms in 7:48.
- [fact] Our median bot fight lasts 9.3, 11.4 and 18.8 s for the Wanderer and 6.8, 7.1 and 8.9 s for the Bladesmith (`docs/fight-rooms.md`).
- [fact] Isaac offers a challenge room only from floor 2 on, and only at full health. [Wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Level_Generation)
- [opinion] Cult of the Lamb's crusades last at most about ten minutes, and some call that too short (S). [Game8](https://game8.co/articles/reviews/9476)

### Inferences
- Three guest rooms of 10 to 40 s add about 1 to 2 minutes. With the fork, a Normal run of 9 to 12 minutes is a sensible aim [guess].
- A guest room lies next to a fight, so it also breaks up fights.

### Gaps
- No source gives a best length for a run.

# Design

Everything below is my proposal. All numbers are starting values.

## 1. Three floors, three rules

| | Floor 1, Sunken Crypt | Floor 2, Astral Sanctum | Floor 3, Veil Core |
|---|---|---|---|
| Question | **When** do I step? | **Where** will there be cover? | **How fast** is this spot? |
| Rule | Bone grates | Falling stars (Space) | Slow band (Time) |
| In fight rooms | half | half | half |
| Best partner foes | Chasers, Slimes | Shooters, Chargers | Turrets, Shooters |

**Bone grates.** As already planned for release 5 (0.9 s rattle, 0.5 s spikes, 2.6 s rest, asleep for the first 2 s). New here: 2 or 3 grates of 3 x 3 cells (108 px), centres at least 200 px apart. Walking from the middle to the edge takes the slowest hero 0.28 s, plus his body. I counted the free places in all 18 layouts: the tightest, `urn_garden`, still has 116 possible centres that are 160 px or more from every door.

**Falling stars.** After the first kill, every 5 s one star is announced for 1.2 s in a circle of radius 56. It costs the hero 1 half-heart and a foe 25% of its full health. A lump of star-stone stays for 6 s: cover that stops everybody's bullets and breaks after 3 hits or 1 blade cut. At most 2 lumps at once. Stars land on seeded places, never within 90 px of the hero at the moment of the warning. The earlier report rejected falling stars that only gave more damage, because that is a number and not a decision. This version answers that: the decision is the cover it leaves. If a test shows that nobody uses the cover, drop it.
Care: foes have no pathfinding, so a lump must not close a gap narrower than 100 px.

**Slow band.** A band 220 px wide lies across the room and moves 30 px/s from side to side. In it, bullets of both sides and all foes go at 60% speed; the hero doesn't. It deals no damage. The ranged hero can hide behind it, but his own shots also slow down; the blade hero gets easier targets in it. It works for each object, never through `Engine.TimeScale`. Foes' wind-ups keep their normal time, so every warning stays true.
Care: this one makes the room *easier* if foes stay in it. Measure it with bots first. If it saves more than 10% of hits, let it slow only bullets.

**Endless floors (4 and up).** The seed picks one of the three rules for each floor, and adds one announced burden from floor 5: +1 champion in every second fight; hazards awake from the start; foes 10% faster on foot; one more foe in each group. One burden on floors 5 to 7, two from floor 8. [fact] Today every floor from 4 on uses floor 3's six foe groups again; let the seed mix groups from all three tables (12 of 18), with floor 1 groups getting one extra foe.

## 2. The guest room

- One on each floor, a dead end, optional, never locked, sign on the door.
- **Grid number 6**, for good. The variant is saved as an id, so numbers 7 to 9 stay free.
- **Placed last**, after the secret room, by its own generator (`Fnv1a(seed, "guest:f{floor}")`), on an empty cell that touches exactly one room, and that room is a fight. In my simulation 96% of floors have such a cell (3.1 on average). For the rest, allow a cell beside the start room; if there is none, no guest.
- So the old map, fights, relics and coins of the same seed stay as they were. `RoomShare` counts only number 1 rooms, so the purse doesn't change.
- Order of events: shuffle once per run with `Fnv1a(seed, "events")`; each floor takes the next allowed one. No repeat within a run until all were shown.
- What is inside:

| Floor | Event | Trial room | Quiet well | Cursed door |
|---|---|---|---|---|
| 1 | 100% | 0 | 0 | 0 |
| 2 | 60% | 25% | 0 | 15% |
| 3 | 40% | 25% | 20% | 15% |
| 4 and up | 40% | 25% | 15% | 20% |

**Trial room.** The sign shows crossed blades. Inside, a stone names the foe group before you touch it. One fight only: a group from the next floor's table, first foe a champion (on floor 3: a floor 3 group with two champions). No second wave, as the earlier report decided. Reward: choose 1 of 2 trinkets, or 8 coins.
**Quiet well.** One use, one choice: heal 1 heart; or take a curse relic away; or fill the active item and get 1 bomb.
**Cursed door.** Costs 1 half-heart once, on the way in, never on the way out. Inside: 1 relic from the Shrine pool **that carries a curse**, or 10 coins. This is the only guest room that can give a new relic for no fight.

**Prices for special heroes.** [fact] In the code a hit costs the Tithe Warden 3 coins, and the Vow-Keeper has 1 heart, locked, and Wards. So 1 half-heart costs the Tithe Warden 3 coins and the Vow-Keeper 1 Ward. Anything that changes the number of hearts becomes 6 coins or 2 Wards for them. If a hero can't pay, the option is grey and says why.

## 3. Twelve events

Each has one line of text, all numbers visible, and at most three options. They need little story, so they don't have to wait until the Veil's story is decided.

| # | Event | Rule and numbers | Why it isn't free |
|---|---|---|---|
| 1 | **Bell of Trial** | Ring once: the next fight has 1 extra champion, pays 6 coins. Ring twice: 2 champions, pays 1 trinket (choose 1 of 2). | You sell safety |
| 2 | **The Wager** | Stake 3 or 6 coins, get double back if you take at most 0 / 1 / 3 hits (floor 1 / 2 / 3) in the next fight. | You can lose the stake |
| 3 | **Swap Altar** | Give one relic; get one of the same rarity with another tag. Pay 3 coins to see it first. | No extra relic |
| 4 | **The Scales** | 1 heart container for 12 coins, or 8 coins for 1 container. Once. | Both sides cost |
| 5 | **Hourglass Bargain** | For the next 2 fights foes walk 20% faster. Afterwards choose +1 container or +8% attack speed. | Pay first, gain later |
| 6 | **Sealed Urn** | Up to 3 pulls: 3, 5, 8 coins. Chance of an ambush: 20, 40, 60%, shown each time. An ambush is one ordinary group and ends the pulls; coins stay. | You choose when to stop |
| 7 | **Empty Frame** | Hang one relic in it. It stops working until the next boss falls; then you get it back with 1 trinket and 5 coins. | You fight a boss weaker |
| 8 | **Candle Vigil** | Stay 20 s in a light of radius 130 that shrinks to 90, against 8 Flies in pairs. Won: heal 1 heart. Lost if you are outside for 2 s in a row: nothing. | Skill for health |
| 9 | **The Bone Key** | One key, two uses: opens the next treasure room to choose 1 of 2 relics, or sells for 7 coins at the next shop. | Coins now, choice later |
| 10 | **Basin** | Pay 1 half-heart to lose a curse relic, or drink: heal 1 heart, but the next fight has 1 more foe. | Healing has a price |
| 11 | **Melting Pot** | Give 2 Omens or trinkets, choose 1 of 3 trinkets. | Two for one |
| 12 | **Grave of a Fallen Hero** | Fight the shade of a hero you aren't playing (his shape, 3 of his attacks, health of two champions). Reward: his trinket. | A hard single fight |

- **Build 1 to 4 first**, then 5 to 8, then 9 to 11. Number 12 is large and comes last, if at all.
- The Wager's limits come from our bot numbers. If hits fall by pure chance around the bots' averages, the Wanderer wins about 62, 54 and 57% of wagers on floors 1, 2 and 3, but the Bladesmith about 89, 94 and over 99%. **So a blade hero needs a stricter limit (0 on every floor), which gives him about 89, 66 and 53%.** [guess built on bots]
- Number 12: the shade must come from the seed. If it came from the player's own last death, the same seed would no longer give the same run.
- Saved state for each room: event id, options used, chosen option. Running bargains: id and fights left. Fields with defaults keep old saves readable.

## 4. Two ways down

After bosses 1 and 2 there are two stairs. [fact] On floor 3 the code already places a second exit beside the trapdoor, and `StepOn` already waits 0.65 s, so a wrong step is unlikely.

| | Quiet stair | Dark stair |
|---|---|---|
| Next floor | as today | its hazard in every fight after the first; 2 fights get a champion |
| Reward | none | +6 coins at once; the next boss lets you choose 1 of 2 drops |
| Sign | a small lamp | the rule's picture and both numbers |

- The quiet stair keeps today's seed names, so it gives the same floor as before. The dark stair adds `:dark` to the names for hazards and champions only; the map stays the same.
- The way is saved and shown on the end screen and in the Play Log.
- Daily Rite: everybody gets the same two choices, so it stays fair. Whether the board should show the way taken is open.
- This is also the best answer to "too easy": good players choose more danger themselves, beginners don't have to. It doesn't replace better boss and foe numbers.

## 5. Four secrets

| Secret | How it is done | Sign in the world | Reward |
|---|---|---|---|
| **The Unbroken Urns** (easy) | Win a room with 4 or more pots without breaking one | One pot glows a little when the last foe falls | It opens: 4 coins, codex page |
| **The Listening Candle** (easy) | Stand still for 4 s beside a blue candle in a won room, without attacking | The flame leans toward the hero when he comes near | Shows the secret room on the map |
| **The Heart of Stone** (medium) | Bomb the middle stone of `heart_stone` on floor 3 | The stone beats softly; a crack shows the beat | 1 Omen and a codex page |
| **The Third Bell** (easy) | Hit a hanging bell three times, with any attack, in rhythm (0.6 to 1.2 s apart) | It swings on by itself in that rhythm | A hero colour (first time), 3 coins later |

- All four work with every hero and none needs the dash.
- Each has a dark line in the codex from the start ("something in the Crypt wants to stay whole"), so a lone player knows there is something to look for.
- Urns and Candle change nothing that is drawn. Candle and Bell need a place, taken from `ForRoom("secret", floor, cell)`.
- [fact] A broken pot has a 35% chance in all to drop a coin, heart, bomb or key, so leaving pots whole is a real choice. 12 of the 18 layouts have 4 or more pots. Shots can break pots by accident; if foes do it too often, count only pots the hero broke.
- Rule: the first time counts for the codex; the run reward stays small.

## 6. What each part does to seeds and the version

| Part | Same map? | Same fights and relics? | New dungeon version? |
|---|---|---|---|
| Guest room, last | yes, plus one cell | yes, until an event changes something | yes |
| Hazards as an overlay catalogue | yes | groups yes, course of the fight no | yes |
| Endless group mixing, burdens | yes | no, floors 4 and up | yes |
| Two ways down | yes on both | quiet yes, dark no | yes |
| Urns, codex lines | yes | yes | no |
| Candle, Bell, Heart of Stone | yes | yes, plus a reward | yes, to be safe |
| New event text or numbers in a finished event | yes | rewards may differ | yes if a reward changes |

- `ContentVersion` is 2 now. **Collect these into two steps only**: version 3 for the guest room, events 1 to 4 and grates; version 4 for the dark stair, stars, band and endless floors. Every raise takes one old Daily board out of use.
- Unfinished runs keep their old version, so each new part asks for the version first.
- `FloorPlan.IsRoom` accepts only numbers 1 to 4 today and needs number 6. Doors, room names, contents, minimap and item drawing need a case too.
- Keep hazards out of the 18 text layouts. Their check allows only three characters; a separate overlay leaves them and their tests alone.

## 7. Order and tests

1. Guest room with the Bell, Wager, Swap Altar and Scales (medium). This gives the most new decisions for the least art.
2. Bone grates (medium).
3. Two ways down (medium). Needs step 2 to have something to announce.
4. Trial room, Quiet well, Cursed door (small each, once step 1 stands).
5. Urns and Candle (small).
6. Stars, then the band, each only if its bot test is good (medium each).
7. Endless burdens, events 5 to 11, Bell and Heart of Stone.
8. Grave of a Fallen Hero (large, optional).

Tests worth writing: 1,000 floors with and without the guest room must agree in every other cell; the guest never touches start (except as the fallback), boss, shop, treasure or secret; every hero can pay or is told why not; no price can kill; every hazard can be left by the slowest hero; a hazard never kills a foe; save and load in the middle of each event. The show mode should skip the guest room at first.

Bot measure: hits per fight with and without a hazard, blade and ranged. Accept a rule only if both groups change by less than about 30% and in the same direction [guess].

## Confirmed and contradicted from the earlier report

- **Confirmed:** one idea for each floor; neutral hazards; no curses that hide information; behaviour secrets; more uncertainty in later acts.
- **Changed:** falling stars come back, because this version leaves cover. The tide stays rejected.
- **Contradicted:** the earlier notes give Isaac's curse room 31 layouts; the page I opened gives 41. [Wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Curse_Room)
- **New:** published choice shares as a measure of a trade-off; our floors are trees with 1.6 side fights; the health price must not use the damage path.

## Not verified

- Pages that refused access: Kotaku on Slay the Spire 2, Destructoid on Rebirth's data mining, Time Extension on Animal Well, the Dead Cells wiki on timed doors. Nothing important rests on them.
- The Hades lava complaints, all Cult of the Lamb opinions and the Chaos advice rest on snippets.
- Steam shares can't separate "didn't find" from "stopped playing".
- The floor and event tables come from my own scripts. Nothing was built or tested in the game.
- Whether the user enjoys events at all is unknown. Four events are a cheap way to find out.
