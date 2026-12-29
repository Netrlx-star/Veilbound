---
title: Heroes
tags:
  - gdd
  - heroes
---

# Heroes

Eight heroes, each defined by **one changed rule** (`CharacterDef` / `CharacterCatalog`).
Two start unlocked; each unlock condition rehearses how the hero plays.

| Hero | Style | The rule | Unlocked by |
|---|---|---|---|
| The Wanderer | Tears | the baseline ranged hero | start |
| The Bladesmith | Blade | melee arc that parries and deflects bullets | start |
| The Pyre Acolyte | Charge | tap for embers, hold for a fireball; every hit burns; starts with Ember Censer | **Kindling** — kill 20 burning enemies |
| The Vow-Keeper | Blade | one heart that never grows; 2 Wards regenerate each room | **Unscarred** — beat a floor's boss without being hit on that floor |
| The Mummer | random | random attack style, stats ±20%, random starting kit | **Gatherer** — pick up 15 different relics |
| The Stormcantor | Tears | shots chain to a second enemy; the dash stuns | **Chain Reaction** — 4 kills in 2 seconds |
| The Tithe Warden | Blade | coins are health (a hit costs 3); more coins, cheaper shops | **Hoarder** — hold 40 coins |
| The Sundered | Both | each dash swaps a ranged soul form and a melee body form | **Two Souls, One Road** — win with both starting heroes |

## Elements and powers

Every hero has their own element: a colour, an attack look, a hit effect, a dash trail, three sounds and one power
with its own sign (`HeroElement.cs`, `HeroPowers.cs`, `SignatureArt.cs`).

| Hero | Element | Power |
|---|---|---|
| The Wanderer | Starlight, deep blue | **Bright Star** — every 4th attack hits for 1.25x and pierces one foe |
| The Bladesmith | Steel, silver | **Rupture** — the 3rd hit on a foe bursts for 12 |
| The Pyre Acolyte | Fire, orange | **Burn** — every hit burns |
| The Vow-Keeper | Frost, ice blue | **Icebreak** — the 4th hit on a foe breaks ice for 13 and chills others near |
| The Mummer | Foxfire, turquoise | **Wisp** — every 3rd attack that hits sends out a hunting flame |
| The Stormcantor | Lightning, cyan | **Grounding** — with no 2nd foe near, the same foe takes 25% more |
| The Tithe Warden | Coin, jade | **Toll** — every 5th hit throws 3 jade coins, 6 each |
| The Sundered | Spirit and shadow | **Reckoning** — both forms mark a foe; at 3 marks a body hit cuts for 12 |

Only the hero's own attack counts, not echoes, shards or familiars. Pieces circling the hero's feet show that the next hit
sets off Bright Star, Wisp or Toll; pieces at a foe's feet show the same for Rupture, Icebreak and Reckoning; small ◆ marks on a foe show Icebreak's and Reckoning's count.
Idea for later: more elements from novels.

## Paths: three heroes, played another way
Chosen per hero in the Reliquary, open after the first win with them (`HeroPaths.cs`). Never in a Daily Rite, Trial or station, never ranked.
- **Anvil** (Bladesmith): a tap is a slash for 0.8x that opens a wound; hold 0.6 s and let go for a half circle of 2.25x that bursts it. Only the cut returns shots and parries.
- **Hanging Stars** (Wanderer, Space): shots stop at 60% of the range and hang; stop attacking and all fly home, 0.6x each way. 2.5 s and six shots at most (`HangingStars.cs`).
- **Left Behind** (Sundered, Time): the form left by a dash stays 3 s and repeats three attacks for 30%; the dash needs 1.5 s (`LeftBehind.cs`).

Each hero has **completion marks** (Normal / Hard / Nightmare wins), shown above the altar;
marks unlock themed items and skins. Melee heroes trade safety for damage (the Bladesmith's base
DPS is about twice the Wanderer's).

Related: [[Progression and Meta]] · [[Game Overview]] · repo `docs/balance.md`
