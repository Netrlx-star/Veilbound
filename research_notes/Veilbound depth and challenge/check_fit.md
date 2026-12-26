# Check: do the ideas fit the real game?

Checked on 2026-12-26 against the code at commit `cd0377d`.

Marks: **[F]** read in code or a project file. **[M]** measured by our bots or calculated from code values. **[O]** opinion. **[G]** my guess.

**How this was checked.** I read the eight notes, the code they point at, `vault/02_Decisions_ADR.md`, `vault/03_Pitfalls_And_Invariants.md`, `docs/balance.md` and `docs/fight-rooms.md`, and the raw logs of the whole-run bench. I ran no build, test or game, and I made no web search, so outside facts in the other notes are not checked again here. Some evidence and gap sections of the world, replay, floors, heroes and builds notes were only skimmed; every proposal section was read.

**Weak evidence, said once.** "Too easy" rests on one won run by the developer (Mummer, Normal, 7:48) and on bots. The room bot never dodges and shoots in four directions only. The boss bot dodges very well. Neither is a person.

## 1. The short version

1. **The first repair is right, but its numbers are too strong.** Foes that keep walking when a sword hits them are the only single change that made rooms much more dangerous for the sword. The proposed resistances (Chaser 0.7, Charger 0.6) leave almost no push at all, and nobody measured them on a ranged hero.
2. **Most of the other ideas do not make the game harder.** They add choice, variety or memory. That is worth doing, but it is not a cure for "too easy". Several make rooms easier: Still Point, Crowded Psalm, Anvil, the slow band, a Hourglass that really freezes, attack tickets.
3. **Plain harder numbers hit the wrong heroes.** More health, damage, hearts taken away or more foes cost the Wanderer up to 11 of 12 runs and the sword nothing [M].
4. **Two heroes slip through the plan.** A Ward or 3 coins absorb a hit of any size and never open Rally. So stronger hits and a stricter Rally barely touch the Tithe Warden, and touch the Vow-Keeper only once her Wards are gone.
5. **89 ideas are far too many.** Section 5 keeps about 20 of them, in two steps that change seeds.

## 2. Wrong or overstated claims

### About danger

| Claim | What the code or the logs say |
|---|---|
| Own A: Chaser 0.7 and Charger 0.6 resistance are a moderate step, "up by 40% to 160%" | Push distance falls with the **square** of the speed (`BaseEnemy.ApplyKnockback` sets the velocity, `KnockbackFriction` = 600, so distance = v²/1200). A sword push of 280 moves a foe 65 px. Resistance 0.6 leaves 10 px, 0.7 leaves 6 px. At x0.4 for all foes the sword lost 5.3 half hearts (HH) in rooms instead of 3.8, at x0.1 it lost 10.0 [M] |
| Own A only affects the sword | Tears push with 150: 19 px today, under 2 px at 0.7. Ranged heroes lose their distance too. **Never measured** |
| Own, "after A to D a sword loses 8 to 12 HH" | A guess. A to D were never run together. The row with 19 of 24 unbeaten also had half as many foes again, a slower sword and stronger hits, without which the danger is unknown. The built Rally rule (3 hits for one HH) was not measured either |
| "Hearts eaten" in a run | The 14 are hearts **dropped**. The bench fetches them by teleport and refills health after a death |
| Bosses, "Guard does not flinch while warning" as a new trait | No ordinary foe flinches today. A hit moves it but never stops its attack timer. The real new trait is the resistance |
| Bosses, a parryable Grave Guard as a normal feature | Only `SpineBoss` overrides `OnMeleeHit`. Parrying an ordinary foe is new code, with its own cue and hint |
| `DifficultyScaler` comment: hits rise to 2 on floor 9 | Floor **8** (1 x 1.525, rounded). A small bug in the comment |
| Hard "1.25x damage" on floors 1 to 3 | Confirmed as an empty promise for hits of 1: still 1, and 2 only from floor 4. But a Crimson champion's touch (base 2) is already 3 on Hard floor 1, so a rule "champions deal 2" must not **lower** it |
| Challenge C: the Shooter's second shot makes floor 3 harder for everyone | `SwordSlashArc.OnAreaEntered` deflects shots with every swing. More shots are harmless or useful to blades and hurt only ranged heroes, who already take most of their hits from Shooters |
| Challenge C: the Slime's second hop | Slimes took 2 HH from the sword in 292 meetings on floors 1 to 3 without relics [M]. A second hop changes nothing until Slimes resist being pushed |

