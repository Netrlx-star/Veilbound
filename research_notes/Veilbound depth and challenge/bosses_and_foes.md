# Bosses and foes

Researched 2026-12-26 by reading the code and docs (nothing was built, run or changed) and by web research.

**How to read this.** Every claim is one of: *fact* (code, own measurement, developer or patch notes), *wiki* (community-written), *player opinion*, or *guess* (mine). "Search text only" means I saw the search result but could not open the page. All numbers in the designs are guesses to be tested. The evidence that the game is too easy is weak: one won run by the user (Mummer, Normal, 7:48, 49 kills, "too easy") plus bots.

**Short answer**

1. No ordinary foe has a warned close-range blow. Sword heroes win rooms by standing still and swinging. That gap matters more than foe health.
2. We have five foe roles and lack five: close-range enforcer, support, bomber, lobber, breeder.
3. Build order: champions that behave differently, plus attack tickets; then Grave Guard and Thread Binder; then Husk Bomber and Censer Lobber; then one boss form (Quenched Goliath); then one marked mini-boss room.
4. Boss forms are the cheapest new boss content, if they change one rule and not only numbers.
5. The Crimson Prior's room is a good idea. Its planned look is not. A cheaper mini-boss should test the room first.
6. Release 5 of the old report: Grave Guard yes, earlier and stronger; bone grates later.

## 1. How cheaply can an existing boss be made new?

### Takeaway

One changed rule plus one new move on an existing boss is a medium job; a new boss is a large one. Other games show that a form must change *what you do*. Forms also need several rounds of tuning. Build one (Goliath), test it, then do the others.

### Cited Findings

**Other games**

