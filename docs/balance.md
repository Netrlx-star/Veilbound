# Veilbound balance sheet

Generated from the game's data (`scripts/systems/BalanceSheet.cs`). Do not edit by hand: change the numbers in code, then regenerate.
All values are first drafts for play-testing.

## Heroes

| Hero | Attack | Hearts | Damage | Delay (s) | Attacks/s | Base DPS | Speed | Range | Rules | Unlock |
|---|---|---|---|---|---|---|---|---|---|---|
| THE WANDERER | Tears | 3 | 4.0 | 0.36 | 2.8 | 11.1 | 200 | 300 |  | start |
| THE BLADESMITH | Blade | 4 | 6.5 | 0.30 | 3.3 | 21.7 | 215 | 300 | parry, Blade Echo | start |
| THE PYRE ACOLYTE | Charge | 3 | 3.0 | 0.45 | 2.2 | 6.7 tap / 11.3 charged (+burst) | 190 | 320 | hits apply Burn, starts with Ember Censer | Kindling |
| THE VOW-KEEPER | Blade | 1 | 8.0 | 0.32 | 3.1 | 25.0 | 220 | 300 | 2 Wards/room, hearts locked, hearts → Wards, parry, Blade Echo | Unscarred |
| THE MUMMER | random | rolled | Wanderer or Bladesmith ±20% | | | | | | 2 relics + 1 active from the pools | Gatherer |
| THE STORMCANTOR | Tears | 2.5 | 2.8 | 0.28 | 3.6 | 10.0 | 225 | 260 | shots chain 50%, dash stuns | Chain Reaction |
| THE TITHE WARDEN | Blade | 0.5 | 5.5 | 0.34 | 2.9 | 16.2 | 205 | 300 | hearts locked, parry, Blade Echo, coins are health (starts 15), +50% coins, -25% prices | Hoarder |
| THE SUNDERED | Tears | 3 | 3.6 | 0.36 | 2.8 | 10.1 | 205 | 300 | dash swaps tears (91% of the Wanderer's damage) and blade (85% of the Bladesmith's) | Two Souls, One Road |

Path Anvil (Bladesmith): tap ×0.8, held cut ×2.25 over at least 180° after 2 attack delays (never under 0.3 s), which bursts a Bleed for 12 at once; 75% walking speed while holding. About 41 damage a second against one target with tap and cut in turn, 31 with taps only, 23 with cuts only.
Path Hanging Stars (Wanderer): ×0.6 out and ×0.6 back, hangs at 60% of the range for up to 2.5 s, at most 6 shots; all fly home 0.25 s after the last attack. About 13 damage a second against one target when let go in time, 7 when only held (normal 12).
Path Left Behind (Sundered): the form that is left stays for 3 s and repeats 3 attacks for 30%; dash 1.5 s instead of 1.2 s.
Blade Echo: 40% damage; sword arc 120° +30° per extra shot (max 240°), +15 / 20 / 35% damage with 2 / 3 / more shots; tears share the damage: 2 × 70%, 3 × 55%, 5 × 40%; reach 54 px × range/300 (0.8–1.6×). Fireball: ×3 damage after 0.8 s, pierces, bursts for 60% in 80 px. Base DPS leaves out powers and statuses: Rupture alone takes the Bladesmith to about 35 against one target.

## Hero elements and powers

| Hero | Element | Power | What it does |
|---|---|---|---|
| THE WANDERER | Starlight | Bright Star | every 4th attack hits for 1.25x and pierces a foe |
| THE BLADESMITH | Steel | Rupture | the 3rd hit on a foe bursts for 12 |
| THE PYRE ACOLYTE | Fire | Burn | every hit sets the foe on fire |
| THE VOW-KEEPER | Frost | Icebreak | the 4th hit on a foe breaks ice for 13, chilling others near |
| THE MUMMER | Foxfire | Wisp | every 3rd attack that hits sends out a hunting flame |
| THE STORMCANTOR | Lightning | Grounding | with no 2nd foe near, the same foe takes 25% more |
| THE TITHE WARDEN | Coin | Toll | every 5th hit throws 3 jade coins for 6 each |
| THE SUNDERED | Spirit & Shadow | Reckoning | both forms mark a foe; at 3 marks a body hit cuts for 12 |

