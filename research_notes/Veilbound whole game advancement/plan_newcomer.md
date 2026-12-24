# Plan "The first hour": a stranger understands it and wants a second run
Written 2026-12-24 at commit `5cb4ce9`. Code read, nothing built, run or played.
Marks: **[F]** read in the code, **[M]** taken from a measurement in another note, **[R]** my reasoning, **[G]** guess to be tested.
Effort is compared with things already built: **small** = the parry hint (`bcc8569`); **medium** = coins and shops; **large** = the hero signatures.
## 1. The idea
The game already has enough to do in the first hour. What it lacks is a way in: nothing on the first screens names the attack key, the default mode ignores the arrow keys, items are taken blind, a death explains nothing, and the goal is first named on floor 3 [F]. So this plan repairs, explains and orders what exists. It adds no hero, boss, relic or enemy kind.

**What a stranger should experience**

| Moment | Today | After this plan |
|---|---|---|
| Launch to first step | account window, disguised labels | one plain button, PLAY |
| First room | empty, silent about keys | the keys lie on the floor and go out once used |
| First item | name and effect only after taking it | name, effect and curse shown before |
| First lost heart | amber hearts, unexplained | one short sentence, at that moment |
| First death | score and goals | also: what killed you, and one thing to try |
| Third boss beaten | trapdoor silently gives up the win | the win is safe, both ways say what they do |
| Why am I here? | never said | one sentence on the menu, echoed by the banners, the Broker and the end |

**Goals to check with people [G]**, as counts, not percentages:
1. All attack something within 60 seconds without help.
2. All but one can say what their last relic does.
3. All but one can name what killed them.
4. All can say what the goal of a run is, and most can say in one sentence what the place is.
5. Most start a second run without being asked.
## 2. Order and dates
| Phase | Playable result | Effort | Changes seeds? | When |
|---|---|---|---|---|
| 0 Watch | a "before" record | small, needs people | no | now |
| 1 The door is open | start, move and attack without asking | medium | no | before 4 Jan |
| 2 Nothing is taken blind | items, doors, exits and hidden rules explain themselves | medium | no | before 4 Jan |
| 3 A loss teaches, a win counts | cause of death, tip, safe win, premise, a Broker who notices | medium | no | before 4 Jan |
| 4 Point and strike | mouse aim beside the keyboard | medium | no, but balance | before 4 Jan, first to be dropped |
| Freeze, watch again | "after" record, only fixes | small | no | from 2 Jan |
| 5 Floor 1 has a shape | a first floor that builds up | medium | **yes** | after 4 Jan |
| 6 Gamepad | playable from the sofa | medium to large | no | after |
| 7 Veil's Mercy | help one can choose | small to medium | no | after |
| 8 Endings and names | one ending per hero, story lines | medium, mostly writing | no | after |
| 9 Second language | only if wanted | large | no | after |

- Each phase ends with tests, a build and one commit per change; stopping after any of them leaves a finished game. If time runs short, phase 4 moves behind 4 January.
- Phases 1 to 4 change no `RunRng` or `BossRng` draw, so today's saved runs and Daily Rites stay as they are.

**Two rules for all text in this plan**
- At most eight words for a hint, one sentence elsewhere. Never stops the player, never appears in the middle of another message.
- All new sentences go into one new file, `scripts/systems/GuideText.cs` (id, text), and key names come from `GetActionKeyName`. That makes them testable (length, no missing id) and later translatable.
## 3. Before 4 January 2027
### Phase 0: Watch first
**What happens:** one or two people who have never seen the game play the current build for 20 minutes. Nobody helps. The screen is recorded.
- Note the time of the first attack, dash, item, bomb, death and opening of the settings, then ask the five goals of section 1 as questions.
- Not more than two people: a first-time player can be used only once, and three are needed at the end. This gives the "before" half of the strongest proof a small project can have: problem seen, change made, problem gone with new people.
- **If nobody is available:** start phase 1 anyway. Its faults are visible in the code. Keep today's build so that the comparison can still be made later.
- **Files:** none. **Tests:** none. **Left out:** telemetry, uploads, questionnaires with scores.
### Phase 1: The door is open
**The player notices:** the game starts with one click, says how to attack, and never throws away a run without asking.