### About builds

| Claim | What the code or the logs say |
|---|---|
| Relic stacking is "the leak" | True for **bosses**, mainly the third (48 to 35 s for the Bladesmith). Not for rooms: without relics the sword Mummer still finished 24 of 24 runs, losing 5.4 HH instead of 3.9 [M] |
| Percent damage (4.0) answers "too easy" | It answers "damage stacked up". With 20% less damage and no relics the Bladesmith took 0.10, 0.50 and 0.58 hits a fight on floors 1 to 3, instead of 0.11, 0.44 and 0.55 [M]: no clear difference. It takes most from the Wanderer, who needs relics on floor 3 |
| Glutton's Oath "pays for itself" with +12% foe health | Foe health cost the sword almost nothing and ranged heroes a lot. For a blade it is a free second relic |
| Heavy Reliquary: push foes into walls | Steady foes remove that push. It must be designed after A, not before |
| Run code gives a friend the same run | Rooms yes, relics no: `ItemPool.Draw` leaves out what a profile has not unlocked. It needs a fixed pool |
| Choice of two is medium work | At the top of medium. `RoomManager` keeps **one** item per room in `_roomItems`, `_roomItemPos`, `_takenItemRooms` and `SavedRunData.RoomItems`. The second relic needs its own stream, because the shared `items` stream would shift every later relic |

### About floors, burdens and data

| Claim | What the code says |
|---|---|
| Floors: `FloorPlan.IsRoom` "needs number 6" | It should stay out, as the secret room (5) already does on purpose. Then the plan stays as it is. Doors, map, contents and lighting do need a case |
| Guest room fights pay like others | `RoomShare` and `RollRoomDrop` count only type 1 rooms. Good for the purse, but the reward must be written by hand |
| Burden "Wakened Bosses" rank 1 | `GetBossAttackTier` already gives tier 1 on floor 3 of Normal and everywhere on Hard. Rank 1 does nothing on the Sovereign and nothing at all on Hard |
| Burden "Narrow Choice" (one fewer, never under two) | With offers of two it does nothing |
| Burden marks and codex pages can sync | `RE_MARK` accepts only `hero:Normal`, `Hard` or `Nightmare`; `RE_CODEX` only relic, active, trinket, omen and syn. Others are dropped silently. A **counter** per hero does sync, because the larger value wins |
| A new score rule is a small game change | The server calculates the ranked score (`calculateRunScore` in `backend/src/index.js`). A change only in the game makes screen and board disagree. It needs the user's deploy, and damage taken is not even sent |
| Guest history: only new columns | `RunScores.UserId` is required and guests leave before saving. They need their own table. The next migration is number 4, as the note says |
| Assist speed "only through `TimeScaleService`" is simple | There the slowest entry wins, each needs a duration, and `Clear()` drops all. It needs a separate base speed |
| Hero rites as `syn:` entries are free | They count for "Synergist" (8 synergies) and make it easier |

### Confirmed

- The Hourglass of Time says it freezes and only slows. Slow changes walking speed only, not timers, rushes or bullets (`StatusEffectManager.ApplySpeed`).
- Nothing on screen or in sound tells the player that a boss is on guard (`SpineBoss.GuardFactor`).
- One swing through three foes returns three HH of Rally. A heart does not close Rally.
- The Mummer rolls damage and delay apart, so his strength ranges from 0.67 to 1.5 times.
- Quickening Shard takes a flat 0.10 s, which favours fast weapons.
- There is no gamepad event in `project.godot`.