- *Wiki:* Isaac's boss champions usually change one or two things. Red Monstro comes as a pair, each with 55% less health and smaller. Black Dingle swaps three aimed shots for eight fixed ones and one long dash. Pink Haunt has fewer helpers, half health, and a beam that bounces once. [Isaac wiki, Champions](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)
- *Fact:* Hades' hard boss versions bring other Furies into the first fight, alone or both. Under the same setting the Hydra attacks slightly *less* often. The Minotaur's timing was changed first and his damage raised after. Bosses absorb excess damage so phases cannot be skipped. [Welcome to Hell patch notes](https://www.supergiantgames.com/blog/hades-welcome-to-hell-update-patch-notes/)
- *Fact:* tuning went on for months. A later update removed a whole Hydra phase to make the fight faster and deadlier, stopped players from avoiding one Fury for ever, reduced projectile tracking and adjusted the Furies' timings under the hard setting. [Long Winter patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- *Player opinion:* one player loved the Theseus and Minotaur version, but disliked a mini-boss version whose only change was more movement, and found some versions easier than the normal ones. [Steam thread](https://steamcommunity.com/app/1145360/discussions/2/2641874742484934492)
- *Writer's opinion:* Hades II's rival versions are better than the first game's because the new patterns matter more. [Gfinity](https://www.gfinityesports.com/article/hades-2s-vow-of-rivals-outshines-the-originals-extreme-measures)
- *Fact:* Furi's hard mode redesigned patterns and fights; it did not only raise numbers. [Furi design article](https://www.gamedeveloper.com/design/furi-some-tough-design-decisions-striving-to-make-a-memorable-game)
- *Fact:* in Returnal's Hyperion fight each projectile colour asks for one reaction, layers always leave gaps, and every version had to be beatable without being hit. [PlayStation Blog](https://blog.playstation.com/2021/05/28/returnal-the-making-of-that-unforgettable-hyperion-fight/)
- *Fact:* Cuphead's studio says the last phase should be neither the longest nor the hardest, and cut many ideas that distracted. [Game Informer](https://gameinformer.com/feature/2022/12/27/how-studio-mdhr-builds-a-cuphead-boss)

**Our game (facts from code and docs)**

- A second visit changes only health and an attack tier (0, 1, 2) that tops out on floor 5. `RoomManager` picks the boss by `(floor - 1) % 3`.
- Second visits get *shorter* for ranged heroes. Bot medians with a build (`docs/boss-measurements.md`, 2026-12-22, before hero powers):

| Boss, hero | First visit | Second | Third |
|---|---|---|---|
| Goliath, Wanderer | 40.2 s | 26.6 | 23.2 |
| Weaver, Wanderer | 45.4 s | 25.2 | 29.4 |
| Sovereign, Wanderer | 52.9 s | 48.9 | 43.4 |
| Goliath, Bladesmith | 15.8 s | 15.5 | 20.7 |
| Weaver, Bladesmith | 21.7 s | 18.2 | 22.0 |

- The Goliath barely tests a sword hero: a Bladesmith bot that stands still and attacks won in 18.7 s and survived 4 of 5 fights. The Weaver barely tests one either: the idle Bladesmith took 0 hearts in 60 s (and never won).
- `SpineBoss` plays attack data, so a new deck or phase is data plus custom steps. Ready parts: floor marks (`TelegraphDecal`: circle, line, ring, cone), `LoomThread`, `EggSac` and `IBreakable`, `WebZone`, `LightPillar`, `GoliathShockwave`, `VerletChain`, and the three puppets.
- `BossAudit` checks one boss's own attacks. It has no rule for a second source of bullets, a helper, or lasting blocks.
- `BalanceSheet` reads a boss's place in `BossCatalog` as its floor. A fourth entry needs an explicit floor first. `SpineBoss.Active` is a single static, so two spine bosses at once would fight over the health bar.

### Inferences

**What each kind of change costs (guess)**

| Change | Effort | Worth it? |
|---|---|---|
| Colour, name, more health | small | No. Players see through it |
| Arena change (pillars, blocks) | small to medium | Yes, if a boss move uses it |
| One rule changed + one new move | medium | **Best value** |
| Two old bosses together | medium to large | Later; needs `Active` and the health bar rebuilt |
| New boss | large | Not now |

**Form 1: Quenched Goliath** (`veil_goliath_quenched`). *Its furnace is out, so its landings raise stone instead of embers.*

- `crater_leap`: marks unchanged. Instead of eight embers it raises 1 slag block (radius 22, breaks after 20 damage or one Goliath landing). At most 4 blocks. Blocks stop shots of both sides.
- The next leap shatters blocks within 140 px into 6 fragile shards each. A cracked glow shows them for the whole warning.
- New move `slag_hurl`: 0.70 s warned lane, 48 px wide. It throws the nearest block. Parryable. Without a block it uses `ember_retch` with cold colours.
- Phase 2 (55%): two blocks per `twin_leap`; `cinder_rain` stays.
- Blade: blocks are cover, and breaking one near him feeds the Break meter (+10). Ranged: cover against the tears, but blocks also stop your shots, so you must move.
- Safety: never a block within 40 px of the hero, never three that close a corner, all vanish on Break and phase change.
- Art: existing puppet in cold grey, ember glow off; blocks drawn in code.

**Form 2: Moulted Weaver** (`shadow_weaver_moulted`). *She leaves her skin behind, and it repeats her last move.*

- After `veil_step` a husk (18 HP, `IBreakable`, at most 1, gone after 6 s) stays behind.
- 1.2 s later it repeats her last bullet move with the full normal warning and half the bullets.
- Breaking it first cancels the move and gives +20 Break.
- Blade: always something in reach while she is away, which is her weak point as a fight today. Ranged: a choice of target.
- Art: the puppet's body at half brightness, without legs, plus a drawn crack.

**Form 3: Uncrowned Sovereign** (`veil_sovereign_uncrowned`). *The crown has left his head and fights on its own.*

- The crown floats at 60 px/s. Every 4.5 s it fires a 10-shot ring with a gap of 3 shots after a 0.60 s warning.
- Hits push it away. A blade parry throws it at him (+25 Break); three ranged hits on it during its warning cancel the ring.
- It is silent while he is Exposed and never warns within 0.6 s of his own strike. In exchange he loses `rings` from his deck, so the total number of bullets stays similar.
- Art: crown as its own small node; the puppet without the crown.

**When forms appear.** From floor 4 always, because the endless floors are pure repetition today. On floors 1 to 3 only as an opt-in or on Hard and above. The choice comes from seed and floor through its own named `RunRng` stream, never from the profile, or the same seed would differ between players.

**New audit rules needed**

- Two sources never deal damage within 0.6 s of each other.
- Every lasting object has a cap.
- In every full deck a blade hero can reach one Exposed opening on foot from 96 px.
- Form fight times stay within 25% of the base boss, for blade and ranged.

**The old notes are partly wrong:** they said only one timing fix was listed for Hades' hard forms. The patch notes above show repeated changes over several updates. Plan a second tuning round for each form.

### Gaps

- I found no developer statement on how long a boss form takes to build. The effort words are guesses.
- I could not verify what each Hades II rival version changes; the page I tried returned 404.
- No reliable developer reasons for Isaac's boss champions.
- The boss table is older than the hero powers and uses only 5 fights per row.

## 2. What makes a mini-boss worth it?

### Takeaway

A mini-boss works when the room is announced, the player chooses it, the fight is short, and the reward is clearly better than a normal room. Build a cheap one first (the Gravewright). Build the Crimson Prior later, with its own drawn body.

### Cited Findings

- *Fact:* Hades made door signs clearer for elite, mini-boss and boss rooms, and each mini-boss changes in its own way under the hard setting. [Welcome to Hell patch notes](https://www.supergiantgames.com/blog/hades-welcome-to-hell-update-patch-notes/)
- *Fact:* Hades limited mini-boss encounters to one per region in a run. [Superstar patch notes](https://www.supergiantgames.com/blog/hades-superstar-update-patch-notes/)
- *Fact:* Hades reduced helpers and lasting hazards in such fights: fewer foes on the Barge, fewer poison puddles from the Vermin. [Long Winter patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- *Search text only:* the first hotfix after Hades II's full release stopped the Phantom mini-boss from draining life from raised servants; the press called it annoying. [PC Gamer](https://www.pcgamer.com/games/action/the-first-hotfix-for-hades-2-nerfs-one-jerk-miniboss-in-particular)
- *Search text only, opinion:* Hades II guides say marked doors are harder and the reward justifies it. [Gamepressure](https://www.gamepressure.com/hades-2/symbols-on-the-doors/zd1142e)
- *Writer's opinion:* in Returnal ordinary rooms can be more dangerous than the area's boss, and many risky choices hide their benefit, so the risk is not worth taking. [Super Jump](https://www.superjumpmagazine.com/returnal-cant-handle-the-risks-of-roguelite-design)
- *Fact:* Dead Cells took helpers and the rage bonus away from elites and improved their drops. [Update 13 notes](https://gameranx.com/updates/id/176944/article/update-new-dead-cells-the-13th-update-detailed/)
- *Fact (`reports/Veilbound boss update plan.md`):* the Crimson Prior is planned as an optional side room from floor 2, one phase with an upgrade at 50%, about 60% of a floor boss's health, 25 to 35 s, as a recoloured vampire at double size. Moves: Sanguine Lash, Rosary Fling, Blood Step. Estimate then: 4 days.

### Inferences

**Verdict on the Crimson Prior: keep the room and moves, change the look, build it later.**

- For: marked, optional, one phase, own reward. All fit the evidence. Shooting or parrying the rosary beads is good for both hero types.
- Against the look: three of our foes already use vampire sheets, so a big red vampire reads as "large Chaser". A drawn robe with a rosary on a `VerletChain` avoids the licence question and looks new.
- Against the time: 60% of the floor 2 boss is about 190 HP. The Bladesmith's 21.7 base DPS needs about 9 s of pure hitting, the Wanderer's 11.1 about 17 s. Expect 12 to 15 s for blades and 25 to 35 s for ranged.

| Prior's move | Warning | Counterplay |
|---|---|---|
| Sanguine Lash | 0.55 s, 140 px arc, parryable | Blade parries or goes behind; ranged stays beyond 140 px |
| Rosary Fling | 0.40 s flare per bead, 8 fragile beads | Shoot or cut a gap |
| Blood Step | 0.60 s mark where he appears | Walk off the mark, then strike |
| At 50%: beads return once | same marks | Leave the line back to him |

**Cheaper first: the Gravewright** (floors 2 and 3, about 150 HP on floor 2). A Grave Guard at double size on the boss spine, one phase:

| Move | Warning | Counterplay |
|---|---|---|
| Shovel sweep: cone 120 px | 0.70 s, gold cue 0.25 s, parryable | Step out or parry; ranged stay away |
| Ground slam: ring radius 90 | 0.90 s | Leave the ring; 1.0 s Exposed after |
| Raise: one Grave Guard at 50%, once | 1.2 s mark | Kill it or use the time on him |

- Room: at most one a floor, sign on the door, never on the only way to the boss, doors lock only after the hero steps in.
- Reward: choose 1 of 2 relics, *or* a key and 15 coins. The user already had too many stacked relics. If relic numbers are cut elsewhere, this room should *replace* a relic source, not add one.
- Technical: explicit floor in `BalanceSheet`; must not trigger boss achievements, Soul Ash or `BossDefeated`; own small health bar.
- Art: the Grave Guard's drawn sheet at 2x plus a shovel.

### Gaps

- No data on how often players take optional mini-boss rooms.
- Slay the Spire's run data (old notes: winners fought more elites) shows only a link, not a cause.
- I did not check how the map would show a new room sign.

## 3. Which roles do foes play, and which do we lack?

### Takeaway

A group is interesting when its foes ask different questions at once and the player must choose an order. We have foes that chase, rush and shoot. We have none that protect, throw over cover, explode among their own, breed, or hold ground up close. Avoid a foe that reflects or blocks everything.

### Cited Findings

- *Fact:* Hyper Light Drifter's lead says ordinary foes should not be clever alone, each extra foe makes a fight far harder, and fights are puzzles of mixed foes. A foe that deflected bullets and parried was cut, because it was unmanageable next to even simple foes. [Game Developer](https://gamedeveloper.com/design/how-i-hyper-light-drifter-i-balances-difficulty-with-fairness)
- *Wiki:* Dead Cells has real support foes: the Protector makes nearby foes invulnerable for several seconds with a short pause; the Defender protects one and runs away; the Apostate revives the dead. [Dead Cells wiki, Enemies](https://deadcells.wiki.gg/wiki/Enemies)
- *Fact:* Dead Cells had to add six foes because its common pool had become too small. [Shacknews](https://shacknews.com/article/117682/dead-cells-bestiary-update-185-patch-notes-better-balanced-beasts)
- *Fact:* Hades weakened its shielded foe: fewer of them, no spin attack on the normal version, longer openings. [Long Winter patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- *Wiki:* Gungeon's Gunjurer catches player bullets in a circle and fires them back, but melee swings and beams are not caught. It teleports, and killing it scatters its ring. [Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Gunjurer)
- *Fact:* Gungeon's team found hand-made rooms fairer and more fun than generated ones. [Game Developer interview](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)

**Our roles today (facts from code; floor 1, Normal)**

| Role | Foe | Notes |
|---|---|---|
| Fodder | Slime 12 HP, Fly 8 HP | Slime's warning is 0.25 s, the shortest in the game |
| Pursuer | Chaser 15 HP | Only touch hurts |
| Rusher | Charger 18 HP | 0.45 s warning, 430 px/s, dazed 0.9 s after a wall |
| Aimed shooter | Shooter 12 HP | 0.3 s warning, keeps 280 px |
| Zone maker | Turret 22 HP | Turning cross |
| Support, bomber, lobber, breeder, close-range enforcer | **none** | |

### Inferences

**New foes, in building order**

**1. Grave Guard (enforcer).** 32 HP, speed 65, contact damage as others.
- Within 84 px it plants its feet: warning **0.65 s**, aim lock 0.25 s, gold cue 0.25 s, parryable. Cone 90 px long, 50 degrees each way. Rest 0.9 s, during which it takes x1.5.
- Knockback resist 0.8; does not flinch while warning.
- Why 32 and not the old 20: Rupture bursts for 12 on the third hit, so three Bladesmith hits deal 31.5 in 0.6 s. A 20 HP Guard dies before its blow; a 32 HP one gets one blow off.
- Blade: step back 35 px or parry, then punish. At 190 px/s that is about 0.18 s plus 0.3 s reaction = 0.48 s, inside 0.65 s (hand calculation).
- Ranged: a slow wall that pushes you out of your corner.

**2. Thread Binder (support).** 14 HP, speed 45, keeps 220 px, no attack.
- After 0.8 s it ties a visible thread to one ally, who takes **50% less** damage. Never immune.
- Walking or striking through the thread cuts it for 3 s. Freeze or stun on the Binder drops it too.
- One per room. Never tied to another Binder or a Turret.
- Blade: cut the thread on the way, no need to chase her. Ranged: shoot her first.

**3. Husk Bomber.** 10 HP, speed 85.
- Within 70 px it stops and swells for **0.70 s**, then bursts: radius 72, 1 damage to the hero, 20 to foes. Killed early it still swells 0.45 s.
- Blade: hit it once so it flies into others, or kill and step out. Ranged: pop it inside a crowd. This is the "clever kill" foe.

**4. Censer Lobber.** 14 HP, speed 40, keeps 240 px.
- Marks a circle of radius 44 where the hero stands for **0.90 s**, every 2.6 s; at most 2 marks alive in the room. Its arc passes over stones.
- It never throws within 90 px of itself. So the safe place for a blade hero is beside it.
- Ranged: cover no longer protects you; keep walking.

**5. Crypt Nest (breeder).** 24 HP, does not move. Shakes 0.7 s, hatches a Fly every 4 s, at most 3 alive. Flies count as `IsSummon` (no loot, no kill credit). A clock for both hero types.

**6. Later, for the Space idea: Rift Stalker.** Marked ring 0.6 s, appears 140 px away, then a warned 0.5 s lunge.

**Do not build:** a shield bearer or bullet reflector. Hyper Light Drifter cut one, Hades weakened one, and it would hurt ranged heroes far more than blades.

**Example groups (guess; G Guard, B Binder, X Bomber, L Lobber, N Nest)**

| Floor | Group | Question it asks |
|---|---|---|
| 1 | G F F | Do I back away while flies come? |
| 1 | X S S F | Can I use the blast? |
| 2 | G B S S | Cut the thread or hit the slimes first? |
| 2 | L A A | Keep walking while being chased |
| 3 | G B H | Protected Guard, tears behind it |
| 3 | N L C | Clock, marks and a rusher |
| 3 | X X T A | Lead the bombers to the Turret |

First meeting of each new foe: with fodder only.

**Technical cost.** `EncounterCatalog.Audit` demands exactly six groups per floor, so raise it to 8 and keep the old six. New `FoeKind` values go at the end. Each foe needs a scene, a `HurtCause` with a tip, sounds, Codex entry and a test. Groups change what a seed gives: new `ContentVersion`. Put foes and champion changes into as few version steps as possible.

**Art, no new packs**

| Foe | Source |
|---|---|
| Husk Bomber | CraftPix `Slime3`, on disk and unused: a charred body whose attack row is an eruption. A very good match (I looked at the sheet) |
| Grave Guard | Own drawn sheet. `Swordsman_lvl1` and `lvl2` have complete attack rows, but look like the Bladesmith's younger brothers, so they would confuse |
| Binder, Lobber, Nest | Own 32 to 48 px sheets, like our Fly and Turret sheets |
| All | Drawn fallback, because `assets/licensed/` is never pushed |

[0x72's DungeonTileset II](https://0x72.itch.io/dungeontileset-ii) is CC0 and could be committed, but its 16 px style may clash.

### Gaps

- I found nothing reliable on how Gungeon or Nuclear Throne pair foes.
- `Slime2` (icy) is unused too; I did not design for it.
- Recolouring CraftPix art: the licence files on disk contain only a link, and the official page refused me (403). Store staff are quoted on itch.io as allowing it (*search text only*). The user should read and save that page before we recolour anything.

## 4. Which elite modifiers change behaviour?

### Takeaway

Our champions mostly change numbers or do something when they die. Give each one clear rule the player can see and answer. Make them a little rarer, and block unfair pairs.

### Cited Findings

- *Fact (code):* Crimson has x1.6 health and 2 damage. Zephyr x1.4 speed. Plague leaves a cloud at death, Volatile bursts at death. Zephyr does nothing on a Turret and does not speed up a Charger's rush. Chance on Normal: 12%, 13.5%, 18% on floors 1 to 3. Two traits at once start only on floor 8, long after the win.
- *Wiki:* Dead Cells gives every elite one extra skill, such as a clone, a rotating laser, crystals that shield it until broken, or a cage that hurts you for leaving. [Dead Cells wiki](https://deadcells.wiki.gg/wiki/Enemies), [1.1 notes](https://deadcells.wiki.gg/wiki/1.1)
- *Fact:* it later blocked unfair pairs and stopped one elite from teleporting next to the player. [Update 13 notes](https://gameranx.com/updates/id/176944/article/update-new-dead-cells-the-13th-update-detailed/)
- *Fact:* Path of Exile's developers replaced bundled modifiers with single-purpose ones with descriptive names, because complex fights came too often. [Path of Exile 3.20](https://www.pathofexile.com/forum/view-thread/3322245)
- *Wiki:* Isaac's champions include ones that heal others, split, leave a trail, or cannot be hurt until the others are dead. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Champions)
- *Fact:* Hades stopped its toughest foe class from dropping money and lowered how many elites can come at once in some encounters. [Superstar patch notes](https://www.supergiantgames.com/blog/hades-superstar-update-patch-notes/)
- *Search text only, opinion:* a popular Risk of Rain 2 mod gives support elites visible links and lets stuns stop them. [Elite Reworks](https://thunderstore.io/c/riskofrain2/p/Moffein/EliteReworks/)

### Inferences

| Champion | One rule | Answer |
|---|---|---|
| Crimson (Wrathful) | When an ally dies, it attacks next almost at once, with its full warning. Keeps x1.4 health | Kill it first, or be ready |
| Zephyr | After being hit, one side-step of 60 px with a 0.45 s mark (once per 3 s). A Charger's rush is 20% faster | Wait for the step, then strike. Not on Turrets |
| Plague | Drops a small pool every 3 s while alive (existing limit of two clouds) | Do not fight in its trail |
| Volatile | As today | Step back after the kill |
| **Shepherd** (new) | Allies within 140 px move 15% faster; ring visible | Kill it first or pull others away |
| **Echo** (new, Time) | Its attack repeats once at the same place 0.8 s later, with its own mark | Do not step back too early |

- Chance on Normal about 8 / 10 / 12%, at most one per room on floors 1 and 2. Fewer but noticeable.
- Every champion drops something, so fewer champions also mean fewer hearts, bombs and keys. Recheck the economy, or let them drop a bit more.
- One announced two-trait elite per floor 3, with a certain better drop, so the player meets this content before winning.
- Block: Echo with Turret, Volatile with Bomber, Shepherd with Nest, Plague with Binder.
- Show the one-word name over the foe and one shape as well as a colour (for colour-blind players).
- `HarmlessFor`, `ModifyIncomingDamage` and `ForceChampion` in `BaseEnemy` already give the hooks.

**Correction to older notes:** they said Plague does nothing. Release 1 fixed that; it now leaves a cloud.

### Gaps

- No data on which elite rules players enjoy, only opinions and changes.
- The champion chances are guesses; the economy effect was not calculated.

## 5. How can foes threaten a close-range hero fairly?

### Takeaway

Use warned blows that can be stepped out of or parried, followed by a longer rest than the warning. Do not use more touch damage, reflected hits or instant answers. And limit how many foes may *start* an attack at the same moment.

### Cited Findings

- *Fact (`docs/fight-rooms.md`, bots that never dodge, after release 2):* hits taken per fight on floors 1, 2, 3 are 0.47, 1.55, 3.33 for the Wanderer but only 0.12, 0.41, 0.63 for the Bladesmith. 36 of the Wanderer's 41 hits on floor 1, and 108 of 142 on floor 2, are Shooters' tears.
- *Fact (code):* blades reach 54 px and hits push every foe except the Turret away, so pursuers rarely touch a swinging hero.
- *Player opinion:* a Hades player finds the Gorgon hard with close-range weapons because the windows between her attacks are short, and names touch damage and jumping as what makes the Soul Catcher a menace. [Steam thread](https://steamcommunity.com/app/1145360/discussions/2/2641874742484934492)
- *Fact:* Hades made that Soul Catcher rarer, gave it less health and let it be knocked back; later it stopped untouchable foes from throwing the player back. [Superstar](https://www.supergiantgames.com/blog/hades-superstar-update-patch-notes/), [Long Winter](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- *Search text only:* the solo developer of Tiny Rogues calls melee still a difficult style, and strengthened it. [Patch notes](https://steamdb.info/patchnotes/10018984)
- *Fact:* in Doom (2016) a demon must ask for a token before attacking; tokens differ by attack type and by difficulty, and a better-placed demon can take one. [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)
- *Fact:* Kingdoms of Amalur gives the player a capacity for how many foes may come close and one for which attacks may run. Example: soldier 4 and troll 8 fill a capacity of 12, so a second soldier waits outside. Difficulty raises the capacities and leaves each foe unchanged. Shared cooldowns stop many foes from using the same area attack together. [Game AI Pro, chapter 28](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter28_Beyond_the_Kung-Fu_Circle_A_Flexible_System_for_Managing_NPC_Attacks.pdf)
- *Tutorial:* two attackers at once is a common starting value; ranged and melee can use separate slots. [Tuts+](https://code.tutsplus.com/battle-circle-ai-let-your-player-feel-like-theyre-fighting-lots-of-enemies--gamedev-13535t), [Signals and Light](https://signalsandlight.substack.com/p/how-do-simultaneous-enemy-attacks)

### Inferences

**Fairness rules for foes (a small `FoeAudit`)**

- Close blow: warning at least 0.55 s on Normal, 0.45 s on Hard, 0.40 s on Nightmare; aim fixed for the last 0.25 s; gold cue when it can be parried.
- The hero can leave the area on foot from its centre, at 190 px/s, with 0.3 s reaction time, or at least from normal sword distance.
- Rest after the blow is longer than the warning.
- No damage for hitting something, except where it was clearly marked before.
- Raise the Slime's warning from 0.25 to 0.35 s. It is below our own boss minimum.

**Attack tickets**

| | Normal | Hard | Nightmare |
|---|---|---|---|
| Aimed or area attacks that may start within 0.5 s | 2 | 3 | 4 |
| Close blows at once | 1 | 2 | 2 |

- A foe that already warns keeps its ticket. A Guard goes before a Chaser. A foe waits at most 1.5 s, so it never looks broken.
- Touch and movement need no ticket.
- Foe movement already uses unseeded randomness; only the deal (group, place, champion, drop) is seeded. So tickets change no seed. They do make fights slightly *easier* on their own, so ship them together with new foes, not before.

**How to judge.** In `bench_fight_rooms` the Bladesmith's floor 3 value should rise from 0.63 to about 1.0 to 1.5 hits per fight, with the Wanderer staying near 3.3 or falling. That bot never dodges, so it shows pressure, not fairness. Fairness needs a second bot that steps out of marks and should take almost none of the new hits without the dash.

### Gaps

- No study found that gives a fair warning time for this kind of game. 0.3 s reaction time is an assumption, also used in our boss rules.
- The user played a Mummer, whose weapon is random; I do not know which one that run had.

## 6. Foe counts and pacing

### Takeaway

Do not raise foe health much and do not simply add bodies. Add a second part to about a third of the fights on floors 2 and 3, with never more foes alive than today. This comes after the new foes.

### Cited Findings

- *Fact (code):* foe health is x1.10 per floor plus 8% per milestone: 1.31x on floor 3. All foes of a room are there from the start; waves do not exist.
- *Fact (docs):* median fight length on floors 1 to 3 is 9.3 / 11.4 / 18.8 s for the Wanderer and 6.8 / 7.1 / 8.9 s for the Bladesmith.
- *Fact:* Hades lowered the maximum number of waves and foes in Thanatos encounters after having raised their rate. [Long Winter patch notes](https://supergiantgames.com/blog/hades-long-winter-update-patch-notes)
- *Fact:* Hyper Light Drifter: each additional foe makes a fight much harder. [Game Developer](https://gamedeveloper.com/design/how-i-hyper-light-drifter-i-balances-difficulty-with-fairness)
- *Search text only, opinion:* a Returnal reviewer was frustrated by sudden ambushes of about a dozen foes. (I did not keep a page I could open; treat as weak.)

### Inferences

**Two-part fights**

- On floors 2 and 3, about one fight in three. Never on floor 1.
- The second part starts when one foe is left (or after 12 s): floor marks for 0.8 s, at least 200 px from the hero.
- Total foes 1.3 to 1.4 times today's number, but never more alive at once.
- The plan is dealt from the seed at the start, like the rest. New `ContentVersion`.
- Touches: door locks, last-kill slow motion, purse, music, relics that work once per room, `EnemiesRemaining`. This is why it is medium effort and comes late.

**Health.** A small rise on floors 2 and 3 (for example 1.15x and 1.45x) is reasonable *after* the relic stacking is settled. The bots show where the problem is: with 2 relics a floor the Sovereign falls from 46 to 26 s (sword Mummer) and 92 to 52 s (ranged Mummer), while the Goliath hardly changes. More health alone only makes the same fights longer.

**Release 5 of the old report, judged again**

| Item | Verdict | Why |
|---|---|---|
| Grave Guard | **Yes, earlier and changed** | It answers the biggest gap. 32 HP instead of 20, 0.65 s warning instead of 0.55, no flinch. One foe alone will not change "too easy", so ship it with the Binder |
| Bone grates | **Later** | First hazard in the game, asks nothing about target order, helps ranged heroes kite. Five spike frames are on disk (`spike_0..4.png`) when wanted |
| "Then stop and choose" | Replaced | The user asked for depth; the order below is the choice |

**Suggested order**

1. Champions with one rule each, Slime warning, attack tickets
2. Grave Guard and Thread Binder, 8 groups per floor
3. Husk Bomber and Censer Lobber
4. Quenched Goliath from floor 4
5. Marked room with the Gravewright
6. Two-part fights
7. Moulted Weaver, Uncrowned Sovereign, Crypt Nest, Crimson Prior

Steps 1 and 2 should share one `ContentVersion`. The game is finished and playable after every step. With school starting on 4 January 2027 and an unknown hand-in date, steps 1 to 4 are the part I would promise.

### Gaps

- The effect of these changes on difficulty is unknown until bots and at least two other people have played them.
- One person's run cannot say whether *new* players find the game easy. The user knows it better than anyone.
- How much damage relics should give belongs to the relic research, not here.
