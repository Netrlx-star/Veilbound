# Veilbound balance sheet

Generated from the game's data (`scripts/systems/BalanceSheet.cs`). Do not edit by hand: change the numbers in code, then regenerate.
All values are first drafts for play-testing.

## Heroes

| Hero | Attack | Hearts | Damage | Delay (s) | Attacks/s | Base DPS | Speed | Range | Rules | Unlock |
|---|---|---|---|---|---|---|---|---|---|---|
| THE WANDERER | Tears | 3 | 3.5 | 0.40 | 2.5 | 8.8 | 200 | 300 |  | start |
| THE BLADESMITH | Blade | 4 | 7.0 | 0.30 | 3.3 | 23.3 | 215 | 300 | parry, Blade Echo | start |
| THE PYRE ACOLYTE | Charge | 3 | 3.0 | 0.45 | 2.2 | 6.7 tap / 11.3 charged (+burst) | 190 | 320 | hits apply Burn, starts with Ember Censer | Kindling |
| THE VOW-KEEPER | Blade | 1 | 8.0 | 0.32 | 3.1 | 25.0 | 220 | 300 | 2 Wards/room, hearts locked, hearts → Wards, parry, Blade Echo | Unscarred |
| THE MUMMER | random | rolled | Wanderer or Bladesmith ±20% | | | | | | 2 relics + 1 active from the pools | Gatherer |

Blade Echo: 40% damage; sword arc 120° +30° per extra shot (max 240°), reach 54 px × range/300 (0.8–1.6×). Fireball: ×3 damage after 0.8 s, pierces, bursts for 60% in 80 px.

## Item pools and rarity

| Floor | Common | Uncommon | Rare |
|---|---|---|---|
| 1 | 70% | 25% | 5% |
| 2 | 50% | 35% | 15% |
| 3+ | 30% | 45% | 25% |

Luck: +2% Rare per point. Actives: 25% of pedestals. Shop prices: 10 / 15 / 22 coins before the difficulty multiplier. No item repeats within a run; after every item has been seen, plain stat relics repeat.

## Relics

