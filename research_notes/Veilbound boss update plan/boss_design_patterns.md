# Boss Design Patterns for a Top-Down Twin-Stick Roguelite (ranged + melee/parry heroes)

Research notes compiled 2026-12-20. Every bullet in "Cited Findings" has a source. Items under "Inferences" are my own reasoning and are NOT sourced facts. Numbers from fan wikis (wiki.gg, fandom, Fextralife) and TV Tropes are marked **[fan wiki]**. Items that come only from a search-engine summary snippet (page not fully read, because the fetch was blocked) are marked **[snippet]**.

Several sources could not be read: Hades/Hollow Knight fandom wikis (HTTP 402), hollowknight.wiki (403), hades.wiki.gg boss pages (404 at the URLs tried), the ModDB attack-manager tutorial (403), and the GMTK Cuphead transcript on amara.org (403). That is why the Hades, Hollow Knight and Cuphead per-boss data is thin (see Gaps).

---

## 1. Telegraphing: windup length, anticipation, visual/audio cues, read-then-react timing

### Takeaway
The best-sourced number is a 1 to 1.5 s sweet spot for a boss's big telegraphed attacks, with about 2 s as the ceiling before players stop reacting and start counting (Birkhead). Human choice reactions sit around 250 to 350 ms, so even the fastest boss attack needs a clear windup of at least about 0.3 s. Good telegraphs combine several cues (pose, VFX, SFX). They must not look like other attacks, and nothing on screen (dust, other effects, dim colours) may hide them.

