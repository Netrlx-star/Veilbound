# Release 11: the Uncrowned Sovereign

**Status:** proposed on 2 January 2027, waits for the user's yes. Base: `9862376`. Chosen from three worked-out directions and a critic, compared against the code; two readers then checked this text, and their corrections are in it.
Numbers marked (code) are in the game today, (worked out) come from a small calculation made for this design. All others are guesses until they are measured.

**In one sentence:** the last boss gets another face, whose crown hangs somewhere else in the room and attacks from there, and who can be led into it; you meet him in BOSSES, and whoever falls to a boss in a run can face it alone at once.

**Why:**
- The user likes boss fights most. Goliath and Weaver have a second face, the Sovereign has none.
- **His fight is the longest and one of the mildest.** With the plain kit the Wanderer needs 109 s for him on Normal and 141 s on Hard. On Hard the bots lost 0.2 to 0.7 hearts to him, and 0.8 to 1.5 to the Goliath. A new face should be more dangerous, and shorter for those who understand it.
- BOSSES is a button in the Credits row that is easy to miss. The moment after losing to a boss is when it makes sense.

**What it doesn't do:** Normal doesn't get harder, and runs stay as they are. He isn't in them yet (see 4).
**Not wanted:** a seed change, anything earned in BOSSES, a word about what the Veil is.

## 1. The Uncrowned Sovereign
Body, wings, blades, health (480 before scaling, code), guard and the four phases are the known ones. He has no crown on his head. It hangs over the floor: five dull gold shards turning around nothing.

**The rule of the fight: he and his crown are two places.**

- **The crown shoots, he walks on.** His rings come from the crown. The known Sovereign stands still for them; this one walks towards you until the last ring is out, and stops at 130 px as between attacks (code).
- **Lead him into it.** If one of his charges meets the crown, the crown stops him. For 2.5 s he takes **double damage**, the Break meter gains 35 (as much as a parry, code), and the ring that normally ends a charge doesn't come.
  - The marked lane shows it beforehand: while it meets the crown, it ends there and the crown lights up. Once the aim is locked, what you see is what happens.
  - The crown then falls dark and is spent until his next crown attack hangs it up anew. A phase change hangs it up anew too. So it works once each time.
  - It counts if the crown lies 90 to 493 px along his path (the length of a charge, code) and within 44 px of it. It always hangs at least 70 px inside the walls, so a wall never stops him first.
  - Double damage, because less would be decoration: at the 1.25 times of today's openings the Wanderer would save about 2% of the fight, now about 7 to 14% if he catches half to three quarters of the charges (worked out). A wall still Exposes him for 1.3 s, a miss for 0.7 s (code). In Triple Verdict the crown ends the whole row.
- **Everybody can do it.** It needs feet, not a weapon. Today heroes who shoot can hardly fill his Break meter in phase 1: they have no parry, and his tears there can't be popped (code).
- The crown never hurts by touch, stops no shots and can't be hit.

| Move | What happens | After it |
|---|---|---|
| Crown Rings | The crown flies 0.5 s to its place, which is marked from the first moment. Warning 0.6 s. Two rings of 32 tears, 150 px/s, 0.6 s apart. The gap is 3 tears and moves by 2. | 0.8 s |
| Crown Rings, from phase 2 | The same with three rings. Four tears of each can be popped. | 0.8 s |
| Crown Line, from phase 2 | The crown flies 0.4 s, so that you stand on the line through him and it: behind you, or between you, or beyond him, wherever there is room. The line is drawn at once from wall to wall, 48 px wide, and doesn't follow you. 0.7 s after the flight it strikes once, for half a heart. He stands still for it. | 0.6 s |
| Sweep, Charge, Lances, Verdict Wall, Triple Verdict, Last Rite | as today | as today, or the crown |

| Phase | Cards | First |
|---|---|---|
| 1, from 100% | Crown Rings 2, Charge 2, Sweep 2 | Crown Rings |
| 2, from 70% | Crown Line 2, Crown Rings 1, Charge 2, double Sweep 2, Lances 1 | Crown Line (Crown Rings if there is no room) |
| 3, from 40% | Triple Verdict 2, Crown Line 1, Crown Rings 1, Verdict Wall 1, double Sweep 1, Lances 1 | Triple Verdict |
| 4, from 10% | He takes the crown back and kneels: Last Rite | |

- Phase 2 says "THE CROWN TURNS ON YOU · Don't stand in line with them both", phase 3 "HE FOLLOWS HIS CROWN · Lead him into it". It is the same line: you step off it when it glows, and back onto it when he charges.
- **Where the crown hangs for rings:** 170 to 230 px from you, 120 to 420 px from him, at least 70 px inside the walls. If no such place exists, only the distance to you counts, so the card can always be played. Before his first attack it hangs dark where he came in.
- He is paler than the known one, recoloured in code like the Quenched Goliath, and two of the five shards go missing after phase 1, as today (code). When he falls, the shards break off where they are: on his head, because Last Rite is always last.
- On the screen he has his own name, subtitle and tips. For achievements and events he stays the Veil Sovereign, as the other faces do.