Only the hero's own slash or tears count, once per foe and attack. Counts on a foe fade after 4 s. Power damage sets off no power and no on-hit relic; a kill still counts as a kill. The wisp deals 10 in blade runs and 30% of the hero's damage in ranged runs. Icebreak chills other foes within 60 px for 1 s, never a boss.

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
| Veil Tear | Common | Treasure, Shop | Stat | Damage Up! (+20% Damage) | start |
| Quickening Shard | Common | Treasure, Shop | Stat | Attack faster! (20% less time between attacks) | start |
| Astral Boots | Common | Treasure, Shop | Stat, Mobility | Speed Up! (+50 Speed) | start |
| Soul Vessel | Common | Treasure, Shop | Stat, Defense | Max HP Up! (+1 Max Heart) | start |
| Ghost Needle | Uncommon | Treasure | Stat | Range & Damage Up! (+12% Damage · +120 Range) | start |
| Twin Prism | Uncommon | Treasure, Secret | Projectile | Two shots of 70% each · a blade swings wider and 15% harder | start |
| Trinity Core | Rare | Treasure, Secret | Projectile | Three shots of 55% each · a blade swings far wider and 20% harder | start |
| Death Scythe | Rare | Treasure, Secret | Projectile | Spectral Piercing Tears! (+12% Damage · Piercing Tears) | start |
| Rubber Core | Uncommon | Treasure, Secret | Projectile | Bouncing Projectiles! (+20 Speed · Bouncing Tears) | start |
| Viper Fang | Uncommon | Treasure | Status | Poison Tears (Damage over Time)! (+5% Damage · Inflicts Poison (Damage Over Time)) | start |
| Solar Core | Uncommon | Treasure | Status | Burn Tears (Flaming rapid ticks)! (+5% Damage · Inflicts Burn (Rapid Fire Damage)) | start |
| Frost Needle | Uncommon | Treasure | Status | Frost Slow (Chills and slows monsters)! (+80 Range · Inflicts Frost (Slows Enemies)) | start |
| Hollow Comet | Uncommon | Treasure | Projectile | Homing attacks! (Homing) | Wanderer's Mark |
| Splinterglass | Uncommon | Treasure | Projectile | Shots split into 2 shards on hit! (Splitting) | Into the Sanctum |
| Wraithglass Lens | Uncommon | Treasure | Projectile | Spectral shots pass through rocks! (+5% Damage · Spectral) | start |
| Swelling Ember | Uncommon | Treasure | Projectile | Shots grow stronger as they fly (+50%)! (Swelling) | start |
| Sermon Bell | Rare | Treasure | Projectile | Every 6th attack rings out 8 shots! | Beyond the Veil |
| Heavy Reliquary | Common | Treasure, Shop | Stat | Damage Up! (heavier, slower shots) (+25% Damage) | start |
| Thorned Rosary | Common | Treasure | Status | Hits may make foes bleed! | start |
| Stormglass Vial | Uncommon | Treasure | Status | Hits arc lightning to a nearby foe! | First Rite of Union |
| Winter's Hymn | Uncommon | Treasure | Status | Hits chill. The 3rd in a row freezes the foe! | start |
| Witchfire Wick | Uncommon | Treasure | Status | Burning foes spread fire when they die! | Pyre Acolyte's Mark |
| Carrion Moths | Uncommon | Treasure | Familiar | Kills may release a hunting moth! | start |
| Ossuary Drum | Uncommon | Treasure | Status | Kills may make corpses explode! | Reaper's Tally |
| Bloodlust Sigil | Common | Treasure | Status | Each kill in a room: +4% attack speed! | Slayer |
| Executioner's Brand | Uncommon | Treasure | Status | Foes below 20% health take double damage! | Bladesmith's Mark |
| Vampiric Thorn | Uncommon | Secret | Defense | Every 25th kill heals half a heart! | start |
| Candle Ward | Uncommon | Treasure | Defense | A Ward blocks one hit · refills each room! | First Descent |
| Shroud of Ash | Uncommon | Treasure | Mobility | Dashing leaves a burning trail! | start |
| Last Vigil | Common | Treasure | Defense | At 1 heart or less: +30% damage, +15% speed! | start |
| Lucky Knucklebone | Common | Treasure, Shop | Economy | Luck Up! (rarer items) | start |
| Gilded Edge | Uncommon | Shop | Economy | +1.5% damage per 5 coins held (max +30%)! | Tithe Warden's Mark |
| Tithe Purse | Common | Shop | Economy | Each floor: +1 coin per 10 held! | Patron of the Broker |
| Gargoyle Pup | Rare | Treasure | Familiar | A stone familiar copies your attacks! | Synergist |
| Orbiting Skull | Uncommon | Treasure | Defense, Familiar | A skull circles you, blocking shots! | Crypt Breaker |
| Lantern Wisp | Common | Secret | Familiar | A wisp lights your way · Range Up! (+30 Range) | Hidden Door |
| Folded Veil | Uncommon | Treasure | Projectile | Shots that hit a wall go on from the wall across! (Folding) | start |
| The Second Hand | Rare | Treasure | Projectile | Every 4th attack strikes again from where you stood! | start |
| Hollowed Heart | Uncommon | Shrine | Curse | CURSE: Damage Up · -1 heart container (+35% Damage · -1 Max Heart) | start |
| Blindfold Veil | Uncommon | Shrine | Curse | CURSE: piercing spectral shots · -30% range (Piercing Tears · Spectral) | start |
| Gravebloom Seed | Rare | Treasure | Projectile | Shots burst into bone shards when they land! (gravebloom) | Reaper's Tally |
| Returning Sickle | Rare | Treasure | Projectile | Shots fly back to you, hitting again! (boomerang) | start |
| Lingering Shade | Common | Treasure | Familiar | Slain foes rise as allied ghosts for a moment! | Death Is a Door |
| Bramble Mail | Common | Treasure | Defense | Foes that touch you take 3x your damage! | start |
| Bone Cage | Uncommon | Treasure | Defense | +2 Wards that never refill! | Vow-Keeper's Mark |
| Gravedigger's Spade | Common | Shop | Economy | +2 Bombs · secret rooms show on the map! | Secret Keeper |
| Warden's Keyring | Common | Shop | Economy | +2 Keys · shop doors open for you! | start |
| Grave Moth | Common | Treasure | Familiar | A moth fetches pickups for you! | start |
| Spectral Blade | Rare | Treasure | Familiar | A ghost sword circles you, slashing foes! | Sundered's Mark |
| Pact of Hunger | Uncommon | Shrine | Curse | CURSE: every 15th kill heals · hearts never drop | Abstinent |
| Gambler's Eye | Uncommon | Shrine | Curse | CURSE: double coin drops · shop prices +50% | Shrine-Touched |
| Bargain of Bones | Uncommon | Shrine | Curse | CURSE: actives charge twice as fast · each use costs half a heart | Shrine-Touched |
| Ember Covenant | Uncommon | Shrine | Curse | CURSE: every hit burns · burning foes hit you twice as hard (Inflicts Burn (Rapid Fire Damage)) | Glass Vow |