Where section 4 names the "old report", the idea was turned down in `reports/Veilbound whole game advancement.md`. That was advice, not a decision of the user. Real decisions are marked "ADR".

## 3. Where the notes contradict each other

| Topic | Versions | My pick |
|---|---|---|
| Cause of "too easy" | relic damage (builds) / push, reach and healing (own) | Both, in different places: rooms are the sword's safety, the last boss is the relics. Rooms first |
| Normal or Hard first | leave Normal until strangers have played (challenge) / repair Normal now (own, replay) | Repair Hard and build A as an option in the bench. Change Normal after the user's second run; strangers judge it before tuning further |
| Grave Guard | 36 health, 0.55 s, blocks from the front (own) / 32, 0.65 s, no shield (bosses) / 20 health (old report) | 32 base health, 0.65 s, high resistance, **no front block**: a shield hurts ranged heroes most |
| Champions | rarer, 8 to 12% (bosses) / more (marked fight, Crowned, dark stair, Bell) | First one clear rule each at today's chance. Rarer champions also mean fewer hearts |
| More foes | 1.3 to 1.4 times in two parts (bosses), late arrivals (challenge) / more foes doubled the hearts (own) | None before a heart limit per room exists |
| Foe health | 1.20 and 1.44 last (challenge) / 1.15 and 1.45 later (bosses) / never (own) | Never as a cure. Own has the measurement |
| Attack tickets | wanted (bosses) / pressure should rise (own) | Only together with the Guard, for ranged heroes' sake |
| Quickening Shard | -25% (own) / -15% (builds) | Measure both. -25% is still +33% attack speed |
| Hourglass | correct the text (builds) / make it truly stop things (heroes) | Correct the text now. A real freeze makes the game easier |
| Burdens | six (challenge) / ten (replay), with other weights and marks | One list of four, see section 5 |
| Marked danger room | champion fight / Trial room / Gravewright / Crimson Prior | One: the Trial variant of the guest room. Gravewright later, if liked |
| Bone grates | first hazard, in version 3 (floors) / later (bosses) | Later. They favour kiting ranged heroes, which may be welcome, but nothing is measured |
| Sovereign with relics | 34.7 s (two random relics a floor) / 32.1 s (what a seed offers) | Not a contradiction, two test kits. Always name the kit |
| Build order | each note starts with its own topic | Section 5 |

**Coins, never added up.** The ADR keeps a fixed purse because +6 coins let the Weaver fall 13% sooner (limit 10%). Now a marked champion (6), Bell (6), Trial (8), dark stair (6), Cursed door (10), Gravewright (15), Tithe Purse (3 to 6 per relic) and "freed hearts become coins" all pay more. Together they would break that decision several times over.

## 4. Every idea against the rules

Reading the table:
- **Seeds:** "no" = same seed, same dungeon. "v3" = `ContentVersion` must rise. "saves" = the save needs a new field.
- **Danger:** + harder, - easier, 0 no real change; first the blade, then ranged.
- **Effort:** my own estimate, S / M / L, tests included.
- **Art:** only named if we lack it.

### Danger and numbers

