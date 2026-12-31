# Release 9: another face

**Status:** proposed on 31 December 2026, waits for the user's yes. Base: `e290124`. The merged plan ended with release 8; this comes from its list "Maybe later"
(`reports/Veilbound depth and challenge.md`) and from three worked-out directions and a critic, compared against the code.
Numbers marked (code) are in the game today. All others are guesses until they are measured.

**Why:** rooms, foes, events, relics and heroes now differ from run to run. The three bosses don't: the same 25 moves, on the same floors, from the first run on. They are the biggest moments
of a run and what the user likes most. And a run that beat the last boss can still be lost: only the portal counts as a win (`VictoryPortal.cs`), so whoever goes deeper and dies gets no win, no mark, no Hard and no Path.
**Not wanted:** bosses with more health, a harder Normal, a new boss from nothing, changes to today's three fights.

## 1. The win is yours
- When the boss of floor 3 dies and the hero is alive, the run is won. That is noted in the run, and the run is saved at once (new: today it is saved only at a door and on leaving).
- **Everything is still counted once, when the run ends:** win, mark, unlocks, Soul Ash, score. Only the question "was it won?" gets a new answer. So a crash can't count a win twice. At worst, if the program is killed while it saves, the boss stands again.
- The portal says "go home", the trapdoor "go deeper, your win stays".
- After a later death the end page keeps the colours, sound, killer and tip of a death, with the line "Won, fell on floor 5", and offers the harder mode like a win. The Chronicle keeps the killer and lists it under Won.
- "Restart" in a won run shows the end page first ("Won, left on floor 5"). Whoever starts a new run from the menu while a won one is saved gets win, mark, unlocks and Soul Ash; the question before it says that the score is only sent
  if they continue and finish.
- The score gets its 2,000 points for a win at any depth. The server's code already takes that, so no deploy is needed.
- A saved run from before that has beaten boss 3 counts as won. A station counts no win, as today.

## 2. A Path says that it is open
After the first win with the Wanderer, the Bladesmith or the Sundered the end page shows a card before all others: "A Path is open: Anvil. Choose it in the Reliquary." Without an end page it is a message in the menu. Today nothing in the game says so.

## 3. Bosses with another face
**In every run exactly one of the first two bosses comes in its other form.** The seed decides which, half and half, so the same seed still gives the same run. On floors 4 to 6 it is the other one; from floor 7 on each group of three floors is dealt anew.
- A form keeps the boss's health, floor, body and most moves. It has its own name, colours, subtitle and **one changed rule**.
- For achievements and records it is still the same boss.
- The Daily Rite has it, for everybody the same. Trials, stations and the demo profile keep the known bosses, like the strange rooms.

### The Moulted Weaver (floor 2)
**When she vanishes, her empty skin stays behind and repeats her attack.** "What she sheds still hunts."
- Veil Step as today: she fades for 0.5 s, is gone for 0.25 s, warns for 0.45 s and fires 5 tears, 7 from phase 2 (code). Then, while she stands still and holds its thread, the skin warns for 0.6 s, with its aim locked for the last 0.25 s,
  and fires 3 tears (5 from phase 2) from where she was.
- Until its warning begins the skin is only a shadow: blows and tears go through it. In those 0.6 s one slash, one explosion or one tear breaks it. Then its attack doesn't come, and her Break meter gets 35 of 100, as much as for a parry.
- So there is a choice each time: wait beside the skin and break it, or go after her while she stands still and dodge from two sides. Without the wait a blade hero would cut it by accident with the swing meant for her.
- The step is her first move in every phase, and there is more of it. Otherwise a blade hero, whose fight lasts under half a minute, would hardly see the rule.

| Cards | Veil Step | Webs | Spiral | Eggs | Threads | Crown |
|---|---|---|---|---|---|---|
| Phase 1 (today 2, 2, 2) | 3 | 1 | 2 | | | |
| Phase 2 (today 2, 1, 1, 2, 2) | 3 | 1 | 1 | 1 | 2 | |
| Phase 3 (today 1, 1, 1, 1, 1, 2) | 2 | 1 | 1 | 1 | 1 | 2 |

- She is as pale as bone. The skin is her own body at half brightness and lights up when its warning begins.

### The Quenched Goliath (floor 1)
**His fire is out. Where he lands, stones rise, and he uses them.** "Its furnace is out. The stone still obeys."
- **Landing:** no ring of embers. Two stones (radius 22 px) rise about 90 px from him after a mark of 0.5 s. They do no damage. When the mark appears it is at least 60 px from the hero and 90 px from other stones; where two don't fit, one rises, or none.
  At most 4 stand, for 10 s each. Leap, shockwave and opening stay (code); the shockwave rolls through stones. His entrance and the start of phase 2 raise two as well.
- **Slab Heave** replaces Ember Retch and is his first move. He tears up the nearest stone within 120 px **that doesn't stand between him and the hero**, or one from the floor, and throws it down a marked lane that starts at him: 48 px wide, warning 0.7 s,
  aim locked for the last 0.4 s, 420 px/s, half a heart. In phase 2 he throws twice (0.7 and 0.55 s). A slab is grey with a white edge and too heavy to be cut or thrown back.
- **The stones are cover for both.** They stop his slabs and shards, and your shots. A slab that hits a stone breaks it.
- **His next landing shatters the stones within 110 px**, at most two of them, into 6 violet shards each (160 px/s) that can be popped, for 2 Break each. Those stones glow during the 0.85 s of his flight. So a hiding place is good until he jumps at it.
- One slash, one bomb or 3 tears break a stone and give 10 Break. In phase 1 heroes who shoot have hardly any other way to fill that meter.
- He walks through his stones and crushes them, without shards or Break. So he never gets stuck.
- Knuckle Sweep and Cinder Rain stay, the latter in grey. Cards in phase 2: Twin Leap 2, Cinder Rain 1, Slab Heave 2, Knuckle Sweep 2 (today 1, 2, 2 for the retch, 2), or he would hardly raise a stone there.
- Phase 2 says "THE STONE WAKES · Stones stop his slabs, not his leap". Cracks and eyes are ash white instead of orange, stone blue-grey, no embers.