## Active items

| Active | Rarity | Pools | Charge | Effect | Unlock |
|---|---|---|---|---|---|
| Astral Burst | Uncommon | Treasure, Shop | 2 rooms | Clear bullets & blast enemies! (2 Charges) | start |
| Hourglass of Time | Uncommon | Treasure, Shop | 3 rooms | Slow all enemies for 4s! (3 Charges) | start |
| Alchemist's Crucible | Common | Treasure, Shop | 4 rooms | Turn rocks & pots into riches! (4 Charges) | start |
| Bloodbound Dagger | Rare | Treasure, Secret | 1 room | Pay blood for a 360° blade storm! (1 Charge) | start |
| Bellshatter | Common | Treasure | 1 room | Stun nearby foes and shake them apart! | start |
| Shadowstep Charm | Uncommon | Treasure | recharges in 4s | Blink through the dark, untouchable! | Swift Rite |
| Ember Censer | Common | Treasure | 2 rooms | Swing a ring of fire around you! | start |
| Crimson Chalice | Uncommon | Secret | costs ½ heart | Drink deep: +50% damage for 8s! | Blood Price |
| Coin-Eater Idol | Common | Shop | costs 5 coins | Feed it coins, it mends your heart! | Wrecker |
| Mirror of Rebuke | Uncommon | Treasure | 3 rooms | Throw every enemy shot back! | Deflector |
| Rite Candle | Rare | Secret | 1 room | Reroll the items in this room (burns out)! | Mummer's Mark |
| Gravecall Horn | Rare | Treasure | 6 rooms | Summon three ghostly allies! | Transfigured |