| Idea | Exists or rejected? | Seeds, saves | Effort | Danger blade / ranged | Verdict |
|---|---|---|---|---|---|
| Steady foes (own A) | hook `KnockbackResist` exists | no | S, plus a long measurement | + / probably + | **Build first**, start at 0.3 to 0.5 |
| Earned Rally (own B) | Rally exists | no | S to M | + with A / + | **Build** with A. Texts and Bloodsworn too |
| Fewer hearts (own C) | table in `SpawnDrops` | v3 | S | 0 alone / + | **Build as a limit per room**. One roll decides all drops, so the freed share needs its own band |
| Hard keeps its word (own D, challenge A) | small bug today | no | S | + / + | **Build**. Blade and ranged can both walk out of announced attacks |
| Foe or boss health (own F, challenge H) | "only more health" for bosses rejected in the ADR (the Wanderer's fights drag) | no | S | 0 / ++ | **Drop** |
| Fewer relics (own G) | - | v3 | M | 0 / + | **Drop** |
| Percent damage, extra-shot shares (4.0) | - | no, but fights change | M | 0 / + | **Build after A**, compare the Wanderer on floor 3 |
| Quickening Shard, Mummer's rolls | - | Mummer: v3 | S | 0 | **Build** in the version step |
| Sword delay 0.34 s (challenge K) | - | no | S | small + / 0 | Only if A to D fail. It costs feel |
| Threat sheet (challenge B) | benches exist | no | S | 0 | **Build**: copy the whole-run bench into `tests/`, it lives only in a temporary folder |
| Visible guard (challenge F) | guard exists, display doesn't | no | S | small - / small - | **Build**: it explains a hidden rule |
| Signature first (challenge G) | - | boss fights change | S | 0 | Later, measure |
| New floor 3 moves (challenge C) | - | no, foes are not dealt anew | L for six | Charger + / +; Shooter 0 / ++; Slime 0 / + | **Only the Charger's second rush** |

### Foes and bosses

| Idea | Exists or rejected? | Seeds, saves | Effort | Danger blade / ranged | Verdict |
|---|---|---|---|---|---|
| Grave Guard | planned in the old report | v3 | M | ++ / + | **Build**, changed as in section 3. Needs its own drawn sheet |
| Thread Binder | - | v3 | M | + / + | Second new foe, later |
| Husk Bomber | - | v3 | M | 0 / 0, foes hurt foes | Later. `Slime3` is licensed, so it needs a drawn fallback |
| Censer Lobber | - | v3 | M | 0 / ++ | Later. Harmless beside it, so again a ranged problem |
| Crypt Nest | - | v3 | M | 0 / + | Later. Flies feed sword Rally |
| Rift Stalker | - | v3 | M | + / + | Only with the Space idea |
| Champion rules, Slime warning 0.35 s | champions exist | v3 if the kinds change | M | + / + | **Build** the four existing kinds. Shepherd and Echo later |
| Attack tickets | - | no | M | - / - | **Only with the Guard** |
| Marked champion fight | - | v3 | M | + / + | Merge into the Trial room |
| Late arrivals, two-part fights | second waves rejected in the old report | v3 | M to L | + / ++ | **Drop for now**. Technically possible if counted from the start; an open fight restarts whole on Continue |
| Quenched Goliath | old report: no fourth boss, one Goliath form as an option | no if only floor 4+ | L, not M | + / + | One form, late. Slag blocks meet the ADR on foes without pathfinding. The form must enter `BossCatalog` or `BossAudit` never sees it |
| Moulted Weaver, Uncrowned Sovereign | - | as above | L each | + / + | Later, only if the first is liked |
| Gravewright | old report: no mini-boss | v3 | L | + / + | Later |
| Crimson Prior | an open idea in the roadmap, licence question unsettled; old report: no mini-boss | v3 | L | + / + | **Drop** beside the Gravewright |

### Relics and builds

| Idea | Exists or rejected? | Seeds, saves | Effort | Danger blade / ranged | Verdict |
|---|---|---|---|---|---|
| Choice of two (4.1) | Omen of Plenty is a small precedent | v3, saves | M to L | - / - | **Build** in the version step, bosses at most 10% faster |
| Safe win (4.2) | open decision of the user | saves | M | 0 | Ask the user |
| Veil Tear, Hymn, Drum, Last Vigil (R1, R8 to R10) | repairs | no | S each | small | **Build** with 4.0 |
| Heavy Reliquary (R2) | - | no | M | depends on push | Redesign after A |
| Ghost Needle (R3) | - | no | S | 0 | Fine, last of the repairs |
| Knucklebone, Keyring, Purse (R4 to R6) | - | v3 | S to M | - / - | After 4.1. Purse breaks the coin rule |
| Impatient Rosary, Echoing Vow | power exists for all heroes | v3 | M each | - / - | **Build the Rosary**. Echoing Vow later: it clears rooms |
| Black Thread | - | v3 | M | 0 | **Build** |
| Second Hand (Time), Folded Veil (Space) | - | v3 | M each | small - | **Build**: the cheap trial of both elements. Watch bosses |
| Crowded Psalm, Still Point | - | v3 | S, M | - / - | **Not now**: both reward the sword's best situation |
| Broken Sundial | - | v3 | M | - / - | **Not now**: more healing |
| Bated Breath, Near Miss, Saint of Powder | - | v3 | M each | 0 | Later. Near Miss gives a blade little, as his swing removes shots |
| Borrowed Mask | - | v3, saves | L | - | Later. Best show piece, hardest code (`HeroPowers` reads one element per attack) |
| Penances of Lead and Ash | - | v3, saves | M | + then - | Later |
| Glutton's Oath | - | v3, saves | M | 0 / + | **Change the price**: champions or stricter Rally, not health |
| Hero rites, reactions, new pairs | - | no if no new item | M to L | - / - | Later, a few at a time |

### Floors, events and secrets

| Idea | Exists or rejected? | Seeds, saves | Effort | Danger blade / ranged | Verdict |
|---|---|---|---|---|---|
| Guest room | numbers 6 and up are free | v3, saves | M to L | 0 | **Build**, placed last by its own generator |
| Events 1 to 4 (Bell, Wager, Swap Altar, Scales) | - | v3, saves | M | Bell +; rest 0 | **Build**. Wager needs its own limit for blades |
| Events 5 to 11 | - | v4, saves | M each group | mixed | Only when four have been played |
| Grave of a Fallen Hero | - | v4 | L | + | **Drop** |
| Trial room | - | v3 | S once the room stands | + | **Build** as the one danger room, trinket instead of coins |
| Quiet well | - | v3 | S | - | Not now, healing |
| Cursed door | curse relics exist | v3 | S | 0 | Later. Half a heart is cheap while healing is plentiful |
| Bone grates | planned before | v3 | L | + / + unmeasured | Later |
| Falling stars | old report: rejected as a number only | v4 | M to L | - for ranged (cover) | Later. The new version is a decision, but its lumps can trap foes |
| Slow band | - | v4 | M | - / ? | **Drop** unless only bullets slow |
| Dark stair | second exit exists on floor 3 | v4, saves | M | + by choice | Good, second version step |
| Endless mixing and burdens | - | v4 | M | + | Later. Few reach floor 4, and nothing there is measured |
| Four secrets | secret room exists | Urns no; others v4 | S each | 0 | Urns first |

### Heroes, story, replay

| Idea | Exists or rejected? | Seeds, saves | Effort | Danger blade / ranged | Verdict |
|---|---|---|---|---|---|
| Path frame, Anvil, Hanging Stars | charge code exists | no, but Path must be saved | L together | Anvil - | After the danger fix. One cut of 19.5 kills every floor 1 foe but the Turret (22) |
| Left Behind | form change exists | no, save | M | 0 | Good trial of the echo, after Anvil |
| Five more Paths | - | no, save | L | mixed | **Drop as a package** |
| Slow that slows timers and bullets | comment already claims it | fights change | M | - / - | With the Time work only |
| Time hero | old report: no ninth hero | Daily hero changes nearly every day | L, plus a deploy | ? | Items first, then ask the user |
| Space hero | same | same | L | ? | **Not now** |
| Story: small set | old report leaves the Veil's meaning to the user | no | S to M | 0 | **After the user picks one of the four premises** |
| Story: medium, large | old report: no lore pages, no 30 Broker lines | no | M, L | 0 | Medium later, large **drop** |
| Chronicle | runs are stored, not shown | local migration 4 | M to L | 0 | **Build**: database, filter and grouping help the diploma |
| End page with build and picture | plain page today | no | M | 0 | **Build** with the Chronicle |
| Run code | `RunRng.SeedCode` exists | needs a fixed pool | M, not S | 0 | After the pool question |
| Burdens | in the roadmap | no without burdens, saves | M for four | + by choice | **Build four**: Thin Blood, Lean Altar, one more champion fight, second Charger rush from floor 1. Unranked |
| Two Thrones | - | saves | L | + | **Drop** |
| Oaths, relic marks | Trials are similar | no | M | 0 | Later |
| "Again, harder", close-call line | - | no | S | 0 | **Build** with the end page |
| Candle offer, assist page | old report: no hidden help; this is shown openly | no | S to M | - by choice | Build after a stranger struggles |
| Score change | fixed on the server | board | M plus deploy | 0 | Not without the user's deploy |
| Title loop, station sheets | show mode exists | no | S | 0 | Before the defence |
| Gamepad | postponed in the old report | no | L | 0 | Only if someone needs it |
| Exam kit | - | no | S, spread out | 0 | Start in January. No thesis text until the user names a day |

## 5. One order out of all of it [G]

| Step | Content | Seeds | Go on when |
|---|---|---|---|
| **0. Measure** | Whole-run bench into `tests/`. Resistances 0.3, 0.4, 0.5 for sword **and** Wanderer. The user plays once more with the Play Log and a ranged hero | no | we know a value that hurts the sword and spares the Wanderer |
| **1. Danger** | Steady foes, earned Rally, Hard's word, visible guard, honest Hourglass text | no | sword loses at least twice today's HH; Wanderer at most 15% more |
| **2. Version 3** | Heart limit per room, Grave Guard with tickets, champion rules, Charger's second rush, percent damage and repairs, choice of two, Black Thread, Impatient Rosary, Second Hand, Folded Veil | v3, once | bosses at most 10% faster, no gap under the audit limits |
| **3. Memory** | Chronicle, end page, "Again, harder", four burdens, the small story once a premise is chosen | no | two other people have played |
| **4. Version 4** | Guest room with four events and the Trial, dark stair | v4, once | - |
| **5. If time is left** | One of: Path frame with Anvil, Quenched Goliath | no | - |

- Section 4 says v3 for the guest room because that is the least it needs. I moved it to version 4 so that step 2 stays testable.
- **Time.** The replay note works out from the ministry's dates that the hand-in is about 1 to 12 May 2027 at the latest, not confirmed by the school. Content should stop about four weeks before. That leaves roughly three months beside school. Steps 0 to 3 are what I would promise.

**Against the earlier report:** confirmed are no second waves, no ninth hero for now, percent before new relics, and the Grave Guard. Contradicted: that relics are the main cause, that 20 health is enough for the Guard, and that "bosses at most 10% faster" is a sufficient test. Rooms need a test of their own.

## 6. What nobody researched but should have

| Topic | Question | Importance |
|---|---|---|
| People | Does anybody but the developer find Normal too easy, and with a sword or with tears? | high |
| Steady foes and ranged heroes | Which resistance hurts a sword but leaves a ranged hero room to escape on foot? | high |
| Sword feel | How do other games keep a sword satisfying when foes no longer fly away? | high |
| Wards and coins | What makes the Vow-Keeper and Tithe Warden dangerous, when any hit costs one Ward or 3 coins? | high |
| Ranged heroes | How do they do with a mouse and a bot that dodges in rooms? All room numbers come from a four-way bot that stands its ground | high |
| One plan | Which ideas fit in the time before the hand-in, with at most two version steps? | high |
| Economy | What do all proposed hearts, coins, keys and relics add up to per run? | medium |
| Unlocks and seeds | Should run codes and burdens use a fixed item pool? | medium |
| Hard, Nightmare, floors 4 to 9 | How do they play since the hero powers? Nothing is measured except a few whole runs | medium |
| Weak laptop | What do new foes, marks, wells and echoes cost, and can they still be read? | medium |
| Telling the player | How are stricter Rally, steady foes and fewer hearts explained to new and returning players? | medium |
| Sound | Which sounds and warnings do the new foes and events need? | low |
