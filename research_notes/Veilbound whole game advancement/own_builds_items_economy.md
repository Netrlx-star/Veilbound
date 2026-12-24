# Own game: heroes, items, builds and economy

Read on 2026-12-24 at commit `5cb4ce9`. Paths are relative to `scripts/` unless they start with `docs/`, `reports/` or `research_notes/`. Nothing was built, run or changed for this note.

**How to read the labels**

- **[F]** fact: stands in the code or in a measured table at the place named.
- **[C]** computed: arithmetic or simulation from facts; the assumptions are stated.
- **[R]** reading: my interpretation of facts.
- **[G]** guess: not measured, would need a playtest or a bench run.

**The simulation [C].** 20,000 runs per row with the real catalogs (51 relics, 12 actives, 19 synergies parsed from the source), the odds from `items/ItemPool.cs:46-57`, removal and fallback as in `ItemPool.cs:110-153`. Three floors, Luck 0, player takes everything offered, last active found is the one held, the third boss's relic is not counted (the run is won). Trinkets, curses, starting items and actives swapped back are left out, so synergies with the Cracked Bell and starting-kit pairs are not counted. "Fresh" means every item an achievement unlocks is still locked (`systems/AchievementCatalog.cs`); "all" means everything is unlocked.

**Age of the boss numbers.** `docs/boss-measurements.md` is from 2026-12-22 and older than the hero powers and the coin purse. `docs/test-results.md` (2026-12-23 23:20) is newer but covers three heroes only. In both, "build" means two random relics per floor (`tests/game/test_boss_fights.gd`, function `fight`), no actives and no choosing.

---

## 1. The short version

1. The game has strong rule-changing items, but a run hands them out blind: every treasure room and every boss shows **one** item. The only answers are take or leave.
2. A normal run offers about 12 pedestals and up to 3 curses. A player who enters only treasure and boss rooms completes any pair or set in about **10%** of runs. With a choice of 2 it would be about 31%, with a choice of 3 about 53% [C].
3. Unlocking more items makes synergies rarer, because the pool grows and the pairs do not: all rooms taken, 59% of fresh runs get a pair, 40% with everything unlocked [C].
4. Items matter a lot for tears and little for blades and the Pyre. Against bosses a build cuts the Wanderer's time by 38% but the Pyre's by 13% and the Vow-Keeper's by 12% (section 3).
5. The shop sells the plainest items in the game: on a fresh save seven number relics or utilities and three actives, never a Rare.
6. Several items are dead or free of their drawback for particular heroes, because no pool looks at the hero.
7. Slow and freeze only touch walking speed. A frozen Shooter or Turret keeps firing.

---

## 2. Heroes

### 2.1 Base kits [F] (`systems/CharacterDef.cs:147-310`)

| Hero | Attack | Health (half-hearts) | Damage | Delay | Base damage per second [C] | Special |
|---|---|---|---|---|---|---|
| Wanderer | tears | 6 | 4.0 | 0.36 | 11.1 | every 4th tear x1.25 |
| Bladesmith | blade | 8 | 6.5 | 0.30 | 21.7 | bleed, Rupture 12 at 3 stacks |
| Pyre Acolyte | charge | 6 | 3.0 | 0.45 | 6.7 (sparks), fireball 3.0x after 0.8 s | burn, starts with Ember Censer |
| Vow-Keeper | blade | 2, locked | 8.0 | 0.32 | 25.0 | 2 regenerating Wards |
| Mummer | random each run | varies | varies | varies | varies | random weapon and relics |
| Stormcantor | tears | 5 | 2.4 | 0.28 | 8.6 | chain, stunning dash |
| Tithe Warden | blade | 1, locked | 5.5 | 0.34 | 16.2 | coins are health, starts with 15 |
| Sundered | tears | 6 | 2.98 | 0.40 | 7.5 per soul | two bodies |

Lines: Wanderer 166, Bladesmith 186, Pyre 205, Vow-Keeper 227-229, Stormcantor 265, Tithe Warden 286-288, Sundered 307. Powers: `player/HeroPowers.cs:33-54`.