## Trinkets (one slot, swap to change)

| Trinket | Rarity | Effect | Unlock |
|---|---|---|---|
| Cracked Bell | Common | Hits may stun foes for a moment | Stormcantor's Mark |
| Moth-Eaten Glove | Common | Pickups drift toward you | start |
| Wax Seal | Uncommon | Your active item gains a charge each floor | Persistent |
| Corroded Spur | Common | +25% damage against champions | Champion's Bane |
| Pilgrim's Token | Uncommon | Shops stock an extra ware | Archivist |
| Gallows Reprieve | Rare | Once per floor, a killing blow leaves you at half a heart | Last Breath |

## Omens (one slot, single use, Q)

| Omen | Rarity | Effect | Unlock |
|---|---|---|---|
| Omen of the Lantern | Common | Reveals the whole floor map | Persistent |
| Omen of the Hearth | Uncommon | Heals you fully | Persistent |
| Omen of the Gate | Uncommon | Carries you to the treasure room | Persistent |
| Omen of Plenty | Rare | Spawns a second item choice here | Persistent |
| Omen of the Veil | Uncommon | 6 seconds of invulnerability | Persistent |

Room-clear drops (ordinary rooms): trinket 7%, Omen 10%. Every shop sells one Omen; with Pilgrim's Token also a trinket.

## Item effect numbers

- Folded Veil: goes on from the wall across at 70%, with Rubber Core at 100%.
- The Second Hand: every 4th attack again after 0.9 s at 60%; with the Hourglass every 3rd.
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
| Prism Storm | Twin Prism + Trinity Core | Five shots of 40%, or a swing 35% harder · 8% less time between attacks |
| Wind Walker | Astral Boots + Quickening Shard | Dodge dash cooldown -40% |
| Glass Requiem | Splinterglass + Death Scythe | Split shards pierce |
| Comet Pyre | Swelling Ember + Solar Core | Shots that reach full range explode in fire |
| Arcing Ricochet | Rubber Core + Stormglass Vial | Every bounce throws a lightning arc |
| Gargoyle's Gaze | Gargoyle Pup + Hollow Comet | The gargoyle's shots home and pierce |
| Pyre Harvest | Witchfire Wick + Ossuary Drum | Corpse explosions set everything they hit on fire |
| Usurer's Blade | Tithe Purse + Gilded Edge | Purse interest up to 10 · Gilded Edge up to +45% damage |
| Frozen Hour | Orbiting Skull + Hourglass of Time | During the Hourglass, skulls spin twice as fast and freeze what they touch |
| Bloodletter | Thorned Rosary + Bloodlust Sigil | Each bleed feeds Bloodlust and counts for Rally like a swing |
| Tolling Dusk | Sermon Bell + Cracked Bell | The Sermon Bell's ring always stuns |
| Veilwalker | Shadowstep Charm + Astral Boots | A kill right after a blink refills the Shadowstep Charm |
| Endless Hall | Folded Veil + Rubber Core | Folded shots keep their full damage, then bounce |
| Stolen Minute | The Second Hand + Hourglass of Time | Every 3rd attack strikes again |
| Mothkin | any 3 of Hollow Comet, Carrion Moths, Candle Ward, Lantern Wisp, Grave Moth | Pale wings · Attacks shed light motes · +60 range |
| Ashbound | any 3 of Solar Core, Swelling Ember, Witchfire Wick, Shroud of Ash, Ember Censer | Wreathed in embers · Burn deals 30% more damage |
| Bloodsworn | any 3 of Thorned Rosary, Bloodlust Sigil, Vampiric Thorn, Last Vigil, Crimson Chalice, Bloodbound Dagger | Crimson trail · Rally lasts 4s, 2 swings win half a heart · clearing a room after a hit heals half a heart |
| Ossuary | any 3 of Death Scythe, Gravebloom Seed, Ossuary Drum, Executioner's Brand, Bone Cage, Orbiting Skull | Bone-plated · a second orbiting skull · hits you take release bone shards |

