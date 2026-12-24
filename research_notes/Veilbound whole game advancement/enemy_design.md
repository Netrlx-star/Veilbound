# Enemy design and encounter composition

Researched 2026-12-24. Web sources plus a read-only look at this repo's code. Nothing was built, run or tested.

**How sure is each claim?** No mark = the page was opened. **[snippet]** = only a search summary was seen, the page was not opened or refused. **[opinion]** = a player's or critic's view. **[second-hand]** = someone else's reading of a primary source. **[own calc]** = worked out here from the code or from cited numbers. Counts of enemy kinds taken from wiki tables are tallies and can be off by a few.

## 0. Where our game stands (code, 2026-12-24)

### Takeaway
The six kinds are a sound base, but nothing composes them. Each enemy is a separate random pick at a random spot, all at once. Early floors have few rooms, few foes and few kinds, so the same fight comes back quickly.

### Findings from the code
- **Pool on Normal:** floor 1 has 2 kinds (Slime, Fly), floor 2 has 3 (+ Charger), floor 3 has 6 (+ Chaser, Shooter, Turret). After floor 3 no new kind ever comes. `scripts/systems/DifficultyScaler.cs`, `GetAvailableEnemyPool`
- **Count on Normal:** 2–4 on floor 1, 2–5 on floor 2, 3–6 on floor 3. No waves. `GetEnemyCount`
- **Rooms:** 6–10 per floor including start, boss, treasure and shop, so about 2–6 fights per floor and 6–18 before the first win. `scripts/systems/RoomManager.cs` **[own calc]**
- **Choice:** every enemy is drawn with equal chance, with no roles, weights, costs or memory of the last room. `scripts/systems/Room.cs`, `SpawnEnemies`
- **Place:** anywhere at least 104 px from the room's edge. Neither the hero's door nor the obstacles are checked; obstacles are placed after the enemies. The only guard is 0.5 s without contact damage.
- **Champions:** 12% per enemy on floor 1, 18% on floor 3 (Normal); +10 points on Hard, +25 on Nightmare. Four traits.

### What follows from it [own calc]
| | Floor 1 | Floor 2 | Floor 3 |
|---|---|---|---|
| Average foes in a room (Normal) | 3.0 | 3.5 | 4.5 |
| Rooms with only one kind of enemy | **29%** | 12% | 1% |
| Rooms with no Shooter or Turret | 100% | 100% | **18%** |
| Rooms with at least one champion | 32% | – | 58% |
| Wanderer's pure firing time to clear (4 damage per 0.36 s, all shots hit) | about 3 s | – | about 8 s |

- One enemy has a 7% chance to start within 150 px of a hero in the doorway, and 13% within 200 px. With three foes that is about 20% and 34% of rooms.
- Nightmare floor 1 has a 37% champion chance per enemy, so about 83% of rooms have one. That is no longer an event.

### Defects found by reading (not confirmed in play)
1. **The Plague champion does nothing special.** The comment promises a poison cloud, but the code only gives +20% health and a green tint. `scripts/enemies/BaseEnemy.cs`
2. **Zephyr has no effect on a Turret** (its speed is 0) **and does not speed up a Charger's charge** (the charge has its own speed). Both still pay the reward.
3. **Crimson on a Turret** only adds health and contact damage, and nobody has to touch a Turret.
4. **An enemy can start inside or against a rock,** because nothing checks for it. Whether physics pushes it out needs a look in play.

## 1. Which roles exist, and what makes a kind really new?

### Takeaway
A kind is new when the player must answer it differently, not when it has other numbers. Small sets work if every kind asks its own question and changes the value of the others.