### 2.2 Which heroes play differently

- [R] **Really different:** Pyre (charge and release, `player/PlayerController.cs:946-960`), Tithe Warden (the purse is the health bar, `:1234-1262`), Sundered (two bodies), Vow-Keeper (two half-hearts plus Wards that return).
- [R] **Close pairs:** Bladesmith and Vow-Keeper share the same swing, arc and reach formulas (`PlayerController.cs:1076-1080`); defence separates them, not offence. Wanderer and Stormcantor share the tear attack; the chain and the dash separate them.
- [F] The powers of the melee heroes are flat: Rupture 12 (`enemies/StatusEffectManager.cs:104`), frost 13, foxfire 10 in blade runs, toll 6 per coin (`HeroPowers.cs:39-51`). The Wanderer's star, the ranged wisp and the Stormcantor's grounding are shares of damage.
- [R] So a hero power fades with depth for blades (enemy health grows by about 10% per floor, `systems/DifficultyScaler.cs`) and scales for tears. No item makes any hero power stronger or changes it.

### 2.3 Elements

- [F] Eight heroes, nine element entries (`systems/HeroElement.cs`). An element decides the look and the power. No code compares one element with another, or an element with a foe or a status.
- [R] "Element" is therefore a costume with one ability. A player who reads "frost" and "fire" will expect them to interact with Slow and Burn, and with foes that resist or fear them. Nothing does.

---

## 3. What items do to each hero, measured

Median kill time with build divided by kill time with bare kit. Below 1 is faster.

| Hero | 2026-12-22, geometric mean of 9 pairs (3 bosses x 3 modes) | 2026-12-23, 3 pairs (Normal) |
|---|---|---|
| Stormcantor | 0.55 | - |
| Wanderer | 0.62 | 0.61 |
| Sundered | 0.69 | - |
| Tithe Warden | 0.82 | - |
| Bladesmith | 0.83 | 0.76 |
| Pyre Acolyte | 0.87 | 0.90 |
| Vow-Keeper | 0.88 | - |
| Mummer | 0.92 | - |

[C] from `docs/boss-measurements.md` and `docs/test-results.md` (dodge bots). Examples on Normal, newest table: Wanderer against the Sovereign 110.7 s to 54.2 s; Bladesmith 48.1 to 30.1; Pyre 50.4 to 45.9; Weaver with the Pyre 28.1 to 25.6.

Why, from the code:

- [F] Extra shots double or triple tears, but give a blade only +30 degrees of arc per shot (`PlayerController.cs:1076-1077`).
- [F] Pierce, bounce, split and homing give a blade one echo at 40% damage (`:1073`, `:1105-1124`). Only the first such item adds the echo; later ones only change it.
- [F] The Pyre's charge time is a constant 0.8 s (`:937`). Quickening Shard and Bloodlust do nothing for the fireball.
- [F] The boss guard lets as little as 40% through outside openings when damage comes fast (`bosses/spine/SpineBoss.cs:253-279`). [R] Heroes who already hit hard run into it first.
- [R] The ranged heroes have the build game. A blade hero's sixth relic is worth little against a boss, and the player can feel that as "my items do nothing".
- **Caution:** the Mummer's 0.92 mixes different random weapons and has few seeds; do not build on it. The bench does not measure rooms, where area items are worth more.

---

## 4. Relics

### 4.1 Counts

[F] 51 relics, 12 actives, 6 trinkets, 5 Omens (`docs/design.md:78`; relics in `items/ItemData.cs:75-521`). [C] By pool, counting an item in every pool it is in:

| Pool | Relics, all | Relics, fresh | Actives, all | Actives, fresh |
|---|---|---|---|---|
| Treasure | 12 C / 20 U / 7 R | 10 / 11 / 3 | 3 / 4 / 2 | 3 / 2 / 1 |
| Shop | 9 C / 1 U / 0 R | 7 / 0 / 0 | 2 / 2 / 0 | 1 / 2 / 0 |
| Secret | 1 C / 3 U / 2 R | 0 / 3 / 2 | 0 / 1 / 2 | 0 / 0 / 1 |
| Shrine (curses) | 6 U | 2 U | - | - |