## Bosses

Health on each boss's first floor. **Guard**: outside its openings a boss weakens damage that comes in faster than this many points a second, but never below 40% of it; Exposed (×1.25) and Broken (×1.5) bosses have no guard.

| Boss | Floor | Base health | Normal | Hard | Nightmare | Guard, every difficulty (damage/s) |
|---|---|---|---|---|---|---|
| VEIL GOLIATH | 1 | 330 | 330 | 446 | 578 | 11.0 |
| THE SHADOW WEAVER | 2 | 260 | 317 | 428 | 555 | 11.3 |
| THE VEIL SOVEREIGN | 3 | 480 | 760 | 1026 | 1331 | 12.7 |
| QUENCHED GOLIATH | 1 | 330 | 330 | 446 | 578 | 11.0 |
| THE MOULTED WEAVER | 2 | 260 | 317 | 428 | 555 | 11.3 |

### VEIL GOLIATH

- Phase 1, from 100% health: crater_leap, crater_leap, ember_retch, ember_retch, knuckle_sweep, knuckle_sweep
- Phase 2, from 55% health: twin_leap, cinder_rain, cinder_rain, ember_retch2, ember_retch2, knuckle_sweep, knuckle_sweep

| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |
|---|---|---|---|---|---|
| crater_leap | 1.45 |  | 1.1 | 1.1 | signature |
| ember_retch | 0.55 |  | 0.6 |  |  |
| knuckle_sweep | 0.60 | yes | 0.7 |  | only up close |
| cinder_rain | 0.50 |  | 0.5 |  |  |
| twin_leap | 1.45 |  | 1.3 | 1.3 | signature |
| ember_retch2 | 0.55 |  | 0.6 |  |  |

### THE SHADOW WEAVER

- Phase 1, from 100% health: veil_step, veil_step, silk_snare, silk_snare, spindle_spiral, spindle_spiral
- Phase 2, from 66% health: veil_step2, veil_step2, silk_snare, spindle_spiral, egg_clutch, egg_clutch, loom_lattice, loom_lattice
- Phase 3, from 33% health: veil_step2, silk_snare2, spindle_spiral2, egg_clutch, loom_lattice2, widows_crown, widows_crown

| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |
|---|---|---|---|---|---|
| veil_step | 0.50 |  | 0.8 |  |  |
| silk_snare | 0.45 |  | 1.0 |  |  |
| spindle_spiral | 0.60 |  | 1.2 | 1.0 |  |
| veil_step2 | 0.50 |  | 0.8 |  |  |
| egg_clutch | 0.70 |  | 0.6 |  |  |
| loom_lattice | 1.90 |  | 1.3 | 1.3 | signature |
| silk_snare2 | 0.45 |  | 1.0 |  |  |
| spindle_spiral2 | 0.60 |  | 1.2 | 1.0 |  |
| loom_lattice2 | 2.30 |  | 1.3 | 1.3 | signature |
| widows_crown | 0.70 |  | 1.4 | 1.4 | signature |

### THE VEIL SOVEREIGN

