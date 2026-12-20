# Procedural / Code-Driven Animation for 2D Pixel-Art Bosses in Godot 4 (C#, Compatibility renderer, target 4.7)

Scope note: Researched 2026-12-20. The Godot "latest" docs pages fetched are banner-labelled as the unstable 4.7 branch. Everything under "Cited Findings" has a source. Everything under "Inferences" is my reasoning or general engineering knowledge, not a sourced claim. Forum posts are anecdotal and marked as such.

## 1. Cutout/puppet rigs in Godot 4 (Skeleton2D, Bone2D, Polygon2D, Node2D hierarchies, RemoteTransform2D) and 2D IK

### Takeaway
Godot 4 still ships Skeleton2D/Bone2D and Polygon2D mesh skinning. The 2D IK modifiers (SkeletonModification2D CCDIK, FABRIK, TwoBoneIK, LookAt, Jiggle) are all still present in the 4.7 docs, but they are flagged "Experimental", have thin docs, and users report bugs, especially when mirroring a character. For a pixel-art boss, a plain Node2D hierarchy of Sprite2D parts driven by C# code (with a hand-written two-bone IK where needed) is the lowest-risk option. Polygon2D skinning bends and resamples the texture, which breaks the pixel grid.

### Cited Findings
- `SkeletonModification2D` (4.7 / latest docs) is a Resource base class for modifications acting on Bone2D nodes in a Skeleton2D, mainly for 2D IK. It carries the note "Experimental: This class may be changed or removed in future versions." It is not marked deprecated. The listed subclasses are CCDIK, FABRIK, TwoBoneIK, LookAt, Jiggle, PhysicalBones and StackHolder — [Godot docs: SkeletonModification2D (latest)](https://docs.godotengine.org/en/latest/classes/class_skeletonmodification2d.html)
- The same Experimental warning appears in the 4.3 docs for SkeletonModification2DCCDIK — [Godot 4.3 docs: CCDIK](https://docs.godotengine.org/en/4.3/classes/class_skeletonmodification2dccdik.html)
- Forum reports (anecdotal): users say the IK docs are sparse, with no examples, and the FABRIK docs are wrong in places. A 2022 post says CCDIK, FABRIK and TwoBoneIK "all seem to be broken in their own peculiar ways" (GitHub #69752, resolution unknown). A user moving from 3.5 says the old cutout IK chains are gone and bones under active IK cannot be posed by hand — [godotforums 34469](https://godotforums.org/d/34469-2d-bones-and-inverse-kinematics); [Godot forum: super simple IK broken on Godot 4](https://forum.godotengine.org/t/super-simple-ik-setup-is-broken-on-godot-4-help/3498)
- Mirroring problems (anecdotal, 2026 threads, Godot 4.6): legs bend the wrong way when a character with a SkeletonModificationStack2D is mirrored, and flipping with `scale.x` flips a LookAt head vertically — [Forum: IK 2D issue when mirroring](https://forum.godotengine.org/t/ik-2d-issue-when-mirroring-a-character-skeletonmodificationstack2d/136656); [Forum: flip a 2D rigged character with IK and LookAt in Godot 4](https://forum.godotengine.org/t/how-do-i-properly-flip-a-2d-rigged-character-with-ik-and-lookat-in-godot-4/136805)
- Official 2D skeleton workflow (4.7 docs):
  - Draw a Polygon2D per part in the UV editor, then add a Skeleton2D with a Bone2D hierarchy. Choose "Overwrite Rest Pose", set each polygon's Skeleton, then press "Sync Bones to Polygon" and paint weights (white = full influence).
  - Add internal vertices where bending looks wrong. The page warns: "Trying to animate bones that bend the polygon will often yield unexpected results."
  - The tutorial does not cover IK, texture filtering or pixel-art deformation.
  — [Godot docs: 2D skeletons](https://docs.godotengine.org/en/latest/tutorials/animation/2d_skeletons.html)
- Third-party IK: the TwistedIK addon has Godot 4 support. Its showcase includes procedurally animated legs for a spider (FABRIK, DuoBoneIK), a dino (FABRIK) and a humanoid (DuoBoneIK) — [TwistedIK2 devlog](https://twistedtwigleg.itch.io/twistedik2/devlog/250654/version-240-and-showcase-project-released). A Godot 4 2D IK walk demo built on "Souperior 2D skeleton modifications" also exists, with source on GitHub, labelled work in progress — [moynilr 2D Procedural/IK walk demo](https://moynilr.itch.io/2d-procedural-ik-walk-demo)
- Godot 4.3 beta 3 included "Physics interpolation: Fix 2D skinning (GH-93368)". This confirms 2D skinning still exists and interacts with physics interpolation — [Godot 4.3 beta 3](https://godotengine.org/article/dev-snapshot-godot-4-3-beta-3/)

### Inferences
- Recommended rig for a pixel-art boss (inference):
  - Build a `Node2D` hierarchy (root > torso > head / arms / weapon / tail segments). Each node holds a `Sprite2D` part cut from the sprite sheet, with pivots set via `Offset` at the joint.
  - Drive positions and rotations from C# in `_Process` (springs, sines, IK), not from AnimationPlayer keys.
  - This avoids the Experimental API and the mirroring bugs. Flipping can be handled by negating x-offsets and angles in your own code rather than with `scale.x = -1`.
- Polygon2D + bones vs separate sprites (inference): weighted Polygon2D deformation stretches and resamples texels across triangles. With nearest filtering this produces irregular "mixel" pixel sizes and wobbling edges. Rigid separate sprites only translate and rotate, so the only artifact is rotation, which section 6 addresses. For pixel art, rigid parts are better. Use Polygon2D skinning only for soft parts (cape, tentacle, slime body) where wobble reads as intended.
- RemoteTransform2D (inference, general Godot knowledge, not fetched this session): it pushes its own global transform onto another node. That is useful for letting a code-driven proxy (for example an IK chain of invisible Node2Ds) drive sprite parts that live elsewhere in the tree, such as on a different z-layer.
- Hand-written two-bone IK (standard math, inference/common knowledge):
  - Inputs: upper length `a`, lower length `b`, target distance `d` clamped to `[|a-b|+eps, a+b-eps]`.
  - Elbow angle via the law of cosines: `cosC = (a² + b² − d²)/(2ab)`.
  - Shoulder angle: `atan2(target) ± acos((a² + d² − b²)/(2ad))`. The ± picks the bend direction; flip it when the boss faces the other way.
  - This is about 15 lines of C#, deterministic, and sidesteps the SkeletonModification2D issues.
- Use FABRIK or a follow-the-leader chain (section 2) for chains longer than two bones (tails, tentacles).

### Gaps
- No official release note was found saying whether SkeletonModification2D changed or was replaced between 4.0 and 4.7. Only the Experimental label is confirmed. GitHub issue #69752's status is unknown.
- The RemoteTransform2D docs were not fetched this session.

## 2. Procedural animation techniques (legs/gaits, tentacles/chains, squash and stretch, springs, idle, look-at, wings)

### Takeaway
A small toolkit covers most boss needs:
- distance-constraint chains (follow-the-leader / FABRIK) for tails, tentacles and serpents
- raycast or target-based foot stepping with alternating leg groups and arc lifts for legged bosses
- a critically or under-damped "second-order dynamics" spring (the t3ssel8r method, with a Godot C# port available) for secondary motion, overshoot and anticipation
- sine-based breathing and bobbing for idle

### Cited Findings
- Chain technique (re-implementations of argonaut's "simple procedural animation technique" video):
  - Each joint is kept a fixed distance from the previous one, and the head follows a path. The body can be drawn as plain circles or rectangles, with no mesh needed.
  - The distance constraint can be applied forwards and backwards along the chain (FABRIK-style).
  — [battesonb: procedural animation write-up](https://battesonb-github-io.pages.dev/2024/11/16/procedural-animation)
- Angle constraints: a PICO-8 snake inspired by argonaut constrains each segment's center to the previous segment's radius, then limits the angle between segments — [Lexaloffle BBS snake demo](https://www.lexaloffle.com/bbs/index.php?tid=151182). Code examples: an Observable notebook with `distanceConstrain` and a `Chain` class ([Observable: procedural animation 1](https://observablehq.com/@real-john-cheung/procedural-animation-1)), and a raylib/C project ([quecot/procedural-animals](https://github.com/quecot/procedural-animals))
- Legged locomotion recipe (Godot 4.5, 3D, but the logic is dimension-agnostic):
  - Each leg has a raycast step sensor. The step destination is the hit point plus velocity (prediction), and a step fires when the distance between destination and current foot target exceeds a threshold. The foot then moves "to the destination in a nice arc".
  - Legs are grouped in diagonal pairs and only one pair moves at a time.
  - Body height is the average of the feet, body tilt comes from the normal computed from the foot targets, and a sine adds hover.
  - The IK is SkeletonIK3D on Marker3D targets, and the script "only cares about moving those markers".
  — [80.lv: IK-driven procedural spider locomotion in Godot 4.5](https://80.lv/articles/ik-driven-procedural-spider-locomotion-in-godot-4-5)
- Second-order dynamics (t3ssel8r, "Giving Personality to Procedural Animations using Math"):
  - Three parameters: frequency f (speed of response), damping z (0 = undamped vibration, 0–1 = settling spring with overshoot, ≥1 = no overshoot), and response r (>1 overshoots; <0 anticipates, moving backward first).
  - Uses a semi-implicit Euler integrator. Stability depends on system frequency vs update frequency.
  — [Hackaday summary](https://hackaday.com/2022/06/30/a-math-based-personality-for-games); [t3ssel8r Patreon write-up](https://www.patreon.com/posts/procedural-video-82487305); [video](https://yt.dorper.me/v/yt/KPoeNZZ6H4s)
- Godot C# port of the method (Andicraft gist):
  - `k1 = z/(π f)`, `k2 = 1/((2π f)²)`, `k3 = r z/(2π f)`
  - Update: `y += dt*yd; yd += dt*(x + k3*xd − y − k1*yd)/k2_stable`
  - Stability clamp: `k2_stable = max(k2, dt²/2 + dt*k1/2, dt*k1)`
  - Defaults: f = 3, z = 0.5, r = 1. The code credits the YouTube video KPoeNZZ6H4s.
  — [Andicraft gist (Godot C# SecondOrderDynamics)](https://gist.github.com/Andicraft/ab605dda924a0321e755abf8f573ebd7)
- Rain World: the slugcat's core is reportedly two spherical body chunks locked at a fixed distance, which lets it tumble and rotate. The creatures are made of "a bunch of points in space" rather than drawn frames, which makes them soft and bendable — [Game Developer: crafting the ecosystem of Rain World](https://gamedeveloper.com/design/crafting-the-complex-chaotic-ecosystem-of-i-rain-world-i-) (as summarized in search results)
- Practical tip (indie, anecdotal): particles, squash and stretch, and flashing indicators can stand in for extra anticipation frames and make the rhythm of cues easier to control — [itch.io post](https://itch.io/post/9316083)

### Inferences
- Boss-part toolkit mapped to techniques (inference):
  - **Breathing/idle:** `torso.Scale = new(1 + A*sin(ωt), 1 − A*sin(ωt))` with small A (0.02–0.05), plus a head bob phase-offset from the torso. Use phase offsets per part for overlapping action. Prefer integer-pixel offsets (round the bob to whole pixels) over scale to stay crisp.
  - **Squash and stretch on attack:** tween scale to (1.15, 0.85) during wind-up and (0.85, 1.2) on release, then return through a spring for follow-through. On pixel art, apply it in a low-res SubViewport or keep it brief so mixels aren't noticed.
  - **Anticipation:** drive a part's target through a SecondOrderDynamics with r < 0. It moves backward before going forward, which is free procedural anticipation.
  - **Look-at/aim:** `head.Rotation = Mathf.LerpAngle(head.Rotation, (target − head.GlobalPosition).Angle(), 1 − exp(−k*dt))`, clamped to a cone. Quantize to 8 or 16 steps if rotation artifacts are visible (section 6).
  - **Tentacles/tails/chains:** follow-the-leader distance constraints, with an optional sine wave added to each segment's target angle for idle sway. Use verlet with gravity for hanging chains. Draw each segment as a small sprite or a circle.
  - **Wings:** rotate the wing sprite around its shoulder pivot with `sin`, using an asymmetric curve (fast downstroke, slow upstroke) via `pow` or a Curve resource. Swap between 2–3 pre-drawn wing frames at the extremes to avoid big rotations.
  - **Legs:** the 80.lv step logic in 2D. Each foot target is a Vector2 on the floor line. When the body moves more than threshold T from a foot's anchor, lerp the foot along a parabola arc over about 0.15–0.25 s, alternating groups. Solve each leg with two-bone IK.
- Use SecondOrderDynamics or simple damped springs per part rather than Tweens for anything that must react continuously to movement. Use Tweens for scripted, one-shot telegraphs where exact timing matters for fairness (section 3).

### Gaps
- No primary transcript or slides were accessed for the Rain World GDC 2016 talk ([video](https://www.youtube.com/watch?v=sVntwsrjNe4)) or David Rosen's GDC 2014 talk, so their specific techniques are not cited in detail here.
- No authoritative written Godot 4 2D spider/legs tutorial was found. Forum users report that the classic tutorials target old Godot versions ([Forum: 2D procedural spider help](https://forum.godotengine.org/t/need-help-with-some-code-for-2d-procedural-animation-of-a-spider/83797)).

## 3. Disney's 12 principles applied to game attack animation (anticipation length vs readability)

### Takeaway
For combat, the principles that matter most are anticipation, staging, timing, exaggeration and appeal. Telegraphs are multi-channel: pose, VFX, SFX and voice. Dark Souls 3 data suggests the warning-plus-strike window should guarantee at least about 340 ms so the player can react, with a readable end pose before the punish window.

### Cited Findings
- A Vigil Games combat designer (Mike Birkhead) lists Anticipation, Staging, Timing, Exaggeration and Appeal as the animation principles designers should care about. Anticipation is the preparatory motion before a big action, and the longer the anticipation, the easier it is to avoid or parry — "which seems intuitive but is not always how it plays out" — [Game Developer: Enemy attacks and telegraphing](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing)
- The telegraph is delivered "via a combination of animation, sound effects, voice-over, visual effects, and sometimes even force-feedback" — [Game Developer: Boss design tips from a combat designer](https://gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)
- Dark Souls 3 attack anatomy:
  - Phases: Opening Pose, Attack Signal, Attack, End Pose, Return. The Opening Pose silhouette should "naturally hint the incoming attack".
  - Attack Signal + Attack "need to have a guaranteed duration of at least 340ms" (shorter only on a few deliberate moves). The hitbox is active for 2–4 frames.
  - End Pose ≥ 240 ms when used as bait, and ≥ 170 ms before Return so the player can confirm the attack ended.
  - Human reaction is modeled as about 100 ms perception + 70 ms cognition + 70 ms motor.
  - Similar opening poses with different durations raise difficulty. Many players learn bosses by sound rhythm.
  — [Game Developer: Anatomy of an Enemy Attack in Dark Souls 3](https://www.gamedeveloper.com/game-platforms/anatomy-of-an-enemy-attack-in-dark-souls-3)
- Readability guidance for top-down bosses: reduce simultaneous secondary effects during wind-up windows so the attack's intent stays clear — [gamineai: telegraph shape language for top-down bosses](https://gamineai.com/blog/enemy-telegraph-shape-language-top-down-boss-fights-fast-visual-consistency-audit-2026) (blog, moderate reliability)
- An excessively long telegraph becomes a "delayed attack" that punishes dodging early, which players distinguish from a fair telegraph — [Steam: Elden Ring discussion](https://steamcommunity.com/app/1245620/discussions/0/3719440044270966891) (community opinion)

### Inferences
- Code-driven implementation of the 12 principles (inference):
  - **Anticipation:** wind-up tween (pull back plus squash), charge glow ramp, and ground telegraph decal.
  - **Staging:** dim or desaturate other VFX and freeze idle bob during the wind-up.
  - **Timing:** encode each attack as a data record (windup_s, active_s, recovery_s) and assert windup + active ≥ 0.34 s for standard attacks.
  - **Exaggeration:** scale the squash and the glow intensity with attack damage.
  - **Follow-through and overlapping action:** spring-driven parts lag the root.
  - **Slow in/slow out:** Tween EaseIn/EaseOut transitions.
  - **Arcs:** move weapon or limb targets along Bezier or parabolic paths.
  - **Secondary action:** cape, tentacles and particles.
  - **Appeal:** a consistent silhouette per attack type.
- For a top-down roguelite, use one consistent telegraph language per attack class (for example a red ground decal for AoE, a white flash for melee and a pulsing glow for projectiles). Keep the timing table in a single C# file so balance changes don't desync visuals.

### Gaps
- No controlled study was found on optimal anticipation length. The 340 ms figure comes from one author's analysis of one game.

## 4. Shader effects for bosses in Godot 4 (CanvasItem): hit flash, dissolve, outline, glow, distortion, palette swap, afterimages, rim light

### Takeaway
All the standard 2D boss effects are CanvasItem fragment shaders and work in the Compatibility renderer:
- Screen texture (for heat haze and distortion) and Glow are supported in Compatibility.
- MSAA 2D, 2D HDR viewports and compute shaders are not.
- `SCREEN_TEXTURE` was removed in Godot 4. Use a `sampler2D` with `hint_screen_texture`.
- Per-node parameters without duplicating materials: canvas_item `instance uniform` is reportedly available since 4.4, but this is not confirmed by official docs. `INSTANCE_CUSTOM` or per-node materials are the fallback.

### Cited Findings
- CanvasItem shader built-ins: COLOR (texture × modulate in fragment), TEXTURE, TEXTURE_PIXEL_SIZE, UV, VERTEX (local in vertex; pass via varying for fragment), TIME (wraps at 3600 s, affected by time_scale), SCREEN_UV. Screen texture: "Removed in Godot 4. Use a `sampler2D` with `hint_screen_texture` instead." Render modes include `unshaded`, `blend_add` and `light_only`. Defining `light()` overrides built-in lighting — [Godot docs: CanvasItem shaders (latest)](https://docs.godotengine.org/en/latest/tutorials/shaders/shader_reference/canvas_item_shader.html)
- Compatibility renderer feature table:
  - Supported: Screen texture, Depth texture, Glow, all 2D rendering features.
  - Not supported: MSAA 2D, 2D HDR Viewport, Compute shaders, Particle trails, Particle SDF collision.
  — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/latest/tutorials/rendering/renderers.html)
- 2D MSAA is only in Forward+/Mobile and does not anti-alias inside nearest-filtered textures or custom shaders anyway — [Godot docs: 2D antialiasing](https://docs.godotengine.org/en/latest/tutorials/2d/2d_antialiasing.html)
- Instance uniforms were introduced in Godot 4.0 (max 16 per shader) — [Godot blog: global and instance shader uniforms](https://godotengine.org/article/godot-40-gets-global-and-instance-shader-uniforms). Community reports conflict for canvas_item: a 4.3-era thread says there are no per-instance uniforms for CanvasItems and people pack data into vertex attributes, while a later reply says 2D instance uniforms were added in 4.4 and the docs were not updated — [Forum: mimic per-instance uniforms for CanvasItem](https://forum.godotengine.org/t/ways-to-mimic-per-instance-uniforms-for-canvas-item-shaders/64971)
- Known techniques and packs:
  - godotshaders.com hosts Godot 4.3 canvas_item recipes: 2D Dissolve with Burn Edge (no noise texture needed), 2D Hit Flash (color, amount, optional pulse), 2D Sprite Outline (width, color, 8-way sampling, softness) — [godotshaders canvas_item tag](https://godotshaders.com/shader-tag/canvas-item); [godotshaders 4.3 listing](https://godotshaders.com/godot-version/godot_version_43/)
  - Free packs: "2D FX Essentials" (nine canvas_item shaders including outline, dissolve, hit flash) — [Godot forum](https://forum.godotengine.org/t/2d-fx-essentials-nine-free-sprite-shaders-for-godot-4-outline-dissolve-hit-flash-shine/145788); Juice Shaders Lite (MIT; hit flash, outline, dissolve) — [Asset Library 5212](https://godotengine.org/asset-library/asset/5212); jrassa/godot-shaders (2D dissolve, outline, palette swap) — [GitHub](https://github.com/jrassa/godot-shaders)
  - Gotchas from a tutorial site: a palette swap compares each pixel against the original palette colors, so it works best with small-palette pixel art and uses a tolerance. Outline shaders resample TEXTURE at other UVs and so ignore modulate. Hit flash is typically `mix(color, flash_color, flash_amount)` with flash_amount tweened from 1 to 0 by script — [gtstu: Godot 4 shader effects](https://gtstu.com/godot-4-shader-tutorial-visual-effects/)

### Inferences
- Effect recipes for a pixel-art boss (inference; standard techniques):
  - **Hit flash:** `COLOR.rgb = mix(COLOR.rgb, flash_color.rgb, flash_amount)`, keeping alpha. Tween flash_amount over about 0.08–0.12 s.
  - **Charge glow/pulse:** add `glow_color * glow_amount * (0.5 + 0.5*sin(TIME*speed))` to rgb. In Compatibility, glow from WorldEnvironment is supported but there is no 2D HDR, so values above 1.0 are clamped (inference from the "2D HDR Viewport not supported" row). Fake bloom with an additive (`blend_add`) duplicate sprite or a soft particle halo.
  - **Dissolve (death or phase change):** compare a noise value (a NoiseTexture2D or a hash of floor(UV/TEXTURE_PIXEL_SIZE) for pixel-sized blocks) against a threshold. Draw a bright edge band, and `discard` below the threshold. Quantizing noise to texel coordinates keeps the dissolve pixel-crisp.
  - **Outline / phase aura:** sample 4 or 8 neighbors at ±TEXTURE_PIXEL_SIZE. The sprite needs ≥1 px transparent padding or the outline is clipped at the quad edge.
  - **Palette swap for phases:** encode palette index in red, or match colors with a tolerance, and look up a palette texture row per phase. Animate the row index for an enraged phase.
  - **Heat haze / distortion:** a separate quad behind or over the boss with `uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;`, offsetting SCREEN_UV by scrolling noise. Snap offsets to whole screen texels to preserve crispness.
  - **Afterimages/trails:** particle trails are not supported in Compatibility (cited), so spawn pooled Sprite2D copies of the current frame every N ms. Tint them, `blend_add`, and fade alpha via Tween. This is cheap and works in all renderers.
  - **Rim light:** without normal maps, approximate it by edge detection (alpha neighbors) biased toward a light direction, or use CanvasTexture normal maps with PointLight2D. 2D lights do work in Compatibility per the "2D rendering features" row, but specific Light2D limits were not checked.
- Performance (inference): each unique ShaderMaterial can break 2D batching. Share one material across boss parts and vary per-part values via instance uniforms (if confirmed on 4.7) or via `modulate`/`self_modulate`, which the shader receives through COLOR.

### Gaps
- No official 4.7 doc confirming `instance uniform` in canvas_item shaders was found. Test `SetInstanceShaderParameter()` on a Sprite2D in the project before relying on it.
- Light2D limits in Compatibility (light count per item, shadows) were not verified.

## 5. Particles: GPUParticles2D vs CPUParticles2D and Compatibility renderer limits

### Takeaway
Godot recommends GPUParticles2D by default. In the Compatibility renderer, particle trails and SDF collision are not supported, and GPUParticles2D does not support physics interpolation. CPUParticles2D has near-feature parity, supports physics interpolation and is fine at boss-scale particle counts, but will get no new features.

### Cited Findings
- "CPUParticles2D is a CPU-driven option with near-feature parity with GPUParticles2D" but has "lower performance when using large amounts of particles", and "may perform better on low-end systems or in GPU-bottlenecked situations". "Going forward there are no plans to add new features to CPUParticles2D". The page recommends GPUParticles2D "unless you have an explicit reason not to". CPUParticles2D exposes the GPU options as node properties "with the exception of the trail settings" — [Godot docs: 2D particle systems (latest/4.7)](https://docs.godotengine.org/en/latest/tutorials/2d/particle_systems_2d.html)
- "Godot currently does not support physics interpolation for GPUParticles2D". The fix is to disable interpolation on the node or convert to CPUParticles2D, which supports it. There is a toolbar conversion in both directions, and GPU to CPU "may" have issues with GPU-only features. Fixed FPS = 0 gives the smoothest simulation — [same page](https://docs.godotengine.org/en/latest/tutorials/2d/particle_systems_2d.html)
- Compatibility renderer: "Particle trails | ❌ Not supported" and "Particle SDF collision | ❌ Not supported" (Forward+/Mobile support both) — [Godot docs: renderers](https://docs.godotengine.org/en/latest/tutorials/rendering/renderers.html)
- 2D physics interpolation was added in Godot 4.3 (GH-88424) to reduce position/camera jitter, and relates to the `rendering/2d/snap/snap_2d_transforms_to_pixel` setting — [Godot 4.3 beta 1](https://godotengine.org/article/dev-snapshot-godot-4-3-beta-1/); [Godot 4.3 release](https://godotengine.org/releases/4.3/)

### Inferences
- Particle uses for a boss (inference):
  - **Telegraph sparks** converge toward the charge point: radial accel negative, or an emission ring with orbit velocity.
  - **Aura:** a slow upward drift with low count (20–60), using square 1–2 px textures with nearest filtering so particles match the pixel grid.
  - **Impact:** a one-shot burst with explosiveness 1.0.
  - **Phase transition:** a large burst plus the shader dissolve.
- If the project uses physics interpolation, prefer CPUParticles2D for particles attached to moving bosses, or set GPUParticles2D `local_coords` so the emitter moves with the parent.
- Trails: build them manually (Line2D with a point history, or pooled sprites) because particle trails are unavailable in Compatibility.

### Gaps
- Whether the trails and SDF-collision "not supported" rows apply to 2D, 3D or both was not stated explicitly. Assume both.

## 6. Keeping pixel art crisp: filtering, pixel snap, rotation/scaling artifacts and fixes

### Takeaway
Use nearest filtering, integer scaling of a low-res base viewport (stretch mode `viewport`, scale mode `integer`) and only the "Snap 2D Transforms to Pixel" setting. Since a January 2024 PR it rounds each CanvasItem position rather than flooring. Rotation and non-integer scaling of pixel sprites create mixels and jaggies. Fixes, best to cheapest:
- pre-rotated or limited-angle frames
- a cleanEdge (MIT, has a Godot .gdshader) or RotSprite-like (Scale2x) shader on rotating parts
- rendering the boss into a native-res SubViewport so every effect resolves to the game's pixel grid

### Cited Findings
- Official pixel art setup: base size such as 640×360, stretch mode `viewport`, aspect `keep`/`expand`, stretch scale mode `integer` ("prevents uneven pixel scaling"). `viewport` mode renders at low resolution, so sprites can't sit at sub-pixel positions. Use `canvas_items` if you need that. Use Exclusive Fullscreen to avoid a 1-px line that can break integer scaling — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/latest/tutorials/rendering/multiple_resolutions.html)
- Snap settings (community, not official doc text): the docs reportedly say to use only Snap 2D Transforms to Pixel. "Snap 2D Vertices to Pixel" was an early-4.0 option reportedly planned for deprecation. Transforms snapping supersedes 3.x "GPU Pixel Snap" — [Forum: difference between the two snap settings](https://forum.godotengine.org/t/difference-between-snap-2d-vertices-to-pixel-and-snap-2d-transforms-to-pixel/78642). A January 2024 PR changed the transforms snap to round each CanvasItem position instead of flooring sprite and camera transforms (as reported in search summary of forum threads) — [Forum: pixel perfection devlog](https://forum.godotengine.org/t/aiming-for-pixel-perfection-in-godot/79368). The setting only affects drawing, not the stored node position — [Forum: Snap 2D Transforms to Pixel](https://forum.godotengine.org/t/snap-2d-transforms-to-pixel/118943)
- Anecdotal jitter reports with snapping:
  - Shaking of moving objects.
  - A 1-px gap next to walls (attributed to flooring before the PR).
  - Vertex snapping distorting curved Line2D.
  - Advice: don't enable both settings, keep zoom/scale integers, use nearest filtering.
  — [Forum: Pixel 2D jittering](https://forum.godotengine.org/t/pixel-2d-jittering/68518); [Forum: CharacterBody2D 1px gap](https://forum.godotengine.org/t/characterbody2d-with-snap-2d-transforms-to-pixel-enabled-causes-1px-gap/897)
- Non-integer scale creates uneven pixels (some duplicated once, others twice). Mixing sprite resolutions ("mixels") leaves "ugly artefacts" — scale everything by the same integer — [Divoom: scale pixel art without blur](https://divoom.com/blogs/setup-ideas/scale-pixel-art-without-blur); [itch.io devlog: chasing a pixel-perfect tail](https://squeakypig.itch.io/unicopia/devlog/787703/a-tale-about-chasing-a-pixel-perfect-tail). Phaser's pixel-art guide advises avoiding scaling, rotating and zooming in pixel-art mode, noting non-quarter-turn rotation degrades the pixels — [Phaser 4 Pixel Art Guide](https://cdn.jsdelivr.net/npm/phaser@4.1.0/docs/Phaser%204%20Pixel%20Art%20Guide/Phaser%204%20Pixel%20Art%20Guide.md)
- cleanEdge (torcado, MIT, 2022): "a pixel art upscaling algorithm for clean rotations".
  - Ships a Godot `cleanEdge.gdshader` (canvas_item).
  - Options: SLOPE (2:1 slopes; otherwise 45° only) and CLEANUP ("if only using for rotation, CLEANUP has negligable effect and should be disabled for speed"), plus uniforms highestColor, similarThreshold and lineWidth.
  - Rotation comes from the normal Godot transform.
  - A commenter says that when sprite pixels are larger than one screen pixel, rendering via a SubViewport + TextureRect/SubViewportContainer works better.
  - An AMD iGPU offset bug was fixed with `size = 1.0/TEXTURE_PIXEL_SIZE; px = ceil(px) - 0.5`.
  — [torcado cleanEdge gist](https://gist.github.com/torcado194/e2794f5a4b22049ac0a41f972d14c329)
- Astropulse's Clean Rotate (Aseprite tool) calls cleanEdge "a massive step up" from RotSprite (vendor claim) — [Clean Rotate for Aseprite](https://astropulse.itch.io/clean-rotate-for-aseprite). RotSprite was originally developed by Xenowhirl — [Sega Retro: RotSprite](https://segaretro.org/RotSprite)
- "RotSprite-Like Algorithm" Godot shader: a canvas_item fragment shader doing a GPU Scale2x upscale (8-neighbor sampling, 4 sub-pixels) so that engine rotation looks cleaner. It has no uniforms. The author calls it "not perfect" but "a lot better than the regular rotation". Stacking other effects requires merging code or using back-buffers — [godotshaders: RotSprite-like algorithm](https://godotshaders.com/shader/rotsprite-like-algorithm-for-cleaner-pixel-art-rotation/). A "Rotate Pixel Art" shader is also listed — [godotshaders: Rotate pixel art](https://godotshaders.com/shader/rotate-pixel-art/)
- Background on pixel-art filtering approaches (sharp-bilinear and similar): [JorenJoestar: pixel art filtering](https://jorenjoestar.github.io/post/pixel_art_filtering); [McGuire 2021 pixel art paper (PDF)](https://casual-effects.com/research/McGuire2021PixelArt/McGuire2021PixelArt.pdf)

### Inferences
- Decision guide for boss parts (inference):
  - **(a)** Parts that only translate (bob, recoil): snap offsets to whole pixels. No artifacts.
  - **(b)** Parts that rotate a little (head look, arm aim within ±30°): either quantize angle to 8–16 steps and accept nearest-neighbor jaggies, or apply the cleanEdge shader with CLEANUP off.
  - **(c)** Parts that rotate freely (spinning weapon, orbiting blades): pre-render 8–16 rotated frames offline with RotSprite or Clean Rotate in Aseprite, then pick the frame by angle.
  - **(d)** Large squash/stretch or scale pulses: render the whole boss into a SubViewport at native game resolution (nearest filter, transparent background). Display it via a TextureRect or Sprite2D at integer scale, so all transforms resolve onto one consistent pixel grid. This eliminates mixels at the cost of one extra viewport per boss.
- If the game already uses `viewport` stretch mode at low base resolution, (d) is effectively built in. Everything is rasterized at base resolution and integer-upscaled, so rotated and scaled sprites never produce mixels (only jaggies). Check the project's Display > Window settings before adding a separate SubViewport.
- Set the default canvas texture filter to Nearest at the project level (`rendering/textures/canvas_textures/default_texture_filter`; exact description not fetched).

### Gaps
- The official ProjectSettings descriptions for `snap_2d_transforms_to_pixel` / `snap_2d_vertices_to_pixel` could not be fetched (the page is 777k characters). The rounding-vs-flooring PR number was not identified. It is reported only via forum summaries.
- No benchmark of the cleanEdge shader cost in the Compatibility renderer was found.

## 7. Using a licensed 4-direction sprite pack (64×64 frames) as a boss: scaling plus code rig/aura/shader

### Takeaway
No source specific to "converting a stock character pack into a boss" was found. General sources agree: scale only by integers (2× or 3×) with nearest filtering and keep the art's pixel scale consistent with the rest of the game, or mixel contrast appears. Distinctness then comes from code layers (aura particles, outline/palette shader, glow, spring-driven secondary parts, telegraph VFX), not from redrawing.

### Cited Findings
- Scale by integer multipliers with nearest-neighbor. Non-integer factors (1.5×, 2.3×) make pixels uneven — [Divoom guide](https://divoom.com/blogs/setup-ideas/scale-pixel-art-without-blur)
- Mixing sprite resolutions produced "ugly artefacts, and resulted in unnecessary contrasts". Advice: scale everything the same amount, or keep scale 1.0 on every sprite — [squeakypig devlog](https://squeakypig.itch.io/unicopia/devlog/787703/a-tale-about-chasing-a-pixel-perfect-tail); [itch.io post](https://itch.io/post/314431)
- Particles, squash and stretch, and flashing indicators can replace missing anticipation frames — [itch.io post](https://itch.io/post/9316083)
- A palette swap works best with small-palette pixel art, which suits recoloring a stock sprite per boss phase — [gtstu shader tutorial](https://gtstu.com/godot-4-shader-tutorial-visual-effects/)

### Inferences
- Practical recipe (inference):
  1. **Scale:** set the boss AnimatedSprite2D scale to (2,2) or (3,3). Accept that its texels are chunkier than the player's: a 2× boss reads as "bigger creature" but is a mild mixel mismatch. To avoid that, render the boss at 1× into a SubViewport and add the code rig there, or accept it stylistically.
  2. **Distinctness via shader:** run the existing pack frames through a palette-swap shader (unique boss palette, plus a phase-2 palette), add a 1-px colored outline and a pulsing rim/glow.
  3. **Presence:** add a shadow ellipse, an aura particle emitter behind the sprite (z_index −1), and an additive "ghost" copy offset by 1 px and slightly larger for a halo.
  4. **Code-driven life on top of frames:** add a breathing scale or y-bob on the root, hit-stop (pause AnimatedSprite2D for 2–4 frames on hit) and hit flash. Add knockback recoil via spring. Attach extra procedural parts drawn separately (orbiting runes, floating weapons, chains or tentacles using the section 2 chain technique) as children.
  5. **Telegraphs:** use the pack's "attack" sheet as the strike. Before it, play the first frame held longer (hold-frame anticipation) with a squash tween, charge glow and converging particles, giving ≥0.34 s of warning (section 3). Use the "hurt" sheet for stagger windows and the "death" sheet plus the dissolve shader for the finale.
  6. **4-direction facing:** choose the direction sheet from the angle to the player, with hysteresis to avoid flicker at 45° boundaries. Procedural parts should use the same facing to pick their offsets.
- Check the asset license for whether derivative recolors and shader modifications are allowed. Most commercial pixel packs allow modification in games, but verify for the specific pack.

### Gaps
- No postmortem or devlog was found that specifically documents turning a stock 64×64 4-direction pack into a boss.

## 8. Examples, postmortems, talks, tutorials and plugins

### Takeaway
The canonical references are:
- Rain World (GDC 2016 Animation Bootcamp, Joar Jakobsson and James Therrien: points-in-space creatures with code-driven limbs)
- David Rosen / Wolfire (GDC 2014 "An Indie Approach to Procedural Animation": very few key poses plus procedural blending, from Overgrowth, Receiver and Black Shades)
- t3ssel8r's second-order dynamics video
- argonaut's chain/constraint video

Godot-specific material for 2D procedural limbs is thin and often outdated. TwistedIK2 and community demos are the main plugin options.

### Cited Findings
- Rain World talk: GDC 2016 Animation Bootcamp by Joar Jakobsson and James Therrien. It covers "what's great (and tough) about implementing procedural animation in games" and is free on the GDC YouTube channel — [Game Developer: Animating Rain World](https://gamedeveloper.com/art/video-animating-i-rain-world-i-and-its-many-squishy-stretchy-creatures); [YouTube](https://www.youtube.com/watch?v=sVntwsrjNe4)
- Rain World's later Watcher DLC also discusses procedural design — [Unity blog: Exploring procedural design in Rain World: The Watcher](https://unity.com/blog/exploring-procedural-design-rain-world)
- David Rosen (Wolfire), GDC 2014 Animation Bootcamp, "An Indie Approach to Procedural Animation": how to use simple procedural techniques to achieve interactive, fluid animation with very few key frames, using examples from Overgrowth, Receiver and Black Shades — [GDC Vault 1020583](https://www.gdcvault.com/play/1020583/Advanced-Animation-with); [Game Developer summary](https://gamedeveloper.com/design/video-an-indie-approach-to-procedural-animation) (note: the page title is mislabelled)
- t3ssel8r "Giving Personality to Procedural Animations using Math" — [Hackaday](https://hackaday.com/2022/06/30/a-math-based-personality-for-games); Godot C# port — [Andicraft gist](https://gist.github.com/Andicraft/ab605dda924a0321e755abf8f573ebd7)
- argonaut-style chain re-implementations — [battesonb](https://battesonb-github-io.pages.dev/2024/11/16/procedural-animation); [quecot/procedural-animals](https://github.com/quecot/procedural-animals)
- Godot plugins and demos: TwistedIK2 (spider/dino/humanoid procedural legs scenes, FABRIK and DuoBoneIK) — [itch devlog](https://twistedtwigleg.itch.io/twistedik2/devlog/250654/version-240-and-showcase-project-released); moynilr 2D procedural IK walk demo (Godot 4, Souperior 2D modifications, WIP) — [itch](https://moynilr.itch.io/2d-procedural-ik-walk-demo); Godot 4.5 3D spider locomotion breakdown — [80.lv](https://80.lv/articles/ik-driven-procedural-spider-locomotion-in-godot-4-5)
- Forum users note a lack of up-to-date Godot 4 2D procedural-legs tutorials — [Forum: dog walk cycle](https://forum.godotengine.org/t/help-making-a-2d-procedural-walk-cycle-for-a-dog/107320); [Forum: 2D spider code help](https://forum.godotengine.org/t/need-help-with-some-code-for-2d-procedural-animation-of-a-spider/83797)
- Shader packs for 2D VFX in Godot 4: 2D FX Essentials, Juice Shaders Lite, jrassa/godot-shaders, and the gdquest-demos/godot-shaders repo — [Forum](https://forum.godotengine.org/t/2d-fx-essentials-nine-free-sprite-shaders-for-godot-4-outline-dissolve-hit-flash-shine/145788); [Asset Library 5212](https://godotengine.org/asset-library/asset/5212); [jrassa](https://github.com/jrassa/godot-shaders); [GDQuest shaders README](https://cdn.jsdelivr.net/gh/gdquest-demos/godot-shaders@main/README.md)

### Inferences
- For a solo developer with no animator, the most transferable lessons are Rosen's (few key poses plus procedural interpolation and springs) and t3ssel8r's (one reusable spring class gives anticipation, overshoot and lag for free). With a stock sprite pack, the pack's frames act as the "key poses", and code supplies the in-betweens and secondary motion.
- TwistedIK2 versions and their 4.7 compatibility should be checked before adoption. Hand-written IK may be simpler than a dependency for a handful of limbs.

### Gaps
- No transcript or slides were retrieved for the Rain World or Rosen talks, so specific techniques (for example Rosen's exact pose-blending or spring setup) are not cited.
- No GDQuest or KidsCanCode Godot 4 procedural 2D animation tutorial was located in this pass.
- No Godot-specific boss postmortem using procedural 2D animation was found.
