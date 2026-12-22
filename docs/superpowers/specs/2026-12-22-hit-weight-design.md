# Hit weight: design of the first part (repairs, sound, hits and kills)

Status: waiting for the user's approval. Nothing is built yet. Checked against the code twice; the findings are worked in.
Background: `reports/Veilbound effects and game feel.md` (phases 0 to 2). The numbers are starting points, to be tuned by ear and eye.

## Why

Rare moments in the game are rewarded, common ones are not. Every hit sounds the same, shots end in silence, a bomb is an
orange square, and a burning enemy makes the whole game stutter. The user chose **"weight, then spectacle"**: first every
hit gets its weight, later the big moments go on top.

**Goal:** a player can tell a tick, a light, a medium and a heavy hit and a kill apart, by eye alone and by ear alone.

**Not in this part:** movement and new attack animations, own sounds for hero powers, music, room changes, boss blows, the
staged boss kill (phases 3 to 7). No change to damage, attack timing, reach or enemy behaviour. No warning for the Shooter
and no pause when enemies appear: those change the gameplay and need their own yes.

**It fails if** a boss warning gets harder to see or hear, if the same seed gives another run, if fights change length in
game time, or if the user finds it tiring after half an hour.

## Approaches

| | Trade-off |
|---|---|
| **A. Weight first, spectacle on top (chosen by the user)** | Fixes what happens every second; the show comes later but stands on it |
| B. Spectacle first | Looks good in a trailer; ordinary fights stay thin |
| C. Recorded sounds and drawn effects first | Better raw material; slower, and depends on finding fitting files |

Sounds are made in code first. Free recordings (CC0 only) replace a layer where the user says it sounds fake.

## The rule: every hit has a weight

| Weight | World pause (today) | Camera on ordinary enemies (today) | Pieces | Sound against a light hit |
|---|---|---|---|---|
| Tick | 0 (35 ms) | 0 (0.2 units) | 2 | -12 dB, at most 2 a second in all |
| Light | 0 (35 ms, or 65 from 6 damage up) | 0 (0.2) | 6 | 0 dB |
| Medium | 35 ms (35 or 65) | 1 unit (0.2, or 0.9 from 6 damage up) | 6 | +1 dB, more body |
| Heavy | 60 ms (65) | 3 units (0.9 alone, up to about 7.7 for a Rupture) | 10 | +3 dB, low layer |
| Kill, on top of the weight | +20 ms, blade only (0) | 0 | 14 | +2 dB, longer |
| Hero hurt | 80 ms (0) | 4 units (2.8) | 8 | +5 dB, the rest quieter |

A unit is a world pixel. "Today" is one hit on its own. Today's shakes add up, so a swing with Rupture reaches about 7.7
units and one with Icebreak 3.8; kicks don't add up, so these moments get a calmer camera and more pause, pieces and sound.

**Which hit gets which weight:**