[F] 23 of 51 relics and 6 of 12 actives start locked, 5 of 6 trinkets and all 5 Omens too. All five Omens and the Wax Seal hang on one achievement, "Persistent", with target 10 (`systems/AchievementCatalog.cs`). [R] A new player meets four item slots of which two are nearly empty for the first ten runs.

### 4.2 Items that only change a number

| Item | Effect [F] | Line in `ItemData.cs` |
|---|---|---|
| Veil Tear | +1.5 damage | 84 |
| Quickening Shard | -0.10 s delay | 93 |
| Astral Boots | +50 speed | 102 |
| Soul Vessel | +1 heart | 111 |
| Heavy Reliquary | +1 damage, -10% shot speed | 246 |
| Ghost Needle | +0.8 damage, +120 range | 120-121 |
| Lucky Knucklebone | Luck +2 | 351 |
| Hollowed Heart | +2 damage, -1 heart | 401 |

[C] The six relics tagged `Stat` (Veil Tear, Quickening Shard, Astral Boots, Soul Vessel, Ghost Needle, Heavy Reliquary) are 28% of the relics from treasure and boss rooms on a fresh save and 44% once every shop relic is bought too; with everything unlocked 24% and 28%.

[C] The same number is worth very different things:

| Item | Wanderer | Bladesmith | Vow-Keeper | Stormcantor | Pyre |
|---|---|---|---|---|---|
| Veil Tear | +37.5% | +23% | +19% | +62.5% | +50% |
| Quickening Shard | +38% rate | +50% | +45% | +56% | 0% on the fireball |

[R] These Commons are stronger than most Rares and Uncommons that do something interesting. Taking the boring item is often right.

### 4.3 Items that change how you play

- **Shot shape:** Twin Prism, Trinity Core, Death Scythe, Rubber Core, Splinterglass, Hollow Comet, Swelling Ember, Returning Sickle, Gravebloom.
- **On hit:** Thorned Rosary (25% bleed), Stormglass (50% arc) (`items/ItemEffects.cs:74`, `:92`).
- **On kill:** Ossuary Drum 10%, Carrion Moths 20%, Witchfire Wick, Lingering Shade (`:148-160`).
- **Rhythm:** Bloodlust Sigil builds to +67% attack rate and resets at room clear (`:135-145`, `:170`); Sermon Bell every 6th attack (`:205-217`).
- **Conditional:** Last Vigil, Executioner's Brand, Gilded Edge.
- **Familiars:** Orbiting Skull, Spectral Blade, Gargoyle Pup, Grave Moth.

[R] That is a good list. What is missing are items that change **decisions between rooms** (route, shop, health as money) and items that touch the dash, the bomb, the parry or the hero power. Bombs and keys have exactly one item each.

### 4.4 Builds that are really different

[R] By the pair or set that carries them, and how likely each is [C] (all rooms taken, everything unlocked / fresh):

| Build | Carried by | Chance |
|---|---|---|
| Shatter | Glacial Lance: x1.75 on slowed foes (`player/CombatPipeline.cs:93-99`) | 0.3% / 1.2% |
| Affliction | Caustic Flame: poison and burn, corpses explode | 0.4% / 1.3% |
| Ricochet | Reaper's Ricochet, Arcing Ricochet | 7.5% and 2.5% / 23% and - |
| Storm of tears | Prism Storm, 5 shots in total | 7.5% / 23% |
| Bleed and low health | Bloodsworn, Bloodletter, Last Vigil | 7.7% / 10.7% |
| Hoard | Usurer's Blade, Gilded Edge | 12.8% / - |
| Fire bodies | Ashbound, Pyre Harvest | 0.1-0.3% / 0.3% |
| Moths, Bones | Mothkin, Ossuary | 2.6% / - and 0.7% / - |

[R] **The builds with the strongest identity are the rarest.** The common ones are common because both halves sit in the small shop or secret pools. The most frequent pair on a fresh save, Wind Walker (24%), is a shorter dash cooldown from two stat Commons.

