# Release 8: strange rooms

**Status:** approved by the user on 30 December 2026. Base: `76f47ff`. From `reports/Veilbound depth and challenge.md`, chapter 5.
The numbers below come from the code and from calculations; what still has to be measured is named as such.

**Why:** from about the fifth run on, no group of foes is new. These rooms add decisions, not more foes: do I want danger now for something later?
**Not wanted:** a room you must visit, a price that can kill, more coins in the game, changes to the fights people already know.

## 1. The guest room
One on every floor, a dead end beside an ordinary fight room, never locked, with its own colour and sign on the door and on both maps.
- It is placed after everything else, with random numbers of its own. **All other rooms, foes, stones and items of the floor stay as they are.** A simulation of the map rules found a place on 96% of floors; on the others it may hang on the start room.
- Floors 1 and 2 have the Bell and the Wager, in an order dealt by the seed; floor 3 has the Swap Altar, because on floor 2 almost half of all heroes would own fewer than two relics to offer (estimate). From floor 4 on they are dealt again.
- Everything is chosen by standing on a spot for one second (the ring of the Broker's tab), so nobody pays by walking past. All numbers stand on the card. You can leave and come back.
- Bell and Wager are about a fight **on this floor**. If none is left, the card says so and takes nothing.
- The Tithe Warden, whose coins are their life, can pay coins here only with 6 or more.
- Not in Trials and not in the stations. In the Daily Rite it is the same for everybody.

## 2. The three events
**Bell of Trial.** Ring it once: one more champion in your next fight, then an Omen. Ring it twice: two champions, then one of two trinkets.
- The champions are foes of that room that would have been ordinary. If too few of those are left, the missing one comes as an extra foe.
- They leave no gift of their own, or the danger would pay for itself: more champions once cost the bots not a single win.
- If only one trinket is left it comes alone; if none is left, an Omen. A young profile has no Omens unlocked: it gets a bomb and a key for each ring, and the card says so (added after the review).
- For the Vow-Keeper the Bell is cheaper than for others, because her Wards come back after every fight. I accept that instead of a rule for one hero.

**Swap Altar.** It holds out two of your relics (or the only one that fits). Give one and get another of the same rarity that does something else (no shared tag). What you would get is hidden; for 3 coins you see both. One swap.
- It never asks for a curse, or for a relic whose gift is already spent (Soul Vessel, Bone Cage, Gravedigger's Spade, Warden's Keyring, Candle Ward), and never gives a curse. The Vow-Keeper and the Tithe Warden, whose hearts are fixed, may give the Soul Vessel and never get it.
- A set you have completed stays yours, as today.
- Offers and answers are fixed and saved when you first walk in, and the answers leave the item pool then. Leaving and loading never change them. If nothing fits, the altar says so and takes nothing.

**The Wager.** Stake 3 coins that you are hit at most this often in your next fight. Win: the stake back and a bomb or a key; you choose which when you stake. Lose: the stake is gone.

| Hits allowed on floor | 1 | 2 | 4 and on |
|---|---|---|---|
| Heroes with a blade | 0 | 0 | 0 |
| Heroes who shoot | 0 | 1 | 3 |
| The Sundered (both) | 0 | 1 | 2 |

- Every blow that lands counts, also when a Ward or coins pay for it. The hits so far are saved, so leaving the room or the game doesn't undo them.
- By a rough calculation from bots that never dodge, blades win it in 89% of fights on floor 1 and 66% on floor 2, shooters in 63% and 54%. A bomb or a key is worth 5 coins, so it pays from about 37%.
- The Broker takes no share of a returned stake.

## 3. The dark stair
After bosses 1 and 2 there are two ways down. The quiet one is today's floor. **On the dark one every fight has one more foe, and two rooms have one more champion. When the floor's last ordinary fight is won, one of two relics appears there.**
- The two relics are of the kind that doesn't raise your attacks (role Rest: hearts, Wards, speed, coins and the like).
- Nothing that was added leaves a gift, neither foes nor champions.
- The dark floor is the quiet floor plus the danger: same map, same rooms, same treasure, shop and secret. The two relics are drawn when the floor is made, after the boss's, so that one stays the same too.
- Both signs say what waits below. A dark floor keeps a sign beside the floor's name.
- At most 2 Shooters, 2 Turrets and 1 Grave Guard in a room, as always. The extra foe never stands closer to a door than the others.
- Only for floors 2 and 3. Not in Trials and stations. The burden Lean Altar doesn't take this relic away.

**Changed from the report** (the next boss offers one relic of two): boss 3 ends most runs, so on floor 3 the reward would have been worth nothing. This way it comes before the boss, and only to those who took all the danger. The price: it is an extra relic. An attack relic would very probably have made the last boss fall 20% sooner, so it isn't one.

## 4. What I left out
- **The Scales** (a heart for coins, coins for a heart). Three floors pay 48 coins for certain. Eight coins more before the Weaver once made her fall 13% sooner, over the limit of 10%, and one sold heart is exactly that. The Vow-Keeper and the Tithe Warden can't gain or lose a heart, and buying one is already the Soul Vessel for 10 coins.
- **The Wager paying double.** Up to 9 more coins a run, and it goes to those who need them least. With a bomb or a key no new coins enter the game, except the 5 in a secret room that the bomb may open.
- **Unbroken Urns, the Trial fight, hazards:** not now.

## 5. How it is built
Considered:
1. **A room type of its own that the floor plan doesn't count** (chosen). Fights, coins and distances only count types 1 to 4, so nothing else moves.
2. Turning an ordinary room into a guest room. No new map rule, but one fight less, and the purse and all later rooms change.
3. Events in the middle of ordinary rooms. No map change, but the same rooms would mean something else, and nobody could choose to skip them.

- **The next fight carries a promise** (bell or wager): kept in the run and in the save until an ordinary fight on this floor is won, whichever it is. Leaving and loading rebuilds it with its champions and hits.
- **Rewards need places.** Up to three can fall due in one room (its own drop, the Bell's, the dark floor's). Each has its own saved entry and a free spot at least 40 px from stones and 90 px from the others.
- **Taking a relic away is new.** The game can only add them. Not one undo per relic: the hero's values are cleared and built again from what they own, by the same code that loads a run. Both are then tested together.
- **The dark floor** is a second pass over the finished plan with its own random numbers. The choice is saved, because plans are rebuilt after loading.
- Files: new `GuestRooms.cs`, `NextFight.cs` and `EventStand.cs`; `RoomManager.cs`, `Room.cs`, `FloorPlan.cs`, `BaseEnemy.cs`, `PlayerController.cs`, `ItemEffects.cs`, `ItemPool.cs`, `SaveManager.cs`, `GameManager.cs`, `Trapdoor.cs`, `HUD.cs`, `Minimap.cs`, `TacticalMapOverlay.cs`, `ContentVersion.cs`.
- Order, each with its own commit: the room with the Bell, the Swap Altar, the Wager, the dark stair. Each can be taken out again alone.
- **Dungeon version 4.** The new rooms and the stair ask for that version, so a run saved before finishes without them. The Daily Rite changes for everyone who updates.

## 6. Tests and limits
- **Nothing else moves:** with the guest room taken out of the map text, the fingerprint of version 3 (`b784ec6c4aac8f14`) comes out again. 1,000 floors with and without it agree in every other room; the shop stays locked where it was.
- The same seed gives the same kind of guest and the same dark floor in any walking order, and with the same relics the same altar; also after save and continue before, during and after each event.
- All eight heroes, each event with no coins, in debt, at half a heart, with and without Wards. No price can kill.
- Every relic that can be given is given once and compared with a hero who never had it.
- The coins paid by rooms, bosses, foes and events are never above today's, dark floor included.
- All 18 room shapes, in every mirroring, have places for all three rewards at once.
- Each check is seen failing once.
- **Single fights, at least 200 per hero and floor** (Wanderer, Bladesmith, Vow-Keeper, Tithe Warden), the same rooms with and without the added danger. Whole runs are too few to tell 25% from chance.
  The dark floor must cost at least 25% more hits, and a champion of the Bell more hits than none, clearly beyond chance.
- **24 whole runs each** for deaths and boss times: with one and with two dark floors the Sovereign falls at most 10% sooner, and Normal can be won without the dash.
- If a limit is missed, the numbers change, not the limit. If the last boss still falls too soon, the relics become trinkets.
- **Stop rules, the user's:** an event you walk past after five runs goes out, and the dark stair if nobody takes it.
