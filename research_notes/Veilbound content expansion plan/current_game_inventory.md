# Veilbound: current content and systems inventory (characters, items, achievements, meta)

Scope: read-only audit of the repo at `C:\Users\nsarh\source\repos\CrashOut\Netrlx-star\Veilbound` (branch main, HEAD 126e8c4, 147 commits). Sources are repo files given as `path:line`. All paths are relative to the repo root. Nothing was run. cloud_config.json exists, but its contents were deliberately not read or copied.

## 1. Characters: which heroes exist, how they are defined and selected, and how hard it is to add one

### Takeaway
There are exactly two heroes, **Wanderer** (ranged tears) and **Bladesmith** (melee slash). Neither is a data object. Each is a value in a C# enum, and the code checks for it with `if (Bladesmith)` in about 6 places across 4 files, plus the backend whitelist. Adding a third hero today means editing the enum, PlayerController (twice), MainMenu (a toggle that only knows two states), art_manifest, and the cloud Worker's `VALID_CLASSES`. Most item and synergy effects are silently ignored for the Bladesmith.

### Cited Findings
- **Hero definition:** `enum PlayerClass { Wanderer, Bladesmith }` with comments "Ranged tears" and "Melee sword slash". The selection is held in `GameManager.SelectedClass`, which defaults to Wanderer. — scripts/systems/GameManager.cs:5-9, 27
- **Wanderer stats** are the PlayerStats defaults: MaxHealth 6 half-hearts (3 hearts), Damage 3.5, FireRate 0.4 s between shots, MoveSpeed 200, ProjectileSpeed 350, ProjectileRange 300, Luck 0, Multishot 1, Coins 0, Bombs 1, Keys 1, Knockback 150. — scripts/player/PlayerStats.cs:12-38, 61-92
- **Bladesmith overrides** are hard-coded in `PlayerController._Ready()`: MaxHealth/CurrentHealth 8 (4 hearts), Damage 7.0, FireRate 0.30, MoveSpeed 215, KnockbackForce 280. The procedural texture is set to `AssetGenerator.KnightTexture`. — scripts/player/PlayerController.cs:103-119
- **Attack dispatch** is also a hard-coded class check. `HandleShooting` calls `SlashSword(dir)` for the Bladesmith and `Shoot(dir)` for everyone else. Cooldown is `Stats.FireRate` for both. — scripts/player/PlayerController.cs:549-568
- **Bladesmith attack:** a `SwordSlashArc` Area2D gets only Damage, KnockbackForce and InflictedStatus, plus a forward impulse of 70. — scripts/player/PlayerController.cs:570-591. The arc has radius 54 and sweeps **120°** over 0.20 s. It hits enemies, obstacles and projectiles. It applies Bleed by default, or the inherited status, for 4 s at 35% damage per tick. It calls `OnSuccessfulAttackHit()` (rally). It always deflects enemy projectiles, turning them in the slash direction at 1.4× speed. — scripts/player/SwordSlashArc.cs:12-24, 76-110
- **Wanderer attack:** `Shoot()` fires 1 tear, 2 parallel tears offset ±8 px, or a fan of 3+ tears spaced 14°, depending on Multishot. Each `Projectile` gets Speed, Damage, Range, piercing, bounces (2, or 4 with Reaper's Ricochet), bounce damage growth, status, secondary status and the ShatterSlowed flag. — scripts/player/PlayerController.cs:623-690
- **Shared kit (identical for both heroes):** dodge dash (duration 0.18 s, i-frames 0.24 s, cooldown 1.2 s × DashCooldownMultiplier, speed 760, with afterimages). Bombs (`place_bomb`). Active item (`use_item`). 1.0 s post-hit invincibility. "Bloodbound Rally": lost HP can be regained by landing hits within 2.5 s. — scripts/player/PlayerController.cs:28-41, 229-252, 359-426, 696-759
- **Art:** `ActorVisual.TryAttach(_sprite, Bladesmith ? "hero_bladesmith" : "hero_wanderer")`. This is another class check. — scripts/player/PlayerController.cs:127-128. Animation states follow the `state_direction` pattern (idle, run, attack, cast, hurt, death). A missing `_left` is mirrored from `_right`. — scripts/systems/ActorVisual.cs:5-16, 33
  - hero_bladesmith uses CraftPix Swordsman_lvl3 with 64×64 frames at scale 2. — assets/art_manifest.json:15-27
  - hero_wanderer uses CraftPix "Wanderer Magican" with 128×128 frames at scale 1 and offset (0,-31). Its cast animation is Attack_1, 7 frames. — assets/art_manifest.json:86-111
- **Unused licensed hero-capable packs are already on disk** (git-ignored, under assets/licensed/craftpix): `wizard/Fire Wizard` (Idle, Walk, Run, Attack_1/2, Charge, Fireball, Flame_jet, Hurt, Dead, Jump), `wizard/Lightning Mage` (similar, plus Light_ball and Light_charge), and `swordsman/Swordsman_lvl1` and `Swordsman_lvl2`. None of these is referenced in art_manifest.json. The vampire pack is used, by the enemy_chaser, enemy_shooter and enemy_charger actors. — directory listing of assets/licensed/craftpix; assets/art_manifest.json:133-336
- **Character select UI:** MainMenu has a single `%CharacterSelectBtn`. `OnCharacterSelectPressed` *toggles* Wanderer ↔ Bladesmith. `UpdateCharacterDisplay` writes hard-coded per-class label text (title, subtitle, HP, damage, speed, weapon, special) and swaps hero art (`ShowPackHero(isBladesmith)`). `HeroFeetAboveStageBottom` is another per-hero constant. — scripts/ui/MainMenu.cs:79, 260-290, 345-416
- **The menu text disagrees with the code:**
  - Menu: Bladesmith "Damage 6.0" and "Greatblade (360° Slash Arc)". Code: 7.0 damage and a 120° sweep. — MainMenu.cs:377-379 vs PlayerController.cs:115, SwordSlashArc.cs:23
  - Menu: Wanderer "Range: 420" and "Special: Piercing & Bouncing tears". Code: base range 300, and no innate piercing or bouncing. — MainMenu.cs:394-395 vs PlayerStats.cs:24, 41-42
- **The hero is persisted as a string** in three places:
  - The run save: `SavedRunData.PlayerClass`, parsed with `Enum.TryParse`. — scripts/systems/SaveManager.cs:12; GameManager.cs:119-122
  - Local SQLite `RunScores.HeroClass TEXT`. — DatabaseManager.cs:163-176
  - The cloud API. The Worker whitelists `VALID_CLASSES = new Set(["Wanderer","Bladesmith"])` and coerces any unknown class to "Wanderer". — backend/src/index.js:8, 252. The leaderboard heroClass filter uses the same whitelist. — backend/src/index.js:303, 319-321
- **`HasBladeDeflection` is effectively dead.** No code sets it to true. Only the pause menu reads it, to display a label. Deflection is in fact always on for every slash. — scripts/player/PlayerStats.cs:43; scripts/ui/PauseMenu.cs:291; SwordSlashArc.cs:105-110

### Inferences
- About 6 class checks across 4 C# files (PlayerController ×3, MainMenu ×2+, GameOver/Game only pass the enum along) and 1 JS file would need touching per hero. Refactoring into a `CharacterData` record would remove almost all of them. Fields would be: id, display name, base stats, attack mode, actor id, fallback texture, menu blurb, starting items, unlock condition.
- With a 3+ hero roster, the toggle button must become a carousel or grid, and hero blurbs should be generated from data so the menu stops drifting from the code.
- The Bladesmith's SlashSword ignores Multishot, ProjectileRange, ProjectileSpeed, HasPiercing, HasBouncing, Reaper's Ricochet, Glacial Lance shatter and Caustic Flame's double status. So Twin Prism, Trinity Core, Ghost Needle's range, Death Scythe's pierce, Rubber Core, Frost Needle's range and 4 of the 5 synergies are partly or fully wasted on the Bladesmith. Wind Walker is the exception, and Caustic Flame's on-death burst still works if the enemy carries poison or burn. This conclusion comes from comparing PlayerController.cs:577-584 with 665-690.
- Ready-made art candidates for new heroes: a Fire Wizard or Lightning Mage ranged hero (charge/beam attacks), and a Swordsman lvl1/lvl2 recolour or variant.

### Gaps
- MainMenu.tscn layout was not inspected, so it is unknown how much room the altar or stats panel has for a multi-hero picker.
- I did not check the frame sizes or row layout of the Fire Wizard and Lightning Mage sheets. They are presumably side-view like the Wanderer pack.

## 2. Items: every relic, active item, consumable and synergy, and how they are implemented

### Takeaway
There are **12 passive relics, 4 active items, 4 consumable types and 5 two-item synergies**. All are hard-coded C# static lists. None has rarity, quality, tags, pools, item IDs (names act as keys) or unlock gating. Every pedestal draws from one global pool with no weighting and no duplicate protection: 25% active, 75% passive. Effects come from a small fixed set of stat fields on `ItemData` plus synergy flags that PlayerController and BaseEnemy check directly. There is no event or hook system.

### Cited Findings
**ItemData model** — scripts/items/ItemData.cs:9-24. Fields: Name, Description, ItemColor, DamageBonus, FireRateReduction, SpeedBonus, MaxHealthBonus (half-hearts), RangeBonus, MultishotBonus, GrantsPiercing, GrantsBouncing, InflictsStatus. Nothing else: no ID, rarity, tags, pool, luck, shot speed, knockback, on-hit or on-kill fields.

**Passive relics (ItemCatalog)** — ItemData.cs:56-150

| # | Name | Description | Exact effect |
|---|---|---|---|
| 1 | Veil Tear | Damage Up! | +1.5 dmg |
| 2 | Quickening Shard | Tears Up! | FireRate −0.10 s |
| 3 | Astral Boots | Speed Up! | +50 speed |
| 4 | Soul Vessel | Max HP Up! | +2 half-hearts max, heals 2 |
| 5 | Ghost Needle | Range & Damage Up! | +0.8 dmg, +120 range |
| 6 | Twin Prism | Double Shot | +1 multishot, +0.5 dmg |
| 7 | Trinity Core | Triple Shot | +2 multishot, FireRate −0.04 |
| 8 | Death Scythe | Spectral Piercing | +1.0 dmg, piercing |
| 9 | Rubber Core | Bouncing | +20 speed, bouncing (2 bounces) |
| 10 | Viper Fang | Poison Tears | +0.5 dmg, status Poison |
| 11 | Solar Core | Burn Tears | +0.8 dmg, status Burn |
| 12 | Frost Needle | Frost Slow | +80 range, status Slow |

- **Application:** `ItemData.ApplyTo(player)` adds the bonuses directly to PlayerStats. FireRate is clamped to a floor of 0.12 s. Status is *replaced*, not stacked, so the last status relic picked wins. It then adds the relic to the HUD tray and `CollectedItems`, then calls `SynergyData.ActivateNewSynergies`. — ItemData.cs:156-180
- **Random selection:** `GetRandomItem()` is a uniform `GD.RandRange` over the whole catalog, with no exclusion of owned items, so duplicates are possible and stack. — ItemData.cs:184-188
- **Status types:** None, Poison (DoT every 0.7 s), Burn (rapid DoT), Slow (−45% move and projectile speed), Bleed (stacks to 3, then a 12-damage burst). — scripts/enemies/StatusEffectManager.cs:6-13. No relic grants Bleed. Only the Bladesmith's slash applies it by default. — SwordSlashArc.cs:90

**Active items** — scripts/items/ActiveItemData.cs:5-59. Uses an enum `ActiveItemType` plus a catalog. Fields: Type, Name, Description, MaxCharges, ItemColor.

| Name | Type | Charges | Effect (PlayerController.cs:281-336) |
|---|---|---|---|
| Astral Burst | AstralBurst | 2 | Frees all `enemy_projectiles`; 10 damage plus knockback 350 to every enemy |
| Hourglass of Time | HourglassOfTime | 3 | Applies Slow (4 s, value 0.5) to all enemies. Comment says "freeze" but it is actually a slow |
| Alchemist's Crucible | CrucibleOfGreed | 4 | `Explode()` on every obstacle in the room, which uses the normal obstacle drop roll |
| Bloodbound Dagger | BloodRitual | 1 | Costs 1 half-heart via TakeDamage (respects i-frames); fires 10 tears in a 360° ring using current projectile stats. Comment says "piercing", but the code uses the normal `SpawnSingleProjectile`, so tears pierce only if the player has piercing |

- **Charging:** the active item must be fully charged to use. Using it sets charges to 0. You gain +1 charge per room cleared. — PlayerController.cs:254-343; scripts/systems/RoomManager.cs (EnterRoom RoomCleared handler, around lines 510-517)
- **Effect dispatch** is a `switch` on the enum inside PlayerController. Every new active item needs a new enum value and a new case in the player script. — PlayerController.cs:281-337
- **Picking up a new active item replaces the held one.** The old item is discarded, with no swap-drop. — scripts/items/ItemPedestal.cs:312-318; PlayerController.SetActiveItem :261-266

**Synergies (SynergyData.Catalog)** — scripts/items/SynergyData.cs:19-56. Strictly pairs (ItemA + ItemB, by name).

| Id | Name | Pair | Effect and implementation |
|---|---|---|---|
| caustic_flame | Caustic Flame | Viper Fang + Solar Core | Flag HasCausticFlame. Tears apply Poison plus secondary Burn (PlayerController.cs:678-682). Afflicted enemies burst on death for 1.5× player damage in a 90 px radius (BaseEnemy.cs:432-437, 481-516) |
| reaper_ricochet | Reaper's Ricochet | Death Scythe + Rubber Core | Flag. 4 bounces instead of 2; ×1.15 damage per bounce (PlayerController.cs:673-674; Projectile.cs:74) |
| glacial_lance | Glacial Lance | Frost Needle + Ghost Needle | Flag. Tears always add secondary Slow; hits on slowed enemies "shatter" for +75% (PlayerController.cs:683-687; Projectile.cs:93) |
| prism_storm | Prism Storm | Twin Prism + Trinity Core | One-time stat change: +1 multishot, FireRate −0.03 (SynergyData.cs:114-118) |
| wind_walker | Wind Walker | Astral Boots + Quickening Shard | DashCooldownMultiplier = 0.6 (SynergyData.cs:135) |

- **Detection:** on every relic pickup, `ActivateNewSynergies` builds a HashSet of owned names and activates every catalog entry whose two items are owned and which is not already active. It shows a HUD escalation banner 1.6 s later. — SynergyData.cs:70-107
- **Two application paths:** `Apply` handles one-time numeric bonuses; `RestoreFlags` handles behaviour flags only and is used when loading a save. — SynergyData.cs:109-137
- **Pedestal hint:** the pedestal shows a badge when its relic would complete a synergy (`GetCompletingSynergy`). — ItemPedestal.cs:26-40, 120-140

**Consumables** — scripts/items/ConsumablePickup.cs:5-11, 336-360
- `enum ConsumableType { Heart, Coin, Bomb, Key }`. Heart heals Value×2 half-hearts and is only collected when hurt, unless bought. Coin, Bomb and Key add Value to their counter.
- Shop display names: "Vitality Heart", "Alchemical Bomb", "Skeleton Key". — :221-231
- There are no soul or black hearts, batteries, trinkets, cards, pills or runes.
- A separate legacy `HeartPickup` Area2D (heals 2) exists with its scene, but no script instantiates it. — scripts/items/HeartPickup.cs:9-11; scenes/items/HeartPickup.tscn

**Pedestals, rooms and shops**
- ItemPedestal: if no item is preset, it rolls a 25% active / 75% passive choice. — ItemPedestal.cs:69-80
- Price > 0 makes it a shop item: deducts coins and calls `VeilBrokerNPC.NotifyItemPurchased()`. — :281-304
- Pickup increments `ItemsCollected` (actives included) and calls `NotifyStatsChanged`. — :320-325
- Icons are looked up as `item_<slug>` in art_manifest through ArtLibrary, falling back to a coloured circle. — scripts/items/ItemIcons.cs:11-47; ItemPedestal.cs:90-100
- art_manifest has icon entries for all 16 items (12 relics plus 4 actives). — grep of assets/art_manifest.json
- The available open icon art is 16 Kyrise CC-BY icons plus one shikashi sheet. — assets/third_party/icons/
- **Where pedestals spawn:**
  - Treasure room (type 3): one free random pedestal, which never respawns. — RoomManager.cs:520-523, 541-552
  - Boss room: one free pedestal after the kill. — RoomManager.cs:878-879
  - Secret room (type 5): one free pedestal, 5 coins and 1 bomb. — RoomManager.cs:555-591
  - Shop (type 4): 3 consumable slots (Heart 3¢, Bomb 5¢, Key 5¢; Hard removes 1 random slot, Nightmare removes 2) plus 1 item pedestal at 15¢ (×1.2 on Nightmare). — RoomManager.cs:593-643
- All four sources use the same unweighted pool.

### Inferences
- Item identity is the display Name everywhere: the save's RelicNames, SynergyData ItemA/ItemB, icon slugs, FindByName. Renaming an item breaks old saves and synergies. Stable string IDs are needed before the catalog grows.
- To support many items, `ItemData` needs at least: Id, Quality or Rarity (for example 0-4), Tags (for synergy sets and pools, like Isaac's "transformations"), Pools (treasure/boss/shop/secret/devil-style), an unlock requirement, and effect hooks (OnHit, OnKill, OnRoomClear, OnDamageTaken, OnFire) instead of only flat stats.
- Some existing "flavour" effects already live outside ItemData, in BaseEnemy (caustic burst) and Projectile (bounce growth, shatter). A hook or event bus (for example a `PlayerController` C# event for kills, hits and room clears) would let new items avoid touching enemy and projectile code.
- Status replacement (last status wins) will matter as more status relics are added. Consider a status list instead of a single `InflictedStatus`.

### Gaps
- The full BaseEnemy.TakeDamage, StatusEffectManager tick values and Projectile hit pipeline were only skimmed. Exact DoT damage numbers per status were not recorded.
- VeilBrokerNPC.NotifyItemPurchased only appears to trigger dialogue. I did not confirm whether it tracks anything.

## 3. Player stats: the full list and how they are computed

### Takeaway
Stats live in a plain mutable `PlayerStats` class. Items add to fields directly. There is no base-plus-modifier recomputation, no multipliers, and no hero-specific stat sheet beyond the hard-coded Bladesmith override. **Luck exists but nothing reads it.** Several stats (Luck, Knockback, ProjectileSpeed growth) have no item that raises them.

### Cited Findings
- **Full field list** — scripts/player/PlayerStats.cs:11-56:
  - Health: MaxHealth and CurrentHealth (half-hearts), RallyHealth, RallyTimer
  - Movement: MoveSpeed
  - Combat: Damage, FireRate (seconds per shot), ProjectileSpeed, ProjectileRange, Luck, Multishot
  - Counters: Coins, Bombs, Keys, EnemiesKilled, ItemsCollected
  - KnockbackForce
  - Flags: HasPiercing, HasBouncing, HasBladeDeflection, InflictedStatus
  - Synergies: ActiveSynergies (HashSet), HasCausticFlame, HasReaperRicochet, HasGlacialLance, DashCooldownMultiplier
  - Items: HeldActiveItem, ActiveItemCharges, CollectedItems
- **No soul, black or bone hearts and no shields.** Health is red half-hearts only, plus the Rally mechanic. — PlayerStats.cs:12-15; PlayerController.cs:708-744
- **Computation:** additive mutation in `ItemData.ApplyTo`; the only clamp is FireRate ≥ 0.12. — ItemData.cs:161-175
- **Luck:** reset to 0 (PlayerStats.cs:25, 72). A repo-wide grep finds no other reference: drop rolls in BaseEnemy and RoomObstacle and the pedestal roll ignore it. — BaseEnemy.cs:567-596; RoomObstacle.cs:58-87; ItemPedestal.cs:72
- **HUD stats readout:** `UpdateStats(damage, fireRate, speed, range)` shows four stats only. — Game.cs:119-128; HUD.cs:770
- **Pause menu:** the "Hero Telemetry" pane lists stats, flags and the active relic. — scripts/ui/PauseMenu.cs:218-325

### Inferences
- A modifier stack would make per-hero base stats, multiplicative items ("Damage ×1.5"), temporary buffs and meta upgrades straightforward. The stack would keep `BaseStats` from CharacterData and compute final stats as (base + flat) × mult.
- Luck is a free hook. Wiring it into drop chances, champion rewards and pedestal quality rolls would give items like a "Lucky Coin" a real effect.

### Gaps
- None significant.

## 4. Run structure: floors, chapters, room types, difficulty, economy, drop tables (bosses briefly)

### Takeaway
A run is an endless sequence of procedurally generated 9×9-grid floors. Each floor has 6-10 rooms: normal, boss, treasure, shop and secret. The boss rotation is Goliath → Weaver → Sovereign. From floor 3 on, each boss kill offers a Victory Portal (end the run with a win) next to a Trapdoor (continue). There are three difficulty modes, defined as data profiles. The economy is coins, bombs and keys with fixed drop tables. There are no run modifiers or challenges beyond difficulty and Nightmare's cursed rooms.

### Cited Findings
- **Floor generation:** 9×9 grid, centre start, 6-10 rooms. Room type codes: 1 normal, 2 boss (farthest room), 3 treasure (dead end), 4 shop (dead end, locked, needs a key), 5 secret (hidden, revealed by bombing a cracked wall; one per floor). — scripts/systems/RoomManager.cs:19-25, 225-380, 397-410
- **Chapters:** `GetFloorChapter`: 1 "The Sunken Crypt", 2 "Astral Sanctum", 3 "The Veil Core", 4+ "Abyssal Depths" (endless). — scripts/systems/DifficultyScaler.cs:342-350
- **Milestone floors:** 3, 5, 8, 11, 14. — DifficultyScaler.cs:36
- **Room content:** normal rooms spawn a scaled enemy roster and a random obstacle layout. A cursed room happens only on Nightmare at floor 5+, with a 30% chance, and guarantees a champion. — RoomManager.cs:745-800; DifficultyScaler.cs:272-275
- **Enemy pool:** slime and fly always; then charger, chaser, shooter and turret, gated by floor and mode. — DifficultyScaler.cs:285-321
- **Champions:** Crimson, Zephyr, Plague and Volatile, each with a guaranteed drop. — scripts/enemies/BaseEnemy.cs:5-12, 597-607
- **Bosses (out of scope, brief):** three, rotating by `(floor-1)%3`: Veil Goliath (BossEnemy), Shadow Weaver, Veil Sovereign, all sharing BossBase. Attack tier scales with floor and mode. After a kill, a trapdoor spawns, plus a VictoryPortal on floor ≥ 3, plus a free item pedestal. — RoomManager.cs:802-882; scripts/bosses/*; scripts/rooms/VictoryPortal.cs:6-10, 116
- **Difficulty modes** are a `DifficultyProfile` record dictionary:
  - Normal: everything 1.0×.
  - Hard: HP 1.35, damage 1.25, speed 1.15, projectile speed 1.08, +10% champions, hearts 0.75, shop −1 slot.
  - Nightmare: HP 1.75, damage 1.5, speed 1.3, projectile speed 1.2, +25% champions, hearts 0.5, shop −2 slots, prices ×1.2, cursed rooms from floor 5.
  - Selected in the main menu (BindDifficultyButton) and stored in `GameManager.SelectedDifficulty`. — DifficultyScaler.cs:11-88; GameManager.cs:11-16, 28; MainMenu.cs:200-202, 418-431
- **Economy:** start with 0 coins, 1 bomb, 1 key. Keys open the shop door. Bombs destroy obstacles and reveal secret rooms. Coins buy shop items. — PlayerStats.cs:29-31; RoomManager.cs:710-743
- **Enemy drops:** one roll per kill. Heart 30% (45% if hurt) × the difficulty heart multiplier, then coin 25%, bomb 8%, key 8%, else nothing. Champions instead drop their guaranteed item. — BaseEnemy.cs:567-596
- **Obstacle drops:** coin 12%, heart 10%, bomb 6%, key 7% (35% total). — scripts/environments/RoomObstacle.cs:56-87
- **Room clear:** +1 active charge. No room-clear reward drop (unlike Isaac). — RoomManager.cs:510-517; Room.cs:789-818
- **Score:** (floor×500 + rooms×120 + kills×35 + items×150 + 2000 on victory) × difficulty multiplier (1.0 / 1.35 / 1.75). The client calculates it (DatabaseManager.cs:740-763) and the Worker recalculates it server-side (backend/src/index.js:255, 380).

### Inferences
- Run modifiers and challenges could reuse the `DifficultyProfile` pattern. A `RunModifier` record would carry stat multipliers, a starting loadout, pool restrictions and a score multiplier. Cursed rooms show that room-level modifiers are already possible.
- Floors have no seed. `GD.Randf` is global, so daily or seeded challenge runs would need a seeded RNG threaded through generation and drops.

### Gaps
- Per-floor HP, speed and damage curves (DifficultyScaler.cs:134-260) were not tabulated in detail.

## 5. Persistence: SaveManager, SQLite schema, cloud API, and what is tracked

### Takeaway
There are three stores: (1) a JSON mid-run save per user or guest, deleted on death or victory; (2) a local SQLite DB with only `Users` and `RunScores`; (3) a Cloudflare Worker + D1 mirror of those tables plus `Sessions`. Persistent tracking is limited to BestScore, BestFloor, TotalRuns and TotalKills per account, plus run history rows. **Guests get nothing persisted after a run.** There are **no tables or files for unlocks, achievements, discovery or codex, meta currency, or per-hero stats.** RunScores does not record which items were taken.

### Cited Findings
- **Run save:** `SavedRunData` (version 2) is written as JSON to `user://veilbound_run_user_{id}.json` or `user://veilbound_run_guest.json`. — scripts/systems/SaveManager.cs:8-63
  - Contents: class, difficulty, floor, rooms cleared, duration, room position, 9×9 GridFlat, visited/cleared rooms, room themes, the main stats, counters, RelicNames, SynergyIds, piercing/bouncing/status, active item name and charges. — SaveManager.cs:8-49, 81-112
  - Saved on every room entry (RoomManager.cs:537), on returning to the menu, and on window close (GameManager.cs:78-88, 150-158).
  - Cleared on new run, death and victory (GameManager.cs:93-106, 140-145).
  - **Not saved:** Luck, KnockbackForce (re-derived from the class), HasBladeDeflection, the taken-pedestal set `_takenItemRooms`, the unlocked-doors set, and shop stock.
- **Load path:** the player is created first, so the class defaults apply. Then `RoomManager.LoadSavedFloor` overwrites stats, re-adds relics by name without re-applying them, and calls `RestoreFlags` for synergies. — RoomManager.cs:132-224 (stats around lines 180-215); Game.cs:34-38, 52-54
- **SQLite** at `user://veilbound.db`, via Microsoft.Data.Sqlite. — DatabaseManager.cs:38-56, 142-194
  - `Users`: Id PK, CloudUserId, Username UNIQUE NOCASE, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt.
  - `RunScores`: Id, UserId FK, Score, FloorReached, RoomsCleared, EnemiesKilled, ItemsCollected, HeroClass, Difficulty, Victory, DurationSeconds, PlayedAt, Synced.
  - Indexes on Score DESC and UserId.
  - Migration helper: `EnsureColumnExists` (PRAGMA table_info, then ALTER TABLE ADD COLUMN). — :196-215
- **Run recording:** `RecordCompletedRunAsync` returns early for guests ("Guest run — sign in…"). For logged-in users it flushes queued offline runs, POSTs to the cloud, and falls back to local with `Synced = 0`. The local insert also bumps TotalRuns, TotalKills, BestScore and BestFloor. — DatabaseManager.cs:765-842, 844-905, 964-1027
- **Models:** UserAccount, RunScoreEntry, LeaderboardFetchResult, RunRecordOutcome. — scripts/systems/DatabaseModels.cs:16-77
- **Cloud client endpoints** (scripts/systems/CloudApiClient.cs:97-160; the default URL constant is at :97):
  - `GET /api/health`
  - `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/logout` (Bearer token)
  - `PUT /api/profile/username`, `PUT /api/profile/password`
  - `POST /api/runs` (floor, rooms, kills, items, difficulty, heroClass, victory, duration, playedAt)
  - `GET /api/leaderboard`
  - The base URL is resolved from cloud_config.json (repo root, with a `user://cloud_config.json` override), and the result is health-probed. — DatabaseManager.cs:71-130
- **Worker:** the code is in the repo at backend/src/index.js (525 lines; routes at :29-58).
  - Leaderboard query parameters: search, difficulty, heroClass, sort, userId, limit ≤ 200. — :300-306
  - Passwords use PBKDF2-SHA256. — :435-480
  - D1 schema: Users, RunScores and Sessions (Token, UserId, CreatedAt, ExpiresAt). — backend/schema.sql:4-43
- **Settings** persist separately in `user://settings.cfg` (ConfigFile). — scripts/systems/SettingsManager.cs:24, 32-33
- **Autoloads:** GameManager, SettingsManager, DatabaseManager, AudioManager. There is no progression or achievement manager. — project.godot:18-23
- **No achievement, unlock or codex persistence:** repo grep for "Achievement", "Unlock", "Codex" or "Bestiary" in scripts finds only the PauseMenu's "Codex" title, comments, and the enemy-pool `unlockChaser` variables. — grep results; PauseMenu.cs:7; DifficultyScaler.cs:299-318

### Inferences
- A new `ProgressionManager` autoload is the natural home for persistent meta: unlocked heroes and items, achievements, discovered items, meta currency, lifetime stats per hero. Storage options:
  - (a) new SQLite tables keyed by local UserId (for example `UserUnlocks(UserId, UnlockId, UnlockedAt)`, `UserStats(UserId, StatKey, Value)`, `ItemDiscovery(UserId, ItemId, TimesTaken, FirstSeenAt)`), plus matching D1 tables and endpoints for cloud sync.
  - (b) a per-profile JSON or ConfigFile like settings.cfg, which would also cover guests.
  - Guests currently cannot persist anything through the DB, so a guest profile file or a local "guest" Users row is needed if unlocks should work without an account.
- Achievements tied to specific runs (for example "win with Bladesmith on Hard") need richer run telemetry: item list, synergies, boss kills, damage taken, time. RunScores lacks all of these. An `ItemsTaken TEXT` (JSON) column could be added with the existing `EnsureColumnExists` helper. The Worker's `/api/runs` body and D1 schema would need the same extension.
- The Worker coerces unknown heroClass values to "Wanderer", which silently corrupts leaderboards for any new hero until `VALID_CLASSES` is updated and redeployed.

### Gaps
- How the client handles tokens or sessions across restarts was not traced (only `CloudSessionToken` was seen).
- Cloud write semantics for TotalRuns/TotalKills (backend/src/index.js:268-285) were only skimmed. They appear to mirror the local UPDATE.

## 6. UI: what exists that could host achievements and unlocks

### Takeaway
The UI has a main menu (Play, Continue, character toggle, three difficulty buttons, Leaderboard, Settings, Account, Credits, Exit), an in-run HUD with item and escalation banners, a 3-column ESC "Codex" pause menu (current run's relics and synergies only), a GameOver/Victory summary with score and rank, and a leaderboard modal. There is no collection, achievements or unlocks screen. The HUD banner system and the code-built modal pattern (CreditsModal) are ready-made pieces to reuse.

### Cited Findings
- **MainMenu** buttons and modals: Continue, Play, Leaderboard, CharacterSelect, Settings, Exit, AccountStatus, Normal/Hard/Nightmare. The Credits button and modal are built in code and inserted above Exit. — scripts/ui/MainMenu.cs:14-34, 76-93, 159-214
- **HUD API** includes ShowItemBanner(title, subtitle, color, icon), ShowEscalationBanner(title, subtitle, color), ShowRoomClearedBanner, ShowBossIntro, AddPassiveRelic, ShowRelicTooltip, UpdateStats, ShowRunSummary and UpdateRunRecordOutcome. — scripts/ui/HUD.cs:327-1202. Synergies already announce themselves through ShowEscalationBanner. — SynergyData.cs:99-103
- **PauseMenu ("Tactical 3-Column Gothic Codex"):** the left pane shows hero telemetry; the centre shows the relic grid with an inspection card, synergy chips and partner hints; the right shows the descent record and buttons. — scripts/ui/PauseMenu.cs:7-11, 218-548
- **GameOverScreen** (inside HUD.tscn): victory or defeat title, then floor/chapter/difficulty, rooms, kills, relics, duration, score banner, personal best or rank, DB status line, and Restart, Leaderboard and Menu buttons. — scripts/ui/GameOverScreen.cs:10-30, 149-222; scenes/ui/HUD.tscn:440
- **Other UI:** LeaderboardModal (364 lines), AccountModal (439 lines), SettingsMenu, CreditsModal (163 lines, code-built), TacticalMapOverlay, and the shared gothic theme (UiTheme, GothicStyleBox, UiFonts, UiIcons, UiGlyphs). — scripts/ui/*

### Inferences
- An achievement toast can reuse `ShowEscalationBanner` or `ShowItemBanner`.
- A "Collection / Codex" and an "Achievements" screen can follow the CreditsModal code-built window pattern and open from new MainMenu buttons, inserted the same way the Credits button is. — MainMenu.cs:159-174
- The GameOverScreen is the natural place for "new unlocks this run" and "meta currency earned" lines.
- Undiscovered items in the codex could show as silhouettes using the existing `ItemIcons` plus a dark modulate.

### Gaps
- HUD.tscn and MainMenu.tscn node layouts were not inspected for free screen space.

## 7. Gaps and technical debt blocking more characters, many items, achievements, meta currency and run modifiers

### Takeaway
The main blockers: no data-driven hero definitions, items keyed by display name with no rarity, tags or pools, effects hard-wired into player, enemy and projectile scripts, no event bus, no persistent per-profile progression store (and none at all for guests), a backend that whitelists hero names, and no seeded RNG. All are fixable incrementally. The codebase is small (about 22.5k lines of C#) and already uses data catalogs and profile records that can be extended.

### Cited Findings
- **(a) More characters:**
  - Enum plus if-checks: GameManager.cs:5-9; PlayerController.cs:104-119, 127-128, 556-564; MainMenu.cs:261, 271-290, 345-416.
  - Backend whitelist: backend/src/index.js:8.
  - Stats drift between the menu text and the code: see section 1.
  - Many item effects do nothing for the melee hero: PlayerController.cs:577-584.
- **(b) Many items:**
  - No Id, quality, tags or pool fields: ItemData.cs:9-24.
  - Uniform pool with duplicates: ItemData.cs:184-188.
  - Fixed 25% active split: ItemPedestal.cs:72.
  - Actives need code in a PlayerController switch: PlayerController.cs:281-337.
  - Synergies are pairs only, with special-case numeric bonuses and a separate restore path: SynergyData.cs:109-137.
  - Saves store relics by name: SaveManager.cs:42, 111.
  - Single InflictedStatus slot: PlayerStats.cs:44; ItemData.cs:169.
- **(c) Achievements and unlocks:**
  - No manager, tables or UI (grep).
  - Run telemetry is limited to floor, rooms, kills, items, class, difficulty, victory and duration: DatabaseModels.cs:41-56; DatabaseManager.cs:163-176.
  - Events that achievements could listen to already exist as Godot signals: GameManager RunStarted, RunEnded(victory), FloorChanged, RoomCleared (GameManager.cs:41-44); PlayerController HealthChanged, StatsChanged, PlayerDied (PlayerController.cs:79-84); BaseEnemy EnemyDied (BaseEnemy.cs:65); RoomManager BossDefeated (RoomManager.cs:84).
  - There is no signal for item pickup, synergy activation, purchase or secret-room discovery. Those happen inline in ItemPedestal.cs:310-325, SynergyData.cs:84, ItemPedestal.cs:296 and RoomManager.cs:785-790.
- **(d) Meta currency and upgrades:** none exists. Coins reset every run (PlayerStats.cs:29, 74). There is no hub or shop scene outside runs; the main scene is MainMenu (project.godot:14).
- **(e) Run modifiers and challenges:** only three difficulty profiles plus Nightmare cursed rooms (DifficultyScaler.cs:37-88, 272-275). No seed. RNG is global `GD.Randf`/`GD.RandRange` everywhere (for example ItemData.cs:186, BaseEnemy.cs:567, RoomObstacle.cs:59). Leaderboards don't separate modifiers.
- **Other debt:**
  - `Luck` is unused (PlayerStats.cs:25).
  - `HasBladeDeflection` is never set (PlayerStats.cs:43).
  - `HeartPickup` is orphaned (scripts/items/HeartPickup.cs).
  - Comments are wrong in places: Hourglass says "freeze" but slows; Bloodbound says "piercing" but isn't. — ActiveItemData.cs:8, 11 vs PlayerController.cs:300-336
  - Some run state is not saved: `_takenItemRooms` and shop stock, so a continued run on the same floor may re-offer a treasure pedestal. (Inferred from SaveManager.cs:81-140 lacking these fields and RoomManager.cs:35, 520-523.)
  - `ItemsCollected` counts active pickups too (ItemPedestal.cs:320).
  - The Bloodbound Dagger can kill the player outright through TakeDamage(1).
  - No automated tests in the repo. The "debug/test helper" methods (`GrantRelic`, `GrantActiveItem`, `SetRelic`, `DebugInvincible`) suggest an external headless harness. docs/QA_CHECKLIST.md is a manual checklist that mentions "automated headless tests". — PlayerController.cs:25-26, 136-172; ItemPedestal.cs:42-63; docs/QA_CHECKLIST.md:3

### Inferences
Suggested foundation order for the expansion plan:
1. Stable item IDs plus ItemData fields (Quality, Tags, Pools, UnlockId), with a weighted, no-duplicate `ItemPool` service that Luck influences.
2. A `CharacterData` catalog replacing the PlayerClass checks: base stats, attack mode (Tears, Slash, and new ones like Beam or Charge), actor id, starting relics/active, and unlock id. Make the item effects that matter work for melee, or tag items as ranged-only.
3. A lightweight event bus or C# events on PlayerController/GameManager: ItemPicked, SynergyActivated, EnemyKilled(type, champion), BossKilled(name), DamageTaken, RoomCleared, SecretFound, Purchase, RunEnded(summary).
4. A `ProgressionManager` autoload with SQLite tables (UserUnlocks, UserStats, ItemDiscovery, MetaCurrency) and a guest fallback. Later: D1 tables plus `/api/progress` endpoints. Update `VALID_CLASSES`.
5. UI: an achievements/collection modal from the main menu, an unlock toast through the HUD banners, and a run-summary "unlocked" section.
6. RunModifier/Challenge records modelled on DifficultyProfile, plus a seeded RNG, for challenge runs and daily seeds.

### Gaps
- Without running the game, it was not verified whether the continued-run treasure respawn issue actually occurs. Treat it as a code-reading inference.
- Enemy and boss scripts were only skimmed, beyond drops and the Die() hook.
