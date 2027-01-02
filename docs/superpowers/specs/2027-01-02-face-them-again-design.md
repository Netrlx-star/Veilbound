# Release 10: face them again

**Status:** proposed on 2 January 2027, waits for the user's yes. Base: `1c48d00`. Chosen from three worked-out directions and a critic, compared against the code.
Numbers marked (code) are in the game today. All others are guesses until they are measured.

**In one sentence:** from the menu you can fight any boss you have reached again at once, in either face, with any hero you own, and nothing you do there touches your run or your progress.

**Why:**
- The two other faces of release 9 have a stop rule: meet each three times, then keep it or drop it. In a run that takes luck and a whole floor or two each time. Here a try takes one to two minutes.
- The three Paths of release 7 can't be tried at all yet: each opens with a win of its own hero, and the only win on this profile is the Mummer's. Here they can, because nothing counts.
- Boss fights are what the user likes most, and Normal is easy for them. The same boss on Hard is one button away.

**What it doesn't do:** Grave Guard, strange rooms and the dark stair still need real runs. And it doesn't make Normal harder.
**Not wanted:** anything earned here (ash, achievements, marks, ranks), a change to runs, a new boss.

## 1. A fight that leaves no trace
- **Five fights:** the Veil Goliath and the Quenched Goliath (floor 1), the Shadow Weaver and the Moulted Weaver (floor 2), the Veil Sovereign (floor 3). Each has the health, speed and attacks it has on that floor in a run.
- **The hero** stands in the boss's room, at a door. The boss comes only when the screen has finished fading in, so its entrance can be seen and nobody is touched before it. The hero has the plain starting kit and full health: no vestment, no burdens, no relics. The Mummer gets the kit he always starts with.
  A plain kit means the later bosses take longer than in a run: on 22 December bots needed about 20 to 50 s with a blade, and the Wanderer up to 110 s for the Sovereign. It is the same for everybody, so times can be compared.
- **Difficulty:** Normal, Hard, Nightmare, with the same locks as in the menu.
- **The saved run waits untouched.** Nothing is written to run history, score, counters, codex, achievements, marks, Soul Ash, the boards or the cloud.
  What a waiting run has earned so far stays on its end page. Hints don't appear in a fight, so none is used up.
- The doors stay shut, also after the win. No coins, hearts, relic, trapdoor or portal, and no "Chapter I" banner.
- Each fight shuffles the attacks anew. **The Mummer keeps his roll** in every fight, also against the other face and on Hard, until you press NEW ROLL in the window or close the game. Otherwise he would compare two faces with two different weapons. The price: the attacks of a boss then come in the same order too.

## 2. The window and the short end page
**Menu:** a button BOSSES in the row of Credits, which has that row to itself today. The column doesn't grow.

```text
                     FACE THEM AGAIN
   Your saved run waits. Nothing here brings ash, achievements or ranks.
        ◂  THE BLADESMITH  ▸        ◂  HARD  ▸        ◂  ANVIL  ▸

   The Veil Goliath        floor 1     0:21 · 1 hit          [ FIGHT ]
   The Quenched Goliath    floor 1     not beaten yet        [ FIGHT ]
   The Shadow Weaver       floor 2     0:30 · unhurt         [ FIGHT ]
   The Moulted Weaver      floor 2     not beaten yet        [ FIGHT ]
   The Veil Sovereign      floor 3     Reach floor 3 first.
                          ▸ RETURN
```

- Hero and difficulty are the menu's own choice; changing them here changes them there. Locked ones are skipped, and if the menu stands on a locked hero, the window opens on the next one that is open.
- **A boss is open, in both faces, once its floor has been reached.** So nobody waits for the right seed. The price: whoever looks here first isn't surprised in a run. Before the very first run all rows say "Play a run first". On the demo profile all five are open.
- **After a win,** once the boss has fallen apart: "THE QUENCHED GOLIATH FELL", time and hits, and whether they are new bests. **After a death:** who did it with the known tip, and "18% was left of it".
- Buttons: AGAIN (has the focus, so Enter is enough), ON HARD or ON NIGHTMARE if that is open, OTHER BOSS (menu, window open), MENU. For the Mummer the page also names the kit, and the window has NEW ROLL where others have their Path.
- "Restart" in the pause menu starts the same fight again without a question; "Main menu" leads back to the window. Whoever presses it while the screen fades gets it once the fade is over.

## 3. Paths to try, and your best
- **Paths:** a hero who has one shows a third choice, Normal or the Path, open here **without the win**. For runs the rule stays as approved: win once with that hero. The choice here doesn't change the one in the Reliquary; it starts at Normal and is kept for each hero until the game closes. The demo profile has no Paths, as today.
- **Best time and fewest hits** for each fight, hero, Path and difficulty. They are kept apart and may come from two fights. Only wins set them, at the blow that kills the boss: whoever leaves while it falls apart keeps the record.
  - Time runs from the end of the boss's entrance (2.4 s, code) to its death, without pauses.
  - Every blow counts as one hit, also one that a Ward or coins paid for. So it is fair for the Vow-Keeper and the Tithe Warden.
- They stay on this PC, per profile. A guest who later signs in doesn't take them along, and they aren't in the cloud. The demo profile keeps none.