**Is it fair?** (worked out, for the slowest hero there is: a Mummer with his worst roll, 160 px/s, who reacts after 0.3 s and never dashes)
- Rings: a way out from all 3,193 starts tried, half of them in corners, with two and three rings and up to the fastest tears in the game (1.74 times). Whoever stands still is hit in 99 of 100.
  This was for a Sovereign who stands. That he walks meanwhile is tested in the game. The place is marked for 1.1 s: whoever stands in the middle of it when the rings start is hit.
- Line: from 36,785 places it takes at most 0.64 s to get out, reaction included. You have 1.1 s. So it is a mild attack; its job is to move you and the crown.
- Leading him in: after the rings a good spot is at most one second away in 99% of the places for a blade hero and in 81% for one who shoots, after the line in 82% and 95%, and never more than two.
  By chance it happens in 3 to 9% of the places, but in 39% after the line for heroes who shoot, because the crown then often hangs between you. That is wanted: so the game shows the rule by itself.
- In 5 to 11% of the places there is no room for the line. Then that card waits, as others do today.

## 2. In BOSSES
- A sixth row, "The Uncrowned Sovereign · floor 3", open once floor 3 was reached, like the known one. On this profile he is open from the first start. On the demo profile too, so the supervisor can see him.
- He has the strength of floor 3. Best time and fewest hits as for the others.

## 3. Face it alone
When a boss kills you in a run, the end page has a second button beside PLAY AGAIN:

```text
        [  ▸ PLAY AGAIN  ]   [  ▸ FACE IT ALONE  ]
        [  LEADERBOARD   ]   [  MAIN MENU        ]
```

- It starts the single fight against exactly this boss, in this face, with the same hero, Path and difficulty, the plain kit and no burdens. The Mummer keeps his weapon and his numbers; his first relics may be others, because in a run the rooms of floor 1 have already taken theirs from the pool (code).
- PLAY AGAIN keeps the focus: whoever only presses Enter notices nothing new.
- It is there if the boss of floor 1, 2 or 3 was still standing when the page opens, also if its brood or a tear killed you. In a normal run, one with a chosen seed and the Daily Rite. Not in Trials, show stations and the demo profile, and not below floor 3.
- The place is free: today it holds "Again, on Hard", and only after a won run. So nothing on the page moves.
- The run is over and stored by then, so nothing can be lost.

## 4. What I left out
- **Him in runs.** If you like him after three fights, he can stand on floor 3 in half of all seeds. That needs dungeon version 6, and the whole runs measured again, because a first win could then be against him. Release 9 put him off until the first two faces have been played. In BOSSES he takes nothing away from that.
- **Floors 4 to 6 as a second act, with a burden at each stair.** Worked out in full, and measured for this design. Bots played six floors, sidestepping and taking only some of the relics, 12 seeds for each of 8 heroes, 96 runs each:

  | | Normal | Hard |
  |---|---|---|
  | Runs without a death on floors 1 to 3 | 95 | 85 |
  | Runs without a death on floors 1 to 6 | 85 | 46 |
  | Half hearts lost in the rooms of floor 3, 4, 5, 6 | 2.3, 3.7, 3.8, 2.8 | 6.4, 10.7, 12.1, 9.9 |
  | Boss of floor 3, and the same one on floor 6 | 63 s, 61 s | 81 s, 80 s |

  So on Normal the way down hardly gets harder, and on Hard it costs enough without burdens: of 85 bots that got past floor 3, 39 fell below it, most of them in the rooms of floor 4. Floors 4 to 6 have no room, foe or look of their own (code), and nothing shows that the user has ever been there. One idea from it is worth keeping: **the Toll**, a burden that takes one relic from you. It is the only one that answers "the relics stack up".
- **All three bosses in a row.** The same bosses in the same order. First see whether single fights are played. With the sixth row it would be the first candidate after this.
- **"Take it back":** whatever killed you keeps a relic and waits in your next run. A good reason to start again, but a strong relic would pass from run to run in ranked play, and the same seed would no longer give the same run.
- **The crown as a target, or as a wall for shots.** One new rule is enough to read.

## 5. How it is built
Considered:
1. **A form of the same class** (chosen), like the other two faces: `BossForms.Uncrowned`, `VeilSovereignBoss.Build(tier, bodyRadius, form)`. Forms have their own random stream already (code), so the known fight doesn't move.
2. A class of its own. Sweeps, lances, wall, charges and rite would be copied.
3. The crown as a foe of its own in the room. Then the blow that kills it, its health bar and the end of the room would all need an exception.