[F] 18 of 51 relics belong to no pair or set: Veil Tear, Soul Vessel, Wraithglass Lens, Heavy Reliquary, Winter's Hymn, Lucky Knucklebone, Hollowed Heart, Blindfold Veil, Returning Sickle, Lingering Shade, Bramble Mail, Gravedigger's Spade, Warden's Keyring, Spectral Blade, Pact of Hunger, Gambler's Eye, Bargain of Bones, Ember Covenant. So do 7 of 12 actives: Astral Burst, Crucible, Bellshatter, Coin-Eater, Mirror, Rite Candle, Gravecall Horn (`items/SynergyData.cs:40-183`). [R] All six curses are in that list, so taking a curse never leads to anything more.

### 4.5 Dominant

- **Last Vigil on the Vow-Keeper and the Tithe Warden.** [F] It is on at 2 half-hearts or less (`ItemEffects.cs:847`); they have 2 and 1 at most. A Common gives them +30% damage and +15% speed for the whole run.
- **Hollowed Heart on the same two.** [F] Their maximum is locked (`player/PlayerStats.cs:172`), so the lost heart never happens and +2 damage is free.
- **Glacial Lance** for anyone. [F] x1.75 on every non-proc hit on a slowed foe, bosses included (then the guard applies). [R] The strongest pair, and the rarest with it.
- **Twin Prism and Trinity Core for tears.** [C] Twin Prism is about x2.25 for the Wanderer if both tears land.
- **Rally makes healing items weak.** [F] A hit costs one half-heart on Normal in early floors (`DifficultyScaler.cs:167-182`), and any own hit within 2.5 s wins one back (`PlayerController.cs:1288-1331`). [R] Healing and Vampiric Thorn (half a heart per 25 kills, `ItemEffects.cs:120`) compete with something every hero has for free.

### 4.6 Dead or nearly dead

| Item | Why | Place |
|---|---|---|
| Tithe Purse | [F] costs 10, pays 1 per 10 coins held, at most 5, only on a floor change. [C] A 3-floor run has two changes, so at best it returns its price, and only with 50 coins held | `ItemEffects.cs:189-192` |
| Gilded Edge | [F] +0.1 damage per 5 coins. [C] Needs 75 coins held to match a Veil Tear; a run earns far less than that (section 8) | `ItemEffects.cs:848-865` |
| Usurer's Blade | [R] a pair made of those two; also the most common pair in the unlocked pool with shops (12.7%) [C] | `SynergyData.cs` |
| Warden's Keyring | [F] sold in the shop, gives 2 keys, and the only door that takes a key is the shop's | `systems/Room.cs:129` |
| Lucky Knucklebone | [C] +4 points of Rare chance on about 9 later pedestals, so about 0.36 more Rares per run | `ItemPool.cs:54` |
| Viper Fang | [F] weaker number than Solar Core (0.5 against 0.8) and poison ticks every 0.75 s against 0.40 s for burn; same pool and rarity. [C] burn deals about 1.9x per second | `ItemData.cs:170,180`; `StatusEffectManager.cs:172` |
| Stormglass Vial against a lone boss | [F] the arc needs a second foe | `ItemEffects.cs:92` |
| Gravebloom with Returning Sickle | [F] blooms only at full range or on a wall; the sickle triples the range | `player/ProjectileBehaviours.cs:70-90` |
| Ember Covenant on the Pyre | [R] he already burns, so only the drawback is new | `ItemData.cs:514-519` |
| Wax Seal | [F] one charge per floor, against one per cleared room | `RoomManager.cs:546` |

**Tithe Warden, dead because healing does nothing to a maximum of 1:** [F/R] Soul Vessel, Vampiric Thorn, Pact of Hunger, Omen of the Hearth. Crimson Chalice and Bloodbound Dagger can never be used, because both ask for more than one half-heart (`PlayerController.cs:535-541`). The Coin-Eater Idol eats 5 coins, which are his health. Bargain of Bones never costs him anything (`:686`).

