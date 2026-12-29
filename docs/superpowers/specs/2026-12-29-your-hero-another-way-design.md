# Release 7: your hero, another way

From the report `reports/Veilbound depth and challenge.md`, chapter 4, checked against the code on 29 December 2026. **Approved by the user on 29 December 2026.**
No seed changes, the dungeon stays version 3. The server isn't touched.

## Why
Seven of the eight heroes ask the same of you: hold the button and walk; their powers go off by themselves. A **Path** is a second way to play a hero that asks for a decision.
Three heroes get one. It must be different, not stronger, and the normal hero must not change at all.

**Not in this release:** Paths for the other five heroes, a ninth hero, ranked runs with a Path.

## 1. The frame
- **Choosing:** Reliquary, tab VESTMENTS, a row "PATH" under the hero's vestments: Normal or the Path. The choice is kept per hero on this PC, like a vestment, and never synced.
- **On the menu altar** the hero's title gets the Path's name ("THE BLADESMITH · ANVIL"), and the weapon and special lines tell the Path's rule.
- **Opens** with the first win of that hero, on any difficulty. Until then the row shows the name and "Win once with this hero".
- **Never** in the Daily Rite, Trials and show stations: they use the normal hero. Vestments and burdens can be combined with a Path.
- **Not ranked** ("Run with a Path, not ranked."). It counts for achievements and the hero's marks.
- A saved run remembers its Path; an old save has none and loads the normal hero. The Chronicle and "YOUR RUN" show the Path (database version 6, one more column that may be empty; older runs stay as they are).
- Each Path has its own sign and sound, made in code and prepared at launch. No gold, violet, red or pink, those belong to warnings.

## 2. Bladesmith: Anvil
**The tap opens the wound, the hold tears it open.**

| | Rule |
|---|---|
| Tap | a slash for 0.8x that leaves a Bleed. It returns no shots and parries nothing, but still cuts silk and bursts fragile orbs |
| Hold and let go | a 180 degree cut for 2.25x. A bleeding foe ruptures at once (12). It leaves no Bleed itself. **Only this cut returns shots and parries** |
| Charge time | twice the attack delay: 0.6 s at the start, shorter with attack speed, never under 0.3 s |
| While holding | you walk at 75%. The charge can be kept as long as you like, and a dash keeps it |
| Let go too early | it is a tap |
| Rally | a tap counts as one swing, the cut as two |

**Changed from the report.** There the cut did 3x and ruptured every bleeding foe. Worked out, holding alone would then deal 48 damage a second where the normal Bladesmith deals 35:
38% more, and the button is simply held again. Now, on one foe:

| Damage per second | start | double damage | double attack speed |
|---|---|---|---|
| normal Bladesmith | 35 | 57 | 70 |
| **Anvil, tap then hold** | **41** | **66** | **67** |
| Anvil, only taps | 31 | 48 | 61 |
| Anvil, only holding | 23 | 45 | 42 |

These are sums, not measurements: every blow hits and the finger needs 0.05 to 0.08 s. The report's bonus for a perfect release is left out: the rhythm is the skill already.

**Measured while building** (bot, 24 whole runs each, greedy with relics). With the first numbers, tap 0.7x and cut 2x, the bosses took 14% longer than with the normal Bladesmith and the Weaver 29%.
With 0.8x and 2.25x it is 10% in all: Goliath 3%, Sovereign 5%, the Weaver 25%, because the normal blade sends her needles back all the time without being asked and the bot never aims its cut at them.
Rooms on floor 1 take 4% longer. Only holding takes 31% longer at the bosses than the normal Bladesmith.

## 3. Wanderer: Hanging Stars (Space)
**You decide when they come home, and from where.**

