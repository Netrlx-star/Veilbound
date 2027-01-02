---
title: Decisions (ADR)
tags:
  - decisions
---

# Decisions

One entry per trade-off that is not obvious, newest last: context, decision, rejected. Add an entry when something is
chosen **or rejected**. "None recorded" means that nobody wrote an alternative down.

## Foundations

**Cloud first, SQLite as fallback and queue** (2026-12-14, `c6a27a3`)
- Scores are shared, but the game must work without the server: the Worker with D1 is the main store; SQLite mirrors runs, allows offline sign-in and queues unsent runs.

**Stay on the Compatibility renderer** (2026-12-18, `171740e`)
- It has the 2D lighting the game needs and runs on old school PCs. Price: no HDR 2D, no particle trails. Rejected: Forward+ and Mobile. They need Vulkan or Direct3D 12, and a weak PC can silently fall back and look different.

**1280×720 base, only the world art is scaled** (2026-12-18, `171740e`)
- Decision: one art pixel is two world units; UI and gameplay numbers stay. Other screen shapes get black bars.
- Rejected: a 640×360 base (doubles the UI), 1:1 art (uneven on 1080p), the `expand` aspect (shows the void around rooms).

**Licensed art is optional and has a drawn fallback** (2026-12-18, `f38318a`)
- The CraftPix licence allows use in the game but not sharing the files, and the repo would share them. So packs sit in the ignored `assets/licensed/`; a missing file means art drawn in code.
- Rejected: committing the packs. A set that may be committed was only the backup plan.

**Content is C# catalogs, not `.tres`** (2026-12-19, `f8ac851`)
- Decision: typed tables with permanent ids, checked by the compiler and `ContentValidator`.
- Rejected: Godot resources. A renamed `[Export]` silently drops values, and edits can corrupt uids.

## Combat, runs and progress

**One hit pipeline** (2026-12-19, `c61b005`)
- Many relics and 4 of 5 synergies did little or nothing for the Bladesmith. So every hit goes through `CombatPipeline.HitEnemy`; blades use projectile relics through the Blade Echo.
- Rejected: separate damage paths with each effect checked by hand.

**Effects chain at most two deep** (2026-12-19, `c61b005`; powers 2026-12-22, `9116f93`)
- Decision: every hit has a proc coefficient and a depth. Hero powers use 0; a kill still counts as a kill.

**Named random streams** (2026-12-19, `c61b005`): each system has its own (FNV-1a of seed and name), saved with the run.
- Rejected: `string.GetHashCode`, because .NET changes it for every process.

**Cloud progress merges by union and maximum** (2026-12-20, `034f8b2`)
- Decision: sets are joined and counters keep the larger value; Soul Ash is two growing totals (earned, spent).
- Rejected: syncing the balance. Known price: counts made on two devices are not added together.

**Soul Ash buys options, never strength** (2026-12-20, `0310e2b`)
- Because of the ranked leaderboard it buys starting kits, skins and control over the item pool. The Daily Rite ignores kits and sealed items.
- Rejected: permanent stat upgrades.

**A shop costs a key, but only at a dead end** (2026-12-22, `3efc690`)
- Decision: one key opens a shop for good; a shop with more than one neighbouring room is never locked.
- Rejected: locking every shop. On 101 of 1,200 floors a hero without a key could not have reached the boss.

**One generator per room** (2026-12-22, `bd44f42`)
- The same seed gave different rooms, because rooms used the global generator that effects also use. So a fresh generator from seed, floor and cell for each room, so the walking order doesn't matter either.
- Rejected: one saved stream for all rooms, because the order of the visits would change them. A trinket or curse still appears once a run, so one that was already found is replaced.

**Tab opens the stats, `M` the map** (2026-12-22, `051f392`): the map has its own key that can be changed.

## Bosses

**One service slows time** (2026-12-20, `d794fdd`): `TimeScaleService` runs at the slowest. Rejected: each effect setting it itself.

**Fights are seeded and ignore where the player stands** (2026-12-20, `d794fdd`, `dabfee7`)
- Everyone should meet the same fight in the Daily Rite: fresh streams per fight and a shuffle bag; a move out of range is skipped without using a random number.

**Attacks are data on the physics tick** (2026-12-20, `dabfee7`)
- Decision: a `BossDef` holds steps (warning, damage, recovery), played by one `AttackRunner`.
- Rejected: async/await with timers. It follows the wall clock and is not repeatable.

**Fairness is checked by code** (2026-12-20, `dabfee7`)
- Tuning easily makes an attack unfair, so `BossAudit` steps through each at every tier, with this project's own limits.

**Animation in code, rigid parts** (2026-12-20, `e3340ff`)
- No animator, and bent pixel art looks bad: springs, ropes and two-bone IK move rigid sprites, never the time of damage.
- Rejected: Skeleton2D with its experimental 2D IK.