[F] The pools never look at the hero (`ItemPool.cs:148-149` checks pool, removal and unlock only). An item also leaves the pool when it is shown, not when taken (`:36-42`), so a dead item costs a full pedestal.

---

## 5. Actives, trinkets, Omens

### 5.1 Actives (`items/ActiveItemData.cs:61-183`, effects `PlayerController.cs:551-666`)

- [F] Astral Burst deals a flat 10 and Bellshatter a flat 5; neither follows the hero's damage or the floor.
- [F] One charge per cleared room (`RoomManager.cs:546`). [C] A floor has 6-10 rooms; without the start, boss, treasure and shop rooms that leaves 2-6 fights plus the boss. Gravecall Horn (6 charges) is ready about once a floor or less often.
- [R] The good ones change a moment: Shadowstep Charm, Mirror of Rebuke, Rite Candle, Gravecall Horn. Four of the six locked actives are among them.
- [F] Picking up an active leaves the old one on the floor (`docs/design.md:94`). [R] This is one of the few real choices in a run.

### 5.2 Trinkets (`items/TrinketData.cs:20-25`)

- [F] Six trinkets, one slot, 7% drop per cleared room (`RoomManager.cs:693-710`), or the shop with the Pilgrim's Token.
- [R] The slot works but has too little in it. On a fresh save the only possible trinket is the Moth-Eaten Glove, so every early trinket is the same.

### 5.3 Omens (`TrinketData.cs:49-53`)

- [F] Five, all behind one achievement, 10% drop, or in the shop for 5 or 7.
- [R] Lantern and Gate save walking time; Hearth and Veil save a life; only Plenty changes the build.
- [F] Plenty says "Spawns a second item choice here", but it puts down one more free pedestal and nothing is chosen (`RoomManager.cs:804-812`). An earlier plan meant a choice of two (`reports/Veilbound content expansion plan.md:227`).

---

## 6. Statuses

- [F] **Slow and freeze only change `MoveSpeed`** (`StatusEffectManager.cs:206-211`). `CanAct` is true for every normal enemy (`enemies/BaseEnemy.cs:653`; only the boss base overrides it, for the intro). Therefore:
  - a frozen Shooter keeps its fire timer running and shoots (`enemies/ShooterEnemy.cs:81-96`);
  - a Turret has speed 0 and is not affected by either (`enemies/TurretEnemy.cs:33`, `:55-71`);
  - a Charger's rush uses its own `_chargeSpeed` (`enemies/ChargerEnemy.cs:166`), so a frozen one still charges at full speed;
  - touching a frozen foe still hurts (`BaseEnemy.cs:409-416`).
- [R] So "stun", "freeze" and "frozen solid" (comment, `StatusEffectManager.cs:13`) do not hold what players expect for three of the foes where it matters most. Cracked Bell, Bellshatter, Sermon Bell with Tolling Dusk, the Stormcantor's dash and Frozen Hour all rest on this. **Worth checking in the game first; I read it, I did not play it.**
- [F] Bosses do it properly: freeze halves their time for 1.5 s, then 8 s of immunity; slow is 0.85 (`SpineBoss.cs:230-243`).
- [F] **A burn or poison keeps the strength of its first application.** A second one only lengthens it (`StatusEffectManager.cs:110-142`). [C] Pyre: ember first gives 1.2 per tick (3 per second), fireball first gives 3.6 (9 per second), for as long as it is refreshed. [R] The order of the first two hits decides two thirds of the burn, and nothing tells the player.
- [F] Bleed has no damage of its own; only the third stack does something (`:113-126`).
- [F] The only status interactions are pairs of items (Glacial Lance, Caustic Flame, Bloodletter). Statuses do not react to each other. [R] This is the largest unused space for builds: 5 statuses already exist, have colours and icons, and work on bosses.

---

## 7. Pools and choices in a run

### 7.1 What a run offers

