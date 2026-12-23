# Coins and shops: design

Status: approved and built 2026-12-23. The user's request (2026-12-23): a shop in the second room of floor 1 is useless, because there are no
coins yet; perhaps a fixed amount for each floor, or something better.

## What was measured

99 runs with real drops, Normal, Wanderer, all ordinary rooms of floors 1 to 3 cleared, full health:

| | Floor 1 | Floor 2 | Floor 3 |
|---|---|---|---|
| Coins on the whole floor (foes + pots) | 3.0 + 1.4 | 4.2 + 1.6 | 5.2 + 1.7 |
| Coins from foes in rooms nearer than the shop | 1.6 | 2.1 | 2.7 |
| Shops with no fight nearer than they are | 30% | 34% | 36% |
| Whole floor gives fewer than 10 coins | 91% | 87% | 77% |

A heart costs 3, bomb and key 5, an Omen 5 to 7, a relic 10, 15 or 22. **So the user is right, and it is not only the early shop: on floor 1
hardly anyone can ever buy a relic.** All three floors together give 17 coins on average, about one relic in a run.
A coin comes from every fourth foe, and there are only about 11 foes on floor 1.

## What other games do

- **Slay the Spire 2:** guides count on 10–20 gold from every normal fight and more from elites, so income can be planned
  ([allthings.how](https://allthings.how/slay-the-spire-2-gold-economy-every-way-to-stack-your-wallet/), [metabot.gg](https://metabot.gg/en/slay-the-spire-2/guides/gold-economy-and-shopping)).
- **The Binding of Isaac:** relics cost 15, a ware can be on sale at half price, and in the newest version the shop on floor 1 is never locked
  ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Shop)).
- **Enter the Gungeon:** rooms can pay something extra when cleared ([wiki](https://enterthegungeon.wiki.gg/wiki/Money)).

None of the pages I could read states a planned sum per floor. Hades' page couldn't be opened. So the amounts below come from our own prices and measurements.

## Approaches

| | Trade-off |
|---|---|
| **A. Every cleared room pays, a fixed sum per floor, and the Broker gives credit (recommended)** | Your idea, plus an answer for the shop in room 2. Every fight is worth something. More relics make runs easier, which must be measured |
| B. Only the fixed sum per floor | Simpler. In a shop in room 2 you still have too little and must walk back later |
| C. Coins at the start of each floor | Smallest change. Coins become a gift; fighting has nothing to do with it |
| D. Lower prices | With 1.6 coins, a relic would have to cost almost nothing |

## Step 1: rooms pay

- Each floor has a **purse**, shared evenly among its ordinary rooms without the start room; a leftover coin goes to the rooms cleared first. It is paid once, when the room is won.
- **The boss pays 4 coins,** so nobody arrives at the next floor empty-handed.

| | Floor 1 | Floor 2 | Floor 3 and deeper |
|---|---|---|---|
| Purse of the rooms | 10 | 10 | 16 |
| With today's drops, before the boss | about 14 | about 14 | about 21 |

Planned were 12, 14, 16 and 6 from the boss. Measured with the relics those coins buy, the Weaver fell 13% sooner, over the limit of 10%
under "Balance" below, so the amounts were lowered.

So one floor pays for one relic, or for several small things. Not for everything: choosing should stay interesting. Drops from foes and pots stay as they are.

- The coins are the hero's in the moment of the win. The flying coins, the sound and a small "+3" are only the picture, so nothing is lost on
  quitting and nothing is paid twice.
- **Gambler's Eye** doubles these coins too. Otherwise its higher prices would hit much harder than today.
- **The Tithe Warden** lives on coins: 3 coins stop one hit. Half a purse for the Warden, then their usual 50% on top. This number is the least certain and gets its own measurement.

## Step 2: the Broker's tab

Whoever can't pay may take **one** ware on credit:

- The price tag then shows "on the tab: 15" instead of "need more". The hero pays what they have; the rest is debt.
- **Every second coin the hero gets goes to the Broker** until the debt is paid, whatever it comes from. An odd coin is remembered, also in the save. While in debt there is no second credit, but whoever has the coins can still buy.
- The debt goes along to the next floor and into the saved run. The HUD shows it next to the coins.
- To take something by accident must be impossible: on credit the hero has to stand at the ware for one second, while a ring fills.
- **Not for the Tithe Warden:** their coins are their life.

With it, a shop in room 2 is a real choice: take the relic now and have little for the rest of the floor, or come back later.

## Step 3: one ware at half price

In every shop one ware costs half, chosen by the seed, rounded up. That gives a reason to look in, also with few coins.

**A ware that was bought stays sold on this floor.** Today heart, bomb, key and Omen are back on every visit, so the sale could be used without end.
The Tithe Warden, for whom a heart is worth 3 coins, earns one coin per visit already today: they pay 2. For the Warden the heart is never on sale and
costs 3. This is a change to a rule: a shop no longer has endless hearts.

**Later, if it is still too thin:** paying to change the wares; a gambling machine. Not now: the first needs new rules for the relic pool, which never repeats an item.

## Rules kept

- The same seed gives the same wares, sale and purse. Relics and layouts of today's seeds stay: the sale draws from a generator of its own.
- Prices stay 10 / 15 / 22, on Nightmare 20% more. "Pauper's Road" still has empty stalls, and there the purse is paid as well.
- `scripts/ui/HUD.cs` stays untouched; the debt is drawn by `HudSkin.cs`. Old saved runs load, with no debt.
- **A bug that goes first:** after "Continue" in a shop the prices are calculated before the relics are back, so Gambler's Eye's +50% is missing
  (read in the code, not yet reproduced).
- The score gives 150 points per relic, so runs with more relics score higher than older ones on the leaderboard. The server needs no change.

## How it is checked

- The same measurement after the change: on floor 1, at least 90% of runs can pay for a relic of 10 before the boss.
- A room pays exactly once: also after leaving, returning, saving and continuing. The sum per floor is right for floors with few and many rooms.
- Credit: partial payment, half of the income, next floor, save and load, no second credit, no accident when walking past.
- All eight heroes; Gambler's Eye, Tithe Purse, Gilded Edge, Pilgrim's Token, Coin-Eater Idol.
- **Balance:** boss fights with one relic more per floor, for all heroes. If they get more than 10% shorter, the purse gets smaller, not the boss bigger.
- The achievement "Hold 30 coins at once" gets easier. Without buying, 30 coins are reached about halfway through
  floor 2. It unlocks the Tithe Warden, so it goes up to 40 for those who don't have it yet.

**Commits:** the price bug, rooms and boss pay, sold wares, the tab, the sale. Independent of phase 6: the boss's 4 coins are paid at the blow.

A fresh reader has checked both designs against the code; the 13 findings are worked in.

**For the user:** play floors 1 to 3 twice. Do you buy something on every floor? Did you ever have to think about what to buy?
