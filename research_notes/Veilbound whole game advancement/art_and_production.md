# Art and production for a solo developer

State: 2026-12-24. Web research plus a short look at the project's own files.
Labels: **[P]** primary (developer, official docs, statistics, paper), **[S]** secondary (press, encyclopedia), **[snippet]** = the page was not opened or did not show the text, so the claim rests on a search result, **[O]** opinion (forum, blog). "Own" = read in this repo.
Effort figures in the last part are estimates, not measurements.

## 1. How did small teams get much content from little art?

### Takeaway
The successful small games did not draw more; they made each drawing count several times (layers, tints, shared skeletons, one prop with several skins) and cut what did not fit. Bought art did not stop success, but nothing found proves that players do not mind it. The table shows successes only, so "this is why they succeeded" is not proven.

### Cited Findings

| Game | Team and time | Money or size | What saved work |
|---|---|---|---|
| Vampire Survivors | one person for about a year to early access; friends and hired freelancers from early 2022 | about £1,100 for assets, art and music | bought art pack, low price |
| Rogue Legacy | 5 people, 1 contracted artist; 18 months | just under $15,000 | layered armour, tints, 3 tiles per area |
| Dead Cells | 1 artist for about the first year, then 2 | figures about 50 px tall | 3D figures rendered to pixels, animations and models reused |
| Halls of Torment | 5-person studio | 6 months to a demo, 6 more for the paid version | small plan with a fixed date |
| Cozy Space Survivors (Godot) | 1 person beside a full-time job, about 10 months | about 655 h to release; 1,608 sold in month one, 6,994 in a year | placeholder pack first, simple pixel art, flipbooks |
| Brotato (Godot) | solo developer | demo May 2022, early access Sept 2022, 1.0 June 2023 | feedback from a public demo |
| Tiny Tactics (PICO-8) | 1 person, 3 months at 5-10 h a week | 9 enemy types, 81 levels | every enemy is the player's sprite in other colours |
| Dome Keeper (Godot) | 2 people at the core | began as a 3-day jam game | small loop first |
| Enter the Gungeon | small studio | nearly 300 candidate rooms for stage one | handmade rooms, generated connections |