- A shot flies 60% of its range (180 px at the start), stops and hangs for up to 2.5 s. At most 6 shots hang; all tears of one volley count as one shot.
- Stop attacking for 0.25 s and all of them fly back to where you are. 0.6x on the way out, 0.6x on the way back.
- On each way a tear hurts one foe and flies on; the Bright Star hurts two. With a piercing relic it hurts everyone in its path.
- **A star that hangs too long, or a seventh shot, makes the oldest go out without coming back.** So holding the button all the time loses half the damage.
- At a wall or a stone it hangs in front of it. On the way back nothing stops it.
- A hanging star hurts nobody and stops no shots.

Damage per second on one foe: normal 12, letting go in time 13, only holding 7.

**Relics:** effects at the end of the range (Gravebloom, Comet Pyre) go off where the star stops, once. Returning Sickle: the oldest star comes back instead of going out.
Folded Veil and bounces work on the way out. An echo of the Second Hand is a plain tear.

## 4. Sundered: Left Behind (Time)
**Where you leave from matters as much as where you go.**

- When you change form, the old form stays where you left it for 3 s and repeats your next 3 attacks in its own way: the body slashes, the soul throws a tear, each at the foe nearest to it, for **30%** of that form's damage.
- There is only one at a time. Foes ignore it, and it stops no shots.
- It sets off no relic, no mark, no power and no Rally, like an echo of the Second Hand.
- **The price:** the dash needs 1.5 s instead of 1.2 s.

**Changed from the report** (40%, no price): it was only a bonus, up to a third more attack damage for whoever dashes all the time. With 30% and the slower dash I expect about 12% more at most, marks included.

**Measured** (24 runs, a bot that dashes whenever it can): boss times 31/38/55 s against 40/44/71 s of the normal Sundered. With copies of 0% they are 35/41/60 s, so the copies shorten fights by 7 to 11%, as expected;
the rest is the slower dash, which leaves the bot more time to strike. The number stays.

## 5. How it is built
Considered:
1. **Paths as rules of their own, asked at the few places where they matter** (chosen). A small catalog `HeroPaths.cs` like the burdens; the run holds the Path's id. The normal hero's code runs unchanged when there is none.
2. A Path as a ninth, tenth and eleventh hero. Easy to choose, but the Daily picks its hero by the number of heroes and the server refuses heroes it doesn't know.
3. A Path as a vestment. Least work, but then nobody could combine the two, and vestments only give items.

Order: the frame with Anvil, then Hanging Stars, then Left Behind, each committed on its own. Files: new `HeroPaths.cs`; `PlayerController.cs`, `SwordSlashArc.cs`, `Projectile.cs`, `ProjectileBehaviours.cs`, `RallyCount.cs`,
`GameManager.cs`, `SaveManager.cs`, `RunRecord.cs`, `RunHistory.cs`, `ProgressionStore.cs`, `ReliquaryModal.cs`, `MainMenu.cs`, `HUD.cs`, `Game.cs`.

## 6. Tests and limits
- All eight normal heroes attack exactly as before: same damage, number of shots and timing for the same input.
- Old saves and an old database load; a run with a Path survives save and continue; Daily, Trials and stations never have one.
- Each rule above has a check, and each check is seen failing once.
- Nothing on Normal needs the dash with Anvil, although taps return no shots. Bots play the bosses with it.
- Flashes stay under the limit with 6 volleys hanging, and frame times stay as they are.
  **Measured** (RX 6800, nine relics, eight foes, two rounds): flashes at most 45% of the limit. Average frame 1.84 ms with Hanging Stars against 1.54, Left Behind 1.65 against 1.52, Anvil 0.77 against 1.34; the slowest single frame 20 to 27 ms with Stars and Anvil against 12 to 16.
- **Bots, 24 runs each:** Anvil's boss times within 15% of the normal Bladesmith, rooms on floor 1 at most 10% faster. If not, the numbers above are changed, not the rule.
  For the other two the bots only check that nothing is far too strong or weak: they can't judge where you stand.
- **Stop rules, the user's:** a Path goes out again if it isn't fun after three runs, and Anvil if you still just hold the button.