- Phase 1, from 100% health: sweep, sweep, charge, rings
- Phase 2, from 70% health: sweep2, sweep2, charge, rings3, judgement_lances, judgement_lances
- Phase 3, from 40% health: sweep2, judgement_lances, rings3, verdict_wall, verdict_wall, triple_verdict, triple_verdict
- Phase 4, from 10% health: last_rite (open the whole time: no guard, ×1.5 damage)

| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |
|---|---|---|---|---|---|
| sweep | 0.75 | yes | 0.9 |  | only up close |
| sweep2 | 0.65 | yes | 1.0 |  | only up close |
| charge | 0.70 |  | 1.3 | 1.3 | signature |
| triple_verdict | 0.50 |  | 1.5 | 1.5 | signature |
| rings | 0.60 |  | 1.0 |  |  |
| rings3 | 0.60 |  | 1.0 |  |  |
| judgement_lances | 0.40 |  | 0.8 |  |  |
| verdict_wall | 1.00 |  | 1.4 | 1.4 | signature |
| last_rite | 0.60 |  | 0.5 |  |  |

### QUENCHED GOLIATH

- Phase 1, from 100% health: crater_leap, crater_leap, slab_heave, slab_heave, knuckle_sweep, knuckle_sweep
- Phase 2, from 55% health: twin_leap, twin_leap, cinder_rain, slab_heave2, slab_heave2, knuckle_sweep, knuckle_sweep

| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |
|---|---|---|---|---|---|
| crater_leap | 1.45 |  | 1.1 | 1.1 | signature |
| slab_heave | 0.70 |  | 0.6 |  |  |
| knuckle_sweep | 0.60 | yes | 0.7 |  | only up close |
| cinder_rain | 0.50 |  | 0.5 |  |  |
| twin_leap | 1.45 |  | 1.3 | 1.3 | signature |
| slab_heave2 | 0.70 |  | 0.6 |  |  |

### THE MOULTED WEAVER

- Phase 1, from 100% health: veil_step, veil_step, veil_step, silk_snare, spindle_spiral, spindle_spiral
- Phase 2, from 66% health: veil_step2, veil_step2, veil_step2, silk_snare, spindle_spiral, egg_clutch, loom_lattice, loom_lattice
- Phase 3, from 33% health: veil_step2, veil_step2, silk_snare2, spindle_spiral2, egg_clutch, loom_lattice2, widows_crown, widows_crown

| Move | First warning (s) | Parryable | Recovery (s) | Exposed (s) | Notes |
|---|---|---|---|---|---|
| veil_step | 0.50 |  | 0.8 |  |  |
| silk_snare | 0.45 |  | 1.0 |  |  |
| spindle_spiral | 0.60 |  | 1.2 | 1.0 |  |
| veil_step2 | 0.50 |  | 0.8 |  |  |
| egg_clutch | 0.70 |  | 0.6 |  |  |
| loom_lattice | 1.90 |  | 1.3 | 1.3 | signature |
| silk_snare2 | 0.45 |  | 1.0 |  |  |
| spindle_spiral2 | 0.60 |  | 1.2 | 1.0 |  |
| loom_lattice2 | 2.30 |  | 1.3 | 1.3 | signature |
| widows_crown | 0.70 |  | 1.4 | 1.4 | signature |

## Achievements