**Pooled bullet nodes** (2026-12-20, `dabfee7`)
- At most about 120 at once, so normal nodes from a pool per fight. Rejected: a MultiMesh, unless profiling shows a need.

**A guard instead of much more health** (2026-12-22, `44b8543`; `abbee26`)
- Context: the Bladesmith killed the Goliath in about 9 s.
- Decision: damage above a steady rate is weakened, never below 40%. The rate follows the floor, not the difficulty.
- Rejected: only more health (the Wanderer's fights would drag); a rate that grows with difficulty (it gave Hard's extra health back).

**Bots measure the balance, and the bot is doubted first** (2026-12-22, `44b8543`, `3400bc7`)
- Decision: trace every hit before changing a boss; the Weaver looked too hard only because the bot ignored her flies.
- Rejected: making the Weaver easier; forcing the Bladesmith to the planned time without a playtest.

## Hero elements (2026-12-22)

**Effects and sounds are made in code** (`9116f93`)
- One element entry per hero, drawn and synthesised. Gold, violet, red and pink stay reserved for warnings.
- Rejected: effect packs (eight matching ones are hard to find), and only recolouring the old effects.

**Powers keep fight times** (`52ccdc4`): within 15% on Normal; only the Stormcantor, the slowest, became 14–27% faster on purpose.

**Weight first, then spectacle; free recordings allowed** (user, 2026-12-22)
- Every hit gets a weight first, big moments follow. Sounds start in code; CC0 recordings may replace what sounds fake.

**Whoever deals a hit states its weight; light hits don't pause** (`74730b4`, `68d78e3`)
- The weight decides pause, kick, pieces and sound: one pause per 200 ms, as long as its strongest hit. All short pieces are data in one layer: 208 draw calls, not 330.
- Rejected: guessing from damage; a node per effect. If fights feel weaker in play, light hits get a 20 ms pause back.

**A power's sign is announced, never decided, by the game** (`11d6b7c`): powers raise `PowerStruck`; `PowerSigns` allows one full sign per 0.5 s. Rejected: a full sign for every hit (four Ruptures in one swing hide the fight) and rising tones (they mean "warning").
**Movement is only in the picture** (`946a4c2`, `1f112b3`): `BodyMotion` leans, hovers and recoils the art; bodies, hit areas, shot times and random draws stay. Rejected: moving the bodies (unfair hits, other runs from the same seed).
**The music looks at the game instead of being told** (`72492aa`): `MusicDirector` reads room, boss and hero every frame, so no mood can hang. Rejected: `AudioStreamSynchronized` (its volumes jump and click in 4.7.2) and a mixer of our own (ten players start in step).
**The edge of danger is black and reads no screen** (`5b2d2e2`). Rejected: red (enemies) and grey (lighter than dark rooms).
**Every floor pays a fixed purse, however many rooms it has** (`5af46dc`): 10, 10 and 16 coins from its rooms, 4 from the boss. Rejected: coins by luck (some floors stay empty), lower prices, and 12/14/16 with 6 (the Weaver fell 13% sooner, limit 10%).
**One ware on the tab, only by standing on it** (`0486200`): every second coin pays it back. Rejected: buying on credit in passing.
**A boss's kill is a show, the victory counts at the blow** (`c0dbeac`): coins, cleared room and relic are saved before it. The hero can't be hurt meanwhile. Rejected: saving after the show (quitting would lose the reward).
**The item banner stays at least 0.6 s and never takes the key** (`790f75f`): or a held W would close it unseen, or stop the hero.
**Effects are prepared at launch, keys wait for it** (`a0d3e91`). Rejected: quietly in the menu (it stutters, a quick player still freezes).
**One full flash per foe in 0.35 s** (`654a982`): faster hits only shimmer. Rejected: fewer hits, or a dimmer flash for everyone.
**A parry hint instead of a parry button for all heroes** (`bcc8569`, user): the button would need every boss balanced again.
**Any win opens the Trials** (`3903c55`, user). Rejected: a win on Hard, because few players would ever see them.
**Mouse, arrows and F all aim by default** (`9c0f96b`, `7e38587`, user): the one pressed last wins; old settings moved once. Rejected: mouse only.
**The mouse is no input action** (`7e38587`): an action also sees menu clicks. `MouseAim` counts only presses made in play. Hero numbers stay.
**Drawn rooms and planned groups are dealt apart** (`22dd12a`): 6 layouts and 6 groups a floor give 108 different fights. Rejected:
  rooms made by rules (nobody remembers one) and stones and foes drawn together (only 18 fights).
**A run keeps the dungeon version it began with** (`e23619d`): an old Daily Rite is on no board. Rejected: throwing old saves away.
**In a showcase station the hero stands up again** (`00948be`): caught at the killing blow, so the fight goes on. Rejected: a restart after each death.
**The Play Log is off by default, local, with a letter for the player** (`66f0b59`). Rejected: sending runs to the server (consent, privacy).
**On Normal a hit costs something, also for a sword** (user, 2026-12-26; `c4de25d`): struck Chasers stand, Slimes give 40%, Rally needs three swings
  or two shots. Shooters shoot every 2.1 s instead of 1.8 to pay the others back. Rejected: weaker relics (the bots win without any).