- New: `HangingCrown.cs`, picture and place only. It moves with the attack's own clock, so Freeze slows it. Changed: `VeilSovereignBoss`, `SovereignPuppet` (no crown until the rite), `AttackRunner`, `BossForms`, `BossDuels`, `BossCatalog`, `RoomManager.GetBossNameForFloor`, `HurtCause`, `AssetGenerator`, `GameOverScreen` and its scene.
- **A caught charge isn't cancelled.** Cancelling an attack from inside its own step crashes (code: `SpineBoss.EnemyPhysicsProcess` reads `_runner.Done` right after the step). Instead `AttackRunner` learns to skip its remaining steps, and the charge goes straight into its opening. `OverrideExposed` already sets how long that lasts.
  The 35 Break would crash in the same way if they fill the meter, because a Break cancels the attack. So the step only notes them, and `LateTick` gives them after it.
- **One function** decides what the lane shows, whether the crown lights up and whether he is caught. So the picture can't promise something else than what happens.
- **His gold crown is painted into the body picture** (`AssetGenerator.BuildVeilSovereignSprite`), also in the one for the afterimages. Both are drawn without it for him, and the body gets it back at Last Rite. All of them are prepared when the game starts.
- **Crown Line has its own warning.** The shared one aims at the hero anew and is drawn forward only (code). The line is worked out when the card starts and drawn as a normal floor marking, so that the test bots see it too.
- **Where attacks start** (`AttackFrom`) is the crown only for the two crown moves. The ring after a charge and Last Rite stay with his body.
- The crown's place for rings uses its own random numbers, after those for the gap. Otherwise place and gap would depend on each other. The line uses none.
- The startup audit sees the rings and all warnings. It can't see that the rings start 170 px away, nor the line and the trap: they get tests.
- FACE IT ALONE goes through one new method of `BossDuels` that sets Path and seed and then starts the fight. The button is a new one in the scene; "Again, on Hard" keeps its own.
- No seed changes, dungeon version stays 5, no new database version, no server, no new art or sound files.
- Order, each its own commit:
  1. The fight with Crown Rings and the trap, in BOSSES. Until the line is there, Crown Rings take its cards, and the banner of phase 2 says "HE WALKS, IT SHOOTS · Lead him into his crown".
  2. Crown Line.
  3. FACE IT ALONE.
  4. Measurements and docs.

  After the first it is already a whole release.

## 6. Tests and limits
- The audit finds nothing at all three tiers. The three known bosses shuffle as before, and so does the dungeon's fingerprint.
- The crown's place, 3,000 cases with corners: the distances above, never nearer than 70 px to a wall.
- **Without the dash, 160 px/s:** rings with him walking, and the line, from the worst places in the open and in corners.
- **Two things at once:** a charge that begins while the last ring is still in the air. There is always a way out on foot.
- **The trap:** at 44 px and not at 60; not when he starts nearer than 90 px; in each of the three charges of Triple Verdict; under Freeze; in the tick of a phase change, a Break and his death; **with the Break meter at 65 and at 99**; once until the crown hangs anew; no ring afterwards; beside a wall. Every charge ends as its lane showed at the lock.
- Nothing of the crown is left after a win, a loss, leaving, or Restart. At the rite it is back on his head.
- FACE IT ALONE: after a fall to each of the five faces, the right boss, face, hero, Path and difficulty, and no burdens. Not after a fall in a normal room, after the boss fell, in a Trial, a station, on the demo profile or below floor 3. The finished run is stored, sent and ranked exactly once (local Worker), also when its answer comes during the fight.
- Older tests that must learn of a sixth fight: two checks in `test_boss_duel.gd` that count five rows. Its loop that looks for a seed with each face must not get him: no seed has him, and it would never end.
- Window and end page at 1280 x 720 with normal and large text, by screenshot, and by keyboard alone.
- No frame over 33 ms when he appears, at three rings, at a caught charge and at the kill.
- **First the bots learn:** `test_boss_fights.gd` gets the third form, forgets the line once it has struck, and gets a bot that prefers places where his lane meets the lit crown. Without that there is nothing to measure.
- **Measured against the known Sovereign,** plain kit, 8 heroes, 5 seeds, with and without the dash (80 fights each on Normal and on Hard):

| What | Limit |
|---|---|
| Normal: hearts lost | at most half a heart more on average |
| Normal: deaths | at most 4 more in 80 fights |
| Hard: hearts lost | at least a quarter of a heart more on average, at most one |
| Length, for a bot that ignores the crown | at most 1.1 times, for each hero |
| Length, for a bot that leads him into it | at least 10% shorter for the Wanderer and the Stormcantor than for the same bot without it; for no hero less than half |

  The last line is the important one: if leading him in isn't worth it, the rule is only decoration. Two rounds of changes to the numbers. If a limit is still missed, I say so and you decide.
- **Stop rules, the user's:** fight him three times. If you can't say what the crown changes, or don't like it, he goes out. And if you never press FACE IT ALONE in five falls to a boss, the button goes.