### Cited Findings
- Boss designer Mike Birkhead (Vigil Games), borrowing Disney's animation principles, says more anticipation helps players react, but only up to about **2 seconds**. The **sweet spot is about 1 to 1.5 seconds**. Past that, players start counting instead of reacting by feel. — [Game Developer, "Boss Design - Tips From A Combat Designer" (Birkhead, 2011)](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Birkhead's worked example of a bad read: a crab boss has a claw smash (**80-frame windup**, clicking sound) and claw swipes (**60-frame windup**, chittering sound). Both use similar right-claw motion and similar sounds, so players confuse them. His rule is that telegraphs must not overlap between attacks, because peripheral vision picks up motion but not detail. — [Birkhead](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Birkhead: frame count ("timing") sets the weight of an action. More frames feel slower and heavier, but a longer anticipation does not by itself make an attack easier to avoid. — [Birkhead](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Mike Stout (Insomniac/Activision): every attack needs "a small delay" before it so that damage feels fair. Telegraphs should be multimodal: animation, SFX, voice-over, VFX, sometimes rumble. His charge-shot example has particles gather at the barrel, a reverse-vacuum sound, then a bright flash before the shot. A Psychonauts boss even shouts what the attack is ("AREA ATTACK!!!"). — [Game Developer, "Enemy Attacks and Telegraphing" (Stout, 2015)](https://www.gamedeveloper.com/design/enemy-attacks-and-telegraphing)
- Psychonauts 2's bosses (GDC 2023, Rebecca Vessal) are built from modular "maneuvers". Each one is a **telegraph → attack → recovery** unit, and its variables can be tuned per boss and per phase. — [Game Developer GDC 2023 coverage](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- Enemy attack timing has three parts: **anticipation frames**, **inter-hit frames** (gaps between hits within one attack) and **resolution frames** (after the attack). Randomized timing needs clear anticipation poses. The author calls hard-to-read animation combined with randomized timing a poor combination. VFX and SFX should match the animation timing. — [Signals and Light, "How does enemy attack timing work?"](https://signalsandlight.substack.com/p/how-does-enemy-attack-timing-work)
- Human reaction-time tiers from a WPI paper's summary table: human minimum about 109 ms; elite gamer about 150 to 200 ms; **good gamer about 250 ms; average gamer about 300 ms; non-gamer about 350 ms**. — [Claypool et al., WPI (PDF)](https://web.cs.wpi.edu/~claypool/papers/reaction-time/paper.pdf)
- Blur Busters argues that published reaction averages are inflated by input lag and test method, and estimates a typical response to a visual cue at about 200 ms. — [Blur Busters, Human Reflex](https://www.blurbusters.com/human-reflex-input-lag-and-the-limits-of-human-reaction-time/)
- Hades II telegraph critique (blogger Natalie Weizenbaum, nex-3.com). Hades II bosses rely on arena-wide red AOE zones and damage waves, where Hades 1 used melee hitboxes plus outward projectiles. Specific failures:
  - Polyphemus's landing circle is hidden by dust and is "only visible after a second or so".
  - Cerberus's two-paw slam comes out faster than the recovery time of the slower points in weapon combos, so combos get punished, and its shockwaves reach behind him.
  - Polyphemus's 180° stomp circles burst a few hundred ms after appearing, are dimly coloured, and are about as wide as the dash distance.
  - Contact damage on an airborne boss is never signalled.
  — [nex-3.com, "Hades II Has a Legibility Problem"](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- Furi: enemies flash for an instant before a parryable attack. The reviewer found the parry timing loose. **[snippet]** — [GameSpot Furi review](https://www.gamespot.com/reviews/furi-review/1900-6416472/)
- Bullet readability (shmup guide): group bullets into lines or shapes, since single stray bullets read badly. Give hard-to-predict trajectories trails. Use value contrast (bright core, dark border) against a low-contrast background. Reds, pinks and purples clash less with explosions and pickups than yellow or orange. Animated (wobbling) bullets stand out more. — [shmups.wiki, Boghog's bullet hell shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)
- Readability can be framed as telegraphing (what happens before an attack) plus expectations (what happens after it), per a write-up of a Death's Gambit GDC talk. **[snippet]** — [Game Developer, "Designing for difficulty readability in ARPGs"](https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs)

### Inferences
- A telegraph budget for a 60 fps twin-stick game, derived from the reaction-time data and Birkhead: never under about **0.35 s (21 frames)** for any boss attack that deals damage. Use roughly **0.5 to 0.8 s** for standard attacks, **1.0 to 1.5 s** for big signature or arena-wide attacks, and avoid more than about **2 s** unless the boss holds a pose that is itself a punish window.
- Give every attack a unique pair of **silhouette plus sound**. If two attacks share an anticipation pose, change the colour of the glow, the pitch of the SFX, or the arm or side used, as Birkhead's crab example warns.
- Draw ground danger decals (circles, cones, lines) **above** dust and particle layers, at full brightness, and as soon as the windup starts. That fixes the Polyphemus failure.
- For melee/parry heroes, give parryable attacks their own separate cue (for example a white or gold flash like Furi's, plus a distinct "ting" pre-sound). Players then know which attacks to parry and which to dodge.
- Tie windup length to phase. Later phases can shorten windups by about 15 to 25%, but should not drop below the 0.35 s floor.

### Gaps
- No primary source gave exact windup frame counts for Hades, Hollow Knight, Dead Cells, Gungeon or Isaac bosses. Frame data for these games mostly lives on wikis I could not read, or in video analysis.
- No source tested whether audio-only cues are faster than visual cues in action games.

---

## 2. Attack pattern vocabulary (twin-stick / bullet hell) and how patterns are layered

### Takeaway
The core vocabulary is **aimed** shots (pressure, force movement), **static/fixed-angle** shapes (geometry obstacles), and **random** sprays (variety, but risk of unfairness). The standard layering recipe is one static pattern plus one aimed pattern. Difficulty in pattern-based bosses usually rises by layering patterns together, not by inventing new ones.

### Cited Findings
- Aimed bullets track the player, are "Good for pressure, allows conscious manipulation by the player," and are dynamic because they depend on the player's input. Static bullets ignore the player, act as obstacles and give the designer precise control over shape. Random bullets keep things fresh but "can create unfair situations". The common combination is static plus aimed: the aimed bullets force movement and the static pattern makes that movement harder. — [Boghog's shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)
- Emitters fixed in position give clean, consistent patterns. Emitters that move with the enemy distort the pattern and make it less predictable. — [Boghog's shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)
- Avoid patterns that block off large chunks of the screen, because players then have to wait them out. Leave lanes at the screen edges so players are not trapped. In the Toaplan wave layout, 5 to 7 lanes is "the norm". — [Boghog's shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)
- Danmaku angle seeding: each ring or burst gets a seed angle that is random, aimed or fixed. With a fixed seed, a repeating pattern covers exactly the same ground every time, so its safe spots can be learned. — [Sparen's Danmaku Design Guide A2](https://sparen.github.io/ph3tutorials/ddsga2.html), [Guide A3](https://sparen.github.io/ph3tutorials/ddsga3.html)
- Even chaotic patterns should leave gaps to weave through, though not every pattern needs a giant safe zone. "There are no safe spots with an aimed shot." — [itch.io Bullet Hell Jam, "bullet hell tips"](https://itch.io/jam/bullet-hell-v/topic/3751351/bullet-hell-tips)
- Enter the Gungeon: designer Dave Crooks said many bullet patterns were built specifically to make the player dodge-roll. Gameplay programmer David Rubel built all enemy and boss behaviours and patterns. Crooks named Binding of Isaac as the game's biggest influence. — [Gameranx interview with Dave Crooks](https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/)
- Gungeon's boss process: the artist or lead designer pitched a boss, the team hashed out the basics, then the gameplay programmer experimented with bullet patterns and the whole team gave feedback. — [Game Developer Q&A, Enter the Gungeon](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)
- Ammoconda fires randomly in varying patterns, unlike the other Gungeon Proper bosses, whose attacks are fairly telegraphed. Players rate it as an outlier. **[fan wiki / TV Tropes]** — [TV Tropes YMMV: Enter the Gungeon](https://tvtropes.org/pmwiki/pmwiki.php/YMMV/EnterTheGungeon)
- Cuphead (per a GMTK video transcript): later chapters ramp difficulty largely by layering multiple patterns at once, and every boss goes through several phases. **[snippet]** — [GMTK "How Cuphead's Bosses Try to Kill You" transcript (amara)](https://amara.org/subtitles/TbmQ6Ac3Z6pb/en/1/download/How%20Cupheads%20Bosses%20Try%20to%20Kill%20You%20%20Game%20Makers%20Toolkit.en.srt)
- Isaac's Monstro has 3 behaviours: hop toward the player; **cough** a large, disorganized spray of projectiles at the player; **jump** off-screen, land on the player, then burst projectiles in all directions. Big tears deal 1 heart, small tears half a heart. **[fan wiki]** — [Isaac wiki.gg: Monstro](https://bindingofisaacrebirth.wiki.gg/wiki/Monstro)
- Hades II attack types: arena-wide red AOE regions; damage waves the player has to dash through with invulnerability frames; quick melee attacks that carry their own AOE; ranged attacks that are either very fast or heavily telegraphed and tracking. — [nex-3.com](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- Escalation in shmup bosses: Ikaruga's Chapter 3 boss spins faster and fires lasers more often as the fight goes on. Boss attacks should grow out of the level's own enemies and theme. — [Game Developer, "Video Game Boss Design For Shmups" (Molinari, 2010)](https://gamedeveloper.com/design/video-game-boss-design-for-shmups)
- Stout's escalation example: Ganon moves from a single bolt to a **five-bolt volley**, which is much harder to return than one. — [Game Developer, "Boss Battle Design and Structure" (Stout, 2010)](https://www.gamedeveloper.com/design/boss-battle-design-and-structure)

### Inferences
- A vocabulary that fits an Isaac-like room, each move with its own telegraph shape:
  - **Aimed burst** (3 to 5 tears in a tight fan).
  - **Ring with gap(s)**, with a fixed or aimed seed, so the gap is learnable or tracks the player.
  - **Spiral** (rotating emitter).
  - **Wall or wave with one safe lane**.
  - **Line laser**: thin warning line for the windup, then a thick beam.
  - **Charge/dash**: a line decal along the path.
  - **Slam**: a circle decal, then an expanding shockwave ring with a jumpable or dashable thickness.
  - **Summon adds**.
  - **Arena hazard**, such as falling debris shown by shadow decals.
  - **Slow homing orbs**.
- Layer one **static** pattern (ring or spiral) with one **aimed** pattern in mid and late phases, following Boghog's recipe. Never stack two random sprays.
- Make some projectiles **parryable** (a distinct colour or shape) so melee heroes can answer patterns built for dodging. Ranged heroes treat those projectiles as normal bullets.
- Keep at least one edge lane free in wall or wave patterns, since an Isaac room is small and players get pinned against walls.

### Gaps
- No source gave projectile speeds relative to player speed, or concrete safe-gap widths in pixels or player-hitbox multiples. Touhou-specific design numbers were not found.
- Nuclear Throne, Risk of Rain 2 and Titan Souls boss pattern data was not retrieved.

---

## 3. Sequencing and boss AI: weighted random, decks, no-repeat, cooldowns, rhythm

### Takeaway
The common practical approach is to first filter out moves that are on cooldown or were just used, then draw a weighted random move from what remains, with a global cooldown (rest beat) between attacks. Timing can be deterministic (feels like a hazard), reactive (keyed to distance, HP, or player actions) or randomized. Randomized timing is only fair if the anticipation is very clear.

### Cited Findings
- Three timing types:
  - **Deterministic**: the enemy acts on its own schedule and feels like a hazard.
  - **Reactive**: triggered by proximity, boss HP thresholds, number of hits or blocks, or player actions. It is predictable and can be manipulated.
  - **Randomized**: random cooldowns, tuned with min/max ranges, that force reactive play.
  Cooldowns are set at action selection. "Attack ticket" systems act as a shared cooldown for a group. Some games may raise attack frequency when the player is aggressive. — [Signals and Light](https://signalsandlight.substack.com/p/how-does-enemy-attack-timing-work)
- Psychonauts 2 maneuvers can chain into sub-chains. Attack patterns are "lightly randomized within set parameters", and a new attack sequence is built by adding or removing maneuvers in the chain. — [Game Developer GDC 2023](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- An attack manager for a final boss used a **global cooldown**. Selection fails immediately while the boss is attacking or cooling down, and a successful pick starts the global timer. **[snippet]** — [ModDB, Subsideria attack management tutorial](https://www.moddb.com/tutorials/how-i-created-the-attack-management-system-for-the-final-boss-of-subsideria)
- A common bug: if a move that is on cooldown gets chosen, the AI freezes in place. The fix is to remove cooldown moves before the draw. **[snippet]** — [Unreal Engine forum](https://answers.unrealengine.com/questions/884877/view.html)
- Rubber Duck Games' Evil Wizard boss uses a behaviour-tree check that stops the boss from repeating the same attack too many times. **[snippet]** — [Unity blog: Evil Wizard boss fight](https://unity.com/blog/games/how-rubber-duck-games-developed-evil-wizard-boss-fight)
- More advanced AIs draw a weighted random move from among the few best options instead of choosing uniformly from all moves. **[snippet / TV Tropes]** — [TV Tropes: AI Roulette](https://Tvtropes.org/pmwiki/pmwiki.php/Main/AIRoulette)
- Weight-based battle AI as a pattern (scoring moves, then a weighted draw) is described in a developer blog. **[snippet]** — [mpewsey, "Weight-based battle AI"](https://mpewsey.github.io/2021/10/01/weight-based-battle-ai.html)
- Stout: give the boss **defences** (force fields, flying out of range, knockback attacks) so the player cannot keep it from using its attacks. In other words, the AI must not be cheesable. — [Stout 2010](https://www.gamedeveloper.com/design/boss-battle-design-and-structure)
- Molinari: vary where the player has to stand to dodge and attack from one pattern to the next, not just the weapon type. — [Molinari 2010](https://gamedeveloper.com/design/video-game-boss-design-for-shmups)

### Inferences
- A recommended selector for Veilbound:
  1. Each phase has an **attack bag**, a deck of move IDs with duplicates for weighting.
  2. Draw without replacement and refill when empty, which guarantees variety.
  3. Reject the last-used move, and skip moves whose per-move cooldown is active.
  4. Apply **distance gating**: melee and charge moves only if the player is within N tiles, ranged patterns otherwise.
  5. After every attack, run a **recovery** of 0.4 to 1.0 s, then an **idle/reposition** of 0.3 to 0.8 s with a randomized min/max, before the next telegraph.
- Rhythm: aim for about a **60:40 attack-to-rest** ratio in phase 1, moving toward 75:25 in the final phase. Put a long rest (punish window) after every signature attack.
- Combos: let a few moves chain, for example dash → slam → ring. The whole chain is telegraphed up front, so players learn it as one readable "sentence" of moves.
- A data-driven maneuver format (telegraph, active and recovery durations, projectile pattern ID, parryable flag, cue IDs), following Psychonauts 2, lets one solo developer tune all bosses from data.

### Gaps
- I found no primary-source description of how Isaac, Gungeon, Hades or Hollow Knight bosses actually choose their next attack (decompiled or official). Per-boss AI internals are not documented in the sources reached.

---

## 4. Phases, transitions, enrage, desperation attacks

### Takeaway
Phases are usually marked on a segmented health bar, and the end of a fight should be more intense than its start. Stout's eight-beat structure gives a reusable arc: teach, escalate, midpoint breather, full repertoire, kill. A late phase that tests moves never previewed earlier is a common criticism.

### Cited Findings
- Stout's 8 beats:
  1. Build-Up
  2. Intro/Reveal
  3. "Business as Usual": basic attacks. Teach new things here while the player is safe.
  4. Escalation: new attacks or complications.
  5. Midpoint: false defeat or transformation, which gives a breather and raises the stakes.
  6. "It's ON!": the full range of attacks at maximum pressure.
  7. Kill sequence: show the boss defeated. A boss that flees before this beat leaves players feeling robbed.
  8. Victory.
  His examples include a **6-minute** nerve-toxin time limit on GLaDOS. — [Stout 2010](https://www.gamedeveloper.com/design/boss-battle-design-and-structure)
- Shmup boss health bars are often split into sections, with several attack types cycling inside each section. "The end of the boss battle should be more intense than the beginning." Cave bosses release their parts just before dying, which works as a desperation moment. Mid-bosses should never take longer than the end boss. — [Molinari 2010](https://gamedeveloper.com/design/video-game-boss-design-for-shmups)
- Furi bosses have several phases, each marked by depleting one block of the boss's health bar. — [Wikipedia: Furi](https://en.wikipedia.org/wiki/Furi)
- Furi's final stages were criticised for bringing in attacks "not telegraphed in the boss's prior phases". **[snippet]** — [PC Gamer Furi review](https://www.pcgamer.com/furi-review)
- Psychonauts 2 maneuver variables are tunable **per phase** (the same move made faster or denser in later phases). — [Game Developer GDC 2023](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- A boss fight tests mastery of the game played so far, not a brand-new skill. — [RPG Maker article "Boss Design Theory"](https://www.rpgmaker.net/articles/476) **[snippet]**

### Inferences
- Use 3 phases for a normal floor boss and 3 to 4 for a final boss. Use HP thresholds of **100–66% / 66–33% / 33–0%**, or 70/40 to give the last phase less HP but more pressure. Add a short "desperation" attack at about 10% HP or on death.
- On each threshold, play a **0.8 to 1.5 s invulnerable transition**: a roar, a screen-wide clear of enemy bullets, a pose. That doubles as Stout's breather beat and stops burst damage from skipping a whole phase.
- Each new phase should add **1 to 2 moves** and upgrade **1** existing move (more projectiles, a faster spiral, a combo follow-up). Always preview a phase-3 mechanic in a simpler form earlier, to avoid the Furi criticism.
- Optional arena change at the midpoint: hazards turn on, or the floor shrinks.

### Gaps
- No sourced per-boss threshold data for Hades (for example where the Furies change phase), Hollow Knight or Gungeon, because of wiki fetch failures.

---

## 5. Punish windows, stagger, parry, rewarding melee risk

### Takeaway
A vulnerability window should last at least one full player combo, plus the time it takes to reach the boss (Birkhead). Parry-centric systems (Sekiro posture, Furi) turn successful defence into offence: a deflect builds the enemy's stagger meter and opens a short counter window. Boss attacks must not come out faster than the player's own attack recovery, or committing to attacks gets punished unfairly (Hades II Cerberus).

### Cited Findings
- Birkhead: vulnerability "holds" must last **at least one full combo**, and designers must count the time the player needs to reach the boss. Vulnerability moments should reward a large chunk of health, and weak points should look inviting rather than threatening. — [Birkhead](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Sekiro: posture replaces stamina. Deflecting is a timed guard press as the hit lands. It negates damage, builds the enemy's posture significantly and briefly staggers most enemies, opening a small counter window. Mashing does not work. A broken posture allows a Deathblow. **[fan wiki]** Fextralife lists the deflect window as **30 frames** by default, shrinking to **7 frames** if guard was recently released (an anti-mash penalty). Other guides describe a lesser "partial" deflect tier, and the exact frame numbers are community-sourced. — [Fextralife Sekiro: Deflection](https://sekiroshadowsdietwice.wiki.fextralife.com/Deflection); [Push Square Sekiro combat guide](https://www.pushsquare.com/news/2019/03/guide_sekiro_shadows_die_twice_combat_-_posture_deflections_shinobi_prosthetic_and_stealth)
- Furi is described by its director as a "game of counter attack": you wait and punish rather than combo aggressively. Its dash is effectively invincible, triggers on button release, and charges into a longer dash when held. — [Game Developer, "Furi: some tough design decisions" (Emeric Thoa)](https://www.gamedeveloper.com/design/furi-some-tough-design-decisions-striving-to-make-a-memorable-game)
- Furi's parry is the only action that cannot be charged. Enemies flash before parryable attacks. **[snippet]** — [PC Gamer review](https://www.pcgamer.com/furi-review); [GameSpot review](https://www.gamespot.com/reviews/furi-review/1900-6416472/)
- Hades II's Cerberus double-paw slam comes out faster than the recovery of slower weapon-combo points, so players are punished for committing. Its shockwaves also reach behind him, so a flanking position is not safe. — [nex-3.com](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- Boghog: consider making cheap enemies vulnerable only after their first shot. Generous invincibility after taking damage prevents chain deaths. — [Boghog's shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)

### Inferences
- **Posture-lite for Veilbound:** a hidden or visible "Stagger" meter on each boss.
  - A parried attack adds a big chunk, for example 25 to 35% of the meter.
  - Melee hits add a little, ranged tears very little.
  - When the meter fills, the boss is **staggered for 2 to 3 s** and takes +50% damage, roughly one full combo per Birkhead.
  - The meter decays when not being filled.
  This rewards melee risk without making ranged heroes useless, since ranged heroes still get the scripted recovery windows.
- **Parry window:** about 0.15 to 0.25 s (9 to 15 frames at 60 fps) for parrying a melee swing. Use a slightly larger window for parrying projectiles with the sword arc. Add a short anti-mash lockout (Sekiro's 7-frame idea) if spamming becomes a problem.
- Every big attack needs **0.6 to 1.2 s** of recovery after it in which the boss neither attacks nor moves (the punish window). Mark it with an "exhausted" pose, steam or a slump, so players learn when to go in.
- Make sure no boss attack's windup is shorter than the melee hero's longest attack recovery. Otherwise melee players cannot react after committing to a swing.

### Gaps
- No primary sources on Hollow Knight stagger thresholds (hits to stagger, stagger duration), because the wiki was blocked.
- Furi's parry window length and heal-on-parry numbers were not found in readable primary sources.

---

## 6. Fairness for melee vs ranged, difficulty scaling, fight length

### Takeaway
Roguelites protect boss fight length against burst builds (Gungeon's DPS cap), scale HP by stage (Isaac's Stage HP formula), and reward clean play (Gungeon's no-hit Master Round). For length, Molinari's rule is that an expert should finish in about half the expected time and a novice in no more than about 4x. Hard modes should redesign patterns, not just inflate numbers (Furi's Furier mode).

### Cited Findings
- **Isaac Stage HP formula [fan wiki]:** HP = Base HP + (min(4, Stage) + 0.8 × clamp(Stage − 5, 0, 5)) × Stage HP. Stages 1 to 4 add the full Stage HP each, stage 5 adds nothing, stages 6 to 10 add 0.8 × Stage HP each, and HP stops rising after stage 10. Most bosses have Stage HP between 7.5 and 30, and Krampus and The Fallen have 45. Examples:
  - Headless Horseman: 160 base, 30 Stage HP.
  - Sins: 60 base, 15 Stage HP (20 in Repentance+).
  - Wrath: 60 base, 24 Stage HP.
  — [Isaac wiki.gg: Stage HP](https://bindingofisaacrebirth.wiki.gg/wiki/Stage_HP)
- **Monstro [fan wiki]:** 250 base HP. The Grey champion is 15% larger with +25% HP (312.5) and uses volleys much more often. The Red champion splits into two Monstros, each 20% smaller with 55% less HP (112.5). — [Isaac wiki.gg: Monstro](https://bindingofisaacrebirth.wiki.gg/wiki/Monstro)
- **Gungeon boss DPS cap [fan wiki]:** each boss caps the damage it takes per second, measured over a **3-second window**. A single shot can deal at most 3x the floor cap. The cap rises by **70% in co-op** and is removed in Boss Rush. Caps by floor (A Farewell to Arms / Classic):
  - Floor 1: 30 / 25
  - Floor 2: 42 / 35
  - Floor 3: 60 / 50
  - Floor 4: 70 / 58
  - Forge: 78 / 65
  - Bullet Hell: 80 / 70
  — [Gungeon wiki.gg: Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses)
- **Gungeon no-hit reward [fan wiki]:** beating a main-floor boss without being hit drops a Master Round (+1 max heart container) and doubles its Hegemony Credits. — [Gungeon wiki.gg: Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses)
- Furi has 3 difficulty modes. The default "Furi" mode is demanding. "Furier" redesigns the patterns and boss fights. "Promenade" is easier and shorter. Players cannot drop to Promenade for one boss and switch back, so they keep the satisfaction of beating difficulty peaks. — [Game Developer, Furi design decisions](https://www.gamedeveloper.com/design/furi-some-tough-design-decisions-striving-to-make-a-memorable-game)
- Molinari: an experienced player should beat a boss in about **half** the expected time, and a novice should not take more than about **4x** longer. The first boss should be beatable by anyone who is trying. Boss length should be roughly proportional to level length. — [Molinari 2010](https://gamedeveloper.com/design/video-game-boss-design-for-shmups)
- Exaggeration principle: players should feel they are getting beaten up without dying. They should not need to keep checking the health bar, and vulnerability moments should reward big health chunks. — [Birkhead](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Boss enemies should have big hitboxes and slow, predictable movement, because needlessly elusive targets frustrate players. Player hitboxes should be small. — [Boghog's shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101)
- Hades II readability: hidden rules (unannounced contact damage, unblockable attacks) can only be learned by failing, which reads as unfair. — [nex-3.com](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)

### Inferences
- **Length targets** (not sourced as roguelite norms; derived from Molinari's 0.5x/4x rule): design a floor boss for about **60 to 90 s** at expected DPS. That gives experts about 30 to 45 s and keeps new players under about 5 min. Final bosses get about **2 to 3 min** at expected DPS.
- **Melee vs ranged fairness:**
  - Ranged heroes can hit from anywhere, so give bosses ranged patterns that force movement (aimed bursts, walls).
  - Melee heroes must close distance, so give them parry → stagger payoffs, longer post-attack punish windows next to the boss, and slightly higher per-hit damage.
  - Avoid attacks whose safe spot is "far from the boss" for long stretches. Those starve melee players of damage time. Alternate near-safe patterns (for example a ring that is safe close to the boss) with far-safe patterns.
- **Burst protection:** consider a Gungeon-style rolling 3 s damage cap, or at least an invulnerable phase transition, so overpowered item builds cannot skip phases entirely.
- **Difficulty scaling for Veilbound:**
  - Scale HP by floor (an Isaac-like stage formula that flattens late).
  - On hard modes, shorten windups by about 15%, increase projectile count or density, and add **one extra move per phase** rather than just raising HP. That follows Furier's pattern-redesign approach.
- A Gungeon-style **no-hit bonus** fits a roguelite: a small reward for a flawless boss kill.

### Gaps
- No sourced numbers for the actual length of average roguelite boss fights (Isaac, Hades, Gungeon). Hades boss HP and Heat-scaling values were not retrieved.
- No source covered projectile speed as a ratio of player speed.

---

## 7. Concrete game examples summary (what was and was not found)

### Takeaway
The strongest sourced material: Isaac (HP formula, Monstro's behaviours), Gungeon (DPS cap, no-hit reward, roll-driven pattern philosophy), Hades II (telegraph failures to avoid), Furi (counter-attack philosophy, health-block phases, redesigned hard mode), Sekiro (posture/deflect model) and Psychonauts 2 (modular telegraph/attack/recovery data). Hollow Knight, Dead Cells, Nuclear Throne, Titan Souls, Risk of Rain 2 and Touhou specifics could not be sourced in this pass.

### Cited Findings
- Isaac: see sections 2 and 6 ([Stage HP](https://bindingofisaacrebirth.wiki.gg/wiki/Stage_HP), [Monstro](https://bindingofisaacrebirth.wiki.gg/wiki/Monstro)) **[fan wiki]**.
- Gungeon: see sections 2 and 6 ([Bosses](https://enterthegungeon.wiki.gg/wiki/Bosses) **[fan wiki]**, [Gameranx interview](https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/), [Game Developer Q&A](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)).
- Hades / Hades II: see sections 1 and 5 ([nex-3.com](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)). Supergiant describes itself as a heavily iterative studio without long design documents, so tuning comes from playtesting. — [GamesRadar, Hades II devs interview](https://www.gamesradar.com/games/hades/the-game-is-the-design-document-hades-2-devs-dont-have-long-elaborate-plans-that-lay-out-the-future-of-the-things-were-making-because-supergiant-is-a-heavily-iterative-studio)
- Cuphead: StudioMDHR deliberately avoided a huge weapon roster (for example 40 weapons) because the weapons would blur together. Pattern layering drives difficulty in later chapters. **[snippet]** — [Game Informer, How Studio MDHR builds a Cuphead boss](https://gameinformer.com/feature/2022/12/27/how-studio-mdhr-builds-a-cuphead-boss)
- Furi: sections 4 to 6.
- Psychonauts 2: sections 1, 3 and 4.

### Inferences
- The cross-game pattern: **(1)** a small set of distinct, readable moves per boss, **(2)** clear telegraph → active → recovery structure, **(3)** escalation through layering and tempo, not new rules, **(4)** structural protection against cheese and burst damage, **(5)** rewards for skilful play (no-hit drops, parry stagger).
- A practical move count, inferred and not sourced: **4 to 6 moves for a floor boss** (3 to 4 in phase 1, plus 1 to 2 added per later phase) and **7 to 10 for a final boss**.

### Gaps
- Hollow Knight (boss HP, stagger thresholds, telegraph frames), Dead Cells (boss telegraph design; Motion Twin talks surfaced in search but not about bosses), Nuclear Throne, Titan Souls (one-hit design), Risk of Rain 2 (Mithrix phases) and Touhou spell-card numbers were not retrieved. Fan wikis for these were either blocked (402/403) or not reached within the research budget.
- Itay Keren's GDC talk "Boss Up: Boss Battle Design Fundamentals and Retrospective" and Ramon Huiskamp's "Designing Bosses for Sackboy" exist on GDC Vault ([Keren listing](https://www.gdcvault.com/play/1025398/contactUs), [Sackboy talk](https://gdcvault.com/play/1028082/Designing-Bosses-For-Sackboy-A)), but their content was not reviewed.