**Every finished run is stored on this PC, guests too** (user, 2026-12-26; `0424075`): nothing is sent; the delete button comes with the list of runs.
**On Hard what a foe announces costs a whole heart from floor 1** (`5d0aab2`), and a whole heart takes six coins. Rejected after measuring: two Wards for
  such a hit (the Vow-Keeper's bot won 4 of 24; with one Ward 11, before release 4 all 24).
**Foes keep a hand on the stone instead of finding paths** (`22dd12a`). Rejected: a navigation mesh for six kinds of foes in open rooms.
**Damage relics give a share, not a number** (user, 2026-12-27; `98ceca0`): a fixed +1.5 was worth most to weak shots. Price: the Wanderer's last boss takes 70 s instead of 52. Rejected after 72 runs each: milder shares, 10% more damage of the hero's own (wins stayed the same).
**Two items of one role, take one** (user; `9e7acde`). Rejected: one attack item and one other, because whoever wants damage would then get it every time (simulated value 2.86 against 1.81).
**The Grave Guard's arc is 40 degrees each way, not 50** (`05efee3`): with 50 a step to the side was too short. **It replaces a Chaser**, so rooms don't fill up.
**An echo or a folded shot is no attack** (`0a98534`, `64f3b1c`): no Rally, power or relic, or they would feed themselves.
**Three burdens, none raises foe health** (user, 2026-12-28; `91783ae`): not ranked, Heavy Blows only on Normal. Rejected after measuring: more champions and faster shots (no win fewer).
**Lean Altar still draws the relics and marks them taken** (`91783ae`): or every later item of the seed would change.
**Thin Blood stays at three shots although the Wanderer misses the aim by 1%**: a fourth would hit the Pyre Acolyte hardest, who wins least with all three.
**A run left before its first won room is not stored** (`986fa9b`): a mistaken start is no loss, and leaving later can't save a row of wins.
**A Path is a rule asked for at a few places, not a ninth hero** (user, 2026-12-29; `a4d9f1d`): the Daily picks by the number of heroes and the server refuses unknown ones. Not ranked.
**Anvil taps for 0.8x and cuts for 2.25x, not 0.7x and 2x** (`6ae263b`): bots took 14% longer for bosses; now 10%, the Weaver 25%, because the normal blade returns her needles. Rejected: moving the 15% limit.
**Left Behind stays at 30%** (`0a44d07`): bosses die 15 to 22% sooner, but measured with 0% the copies make up 7 to 11% of it, the slower dash the rest.
**Guest rooms are a room type of their own, which the plan doesn't count** (user, 2026-12-30; `9c5da24`): fights, coins and distances stay. Rejected: an ordinary room less, or events in the middle of fights.
**The dark way pays before the boss, with a relic that raises no attack** (`066c0ad`): boss 3 ends most runs. Measured: the last boss falls at most 5% sooner, limit 10%. Rejected: two relics to choose from at the next boss.
**A taken relic is never undone one by one** (`1ca04f7`): the hero is cleared and built again by the code that loads a run. Rejected: an undo per relic.
**The boss's relic is dealt with the floor, not at its death** (`1b97b53`): or a look at the Swap Altar would change it. **The Bell pays bombs and keys when a young profile has no Omens.**
**A run is known by its `PlayedAt`, not by a new id** (`4a8dd8f`): the time was stored on both sides already, so neither database needs a migration. Rejected: a run id with a unique index.
**The volume of a playing sound changes under the lock of the sound thread** (`e494adc`): the game waits for the end of a mix, at most 0.5 ms when measured with the tests' silent driver; plugging in headphones can take longer. Rejected: waiting for Godot (issue 124217, still open in 4.8), the lock once in every frame as other projects do (a wait also when nothing changes), a bus for each of the 15 players (all of them would be mixed all the time).
**A run is won at the blow, but counted when it ends** (user, 2026-12-31; `c3d4504`): no win is lost by going deeper, and one run stays one row. **A face is a `BossDef` of its own under the known boss's records** (`0b52ce0`): the audit checks it, known fights and marks stay. **The Goliath's stones may be broken by the hero and never hurt** (`14e7056`): cover is a choice, not a trap. Rejected: other health or damage for a face.
**A single boss fight is a run that leaves nothing behind, not a scene of its own** (user, 2027-01-02; `8429152`): one flag stops saving and counting at the door of each writer, and fights are the same as in a run. It stays set until the menu is built. Rejected: its own scene, a practice mode with settings, ash or ranks for it. **Best time and fewest hits are kept apart and never leave the PC** (`a08855b`): a clean slow win counts too.