| Achievement | Condition | Kind | Unlocks |
|---|---|---|---|
| First Descent | Reach floor 2 | Progress | Candle Ward |
| Death Is a Door | Fall for the first time | Quirky | Lingering Shade |
| Hidden Door | Find a secret room | Discovery | Lantern Wisp |
| First Rite of Union | Activate any synergy | Discovery | Stormglass Vial |
| Crypt Breaker | Defeat the floor 1 boss | Progress | Orbiting Skull |
| Gatherer | Pick up 15 different relics | Cumulative | The Mummer |
| Kindling | Kill 20 burning enemies | Cumulative | The Pyre Acolyte |
| Unscarred | Defeat a floor's boss without being hit on that floor | Challenge | The Vow-Keeper |
| Into the Sanctum | Reach floor 3 | Progress | Splinterglass |
| Veil Piercer | Win a run on any difficulty | Progress | Hard difficulty, the Trials |
| Beyond the Veil | Take the trapdoor and reach floor 4 | Progress | Sermon Bell |
| Wanderer's Mark | Win as the Wanderer | Mastery | Hollow Comet |
| Bladesmith's Mark | Win as the Bladesmith | Mastery | Executioner's Brand |
| Pyre Acolyte's Mark | Win as the Pyre Acolyte | Mastery | Witchfire Wick |
| Vow-Keeper's Mark | Win as the Vow-Keeper | Mastery | Bone Cage |
| Mummer's Mark | Win as the Mummer | Mastery | Rite Candle |
| Hard Road | Win on Hard | Mastery | Nightmare difficulty |
| Nightmare's End | Win on Nightmare | Mastery | the "Veilbound" title |
| Swift Rite | Defeat the floor 1 boss within 4 minutes | Challenge | Shadowstep Charm |
| Deflector | Deflect 50 enemy shots with sword slashes | Cumulative | Mirror of Rebuke |
| Secret Keeper | Find 10 secret rooms | Cumulative | Gravedigger's Spade |
| Synergist | Discover 8 different synergies | Discovery | Gargoyle Pup |
| Transfigured | Complete a set transformation | Discovery | Gravecall Horn |
| Patron of the Broker | Buy 10 things in shops | Cumulative | Tithe Purse |
| Shrine-Touched | Accept a dark bargain | Discovery | Gambler's Eye, Bargain of Bones |
| Slayer | Kill 500 enemies | Cumulative | Bloodlust Sigil |
| Chain Reaction | Kill 4 enemies within 2 seconds | Challenge | The Stormcantor |
| Hoarder | Hold 40 coins at once | Challenge | The Tithe Warden |
| Two Souls, One Road | Win with both the Wanderer and the Bladesmith | Mastery | The Sundered |
| Stormcantor's Mark | Win as the Stormcantor | Mastery | Cracked Bell |
| Tithe Warden's Mark | Win as the Tithe Warden | Mastery | Gilded Edge |
| Sundered's Mark | Win as the Sundered | Mastery | Spectral Blade |
| Abstinent | Reach floor 3 without picking up a heart | Challenge | Pact of Hunger |
| Glass Vow | Win with 2 hearts or fewer | Challenge | Ember Covenant |
| Last Breath | Clear a room at half a heart | Challenge | Gallows Reprieve |
| Reaper's Tally | Kill 2,500 enemies | Cumulative | Ossuary Drum, Gravebloom Seed |
| Champion's Bane | Kill 25 champions | Cumulative | Corroded Spur |
| Wrecker | Destroy 100 rocks and pots | Cumulative | Coin-Eater Idol |
| Persistent | Finish 10 runs | Cumulative | Omen of the Lantern, Omen of the Hearth, Omen of the Gate, Omen of Plenty, Omen of the Veil, Wax Seal |
| Blood Price | Use the Bloodbound Dagger 10 times | Quirky | Crimson Chalice |
| Archivist | Discover 40 different items | Discovery | Pilgrim's Token |
| Daily Devotion | Finish a Daily Rite | Discovery | the "Devoted" title |
| Veilbound | Earn the Normal mark with all 8 heroes | Mastery | the "Eternal Veilbound" title |
| Six Floors Down | Reach floor 6 | Progress | the "Delver" title |
| Nine Floors Down | Reach floor 9 | Progress | the "Deepwalker" title |
| Twelve Floors Down | Reach floor 12 | Progress | the "Abyssborn" title |
| Three Rites | Finish a Daily Rite on 3 different days | Cumulative | the "Faithful" title |
| Seven Rites | Finish a Daily Rite on 7 different days | Cumulative | the "Keeper of the Rite" title |
| Every Trial | Win all 6 Trials | Mastery | the "Trialbound" title |
| Not a Scratch | Beat each of the 3 bosses once without losing health in the fight | Challenge | the "Untouched" title |
| Hard Chorus | Earn the Hard mark with all 8 heroes | Mastery | the "Unbowed" title |