| Source | Weight |
|---|---|
| Burn, poison | tick |
| Plain shots (also the Blood Ritual's), echoes, shards, familiars, relic effects, Grounding and its arc, each Toll coin | light |
| Blade swing; the Wanderer's Bright Star; the Mummer's Wisp | medium |
| Rupture, Icebreak, Reckoning, the charged fireball, bombs, Astral Burst, an enemy bullet turned back by the blade or the Mirror of Rebuke | heavy |
| Any of the hero's own attacks worth at least 1.5 times the hero's damage | heavy |
| Bursts that hit several foes: the fireball's fire, Caustic Flame, Ossuary Drum, Bellshatter, Ember Censer | light, whatever their damage |

- Powers and special sources state their weight; it is never guessed from a label.
- The 1.5 rule compares the hit after relics, but before the enemy's own guard or weakness, with the hero's damage **when
  the attack was made**. So a Sundered who changes form in mid-swing, or a buff that ends in mid-flight, changes nothing.
- **One pause per 200 ms, as long as its strongest hit.** A stronger hit inside that time lengthens the running pause to its
  own total. If the pause is already over, it adds only the difference (25 ms for a heavy hit after a
  medium one). This matters because Rupture, Icebreak and Reckoning land just after the swing that causes them.
- Hurt means that a hit got through. It pauses also when it kills, and ignores the 200 ms. A hit taken by a Ward or by the
  Tithe Warden's coins gets the same pause and kick with its own sound. Health paid for an item is not a hit.
- Parry, phase change, Veil Break and boss death keep today's freezes.
- **Bosses:** still no pause on ordinary hits. Only heavy hits kick, by 1 unit, and never while a warning runs. While the gold
  parry cue shows, a hit on that boss draws no pieces and no contact shape; its sound and number stay.
- A kick goes along the blow, fades within 100 ms and follows the Screen Shake setting; the strongest wins. It replaces the
  shake of hits, of Rupture and of being hurt. Bombs, Astral Burst, bosses and other events keep their shake.

**What this changes in play, stated openly:** against ordinary enemies most hits pause about 30 ms less than today, for
ranged heroes and for the Bladesmith and Vow-Keeper alike. Fights keep their length in game time, but run a little faster
on the clock, so there is slightly less real time to react. If play feels thinner or harder, light hits get 20 ms back.

## Step 1: repairs

1. **Hit weight.** `BaseEnemy.TakeHit(float damage, HitInfo hit)` becomes the real method; `HitInfo` holds weight,
   direction, element, source and whether to show a number. All game code moves to it. `TakeDamage(float, bool)` stays only
   for tests, as a light hit. `HitContext` gets the weight, `HeroAttack` the hero's damage at that moment.
2. **Ticks are ticks.** Burn and poison no longer pause, shake, flash, restart the "hurt" animation or play the hit sound.
3. **The status colour survives hits.** One place computes the resting colour (champion tint, then status); the flash
   returns to it, and a new flash ends the old one.
4. **Hit flash:** white only, no red.
5. **Damage numbers and effects** use a private random generator, so the number setting can't change enemy behaviour.
6. **Number kinds.** A number is told what it is (normal, heavy, burn, poison, named) instead of guessing from its colour.
   Heavy ones are bigger and pale for every hero. Named powers, burn, poison, Rupture and Rally keep their colours. **This changes
   one approved line of the hero design** ("damage numbers keep their colours"): the gold star number for 6 damage and more
   goes, because gold on a hit should mean "parry".
7. **Low health** means at most a third of maximum, at least 1, and never at full health. Today the Vow-Keeper and Tithe
   Warden start in the alarm state. The rule goes into `HudSkin.cs`; **`HUD.cs` needs one changed line to call it.** That
   file holds the user's uncommitted change (indentation only), so this happens only with the user's yes, as a commit of
   that one line. Without it, the repair waits for phase 5.

## Step 2: sound

**Voices.** 24 instead of 14, six of them free for cues only. When the rest is full, the least important and then oldest
sound stops; a new sound that is less important than all of them is dropped. Only a cue can stop a cue.

| Priority | Sounds |
|---|---|
| 1 Cue | boss warnings, gold cue, aim lock, a real parry, hurt, the Charger's warning, boss intro, phase change, Veil Break, boss death |
| 2 | kills, heavy hits, explosions, defeat, victory |
| 3 | light and medium hits, a broken Ward, the Tithe Warden's coin hit, wall impacts, pot and rock |
| 4 | hero attacks and dashes, relic and item sounds, bomb placed and fuse, room clear, next floor, unlocks |
| 5 | enemy shots and moves |
| 6 | pickups, doors, menus, "not possible", ticks |

The choice is plain logic in a class of its own (`VoicePool`). Today one recording serves several meanings: the parry
sound also plays for the Sermon Bell, Bellshatter and a broken Ward, the hit sound for webs and orbs, the hurt sound for a
menu refusal, the boss intro for the Gravecall Horn and the Goliath's landing, the explosion for the fireball, the dash for
enemies and bosses. Each of these gets its own sound type, so a relic can never take a cue's voice or lower the mix.

**Many hits at once.** Within 40 ms only one body sound (the strongest weight), one sound per material and one kill sound
play; variants count together. A bomb on eight foes is a few voices, not sixteen.

**Mixing.** New buses for hero, hits, enemies, interface and cues under SFX, and a bed bus under Music, so the player's
volume sliders are never overwritten. When a cue plays, the bed drops by 6 dB and hits and enemies by 4 dB within 30 ms
and return in 250 ms, in real time, so a pause doesn't stretch it. Hits and enemies have a limiter of their own, so a big
explosion never pushes a warning down. A last limiter on Master stops at -1 dB.

**Better building blocks.** The builder of the hero sounds becomes the common one (`SoundSynth`) and gains: pitch that
falls fast and then slowly, two-stage fading, soft clipping, ringing partials for metal and ice, and irregular crackle.
All noise comes from a private generator.

**Hits in three layers,** played as two voices:

| Voice | Recipes |
|---|---|
| Click and body, by weight | tick, light (80-120 ms), medium, heavy (160-250 ms) |
| Material, by enemy | flesh (Chaser, Shooter, Charger), slime, wings (Fly), stone (Turret, Goliath), shell (Weaver), metal (Sovereign) |

The hero's element is already heard in the attack sound. Kills add one of three falls: wet, heavy, brittle.

**Variants.** Four recordings of each hit, material, kill, hero attack and wall impact, never the same twice in a row.
Pitch varies by at most one semitone and volume by 1.5 dB. Cues have one recording and never vary. The hero attacks keep
every limit their tests measure, for all four variants.

**Silent events that get a sound:** shot hits a wall, Shooter fires, slime leaps and lands, Charger warns and hits a wall,
doors close and open, pot and rock break, bomb is placed and its fuse ticks, "not possible" (empty item, no key, no
money), next floor, defeat. The other old sounds keep their recipe for now.

**Start-up:** at most 300 ms longer on this PC. If it is more, the sounds are written to files once.

**Free recordings.** After listening, the user names what sounds fake. I then propose files by name, source and size,
download them after a yes, and keep them in `assets/audio/cc0/` with a list of author, link and licence. Only CC0.

## Step 3: hits, kills and impact

**One director.** `HitEffects` (a node in the game scene) listens to `GameEvents` and draws and kicks by the table.
Three events are new: `HitLanded` (enemy, hit, damage, killed), raised for every hit including ticks and bombs;
`ShotEnded` (place, direction, element, on a wall or not); `BombExploded` (place, radius). `ObstacleDestroyed` also says
which obstacle it was. `BaseEnemy` keeps only its own flash, squash and animation.

**One layer for pieces.** `SparkLayer` keeps all short pieces as plain data and draws them in one go, instead of a node
for each effect. At most 200 pieces, half on Low graphics; the oldest go first. The eight heroes' `ElementBurst` stays as
approved. At most 6 full bursts at a time; more victims get 2 pieces each. Damage numbers are reused, 24 at most. Pieces
and numbers stop with the game in the pause menu.

| Moment | What is seen |
|---|---|
| Hit | today's element pieces, plus a white contact shape for 2 frames: round for shots, a thin streak for blades, a fork for lightning. Plain pieces are pale, no longer red and gold |
| Victim (not bosses) | its animation stops for 50 ms (light), 70 (medium) or 100 (heavy) while the picture jumps along the blow by 4, then 2, then 0 units. Its body and its attack go on |
| Shot ends on a wall | 4 pieces of its element fly back off the wall. At full range it fades with 2 |
| Pot, rock | 8 clay or 10 stone pieces and a few dark crumbs |
| Kill | the body slides up to 10 units along the blow. Slime bursts, Fly scatters, the others fall and dissolve as today. Drops appear where the enemy died, as now |
| Bomb | round blast instead of the square: a white disc for 2 frames as wide as the area that hurts the hero (82), a ring that ends at the blast radius (110), where it touches an enemy's body, then smoke and a dark scorch mark |
| Bullet returned by the blade | pale star and a 3-unit kick |
| Hero hurt | 8 pale pieces around the hero; the source is not known, so the kick is always downward |

**Rules for the victim's hold.** Holds never add up: only a stronger hit lengthens one. The jump uses an offset of its own
and always returns to rest. Death ends the hold at once. An enemy that is winding up an attack (the Charger's shudder)
gets flash and pieces, but no hold and no jump, so its warning stays clear.

**Remains on the floor** (scorch, crumbs) are dark, lie under everything, number at most 24, fade after 12 s and vanish
when the room changes. Low graphics has none.

**Limits.** Never gold, violet, red or pink. Bright pieces lie under enemy bullets (z 10) and warnings (z 14 and up) and
are gone within 0.3 s. The Screen Flashes setting also covers the white disc and the contact shape. No new full-screen
effect, no zoom, at most 40 more draw calls.

## How it is checked

Tests come first for each item. New suites: `test_hit_weight`, `test_sound_voices`, `test_hit_effects`. The tests are
GDScript, so C# gets small test doors: `DebugTakeHit` with a weight, a `SoundLab` around the voice logic, and event counts.

- A burning foe never slows time, and its colour survives ten hits. Damage-number setting on or off: same enemy draws.
- Each hero's plain attack and power get the weight in the table, also with damage relics and for a swing before a dash.
- A swing through five foes pauses once. The Bladesmith's 3rd hit, Icebreak and Reckoning pause about 60 ms. A swing whose
  second foe dies pauses 55 ms. A heavy hit 100 ms after a medium one adds about 25 ms. A plain shot doesn't pause. A boss hit never does.
- A warning survives 50 hits and keeps its level during a bomb on eight foes. The Sermon Bell lowers nothing.
- No variant plays twice in a row; all recordings differ.
- Playing 1000 sounds and effects leaves Godot's shared generator untouched.
- The gold cue stays uncovered while the boss is hit. The Charger's shudder survives a heavy hit. A held enemy that dies
  plays its death to the end.
- 200 pieces are never exceeded; everything bright is gone within 0.3 s; nothing remains after a room change.
- The bomb hurts an enemy whose body edge is just inside 110 and not one just outside.

Old tests that change on purpose: `enemy_flash_follows_the_setting` (white, not red), `normal_enemy_hit_still_freezes` (a
medium hit freezes, a light one doesn't), and the way `test_boss_juice` counts damage numbers (only visible ones).

Then the full run with `-Heavy` and `-Cloud`, and the boss matrix with median fight times within 5%. Bosses never paused on
hits, so the matrix can't show the change in ordinary rooms. For that, the wave of eight enemies runs before and after for a
ranged and a blade hero: game time within 5%, and real time and damage taken are reported.

**By eye and ear:** a capture script (same seed and inputs) saves pictures before and after, in colour and in grey. A
sound page plays every sound old and new. Frame time is measured before and after in a full room, at most 1 ms more on
average. No old PC is tested: the user said not to worry about it. The Low graphics setting stays the safety net.

## Order

Step 1, 2 and 3 are finished, tested and committed one after the other, one commit per change. After step 2 the user can
listen, after step 3 comes **a long play session by the user**. The next phases start only when that feels clearly better.