## 4. What I left out
- **The third form.** The Uncrowned Sovereign is sketched: his crown hangs in the room, and the rings start there. But he ends the run, is a station of the demonstration, and is the most carefully measured fight. After the first two have been played.
- **A ninth hero (Time).** Heroes repeat least: 8 and 3 Paths. The Daily picks its hero by the number of heroes and the server refuses unknown ones, so it needs a deploy, and a hero can never be taken out again. The best idea from it is cheaper as a Path for the Stormcantor: ride back along your own trail while your last shots strike again. Decide after playing the two Time trials.
- **The story.** It waits for the user's answer to what the Veil is. With the stopped hour a clock in the menu could move by one minute for each hero who has won.
- **The Thread Binder.** The Weaver's threads hurt; this foe would teach people to walk into threads. **New relics:** every item of every seed would change, and relics repeat least.
- **A burden on each floor from 4 on, records for each boss fight, a station with the strange rooms:** good and small, but each is its own step. The station should come before the defence.

## 5. How it is built
Considered:
1. **The same class and scene with the name of a form** (chosen). The three boss classes, their random streams and their ids stay, and today's fights with them.
2. A class of its own for each form. The random streams are keyed by class name, and a scene, a rig and a catalogue entry would be copied each time.
3. Forms from floor 4 on, or as a burden. Nearly every run ends on floor 3, so hardly anybody would meet one.

- `BossForms.cs` deals the form from seed and floor, a pure function like `GuestRooms.KindOn`, so nothing new has to be saved. `RoomManager.SpawnBoss` sets it before the boss enters the room.
- `Build(tier, form)` gives the changed moves. `BossCatalog` gets a line for each form with its floor, so `BossAudit` checks them at all three tiers and `docs/balance.md` lists them. The skin's warning and shots are steps of Veil Step, so the audit sees
  them, Freeze slows them and a Break ends them; only their starting point is another. Stones, shards and slabs are steps of their own, which the audit can't look into: they get tests.
- A second name for the screen only (splash, bar, pause menu, cause of death); events and achievements keep the old one. Slab, shard and skin get their own line and tip on the end page, and the shockwave takes the form's name and colours.
- A form has its own random stream. The first move of a phase is moved to the front of the shuffled cards, without another draw, and a form forgets its last move at a phase change, or that card would be skipped. The known bosses keep their rule.
- New: `WeaverHusk.cs` and `StoneBlock.cs` (solid for hero and shots, not for him, with an area that blades and bombs find like a web). A stone becomes solid only once nobody stands in it.
- Skin, stones and slabs go at a Break, a phase change, the boss's death and on leaving. They fade without pieces, because the frame in which the Goliath dies is already at the limit.
- No new art. New colours of drawn parts are prepared at launch with the other pictures. Two new warning sounds and one for breaking, made in code.
- `GameManager.RunWon` and one optional field in the save. No change to the databases or the server. Counting at the blow was considered and dropped: profile and run are saved in two places, and unlocks would arrive in the middle of a run.
- Order, each with its own commit: the win, the card, forms with the Weaver, the Goliath. If the Goliath fails his limits, the Weaver alone is a whole release and comes in half of the runs.
- **Dungeon version 5**, because the same seed has another boss. Rooms, foes, items and drops stay as they are. Older saves finish with the bosses they had.

## 6. Tests and limits
- **Today's fights don't move:** the shuffled moves of the three known bosses are the same before and after, and so is the dungeon's fingerprint without the line for forms.
- 3,000 seeds: exactly one form on floors 1 to 3, each 47 to 53%; the other one on 4 to 6; none in a Trial, a station, the demo profile or an older save.
- **The win:** boss 3, then portal, death on floor 4, restart, continue, new run from the menu, program closed, program killed right after the blow. Each time exactly one win, one mark, one line, once the run has ended. A hero who dies in the same moment as the boss
  hasn't won. A run accepted by the local Worker has the same score as in the game.
- Skin: nothing breaks it before its warning; broken in time, no tears; otherwise 3 or 5. Stones: 500 landings, also in corners: never a mark too close to the hero, never more than 4, always a way out on foot, at most 12 shards. A slab never takes the stone
  that stands between.
- The slowest hero (160 px/s, the Mummer's worst roll) isn't hit by a slab if he starts to walk when the aim locks, in the open and in a corner.
- **All eight heroes, form against known boss, in the same build:** Normal, 10 seeds each, with and without the dash. The bots bring in the boss themselves, so they take the form from the same function and print which one they met. They first learn what a skin is
  and that stones stop feet and shots.
  - The median fight of each hero lasts 0.8 to 1.25 times as long.
  - Damage and survival are judged for all heroes together, 80 fights against 80: on average at most half a heart more, and at most 8 more deaths. One hero alone has too few fights; whoever stands out is measured again with 30 seeds.
- **24 whole runs each** with Wanderer, Bladesmith, Vow-Keeper and Tithe Warden on Normal: nobody wins 5 fewer, and all four together at most 8 of 96 fewer. Hard is measured, not judged.
- No frame over 33 ms when a form appears, when stones shatter, and when it dies.
- If a limit is missed, the numbers change, not the limit. Two rounds; after that the form moves to floor 4 and deeper, or goes out.
- Each check is seen failing once.
- **Stop rule, the user's:** if you have met a form three times and can't say what was different, or don't like it, it goes out.