| Part | Design | Files |
|---|---|---|
| Plain labels | PLAY, CONTINUE, DIFFICULTY, LEADERBOARD, SETTINGS, QUIT. In the pause: RESUME, SETTINGS, RESTART RUN, SAVE & EXIT TO MENU. Gothic words stay in headings and titles | `MainMenu.tscn`, `PauseMenu.tscn`, and the `.cs` files where they set text |
| No account at the door | The window opens only from its own button. Guests see one quiet line there: "Sign in to appear on the leaderboard" | `MainMenu.cs:303-308`, `AccountModal.cs` |
| Hybrid by default | F, and the arrows, both attack. **While an arrow is held it wins over F**, otherwise a player who holds F thinks the arrows are broken | `SettingsManager.cs:54, 74, 167`, `PlayerController.cs:1131-1158` |
| Old settings files | The first launch writes mode 0 into the file [F], so a default cannot be told from a choice. Move 0 to Hybrid **once** and remember it (`Gameplay/ControlsVersion = 2`). Hybrid still contains the old way | `SettingsManager.LoadSettings`, `ApplyDefaults` |
| Keys on the floor | In the start room of floor 1, three marks in worn-paint style: "W A S D move", "Arrows or F attack", "Shift dash". Each fades for good once its action was used. Not in Continue; no dash mark in the Trial without a dash | new `scripts/ui/FloorKeys.cs`, attached where `RoomManager` enters the start room (533) |
| Ask before deleting | With a saved run, PLAY, Daily Rite and Trial ask: "This ends your saved run on floor N." Buttons: "Start new", "Keep it" (has the focus). RESTART RUN asks as well | one helper used by `MainMenu.cs`, `ReliquaryModal.cs`, `PauseMenu.cs` |
| Restart stays in its mode | After a Daily Rite the same Daily, after a Trial the same Trial, else a new run. A locked hero can no longer slip into a ranked run this way | new `GameManager.RestartRun()`, called by `GameOverScreen.cs:280`, `PauseMenu.cs:636` |
| Ash survives Continue | Bosses beaten are saved with the run. Today a win after closing the game on floor 3 pays 19 instead of 25 [M] | `SaveManager.cs`, `ProgressionManager.cs:449` |

- **What the floor marks must not do:** collide, draw from the run's generator, or cover the hero. They lie under him and are at least 16 px high.
- **Tests:** new `test_first_minutes.gd`: fresh profile shows no account window; arrows attack; arrow beats F; an old file with mode 0 becomes Hybrid once and a later choice of mode 0 stays; each floor mark goes with its key and stays gone after a reload; keys that were rebound show the new name; the question appears and "Keep it" keeps the file; Daily restarts as Daily. Extend `test_save_continue` for the bosses. Each new test is broken on purpose once.
- **Risks:** `HUD.cs` is not touched; the drawer's text already knows Hybrid [F]. Rows with a longer label may wrap: check menus at all three text sizes. Read the pitfalls note before the settings change.
- **Left out:** a tutorial level, a "how to play" page, remembering the sign-in, new art.
### Phase 2: Nothing is taken blind
**The player notices:** every item, door and exit says what it is, and hidden rules are told once, when they matter.

**Item cards before taking**
- Today only wares show a card, within 52 px. At 200 px/s and a pickup area of 32 px that would be under a quarter of a second for a free item [R]. So free items show their card within **170 px**, which is most of a second of walking. If two are in reach, only the nearest shows one.
- Content: name; kind and rarity as words ("Rare relic"); the effect in one line; "Completes X" if it does; "Replaces your Y" for a second active, trinket or Omen.
- A curse says "DARK BARGAIN" in its colour before it is taken. The text exists, it is only set invisible [F] (`ItemPedestal.cs:123-124`).
- Text 12 px (today 10), width 190 instead of 170. Below the door side of the room it opens downwards so that the wall never cuts it.
- The pickup banner stays small and closes at any key, **as the user asked**. Because the card comes first, nothing is lost. Only its text grows from 11 to 12 px.
- Files: `ItemPedestal.cs` (one card for free and sold items, also after a Rite Candle reroll), `ItemBannerCloser.cs`.

**Doors and exits**