Sources for the table:
- Vampire Survivors: time, cost, pack [S] — [Wikipedia](https://en.wikipedia.org/wiki/Vampire_Survivors). The creator checked that the pack's sprites were not taken from Castlevania [S, snippet] — [PC Gamer](https://www.pcgamer.com/vampire-survivors-didnt-rip-off-castlevania-sprites-after-all).
- Rogue Legacy: team, layers, tints, tiles [P, by the artist] — [Game Developer](https://gamedeveloper.com/art/the-art-of-rogue-legacy-or-quot-why-less-is-more-quot-). Budget [S on a GDC talk] — [Game Developer](https://gamedeveloper.com/design/video-developing-i-rogue-legacy-i-on-a-budget). 18 months [snippet; the exact source page was not isolated] — [GDC Vault](https://gdcvault.com/play/1020541/contactUs).
- Dead Cells [P, by the artist] — [Game Developer](https://www.gamedeveloper.com/production/art-design-deep-dive-using-a-3d-pipeline-for-2d-animation-in-i-dead-cells-i-).
- Halls of Torment: 6 + 6 months [P, interview] — [Full Cleared](https://fullcleared.com/?p=16901). Team of 5 [P, press text, snippet] — [Game Developer](https://www.gamedeveloper.com/press-release/halls-of-torment-will-release-its-1-0-version-on-steam-this-september-24).
- Cozy Space Survivors [P] — [Simon Schreibt](https://simonschreibt.de/?p=10395).
- Brotato: demo date [P, snippet] — [developer's press page](https://thomasgervraud.com/press/brotato/); releases [S, snippet] — [Wikipedia](https://en.wikipedia.com/wiki/Brotato).
- Tiny Tactics [P] — [postmortem](https://lexaloffle.com/bbs/?tid=55244).
- Dome Keeper: 3-day jam [P interview, headline only] — [Game*Spark](https://www.gamespark.jp/article/2022/10/28/123900.html); team [snippet] — [Game Developer](https://www.gamedeveloper.com/road-to-igf-2023/how-dome-keeper-focuses-on-systems-that-feed-into-one-another).
- Gungeon [reverse engineering, not by the developer] — [Boris the Brave](https://www.boristhebrave.com/2019/07/28/dungeon-generation-in-enter-the-gungeon).

Techniques in detail:
- **Layers and tints.** Rogue Legacy built six armour sets with mixed helmets, chests and shoulders, and showed stronger enemies with tints and layers. Gauntlets and capes were left alone because nobody would notice them — [Game Developer](https://gamedeveloper.com/art/the-art-of-rogue-legacy-or-quot-why-less-is-more-quot-).
- **A place is small.** The same game has four areas; each uses three tiles (back, front, floor) and its own palette. Tables and bookcases are one object with another picture and collision box per area — same source.
- **Reuse shows least on monsters.** The Dead Cells artist reused old 3D parts mostly for monsters and calls it the most useful trick of the workflow. Attacks are strong poses; the effects carry the sense of motion — [Game Developer](https://www.gamedeveloper.com/production/art-design-deep-dive-using-a-3d-pipeline-for-2d-animation-in-i-dead-cells-i-).
- **Its price:** flickering pixels were never fully solved and detail stayed low — same source.
- **Rooms.** Gungeon's rooms are handmade and playtested one by one, then connected by the generator [snippet] — [Wikipedia](https://en.Wikipedia.com/wiki/Enter_the_Gungeon). Each stage has 4 to 8 prepared floor plans, and the generator avoids using a room twice — [Boris the Brave](https://www.boristhebrave.com/2019/07/28/dungeon-generation-in-enter-the-gungeon).

### Evidence against popular opinions
- **"Recolours are lazy; every foe needs its own sprite."** Tiny Tactics tried separate enemy sprites and dropped them because levels became harder to read; hair and jacket colour now show the behaviour — [postmortem](https://lexaloffle.com/bbs/?tid=55244). One tiny game, no measurement. It supports "colour means behaviour", not "colour means more health".
- **"Bought art marks a game as an asset flip."** Bennett Foddy says his own Getting Over It could be called one [snippet] — [GamesBeat](https://gamesbeat.com/in-defense-of-asset-flips-on-steam/). Vampire Survivors used a pack too (above). Against that, developers warn that a well-known pack is recognised [O, snippet] — [Unity forum](https://discussions.unity.com/t/dont-buy-recognizable-asset-store-assets-it-will-be-seen-as-an-asset-flip/928444). These are survivors and opinions; no study was found.
- **"Art is the main cost."** In Cozy Space Survivors about 73% of the logged 655 h went into the engine, about 9% into Blender, 7% into the sprite editor and 8% into testing. These are hours per program, so art work done inside the engine counts as engine time — [Simon Schreibt](https://simonschreibt.de/?p=10395). Store assets are excluded there, and one simple-looking game is no average.

### Inferences
- A new foe is cheap in pictures and expensive in behaviour, warning, balance and tests. The art stock is therefore not what limits this project first.
- Tint, silhouette and behaviour should change together. A tint alone already means "champion" or "status" in this game (own: comment in `shaders/actor_sprite.gdshader`), so a tinted new species would confuse players unless the colour set is separate.

### Gaps
- No reliable development time for Brotato: a fan site says three months to the demo, and an interview with the developer gives no figure — [Xbox Wire](https://news.xbox.com/fr-fr/2024/02/09/entretien-exclusif-avec-thomas-gervraud-brotato-le-jeu-qui-a-de-la-patate/).
- No study was found on how players judge recolours or bought packs.

## 2. What do the asset licences allow?

### Takeaway
Using, changing and shipping CraftPix art inside a game is allowed by the terms as quoted; passing on the files, changed or not, is what is forbidden. So recolours are fine in the game but not in the public repository. The official page could not be opened, so the user should read it once.

### Cited Findings
- The official page [craftpix.net/file-licenses](https://craftpix.net/file-licenses/) answered with error 403. Everything about its text below is second-hand.
- Terms for free products as copied by a user about five years ago: any number of personal and commercial projects, changing the files allowed, selling games allowed, no credit needed. Forbidden: reselling the source files or slightly changed versions, and handing out art so that a user can get usable files from an app [second-hand] — [itch.io post](https://itch.io/post/3844037).
- The seller's own account confirms the core more recently: personal and commercial projects yes, redistributing or reselling the assets no [P, short summary] — [itch.io post](https://itch.io/post/6953364).
- The pack's itch.io page states no licence terms; a player's question whether the art may be used has no answer there — [Yokai pack](https://free-game-assets.itch.io/free-yokai-pixel-sprite-sheets).
- The same terms are said to hold for itch.io downloads; a user objected that the wording only names the CraftPix store [snippet] — [itch.io discussion](https://free-game-assets.itch.io/free-scrolling-desert-backgrounds/comments) (the exact post was not isolated).
- Szadi catacombs: "Public domain and free to use", editing allowed, resale of the original or changed pack not. For open-source use the author answered that it is fine as long as the pack is not resold [P] — [Szadi](https://szadiart.itch.io/rogue-fantasy-catacombs). "Public domain" with a condition is contradictory, as a commenter there notes.
- 0x72 DungeonTileset II: CC0, no credit needed, 16x16 px, version 1.7 with autotiles; no attack and no death animation [P] — [0x72](https://0x72.itch.io/dungeontileset-ii).

### Inferences
- **Recolour at run time** (shader or tint) and nothing new has to be stored. A recoloured PNG is a "changed version": it belongs in `assets/licensed/`, never in git.
- This closes the open point "are recolours allowed" in `own_tech_art_limits.md` as far as second-hand text can.
- The project's `assets/licensed/README.md` also notes a ban on AI training. No page opened here confirms or explains it. Letting a coding agent measure frames is not training a model, but feeding a pack into an image generator or a style model should be avoided.
- Public screenshots and videos of the game are not a transfer of the source files; contact sheets of a whole pack in the repository would be close to one.
- Szadi's answer makes committing that pack defensible, but the present caution costs nothing. Keep it.
- For a jury or a stranger who clones the repo, the picture is the fallback art. A CC0 pack is the only safe way to improve that view, and with no attack or death frames it needs code-drawn swings and the existing dissolve.

### Gaps
- Official CraftPix wording, date, and any difference between free and paid packs. Save a copy or screenshot of the page with the date beside the packs.
- This is a reading of terms, not legal advice.

## 3. In what order should things be built, and what should be cut?

### Takeaway
Build one complete small piece (foe, group, room, place), measure what it cost, and only then make more. Cutting is the usual practice, also for finished parts. Evidence for the term "vertical slice" itself is thin.

### Cited Findings
- 200 postmortems from 1997 to 2019 contain 927 problems: 46% production, 45% management, 9% business. The most frequent types are technical and game design with 11% each. Scope is 7% and feature creep 5% — [Politowski et al., arXiv 2009.02440](https://arxiv.org/pdf/2009.02440) [P].
- Its most common root causes: too few people 49, environment 48, wrong marketing 35, **underestimation 34**, unclear vision 28, **lack of fun 27**, complexity of design 23, missing tools 22 — same paper, table 3.
- The study says scope problems increased in the last decade, while feature creep decreased slightly — same paper.
- **This only partly tempers a popular claim.** Scope (7%), cut features (about 7%) and feature creep (5%) are counted apart; together they are about 19%, more than any single type. "Feature creep is the number one killer" rests on older and smaller data: an earlier study of 20 postmortems put scope, creep and cut features first [snippet] — [arXiv 2001.00491](https://arxiv.org/abs/2001.00491v2). Categories overlap, and postmortems are self-reports of mostly finished games.
- Halls of Torment followed a game that took five years. The lesson was to plan smaller: a fixed six months to a demo that shows the final look, and more content only after the demo was liked — [Full Cleared](https://fullcleared.com/?p=16901) [P].
- Cozy Space Survivors planned 2-3 months, 1-2 ships, 5 quests; it became 10 months, 4 ships, 10 quests. That is 3 to 5 times the time, but for clearly more game: twice the quests, two to four times the ships, and 2 to 4 hours of play instead of 10 minutes — [Simon Schreibt](https://simonschreibt.de/?p=10395) [P]. The game was still well received (99% positive after a month), so growth is not always a failure; without a hand-in date it was affordable.
- Gungeon left out a boss that was already complete because it was not fun, and an enemy that did not work together with others [S, wiki, snippet] — [Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Unused_and_Cut_Content).
- Rogue Legacy cut weapons per class, a three-hit combo and several enemies — [Game Developer](https://gamedeveloper.com/art/the-art-of-rogue-legacy-or-quot-why-less-is-more-quot-) [P]. The studio's aim was "good, but not perfect" — [Game Developer](https://gamedeveloper.com/design/video-developing-i-rogue-legacy-i-on-a-budget).
- Derek Yu (Spelunky): finishing games is a skill of its own, and the last part is regularly underestimated [snippets] — [Game Developer](https://gamedeveloper.com/business/finish-your-game).
- Vertical slice, for: one polished piece instead of a wide shallow game [O, snippet] — [Wayline](https://www.wayline.io/blog/scope-creep-indie-games-avoiding-development-hell). Against: a polished slice hides what the content will cost and makes a team rigid [O, snippets] — [Wayline](https://www.wayline.io/blog/vertical-slices-kill-indie-games-2024), [Grumpy Gamer](https://grumpygamer.com/vertical_slice). The same blog argues both sides.

### Inferences
- This game is past the question whether its core works. A slice here means one new piece of content through all steps, as a **price tag**: hours, tests, broken seeds.
- From today to 4 January there are about 11 days. An agent writes code fast; the user's judgement in play is the narrow point (the vault already lists several things nobody has judged). A new content batch should therefore never be larger than what the user can play in one evening.
- The hand-in date is unknown, so every step must leave a finished game. No step may need the next one to make sense.
- If an estimate of the user feels right, plan double. This is a rule of thumb (not proven): the one measured case here ran to 3-5 times, but its scope grew as well.

### Gaps
- No data on solo developers with coding agents was searched for or found in this work.
- No GDC source on vertical slices was opened.

## 4. What costs time on weak integrated graphics?

### Takeaway
On a weak chip the likely limit of this game is pixels, not draw calls: full-window colour grade, lights and shadows, drawn at window resolution. That is an inference; nothing replaces a measurement on a school laptop.

### Cited Findings
- **How common:** in Valve's survey for November 2026 the integrated Intel and AMD entries add up to about 9% (Iris Xe 1.77%, the two largest UHD entries 1.24% and 0.71%, AMD Radeon Graphics 1.70%, 0.97% and 0.51%, and nine small ones) — [Steam](https://store.steampowered.com/hwsurvey/videocard/) [P]. My sum; unclear names such as "Intel(R) Graphics" (0.61%) are left out. Steam users are players; school laptops surely have a higher share.
- **Renderer:** Compatibility is meant for old and weak hardware and has a low base cost but a high cost when scaling up. No compute shaders, no HDR in 2D, no MSAA in 2D. Glow is listed as supported — [Godot docs](https://docs.godotengine.org/en/latest/tutorials/rendering/renderers.html) [P].
- **Batching:** Compatibility has joined 2D draws since 4.0; the other renderers followed in 4.4 dev 3 [P, snippet] — [Godot blog](https://godotengine.org/article/dev-snapshot-godot-4-4-dev-3/). Changes of texture or material break a batch [docs for 3.x, may differ] — [Godot 3.5 docs](https://docs.godotengine.org/en/3.5/tutorials/performance/batching.html).
- **Pixels:** transparent areas are paid for even when covered later; several texture reads per pixel are expensive; post-processing should be tested on different hardware. Test: compare a tiny window with a large one, V-Sync off. If the tiny one is much faster, pixels are the limit — [Godot docs](https://docs.godotengine.org/en/latest/tutorials/performance/gpu_optimization.html) [P].
- **Resolution:** stretch mode `canvas_items` draws at window size; `viewport` draws at base size and scales up, which can save work but loses sub-pixel movement — [Godot docs](https://docs.godotengine.org/en/latest/tutorials/rendering/multiple_resolutions.html) [P].
- **Screen reading:** the first node that reads the screen triggers one copy; later ones share it. `BackBufferCopy` forces another, whole or for a region — [Godot docs](https://docs.godotengine.org/en/latest/tutorials/shaders/screen-reading_shaders.html) [P].
- **Lights:** larger lights cost more. Shadow filter none is fastest and is recommended for pixel art, PCF13 is the most expensive; PCF5 lies between. Additive sprites are recommended as a faster substitute for short effects — [Godot docs](https://docs.godotengine.org/en/latest/tutorials/2d/2d_lights_and_shadows.html) [P].
- **A real case:** Intel UHD 620 with Godot 4.4.1 froze for about 90 s with one large compressed texture; a small one cured it. File size says nothing about memory use — [Godot forum](https://forum.godotengine.org/t/poor-performance-godot-4-4-2d-compatibility/116701) [O, one user, Linux].
- **Shader compiling** can be slow in Compatibility and differs by device [snippet] — [Godot issue 86731](https://github.com/godotengine/godot/issues/86731).
- **Processor side:** in Cozy Space Survivors real physics bodies for foes and bullets limited the number of foes; pooling removed stutter — [Simon Schreibt](https://simonschreibt.de/?p=10395) [P].

### What the project already does (own)
- 1280x720 base, `canvas_items`, `gl_compatibility` (`project.godot`). A full HD window is therefore 2.25 times the pixels of the base, not a free enlargement.
- `shaders/world_grade.gdshader`: one screen read over the full window, no blur. This is the cheap kind, but in normal graphics it is paid every frame.
- `GraphicsQuality.cs`: Low graphics hides optional effects, **the colour grade included** (`Game.cs`, `AddWorldGrade`), and switches light shadows off; a comment there says the torch lights go off too. Shadow filter is PCF5 (`RoomLighting.cs`).
- `EffectWarmup.cs` already covers the compile hitches.

### Inferences
- Order of suspects on a weak chip: window resolution, colour grade with its screen copy, number and radius of lights, shadows, large transparent sprites. New foes and tiles hardly add to these if they share sheets and materials.
- A palette shader with one more texture read on small sprites is cheap; a second full-screen effect is not. Many different materials are a batching risk; whether per-node shader values break a batch in this version was not settled, so compare the draw-call counter before and after.
- Glow and normal maps are poor value here: extra passes or reads for a look the additive sprites already give.

### Gaps
- No published numbers were found for a comparable Godot 4 game on UHD graphics, nor for the cost of the screen copy there.

## 5. What this means for a game like ours

Sorted by value against effort. Effort: S = up to a day, M = 2-4 days, L = a week or more, tests included; these are guesses to be corrected after the first item.

| # | Do | Value | Effort | Why, and what to watch |
|---|---|---|---|---|
| 1 | **Measure one weak laptop** in a full fight, V-Sync off: full HD against a 1280x720 window, Low graphics on and off (Low also drops the colour grade) | very high | S (10 minutes of the user's time) | the window test names the cause (part 4). Until then, no optimising |
| 2 | **One complete slice:** Swordsman_lvl1 or lvl2 as a humanoid foe with its own behaviour, one authored group, a few new layouts; write down the hours | very high | S-M | art, view and pixel size fit and are already on disk; it replaces a guess with a price |
| 3 | **Unlock what is drawn:** spike trap (5 states), chests, doors, a second real floor from the undead or Szadi pack | high | S each, tileset M | a Rogue Legacy area is 3 tiles, a palette and re-skinned props. Bullets must stay readable on the floor |
| 4 | **Small enemy catalog and encounter templates** before the third new foe | high | M | behaviour is the expensive part; shared data makes the later ones cheaper. Seeds change once, so do it early and in one go |
| 5 | **Give the fly and the turret their own silhouettes** with code-drawn parts (wings; stone base and eye) | high | S | today three kinds look like slimes; fewer look-alikes help more than a seventh kind |
| 6 | **Variants with a rule:** new colour + one silhouette part + one changed behaviour | medium-high | S each | palette at run time, colours apart from champion and status tints. A variant with only more health is not worth its test |
| 7 | **Many handmade rooms rather than cleverer generation** | medium-high | S per batch | plain grid data; each room checked by a path test. Gungeon's nearly 300 is a studio's number, not a goal |
| 8 | **Licence housekeeping:** the user opens the CraftPix page once and stores the text with a date; no changed PNGs in git | medium | S | removes the only legal doubt before hand-in |
| 9 | **A mini-boss from an unused figure** (tengu, commander), original design on the existing boss base | medium-high | L | only after 1-4. Mind the finer pixel grid; blade and ranged heroes both need a fair fight, and no dash on Normal |
| 10 | **Cheap mode for weak chips**, only if 1 asks for it: Low already drops grade, shadows and torches, so what is left is switching Low on by itself after slow frames, then a lower render resolution | depends on 1 | S; resolution M | `viewport` mode changes movement, text and mouse precision, so it is the last step |
| 11 | **CC0 fallback art** for the public clone | low-medium | M | useful only if someone will judge the repository without the packs. The 0x72 pack lacks attack and death frames |

**Leave out for now**
- A 3D-to-pixel pipeline as in Dead Cells: it pays off over years and many figures, and seven unused figures are already here.
- New packs: about 104 of 1,183 pictures in stock are used (`own_tech_art_limits.md`).
- Glow, normal maps, a second full-screen shader, a true 640x360 base.
- A ninth hero: it needs a server change and more balance work, while foes and rooms need neither.

**Working rules that follow**
1. One batch = what the user can play in an evening. Next batch only after that evening.
2. Every batch ends in a build that could be handed in.
3. A new foe must pass three questions: seen apart from others in grey? asks something new of the player? works in a group? If not, cut it, even when finished.
4. Take the first estimate times two (rule of thumb); after the slice, use its real hours.
5. Fix a stop date for new content once the hand-in date is known, and keep the time after it for play tests and bugs.

**Suggested order for the days to 4 January:** 1 and 5, then 2, then 4, then 3 and 7 as far as time allows. 9 is the first thing to drop.

**Least certain:** the official CraftPix wording, including the ban on AI training; all effort figures; the claim that pixels are the limit; how players see recolours (one small game only).

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off. 10 claims were tested against their sources.

**Held**
- Rogue Legacy: five people, six armour sets, four areas with three tiles each, tints for stronger enemies, just under $15,000. The 18 months remain a snippet.
- Dead Cells: one artist for about a year, then two; figures 50 px tall; reuse mostly on monsters; flicker never solved.
- Cozy Space Survivors: 655 hours, the split by program, 1,608 and 6,994 copies, 99% positive after a month.
- Halls of Torment: six months to a demo, about six more to the paid version, after a five-year game.
- Postmortem study: 200 postmortems, 927 problems, 46 / 45 / 9%, and the root-cause counts in its table 3 (read in the PDF).
- Gungeon: nearly 300 rooms for stage one, 4 to 8 plans per stage, no room twice (by a third party who studied the game's code).
- Godot: Compatibility has no 2D HDR, no 2D MSAA and no compute shaders, but it has glow; additive sprites are much faster than lights.
- 0x72 pack: CC0, 16x16, version 1.7, no attack or death frames. Szadi: editing and open-source use allowed, resale not.

**Corrected**
- "Twice the content" for Cozy Space Survivors was too low, so it is weak support for "plan double".
- Scope problems are a bigger group in the postmortem study than the single percentages suggest.
- The share of integrated graphics is about 9%, not 8.4%, since small entries had been left out.
- The team size of Vampire Survivors over time.

**Not proven**
- CraftPix terms: the official page refused access again (403). Staff posts confirm commercial use and no redistribution. The right to change files rests on one user's copy, and nothing found confirms or denies the ban on AI training. The user should read the page once.
- That pixels are the limit on weak chips; that recolours are accepted by players; every effort figure.
- Not checked again: entries marked [snippet], Tiny Tactics, and the Godot forum case.