| Relic | Rarity | Pools | Tags | Effect | Unlock |
|---|---|---|---|---|---|
| Veil Tear | Common | Treasure, Shop | Stat | Damage Up! (+1.5 Damage) | start |
| Quickening Shard | Common | Treasure, Shop | Stat | Tears Up! (+Attack Speed (Tears Up)) | start |
| Astral Boots | Common | Treasure, Shop | Stat, Mobility | Speed Up! (+50 Speed) | start |
| Soul Vessel | Common | Treasure, Shop | Stat, Defense | Max HP Up! (+1 Max Heart) | start |
| Ghost Needle | Uncommon | Treasure | Stat | Range & Damage Up! (+0.8 Damage · +120 Range) | start |
| Twin Prism | Uncommon | Treasure, Secret | Projectile | Double Shot! (2 Parallel Tears) (+0.5 Damage · +1 Extra Tear) | start |
| Trinity Core | Rare | Treasure, Secret | Projectile | Triple Shot! (3 Spreading Tears) (+Attack Speed (Tears Up) · +2 Extra Tear) | start |
| Death Scythe | Rare | Treasure, Secret | Projectile | Spectral Piercing Tears! (+1 Damage · Piercing Tears) | start |
| Rubber Core | Uncommon | Treasure, Secret | Projectile | Bouncing Projectiles! (+20 Speed · Bouncing Tears) | start |
| Viper Fang | Uncommon | Treasure | Status | Poison Tears (Damage over Time)! (+0.5 Damage · Inflicts Poison (Damage Over Time)) | start |
| Solar Core | Uncommon | Treasure | Status | Burn Tears (Flaming rapid ticks)! (+0.8 Damage · Inflicts Burn (Rapid Fire Damage)) | start |
| Frost Needle | Uncommon | Treasure | Status | Frost Slow (Chills and slows monsters)! (+80 Range · Inflicts Frost (Slows Enemies)) | start |
| Hollow Comet | Uncommon | Treasure | Projectile | Homing attacks! (Homing) | Wanderer's Mark |
| Splinterglass | Uncommon | Treasure | Projectile | Shots split into 2 shards on hit! (Splitting) | Into the Sanctum |
| Wraithglass Lens | Uncommon | Treasure | Projectile | Spectral shots pass through rocks! (+0.3 Damage · Spectral) | start |
| Swelling Ember | Uncommon | Treasure | Projectile | Shots grow stronger as they fly (+50%)! (Swelling) | start |
| Sermon Bell | Rare | Treasure | Projectile | Every 6th attack rings out 8 shots! | Beyond the Veil |
| Heavy Reliquary | Common | Treasure, Shop | Stat | Damage Up! (heavier, slower shots) (+1 Damage) | start |
| Thorned Rosary | Common | Treasure | Status | Hits may make foes bleed! | start |
| Stormglass Vial | Uncommon | Treasure | Status | Hits arc lightning to a nearby foe! | First Rite of Union |
| Winter's Hymn | Uncommon | Treasure | Status | The 3rd hit on a slowed foe freezes it! | start |
| Witchfire Wick | Uncommon | Treasure | Status | Burning foes spread fire when they die! | Pyre Acolyte's Mark |
| Carrion Moths | Uncommon | Treasure | Familiar | Kills may release a hunting moth! | start |
| Ossuary Drum | Uncommon | Treasure | Status | Kills may make corpses explode! | Vow-Keeper's Mark |
| Bloodlust Sigil | Common | Treasure | Status | Each kill in a room: +4% attack speed! | Slayer |
| Executioner's Brand | Uncommon | Treasure | Status | Foes below 20% health take double damage! | Bladesmith's Mark |
| Vampiric Thorn | Uncommon | Secret | Defense | Every 25th kill heals half a heart! | Secret Keeper |
| Candle Ward | Uncommon | Treasure | Defense | A Ward blocks one hit · refills each room! | First Descent |
| Shroud of Ash | Uncommon | Treasure | Mobility | Dashing leaves a burning trail! | start |
| Last Vigil | Common | Treasure | Defense | At 1 heart or less: +30% damage, +15% speed! | Death Is a Door |
| Lucky Knucklebone | Common | Treasure, Shop | Economy | Luck Up! (rarer items) | start |
| Gilded Edge | Uncommon | Shop | Economy | +0.1 damage per 5 coins held (max +2)! | Mummer's Mark |
| Tithe Purse | Common | Shop | Economy | Each floor: +1 coin per 10 held! | Patron of the Broker |
| Gargoyle Pup | Rare | Treasure | Familiar | A stone familiar copies your attacks! | Synergist |
| Orbiting Skull | Uncommon | Treasure | Defense, Familiar | A skull circles you, blocking shots! | Crypt Breaker |
| Lantern Wisp | Common | Secret | Familiar | A wisp lights your way · Range Up! (+30 Range) | Hidden Door |
| Hollowed Heart | Uncommon | Shrine | Curse | CURSE: +2 Damage · -1 heart container (+2 Damage · -1 Max Heart) | start |
| Blindfold Veil | Uncommon | Shrine | Curse | CURSE: piercing spectral shots · -30% range (Piercing Tears · Spectral) | Shrine-Touched |

## Active items

| Active | Rarity | Pools | Charge | Effect | Unlock |
|---|---|---|---|---|---|
| Astral Burst | Uncommon | Treasure, Shop | 2 rooms | Clear bullets & blast enemies! (2 Charges) | start |
| Hourglass of Time | Uncommon | Treasure, Shop | 3 rooms | Freeze all enemies for 4s! (3 Charges) | start |
| Alchemist's Crucible | Common | Treasure, Shop | 4 rooms | Turn rocks & pots into riches! (4 Charges) | start |
| Bloodbound Dagger | Rare | Treasure, Secret | 1 room | Pay blood for a 360° blade storm! (1 Charge) | start |
| Bellshatter | Common | Treasure | 1 room | Stun nearby foes and shake them apart! | Deflector |
| Shadowstep Charm | Uncommon | Treasure | recharges in 4s | Blink through the dark, untouchable! | Swift Rite |
| Ember Censer | Common | Treasure | 2 rooms | Swing a ring of fire around you! | start |
| Crimson Chalice | Uncommon | Secret | costs ½ heart | Drink deep: +50% damage for 8s! | Transfigured |
| Coin-Eater Idol | Common | Shop | costs 5 coins | Feed it coins, it mends your heart! | start |

## Item effect numbers

