# Plan from the standpoint "the next run must feel different"

2026-12-24, code read at `5cb4ce9`. Nothing was built, run or tested. Every number below is a **proposal to be played and measured**
unless it says "today". `RM` = `scripts/systems/RoomManager.cs`, `Room` = `scripts/systems/Room.cs`, `BE` = `scripts/enemies/BaseEnemy.cs`, `DS` = `scripts/systems/DifficultyScaler.cs`, `RLG` = `scripts/environments/RoomLayoutGenerator.cs`.

## 1. The idea

**Each chapter gets its own rooms, its own groups of foes, one new foe and one rule. The player gets a say in the build.**

Why this order:
- Today every foe is an independent even draw at a random spot (`Room:732-747`), and one of five layouts is drawn evenly (`RM:1273`). 70% of floors repeat a layout; 29% of the fights on floor 1 have one kind of foe (`own_enemies_rooms_floors`).
- After floor 3 no ordinary foe is new. A new foe dropped into an even draw would only be more noise, so **composition comes before new foes**.
- About half of the twelve item moments in a run offer no decision. In a simulation, runs that take every treasure, shop and boss relic complete a pair in 33%; with two to choose from at all three, 55% (`build_variety`, one simulation, not repeated).
- Layouts, groups and a choice need no new art. One new silhouette is already on disk.

Three tests for everything here: Does it ask the player something new? Can a blade and a ranged hero both answer it on Normal without the dash? Could the user name the difference afterwards? If one answer is no, it is cut, even when it is finished.

## 2. Overview

| Phase | The player notices | Effort | Content number | When |
|---|---|---|---|---|
| 0 Honest rules | champions, freeze and pedestals do what they say | small pieces, medium together | 1 | before 4 January |
| 1 Rooms with a face | 24 layouts, written groups, no foe beside the door | medium | 2 | before |
| 2 Take one of two | a real choice in each treasure room | medium | 2 | before |
| 3 The Grave Guard, and a second wave | a new figure on floor 1, rooms that answer back | medium | 2 | before, first to be dropped |
| 4 One rule per chapter | grates, falling stars, the tide | large | 3 | after |
| 5 Two more foes | whom to kill first; where not to stand | large | 4 | after |
| 6 Endless that changes | floors 4+ stop being floor 3 | medium | 5 | after |
| 7 Builds for blades too | relics that change the hero power; reactions | large | 6 | after |
| 8 Guests and other forms | a surprise room on every second floor; the Goliath's second form | large | 7 | after |

Phases 1 to 3 are separate commits but **one exported release**, so old seeds break once. Every phase ends in a game that could be handed in. Effort is compared with finished work: small = the parry hint (`bcc8569`); medium = coins and shops; large = the hero signatures.

## BEFORE 4 JANUARY 2027

### Phase 0: Honest rules (no seed changes)
**Notices:** a green champion leaves poison, an orange one warns before it bursts, frozen foes stand still, a pedestal says "Mothkin 1/3".

| Thing | Today | New |
|---|---|---|
| Plague champion | +20% health and a tint (`BE:283`) | at death a cloud, radius 48; 0.5 s warning, 2.5 s active, 1 damage at most once per cloud; at most 3 clouds, the oldest fades |
| Volatile | 6 bullets in the moment of death (`BE:824`) | the husk swells for 0.45 s first. A blade hero 54 px away then has about 0.7 s instead of 0.25 s |
| Zephyr | no effect on a Turret or on a Charger's rush | Turret pause x0.75, rush speed x1.2; all warnings keep their length |
| Crimson Turret | contact damage nobody meets | its cross has 6 arms instead of 4 |
| Freeze | stops walking only; `CanAct` stays true (`BE:653`) | an ordinary foe cannot act and its timers wait. A frozen rush ends. Bosses keep their own rule |
| Hourglass text | "Freeze", but the code slows | the text says "slow" |
| Pedestal | badge only when a pair is completed | also "Mothkin 1/3" and "pairs with your Solar Core" (text exists in `PauseMenu.cs:505-515`) |

The cloud is smaller than a blade hero's usual distance on purpose: whoever stands where he struck is just outside.

**Groundwork, invisible:** `ContentVersion.Current = 1`, the number in the save and in the local run row, and a **fingerprint test**: hash grid, relics, room contents and drops of floors 1 to 4 for three seeds and one Daily date. If the hash changes and the number does not, it fails.