- [F] Each floor has 6-10 rooms with one boss, one treasure room, one shop and normally one secret room (`RoomManager.cs:21-22`, `:319-341`, `:392`).
- [F] Pedestals per floor: treasure 1 (`:861-874`), shop 1, secret 1 plus 1 curse (`:1006-1035`), boss 1 (`:1364`).
- [C] Three floors: about 12 pedestals and 3 curses. A run where everything is taken ends with about 8 relics and 2 to 3 actives found.

| Decision | Per run, at most | Real? [R] |
|---|---|---|
| Treasure room item | 3 | no, one free item |
| Boss relic | 2-3 | no, one free item |
| Shop: relic, Omen, heart, bomb, key | 3 visits | yes, about one relic per floor is affordable |
| Curse | 3 | yes, but the curse leads to no pair |
| Active, trinket or Omen swap | about 3-5 | yes |
| Room order, and a bomb on a suspected wall | every floor | small |
| Vestment, trial, difficulty, seals | before the run | yes |

[R] **Of about 12 item moments, six are pure luck.** The player meets a build; they do not make one.

### 7.2 What a choice would do [C]

Treasure and boss rooms only, player prefers what completes or continues a pair:

| Items shown | Any pair or set, fresh | all unlocked |
|---|---|---|
| 1 (today) | 10% | 10% |
| 2 | 31% | 31% |
| 3 | 52% | 54% |

- [F] The code can already do it: a room can hold several pedestals, draws are seeded, and removal is by id.
- **Side effect:** the Treasure pool has 30 items on a fresh save and 48 unlocked. A choice of 3 shows 15 of them in three floors, and an endless run then reaches the "repeat a common" fallback (`ItemPool.cs:129-131`) sooner. A choice of 2 is the safe size. [G]
- The project's own notes already recommended a choice of 2 with one attack item and one utility item (`research_notes/Veilbound content expansion plan/item_design_pools_synergies.md:103`). I found no record that this was rejected.

### 7.3 Pool faults

- [F] The shop has no Rare, so the price of 22 (`ItemPool.cs:156-161`) can only appear when the shop pool is empty and Treasure steps in. On a fresh save a rolled Uncommon relic becomes a Common.
- [C] First shop, fresh: Crucible 17.5%, each of the seven Common relics about 10-11%, Hourglass and Astral Burst under 4%. Average price 10.4.
- [C] First shop, all unlocked: Gilded Edge 22%, because it is the only Uncommon. The item that needs a full purse is the one the shop offers most.
- [C] **First secret room, all unlocked: Lantern Wisp in 53% of runs**, because it is the only Common there. On a fresh save the same room gives Twin Prism, Rubber Core, Vampiric Thorn or the Bloodbound Dagger, about 24% each. Earning an achievement makes the secret room worse.
- [F] Items of a floor are drawn when the floor starts (`RoomManager.cs:843-851`), so Luck found on a floor helps only from the next one on.
- [F] Item procs roll on the global random stream (`ItemEffects.cs:70`, `:74`, `:155`, `:160`; `ProjectileBehaviours.cs:132`). [R] Two players on the same Daily Rite seed get the same layout and items, but not the same procs. The rule in `CLAUDE.md` names bosses and run generation, so this is a gap to decide on, not a clear breach.

### 7.4 Are synergies visible?

- [F] A pedestal says "Completes X" only when this item finishes it (`items/ItemPedestal.cs:57-64`, `:233`). The pause menu does show partners and set progress, but only for relics already owned (`ui/PauseMenu.cs:505-515`).
- [R] So while standing at the pedestal, the player is not told that an item is 2 of 3 for a set. With one item per pedestal this hardly matters; with a choice it would.

---

## 8. Coins and shops