| Where | Design | File |
|---|---|---|
| Locked shop | scales sign stays visible, padlock beside it, "1 key" underneath | `Room.cs:619-663` |
| Trapdoor on floors 1 and 2 | "FLOOR 2 OF 3" | `Trapdoor.cs:18` |
| Trapdoor from floor 3 | "GO DEEPER" / "endless, your win is safe" (needs phase 3) | same |
| Portal | "FINISH THE RUN" / "victory" | `VictoryPortal.cs:54` |

**One small hint system.** Turn the pattern of `ParryHint` into `GuideHints`: right moment, at most three times each, gone for good once the player has done it. One place on the screen, one hint at a time, 4 seconds, at least 20 seconds between two hints. The parry hint keeps its text, its settings key and first priority.

| Id | Moment | Text | Learned when |
|---|---|---|---|
| `rally` | first health lost with Rally open | Hit back quickly to regain lost health! | a hit restores health |
| `crack` | in a won room with a cracked wall and a bomb in hand | Cracked wall: a bomb opens it. [E] | a secret room is found |
| `champion` | first champion in a room | Tinted foes are tougher and drop rewards. | one is beaten |
| `active` | first active item held and charged | Use your item. Cleared rooms recharge it. [Space] | it is used |
| `break` | Break meter first at half | Fill the blue bar to stun the boss. | first Break |
| `immune` | third hit in a row on an untouchable boss | It can't be hurt now. Dodge and wait. | the state ends |
| `dash` | third health loss without ever dashing | Dashing passes through danger. [Shift] | first dash |

- `dash` is advice and appears after the damage. Nothing on Normal may need it, and the text must not say that it does.
- Moments come from events that exist: `PlayerDamaged`, `SecretRoomRevealed`, `ActiveItemUsed`, `PlayerDashed`, `EnemyKilled` [F]. A look at Rally, Break and "immune" needs a small read-only property each.
- Setting "Hints: on / off / show again". Files: new `scripts/ui/GuideHints.cs`, `ParryHint.cs`, `HudSkin.cs`, `SettingsManager.cs` (`[Hints]`), `SettingsMenu.cs`.

**Readable text:** nothing on screen in a run below 12 px at size "Normal": cards, synergy badge, exits. Menus follow only where a label is touched anyway.

- **Tests:** `test_item_cards.gd` (all 74 items fit their card at each text size; a curse is marked before taking; only the nearest shows; swap line is right); `test_guide_hints.gd` (each hint: comes at its moment, not twice in a fight, stops when learned, survives a reload, never two at once, never over map or death screen). Existing: `test_item_banner`, `test_parry_hint`, `test_shop_lock`, `test_coins_and_shops`, `test_way_down`, `test_seeded_rooms`.
- **Risks:** a card can hide a bullet. Free items lie in won rooms, except those a boss or the hero drops: **no card while the room is locked.** Hints may annoy experienced players: the profile's counters (runs, wins, secrets) mark hints as learned on the first start after the update.
- **Left out:** an encyclopaedia of all 32 unexplained rules. Door glow colours, the purse, luck and lost bullets stay untold, because they rarely change a decision.
### Phase 3: A loss teaches, a win counts
**The player notices:** the death screen says what happened and what to try, a win cannot be lost by curiosity, and the world has one clear idea.

**What killed you**
- Add `PlayerController.HurtBy(int amount, string source)` beside `TakeDamage`; it remembers the source and calls the old method. A second optional parameter would break the 88 calls in GDScript tests, which cannot use default values.
- About ten calls change [F]: touch (`BaseEnemy.cs:402`), bullets (`EnemyProjectile.cs:162`), the bomb, and the bosses' sweeps, rings and pillars. Bullets know their shooter; the name is copied when they are fired, since the shooter may be gone.
- Screen, under the title: "Struck down by a **Charger** on floor 2." For champions with their kind, for the player's own bomb "by your own bomb".

**One tip**, the first rule that fits, never the same twice in a row:

| Condition | Tip |
|---|---|
| Charger | It runs straight. Step aside, then strike while it is dazed. |
| Shooter | It raises an arm before each shot. Then move sideways. |
| Volatile champion | Orange foes burst when they die. Step back. |
| boss, blade hero, no parry in the run | Strike when it flashes gold. That stuns it. |
| Goliath / Weaver / Sovereign | the advice of its own phase banner (embers, egg sacs, white lane) |
| no dash in the run | [Shift] lets you pass through danger for a moment. |
| a key and an unopened shop | You kept a key. It opens the shop. |
| bombs left and a crack seen | Bombs open cracked walls. |
| otherwise | Hit back soon after losing health to regain it. |

**A safe win** (needs the user's yes, section 6)
- Beating the boss of floor 3 secures the win. The portal ends the run. The trapdoor goes on; a death below then shows "You won, and fell on floor 6" and counts as a victory.
- No new save field: "secured" follows from floor above 3, or from floor 3 with the boss room won. Marks, Ash and unlocks are paid **once, at the end of the run**, as today.
- Effect: deep runs gain the 2,000 points for a win. The Worker in the repo takes a victory at any depth, so this needs no deploy (`backend/src/index.js:259, 479`) [F].
- Files: `ProgressionManager.OnRunEnded`, `GameManager.EndRun`, `Game.cs:216`, `GameOverScreen.cs`.

**One idea behind the names.** The user decides it; this is only a proposal that fits what exists (coins, tab, Tithe Warden, Vow-Keeper, Ash, curses, endless floors):
> The Veil keeps what the dead still owe. Three keepers guard it. Someone you lost is behind them, and so is your debt.

It then appears in few places, all display text, no ids:
- Menu tagline: "Three keepers. One debt. Go down."
- Floor 1 banner: "Beat its keeper to go deeper", floor 2 "The second keeper weaves in the dark", floor 3 keeps naming the throne and the victory (`DifficultyScaler.cs:346-356`).
- Death and victory lines (`GameOverScreen.cs:172-177`).
- Words that belong to another world go: "shattered timelines", "Void", "Bazaar", and "Tears" in item texts, which is wrong for blade heroes and reminds of another game. Neutral words: "shots", "attacks".

**A Broker who notices.** From 12 to about 30 lines. The most fitting line wins; no line comes twice until its group is used up. He never blocks buying.
- Groups: first visit ever (3), after a death, naming the killer (6), after a beaten boss (3), hero lines (8, one each), debt on the tab (3), half a heart left (3), general (4).
- "After a death" expires after one visit. Example: "The Charger sent you back? Its debts are always paid quickly."
- Files: new `scripts/systems/BrokerLines.cs` with ids and conditions, `VeilBrokerNPC.cs`. The choice uses its own generator, never the run's.
- **Tests:** `test_loss_and_win.gd`: each source gives its name, also when the shooter is dead; every tip can be reached; portal and later death both pay the win once and only once, also after Continue; Broker lines all reachable, none above 90 characters, expired lines gone. `test_seeded_rooms` proves the seeds stay.
- **Risks:** the safe win touches achievements, Ash and score at once, so it is one commit alone. Text written by an AI may have to be declared at school (section 6).
- **Left out:** cutscenes, voices, a walkable hub, lore pages, attack names on the death screen (boss and kind of hit are enough).
### Phase 4: Point and strike
**The player notices:** the hero attacks where the mouse points. Keyboard-only play stays complete, for laptops without a mouse.
- In Hybrid the left button attacks towards the pointer and the right button dashes in the walking direction. No menu visit is needed. Order: mouse button, arrows, F.
- A slim cross replaces the arrow during a run and returns in every menu. It is light with a dark edge, because gold, red and violet have meanings.
- Clicks on HUD elements never attack, nor does a button still held from the menu. The Pyre charges while it is held, as `HandleChargeAttack` already does [F].
- The floor mark becomes "Mouse or arrows attack". The drawer cannot mention the mouse without `HUD.cs`; the pause gets a short controls block instead.
- Mouse buttons are fixed at first. Rebinding covers the keyboard as today; `ApplyKeybind` only erases key events, so mouse events survive it [F].
- **Files:** `project.godot` (events on `shoot_facing` and `dash`; F and mouse must then be told apart in code), `PlayerController.cs:1131`, new `scripts/ui/AimCursor.cs`, `SettingsMenu.cs`, `PauseMenu.cs`.

**Balance has to be measured, not guessed.** Four arrow directions hit a still small foe at 220 px from 12% of all positions, free aim from nearly all; blades gain almost nothing [M].
1. First repair the bot: aim mode as a switch, the Pyre waits for a line, an aim error of 3 and 8 degrees from the test's own seed.
2. Then the wave of eight and the three bosses, Wanderer, Pyre and Bladesmith, arrows against mouse.
3. **Stop rule:** if the Wanderer beats the Goliath in under 38 s (the alarm in `test_boss_fights.gd`) with the 8-degree error, report the numbers and ask. Do not tune heroes or bosses in this phase.
- All modes share one leaderboard, since everyone may choose. **Tests:** `test_mouse_aim.gd` (direction at all three window shapes, HUD click, menu release, charge, arrows still work); full boss suites.
- **Risks:** new input is the likeliest source of late bugs, hence its place at the end. It is not begun after 31 December.
- **Left out:** aim help, auto-attack, rebinding of mouse buttons, new balance numbers.
### Freeze from 2 January
- Full run of all suites, a new Windows build, two or three **new** people, the same questions as in phase 0, then only fixes. Result: one table with problem, seen by, change, commit, seen again?
## 4. After 4 January 2027
### Phase 5: Floor 1 has a shape
**The player notices:** the first floor starts gently, builds up and never drops him at the boss after one fight.

Today floor 1 has 2 to 4 Slimes and Flies per room, 29% of its fights have one kind only, and on 13% of floors the boss is one fight away [M]. Floor 3 then brings three new foes at once [F].

| Floor | Rooms by walking distance from the start | Foes that can appear (Normal) |
|---|---|---|
| 1 | next to the start: 2 foes; middle: 3, always both kinds; farthest fight: 3 to 4, exactly one Charger | Slime, Fly, one Charger |
| 2 | counts as today | + Charger, **Chaser** (from floor 3) |
| 3 | counts as today | + Shooter, Turret |
| 4 and deeper | unchanged | unchanged |

- The order comes from the map, never from the order in which rooms are visited, and is the same for every profile. Otherwise the same seed would give different runs.
- Floors 1 to 3: at least **two fights** between start and boss. If a map has fewer, it is drawn again from the floor's own generator, at most 20 times, then taken as it is.
- No foe within 160 px of **any** door of the room, nor inside a stone. Checking only the door used would make the room depend on the route.
- Foes per floor should stay near today's 12.0 on floor 1, so that scores stay comparable. Count this over 20,000 maps before choosing the final numbers.
- **This breaks seeds.** First add `ContentVersion` and the fingerprint test (see `gap_content_version_and_seed_breaks.md`), then release this phase together with any other seed-changing work (layouts, groups) in one go, at a UTC day change.
- **Files:** `RoomManager.cs:254-341, 1253-1277`, `Room.cs:722-756`, `DifficultyScaler.cs:233-325`, `SaveManager.cs`. **Effort:** medium.
- **Tests:** two fights on 10,000 maps; door distance; one Charger on floor 1; same seed by different routes; pinned seeds 11 and 4242; old save opens. Bots for all heroes.
- **Risks:** a Charger on floor 1 can be too much for a beginner. Its loud warning makes it the best teacher, but the watching rounds decide [G].
- **Left out:** new layouts, waves, hazards and enemies. They belong to a content plan; this phase leaves room for them.
### Phase 6: Gamepad
- Left stick walks, right stick aims and attacks. Right shoulder dashes, left shoulder uses the item, right trigger bombs, left trigger Omen, Start pauses, Back opens the map. Round dead zone 0.3.
- Aim help up to 15 degrees to each side, strength 0 to 100% in the settings, by a fixed rule: smallest angle, then nearest. No random numbers.
- Every window must work with stick or cross and confirm/back: relic details on focus, not only on hover. Hints and floor marks show the last device used.
- **Until then**, menus probably react to a pad and the run does not [R, untested]. One line, "Gamepad is not supported yet", could go into phase 1 if a test confirms it.
- **Files:** `project.godot`, `PlayerController.cs`, `SettingsManager.cs`, `SettingsMenu.cs`, all windows in `scripts/ui`. **Effort:** medium to large, mostly menus.
- **Tests:** pad events through each window and one full floor; stick bot in the benchmark. **Risk:** the user needs a pad to judge it. **Left out:** vibration, layouts for each brand.
### Phase 7: Veil's Mercy
- After the third loss without a win, the death screen offers it once, calmly: "Want more room for mistakes?" It can also be found in the settings at any time.
- Effect: **1 Ward at the start of each floor**, 2 after five losses, 3 after nine (all [G]). Less damage in percent would do nothing, because most hits are 1 point and are rounded [M].
- Boss patterns, foes and seeds stay the same, so what is learned stays true. Unlocks and Ash count. The run is not ranked, said in the offer, handled like a Trial (`Game.cs:255-259`).
- Off in the Daily Rite and in Trials. The run stores whether it was on. The Tithe Warden pays with coins first, the Vow-Keeper already lives on Wards: test both, cap at 4 as today.
- **Files:** `SettingsManager.cs`, `PlayerController.cs`, `SaveManager.cs`, `GameOverScreen.cs`, `Game.cs`. **Effort:** small to medium. **Left out:** hidden help, game speed, easier foes.
### Phase 8: Endings and names
- First win with each hero: one still picture from existing sprites and up to 50 words, closes with any key. Seen again in the Reliquary. Eight endings, about 400 words.
- With four heroes' endings seen, one shared page answers one real question about the Veil. Variety is the gate, not a harder difficulty.
- Codex: one story line of at most 15 words under the effect, and a page for 6 foes and 3 bosses after the first kill. Boss subtitles change after the first meeting and kill. Codex pages stay local, since the server only knows five kinds of codex ids [F].
- **Files:** new `scripts/systems/EndingCatalog.cs`, `GameOverScreen.cs`, `ReliquaryModal.cs`, `ProgressionManager.cs`. **Tests:** every id has a text, lengths, once per hero, local ids are not sent.
- **Effort:** medium. **Risk:** 1,500 words by one hand sound alike; write them in small groups and cut. **Left out:** voices, choices, a hidden ending behind Nightmare.
### Phase 9: A second language, only if wanted
Bulgarian would need all literals in C# and scenes. The UI font has Cyrillic, the gothic title font does not [F]. **Effort:** large. Start with menus, hints, cards and the death screen.
## 5. What this plan costs, and what speaks against it
- **It does not cure sameness.** The commonest complaint about small roguelites is repetition, and here the last new foe arrives on floor 3. Someone in the tenth hour gains little from this plan. It should come first, because without it few reach that hour, but a content plan has to follow, best in the same release as phase 5.
- **Too many words** is the real danger. If the second watching round shows that hints are ignored, remove hints instead of making them larger.
- If only three things are done: Hybrid with keys on the floor, item cards before taking, cause of death with a tip.
## 6. What must be asked of the user
**Before phase 1**
1. Can you find one or two people now and three others around 2 January who have never seen the game?
2. May existing settings files move once from "F only" to Hybrid? It also affects your own file.
3. Are plain button names fine, with the gothic tone kept in the headings?

**Before phase 3**
4. What is the Veil, and why do the heroes go down? Accept, change or replace the proposal. Nobody else should decide this.
5. Does beating the third boss secure the win? It gives deep runs 2,000 more points.
6. What does your school want declared about AI-written game text, and do you want to write the final wording yourself?
7. Should the game ever have a second language? The answer decides how strictly new text is kept in one place.

**Before phases 4 to 7**
8. If mouse aim makes ranged heroes clearly faster, should they become weaker, or may they be faster?
9. Do you have a gamepad to test with?
10. When is the hand-in? If it is early, phase 5 and everything after it should wait for your priority.

**Not needed from the user:** no art packs, no deploy, no account, no change to `HUD.cs`.
## 7. Not certain
- No person has played for this plan. Distances, delays, limits and all targets marked [G] are starting values.
- 14 of 43 achievements need a win [F]; the safe win may bring them sooner. Whether a pad moves the menus today, and which Worker is live, were not checked.

Sources: the notes in this folder, mainly `own_first_hour_and_ui`, `own_enemies_rooms_floors`, `own_meta_modes_online`, `first_hour_and_ux`, `story_and_world`, `playtest_and_proof`, `run_structure` and both `gap_*` files. No web search was made for this plan.