- **Files:** `BE`, `ChargerEnemy.cs`, `TurretEnemy.cs`, `StatusEffectManager.cs`, `ActiveItemData.cs`, `ItemPedestal.cs`, new `scripts/enemies/PoisonCloud.cs` and `scripts/systems/ContentVersion.cs`, `SaveManager.cs`, `GameManager.cs`, `ProgressionStore.cs` (new numbered migration, never edit a shipped one), `DatabaseManager.cs`, `EffectWarmup.cs`.
- **Tests:** `test_enemies`: each trait changes something measurable on each of the six kinds; a frozen Shooter, Turret and Charger do nothing for the whole freeze; new `test_content_version`; an old save without the number opens; `test_flashes`, `test_first_use`.
- **Effort:** small for each line, medium together because of the save and the database.
- **Risks:** real freeze makes the Stormcantor's dash and Bellshatter stronger: run the wave of eight before and after. The freeze fault was read, not seen, so the test comes first and must fail. The last foe's cloud and husk must go when the room is won, as bullets do.
- **Left out:** champion rates, burn strength (it raises the Pyre and needs a measurement), new traits.

### Phase 1: Rooms with a face
**Notices:** no room looks the same twice in a normal run. Groups look intended. Nobody stands beside the door or in a stone.

**Layouts: 8 per chapter, 24 in all**, as text grids with permanent ids. At most 6 fights per floor and 8 layouts per chapter, so a shuffled deck gives no repeat on floors 1 to 3 without any memory. Floors 4+ deal from all 24 in blocks of four floors (4 x 6 = 24).

