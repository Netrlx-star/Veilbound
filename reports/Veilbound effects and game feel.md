# Give every Veilbound hit its weight

**Veilbound's effects are already good on rare moments and weak on common ones.** Parries, boss warnings, phase changes and boss deaths are seen, heard and felt. Shots that hit a wall, footsteps, enemy attacks, doors and hero powers are silent or nearly invisible, and those happen far more often. The studied games do the opposite: they give every common event a small, clear answer and make each stronger event a bit bigger than the last. So the best way forward is not "more effects everywhere". It is a fixed **ladder of weights**, from a poison tick to a boss kill, where each step has its own sound, picture, pose and pause. Sound comes first, because it is the weakest part today and costs the graphics card nothing. I recommend building this in code, as the hero elements were, and then spending the "overkill" on a few earned moments: the hero powers, the last kill in a room, phase breaks and boss kills.

*Proposal of 2026-12-22. Nothing here is approved or built. The state of the game was read from the code at `ced17f9`. Nobody ran, heard or measured the game for this report.*

**The seven main findings**

1. **Sound is the biggest gap.** All ordinary hits share two sounds, all ordinary enemy deaths share one, and one 8-second drone plays from the menu to the final boss.
2. **Three bugs harm the feel today.** Burn and poison ticks replay the whole hit reaction, a hit wipes the status colour, and "crit" only means "6 damage or more", so two heroes "crit" with every plain hit on ordinary foes.
3. **Copy the proportions of fighting games, not their lengths.** They pause for 9 to 14 frames per hit. Hades, which is closer to this game, holds for only 10 to 50 ms.
4. **Make success loud and button presses quiet.** This is the best-supported result from controlled studies.
5. **Pause the picture, not the world, for ordinary hits.** The struck enemy can freeze and shake for 50 ms while bullets keep moving. That protects dodging and attack timing.
6. **The sprite sheets already hold unused attacks for most heroes.** Better timing and a second swing need no new art.
7. **The graphics budget is tight on old PCs.** The colour grade already copies the whole screen every frame. A second full-screen effect would roughly double that cost.

**How to read the evidence.** Each outside claim has a label:

| Label | Meaning |
|---|---|
| **[Dev]** | A developer said or wrote it |
| **[Code]** | A value read in published or extracted game code |
| **[Fan]** | Players measured or observed it |
| **[Study]** | A research paper |
| **[Mine]** | My inference or proposal; needs testing by eye and ear |

All budget numbers in the plan are **[Mine]** unless a source stands next to them.

## The studied games agree on five rules

### 1. The pause grows with the weight of the hit

"Hit-stop" is a very short pause at the moment of impact. In fighting games, one fan's 2010 overview gives about 9, 11 and 13 frames for light, medium and heavy hits (150, 183 and 217 ms), and about 14 frames for every hit in Street Fighter II ([Sonic Hurricane](https://sonichurricane.com/?p=1043)) **[Fan]**. Action games with many enemies stay far below that:

- **Hades** slows the game to 10% speed and holds it for 10 to 50 ms on basic sword and spear attacks. The slowdown starts 20 to 60 ms *after* contact, so the spark and the reaction are visible first. A kill or critical hit adds 40 ms, and a new pause is skipped while another is active ([WeaponData](https://github.com/zhang-wen-guang/Hades/blob/main/WeaponData.lua), [CombatPresentation](https://github.com/zhang-wen-guang/Hades/blob/main/CombatPresentation.lua)) **[Code, from an unofficial upload; read the values, never copy the code]**.
- **Nuclear Throne** pauses 10 to 20 ms on every hit ([Rock Paper Shotgun](https://www.rockpapershotgun.com/interview-jan-willem-nijman-on-nuclear-thrones-feel)) **[Dev]**.
- **Genshin Impact** uses the pause as character identity. The heavy sword of Diluc freezes for [0.09 to 0.12 s](https://github.com/genshinsim/gcsim/blob/main/internal/characters/diluc/attack.go), the quick spear of Hu Tao for [0.01 to 0.04 s](https://github.com/genshinsim/gcsim/blob/main/internal/characters/hutao/attack.go) **[Fan data]**. Diluc's multi-hit ultimate freezes [only once](https://github.com/genshinsim/gcsim/blob/main/internal/characters/diluc/burst.go).

More opponents mean shorter pauses. Sakurai, director of Smash Bros., keeps them shorter than he would like, because a third player gets a free strike while two others are frozen. He also calls them less suited to games with crowds ([Famitsu column, fan translation](https://sourcegaming.info/2015/11/11/thoughts-on-hitstop-sakurais-famitsu-column-vol-490-1/)) **[Dev]**.

### 2. The frozen moment is animated

In the same column, Sakurai describes what happens inside the pause. The victim shakes, strongly at first and then less. The flinch pose blends in over 4 frames. The area that can be hit does not move with the shake **[Dev]**. In Hades, the target shakes for 0.15 s, while most camera shake lines for player weapons are switched off **[Code]**. Shake in a meaningful direction also tells more than random shake ([survey of game-feel research](https://ar5iv.arxiv.org/html/2011.09201)) **[Study]**.

### 3. Strong poses beat smooth motion

Dead Cells times its attacks with as few frames as possible. In-between frames are added before or after the key poses, never between them, and effects supply the sense of movement ([Vasseur](https://www.gamedeveloper.com/production/art-design-deep-dive-using-a-3d-pipeline-for-2d-animation-in-i-dead-cells-i-)) **[Dev]**. Crawl, made by a one-person art team, covers the biggest jump with one smear, a stretched frame that suggests speed ([Cumming](https://www.gamedeveloper.com/design/game-design-deep-dive-creating-the-striking-pixel-art-of-i-crawl-i-)) **[Dev]**. This is good news for a team without an animator.

### 4. Good hit sounds have a few short layers, and warnings win

- **Layers.** The Bourne Conspiracy began with ten or more tracks per punch and ended with four or five, each with random variants ([Gates](https://designingsound.org/2011/04/22/rodney-gates-special-creating-hand-to-hand-combat-audio-for-robert-ludlums-the-bourne-conspiracy/)) **[Dev]**. Mortal Kombat 1 puts a character layer on top of a shared impact ([NetherRealm audio team](https://www.asoundeffect.com/mortal-kombat-1-game-audio/)) **[Dev]**.
- **Material.** Nuclear Throne mixes the material that was hit with the character's own hit sound **[Dev]**.
- **Repetition.** One sound designer uses about ten near-identical variants for very frequent sounds such as sword swings. He warns that an odd variant stands out more ([Jacobsen](https://www.asoundeffect.com/game-audio-immersion/)) **[Dev]**.
- **Priority.** Saros, a bullet-heavy action game, groups about ten bullets into one sound and sorts enemies into clear, quiet and nearly silent. Its mixers also learned that muting too much sounded empty or broken ([Saros audio team](https://www.asoundeffect.com/saros-game-audio/)) **[Dev]**.

### 5. Success deserves the reward

In an online experiment with 1,699 players, effects tied to success raised the players' feeling of skill, of having an effect, and their curiosity. In one comparison (678 people), loud effects that also fired on a miss lowered the feeling of skill ([Kao et al. 2024](https://publikationen.bibliothek.kit.edu/1000171104/152952099)) **[Study]**. An earlier study with 3,018 players found that both no effects and extreme effects led to less play time and worse performance than medium and high ([Kao 2020](https://doi.org/10.1016/j.entcom.2020.100359), abstract only) **[Study]**. So "overkill" should mean *complete*, not *as loud as possible everywhere*.

Gacha games follow the same idea for defence. The team of Zenless Zone Zero says its Chain Attacks reuse the slow motion of the perfect dodge, and that assists were added to reward defence too ([Ridu Creator Notes](https://www.hoyolab.com/article/27972591)) **[Dev]**. Its producer also wants subtler effects, so that players can see the movement ([Pocket Tactics](https://www.pockettactics.com/zenless-zone-zero/interview-2)) **[Dev]**.

## Veilbound rewards rare moments and leaves common ones empty

### Event by event

| Event | Veilbound today | What studied games do | What is missing |
|---|---|---|---|
| **Attack** | Own element and sound per hero; always the same swing; no recoil or muzzle flash; the melee lunge has no effect | Demo by Bénard, a Dead Cells designer: a [0.12 s muzzle flash](https://raw.githubusercontent.com/deepnight/gamefeel/master/src/game/Fx.hx), a [3 px camera bump and a 1–3 px push back](https://raw.githubusercontent.com/deepnight/gamefeel/master/src/game/en/Hero.hx) [Code] | Body: recoil, a second swing |
| **Hit on enemy** | Pause of 35 or 65 ms, squash, sparks, number; 2 sounds for everything | Hades: 10–50 ms, target shakes, sound chosen by material [Code] | Weight per attack, victim shake, layered sound |
| **Burn or poison tick** | The full hit: pause, shake, sound, sparks | Hades lets each effect opt out of flash, shake and slowdown [Code] | A quiet tick |
| **Shot ends** | Plain shots vanish in silence; fireball, Comet Pyre and Gravebloom burst | Nuclear Throne spawns an effect on each hit [Dev] | A small burst and tick on walls |
| **Enemy death** | One sound, one fade | Hades adds 40 ms; Bénard's demo throws the body back and flattens it ([code](https://raw.githubusercontent.com/deepnight/gamefeel/master/src/game/en/Cadaver.hx)) [Code] | Death by type and direction |
| **Enemy attack** | Shooter has no warning; Charger's warning is silent; ordinary shots are mostly silent | At least 340 ms from signal to end of strike ([Dark Souls 3 analysis](https://www.gamedeveloper.com/game-platforms/anatomy-of-an-enemy-attack-in-dark-souls-3)) [Fan]; effects and a rising sound before a shot ([Stout](https://www.gamedeveloper.com/design/enemy-attacks-and-telegraphing)) [Dev] | Warnings and one firing sound per volley |
| **Dash** | Trail, afterimages, stretch, own sound: strong | Celeste: 0.05 s freeze, ring, three afterimages ([code](https://github.com/NoelFB/Celeste/blob/master/Source/Player/Player.cs)) [Code] | Only a dash pose and a "ready again" sound |
| **Hero is hurt** | Tint, blink, shake up to 2.8 units, sound; no pause | Hades: 1% speed for 80–140 ms on several enemy hits, harder than the hero's own hits [Code] | A short pause and a dark edge |
| **Parry** | Freeze of 120 ms, "PARRIED!", louder sound for bosses; only a tint for bullets | A gold flash marks what can be parried in ZZZ ([GameWith](https://gamewith.net/zenless-zone-zero/46150)) [Fan] | A spark of its own shape; a clear bullet parry |
| **Hero power** | A picture or text; **no power has its own sound** | Wuthering Waves was criticised for reactions that are easy to miss ([GameRes](https://www.gameres.com/895992.html), test version) [Fan] | A signature sound and shape |
| **Room clear** | Banner, chime, doors pop: strong | Hades, last enemy of an encounter: 150 ms wait, 35% speed, back to normal after about 750 ms [Code] | An accent on the last kill |
| **Doors, floors** | Instant cut; doors and floor change are silent | Hades: unlock animation and sound ([code](https://github.com/zhang-wen-guang/Hades/blob/main/RoomPresentation.lua)) [Code] | Gate sound, short transition |
| **Boss blows** | Warnings have own sounds; blows borrow Slash, Dash and others; bullets are silent | Mortal Kombat 1: impact size follows damage and the visible reaction [Dev] | A voice for every blow |
| **Boss kill** | 0.2 s at 5% speed, then 1.0 s at 35%, 70 particles, dissolve | Hades' Harpy: 1.5 s camera pan, black background, zoom, about 5.5 s hold ([scripts](https://github.com/zhang-wen-guang/Hades)) [Code] | A longer, staged ending |
| **Music** | One drone, no layers | Hades: drums and bass in combat; drums stop when it ends ([Korb](https://gameplay.co/hades-game-music-sound-design-darren-korb-supergiant-games/)) [Dev] | Layers that follow the fight |
| **Menus, coins** | Click, hover and rising coin sound: strong | – | Leave them alone |

### Repairs that come before anything new

Six things in the present code would spoil new effects:

1. **Ticks use the full hit.** `StatusEffectManager.cs:165-178` calls `BaseEnemy.TakeDamage`. By my calculation, three burning foes can put the game in slow motion about a fifth of the time.
2. **"Crit" is a fixed number** (`BaseEnemy.cs:374`). The Bladesmith and the Vow-Keeper therefore get the 65 ms pause on every plain hit. For the Bladesmith that is also almost a fifth of the time while he keeps hitting (my calculation).
3. **A hit wipes the status colour** (`BaseEnemy.cs:409`).
4. **The bomb blast is a square** that grows from its corner (`BombEntity.cs:62-75`).
5. **Low health means "2 or less"** (`HUD.cs:687`). The Vow-Keeper has 2 at most and the Tithe Warden 1, so they would hear a low-health sound for the whole run.
6. **Damage numbers use the shared random generator** (`FloatingCombatText.cs:28, 108, 109`). Turning boss damage numbers off already changes later random draws in a fight. Rooms are safe, because they have their own seeds.

One more point needs a check. Fast heroes hit about 3.5 times a second and the boss flashes on every hit. If the flashing area is larger than about 160×160 px, that may break the "three flashes a second" limit (see below) **[Mine]**.

### The limits that shape every idea

**Colours.** Gold means "can be parried", violet "can be popped", red and pink "danger". Shapes must tell the same story, because colour alone is not enough for everyone ([Xbox guideline 103](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/103)). The hit flash on ordinary foes is red today and should become white. A test currently requires the red dip, so both change together.

**Layers.** Enemy bullets stay above every hero effect, and warnings above bullets. This matches the usual practice in shoot-'em-ups ([Boghog's guide](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)) **[Fan]**.

**Flashes.** The accessibility standard allows at most three flashes in any second, or a small area ([WCAG 2.2](https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html)). The simple rule for this game: **never more than three large flashes in any second.** The existing `ScreenFlash` is stricter (one per 500 ms, 18% strength) and stays. Never call the game "epilepsy safe".

**Camera.** The room is exactly 1280×720, so any stronger shake shows the empty area outside. Zoom also moves the aim. So: no zoom while bullets are live, and a drawn margin behind the walls before shake grows.

**Performance.** One user measured about 4 ms for a full-screen copy on an Intel UHD laptop, a quarter of a 60 fps frame ([Godot issue 108935](https://github.com/godotengine/godot/issues/108935)) **[Fan, other renderer]**. `world_grade.gdshader` already spends this. New effects should therefore use small sprites with additive (light-adding) blending, which Godot calls [much faster than 2D lights](https://docs.godotengine.org/en/4.7/tutorials/2d/2d_lights_and_shadows.html). In this renderer a shader's first use can also cause a stutter, so every effect must be [shown once while loading](https://docs.godotengine.org/en/4.7/tutorials/performance/pipeline_compilations.html).

**Same seed, same run.** Godot's own `AudioStreamRandomizer` draws from the [shared generator](https://raw.githubusercontent.com/godotengine/godot/4.7-stable/servers/audio/audio_stream.cpp). Sound variants must be picked in C# with a private generator instead.

## Three directions lead to three different games

### A. "Every hit has weight": complete feedback, made in code

*Models: Hades, Nuclear Throne, fighting games.*

**What the player sees and hears.** The Bladesmith's swings alternate. A hit lands with a click, a heavy body and a ring of steel. The slime is pushed flat for a moment, shakes and slides back. A wall hit ticks, a pot bursts into pieces, a gate slams. Drums start when enemies appear and stop with the last one. Nothing is huge, but nothing is mute.

| | |
|---|---|
| **Cost** | Medium to large: many small jobs, few of them hard. No downloads |
| **Risk** | Low. Most changes go through a few central places (`TakeDamage`, `PlaySfx`, `CameraShaker`, `GameEvents`) |
| **Trade-off** | Less impressive in one screenshot. Made sounds can stay a little artificial, and someone must tune them by ear |

### B. "Hero spectacle": a few very large moments

*Models: Honkai, Genshin, Zenless Zone Zero, Guilty Gear Strive.*

**What the player sees and hears.** Powers and active items become small shows: effects gather, the sound drops for a moment, then a burst fills part of the arena, with a name strip at the screen edge and a colour treatment for each hero. Boss kills zoom in and stop the music.

| | |
|---|---|
| **Cost** | Large. Eight heroes need eight shows, and each show must fit eight sets of rules |
| **Risk** | High. Powers trigger every few hits, so a big show soon becomes noise. In a sample of Genshin ultimates the first hit lands after roughly a second, with a very wide spread ([gcsim](https://github.com/genshinsim/gcsim/tree/main/internal/characters)) [Fan data]; here bullets keep flying. Full-screen effects hurt old PCs |
| **Trade-off** | Best trailer, weakest effect on normal play. The silent everyday events stay silent. A real ultimate would need a new button and new balance |

### C. "Recorded and drawn": better raw material

*Models: Mortal Kombat 1 and Arknights: Endfield ([recorded swords, shovels and a singing bowl](https://www.asoundeffect.com/arknights-endfield-game-audio/)) for sound, Dead Cells for drawn effects.*

**What the player sees and hears.** Real stone, steel, chains and cloth under every hit; hand-drawn explosions and slashes; composed music.

| | |
|---|---|
| **Cost** | Medium in code, large in searching, cutting, matching and crediting. You download everything |
| **Risk** | Medium. Styles may not match. This reverses the decision of 2026-12-22 that effects and sounds are made in code. Files that may not be public need a fallback, so two versions must sound right |
| **Trade-off** | Most natural sound. In one small study (18 usable listeners), real recordings were rated more believable overall than synthetic ones, though only 2 of 8 scenes differed clearly ([Garcia and Reiss](https://arxiv.org/html/2605.31082)) [Study]. Better files alone do not fix missing feedback |

**Licences for C.** Only CC0 files can go into a public repo without conditions ([licence text](https://creativecommons.org/publicdomain/zero/1.0/legalcode.en)). Kenney's packs are [listed as CC0](https://kenney.nl/support); check the licence file in each download. The large Sonniss bundles may be used in a finished game, but may not be passed on as sound effects ([licence](https://sonniss.com/gdc-bundle-license/)). I read that as "not in a public repo"; this is not legal advice.

### Recommendation: A, with B's best moments at the end

| | A. Weight | B. Spectacle | C. Recorded |
|---|---|---|---|
| Improves common events | **Yes, all** | Hardly | Sound only |
| Improves big moments | Some | **Most** | Some |
| Safe for dodging and boss timing | **Yes** | Needs care | Yes |
| Safe on old PCs | **Yes** | Risky | Mostly |
| Fits earlier decisions | **Yes** | Partly | No |
| Easy to stop halfway | **Yes** | No | Partly |

**Choose A as the base, then use B's ideas only for moments that are rare and earned.** A fixes what the player meets every second, and its weight ladder is needed for B anyway: a boss kill feels huge only if a normal hit is small. From C, take at most a thin layer of CC0 "grit" (stone, wood, chain), and only if you want it.

The strongest argument against A is that it spreads the work over dozens of small events, which may feel less exciting to build and to show. Two things answer this. Phase 1 already changes how the whole game sounds, and Phase 6 delivers the big show. If you mainly want a striking trailer, B's boss kill could move forward to directly after Phase 2.

## The weight ladder is the core of the plan

Every event gets exactly one step. A stronger step adds something new instead of making everything louder. "World pause" goes through `TimeScaleService` as today. "Victim hold" freezes and shakes only the enemy's *picture*; its logic keeps running.

| Step | Example | World pause | Victim hold | Camera | Pieces | Sound, compared with a normal hit |
|---|---|---|---|---|---|---|
| 0 Tick | Burn, poison | 0 | 0 | 0 | 1–2 | −12 dB, at most 2 a second in total |
| 1 Light | Plain shot | 0 | 50 ms | 0 | 6 | 0 dB, 80–120 ms long |
| 2 Medium | Plain blade hit | 35 ms, once per swing | 70 ms | 2-unit kick | 6–8 | +1 dB, more body |
| 3 Heavy | Power, bomb, full charge | 50–65 ms | 100 ms | 3–4-unit kick | 10–14 | +3 dB, 160–250 ms, low layer |
| 4 Kill | Ordinary foe | +20 ms on blade kills only | death motion | 0 | 12–16 | +2 dB, 250–400 ms |
| 5 Hurt | The hero is hit | 80 ms | – | 4-unit kick | 8 | +5 dB, others quieter |
| 6 Parry | Boss attack or bullet | boss 120 ms (as today), bullet 0 | attacker 120 ms | 3-unit kick | 10, star shape | +5 dB, metal ring |
| 7 Room won | Last foe of a room | 35% speed for 400 ms | – | 0 | – | short swell, then chime |
| 8 Phase break | Boss | 150 ms (as today) | reel pose | about 5 units | 30–40 | music dips 6 dB |
| 9 Boss kill | Boss | 0.2 s, then 1.0 s at 35% (as today) | staged fall | up to 8 units | 70 | +6 dB, 1.5–3 s |

**General rules**

- One world pause per swing or explosion, never one per victim. At least 200 ms lie between two ordinary pauses.
- Bosses still get no world pause on ordinary hits.
- Camera kicks follow the direction of the hit and fade within 100 ms. The strongest request wins; kicks do not add up. One "unit" is a world pixel, or 1.5 screen pixels at 1920×1080. One art pixel is 2 units.
- Bright effects above the actors end within 150 ms, and the whole hit burst within about 350 ms, as the tests demand. Longer remains are dark and lie under everything.
- Taking the world pause away from plain shots is my boldest change here. It should be compared with today's 35 ms in a blind test before it stays.

**Performance budget for all effects together, to be measured on a weak PC:** at most 200 live particles, 40 extra draw calls, no new permanent full-screen effect, and at most +1 ms per frame on average. Low graphics halves the pieces and removes decoration, but never a warning or a bullet.

## Eight phases, each playable on its own

The sizes S, M and L compare the phases with each other. I give no days: the boss plan was estimated at 39 days, but its phases 0 to 7 were finished between 20 and 22 December. What limits the speed here is your listening and playing, so each phase lists what you must judge.

### Phase 0. Measure and repair (S)

**Goal.** A clean base, and a way to compare "before" and "after".

**Contents**
- Fix the six repairs listed above. Heavy now means "a power, a charged shot, a bomb or at least 1.5 times the hero's normal damage".
- Give `TakeDamage` a hit kind: tick, light, medium, heavy.
- Give damage numbers and effects a private random generator.
- Low health becomes "at most a third of maximum health, but at least 1 point, and never at full health".
- Change the hit flash from red to white, together with its test.
- Build a capture script: same seed, same inputs, a crowded room and a boss phase, saved in colour and in greyscale.

**Budget.** No new effect. A tick causes 0 ms pause and 0 shake.

**Check.** New tests: a burning foe never slows time; the status colour survives ten hits; "boss damage numbers" on or off gives the same enemy draws. Measure frame time and start-up time on the weakest PC available.

### Phase 1. A new sound engine (L)

**Goal.** The game sounds rich, varied and clear, even with closed eyes.

**Contents**
- *Voices:* 24 instead of 14, with 6 kept free for warnings, the gold cue, parry and hurt. When full, the least important and then the oldest sound stops. Warnings are never cut.
- *Mixing:* sub-buses (volume groups) for hero, enemies, menus and cues, under your existing sliders. A [HardLimiter](https://docs.godotengine.org/en/4.7/classes/class_audioeffecthardlimiter.html) at the end prevents distortion.
- *Better building blocks* in the style of `HeroSounds.cs`: pitch that falls quickly at first, two-stage fading, soft clipping so that low hits are heard on laptop speakers, metal and ice made from ringing partial tones, and irregular crackle for fire and lightning.
- *Hits in three layers:* contact click, body by weight, and material (flesh, slime, bone, stone, metal) with the hero's element.
- *Silent events filled:* shot on wall, enemy shot, slime leap and landing, Charger warning and wall slam, doors, pots, bomb fuse, refusals, floor change, defeat.

**Budget**

| Item | Value |
|---|---|
| Layers per hit | 3 to 4 |
| Variants | 4 for frequent sounds, never the same twice in a row; pitch ±1 semitone, volume ±1.5 dB. **Warnings and the gold cue never vary** |
| Same sound again | after 40–60 ms at the earliest |
| Ducking (others get quieter for a cue) | music −6 dB, enemies −4 dB; 30 ms down, 250 ms back |
| Loudness | peak at most −1 dB (true peak); average about −24 to −20 LUFS over ten minutes |
| Start-up | at most 1 s longer on the weak PC; otherwise render the game's own sounds to files once |

The −24 LUFS figure is a [2015 recommendation for consoles](https://www.audiogang.org/wp-content/uploads/2015/04/IESD-Mix-Ref-Levels-v03.02.pdf); I found no standard for PC games. Hero attack sounds must keep their tested limits (121 ms, at least 2 dB below `Shoot`).

**Check.** Tests: a warning survives 50 hits; all variants differ; playing sounds does not change Godot's shared generator. By ear: can you name the hero, the weight of the hit and the enemy with the screen covered? Play ten minutes and list every sound that annoys you.

### Phase 2. Hit, kill and impact (M)

**Goal.** Each weight on the ladder can be told apart by eye alone.

**Contents**
- One *effects director* that listens to `GameEvents` and applies the ladder.
- Victim hold: the picture is held, shifted 2 art pixels, then 1, then 0, along the hit direction.
- Spark shapes: round for blunt or magic hits, a thin streak for blades, a fork for lightning.
- Impact on walls for every shot, and pieces for pots and rocks.
- Three death styles: burst (slime), collapse (vampire), scatter (fly). Each moves away from the blow.
- A round bomb blast with ring, smoke and a dark scorch mark that fades.
- Reused (pooled) numbers, sparks and rings, all from one shared picture sheet.

**Budget.** The ladder. At most 6 full hit effects at the same moment; further victims get a small spark. At most 24 floor remains, darker than the actors, gone after 12 s. Hero element pieces still vanish within 0.3 s, as the approved hero design says.

**Check.** Greyscale stills shown for one second: where is the hero, where is the danger, where is it safe? The seeded, boss-pattern and hero-element suites stay green, and the balance run shows fight times within 5%.

**Stop here for a long play session.** If the game does not feel clearly better after Phase 2, change the ladder before continuing.

### Phase 3. Movement with body (M)

**Goal.** Heroes and enemies look as if they use force.

**Contents**
- *Heroes:* start on the smear, hold the end pose, return early. **No wind-up,** because the blade's hit area appears at once.
- Alternating swings from unused attack frames where a hero has them. The Bladesmith has no spare standing attack, so his swing is mirrored or built from the moving attack.
- Recoil for ranged heroes, dust while running and at the start of a dash, a dash pose, a charge pose for the Acolyte.
- *Enemies:* one movement profile each, such as slime hop, fly jitter or heavy step. Idle motion of at most 1 art pixel, so that motion means threat.
- A short appearing effect when a room loads. By default it is only a picture and does not delay the enemies.

**Budget.** Smear 50 ms, held pose 100–150 ms, return 50 ms. Recoil 2–4 units, back within 100 ms. Squash 0.9/1.1 for shots and at most 0.75/1.25 for heavy hits, back within 110–230 ms. Rotation at most 5 degrees, since rotated pixel art looks uneven.

**Check.** Press-to-picture stays on the same frame as today. Collision shapes do not move. Everything works without the private art, using the drawn fallback.

### Phase 4. Hero signatures (M)

**Goal.** A power is noticed at once, and each hero stays recognisable in greyscale and by ear.

**Contents.** One card per hero that builds on the approved elements:

| Hero | Shape and motion | Weight | Sound of the power |
|---|---|---|---|
| Wanderer | Star that flares | light, every 4th medium | low bell with a second, softer bell |
| Bladesmith | Straight steel cut that splits | heavy on Rupture | anvil and a dull tear |
| Pyre Acolyte | Flame that swells | heavy at full charge | rising breath, then a deep burst |
| Vow-Keeper | Ice that grows and shatters | heavy on Icebreak | 2–4 cracks within 40 ms |
| Mummer | Foxfire that curls | light, wisp medium | reversed breath and a soft puff |
| Stormcantor | Bolt that falls | light and fast | snap and short crackle |
| Tithe Warden | Coins that orbit, then fly | medium, Toll in steps | dull metal toll, unlike the pickup |
| Sundered | Pale and dark halves that cross | light soul, medium body | breath that turns into a low cut |

The Sundered's change of form and the "power ready" state also get a sign and a quiet sound.

**Budget.** Gather up to 150 ms, only where the hero is already waiting ("ready" state); peak 1–2 frames; ring 150–250 ms; remains up to 300 ms. No delay of any hit. At most one power accent every 0.5 s.

**Check.** A test that no hero effect uses the reserved colours. A blind test: eight sounds and eight grey pictures, matched to the heroes by you and one other person.

### Phase 5. Music, rooms and the hero's own state (L)

**Goal.** The dungeon reacts to what happens.

**Contents**
- *Four music layers* in the drone's key (D minor): pad always, pulse with enemies, drums in the fight, boss layer. Godot can [play them in step](https://docs.godotengine.org/en/4.7/classes/class_audiostreamsynchronized.html), but the volume must fade in small steps to avoid clicks.
- *Room change:* a 150–200 ms fade and a gate sound. Quiet torches, wind and stone for each floor theme.
- *The last kill* of a room (step 7).
- *Hurt and low health:* a dark, pale screen edge as part of the HUD (`HudSkin.cs`), never red. Low health softens the music only and adds a quiet pulse with an off switch. Warnings are never filtered.
- *Death and defeat:* music falls, then one low bell.
- *Pickups* fly the last few pixels to the hero; heart, bomb and key get own sounds. Rare items sound rarer.

**Budget.** Loops of 8 to 16 bars. Fade in 0.3–0.5 s, out 2–3 s. Music softening (low-pass) at 1.5–3 kHz. Fanfares duck the music by 6 dB. Four layers of 32 s need about 11 MB of memory uncompressed (calculated).

**Check.** Two runs with the same seed, music on and off, give the same rooms and boss patterns. Room changes are still quick after 50 rooms. You can listen to the menu and floor music for ten minutes without wanting to turn it off.

### Phase 6. Boss blows and the big show (L)

**Goal.** Bosses sound as heavy as they look, and a kill is the best moment of the run.

**Contents**
- A sound of its own for each blow (fist, landing, thread, needles, lances, wall) and one firing sound per bullet pattern.
- Held wind-up poses, a strike covered in 1–3 frames, one overshoot. Everything follows the attack's own progress. **Only ornaments may lag behind, never the part that strikes.**
- Landing dust, a wall crash for the Sovereign, a visible lasting change to the body after each phase.
- *Phase break:* bullets clear as the rules already allow, the floor darkens by 10–25%, and one accent in the boss's own colour appears.
- *Boss kill, staged after today's 1.2 s:* the HUD fades, the hero cannot be hurt, the music stops, parts fall one by one with faster and faster bursts, then one large burst, silence, and the reward. Only here is a slow zoom allowed, after the bullets are gone.
- Optional: a name strip of 300–500 ms at the screen edge for phase breaks, without blocking input.

**Budget.** Freezes stay within the tested limits: phase 110–300 ms, kill 150–400 ms. The whole kill lasts 2.5 to 3.5 s and can be skipped after the first time. Zoom at most 5%. At most one pale pulse per 500 ms; the small bursts must not light up large areas, so they never count as flashes. Shake above 8 units only after a margin of at least 16 units is drawn around the room.

**Check.** `BossAudit`, pattern, juice and boss-death suites. Fight lengths before and after. Muted test: is a parry still obvious? Listening test: which attack is coming?

### Phase 7. Comfort, old PCs and proof (S)

**Goal.** Everyone can play it, and the thesis gets evidence.

**Contents**
- Show every effect once behind the loading screen, in the way it will be used.
- Settings: shake and flashes (they exist), plus effect amount and low-health pulse.
- An automatic check that counts large brightness changes per region and second.
- Blind comparison of old and new with 5 to 10 people. Ask "What killed you? Did you see it coming? What covered something important? What tired your eyes?"

**Budget.** No frame over 33 ms at an effect's first use, with the shader cache deleted. Average added cost of all effects at most 1 ms.

**Check.** Full test run with `-Heavy` and `-Cloud`, a normal PC, and a really old one. Some old Intel chips use another graphics path (ANGLE) and others do not, so test both.

### If time runs short

Cut in this order: name strip, room ambience, floor remains, the staged boss fall, movement profiles for enemies. **Never cut** Phase 0, the protected voices for warnings, or the greyscale check. Phases 0, 1 and 2 alone already give most of the improvement.

## What stays uncertain

- **Nothing was heard or seen in the running game.** The verdicts come from code. Your ears may disagree.
- **The dB, unit and particle numbers are starting points.** I found no developer who publishes such values for a comparable game.
- **No published figures for most gacha games.** Hard timing data exists only for Genshin, from fans. For Honkai: Star Rail, Wuthering Waves, Punishing: Gray Raven and Arknights I found no useful numbers.
- **Some pages could not be opened,** among them the wiki table for Guilty Gear Strive. Its values are left out.
- **No cost was measured** on old integrated graphics in this renderer.
- **World pauses depend on real time,** so two PCs can differ slightly between physics steps. This is already true today. The plan makes ordinary pauses rarer, but does not remove the effect.

## Five questions only you can answer

1. **Is direction A with a big boss finale right,** or do you want the spectacular look of B earlier, even if everyday hits wait?
2. **Should everything stay made in code?** The other choice is to allow CC0 recordings that you download, and perhaps music from someone else. That would change your decision of 22 December.
3. **May two small gameplay changes come along?** These are a warning before the Shooter fires and a short harmless moment when enemies appear. Both are fairer, but need a new balance run.
4. **Does this come before, after or together with "Boss Change"?** It is next on the roadmap. Phase 6 touches the same files, so doing both at once would save work.
5. **Which weak PC counts as the minimum,** and can you run test builds on it?

## Conclusion

The research changes the question from "which effects can we add?" to "which events still have no answer?". That is easier to plan and to test: every event gets a step on the ladder, and each step can be checked for its pause, its sound and its colour.

It also explains why the biggest games were only partly useful as models. Their most famous moments depend on cameras and locked animations that a top-down bullet game cannot use. What does carry over is cheap: a few milliseconds, one clear pose, three layers of sound, and the discipline to keep small things small.