- [F] Purse per floor 10/10/16 over the rooms, 4 from the boss (`DifficultyScaler.cs:267-268`). Besides that: foes drop a coin in 25% (`BaseEnemy.cs:868-896`), pots in 12% (`environments/RoomObstacle.cs:69-95`).
- [F] Before the purse, coins per floor were measured at 3.0+1.4, 4.2+1.6 and 5.2+1.7, about 17 a run (`docs/superpowers/specs/2026-12-23-coins-and-shops-design.md`). The spec expects about 14, 14 and 21 before the boss now. **I found no measurement after the change.**
- [F] Wares: heart 3, bomb 5, key 5, relic 10 or 15, Omen 5 or 7; one ware at half price; Hard removes one consumable, Nightmare two (`RoomManager.cs:1052-1144`).
- [C] About one relic per floor, or half a relic and some consumables. [R] The scale is right: one thing must be left behind.
- [F] The tab allows one debt, repaid by every second coin (`items/ShopTab.cs`; `PlayerController.cs:351-362`). [R] A good, original idea.
- [R] The weakness is on the shelf, not in the purse. Hearts compete with Rally, bombs mostly open the one secret room, keys only open the next shop, and the relic is a stat Common most of the time.
- [F] There is no way to spend coins on information, on a reroll, on removing something, or on an upgrade. Leftover coins are worth nothing at the end except to Gilded Edge. The coin spec lists paying to change the wares and a gambling machine as "later".
- [F] Soul Ash buys looks, vestments, seals and consecrations, never strength (`systems/MetaCatalog.cs`; ADR in the vault). [R] Keep that.

---

## 9. Where the text and the code disagree

| Text | Code |
|---|---|
| Hourglass: "Freeze all enemies for 4s!" (`ActiveItemData.cs:79`) | applies Slow, not Freeze (`PlayerController.cs:570-577`) |
| Omen of Plenty: "a second item choice" (`TrinketData.cs:52`) | one more pedestal, no choice (`RoomManager.cs:804-812`) |
| Cracked Bell: "may stun foes" (`TrinketData.cs:20`) | stops walking only; shooters fire on (section 6) |
| Stat summary | prints the raw ids "boomerang" and "gravebloom" (`ItemData.cs:53-55`) |

---

## 10. The ten weakest points a player would feel

Ranked by how often and how strongly a player meets them. The ranking is a reading; the evidence is in the section named.

1. **Items happen to you.** One item per treasure room and boss; about 6 of 12 item moments have no decision (7.1).
2. **The best combinations almost never appear.** Glacial Lance and Caustic Flame come in 0.3 to 1.3% of runs even if every room is taken; about 10% of treasure-and-boss runs see any pair at all (4.4, 7.2).
3. **Blade heroes and the Pyre do not feel their build.** 10 to 24% faster boss kills, against 38% for the Wanderer (3).
4. **The shop is boring.** Seven plain Commons and three actives on a fresh save, no Rare ever, no reroll (7.3, 8).
5. **Frozen foes still shoot and charge** (6).
6. **Dead finds for the special heroes.** The Tithe Warden has at least seven useless or harmful items in the pool, and an item shown is gone (4.6).
7. **The economy items do not pay.** Tithe Purse cannot profit, Gilded Edge needs 75 coins, Keyring opens nothing new; two of them are achievement rewards (4.6).
8. **Unlocking can feel like a punishment.** The secret room turns from strong items to Lantern Wisp in half the cases, and pairs get rarer (59% to 40%) (7.3, section 1).
9. **Two of the four item slots start empty.** One possible trinket and no Omen until 10 finished runs (4.1, 5).
10. **Elements and statuses promise more than they do.** No reaction between them, burn strength fixed by the first hit, no word about it (2.3, 6).

---

## 11. The cheapest places to extend

Size: S = a few lines or one catalog entry, M = one or two files plus a test, L = a feature. Sizes are guesses. Everything here keeps ids permanent and draws seeded; nothing needs the dash.

### Repairs first

