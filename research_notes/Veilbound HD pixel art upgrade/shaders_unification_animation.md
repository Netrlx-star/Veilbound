# Shaders, style unification and the sprite animation pipeline for Veilbound (Godot 4.7.2 .NET, Compatibility renderer)

Scope note for the report writer: research done on 2026-12-18. The Godot "stable" docs pages fetched in this session are the **4.8** docs (the 2D lights page and particles page say so). Where 4.8 docs and the project's 4.7.2 may differ, this is flagged. Code snippets in the "Inferences" sections are untested sketches built from the cited APIs, not copied from sources.

Repo facts checked locally (for tailoring): `project.godot` sets a 1280x720 viewport, `window/stretch/mode="canvas_items"`, `aspect="expand"`, and `renderer/rendering_method="gl_compatibility"` (desktop and mobile); no `default_texture_filter` override was found — [project.godot](C:\Users\nsarh\source\repos\CrashOut\Netrlx-star\Veilbound\project.godot). All current visual effects use `CpuParticles2D` (BossBase, ShadowWeaverBoss, BaseEnemy, ConsumablePickup, ItemPedestal, VeilBrokerNPC, AtmosphereGenerator, Room); no `ShaderMaterial`, `AnimatedSprite2D`, `SpriteFrames`, `PointLight2D` or `CanvasModulate` exists yet in `scripts/` — [scripts folder](C:\Users\nsarh\source\repos\CrashOut\Netrlx-star\Veilbound\scripts).

## 1. Palette unification: making several asset packs look like one game

### Takeaway
Godot 4's Compatibility renderer supports everything a 2D unification pass needs: screen-reading shaders, a full-screen post-process quad, and Glow/Adjustments/Tonemapping. That covers palette quantizing, color grading, vignette and similar effects. It lacks 2D HDR, MSAA 2D and the Forward+-only normal-roughness buffer. The strongest unifiers are (1) one pixel density with integer-only scaling, (2) recoloring every pack toward one palette, offline first and with a runtime shader as a safety net, (3) one shared outline/lighting/grading treatment applied to all sprites, and (4) shared 2D lighting (CanvasModulate ambient plus Light2D).