| Sunken Crypt (low, orderly) | Astral Sanctum (round, open middle) | Veil Core (heavy, split) |
|---|---|---|
| `open_arena` (today's) | `cross_pillars` (today's) | `rock_cluster` (today's) |
| `corner_graves` (today's corners) | `broken_rows` (today's "pits") | `two_altars`: 3x2 blocks left and right |
| `grave_rows`: 3 rows of single stones, 3 cells apart | `ring_of_eight`: 8 single stones on a wide circle | `ribs`: 4 upright bars of 1x3 |
| `sarcophagi`: four 1x3 blocks lying flat | `crescent`: 5 stones in a shallow arc, open side to the middle | `slab_and_shards`: one 4x2 slab, 6 pots |
| `pot_cellar`: 14 pots, 2 stones | `twin_stars`: two diamonds of 4 | `diagonal_wall`: 3 blocks on a diagonal, 3 cells apart |
| `lone_tomb`: one 3x2 block off centre | `colonnade`: 2 rows of 4 pillars | `four_thrones`: 2x1 blocks facing the middle |
| `side_chapel`: stones on one half only | `scattered`: 9 single stones, 3 pots | `gauntlet`: 2 long bars, a lane of 5 cells |
| `crossroads`: 1x2 blocks beside the four lanes | `empty_vault`: 6 pots at the walls | `broken_crown`: 5 blocks in an open half circle |

- Each is mirrored left-right and up-down at random, which is safe because all doors are centred. Up to three cells may be a "maybe" stone (50%).
- The grid is centred: `OriginX` 120 to 154, `OriginY` 90 to 108 (today it sits 34 px too far left and 18 px too high).
- Rules a test can check: a hero-wide path joins all doors, marks and the middle; door lanes are free (columns 12-15 in rows 0-2 and 12-14, rows 6-8 in columns 0-3 and 24-27); **no pockets**, because no foe finds a path; nowhere a ranged hero stands that no foe can reach or shoot.

**Safe places:** every layout has 10 or more marks. A mark is at least **220 px from all four entries** (so the entry side does not matter), 40 px from every stone and 48 px from the next mark. Turret marks also have 90 px of free floor on two sides, so a blade can stand there.

**Squads: 8 per floor**, permanent ids. Costs: Fly 1, Slime 2, Chaser 2, Shooter 3, Charger 3, Turret 3, Grave Guard 3 (phase 3).

| Floor 1 (cost, kills) | Floor 2 | Floor 3 |
|---|---|---|
| `two_hops` 2 Slime (4, 2) easy | `horn_and_wings` Charger, 2 Fly (5, 3) easy | `eye_and_hounds` Turret, 3 Chaser (9, 4) easy |
| `drip_and_wings` Slime, 2 Fly (4, 3) easy | `pack` 2 Slime, Chaser, Fly (7, 4) easy | `crossfire` 2 Shooter, Charger, 2 Fly (11, 5) |
| `swarmlet` 3 Fly, Slime (5, 4) easy | `herders` Shooter, 2 Chaser (7, 3) | `gallery` Turret, Shooter, 2 Slime, Fly (11, 5) |
| `first_shot` Shooter, 2 Fly (5, 3) | `two_horns` 2 Charger, Fly (7, 3) | `two_eyes` 2 Turret, 2 Chaser (10, 4) |
| `covered_shot` Shooter, Slime, Fly (6, 3) | `bait` Charger, Shooter, Fly (7, 3) | `stampede` 2 Charger, 2 Slime (10, 4) |
| `hop_and_buzz` 2 Slime, Fly (5, 3) | `cloud` 4 Fly, Shooter (7, 5) | `screen` 4 Fly, 2 Shooter (10, 6) |
| `watch` Guard, 2 Fly (5, 3) | `wardens` Guard, 2 Slime (7, 3) | `shield_and_bow` 2 Guard, Shooter, Fly (10, 4) |
| `wet_watch` Guard, Slime, Fly (6, 3) | `mixed_pack` Charger, Slime, 2 Fly (7, 4) | `horn_and_eye` Charger, Turret, 2 Slime (10, 4) |

- Average kills per room: **3.0, 3.5 and 4.5, the same as today**, so scores (35 per kill) stay comparable. Average cost 5.0, 6.8 and 10.1.
- Until phase 3 is in, a Chaser stands in for each Guard. That already brings two new kinds, Shooter and Chaser, to floor 1.
- The rooms nearest the start get the easy squads first. No squad twice on a floor.
- At most 2 Turrets and 2 Shooters on Normal; from floor 2 at least one foe that comes to the hero in every squad.
- **Other modes and depth** keep today's averages: Hard adds one foe in every second room from floor 3; Nightmare uses the next floor's list and one foe more from floor 3; floors 4+ use floor 3's list, floor 5 adds one, floor 8 two; a cursed room one. Added foes come from the floor's pool under the same limits.
- The Shooter on floor 1 keeps its base values (0.3 s warning, one shot in about 1.8 s). Squads hold one of them there, never two.

**How it is built:** `FloorPlan.Make(seed, floor, grid, mode)` is a pure function. It deals layout, mirroring, squad and wave plan to the cells when the floor is made or loaded, from new names ("layout", "squad", "places", "waves"). So the walking order cannot matter. The curse roll keeps "content". A saved run needs only `ContentVersion`, not each room's plan, since the plan follows from seed and grid. That is less than `gap_content_version_and_seed_breaks` asks for; the price is that a run saved on the old build meets new rooms, and Continue says so in one sentence.

- **Files:** new `scripts/environments/LayoutCatalog.cs`, `scripts/enemies/EnemyCatalog.cs` (id, scene, cost, role), `scripts/enemies/SquadCatalog.cs`, `scripts/systems/FloorPlan.cs`; changed `RLG`, `Room:722-756`, `RM:88-114` and `1253-1277`, `DS:233-325`, `ContentValidator.cs`, `BalanceSheet.cs`.
- **Tests:** new `test_layouts` (24 layouts x 4 mirrorings: path, lanes, marks) and `test_squads` (limits, costs, no repeat in 1,000 drawn runs, kills per floor within 5% of today, same plan in any walking order); `test_seeded_rooms`, `test_enemies`, pinned seeds 4242 and showcase 11; wave benchmark on one squad per floor as well as on the fixed eight, all heroes that it covers.
- **Effort:** medium. The two catalogs are data; `FloorPlan` is the only new idea.
- **Risks:** a foe stuck behind stones (Chaser and Fly walk straight): the test drives one of each kind from every mark to the hero for 10 s. Floor 1 becomes harder through the Shooter: compare damage taken, and swap the two Shooter squads if it rises by more than 0.5 hearts. Stones hide loot, so pots per floor must stay near today's.
- **Left out:** room shapes, bigger rooms, more rooms per floor, new stone types, stones that return in won rooms.

### Phase 2: Take one of two
**Notices:** two pedestals in the treasure room. Take one, and the other crumbles to ash.

- Pedestals at x 540 and 740, y 360. Both show their text, pair and set progress. One is a relic that changes attacks or triggers on something, the other is drawn freely; two equal kinds of plain stat relics never stand side by side. Actives may appear on the free side only.
- Both are drawn when the floor starts and both leave the pool. The second id is saved in a new field `RoomChoices` ("x,y" to id). A save without it shows one pedestal.
- Shop, boss and secret room stay at one item, so a boss relic remains a surprise. Relics per run and the 150 points per relic stay the same.
- Pool repairs in the same break: Lantern Wisp leaves the secret pool (today 53% of first secret rooms with everything unlocked); Stormglass Vial, Witchfire Wick, Rubber Core, Swelling Ember and one Rare, Death Scythe, may also be sold (prices 15 and 22 already exist).
- **Files:** `RM:830-874`, `RerollPedestals` (`RM:756`, it finds the pedestal by position), `TakenItemRooms`, `ItemPool.cs`, `ItemData.cs`, `ItemPedestal.cs`, `SaveManager.cs`.
- **Tests:** new `test_treasure_choice` (one taken, other gone, back in the room, Continue before and after, Rite Candle rerolls both, Omen of Plenty adds a third that is not part of the choice); `test_save_continue`, `test_seeded_rooms`, `test_coins_and_shops`.
- **Before building:** repeat the pair simulation for *treasure rooms only*. The 55% stand for all three sources, so expect clearly less. If pairs rise by under 8 points, offer the choice at the boss too.
- **Effort:** medium (pedestals, saving per cell and rerolls exist).
- **Risks:** stronger heroes. Limit from the coin work: if a boss falls more than 10% sooner, weaken relics, do not raise bosses. The bench picks at random, so it needs a bot that takes the matching relic. Two items per floor use the pool up sooner in endless runs; look at floor 9.
- **Left out:** a choice of three, hidden weighting towards pairs, a paid reroll (phase 7).

### Phase 3: The Grave Guard, and a second wave
**Notices:** a swordsman on floor 1. From floor 2 some rooms are not over when they seem to be.

**Grave Guard** (`grave_guard`, floor 1 on): asks "are you standing too close?", which nobody asks today.
- 20 health, speed 70, contact 1. Within 80 px it stops, raises the sword for **0.55 s** (cone 80 px long, 45 degrees to each side), then strikes once for 1. The direction locks 0.25 s before the strike. Then it rests for **0.9 s**, and no new strike begins within 1.6 s.
- Blade: from 54 px away a step back of 40 px leaves the cone; 0.55 s of walking at 190 px/s is about 104 px. The rest is the opening.
- Ranged: it is slow and has no shot; it takes away the corner while a Shooter fires. A hero who keeps moving should rarely be hit.
- Look: `Swordsman_lvl1` (64 px, four directions, already on disk), darker, with a drawn helmet so it is not taken for the Bladesmith. **Without the packs** a code-drawn figure in `AssetGenerator.cs`. Check the row order of the sheet first (pitfall `b30946e`).

**Second wave:** in a third of the fights from floor 2, never in the rooms nearest the start, at most two per floor.
- The squad plus one foe of cost 2, split in halves. When the first half is down: 0.4 s nothing, then marks on the floor for **0.8 s** with a warning sound, then the second half rises, harmless by touch for 0.5 s, at marks at least 160 px from the hero (the planned mark or the next free one in a fixed order).
- Doors, coins, bullets leaving, slow last kill, trinket charge and the music's "last foe" wait for the real end.
- About one kill more per wave room, so roughly 45 points more per floor on Normal. Accepted, and the content number marks it.
- **Files:** new `GraveGuard.cs` and `.tscn`, `EnemyCatalog.cs`, `AssetGenerator.cs`, `PlaceholderSprite.cs`, `assets/art_manifest.json`, `SoundMix.cs`, `HitSounds.cs` (new sounds at the **end** of `SfxType`), `Room:715-797`, `MusicDirector.cs:151`, `RM:541-546`.
- **Tests:** `test_enemies` (warning length, lock, rest; a hero walking at 190 px/s who starts at the warning is not hit), new `test_waves` (doors never open between waves, purse paid once, leaving is impossible, bomb kills on the last foe, death between waves), `test_music`, `test_body_motion`, `test_first_use`, `test_flashes`, `test_smoke_tour`, `test_sound_voices`.
- **Effort:** Guard medium (Charger and Turret together were 465 lines, before sounds and body movement existed); waves medium.
- **Risks:** `EnemiesRemaining` reaching 0 is what wins a room today, so everything hanging on it must be found. The mark that depends on the hero's place is play, not seed: who and what stays seeded. **If time is short, drop the waves first, then the Guard;** the stand-in squads are complete without both.
- **Left out:** a parry against ordinary strikes (wanted, but it belongs to all foes at once), three waves, a mini-boss.

### Release "content 2"
1. 26 December: phase 0 as a build. 29 December: phase 1. 31 December: phase 2. Then phase 3. **Freeze on 2 January.** These are targets; what is not ready waits.
2. 2 and 3 January: full test run with `-Heavy`, wave of eight and squads, one evening of play by the user, repairs. No new content.
3. Hand out the build after 00:00 UTC (1:00 in Central European winter time). Continue tells old runs that the dungeon has changed; a Daily begun before is not ranked.
4. While it is in work, nobody plays a signed-in Daily on an unfinished build, since those rows could not be told apart.

## AFTER 4 JANUARY 2027

School has started: one phase at a time, each playable in an evening, and none begins before the last one was played. New content stops at a date fixed from the hand-in date.

### Phase 4: One rule per chapter
**Notices:** you know the floor with your eyes on your feet. Each rule is announced, can be left at walking speed and works on foes too.

| Chapter | Rule | Numbers |
|---|---|---|
| Sunken Crypt | **Bone grates:** plates rattle, then spikes rise | 4 to 6 plates of 72x72; asleep until the first kill; rattle 0.8 s, up 0.6 s, quiet 3.0 s; 1 to the hero, 8 to foes |
| Astral Sanctum | **Falling stars:** a circle, an impact, a rock that stays for 6 s | one every 4.5 s, radius 44, warning 1.1 s; 1 to the hero, 10 to foes; spot from the seed, never within 90 px of a door; at most 2 rocks |
| Veil Core | **The tide:** a pale band crosses the room | 160 px wide, 70 px/s, every 9 s. Inside it the hero deals +25% and foes' pauses are 25% shorter. No damage of its own |

- In half of a chapter's rooms, never in the first fight, never in boss rooms, so `BossAudit` and the measured fights stay valid.
- The tide does not raise damage to the hero: ordinary hits are 1 point and get rounded, so +25% would change nothing.
- Order: the grates alone, played by the user, then the other two. Art for a spike trap in 5 states is in the dungeon pack; drawn fallback needed.
- **Files:** new `scripts/environments/RoomHazard.cs` with three small classes (model: `WebZone.cs`), `LayoutCatalog.cs` (cells for plates), `FloorPlan.cs`, `Room.ClearRoom`, `DebugContent`, sounds, `GraphicsQuality`/"Calm Picture". **Tests:** new `test_hazards`: exit on foot from the middle of each, a bot that stands still beside every Turret, share of kills by hazards 5 to 20%.
- **Effort:** large (first hazard medium, the others small each). **Risk:** foes do not avoid anything, so grates may win rooms alone: lower the 8 first.
- **Left out:** pits (walkers cannot go round them), damage floors, hiding the map or health.

### Phase 5: Two more foes that change the order of targets
**Notices:** in the Sanctum a thread shows whom to kill first; in the Core the corner is no longer safe.

- **Veil Binder** (`veil_binder`, floor 2 on, cost 3): 14 health, speed 55, keeps 200 to 300 px away. Ties a visible thread to the ally with the most health within 320 px (0.6 s); that ally takes **half** damage, never none. New thread 1.5 s after a break. Binders never bind each other. Alone it stops fleeing and walks at the hero, so a blade never chases the last one. One per room on Normal.
- **Ash Thrower** (`ash_thrower`, floor 3 on, cost 3): 14 health, keeps 220 to 360 px away. Marks a circle of radius 40 where the hero stands, **0.9 s** later it bursts: 1 to the hero, 8 to foes. Pause 2.4 s. Within 90 px it cannot throw: the reward for coming close. The mark reuses `TelegraphDecal`.
- With seven or more kinds: on Normal at most 2 aimed attacks may begin within 0.5 s; the third waits its turn in spawn order.
- Each enters 2 new squads per floor. Decks grow to 10, nothing is removed. Each needs its own silhouette in grey; the Fly gets drawn wings and the Turret a stone base at the same time, because today both are recoloured slimes.
- **Files:** as in phase 3. **Tests:** thread never doubles, breaks at death and at room end; each new squad won by a blade and a ranged bot without the dash. **Effort:** large (two Guards plus the turn rule).
- **Risks:** "half damage" feels like a weak weapon if the thread is not seen: ask three people. **Left out:** shield bearer (needs flanking, hard on ranged heroes in the one-key mode), nests, a bomber.

### Phase 6: Endless that changes
**Notices:** floors 4 to 6 are the three chapters again under new names, with a twist read out at the door.

- Chapters in turn: 4 to 6 "Drowned Crypt", "Starless Sanctum", "Hollow Core"; 7 to 9 "Buried", "Shattered", "Last"; then again with numbers. Theme, layouts, rule and foes follow the chapter.
- **Swapped foes** instead of more health: from floor 4 30%, from 7 60% of these kinds: Shooter with two shots (20 degrees apart), Turret with 6 arms, Charger that turns once more (second full 0.45 s warning), each with one changed part in its silhouette.
- **One burden per floor** from the seed: *Crowded* (every fight has two waves, coins +4), *Restless* (hazards awake from the start, one more relic choice), *Marked* (one two-trait elite with an announced relic), *Quiet* (one fight less, no hearts). Shown on the banner and the map.
- 8 to 11 rooms from floor 4 on, so at least 4 fights; floors 1 to 3 keep their grids.
- **Files:** `RM:21, 267, 287-294, 404`, `DS:289-356`, `FloorPlan.cs`, `EnemyCatalog.cs`, banner through `HudSkin.cs`, never `HUD.cs`. **Tests:** `test_floor_layout` over 9 floors, `-BossMatrix` for floors 4 to 9 (old numbers predate the hero powers). **Effort:** medium. **Risk:** more rooms bring 120 points each; content number 5 marks it. **Left out:** steeper boss health, which waits for that measurement.

### Phase 7: Builds, for blades too
**Notices:** the same relic plays differently on each hero, and two statuses do something together.

- **Three relics that touch the hero power** (constants in `HeroPowers.cs:33-54`):

| Relic | Effect |
|---|---|
| `impatient_rosary`, Rare | the power needs one count less: star every 3rd, ice at 3, wisp every 2nd, toll every 4th, mark at 2, Rupture at 2 stacks. Stormcantor grounds for 35% instead of 25%; Pyre starts with a third of the charge |
| `echoing_vow`, Uncommon | the power also strikes the nearest foe within 120 px for half |
| `long_memory`, Common | counts do not fade and jump to the nearest foe when their bearer dies. For heroes without counts: +10% on the first hit on each foe |

- **Two for blades that tears can use too:** `rite_whetstone` (every third attack sends a crescent 140 px far at 50%), `closing_distance` (+25% to foes within 90 px).
- **Two reactions, always on:** burn on a slowed foe bursts for 1.5x the hero's damage and ends the slow; the third bleed stack on a poisoned foe spreads the poison within 70 px. Damage from them sets off nothing further.
- **Three bargains that turn:** three fights with a price, then a gift. No heart drops, then +1 heart (Vow-Keeper and Tithe Warden: +1 Ward or +10 coins). One more foe per fight, then +15% damage. No relic hints, then one free reroll.
- **Pairs for loose relics:** 18 of 51 belong to none; six new pairs, the weakest first. **Paid reroll** in the shop: 3, then 5, then 8 coins, once each. Dead finds skip a hero's pool.
- **Order inside:** first record offers and picks locally, and settle the aim question (section 4); then flat numbers to percent; then relics; reactions last.
- **Files:** `ItemData.cs`, `SynergyData.cs`, `ItemEffects.cs`, `HeroPowers.cs`, `CombatPipeline.cs`, `StatusEffectManager.cs`, `ItemPool.cs`, `RM:1052`. Ids of relics already fit the server's pattern; check this before release.
- **Tests:** one per relic, pair and reaction with a blade, a tear, the Pyre, the Vow-Keeper and the Tithe Warden; no loops of procs. **Effort:** large. **Risk:** blades are already far faster at bosses; the boss guard hides part of any gain, so measure rooms too. **Left out:** 20 or more relics at once, which would make pairs rarer.

### Phase 8: Guests and other forms
**Notices:** one floor in two has a room you did not expect, and the Goliath is not always the same Goliath.

- **Guest room**, added in an empty cell from its own stream, never replacing a fight and never on the only way: *Trial Bell* (ring it: three waves, then one of two relics), *Blood Altar* (half a heart buys 6 coins, twice; not for heroes with a locked health bar, who pay a Ward or are told why not), *Still Well* (stand still for 3 s: one Ward for this floor). New room numbers 6 to 8 are permanent.
- **Quenched Goliath** (`veil_goliath.quenched`): the furnace is out. Landings raise 3 slag blocks (at most 4, 8 s) instead of embers. They stop his fans, and his next leap shatters them. One sentence, same deck and rig. From floor 4, or in half of all runs from floor 1 if the user wants it. Own key in `BossRng`; passes `BossAudit` in all tiers; time within 25% of the plain form; no-dash bot alive on Normal; blocks never closer than 70 px to him, so blades reach him.
- **Two ways down**, last: each trapdoor names the next floor's burden and reward (needs phase 6).
- **Files:** `RM:24, 327-392, 533-583, 1253, 1308`, both maps, `Room:605-661`, `RoomLighting.cs`, `BossEnemy.cs`, `GoliathPuppet.cs`. **Tests:** `test_floor_layout`, `test_seeded_rooms` (knows types 1, 2, 4, 5), `test_goliath_boss`, `-BossMatrix`.
- **Effort:** large; each of the four parts can be released alone. **Left out:** a fourth boss, a mini-boss, a second version of floor 1. The last is the best candidate after this plan, since every run passes floor 1.

## 3. Not in this plan at all
Live server work, a ninth hero (needs the server first), hidden adaptive difficulty (breaks seeds), curses that hide the map, foes that cannot be hurt, longer fights through more health, camera work for big rooms, story and achievements (other plans), thesis text.

## 4. What it depends on
- **Aiming.** The default is one key that shoots where the hero last walked, and the bots measure the arrow keys instead (`gap_aim_mode_confounds_hero_balance`). So every new foe and squad is also **played by hand in the default mode with the Wanderer**. No health or damage of heroes is tuned here before aiming is decided.
- **The fight that stood still** (Stormcantor, third trial, 45 s, `04_Roadmap`). Look at it in phase 1: safe places may cure it, or stones may cause it.
- **Weak laptop:** two waves and hazards add little drawing, but nobody has measured one.

## 5. What must be asked of the user
Before phase 1:
1. May old seeds change once, at the release "content 2"? Unranked: a Daily begun before it.
2. May a Shooter and a new swordsman appear on floor 1 on Normal? It gets livelier, and perhaps a little harder.
3. Can you play about an hour after phases 1, 2 and 3 each? Without that, the next phase waits.

During the work:
4. Phase 2: does choosing feel better than being surprised? Only play answers this.
5. Phase 3: is the Guard told apart from the Bladesmith at a glance? Does a second wave please or annoy?
6. Please open the CraftPix licence page once and keep its text: is recoloured art allowed? Until then only tints at run time.

Later:
7. When is the hand-in? It fixes the last day for new content. 8. Should the Quenched Goliath appear on floor 1 or only from floor 4?
9. When do you want to deploy the Worker with the content number? The game works without it; Daily boards could mix two builds until then.

## 6. How to know that it worked
- Drawn runs: 0 repeated layouts and squads per floor in 1,000 runs of three floors; every foe at least 220 px from the entry.
- Bots: damage taken in rooms within 20% of today on floors 1 to 3; no boss more than 10% faster after phase 2.
- People: after three runs, "which room do you remember?" and "what was different this time?" Today's answer should be the boss. The goal is a room, a foe or a relic.
- If players name nothing after phase 1, stop adding and find out why, because phases 4 to 6 rest on the same idea.

## 7. Least certain
All enemy and hazard numbers; how much a choice in treasure rooms alone adds; whether players notice squads at all; whether the target dates hold. If only one phase can be done, do phase 1.