- Sermon Bell: every 6th attack, 8 shots at 75% damage.
- Carrion Moths: 20% of kills, a homing moth at 80% damage.
- Ossuary Drum: 10% of kills, 150% damage in 72 px.
- Thorned Rosary: 25% bleed chance per hit.
- Vampiric Thorn: half a heart every 25 kills.
- Bloodlust Sigil: +4% attack speed per kill, max 10, reset on room clear.
- Gargoyle Pup: copies attacks at 35%.
- Split shards: 40% damage at ±35°. Swelling: up to +50%.
- Proc guard: effects chain at most 2 deep; explosions and arcs have proc coefficient 0.

## Synergies and transformations

| Name | Needs | Effect |
|---|---|---|
| Caustic Flame | Viper Fang + Solar Core | Tears poison AND burn · Afflicted foes explode on death |
| Reaper's Ricochet | Death Scythe + Rubber Core | Piercing tears bounce 4 times · +15% damage per bounce |
| Glacial Lance | Frost Needle + Ghost Needle | Hits on slowed foes SHATTER for +75% damage |
| Prism Storm | Twin Prism + Trinity Core | +1 extra tear · Faster fire rate |
| Wind Walker | Astral Boots + Quickening Shard | Dodge dash cooldown -40% |
| Glass Requiem | Splinterglass + Death Scythe | Split shards pierce |
| Comet Pyre | Swelling Ember + Solar Core | Shots that reach full range explode in fire |
| Arcing Ricochet | Rubber Core + Stormglass Vial | Every bounce throws a lightning arc |
| Gargoyle's Gaze | Gargoyle Pup + Hollow Comet | The gargoyle's shots home and pierce |
| Pyre Harvest | Witchfire Wick + Ossuary Drum | Corpse explosions set everything they hit on fire |
| Usurer's Blade | Tithe Purse + Gilded Edge | Purse interest up to 10 · Gilded Edge up to +3 damage |
| Mothkin | any 3 of Hollow Comet, Carrion Moths, Candle Ward, Lantern Wisp | Pale wings · Attacks shed light motes · +60 range |
| Ashbound | any 3 of Solar Core, Swelling Ember, Witchfire Wick, Shroud of Ash, Ember Censer | Wreathed in embers · Burn ticks 30% faster and harder |

## Achievements

| Achievement | Condition | Kind | Unlocks |
|---|---|---|---|
| First Descent | Reach floor 2 | Progress | Candle Ward |
| Death Is a Door | Fall for the first time | Quirky | Last Vigil |
| Hidden Door | Find a secret room | Discovery | Lantern Wisp |
| First Rite of Union | Activate any synergy | Discovery | Stormglass Vial |
| Crypt Breaker | Defeat the floor 1 boss | Progress | Orbiting Skull |
| Gatherer | Pick up 15 different relics | Cumulative | The Mummer |
| Kindling | Kill 20 burning enemies | Cumulative | The Pyre Acolyte |
| Unscarred | Defeat a floor's boss without being hit on that floor | Challenge | The Vow-Keeper |
| Into the Sanctum | Reach floor 3 | Progress | Splinterglass |
| Veil Piercer | Win a run on any difficulty | Progress | Hard difficulty |
| Beyond the Veil | Take the trapdoor and reach floor 4 | Progress | Sermon Bell |
| Wanderer's Mark | Win as the Wanderer | Mastery | Hollow Comet |
| Bladesmith's Mark | Win as the Bladesmith | Mastery | Executioner's Brand |
| Pyre Acolyte's Mark | Win as the Pyre Acolyte | Mastery | Witchfire Wick |
| Vow-Keeper's Mark | Win as the Vow-Keeper | Mastery | Ossuary Drum |
| Mummer's Mark | Win as the Mummer | Mastery | Gilded Edge |
| Hard Road | Win on Hard | Mastery | Nightmare difficulty |
| Nightmare's End | Win on Nightmare | Mastery | the "Veilbound" title |
| Swift Rite | Defeat the floor 1 boss within 4 minutes | Challenge | Shadowstep Charm |
| Deflector | Deflect 50 enemy shots with sword slashes | Cumulative | Bellshatter |
| Secret Keeper | Find 10 secret rooms | Cumulative | Vampiric Thorn |
| Synergist | Discover 8 different synergies | Discovery | Gargoyle Pup |
| Transfigured | Complete a set transformation | Discovery | Crimson Chalice |
| Patron of the Broker | Buy 10 things in shops | Cumulative | Tithe Purse |
| Shrine-Touched | Accept a dark bargain | Discovery | Blindfold Veil |
| Slayer | Kill 500 enemies | Cumulative | Bloodlust Sigil |