| # | Change | Where | Size | Fixes | Watch out |
|---|---|---|---|---|---|
| 1 | Freeze holds the action timers too: a normal foe with Freeze cannot act | `BaseEnemy.cs:653` | S | 5 | stops the foe's logic, so check a Charger frozen mid-rush and a Shooter mid-warning; bosses keep their own rule |
| 2 | A stronger burn or poison replaces the weaker tick | `StatusEffectManager.cs:110-142` | S | 10 | raises the Pyre's damage; measure him again |
| 3 | Hourglass: change the text, or really freeze | `ActiveItemData.cs:79` or `PlayerController.cs:570-577` | S | 10 | a real 4 s freeze after repair 1 is strong; text first |
| 4 | Pools skip items that do nothing for the hero | `ItemPool.cs:101`, `:148`, a small list per hero | M | 6 | filter before the draw, so one seed and one hero still give one run; the Daily needs a decision, because heroes would see different pools |
| 5 | Last Vigil: a rule for heroes with 2 or less maximum health | `ItemEffects.cs:847` | S | 6 | for example on only with no Ward or few coins |
| 6 | Lantern Wisp out of the Secret pool, or two or three more Commons in it | `ItemData.cs` pool flags | S | 8 | changes what old seeds give |
| 7 | Readable names for "boomerang" and "gravebloom" | `ItemData.cs:55` | S | - | none |

### Best value for the work

| # | Extension | Where | Size | Fixes | Watch out |
|---|---|---|---|---|---|
| 8 | **Choice of 2 in treasure rooms**, take one and the other fades | `RoomManager.cs:843-874`, `_takenItemRooms`, save | M | 1, 2 | runs get stronger; bench again. Boss relics stay single, so the boss drop is still a surprise |
| 9 | Pedestal shows set progress and partner owned | `ItemPedestal.cs:57-64`, text exists in `PauseMenu.cs:505-515` | S | 2 | needs 8 to be worth much |
| 10 | Better shop pool: 4 to 6 existing Uncommons and 1 to 2 Rares get the Shop flag | `ItemData.cs` | S | 4 | the 15 and 22 prices already exist |
| 11 | Pay the broker to change the relic once per shop, seeded | `RoomManager.cs:1052-1144`; the reroll exists for the Rite Candle (`:755-778`) | M | 4, 7 | also a sink for late coins |
| 12 | A gentle pull: if a half pair is owned, a slightly higher weight for its partner | `ItemPool.cs:150` | M | 2 | the draw then depends on what was taken; same seed and same actions still give the same run |
| 13 | Melee powers and flat actives take a share of the hero's damage | `HeroPowers.cs:39-51`, `StatusEffectManager.cs:104`, `PlayerController.cs:551-666` | M | 3 | the guard hides part of it; measure all blades |
| 14 | Charge time follows the fire rate a little, with a floor | `PlayerController.cs:937` | S | 3 | keep the rhythm of the charge |
| 15 | Two Omens and two trinkets open from the start | `AchievementCatalog.cs` | S | 9 | "Persistent" keeps the rest as its reward |
| 16 | New pairs from the 18 loose relics, first for the curses | `SynergyData.cs` | S each | 2, 8 | a pair costs one entry and one effect, no new art |

### Larger, but on ground that exists

- **Status reactions [L].** Five statuses are there. Two or three fixed rules (burn on a slowed foe, bleed on a poisoned one) would turn existing items into builds without a single new item. They must work for blades and tears alike and pass the guard on bosses.
- **Hero relics [L].** Two or three relics per hero that change the hero power (for example what the third Rupture stack does). This gives blades the build game they lack. It needs the hero filter from 4.
- **Items for the unused verbs [M each].** Dash, parry, bomb and key have almost no items. A dash item must stay a bonus, because nothing on Normal may need the dash.

### Suggested order [R]

Repairs 1, 2, 3, 5 and 7; then 10 and 15, which are data only; then 8 with 9; then one bench run; then 13 and 14 with fresh numbers.

---

## 12. What is not certain

- Everything about how it **feels** is a reading of code and bot tables. No game was played for this note.
- The freeze finding rests on `CanAct` and the enemy scripts; I found no other place that stops them, but did not see it happen.
- Coins per floor after the purse are expected values from the spec, not measured.
- Item value was measured with random relics against bosses only. There is no table per item and none for rooms.
- The simulation assumes the player takes everything; people who skip or cannot afford items see fewer pairs. The choice table assumes a player who knows all pairs, so the real gain is smaller.
- The number of fights per floor was computed from the room counts, not counted in runs.