### Cited Findings
**Screen-reading shaders (the basis for grading/quantize post-process)**
- A screen-reading shader declares `uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;` and samples it with `SCREEN_UV`, e.g. `COLOR = textureLod(screen_texture, SCREEN_UV, 0.0);` — [Godot docs: Screen-reading shaders](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
- In 2D, the first node that uses `hint_screen_texture` triggers a full-screen copy to a back-buffer. Later nodes in the same frame do not get a new copy, so stacked screen effects can read stale content — [Screen-reading shaders](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
- A `BackBufferCopy` node can copy a screen region or the whole screen. Placed earlier in tree order, it prevents the automatic copy. Reading outside a copied region gives undefined results — [Screen-reading shaders](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
- Blur for free: with a filter mode that contains `mipmap` in its name, raising the LOD argument of `textureLod` returns a blurred screen ("Godot will automatically calculate the blurred texture for you"). The LOD has no effect without a mipmap filter — [Screen-reading shaders](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
- `hint_normal_roughness_texture` is "only supported in the Forward+ rendering method, not Mobile or Compatibility" — [Screen-reading shaders](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
- Godot 4 removed the old `SCREEN_TEXTURE` built-in. Use a `sampler2D` with `hint_screen_texture` instead (important when porting Godot 3 shaders from godotshaders.com) — [CanvasItem shaders reference](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/canvas_item_shader.html) (via search summary)

**What the Compatibility renderer supports (Godot 4.7 renderer comparison table)**
- Supported in Compatibility: "Screen texture", "Depth texture", Glow, Adjustments, Tonemapping, Fog, SSAO, and "custom post-processing with a fullscreen quad" — [Godot 4.7 docs: Overview of renderers](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html)
- Not supported in Compatibility: "2D HDR Viewport", "MSAA 2D", Normal/Roughness buffer, compute shaders, CompositorEffects, Volumetric Fog, SSR, SSIL, SDFGI. "Color correction LUT" is not mentioned on the page — [Overview of renderers (4.7)](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html)

**Lighting as a unifier**
- `CanvasModulate` "is used to darken the scene by specifying a color that will act as the base 'ambient' color". Without it, lights only brighten an already fully lit scene — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- "Nearest" texture filtering does not make lighting pixelated. The docs suggest a canvas_item shader that uses `floor()` to snap `LIGHT_VERTEX` and `SHADOW_VERTEX` to a grid for pixel-art lighting — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Shadow filter "None" is the fastest and suits pixel art. PCF5 and PCF13 are soft, and PCF13 is the most expensive — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)

**Palette-swap / palette-limiting shaders and tools**
- godotshaders.com "Advanced Palette (Godot 4)": swappable 256-color palettes plus partial or full sprite color cycling, with optional blending between cycle steps — [godotshaders: Advanced Palette (Godot 4)](https://godotshaders.com/shader/advanced-palette-godot-4/) (license not verified)
- "Palette Swap Shader – sampler2D": source colors come from the first row of an image and target colors from later rows, selected by an index. This fits elite/champion variants (row 1 = normal, row 2 = champion, row 3 = elite) — [godotshaders ?p=16294](https://godotshaders.com/?p=16294) (license not verified)
- Others on the site: "Palette Swap using two textures" (commenters say it needed a one-line fix for 4.0), "2 Colour Palette Swap" (a commenter posted a Godot 4 port), and "Palette Swap (no recolor / recolor)" — [palette-swap tag](https://godotshaders.com/shader-tag/palette-swap/), [two textures](https://godotshaders.com/shader/palette-swap-using-two-textures/), [2 colour](https://godotshaders.com/shader/2-colour-palette-swap/), [?p=2281](https://godotshaders.com/?p=2281)
- "Palette swap shader with animation support" by KoBeWi is MIT-licensed, cycles between palette rows, and is listed for Godot 4.4 — [Godot Asset Library #1444](https://godotengine.org/asset-library/asset/1444) (via search summary)
- "Eye Dropper – Palette swapper" uses arrays of colors and was tested with Godot 4.3 — [Asset Library #3601](https://godotengine.org/asset-library/asset/3601); [godotshaders ?p=9656](https://godotshaders.com/?p=9656)
- An itch.io pack "paletteswap-with-luts" exists (details not checked) — [sglmnaz.itch.io](https://sglmnaz.itch.io/paletteswap-with-luts); another repo: [HeartoLazor/godot_palette_swap](https://github.com/HeartoLazor/godot_palette_swap) (not opened)

**Lospec dark-fantasy / gothic palettes**
- "Gothic Bit" by HiroHi: 8 colors, described as dark and moody with a gothic aesthetic, about 12.9k downloads at snapshot — [Lospec tag: gothic](https://lospec.com/palette-list/tag/gothic) (via search summary)
- Lospec "darkfantasy" tag (22 results; the first 10 shown): TY - High Fantasy 40 (40 colors, "suited to dark fantasy"), TY - Forgotten Times 51 (51, retro dark fantasy feel), TY - Old 90s Adventure 16 / 29 (desaturated retro 90s), Forgotten by Matheuszin (128), TY - Disaster Girl 16 / 20 ("meant for dark, depressing artwork"), TY - Distorted Princess 10, Ochre Ruin by Quemis guy (12, "mossy stone and amber fog for dungeon and ruin scenes"), TY - Celestial Sapien 26. Most are by Toby_Yasha — [Lospec tag: darkfantasy](https://lospec.com/palette-list/tag/darkfantasy)
- Other candidates surfaced by search snippets (pages not opened individually): "Lacking64", whose creator aims it at dark fantasy and cosmic horror — [Lospec: lacking64](https://lospec.com/palette-list/lacking64); a gothic-portrait palette by gawrone built around a dominant red ramp and cold blues — [Lospec user gawrone](https://lospec.com/palette-list/user/gawrone); "Desolate Guest" (128 colors, dark fantasy and horror) and "Gothic Temple" by Jude Buffum (stone, ash, faded gold) — Lospec tag pages via search ([gothic tag](https://lospec.com/palette-list/tag/gothic)); "Darkseed 16" under the horror tag — [Lospec tag: horror](https://lospec.com/palette-list/tag/horror)

### Inferences
- **Pixel density first.** Mixing packs drawn at different densities (16 px vs 32 px tiles, characters at different pixel scales) is the biggest "asset-flip" tell, and no shader fixes it. Pick one reference: Veilbound's 32x32 base suggests 32 px tiles and characters about 32-48 px tall. Only accept packs at that density, or ones that become it under integer upscaling (16 px pack x2) with Nearest filtering. Never scale by 1.5x. Never rotate or free-scale pixel sprites except for brief juice. The project has no default texture filter override, and Godot's default canvas filter is Linear (from general knowledge, to verify). Set Project Settings > Rendering > Textures > Canvas Textures > Default Texture Filter = Nearest.
- **Resolution/stretch.** The project uses 1280x720 with `canvas_items` stretch. For crisp pixel art, the usual approach is a low base resolution that divides 1280x720 and 1920x1080 evenly, such as 640x360 (2x/3x), with `viewport` stretch mode and integer scaling. Godot 4.2+ reportedly has `window/stretch/scale_mode = integer` (not verified this session). The alternative is to keep `canvas_items` at 1280x720 and author everything at exact 2x density. This decision affects how big the 32 px sprites read on screen, so make it before buying or choosing packs.
- **Recolor offline, then grade at runtime.** The best quality comes from recoloring each pack to the chosen palette in an editor such as Aseprite, LibreSprite or Pixelorama ("replace color" / "convert to indexed palette"). After that, apply a gentle runtime grade to the whole world layer. A hard per-pixel quantize of HD pixel art (Blasphemous-style, with many colors) usually adds banding. A `strength` mix of about 0.3-0.7 or a large palette (Desolate Guest 128, Forgotten 128) is safer than Gothic Bit's 8 colors.
- **Scene layout for post-process (Compatibility-safe).** World nodes render normally. A `CanvasLayer` (layer 50) holds a full-rect `ColorRect` with the grading/quantize shader, and the UI goes on a higher `CanvasLayer` (layer 100) so the HUD is not quantized. Only one screen-reading node per layer should be needed. If more than one is stacked (vignette + shockwave + quantize), merge them into one shader or put a `BackBufferCopy` in front of each.
- Untested palette-quantize post-process sketch (uses texelFetch on a 1xN palette PNG exported from Lospec at 1x):
```glsl
shader_type canvas_item;
uniform sampler2D screen_tex : hint_screen_texture, repeat_disable, filter_nearest;
uniform sampler2D palette : filter_nearest;      // 1 x N strip, e.g. Lospec "PNG 1x"
uniform int palette_size = 32;
uniform float strength : hint_range(0.0, 1.0) = 0.5;
void fragment() {
    vec3 c = textureLod(screen_tex, SCREEN_UV, 0.0).rgb;
    vec3 best = c; float best_d = 1e9;
    for (int i = 0; i < palette_size; i++) {
        vec3 p = texelFetch(palette, ivec2(i, 0), 0).rgb;
        vec3 d = c - p;
        float dist = dot(d * d, vec3(0.299, 0.587, 0.114)); // luma-weighted distance
        if (dist < best_d) { best_d = dist; best = p; }
    }
    COLOR = vec4(mix(c, best, strength), 1.0);
}
```
- **Shared treatment on every sprite.** Use one "uber" canvas_item shader on all characters (see Q3) so every pack gets the same 1 px outline in a dark palette color (not pure black), the same hit flash, and the same status tints. Add the same blob shadow under every character and the same light direction (Light2D + normal maps, Q2). A per-biome `CanvasModulate` ambient color (cold blue-violet for crypts, amber for ruins, matching Ochre Ruin's "amber fog" idea) does more for cohesion than any single shader.
- **Champion/elite variants.** Move from a plain tint to a palette-row swap: the sampler2D palette-swap pattern with row 0 = base and row 1/2 = champion/elite, plus a pulsing rim/outline color. This keeps the enemy's shading intact while making it clearly distinct.
- With Compatibility lacking 2D HDR, Environment "Adjustments" (brightness/contrast/saturation) is the built-in grading path. A custom full-screen shader is the reliable LUT path. Whether the Environment color-correction LUT works in 2D Compatibility is unverified (see Gaps).

### Gaps
- No authoritative source was fetched for "never mix pixel densities / integer scaling only" (widely stated in pixel-art guides) or for Godot's integer `scale_mode`. Check the Godot "Multiple resolutions" doc for 4.7.
- Whether `Environment.adjustment_color_correction` (the LUT) works for 2D canvas output in the Compatibility renderer is not confirmed. The 4.7 renderer table does not mention LUTs.
- Lospec palette licensing/usage terms were not checked. Individual palettes like Desolate Guest, Gothic Temple and Lacking64 were seen only in search snippets, not opened.
- No source compared the palettes of Blasphemous, Dead Cells or Children of Morta.

## 2. Normal maps for pixel art (tools, quality, CanvasTexture)

### Takeaway
Godot 4 assigns normal and specular maps per sprite through a `CanvasTexture` (diffuse + normal + specular, with specular color and shininess). The official docs point to Laigter as the free, open-source generator: GPL-3.0, Windows/Linux/macOS, with a CLI mode with presets usable for batches. Normal maps only matter where Light2D nodes exist, and Veilbound has none yet, so lighting has to come first.

### Cited Findings
- Normal and specular maps are assigned through a `CanvasTexture` resource on any 2D node, e.g. a Sprite2D: Diffuse > Texture (base sprite), Normal Map > Texture, Specular > Texture, Specular > Color (tints reflections), and Specular > Shininess (low = broad and bright, high = tight highlights, suited to wet surfaces) — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- After enabling normal mapping, lights may look weaker. Raise the light's Height and maybe its Energy. PointLight2D Height "only has a visible effect on surfaces that use normal maps". DirectionalLight2D Height runs from 0.0 (parallel) to 1.0 (perpendicular) — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- The Godot docs recommend Laigter, "a free and open source tool", for generating normal and specular maps — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Laigter generates normal, parallax, specular and occlusion maps and previews the lighting. It is GPL-3.0, builds on Linux, Windows and macOS (Qt 5.14+), is free on itch.io (pay what you want), and has a command-line mode (`--no-gui`, `-n`, `-c`, `-o`, `-p`, `-r` for presets). The README mentions no pixel-art-specific options — [GitHub: azagaya/laigter](https://github.com/azagaya/laigter)
- `LightOccluder2D` polygons can be generated from a Sprite2D ("Create LightOccluder2D Sibling", with Grow/Shrink) or drawn by hand. "SDF Collision" (on by default) adds the occluder to a signed distance field for custom shaders — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Additive sprites are a cheaper alternative to lights for short-lived effects. They cannot cast shadows, ignore normal and specular maps, and look inaccurate in fully dark areas — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- The 2D lights page does not state any Compatibility-renderer limit for 2D lights. The renderer table's light limits (8 omni/spot per mesh) are labeled 3D — [2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html); [Overview of renderers (4.7)](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html)

### Inferences
- **Workflow:** (1) Keep each sprite sheet's layout. (2) Run Laigter on the whole sheet, using the CLI with a saved preset to batch every pack, and save `name_n.png` (and optionally `name_s.png`) with identical dimensions. (3) Create a `CanvasTexture` (diffuse = sheet, normal = `_n`, specular = `_s`). (4) Drive the frames with `Sprite2D.Hframes/Vframes/Frame` from an AnimationPlayer or code. With a single CanvasTexture this avoids having to build per-frame AtlasTextures of a CanvasTexture, whose support was not verified (see Gaps). (5) Add `CanvasModulate` + a few `PointLight2D` (torches, braziers, player lantern, spell projectiles). (6) Use the docs' floor()-snapped `LIGHT_VERTEX` shader to keep lighting on the pixel grid.
- **Quality expectations** (general practitioner knowledge, not sourced this session): auto-generated normals from luminance/height heuristics work well on environment art (bricks, stone floors, pillars, gravestones) and large bosses. On small, busy 32 px characters they often give a "pillow/emboss" look. Apply them at low strength, hand-fix the key ones, or skip normals on small enemies and rely on rim light + outline instead.
- **License:** GPL-3.0 governs the Laigter program. Generated images are normally treated as your own output, but confirm this for the diploma write-up.
- **Shader-based auto normals** are possible: compute a normal in `fragment()` from the alpha/luminance gradient of `TEXTURE` (Sobel on neighbor texels using `TEXTURE_PIXEL_SIZE`) and write it to the canvas_item `NORMAL_MAP` output. It is cheap and needs no extra files, but the quality is lower than Laigter's. Treat it as a fallback for packs without normals.
- A rim-light variant (brighten pixels whose neighbor toward the light is transparent) gives "lit edge" polish without real normals and works without any Light2D. This suits Compatibility and small characters.

### Gaps
- SpriteIlluminator (paid, CodeAndWeb) and Sprite DLight: pricing, features and maintenance status were not verified this session.
- No Godot 4 editor plugin for in-engine normal generation was found or verified.
- No source was found on how well auto-generated normals work for pixel art specifically. The quality notes above are an inference.
- Whether `AtlasTexture` with a `CanvasTexture` as its atlas (needed for per-frame `SpriteFrames` with normals) renders normal maps correctly in 4.7 was not verified. The Sprite2D-hframes approach avoids the question.
- Compatibility-renderer limits on 2D lights per canvas item, and their cost, were not found.

## 3. Ready-made free shaders for Godot 4 (with licenses)

### Takeaway
godotshaders.com lets each submitter pick CC0, MIT or GPL v3, or tag the shader as a "Shadertoy port" that keeps the original Shadertoy license (default CC BY-NC-SA 3.0, non-commercial). Licenses must be checked on each page. Two pages verified this session are CC0: "2D dissolve with burn edge" and "2D Wind Sway". For a vetted bundle, the MIT-licensed "Juice Shaders Lite" (hit flash, outline, dissolve; plain canvas_item; Godot 4.2+) and "Kiln Shader Kit" (20 shaders; MIT; 4.3+; tested on 4.7 but only Forward+ is mentioned) are the strongest finds. Most remaining effects (vignette, chromatic aberration, shockwave, heat haze, fog, status tints) are short canvas_item or screen-reading shaders that work in Compatibility, because the screen texture and full-screen quads are supported there.

### Cited Findings
**Licensing rules on godotshaders.com**
- Submitters choose CC0, MIT, or GNU GPL v3, or a "Shadertoy port" option. A Shadertoy port "does not grant a new license: the original shader's license still applies", and Shadertoy's default is CC BY-NC-SA 3.0. The license covers only the shader code and snippets in the post, not images, videos or assets — [godotshaders.com/license](https://godotshaders.com/license/)
- The site has filter pages by license (e.g. CC0) and by Godot version (4.4, 4.5, 4.6) — [CC0 listing](https://godotshaders.com/shader-license/cc0/page/7/); [Godot 4.6 listing](https://godotshaders.com/godot-version/godot_version_46/)

**Verified individual shaders**
| Effect | Shader | License | Godot 4? | Renderer notes | Source |
|---|---|---|---|---|---|
| Dissolve on death (burn edge) | "2D dissolve with burn edge" by mreliptik; canvas_item; uniforms `dissolve_texture` (noise), `dissolve_value`, `burn_size`, `burn_color` | **CC0** (stated on page) | Uses Godot 4 syntax (`source_color`, `hint_range(...)`) | Plain canvas_item, no screen read. Should run in Compatibility (inference) | [godotshaders](https://godotshaders.com/shader/2d-dissolve-with-burn-edge/) |
| Wind sway (plants, cobwebs, banners) | "2D Wind Sway / Tree & Grass Motion Shader" by Purga; canvas_item; uniforms `wind_strength`, `wind_speed`, thresholds, `scale`. The displacement is a sine on `uv.x` in `fragment()`; the vertex only scales the quad. Hard alpha cutoff despite the "smooth fade" claim | **CC0** (stated on page) | Tagged 4.x | Plain canvas_item | [godotshaders](https://godotshaders.com/shader/2d-wind-sway-tree-grass-motion-shader-2/) |
| Burn/dissolve (alternative) | "Burn/Dissolve" | **CC0** per search snippet ("shader code and all code snippets in this post are under CC0") | not checked | not checked | [godotshaders](https://godotshaders.com/shader/burn-dissolve/) (via search) |

**Candidates found but license/version NOT verified (check each page)**
- Hit flash: "Pixel Hit Flash (2D)", "Hit flash effect", "Flash with modulate preserve" (tags GLES2, GLES3, 4.x), "Hit flash with rhythm patterns" (GLES3), "Simple 2D random Shake & Flash", "Color cycling hit effect" — [godotshaders tag: flash](https://godotshaders.com/shader-tag/flash/); URLs: [pixel-hit-flash-2d](https://godotshaders.com/shader/pixel-hit-flash-2d/), [hit-flash-effect](https://godotshaders.com/shader/hit-flash-effect/), [flash-with-modulate-preserve](https://godotshaders.com/shader/flash-with-modulate-preserve/), [color-cycling-hit-effect](https://godotshaders.com/shader/color-cycling-hit-effect/)
- Pitfall: a forum user reports that with a common godotshaders hit-flash shader (boolean uniform that turns the sprite white while keeping alpha), "Modulate doesn't do anything". That breaks the current tint-based champion colors, so prefer a modulate-preserving variant — [Godot Forum: modulate and shader](https://forum.godotengine.org/t/using-modulate-and-shader-at-the-same-time/134016)
- More dissolve: "2D Burn/dissolve from point (V 1.0)", "2D Burn/dissolve with direction", "Pixelated burn", "Fire dissolve shader" — [from point](https://godotshaders.com/shader/2d-burn-dissolve-from-point-v-1-0/), [with direction](https://godotshaders.com/?p=11958), [pixelated burn](https://godotshaders.com/?p=13632), [fire dissolve](https://godotshaders.com/?p=7257)
- Wind sway alternatives: [wind-sway tag](https://godotshaders.com/shader-tag/wind-sway/)
- Shockwave: "2D Shockwave / Ripple Distortion (Screen-Space, Chromatic Edge)", canvas_item, listed GLES3. Outlines: "2D Sprite Outline (width, color, 8-way, softness)" and "Various Canvas Outlines" (high download count). Exact URLs were not captured; they were found via search on godotshaders.com — [canvas-item tag](https://godotshaders.com/shader-tag/canvas-item)
- Palette swap for elites: see Q1 (Advanced Palette, sampler2D palette swap, KoBeWi MIT pack)

**Bundles (license verified on listing)**
- **Juice Shaders Lite 1.0**: MIT; Asset Library category "Shaders, Godot 4.2"; contains `hit_flash`, `outline`, `dissolve`; "Plain canvas_item shaders"; includes docs and GDScript animation snippets; submitted 2026-06-17; repo github.com/janeduardo19/juice-shaders-lite — [Asset Library #5212](https://godotengine.org/asset-library/asset/5212). Its full (non-free) version reportedly adds shockwave and wind sway — (search summary of the same listing)
- **Kiln Shader Kit 1.0.0** by hopefulsham: MIT code (demo images CC BY 4.0); requires Godot 4.3+ and tested on 4.7; **only Forward+ is mentioned**; 20 shaders, including sprite dissolve, outline, hit flash, pixelate, gradient map, hologram, shine, radial fill, wind sway, plus full-screen glitch, CRT, water and toon; submitted 2026-11-16; repo github.com/jamespadgett/kiln-godot-shaders — [Asset Library #5609](https://godotengine.org/asset-library/asset/5609)
- **2D FX Essentials** by dimensionalmios (Godot Forum, Oct 22 2026): nine canvas_item shaders (outline, dissolve, hit flash, shine, grayscale, tint, pixelate, wind, silhouette); "free for personal and commercial games" but **no named license**; tested on 4.3 and 4.7; the author asks for reports of problems "in Compatibility or on the web"; applied as a plain ShaderMaterial to Sprite2D, TextureRect or AnimatedSprite2D; download at dimensionalmios.itch.io/almios-2d-fx-essentials — [Godot Forum post](https://forum.godotengine.org/t/2d-fx-essentials-nine-free-sprite-shaders-for-godot-4-outline-dissolve-hit-flash-shine/145788)
- **Willosuna 2D Shaders (free sample)**: six free Godot 4 shaders, including a pixel-perfect outer outline of 1 to 8 px; the asset listing was still "In review" — [Asset Library edit #24955](https://godotengine.org/asset-library/asset/edit/24955)

**Glow/bloom in Compatibility**
- The Godot 4.7 renderer table lists Glow as supported in Compatibility, Mobile and Forward+, and "2D HDR Viewport" as not supported in Compatibility — [Overview of renderers (4.7)](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html)
- An older GitHub issue says Compatibility "is also SDR-only in 2D", with glow work tracked in PR #87360 (not guaranteed for 4.3) — [godot#66455](https://github.com/godotengine/godot/issues/66455)
- A developer reports that in Godot 4.4, enabling the "HDR 2D" project setting made the glow threshold behave as expected. That is the Forward+/Mobile path — [itch.io devlog: Finally glowing (Godot 4.4)](https://initdotdev.itch.io/puzzle-crossing/devlog/903593/finally-glowing-with-godot-44)
- Godot 4.7 HDR *display output* is Forward+/Mobile only, "not supported on the Compatibility renderer due to graphics API limitations" — [Godot blog: HDR output arrives in 4.7](https://godotengine.org/article/hdr-output-arrives-in-godot-4-7/)

### Inferences
- **Recommended starter set for Veilbound** (all canvas_item, Compatibility-friendly): Juice Shaders Lite (MIT) for hit flash/outline/dissolve, the CC0 "2D dissolve with burn edge" for death dissolves (and burn status with a low `dissolve_value` animation), CC0 "2D Wind Sway" for cobwebs, banners and dead grass, and a KoBeWi-style palette-row swap for champions/elites. Kiln's shaders are MIT, but because only Forward+ is mentioned, test each in Compatibility before relying on it.
- **Shadertoy-port warning:** do not use "Shadertoy port" entries (often CRT, heat haze, chromatic aberration) without checking the original license. The CC BY-NC-SA default forbids commercial use, which matters if Veilbound is ever sold after the defense.
- **One uber sprite shader** keeps packs consistent and avoids material-swap bugs. Combine an outline (a 1 px, 4-neighbor alpha test using `TEXTURE_PIXEL_SIZE`), a flash (`flash_amount`, `flash_color`), a status tint with pulse (poison = green pulse, frost = desaturate plus blue plus a slight brightness boost, bleed = red pulse, burn = orange noise edge reusing the dissolve noise), and dissolve. Notes: (a) sprites need a 1 px transparent margin around frames or the outline gets clipped by the quad; (b) at the start of `fragment()`, `COLOR` already holds texture × vertex color/modulate, so modify `COLOR` rather than re-sampling and multiplying again (from general knowledge; verify in the canvas_item reference) to keep modulate working; (c) give each enemy its own `ShaderMaterial` instance (`material.Duplicate()` or *Local To Scene*), or every enemy flashes together.
- C# driving pattern (sketch): `var mat = (ShaderMaterial)sprite.Material; mat.SetShaderParameter("flash_amount", 1f); CreateTween().TweenProperty(mat, "shader_parameter/flash_amount", 0f, 0.12f);` The same pattern works for `dissolve` on death (tween 1 to 0 over about 0.5 s, then `QueueFree`).
- **Screen-space effects in Compatibility.** Vignette (a radial darkening on the post-process ColorRect), chromatic aberration (sample `screen_tex` three times with small `SCREEN_UV` offsets per channel), shockwave (offset `SCREEN_UV` radially inside a ring whose radius grows from a C#-set `center`/`time` uniform), and heat haze (offset `SCREEN_UV` by scrolling noise, masked to the area around fire) all rely only on the screen texture, which Compatibility supports. Merge them into one post-process shader or separate them with `BackBufferCopy`.
- **Fog/mist layers:** a large `ColorRect`/`Sprite2D` with a tiling noise texture scrolled by `TIME`, low alpha, on a ParallaxLayer/CanvasLayer above the floor. This needs no screen read and is cheap. **Water/acid pools:** a canvas_item shader scrolling two noise UVs over a tinted texture, with optional `SCREEN_UV` refraction.
- **Bloom in Compatibility:** glow is listed as supported, but without 2D HDR, colors cannot exceed 1.0, so the glow threshold must be below 1 and will also catch bright non-emissive pixels. Cheaper, more controllable alternatives: additive "glow" sprites behind projectiles, runes and eyes (CanvasItemMaterial blend mode Add); PointLight2D with Add blend; or a custom bright-pass using mipmap-blurred `textureLod(screen_tex, SCREEN_UV, 2.0..4.0)` added back where luminance is high.
- **CRT/scanlines** suit a retro look more than the "HD gothic" target. Treat them as optional, as an accessibility toggle at most.

### Gaps
- Licenses for the hit-flash, outline, shockwave, palette-swap and chromatic-aberration pages on godotshaders.com were not opened individually. Each must be checked before use.
- No free, license-verified Godot 4 shader was found specifically for "frozen ice overlay" or "poison bubbling". These likely need custom work (see the uber-shader inference).
- Whether 2D glow via WorldEnvironment actually works in Compatibility in 4.7, and with what threshold behavior, is not confirmed. The renderer table says Glow is supported but does not separate 2D from 3D, and the older issue says 2D was SDR-only.
- Whether `instance uniform` (per-instance uniforms without duplicating materials) is supported in canvas_item shaders in 4.7 was not verified.
- Kiln Shader Kit's Compatibility support and the full (paid) Juice Shaders contents were not verified.

## 4. Animation pipeline in Godot 4 with C# (SpriteFrames, AnimatedSprite2D, Aseprite import, directions)

### Takeaway
For packs delivered as PNG sprite sheets, build `SpriteFrames` in the editor (or at runtime from C# with `AtlasTexture` regions) and play them on `AnimatedSprite2D`. Use `AnimationPlayer` (or Tweens) for combined effects such as shader parameters, scale, sounds and hitboxes. For `.aseprite` sources, use either Aseprite Wizard (MIT, imports to SpriteFrames, AnimatedSprite2D or AnimationPlayer, with one animation per tag) or nklbdev's Importality (MIT, also covers Krita, Pencil2D, Piskel and Pixelorama, and the author recommends it over the older "Aseprite importers"). No built-in Godot Aseprite importer was confirmed.

### Cited Findings
**SpriteFrames API** (stable = 4.8 docs; C# names are PascalCase, e.g. `AddFrame`)
- `add_animation(anim)`, `add_frame(anim, texture, duration = 1.0, at_position = -1)` (-1 appends), `set_frame(anim, idx, texture, duration = 1.0)`, `remove_frame`, `clear`, `clear_all()` ("removes all animations and creates an empty `default` animation"), `duplicate_animation`, `rename_animation`, `remove_animation`, `has_animation`, `get_animation_names` (alphabetical), `get_frame_count`, `get_frame_texture`, `get_frame_duration`, `set_animation_speed(anim, fps)` / `get_animation_speed` — [Godot docs: SpriteFrames](https://docs.godotengine.org/en/stable/classes/class_spriteframes.html)
- Frame duration is **relative**: a frame with duration 2.0 "is displayed twice as long as a frame with a duration of 1.0", and `absolute_duration = relative_duration / (animation_fps * abs(playing_speed))` — [SpriteFrames](https://docs.godotengine.org/en/stable/classes/class_spriteframes.html)
- In the 4.8 docs, `set_animation_loop`/`get_animation_loop` are **deprecated** in favor of `set_animation_loop_mode`/`get_animation_loop_mode` with `LoopMode` = `LOOP_NONE`, `LOOP_LINEAR`, `LOOP_PINGPONG` — [SpriteFrames](https://docs.godotengine.org/en/stable/classes/class_spriteframes.html)

**Aseprite import plugins**
- **Aseprite Wizard** (viniciusgerevini), MIT; Godot 4 branch (Godot 3 branch separate). It imports SpriteFrames resources (standalone too), AnimationPlayer tracks for Sprite2D, Sprite3D and TextureRect, AnimatedSprite2D/3D, static textures (first frame) and tileset textures (as AtlasTexture). Automatic importers handle `.aseprite` files, and inspector docks allow manual import or re-import. Each Aseprite tag becomes an animation (untagged files import as a default animation). It supports forward, reverse, ping-pong and ping-pong reverse, plus loop or no-loop from Aseprite repeat settings and tags. Regex filters can exclude layers, slices can restrict import to a region, and one SpriteFrames per layer is optional. The README has no C# notes and does not show a version number — [GitHub: godot-aseprite-wizard](https://github.com/viniciusgerevini/godot-aseprite-wizard)
- **Importality** (nklbdev), MIT: "a bundle of raster graphics and animations import plugins for Godot 4.x". It imports from Aseprite, Krita, Pencil2D, Piskel and Pixelorama via their command-line tools. The latest Asset Library listing is v0.4.0 (for Godot 4.1, dated 2026-03-23). Setup requires a temp directory in Editor Settings, and the wiki has an Aseprite/LibreSprite setup article — [Asset Library: Importality](https://www.godotengine.org/asset-library/asset/2025); [GitHub: godot-4-importality](https://github.com/nklbdev/godot-4-importality)
- The same author's older "Aseprite importers" (v1.0.0, Godot 4.0) README says "I highly recommend that you use the Importality plugin instead" — [GitHub: godot-4-aseprite-importers](https://github.com/nklbdev/godot-4-aseprite-importers)

**Particles flipbooks (for animated FX sheets)**
- Flipbook particles need a `CanvasItemMaterial` with Particle Animation enabled and H/V Frames matching the texture. The ParticleProcessMaterial "Animation" section then takes effect — [Godot docs: 2D particle systems](https://docs.godotengine.org/en/stable/tutorials/2d/particle_systems_2d.html)

### Inferences
- **Editor vs runtime.** For hand-picked packs, building SpriteFrames in the editor's SpriteFrames panel ("Add frames from sprite sheet", grid slicing) and saving them as `.tres` is simplest and art-directable. Runtime building from C# suits a data-driven enemy roster: one JSON/Resource per enemy that lists sheet, frame size, rows and fps. It fits Veilbound's code-first style.
- Runtime builder sketch (C#; check the loop API against your 4.7 docs, where `SetAnimationLoop(bool)` is the non-deprecated call if `SetAnimationLoopMode` is absent):
```csharp
using Godot;

public static class SpriteSheetLoader
{
    public readonly record struct AnimDef(string Name, int Row, int Count, float Fps, bool Loop);

    public static SpriteFrames Build(Texture2D sheet, Vector2I frame, params AnimDef[] anims)
    {
        var sf = new SpriteFrames();                 // starts with an empty "default" animation
        foreach (var a in anims)
        {
            if (!sf.HasAnimation(a.Name)) sf.AddAnimation(a.Name);
            sf.SetAnimationSpeed(a.Name, a.Fps);
            sf.SetAnimationLoop(a.Name, a.Loop);     // 4.8+: SetAnimationLoopMode(...)
            for (int i = 0; i < a.Count; i++)
            {
                var tex = new AtlasTexture
                {
                    Atlas = sheet,
                    Region = new Rect2(i * frame.X, a.Row * frame.Y, frame.X, frame.Y),
                    FilterClip = true                // stop neighbour-frame bleeding
                };
                sf.AddFrame(a.Name, tex);            // relative duration 1.0
            }
        }
        if (sf.HasAnimation("default") && sf.GetFrameCount("default") == 0 && anims.Length > 0)
            sf.RemoveAnimation("default");
        return sf;
    }
}
// usage: anim.SpriteFrames = SpriteSheetLoader.Build(GD.Load<Texture2D>("res://art/ghoul.png"),
//        new Vector2I(48, 48), new("idle", 0, 6, 8, true), new("run", 1, 8, 12, true), new("die", 4, 10, 14, false));
```
- **4/8-direction selection for top-down.** Godot's +Y points down, so `Vector2.Angle()` grows clockwise on screen. Use aim direction for the torso/facing in twin-stick play, and move direction only for "run" vs "idle". Add a dead-zone and keep the current frame when only the direction changes:
```csharp
static readonly string[] Dir8 = { "e", "se", "s", "sw", "w", "nw", "n", "ne" };
static string Dir8Of(Vector2 v) {
    float a = Mathf.PosMod(v.Angle(), Mathf.Tau);
    return Dir8[Mathf.RoundToInt(a / (Mathf.Tau / 8f)) % 8];
}
// 4-dir packs with a single "side" row: pick "side", then FlipH = v.X < 0.
void PlayDirectional(AnimatedSprite2D spr, string baseName, Vector2 dir) {
    string anim = $"{baseName}_{Dir8Of(dir)}";
    if (spr.Animation == anim) return;
    int f = spr.Frame; float p = spr.FrameProgress;   // keep walk cycle phase
    spr.Play(anim);
    spr.SetFrameAndProgress(f, p);                     // verify availability in 4.7
}
```
- Many free top-down packs ship only 4 directions, or a "side" view plus mirroring. Plan around 4-dir + FlipH for regular enemies and spend 8-dir effort only on the player.
- **Attack timing:** subscribe to `spr.FrameChanged` to enable hitboxes on the "active" frame, and to `spr.AnimationFinished` to return to idle. Use `AnimationPlayer` when one action must sync several properties (sprite animation, `material:shader_parameter/flash_amount`, scale squash, SFX method call, hitbox enable). Godot animates shader parameters by property path.
- **Normal-mapped characters:** use `Sprite2D` (Hframes/Vframes + `CanvasTexture`) driven by an AnimationPlayer `frame` track instead of AnimatedSprite2D (see Q2).
- **Import settings for every pack:** Nearest filter, mipmaps off, `FilterClip` on atlas regions, consistent pivot (feet) via `Offset`/`Centered=false`, and a 1 px transparent margin for outlines.
- **C# projects and editor plugins:** both Aseprite plugins are GDScript editor plugins whose output is engine resources (`SpriteFrames` .tres, AnimationPlayer tracks). Using them in a .NET project should work, but nothing in the sources confirms it, so test it.
- **Aseprite cost:** Aseprite itself is a paid app. LibreSprite and Pixelorama are free, and Importality covers them (LibreSprite setup in its wiki; Pixelorama in the listing).

### Gaps
- Whether Godot 4.3-4.7 has any built-in `.aseprite` importer: none was found.
- Whether Aseprite Wizard requires the Aseprite CLI path is not stated in the README excerpt fetched. It almost certainly does, but this was not verified. Its latest version number was not shown.
- The exact 4.7 SpriteFrames loop API (`SetAnimationLoop` vs `SetAnimationLoopMode` / ping-pong) needs checking against the 4.7 class reference. The fetched page was 4.8.
- `AnimatedSprite2D.SetFrameAndProgress` availability in 4.7 was not verified this session.

## 5. Procedural animation where sheets are missing

### Takeaway
No sources were fetched for this question within the tool budget. The material below is practitioner knowledge, kept as inference. Cheap procedural layers (step bob, lean into motion, squash/stretch springs on hit/land/dash, idle breathing, hover sine for ghosts/wraiths) can make one- or two-frame pack sprites feel animated. `Skeleton2D` + `Bone2D` + `Polygon2D` cut-out rigs suit large bosses where frame-by-frame art is too expensive. Keep pixel art on the grid: round offsets, keep squash subtle and brief.

### Cited Findings
- No sources were gathered in this session for procedural 2D animation, Skeleton2D or squash/stretch. See Gaps.
- Relevant cited constraint: GPUParticles2D does not support physics interpolation, so procedural motion that relies on interpolation should use CPU-side nodes — [Godot docs: 2D particle systems](https://docs.godotengine.org/en/stable/tutorials/2d/particle_systems_2d.html)

### Inferences
- **Layering:** put the sprite under a child `Node2D` ("Visual") whose pivot is at the feet, so scale and rotation never move the collision body. Drive it each frame from velocity and events:
```csharp
public partial class ProceduralBody : Node2D   // parent of the AnimatedSprite2D, pivot at feet
{
    [Export] public float BobAmp = 1.5f, BobFreq = 9f, LeanDeg = 6f;
    float _t; Vector2 _s = Vector2.One, _sv;

    public void Tick(float dt, Vector2 vel, float maxSpeed)
    {
        float k01 = Mathf.Clamp(vel.Length() / maxSpeed, 0f, 1f);
        _t += dt * BobFreq * Mathf.Lerp(0.4f, 1f, k01);
        Position = new Vector2(0, -Mathf.Round(Mathf.Abs(Mathf.Sin(_t)) * BobAmp * k01)); // whole pixels
        Rotation = Mathf.DegToRad(LeanDeg) * Mathf.Clamp(vel.X / maxSpeed, -1f, 1f);
        // damped spring back to scale 1 => secondary motion after Squash()
        _sv += ((Vector2.One - _s) * 300f - _sv * 18f) * dt;
        _s += _sv * dt;
        Scale = _s;
    }
    public void Squash(float a = 0.2f) => _s = new Vector2(1 + a, 1 - a);   // hit, land, dash start
    public void Stretch(float a = 0.2f) => _s = new Vector2(1 - a, 1 + a);  // dash travel, jump
}
```
- **Where to use it in Veilbound:** squash on taking damage (pairs with the existing hitstop), stretch along the dash direction (pairs with afterimages), boss slam anticipation (scale down, then pop), idle breathing (scale.y 1.0 to 1.03 sine), ghost/wraith hover (sine Y + alpha flicker), pickups/pedestal items (bob + slow rotation of a glow sprite), and cobweb/banner/candle-flame sway via the CC0 wind shader (Q3).
- **Secondary motion:** capes, hair, chains and lantern swing can use a spring that lags behind the body (a damped spring on the attachment's rotation driven by body acceleration), or a `Line2D` rope with a few verlet points.
- **Procedural wings/legs:** wings as two sprites rotating on a sine (flap) with an offset phase per wing; spider or insect legs as `Line2D` segments with simple two-bone IK toward ground targets that step when stretched too far. This suits a spider-like or eldritch boss.
- **Skeleton2D/Bone2D:** a cut-out rig (Polygon2D pieces weighted to Bone2D, animated with AnimationPlayer) gives smooth, cheap motion for 3 bosses. Rotating pixel art produces "mixels" (off-grid, distorted pixels). That is acceptable on large HD-style bosses but jarring on small sprites. Rendering into a low-res SubViewport and upscaling with Nearest restores pixel consistency at the cost of setup.
- **Rule of thumb:** frame-by-frame art for silhouette-defining actions (attacks, deaths); procedural for continuous, physics-like motion (bob, sway, recoil, follow-through).

### Gaps
- No sources were fetched for Skeleton2D/Bone2D workflows in Godot 4.7, GDQuest procedural-animation tutorials, or 2D IK (SkeletonModification2D status in 4.x). The report writer should treat this section as unsourced guidance, or the coordinator should commission a quick follow-up search.

## 6. "Juice" visual layers on top of hitstop, screen shake and damage numbers

### Takeaway
The next most visible upgrades are: lights that flash on hits and spells (additive sprites or a short-lived PointLight2D), persistent blood/scorch decals baked into a per-room layer, `Line2D` trails (particle trails are not supported in Compatibility), denser GPU particles for ambient fog/embers, and camera zoom punches on heavy hits or boss phases. Keep `CpuParticles2D` for small bursts (the project's current approach). The Godot docs recommend `GPUParticles2D` generally, but note `CPUParticles2D` will get no new features.

### Cited Findings
- GPUParticles2D uses the GPU and is configured through a `ParticleProcessMaterial` (optionally a custom shader). CPUParticles2D runs on the CPU, has "near-feature parity", and performs worse at large counts. The docs recommend GPUParticles2D unless you have a reason not to, and "there are no plans to add new features to CPUParticles2D" — [Godot docs: 2D particle systems](https://docs.godotengine.org/en/stable/tutorials/2d/particle_systems_2d.html)
- CPUParticles2D converts to GPUParticles2D via the 2D toolbar ("Convert to GPUParticles2D"). Converting back can break GPU-only features. GPUParticles2D does not support physics interpolation (workaround: disable it on the node or use CPUParticles2D) — [2D particle systems](https://docs.godotengine.org/en/stable/tutorials/2d/particle_systems_2d.html)
- Compatibility does **not** support "Particle trails" or "Particle SDF collision" — [Overview of renderers (4.7)](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html)
- Godot 4's Vulkan and GLES3 renderers both support GPU particles. GLES3 is the Compatibility path — [Godot blog: Progress report, state of particles](https://godotengine.org/article/progress-report-state-of-particles/) (via search summary)
- On web exports with Compatibility, the first emission of each GPUParticles2D type can hitch from shader compilation. The usual workaround is to render each effect once (e.g. behind an opaque object) at load — [Godot Forum: particle shader compilation lag](https://forum.godotengine.org/t/handling-particle-shader-compilation-lag-in-godot-4-web-compatibility-renderer/36170) (via search summary)
- A 4.3 bug report covers CPUParticles2D vanishing in HTML5 builds under gl_compatibility — [Godot Forum: CPUParticles2D not running on HTML5](https://forum.godotengine.org/t/cpuparticles2d-is-not-running-on-html5-builds/78273) (via search summary)
- Additive sprites are a faster alternative to lights for short-lived effects (no shadows, normal maps ignored). PointLight2D "Texture Scale": larger lights cost more performance — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Compatibility supports Glow but not the 2D HDR viewport. In 4.4+, a true HDR glow threshold needs the "HDR 2D" setting, which is Forward+/Mobile — [Overview of renderers (4.7)](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html); [itch.io devlog (Godot 4.4 glow)](https://initdotdev.itch.io/puzzle-crossing/devlog/903593/finally-glowing-with-godot-44)

### Inferences
- **Particles:** keep CpuParticles2D for one-shot hit sparks and death puffs (small counts; works with physics interpolation). Move the ambient systems in `AtmosphereGenerator` (dust, embers, fog wisps) to GPUParticles2D if counts grow, and pre-warm each type once when a room loads. Use flipbook textures (smoke, blood splats, sparks drawn as pixel art) via `CanvasItemMaterial` particle animation, so particles match the pack art instead of looking like flat squares.
- **Persistent blood/scorch decals:** per room, add a `SubViewport` sized to the room (transparent background, `RenderTargetClearMode = Never`, `RenderTargetUpdateMode = Always` or `Once` per stamp) whose texture is shown on a `Sprite2D` just above the floor. To stamp a splat, add a random blood sprite (palette-colored, 2-4 variants) to the viewport for one frame, then free it. The cost stays constant however many enemies die. A simpler alternative is a pooled `Sprite2D` list capped at about 200 per room, fading the oldest. Make blood intensity a settings toggle for showcase audiences.
- **Hit light flash:** on hit/crit/spell impact, spawn an additive glow sprite (or a pooled PointLight2D if Light2D lighting is adopted) and tween energy or alpha to 0 over 0.08-0.15 s. Color-code it by damage type, matching the status palette (green poison, orange burn, cyan frost, red bleed).
- **Trails** (Compatibility has no particle trails): a `Line2D` with a width curve and alpha gradient, fed the last N positions, for sword arcs, projectiles and the boss's dash. The existing dash afterimages can be tinted with the uber shader's flash color for a "spectral" look.
- **Camera zoom punch:** a short Tween of `Camera2D.Zoom` (e.g. 1.0 to 1.04 and back over 0.15 s) on heavy hits, boss phase changes and player near-death. With pixel art, keep it brief or snap to integer zoom levels in viewport stretch mode to avoid shimmering. Combine with a single-frame chromatic-aberration pulse or a vignette pulse from the post-process shader when the player takes damage.
- **Status-effect visuals** that sell the systems: poison (rising green bubble particles + green pulse tint), burn (ember particles + burn-edge shader + orange light flicker), frost slow (blue-white tint + desaturation + small ice-shard particles + slowed animation `SpeedScale`), bleed (dripping red particles that leave small decals).
- **Renderer decision for the report:** staying on Compatibility keeps broad hardware and web support, and everything above works there. Switching to Forward+ would add the 2D HDR viewport (real glow thresholds on emissive >1 colors), particle trails, SDF particle collision, and confirmed support for Kiln-style shader kits. The cost is dropping low-end and web targets, with some re-testing. For a diploma demo on a known PC, Forward+ is viable but not required.

### Gaps
- No version was found for when GPUParticles2D became fully supported in Compatibility. The class page and release notes were not checked, and support is only implied by "GLES3 supports GPU particles".
- No sourced tutorial for SubViewport-based persistent decals in Godot 4 was fetched. The approach above is an inference.
- Performance numbers for CPU vs GPU particles in Compatibility were not found.