## 4. What I left out
- **All three in a row.** Health, relics and ways down between them: a second topic. First see whether single fights are played.
- **Wins, tries and "beaten with 3 of 8 heroes".** Time and hits are enough to want another go.
- **A fourth show station.** On the demo profile (Ctrl+Shift+D) the window has every boss in every face. `Showcase.bat` stays as it is, because a fight here can be lost and has no way back for a visitor who walks off.
- **Going deeper** (a burden at each stair from floor 3 on, the Uncrowned Sovereign on floor 6). The best sketch of the three, but all of it lies behind a win on floor 3, and release 9 put the third face off until the first two have been played. If you like them, he is the first candidate for release 11, and this window makes him reachable in one click.
- **Two more Paths** (Mummer, Stormcantor). The rule was: only if the first three are liked. Nobody has played them yet; this release makes that possible.
- **A station with the strange rooms:** still wanted before the defence, still a step of its own.

## 5. How it is built
Considered:
1. **A mode of its own beside Trial and station** (chosen): `GameManager.ActiveDuel`, and the few places that save or count ask for it. What is fought is the real boss room.
2. A show station on the player's profile. Stations need the demo profile, can't be lost, and begin one room early with open doors: whoever walks off collects relics first and then sets a "plain" record.
3. A Trial. `StartNewRun` deletes the saved run and stores it as given up (code), Trials bring ash, and each fight would be a line in the Chronicle.
4. Playing on a copy of the profile that is thrown away. Fewer places to touch, but an answer from the cloud that arrives during a fight would be thrown away too.

- New: `BossDuel.cs` (the five fights with permanent ids, records), `BossesModal.cs`, `DuelResult.cs`. Changed: `GameManager`, `SaveManager`, `ProgressionManager`, `RunHistory`, `BossForms`, `RoomManager`, `MusicDirector`, `PlayLog`, `GuideHints`, `ParryHint`, `Game`, `PauseMenu`, `MainMenu`.
- **The saved run:** `StartNewRun` loads, deletes and gives up the save in its first lines, before it knows what kind of run begins. The fight must be set before that, and `SaveManager` neither writes, reads nor deletes while it is. It ends when the menu is built, before the menu looks for a save, and at each start of anything else.
- **Progress** is blocked where the game's events are counted, not in `Add` and `SetMax`: the cloud, buying and owed ash use those too and must go on working. The poll for most coins held is one of these places. The start of a fight doesn't clear what the waiting run has earned (`RunEarned`, `RunAshEarned`, `PathOpened`), as the start of a run does.
- **The end** goes past the normal end of a run, so that no page shows ash that was never paid and no "Again, on Hard" starts a real run. A fight has its own signal, won or lost. Music plays its victory or its quiet end by it; the Play Log writes "boss fight" with its own last line and doesn't count it as another run. After it `IsRunActive` is false, but saving and counting stay blocked until the menu is built.
- **A fight is never a won run.** `BossBeaten` marks the run as won on floor 3, and Restart then ends and counts it (code): pressed while the Sovereign falls apart, that would bring a real win. So `BossBeaten` does nothing in a fight, and Restart asks for the fight first.
- **Starting, again and leaving** go through one function that keeps the wish while the screen fades, as `Showcase.Do` does. Today the fader drops such a wish, but the run has already changed. The old room stands still meanwhile, and its boss can't end the new fight.
- **The face** comes from the fight before `BossForms` asks seed and demo profile. The seed is always set, or the demo profile would use its fixed one.
- **Records** are `pref_` values: they may go down and are never sent (code). No new table, no change to the database version.
- No seed changes, dungeon version stays 5, no server, no new art or sound.
- Order, each its own commit: the fight without a trace, window and end page, Paths and bests. After the second it is already a whole release.

## 6. Tests and limits
- **No trace, written first.** With a saved run on disk: a fight won, lost, restarted, left from the pause menu, and the window closed in the middle. Also Restart while the Sovereign falls apart, signed in on the local Worker. Save, its copy and `settings.cfg` are the same byte for byte; counters, codex, marks, ash, achievements, run history and scores are the same, in memory and in the database.
  Each block is taken out once and the test must fail. So the test needs a state in which the block matters: the Sovereign by code on a profile that has only seen floor 1, the Tithe Warden (15 coins at the start) without a coin record, a run that has earned something and waits. A block that nothing can reach isn't built.
- **The opposite:** a normal run right after a fight is saved, counted and ranked. Continue after a fight gives the old run. A cloud answer that arrives during a fight (local Worker) is kept, owed ash too. The slow test server learns to hold back that answer, and the test checks that the fight is on when it arrives.
- Each of the five on each difficulty: name, face, floor, health and attack tier as in a run. Plain kit, no vestment, no burden, doors shut before and after.
- Hero at a door; no blow in the 2.4 s of the entrance for a hero who stands still; the boss appears only after the fade. Nothing lies in the room after a win.
- Hero and boss fall at the same moment: no win, one end page. Restart while the screen fades: one new fight.
- The Mummer has the same kit against both faces and on Hard, and another after NEW ROLL. A Path chosen here is still chosen after OTHER BOSS.
- Records: first win, slower win, faster win with more hits, loss, leaving, leaving while the boss falls apart; entrance and pause don't count; a Ward counts as a hit; own rows for Path and difficulty; the demo profile keeps none.
- A Path tried here is still locked in the Reliquary and in a run.
- The window on a fresh profile, on one with a single Mummer win, and on the demo profile; by keyboard alone; normal and large text at 1280 x 720, by screenshot. `Showcase.bat` shows only its stations.
- The known boss fights, the dungeon's fingerprint and all older suites stay as they are.
- **Measured, not judged:** bots against all five on Hard, 5 fights for each hero. Until now there are single fights against the other faces only on Normal, and this window invites people to Hard.
- **Stop rule, the user's:** if you don't open the window again by yourself after ten fights, the button goes.
- After three fights against each new face, tell me keep, change or drop. That closes the open question of release 9.