### Cited findings
- Harvey Smith (Ion Storm, 1999): foes that differ only in speed, damage or health get the same answer every time. He advises to define the function first and the looks after. — [Game Developer](https://www.gamedeveloper.com/design/designing-enemies-with-distinct-functions)
- His warning: a function the player cannot see is worthless. Quake 2's Medic heals others, but players often saw only a foe with much health. — [same](https://www.gamedeveloper.com/design/designing-enemies-with-distinct-functions)
- Four roles from melee games: *Smashers* (fun to beat), *Emphasizers* (reward one mechanic), *Enforcers* (need one mechanic), *Challengers* (test skill). Stronger tiers appear in smaller numbers. — [Game Developer](https://gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- *Death of a Wish* keeps a master list of every enemy's behaviours so each adds something, and places foes together that cover each other's weaknesses. Every foe either threatens at range or pursues, which prevents passive play. — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-in-death-of-a-wish)
- George Fan's GDC 2017 advice was to make each enemy be tackled differently; the trap is "different look, same function". **[second-hand, snippet]** — [Medium](https://medium.com/@lurlichs/what-actually-makes-a-good-enemy-c4d7a24e491c)
- *Into the Breach* designs foes like chess pieces: behaviour and danger zone are clear enough to plan around, and systems that add too little are cut. **[second-hand, talk notes]** — [blog](https://stevelilleyschool.blogspot.com/2019/04/gdc-2019-talks-into-breach-and-dead.html)
- Brotato's 22 regular base-game kinds are mostly simple movers with one twist: chase, keep distance, charge, speed up over time, circle, buff others, heal others, flee with loot, split on death, hatch from an egg after 5 s. — [Brotato Wiki](https://brotato.wiki.spellsandguns.com/Enemies)
- Even Gungeon's most basic Bullet Kin does more than walk and shoot: it flips tables for cover and shoots at explosive barrels, even next to itself. — [Gungeon Wiki](https://enterthegungeon.wiki.gg/wiki/Bullet_Kin)

### Inferences: our six kinds by role
| Role | Question to the player | Ours | Seen elsewhere |
|---|---|---|---|
| Fodder / swarm | Can you clear quickly? | Fly | Hades Swarmer, Brotato Chaser |
| Pursuer | Can you keep moving? | Chaser; Slime in bursts | Gaper, Baby Alien |
| Burst mover | Can you read a line? | Charger | Brotato Charger |
| Aimed shooter | Can you sidestep? | Shooter | Bullet Kin, Bandit |
| Zone maker | Where can you stand? | Turret | Laser Crystal, Snakestone |
| **Support** | Whom do you kill first? | **missing** | Brotato Healer/Buffer, Gungeon Gunjurer |
| **Blocker** | From which side? | **missing** | Dead Cells Shieldbearer, Hades Greatshield |
| **Bomber** | When and where do you kill it? | **only the Volatile trait** | Dead Cells Kamikaze, Nuclear Throne Freak |
| **Lobber** | Can you leave a marked spot? | **missing** | Dead Cells Grenadier |
| **Breeder / clock** | Can you hurry? | **missing** (the Weaver's sacs do it) | Slasher Egg, Maggot Nest |

- Chaser, Slime and Fly are the same question at three tempos. They differ less than they look, and floor 1 consists of two of them.
- The largest gap is a **priority target**. Without one, target order hardly matters.

### Gaps
- No controlled study was found on how many roles players notice or want.

## 2. How many kinds per floor do successful games use?

### Takeaway
Rosters are large, but one area usually shows **4–8 kinds at a time**. Good games swap kinds as difficulty rises instead of only adding health. We have 2, 3 and 6, then nothing new.

### Cited findings
- **Dead Cells:** 96 kinds in the main table (63 without a DLC tag). — [Enemies](https://deadcells.wiki.gg/wiki/Enemies) But the first area shows only **4** on Normal and 5–6 on higher settings. — [Prisoners' Quarters](https://deadcells.wiki.gg/wiki/Prisoners%27_Quarters) The next one shows **5**, then 6. — [Promenade](https://deadcells.wiki.gg/wiki/Promenade_of_the_Condemned)
- **Dead Cells swaps:** the first area goes from Zombies, Archers, Shieldbearers and Grenadiers on Normal to Rancid Rats, Oven Knights, Inquisitors and Demolishers on Very Hard. The swap is gradual: Zombies stay until Expert. Health tiers rise too. — [same](https://deadcells.wiki.gg/wiki/Prisoners%27_Quarters)
- **Hades 1:** about 8 names in Tartarus, 13 in Asphodel, 9 in Elysium, 5 in Styx. — [Fextralife](https://hades.wiki.fextralife.com/Enemies)
- **Nuclear Throne before looping:** about 7 in the Desert, 6 in the Scrapyards, 4–5 in Frozen City, 5 in the Labs, **3** in the Palace, with one clearly most common per area. — [area guide](https://idntg.pages.dev/areas/main)
- **Nuclear Throne loops:** each spawn may come from a second "loop pool", more often each loop. In the Desert that brings Assassins, Snipers and Jungle Flies. — [same](https://idntg.pages.dev/areas/main)
- **Brotato:** 22 regular, 8 elites, 2 bosses in the base zone. Wave 1 has 1 hostile kind, wave 2 adds Chasers, wave 3 Chargers, wave 4 Spitters. — [Brotato Wiki](https://brotato.wiki.spellsandguns.com/Enemies)
- **Binding of Isaac:** 61 table entries for the Basement across all versions, 43 in base Rebirth, many of them variants. — [Isaac Wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Basement)
- **Enter the Gungeon:** about 34 on floor 1, including rare and special ones. — [Keep of the Lead Lord](https://enterthegungeon.wiki.gg/wiki/Keep_of_the_Lead_Lord)
- **Halls of Torment:** 6 stages, 70+ monsters, 35+ bosses, 30-minute runs, 95% positive English reviews. — [Steam](https://store.steampowered.com/app/2218750/Halls_of_Torment/)
- **Tiny Rogues** (one part-time developer): over 20 floors, each with its own set of enemies; ten rooms per floor. **[snippet]** — [Steam](https://store.steampowered.com/app/2088570/Tiny_Rogues) Its development log lists elite enemies only under "ideas for later". — [log](https://docs.google.com/document/d/e/2PACX-1vSJGlnRY7YiK8NNFCSFzwphxBu-MXudCLaz4hRuQlXXH6YCxBIAzpmFzGYbNIJOwhw6xNAJqDvcEpWu/pub)

### Inferences
- **Kinds per floor beat total kinds.** A target of 4 / 5 / 7 can be reached with about 4 new kinds.
- The endless floors most need a loop pool or swaps: today their only news is health, speed, counts and traits.

### Gaps
- No reliable per-area count for Hades 2. Halls of Torment's wiki refused access.

## 3. How are encounters put together?

### Takeaway
Three proven ways: a **budget** (Hades, Risk of Rain 2), **written groups with weights** (Slay the Spire) and **hand-made rooms** (Isaac, Gungeon). All three control the mix. None of the systems whose rules were found draws each enemy independently with equal chance.

### Cited findings: budgets
- **Hades 1,** from a third party's reading of the installed game scripts **[second-hand]** — [hades_data.md](https://raw.githubusercontent.com/hbombheart1230-dotcom/haneol-heroes/main/docs/research/hades_data.md):
  - Budget of a Tartarus room = 30 + 11 × depth. Depth 3 gives 63 points.
  - Costs: Swarmer 3, Caster 5, Crystal 8, Thief 8, Thug 10, Hand 11.
  - **Kinds per wave:** the first wave has one kind, the second two, up to 2 + 0.2 × depth.
  - **Alive at once:** floor(2.3 + 0.35 × depth), at most 8. When one dies, the next one comes.
  - The document's own table of caps does not match this formula at every depth, so treat the exact steps with care.
- **Risk of Rain 2:** directors earn credits over time and buy monsters: Beetle 8, Imp 28, Beetle Guard 40 **[costs: snippet]**. A purchase wave has at most 5, and spawning stops at 40 alive. — [Directors](https://riskofrain2.wiki.gg/wiki/Directors), [Imp](https://riskofrain2.wiki.gg/wiki/Imp)
- Its "too cheap" rule stops a rich director from buying weak monsters if it could afford better ones, so late stages don't fill with fodder. — [Directors](https://riskofrain2.wiki.gg/wiki/Directors)
- **Dead Cells:** the lead designer describes a density per combat tile plus **rules per monster**: some weigh as much as 10 tiles, some may appear once per level, some may not share a platform. (His sample figures are made up, as he says.) — [Game Developer](https://www.gamedeveloper.com/design/building-the-level-design-of-a-procedurally-generated-metroidvania-a-hybrid-approach-)

### Cited findings: written groups and rooms
- **Slay the Spire:** 14, 13 and 10 encounters in Acts 1–3, with weights. The first 3 fights of Act 1 (2 in later acts) come from an easy pool. **The same encounter can't return within the next 2 fights,** and some easy fights block a similar first hard one. — [Slay the Spire Wiki](https://slaythespire.wiki.gg/wiki/Monsters)
- **Enter the Gungeon:** designer Dave Crooks says it was "more fun and more fair" with hand-designed rooms; the generator only joins them. — [Game Developer](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)
- **Isaac:** 150 rooms per chapter in the original, well over 500 planned for Rebirth. **[second-hand, snippet]** — [GameWatcher](https://www.gamewatcher.com/2014-01-07-binding-of-isaac-rebirth-will-be-three-times-the-size-of-the-original)
- **Left 4 Dead** deals its bosses like cards (Tank, Witch, nothing) and forbids the same one twice in a row. Valve calls it structured unpredictability: neither pure chance nor uniform. — [Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)

### Inferences
- For 6–12 kinds and one developer, **written groups with a budget check** fit best: a page of data gives control that hundreds of rooms would give elsewhere, and it suits a C# catalog with permanent ids.
- With 2–6 fights per floor, 8–10 groups per floor and a rule against repeats are enough for a run to feel mixed.

### Good pairs from our own kinds [own idea, untested]
| Group | Why it works |
|---|---|
| Turret + 2 Chasers | The Turret limits the place, the Chasers forbid standing still |
| 2 Shooters + Charger | You sidestep shots into the charge line, or bait the Charger away |
| 3–4 Flies + Shooter | Fodder hides a priority target |
| 2 Slimes + Turret | Two rhythms to read, no aimed shots: a gentle first mix |
| 2 Chargers at right angles | One question twice; tense, but fully warned |

To avoid: 3 or more Turrets (slow for ranged heroes, dull for blades), 4 or more Shooters on Normal, and only Slimes after the first room.

## 4. Telegraphs and fairness

### Takeaway
The useful number is **warning plus travel time**, not the warning alone. Small foes in Hades warn for 0.3–0.5 s, and so do ours. The danger comes from **several attacks at once**, attacks from off screen, and foes that start beside the hero.

### Cited findings
- **Hades 1 wind-ups [second-hand]:** Hand 0.3 s, Thug 0.4 s, Swarmer and Caster 0.5 s. Boss Megaera: lunge 0.82 s, whip whirl 1.0 s. A Thug's whole cycle is 2.8 s, more than half of it recovery. — [hades_data.md](https://raw.githubusercontent.com/hbombheart1230-dotcom/haneol-heroes/main/docs/research/hades_data.md)
- **Reaction, web study (66 people in the decision part):** means of about 350 ms for low-skill and 325 ms for high-skill players. A second choice adds about 50%, three choices about double the time. — [WPI paper](https://web.cs.wpi.edu/~claypool/papers/reaction-time/paper.pdf)
- **Dark Souls 3, one analyst's figure:** signal plus attack should last at least 340 ms together, and longer for a new move. — [Game Developer](https://www.gamedeveloper.com/game-platforms/anatomy-of-an-enemy-attack-in-dark-souls-3)
- **Attackers at once:** in melee games foes attack about every 2–3 s on average, not at the same time, and rarely from off screen. *Aztez* lets several attack together, but never two from the same category. — [Game Developer](https://gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- **Attack tickets:** a target has a number of open slots; each attack costs some, stronger ones more. — [Signals and Light](https://signalsandlight.substack.com/p/what-is-an-enemy-attack)
- **Hades 2 as a warning [opinion]:** a detailed critique says overlapping ground marks and effects that hide them make losses feel unearned, and that losing a run to that costs more than in a game with checkpoints. It also says unsafe close range pushes players to ranged builds. — [nex-3](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- **Nuclear Throne [opinion]:** a reviewer reports starting a level surrounded by nearly a dozen foes several times. **[snippet]** — [Game Informer](https://gameinformer.com/games/nuclear_throne/b/playstation4/archive/2015/12/16/fast-fun-and-frustrating.aspx)

### Our numbers [own calc from the code, Normal, floor 1 speeds]
| Enemy | Warning | Then | Time until it can hurt | Verdict |
|---|---|---|---|---|
| Slime | 0.25 s | short hop at 180 px/s | from 0.25 s when touching, about 0.6 s at 60 px | shortest warning; raise to 0.35 s |
| Shooter | 0.30 s | shot at 220 px/s | about 1.6 s at 280 px, 0.75 s at 100 px | fine; it also backs away |
| Turret | 0.35 s | 4 shots at 190 px/s | about 0.9 s at 100 px | fine; warned by light only, no warning sound |
| Charger | 0.45 s | charge at 430 px/s | about 0.6 s at 60 px | fine; a 200 px/s hero walks about 115 px |
| Fly, Chaser | none | contact at 90 and 60 px/s | – | fine: slower than every hero |

### Inferences
- A rule that can be tested: on Normal, **warning + travel ≥ 0.6 s** at the closest distance from which the attack may start, and **at most 2 aimed attacks begin within 0.5 s**. The second half matters more, because it is a choice between several threats.
- Blades stand closer, so they get less travel time. Safe openings after an attack (the Charger's daze: 0.9 s if it hits something solid, only 0.45 s if it does not) are what make a foe fair to them.

### Gaps
- No official wind-up tables for Dead Cells, Gungeon or Isaac were found.

## 5. Elites and champions

### Takeaway
Most games make elites **rare but strong**, with a changed behaviour. Ours are **common and mild**. Two well-known games later made champions rarer (Isaac, on Hard only) or announced weaker ones (Diablo 3).

### Cited findings
- **Isaac made them rarer:** the base chance on Hard was 20% before Repentance and is **5%** in Repentance. Normal has 5% too, so only Hard changed. 26 variants, many with a real behaviour (explodes, splits, turns invisible, pulls shots in). About ten of the odder ones are kept for the later chapters. — [Champions](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)
- Isaac excludes a long list of enemies from becoming champions. On Hard the drop comes only 33% of the time. — [same](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)
- **Diablo 3 planned to cut the gap** in patch 1.0.4 (preview blog, approximate targets, Inferno difficulty): elites about 10–25% less health, normal foes 5–10% more, *Invulnerable Minions* removed, other annoying affixes changed. — [developer blog](https://www.diablofans.com/news/47401-developer-blog-1-0-4-systems-preview)
- **Risk of Rain 2:** a tier 1 elite costs 6× and has 3–5× health and 2× damage; tier 2 costs 36× with 18× health and 6× damage. — [Directors](https://riskofrain2.wiki.gg/wiki/Directors)
- Its Twisted elites were changed after criticism: players got a longer window to react to the charged attack. — [PCGamesN](https://www.pcgamesn.com/risk-of-rain-2/seekers-of-the-storm-2-patch-elites)
- **Gungeon:** jammed foes appear at 0% without Curse, 1–2% at 1–4, 10% at 7–8 and 50% from 10. They have 3.5× health + 10, deal a full heart and are 50% faster. The **player's choices** raise the risk. — [Curse](https://enterthegungeon.wiki.gg/wiki/Curse)
- **Dead Cells:** 5% chance for an elite room in the first area; 50% for one wandering elite in the next. — [Quarters](https://deadcells.wiki.gg/wiki/Prisoners%27_Quarters), [Promenade](https://deadcells.wiki.gg/wiki/Promenade_of_the_Condemned) Nine elite abilities, and better loot. — [Enemies](https://deadcells.wiki.gg/wiki/Enemies)
- **Hades 1:** an elite Thug has 160 health plus 480 armour, about 27 sword hits instead of 7. **[second-hand]** — [hades_data.md](https://raw.githubusercontent.com/hbombheart1230-dotcom/haneol-heroes/main/docs/research/hades_data.md) In Hades 2 armoured foes can't be stunned or pushed until the armour breaks. **[snippet]** — [Hades Wiki](https://hades.fandom.com/wiki/Gameplay_mechanics/Hades_II)
- **Brotato:** no elite or horde waves on Danger 0–1, one on 2–3, three on 4–5; for the first two it is 60% elite, 40% horde. — [Waves](https://brotato.wiki.spellsandguns.com/Waves)

### Inferences
- Fewer champions that each **do** something beat many tinted ones. A change of rate also moves the economy, because every champion surely drops a heart, 2 coins, a bomb or a key.
- An opt-in elite room with a visible sign and a better reward gives the player a decision, as in Dead Cells and Slay the Spire.

## 6. Waves, room rhythm and pacing

### Takeaway
Waves make a room longer and give it a shape without more foes on screen. Contrast is the goal. For seeded runs and a leaderboard the pattern must be fixed when the room is made, not adapted to the player.

### Cited findings
- **Hades 1 [second-hand]:** 1–3 waves in Tartarus, 2–3 in Asphodel and Elysium, 3 in Styx. Two waves split 50/50, three split **30/15/55**, so the middle one is a breather. The next wave comes 1.0 s after the last foe falls; foes of a wave appear 0.175–0.225 s apart; wave one already stands there on entry. — [hades_data.md](https://raw.githubusercontent.com/hbombheart1230-dotcom/haneol-heroes/main/docs/research/hades_data.md)
- **Hades survival rooms:** hold out for 45 s (another guide says 30 s). **[snippet]** — [Hades Wiki](https://hades.fandom.com/wiki/Chambers_and_Encounters)
- **Isaac** keeps waves for special rooms: three in Challenge Rooms, two boss waves in Boss Challenge Rooms. — [Isaac Wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Normal_room)
- **Left 4 Dead:** build up, hold the peak for 3–5 s, let it fade, then rest for 30–45 s. The director changes **when** threats come, not how hard they are, and leaves bosses alone. — [Valve slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- **Brotato:** wave 1 lasts 20 s, +5 s each up to 60 s, wave 20 lasts 90 s. — [Waves](https://brotato.wiki.spellsandguns.com/Waves) At most 100 foes. **[snippet]** — [Enemies](https://wiki.biligame.com/brotato/Enemies)
- **Vampire Survivors:** one wave definition per minute with a minimum count and an interval; periodic spawns stop at 300 alive. **[snippet]** — [wiki](https://vampire-survivors.fandom.com/wiki/Enemies)
- **Spawn marks:** small developers and players on itch.io often name a mark before a spawn as the fix for unfair hits. **[opinion, snippet]** — [example](https://itch.io/post/895764)
- **Warning about length [opinion]:** a Gungeon review calls locked rooms with tough foes and weak guns extremely slow. **[snippet]** — [CGMagazine](https://www.cgmagonline.com/review/enter-gungeon-ps4-review-devolver-digital-dodge-roll-pc-rougelike/)

## 7. Comparison

| Game | Kinds in one area | Chosen by | Alive / group size | Waves | Elites | Later difficulty |
|---|---|---|---|---|---|---|
| **Ours (Normal)** | 2 / 3 / 6 | equal chance per foe | 2–4 / 2–5 / 3–6 | none | 12–18% per foe, ×1.0–1.6 health | health, speed, count, 2 traits |
| Hades 1 | about 8 / 13 / 9 / 5 | budget, 1 kind then more | cap 2–3 early, max 8 [second-hand] | 1–3 | armour +300% of health | bigger budget, elites |
| Isaac (Rebirth line) | 43–61 entries | hand-made rooms | not found | special rooms only | 5% (Hard was 20%) | new kinds, odder champions |
| Enter the Gungeon | about 34 incl. rare | hand-made rooms | not found | not confirmed | 0–50% by Curse, ×3.5 health | health ×1 to ×2.1 by floor |
| Dead Cells | 4–6 | density + rules per kind | not found | no | 5% room or 50% wanderer | **kinds swapped** + tiers |
| Nuclear Throne | 3–7 | weights per area | not found | no | loop only | **second pool per loop** |
| Slay the Spire | 10–14 encounters | weighted groups, no repeat in 2 | in the group | no | rooms of their own, relic | easy pool, then hard |
| Risk of Rain 2 | not counted | credits over time | cap 40, 5 per purchase | continuous | ×6 cost, ×3–5 health | credits + levels |
| Brotato | 22 + 8 elites | wave tables | cap 100 [snippet] | 20 per run | 0 / 1 / 3 special waves | new kinds per wave |
| Vampire Survivors | not counted | minute tables | cap 300 [snippet] | every minute | bosses in some waves | next table |
| Halls of Torment | 70+ over 6 stages | not found | not found | not found | 35+ bosses | not found |
| Tiny Rogues (solo) | own set per floor [snippet] | not found | not found | no | none listed | new foes after wins |

Sources are in the sections above. Gungeon's health steps: [Enemies](https://enterthegungeon.wiki.gg/wiki/Enemies).

## 8. Evidence against popular opinions

1. **"Harder is more fun."** 143 players rated top-down roguelike levels: difficulty and enjoyment were almost unrelated (Pearson −0.083, Spearman −0.194; both statistically significant but tiny, and slightly negative). An earlier platformer study had found the opposite. The game was simple and the effect tiny, so this only says: don't assume it. — [Biemer & Cooper 2024](https://pcgworkshop.com/archive/biemer2024solution.pdf)
2. **"Enemies near the player only make it harder."** In the same study closeness to enemies was the most used predictor of **enjoyment** too. But no model beat a plain baseline there, so it is weak support for foes that come to you. — [same](https://pcgworkshop.com/archive/biemer2024solution.pdf)
3. **"A better room has more enemies."** Early Hades rooms show 2–3 at a time [second-hand, above]. The last early-access patch of Hades 2 gave some late encounters slightly *fewer* foes; two reports name different regions (Summit or Olympus). **[snippet]** — [Siliconera](https://www.siliconera.com/last-hades-2-early-access-patch-is-11/), [GamePro](https://www.gamepro.de/artikel/hades-2-patch-notes-ueberraschungsupdate,3436775,seite2.html) GamesRadar found its rising density less enjoyable. **[opinion, snippet]** — [review](https://www.gamesradar.com/games/hades/hades-2-review)
4. **"You need a huge roster."** One area of Dead Cells shows 4–6 kinds and Nuclear Throne's Palace 3. What is large is the difference between areas.
5. **"More champions, more spice."** Isaac went from 20% to 5% on Hard, and Diablo 3 narrowed the gap. The reasons for Isaac's change were not found.
6. **"Random means varied."** Slay the Spire and Left 4 Dead both forbid quick repeats, because pure chance repeats itself. Our 29% single-kind rooms show it.
7. **"Hand-made rooms solve repetition."** A player's review of Hades says its hand-made rooms feel worn after a few runs and that boons carry the variety; others disagree. **[opinion, snippet]** — [Backloggd](https://backloggd.com/u/hause/review/166751), [Kotaku](https://kotaku.com/hades-level-design-is-less-random-than-it-seems-1845254545)
8. **"Balance it with data."** Mega Crit tracked the damage each enemy deals and still says data does not show how a fight feels. — [Game Developer](https://gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder)

## 9. Open questions
- No official numbers from Supergiant. The Hades figures rest on **one** third-party reading, and its table and formula disagree in places. Use them as a starting point, not as a norm.
- Not found: wave rules and foes per room for Gungeon, foes per room for Isaac, Halls of Torment's spawn tables, talks by Vlambeer on enemies.
- Fandom, ModDB and some press pages refused access or timed out; what they support is marked [snippet].
- How long our rooms really take was not measured. "3 s of firing" ignores aiming, walking and missing, so real rooms take longer.

## 10. What this means for a game like ours

**In one sentence:** first compose better with the six kinds we have, then add a few kinds that change target order, and only then touch numbers.

Effort: **S** = one place in the code, **M** = a new small system with tests, **L** = new behaviour, looks, sound and balance.

### Sorted by value against effort

| # | Idea | Value | Effort | Why |
|---|---|---|---|---|
| 1 | **Fair start positions:** at least 220 px from the entry, not on obstacles, Turrets away from doors | high | S | about 1 in 3 floor-1 rooms has a foe within 200 px |
| 2 | **Repair champions:** Plague leaves a warned poison pool, Zephyr also speeds up charges and Turret fire, Crimson Turret gets a real effect or is excluded | high | S | promised traits that do nothing |
| 3 | **Encounter catalog:** 8–10 written groups per floor with id, cost, weight and pool; no repeat within 2 rooms; easy pool for the first 2 fights | very high | M | ends single-kind and shapeless rooms with the present kinds |
| 4 | **Earlier variety:** a weak Shooter from floor 1 or 2, Chaser on floor 2, so the floors show 3 / 5 / 6 | high | S | floor 1 has no ranged foe at all; it is what everyone, also an examiner, sees first |
| 5 | **Two-wave rooms** in about a third of fights from floor 2: 50/50, ground mark for 0.8 s, next wave 1 s after the last kill | high | M | longer fights without more foes at once |
| 6 | **Support foe:** links to one ally that takes 50% less damage; the link is visible, never full immunity | very high | L | first real priority target; Diablo 3 shows why not to use immunity |
| 7 | **Lobber:** marks a circle for 0.9 s, then it bursts | high | L | moves campers; the boss floor marks can be reused |
| 8 | **Bomber:** runs up, stops, swells for 0.7 s, bursts; also hurts other foes | high | L | reward for clever killing; suits blades and ranged |
| 9 | **Attack tickets on Normal:** at most 2 aimed attacks start within 0.5 s, more on Hard and Nightmare | medium–high | M | fairness that grows with the roster; needed for 6+ foes |
| 10 | **Fewer but stronger champions:** Normal about 6–10% per foe, at most 1 per room on floors 1–2; +1 trait with behaviour | medium | S–M | follows Isaac; check keys, bombs and hearts afterwards |
| 11 | **Swaps for endless floors:** from floor 4 a second pool with variants (twin-shot Shooter, Turret with 6 arms, Charger that charges twice) | medium–high | M | after floor 3 nothing new appears today |
| 12 | **Opt-in elite room:** marked door, one two-trait elite plus helpers, better reward | medium | M | a decision; also a cheap test for the mini-boss idea |
| 13 | **Shield bearer:** 70% less damage from the front, opens after its strike or a parry | medium | L | only if both sides are fair: ranged heroes need room to walk around it |
| 14 | **Breeder:** a nest that hatches one Fly every 4 s, at most 3 | medium | M | a clock; the Weaver's egg sacs are a model |
| – | *Not advised:* adaptive difficulty | – | – | breaks "same seed, same run" and the leaderboard |
| – | *Not advised:* hundreds of hand-made rooms, swarms of 50+, immune foes | – | – | too much work, unreadable, or proven to annoy |

**Smallest package worth doing:** 1 + 2 + 3 + 4. No new art, and it changes nearly every room. **Next:** 5 and 6. **Then** 7 or 8, whichever plays better in a quick test.

### A first budget to start from [own idea; test and correct it]
Costs: Fly 1, Slime 2, Chaser 2, Shooter 3, Charger 3, Turret 3, a champion +2.
Today's averages come to about 4.5 (floor 1), 7 (floor 2) and 10.5 (floor 3) without champions, so budgets of **5 / 7 / 11** keep the difficulty and change only the mix. Rooms with two waves could then get about 1.4×, split in halves.

Rules for a valid group:
- at least 2 kinds, except in the first room of a run
- at most 2 Turrets, and at most 2 Shooters on floors 1–3 on Normal
- at least one foe that comes to the hero, so nobody can wait in a corner
- a new kind is first met alone or beside a kind already known
- every group can be won by a blade and by a ranged hero on Normal without the dash

### What to watch in this codebase
- **Seeds:** choose group, places, champions and **all waves** at once from `RunRng.ForRoom` when the room is made. The rule "not within 2 rooms" must not depend on the walking order, or the same seed gives different rooms. Deal the groups to the cells when the floor is generated.
- **Changed seeds:** this gives every existing seed new rooms. Release it between two daily runs, and check what happens to a run saved in the middle of a floor and to old leaderboard entries.
- **Waves touch more than spawning:** `EnemiesRemaining`, door locks, the slow last kill, the purse per room, the music for the last foe and the once-per-room relics must all wait for the last wave.
- **Permanent ids:** groups and new kinds go into C# catalogs, like items and bosses.
- **Tests that fit:** every group passes the rules above; no start closer than 220 px or inside an obstacle; each champion trait changes something measurable on each kind; same seed, same groups and waves in any walking order; the hero benchmark run on 3–4 typical groups instead of one fixed wave of eight.
- **Balance check:** the 0.25 s Slime warning is the shortest in the game. Make it 0.35 s, and give the Turret a quiet warning sound.
- **Measure before and after:** time per room, damage per room and which enemy dealt it, for a blade and a ranged hero. Then ask people which rooms they remember; the numbers won't tell.

## Fact check (2026-12-24)

A second pass tried to refute the claims that a plan would rest on. The note is complete; it does not break off.

| Claim | Result |
|---|---|
| Our pools, counts, 12% / 18% champions, room tables, 37% and 83% on Nightmare | Correct: read again in the code and recalculated |
| 7% / 13% of spawns within 150 / 200 px of the hero | Correct: recalculated from the 1280x720 room, the 104 px margin and the hero's entry point |
| Charger daze 0.9 s | Only after hitting something solid, else 0.45 s. **Corrected** |
| Hades budget, costs, waves, wind-ups | The cited file says so. **(not proven)** beyond that one third-party reading. Its cap table contradicts its own formula at depths 2, 5 and 8 |
| Slay the Spire: 14 / 13 / 10 encounters, easy pool, no repeat within 2 fights | Correct. Act 3 has 3 + 8 entries; 3 Darklings is in both. The wiki page calls itself unfinished |
| Dead Cells: 4 kinds, then 5 to 6; elite room 5%, wandering elite 50% | Correct. The swap was described too sharply. **Corrected** |
| Isaac champions 20% to 5% | Correct, but only for Hard. **Clarified** |
| Diablo 3 patch 1.0.4 | The source is a preview with rough targets, not the final notes. **Corrected**; what shipped is (not proven) here |
| Risk of Rain 2: 5 per wave, 40 alive, elites 6x and 36x | Correct |
| Left 4 Dead: Tank / Witch / nothing, no repeats, peak 3-5 s, rest 30-45 s | Correct: read in the slides |
| Difficulty against enjoyment, 143 players | Numbers correct: read in the paper. The enjoyment model lost to the plain average, so it can't support a design rule |
| Reaction time 350 / 325 ms, +50%, about double | Correct: read in the paper. Measured in a browser with 66 people, so the relative growth is safer than the absolute values |
| Gungeon jammed foes by Curse; Brotato waves | Correct. Gungeon also has 5% at Curse 5-6 and 25% at 9 |

**For the plan:** the rule "warning + travel >= 0.6 s" and the start distance of 220 px are our own proposals. No source proves them. Claims marked [snippet] and not listed here were not checked again.
