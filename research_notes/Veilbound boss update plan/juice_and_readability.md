# Combat Juice and Visual/Audio Readability for Boss Fights (2D pixel-art top-down twin-stick roguelite, Godot 4 C#)

Research note scope: hit feedback, boss readability in pixel art, audio telegraphs, boss presentation, accessibility. Values are cited where a source gives them; anything not sourced is marked as inference. Source quality warning: most concrete numbers on hit-stop and shake come from practitioner tutorials and blogs, not studio postmortems. Treat them as starting points for tuning, not industry standards.

## Hit feedback: hit flash, hit-stop, screen shake, knockback, damage numbers

### Takeaway
A consistent starting kit for a reference Godot implementation is: about 0.08 s hit-stop at time_scale 0.05, a modulate-overbright flash tweened back over about 0.15 s, and a trauma-based shake (trauma 0 to 1, shake = trauma^2 or ^3, Perlin/noise-driven, linear decay). Scale hit-stop by how much the hit matters: light hits about 30 ms, normal 50 to 120 ms, finishers or parries up to about 150 to 200 ms. Tune damage taken separately from damage dealt. Every shake and flash effect needs an intensity slider or toggle.

### Cited Findings
**Hit-stop / freeze frames**
- Godot tutorial (uhiyama-lab) defaults: `freeze(duration := 0.08, scale := 0.05)`, meaning 0.08 s of real time at Engine.time_scale 0.05. It advises against time_scale 0, which would stall logic — [uhiyama-lab: Godot Hitstop Basics](https://uhiyama-lab.com/en/notes/godot/hit-feedback-hitstop/)
- Practitioner range: 60 to 120 ms "is plenty", and longer starts to feel laggy rather than punchy. Others give 50 to 120 ms. A light hit can be 0.03 s, and a finishing blow or parry up to 0.2 s. These are search-result summaries of tutorial blogs (dev.to "Godot 4 screen shake and hit-stop in one script", bugnet.io, getly.store), so they are heuristic — [dev.to](https://dev.to/saltmire/godot-4-screen-shake-and-hit-stop-in-one-script-11eh); [bugnet.io hit pause](https://bugnet.io/blog/how-to-use-hit-pause-to-make-impacts-feel-powerful); [bugnet.io hitstop feels off](https://bugnet.io/blog/how-to-fix-hitstop-or-freeze-frame-feeling-off)
- Frame-based reference: one source says more than about 20 frames of hit-stop "starts to feel like a bug". A pygame lesson uses 12 frames (0.2 s at 60 fps) for a defeating blow — [gamejuice.pages.dev hit-stop frame trick](https://gamejuice.pages.dev/articles/hit-stop-frame-trick); [coddy.tech hit stop](https://coddy.tech/learn/pygame/sound_and_game_feel/hit_stop)
- Fighting-game comparison (Street Fighter V breakdown): 8, 12 and 15 frames of hit-stop for light, medium and heavy attacks. These are reported via search summary, not frame-verified by me — [Jason de Heras thread on game feel](https://threadreaderapp.com/thread/1385104062157254660.html) (search-summary attribution)
- Hollow Knight freezes the game every time the player takes damage. Jason de Heras frames this as negative reinforcement that suits a game where health is a scarce resource. Bayonetta, by contrast, freezes only past a health threshold. No duration is given — [Jason de Heras (threadreader)](https://threadreaderapp.com/thread/1385104062157254660.html)
- One game-feel blog claims Hollow Knight freezes for "2-3 frames on impact", with no measurement shown, so it is unverified — [exekite blog](https://exekite-web.pages.dev/blog/seven-invisible-details-addictive-games) (via search summary)
- Hit-stop on damage the player takes should be tuned separately from hit-stop on damage the player deals. Duration should scale with how significant the impact is — [seeles.ai glossary: hit-stop](https://www.seeles.ai/game-glossary/hit-stop-freeze-frame) (via search summary)
- Some sources recommend freezing only the attacker and target rather than the whole game, because a global time_scale also freezes UI, effects and so on — [bugnet.io](https://bugnet.io/blog/how-to-fix-hitstop-or-freeze-frame-feeling-off) (via search summary)

**Godot 4 hit-stop implementation pitfalls** (all from [uhiyama-lab](https://uhiyama-lab.com/en/notes/godot/hit-feedback-hitstop/)):
- Use a real-time timer: `get_tree().create_timer(0.08, true, false, true)`. The 4th argument, `ignore_time_scale = true`, matters: with the default timer, a 0.08 s wait at scale 0.05 lasts 1.6 s of real time.
- `get_tree().paused` stops `_process` entirely. `Engine.time_scale` keeps the functions running with a scaled delta. Process Mode "Always" does NOT exempt a node from time_scale.
- Tweens need `set_ignore_time_scale(true)` (Godot 4.4+). Otherwise the flash tween lingers for the whole freeze.
- Put the hit-stop logic in an Autoload. If the `await` lives on an enemy that gets `queue_free()`'d, the restore to 1.0 never runs.
- Handle overlapping hits with a token counter (`_token += 1; if mine == _token`) so only the latest call restores 1.0. Never multiply time_scale (`*= 0.05` compounds to 0.0025).
- Audio is not slowed by time_scale. Use `AudioServer.playback_speed_scale` or `pitch_scale` if you want it slowed.
- The article claims shader `TIME` is affected by `Engine.time_scale` and suggests feeding a uniform from `Time.get_ticks_usec()`. I did not verify this, and some community reports say the opposite (that TIME ignores time_scale). Test it in-engine before relying on it.
- A camera that sits above the player in the scene tree applies shake one frame late.

**Hit flash**
- Godot reference: `sprite.modulate = Color(4,4,4)`, then tween back to `Color.WHITE` over 0.15 s — [uhiyama-lab](https://uhiyama-lab.com/en/notes/godot/hit-feedback-hitstop/)
- Inference (not sourced here): modulate overbright only brightens and never reaches pure white on dark pixels. For a crisp pixel-art "full white silhouette" flash, a small CanvasItem shader (`COLOR.rgb = mix(tex.rgb, flash_color, flash_amount)`) is the common approach. With a gothic palette, a tinted flash (for example bone-white or the boss's accent colour) can read better than pure white. Keep flashes small-area and brief so they stay under the photosensitivity thresholds in the accessibility section.

**Screen shake (trauma model)**
- The Squirrel Eiserloh GDC 2016 talk "Math for Game Programmers: Juicing Your Cameras With Math" covers framing, smoothed motion, camera shake and dynamic split-screen — [GDC Vault](https://gdcvault.com/play/1023146/contactUs); [Game Developer coverage](https://gamedeveloper.com/programming/video-sprucing-up-cameras-with-math)
- The Bevy engine's official 2D screen-shake example explicitly "follows the GDC talk … by Squirrel Eiserloh". Its constants: trauma per event 0.4; decay 0.5/s (full trauma clears in 2 s); exponent 2.0; MAX_ANGLE 10°; MAX_TRANSLATION 20 px; NOISE_SPEED 20. Formula: `shake = trauma^exp`; `x = noise(t+100)*shake*maxT`; `y = noise(t+200)*shake*maxT`; `roll = noise(t)*shake*maxAngle`; `trauma -= decay*dt`, clamped to 0..1 — [Bevy 2d_screen_shake.rs](https://docs.rs/bevy/0.17.3/src/2d_screen_shake/2d_screen_shake.rs.html)
- The KidsCanCode Godot recipe uses `trauma_power = 2` and says to use 2 to 3. A higher exponent gives a more abrupt transition from no shake to full shake — [KidsCanCode Godot recipe](https://kidscancode.org/godot_recipes/3.x/2d/screen_shake/); [Bevy example](https://bevy.org/examples/camera/2d-screen-shake/)
- Alternative Godot values: `add_trauma(0.7)`, `DECAY = 3.0`/s (settles in about 0.23 s), `MAX_SHAKE = 14.0` px — [uhiyama-lab](https://uhiyama-lab.com/en/notes/godot/hit-feedback-hitstop/)
- Vlambeer, Jan Willem Nijman, "The Art of Screenshake" (Control Conference, Amsterdam, 2013): the talk starts from a dull shooter and applies about 30 small tweaks. Coverage confirms two of them: the screen shakes "slightly in the opposite direction of the player's gunfire" (directional kick), and enemies have a "33% chance of exploding harmlessly on death" — [Game Developer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games)
- Shake must be optional or adjustable. XAG 117 says "Avoid the use of camera shake … or provide an option to turn off these behaviors". Halo Infinite lets players set screen shake, full-screen effects and so on from 0 to 100% — [Xbox Accessibility Guideline 117](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117)

**Knockback / damage numbers**
- No sourced numeric knockback values were found (see Gaps).

### Inferences
- For a pixel-art top-down game at low internal resolution, the Bevy 20 px / 10° maximums are probably too large. Rotation shake in particular breaks pixel-perfect rendering. A suggested starting point is translation-only shake of about 2 to 8 internal pixels at full trauma, rounded to whole pixels if the game snaps to a pixel grid. Godot: drive `Camera2D.Offset` from `FastNoiseLite.GetNoise1D(t)`.
- A suggested trauma budget: player bullet hit on boss about 0 to 0.05 (or none, since twin-stick fire rates are high and constant shake becomes noise). Boss heavy slam about 0.3 to 0.4. Player takes damage about 0.4 to 0.5. Phase transition about 0.6. Boss death about 0.8 to 1.0.
- Hit-stop for a twin-stick shooter: do NOT hit-stop on every player bullet hit, because the fire rate would chain freezes. Reserve it for player damage taken (about 60 to 100 ms, following the Hollow Knight model), parries or crits, phase breaks (about 150 ms) and the boss kill (about 200 ms, then slow motion).
- Damage numbers are a style choice. The researched sources neither require nor forbid them. In bullet-dense boss fights they add clutter, so making them optional or off by default for bosses fits the clutter guidance below.

### Gaps
- No primary Team Cherry, Supergiant or Dodge Roll measurements of hit-stop frames were found.
- The full list of the 30 Vlambeer tweaks (including the "sleep"/hit-pause frame values and knockback values) could not be retrieved. The recreation devlog returned 404. The talk video itself is the source.
- No sourced knockback distances or durations.
- The exact Eiserloh slide constants were not retrieved. Values above come from implementations that cite the talk.

## Boss readability in pixel art: silhouette, colour coding, projectile visibility, telegraphs, player vs enemy bullets, clutter

### Takeaway
Readability rests on (1) consistent telegraph language, where one colour or glow means one outcome everywhere, (2) shape and motion cues that survive without colour, (3) enemy projectiles that contrast with the background and never share sprite or colour language with player shots, and (4) controlled background and VFX density. Consistency and the match between perceived danger and actual damage matter more than any particular colour.

### Cited Findings
- Readability = telegraphing ("what happens before") + expectations ("what happens after"). Telegraph tools: "Large gestures, color coded attacks, voice and sound cues". Rule: "if they glow red, the expected outcome should always be the same" across differently shaped enemies, and "relative damage numbers [should] match the perceived danger" — [Alex Kubodera, Game Developer, 2022](https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs)
- Patterns must be "chunkable". Don't make them "more complicated than your players are capable of chunking" — [Kubodera](https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs)
- Every avoidable attack needs a pre-attack delay. Projectile telegraphs typically layer "animation, sound effects, voice-over, visual effects". The classic charge-up is particles gathering at the barrel, a "vacuum-cleaner-in-reverse" sound, a bright flash, then launch. Stout gives no frame counts — [Mike Stout, "Enemy Attacks and Telegraphing", Game Developer, 2015](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing)
- Colour meaning should stay stable across boss phases. Colour should support category meaning, not replace it, and shape and motion cues should stay readable if contrast drops. Example of inconsistency eroding trust: a thick red arc with a 700 ms windup next to a faint glow with a 250 ms windup. This is a lower-authority blog — [gamineai: telegraph shape language for top-down bosses](https://gamineai.com/blog/enemy-telegraph-shape-language-top-down-boss-fights-fast-visual-consistency-audit-2026) (via search summary)
- Counterpoint: some players find "red circle of doom" telegraphs make fights feel mundane and prefer telegraphs carried by physical objects and body motion — [Last Epoch forum](https://forum.lastepoch.com/t/you-have-gone-overboard-with-the-telegraphing/26464) (via search summary)
- Player vs enemy bullets: developers and players report that matching colours between player and enemy bullets hurts readability. One developer regretted making the player bullet glow and look similar to enemy bullets. Another team inverted enemy bullet colours to improve visibility. Advice: don't give different bullet patterns the same sprite or colour, and use distinct shapes per role — [itch.io bullet-hell jam tips thread](https://itch.io/jam/bullet-hell-v/topic/3751351/bullet-hell-tips); [itch.io post](https://itch.io/post/16632227) (practitioner comments, via search summary)
- Background contrast and clutter: dodge-relevant bullets need colours that contrast with the background. Too many background elements make play hard. One team found reducing background stars "really helped with the visibility". Without a "splash"/"pop" on contact, players can't tell whether bullets hit — [itch.io tips](https://itch.io/jam/bullet-hell-v/topic/3751351/bullet-hell-tips); [Game Developer: Anatomy of a Shmup](https://gamedeveloper.com/design/the-anatomy-of-a-shmup) (via search summary)
- Cuphead: bullets "unique to characters and weapons", and top-priority elements stand out from the environment through visual cues — [Super Jump: Creating Clarity in Cuphead](https://medium.com/super-jump/creating-clarity-in-cuphead-b938eabb89f3) (via search summary; the full page returned 403)
- Bullet-hell convention: a tiny (often visible) player hitbox plus highly visible bullets. Touhou's player collider is about 5 px — [AV Club](https://www.avclub.com/what-other-games-can-learn-from-the-bullet-hell-ge); [itch.io tips](https://itch.io/jam/bullet-hell-v/topic/3751351/bullet-hell-tips) (via search summary)
- Enter the Gungeon's readability leans on learned patterns, cover, a dodge roll with i-frames, and "Blanks" that clear all enemy projectiles in the room as a panic button — [Wikipedia: Enter the Gungeon](https://en.Wikipedia.com/wiki/Enter_the_Gungeon) (via search summary). No Dodge Roll statement on bullet colour choices was found.
- Hades II receives player and critic complaints about legibility: attack radii unclear from animation, and a telegraph that doesn't match the hitbox extent. This is a cautionary example that visual density plus a short telegraph-to-impact gap hurts readability — [nex-3: Hades II Has a Legibility Problem](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/); [Steam discussion](https://steamcommunity.com/app/1145350/discussions/0/591769824782233841)

### Inferences
- Dark gothic palette: enemy projectiles should sit at the extremes of value and saturation that the environment never uses, for example hot magenta, pink, or sickly yellow-green cores with a 1 px dark outline plus a bright rim. Environment tiles should be kept in a compressed, desaturated, low-value range. A 1 px dark outline lets a bright bullet read on both dark floors and bright VFX.
- Player shots: use a different hue family, a smaller or thinner shape (streaks or needles vs enemy orbs), lower opacity (about 50 to 70%), and short lifetimes or fade-out, so they recede visually. Enemy bullets get the highest draw layer (Z-index) above player shots and VFX.
- Telegraph vocabulary for top-down: (a) line telegraph, a thin flickering or growing line for lasers and charges; (b) ground decal that fills from the centre outward or edge inward, where the fill completing means impact; (c) a boss glow or flash on the body part that will attack. Keep one colour per meaning (for example red/orange = will deal damage here, purple = parryable or destroyable) and pair each with a distinct shape or animation for colour-blind players.
- Windup lengths: the 250 to 700 ms values above are examples, not standards. A reasonable inferred band is about 400 to 800 ms for big area attacks and about 250 to 400 ms for quick shots once learned, with longer telegraphs in early phases.
- Clutter: cap simultaneous enemy bullets per pattern, despawn off-screen bullets, and keep hit sparks on enemies small and short (a few frames) so they don't mask incoming bullets.

### Gaps
- No primary-source pixel counts for projectile size or outline thickness in Gungeon, Nuclear Throne or similar games.
- No saint11/Pedro Medeiros tutorial on hit flash or impact frames was located via search.
- No Supergiant statement on telegraph design was found. The Hades material is critic or player commentary.
- No sourced numeric bullet-density limits.

## Audio cues for telegraphs

### Takeaway
Telegraphs should be multi-channel: a distinct sound per attack type, plus animation and VFX. A charge-up sound that starts before the visual payoff (the "reverse vacuum" swell) is a recognised pattern. Sound also serves as an accessibility channel, and the guidelines want important cues delivered both visually and aurally.

### Cited Findings
- Charge-up telegraph sequence: gathering particles, a reverse-vacuum sound, a flash, then launch. Telegraphs combine sound effects and voice-over with animation. Boss dialogue can telegraph attacks (Psychonauts' Lungfishopolis boss announces its attacks) — [Mike Stout, Game Developer](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing)
- Sekiro's 危 kanji for perilous attacks pairs a visual symbol with a sound cue that warns the player to watch the readable elements of the enemy — [Kubodera, Game Developer](https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs)
- Xbox guidelines include a dedicated guideline (XAG 103) on "Additional channels for visual and audio cues": important cues should not depend on a single sense — [XAG 103](https://learn.microsoft.com/en-gb/gaming/accessibility/xbox-accessibility-guidelines/103) (title and existence confirmed via search; body not fetched)
- One boss-design doc recommends that each phase transition carry an audio and visual signature associated with that boss. This is a lower-authority document — [Salt & Steel boss design](https://salt-and-steel.pages.dev/docs/15/boss-design) (via search summary)

### Inferences
- Give each boss attack family its own windup sound and keep it identical every time, so players learn it by ear. A rising-pitch or swell sound that ends exactly at the impact frame lets audio "lead" the hit.
- Under hit-stop, Godot audio keeps playing (see above), so impact SFX land on time even during a freeze. That is usually desirable.

### Gaps
- No sourced lead times (ms) for audio before visual. No studio-sourced statements on sound design for Gungeon, Hades or Nuclear Throne telegraphs.

## Boss presentation: intro, health bar, phase transitions, death, reward

### Takeaway
Sourced material is thin here. Useful health-bar patterns are a total bar with the current phase highlighted, segment breaks for a final "last stand", and colour-coded phase bars. Phase transitions benefit from a consistent audio and visual signature. No sourced values for death slow motion or title-card timing were found.

### Cited Findings
- Phase-split health bar (shmup, modelled on Samidare): the top bar shows total HP, and an orange-marked section shows the current phase's HP — [Godot forum: segmented boss health bar](https://forum.godotengine.org/t/how-might-i-implement-a-segmented-health-bar-boss-phases/5845)
- Segment break on the last chunk of health for a "final last-stand", with an optional "bloodied" icon change — [Fantasy Grounds Boss Bar](https://forge.fantasygrounds.com/shop/items/2983/view) (via search summary)
- Colour-coded phase bars, where each depleted bar triggers a transition and the next colour — [Crimson Desert wiki](https://thegameswiki.com/crimson-desert/wiki/boss-strategies/history/a5871f2a-7f66-4e50-b747-9cbe4d538c40) (via search summary); multi-part bosses get separate bars — [Calamity Mod wiki](https://calamitymod.wiki.gg/wiki/Boss_Health_Bar)
- A boss can go invulnerable during a transition and the player must survive before a "superattack" — [Game Developer: Creating Cool Boss Fights](https://gamedeveloper.com/design/creating-cool-boss-fights) (via search summary)
- One developer added a static phase so players could learn the rhythm of a spinning attack before it got harder — [itch.io post](https://itch.io/post/11968834) (via search summary)

### Inferences (not sourced, from general genre knowledge; verify before citing)
- Intro: a short (about 1.5 to 3 s) skippable name card ("Name — Epithet" in a gothic display font), with the camera framing the boss and player input locked or the boss invulnerable. Hollow Knight-style title text is the obvious genre reference. Make it skippable on repeat fights in a roguelite.
- Phase transition: boss invulnerable, a short hit-stop (about 150 ms), a mid-size trauma shake, a body flash or colour shift, a roar SFX, optionally clearing enemy bullets on screen (similar to a Gungeon Blank) so the new phase starts readable, then a brief grace period before the first new attack.
- Death: hit-stop about 200 ms, then Engine.time_scale about 0.2 to 0.3 for about 1 s with chained explosions or a dissolve shader, a max-trauma shake (respecting the slider), clearing all enemy bullets on the kill frame, a lingering corpse or ash, then a reward drop with a distinct pickup sound.
- Health bar: a segmented bar with phase ticks, plus a delayed "damage chunk" trail (a white or red bar lagging behind the real HP) so burst damage reads.

### Gaps
- No sourced guidance found on title-card timing, death slow-motion factor or duration, or reward-moment pacing. Cuphead's "KNOCKOUT!" and Hollow Knight's title cards are well known but were not documented by any fetched source.

## Accessibility for boss fights: reduced flashing, screen-shake toggles, colour-blind-safe telegraphs

### Takeaway
Hard thresholds exist for flashing: no more than 3 flashes per second covering 25% or more of the screen, and transitions to or from red count as flashes. Shake and full-screen effects should be adjustable from 0 to 100%. Telegraph meaning must not depend on colour alone, using shape, pattern or symbol with colour as backup.

### Cited Findings
- Photosensitivity triggers: flashing sequences longer than 5 s; more than 3 flashes in 1 s covering 25% or more of the screen; moving repeated patterns covering 25% or more; static patterns covering 40% or more. A flash is "an instantaneous high change in brightness/contrast … or to/from the colour red". Repeated patterns are more than 8 static or more than 5 moving high-contrast stripes. Never label a setting "epilepsy safe"; describe it, for example as "screen flash effects". Examples: Even the Ocean, Towerfall epilepsy toggle — [Game Accessibility Guidelines: avoid flickering](https://gameaccessibilityguidelines.com/avoid-flickering-images-and-repetitive-patterns/)
- XAG 118 (Photosensitivity) aims to prevent photosensitive seizures and migraines and points to the Harding FPA test — [XAG 118](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/118) (via search summary)
- XAG 117: avoid camera shake, bobbing and motion blur, or provide an option to turn them off. Halo Infinite has 0 to 100% sliders for screen shake, full-screen effects, radial blur and speed lines. Cyberpunk 2077 has an "additive camera motions" setting — [XAG 117](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117)
- Colour: "use colour as a back-up for another means of communicating the information" (text, symbol, pattern, shape). Add signifiers before offering palette swaps. Full-screen colourblind filters are often poorly received. Orange vs blue works for the three most common deficiencies, and adding a lightness difference (light blue vs dark orange) covers edge cases. Some reds look darker to colour-deficient players. Red/green difficulty affects about 8 to 10% of males — [Game Accessibility Guidelines: colour alone](https://gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-colour-alone/)
- Offer a non-colour cue whenever projectile type or danger state depends on colour — [seeles.ai projectile patterns guide](https://www.seeles.ai/resources/blogs/how-to-build-projectile-patterns-for-an-original-game-inspired-by-enter-the-gungeon-with-ai) (lower-authority, via search summary)

### Inferences
- Settings to expose: Screen Shake (0 to 100% slider, multiplied into the trauma-to-offset conversion), Screen Flash Effects (off, reduced or full; reduced replaces full-screen white flashes with a sprite-only flash or a low-alpha vignette), and a hit-stop toggle or scale. Damage numbers on or off.
- Boss phase and death flashes: keep full-screen flashes to a single pulse (not strobing), use low alpha, and avoid red full-screen flashes given the "to/from red" definition. A dark gothic palette with red danger cues makes this a real risk.
- Colour-safe telegraph scheme: pair warm orange "danger" fills with a distinct fill pattern (hatching or animated stripes, kept under the stripe-count thresholds) and cool blue or white "safe" or pickup cues, with a value contrast between them as well as a hue contrast.

### Gaps
- The XAG 118 implementation body (specific luminance thresholds) was not fetched. The GAG thresholds above are the concrete numbers.
- I could not confirm the exact options in Celeste, Hades or Dead Cells menus (screen-shake toggles and so on) from fetched sources.
