# Godot 4 (4.3-4.7) 2D lighting and pixel-art rendering setup for Veilbound

Scope note for the report writer: Veilbound is on Godot 4.7.2 .NET, `gl_compatibility` renderer, base 1280x720, `canvas_items` / `expand`, no lights or shaders (confirmed in the repo's `project.godot`, lines 27-30 and 121-122). As of this research (Dec 2026) the docs.godotengine.org "stable" branch is **Godot 4.8**, so most official-doc citations below come from the 4.8 pages. Nothing found suggests the 2D lighting or stretch behaviour changed between 4.7 and 4.8, but where a point is version-sensitive it is marked.

## 1. 2D lighting features and what each renderer supports (Compatibility vs Forward+ vs Mobile)

### Takeaway
All the core 2D lighting nodes work in the Compatibility renderer: PointLight2D, DirectionalLight2D, CanvasModulate, LightOccluder2D shadows, light and cull masks, and normal/specular maps through CanvasTexture. Godot caps lights at 16 per draw call (per sprite or tilemap quadrant) and 256 per viewport on desktop, in every renderer. Compatibility has had glow since 4.3, but the glow controls are reduced. Compatibility cannot use 2D HDR or MSAA 2D, so very bright "over 1.0" glow needs Forward+ or Mobile.

### Cited Findings
**Nodes and properties (official 2D lights doc, 4.8 stable)**
- The node set: CanvasModulate gives the ambient colour wherever no light reaches. PointLight2D is an omni or spot light driven by a texture. DirectionalLight2D is sun or moon light. LightOccluder2D casts shadows from a polygon and can be a standalone node or part of a TileMapLayer. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- PointLight2D: the texture's size sets the light's size, and alpha is needed only for Mix blend. Offset moves the texture but not the shadows. Texture Scale multiplies the size. Height is a virtual height that only affects normal-mapped surfaces. A GradientTexture2D with Radial fill gives a procedural falloff. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- DirectionalLight2D: Height runs from 0.0 to 1.0 and does not affect shadows. Max Distance culls shadow casters beyond that many pixels from the camera centre, and Camera2D zoom is ignored. Directional shadows are always infinitely long. For finite shadows, turn shadows off and read the 2D SDF in a custom shader. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Common Light2D properties: Blend Mode is Add (default), Subtract (negative lights) or Mix. Range covers Z Min/Max, Layer Min/Max and Item Cull Mask; the Item Cull Mask picks which nodes receive light, based on their light mask. Shadow > Item Cull Mask picks which occluders cast shadows, based on the occluder's Occluder Light Mask. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Shadows: Shadow Filter can be None ("blocky, pixel-art friendly"), PCF5 or PCF13. Filter Smooth softens PCF and can band at high values. Shadow Color tints shadowed areas. "Create LightOccluder2D Sibling" on a Sprite2D generates occluders. LightOccluder2D "SDF Collision" is on by default and costs nothing unless a shader reads the SDF. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Normal and specular maps: assign a CanvasTexture to the node's texture, with Diffuse, Normal Map and Specular (texture, colour, shininess) slots plus per-texture Filter/Repeat overrides. After enabling normal maps, raise the light's Height and possibly its Energy. The doc suggests Laigter for generating the maps. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- The page has no renderer-specific notes, no light-count limits and no `rendering/limits` settings. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)

**Renderer support**
- In the official renderer comparison, "2D rendering features" is ✔ for Compatibility, Mobile and Forward+. For 2D games, both Mobile and Forward+ carry the note "Compatibility is usually good enough for 2D". — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- Same table: **2D HDR Viewport ❌ in Compatibility**, ✔ in Mobile and Forward+. **MSAA 2D ❌ in Compatibility**, ✔ in the others. Glow, Tonemapping, Adjustments and "custom post-processing with fullscreen quad" are ✔ in all three. CompositorEffects are ❌ in Compatibility. The page has no rows for 2D lights or 2D shadows. — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- The Godot team's OpenGL status article (Dec 2022, pre-4.0) said "all planned 2D features and most basic 3D functionalities are now supported by the OpenGL 3 renderer". It also said they "prioritized the 2D rendering engine" and expected most OpenGL users to be making 2D games. Its list of missing features was 3D only. — [Godot blog: Status of the OpenGL renderer](https://godotengine.org/article/status-of-opengl-renderer)
- **Per-item light cap:** clayjohn (Godot rendering maintainer) said: "The limit of 16 is per draw call ... only 16 can be visible on the same sprite". The per-viewport limit is "256 lights on desktop and 64 on mobile". For tilemaps "the limit is per Tilemaps quadrant". Asked whether the cap can be raised, he answered "No". The same light code exists in both the Compatibility and RD renderers. — [GitHub issue #90905](https://github.com/godotengine/godot/issues/90905)
- Forum users variously put the cap at 15 or 16 and describe lights beyond it being ignored or flickering. A proposals discussion says it cannot be exposed as a project setting. — [Godot forum: working around 2D light limitations](https://forum.godotengine.org/t/working-around-godots-2d-light-limitations-for-a-dark-game/81311); [godot-proposals discussion #9336](https://github.com/godotengine/godot-proposals/discussions/9336)

**Glow, HDR and post-processing in 2D**
- Compatibility glow arrived in 4.3. The 4.3 release notes call Compatibility "feature complete" and list MSAA (3D), resolution scaling, glow, ReflectionProbes, LightmapGI, adjustments and colour correction. — [Godot 4.3 release notes](https://godotengine.org/releases/4.3/)
- The glow implementation is PR #87360, merged 20 Feb 2024 for 4.3. It uses a dual-filter blur and simple blending to stay cheap on mobile. The author noted that "2D rendering caps the values so glow requires some bloom or a lower hdr threshold". Calinou found that Canvas background mode plus glow gave a black viewport; the author pushed a fix, but the thread has no final retest. The author also said glow on a transparent-background viewport only works with HDR. — [GitHub PR #87360](https://github.com/godotengine/godot/pull/87360)
- The docs say Compatibility glow "uses a different implementation" that is "optimized to run on low-end devices and is less flexible". The inspector hides Levels, Normalized, Strength, Blend Mode, Mix, Map and Map Strength. The glow Upscale Mode only works in Forward+ and Mobile. — [Godot docs: Environment and post-processing](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html)
- The docs describe two ways to get 2D glow:
  - HDR 2D: Rendering > Viewport > HDR 2D, then restart the editor. Available "when using the Forward+ and Mobile rendering methods". It allows overbright Modulate/Self Modulate values to pick what glows.
  - No HDR: set the Environment background mode to **Canvas** and lower Glow HDR Threshold so normal pixels glow. Keep UI on a CanvasLayer above "Canvas Max Layer".
  
  — [Godot docs: Environment and post-processing](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html)
- HDR 2D side effects: it moves 2D to linear colour space, so "alpha blending will change". Low-opacity sprites look stronger and fonts may look bolder. `canvas_item` shaders need the `source_color` hint on colour samplers. — [Godot docs: Environment and post-processing](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html)
- `Viewport.use_hdr_2d` (default false) means "2D rendering will use a high dynamic range (HDR) RGBA16 format framebuffer". `msaa_2d` "has no effect on shader-induced aliasing or texture aliasing". — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html)
- **Conflict:** PR #87360's description says it also turns on the 2D HDR viewport setting in Compatibility, using an RGBA16F buffer as an sRGB approximation. The current renderer table says "2D HDR Viewport: ❌ Not supported" in Compatibility. — [GitHub PR #87360](https://github.com/godotengine/godot/pull/87360) vs [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- A forum user on a 4.6 dev build reported that glow levels cannot be adjusted in Compatibility "for performance reasons". This is consistent with the hidden properties above. — [Godot forum: How can I adjust hdr2D glow size?](https://forum.godotengine.org/t/how-can-i-adjust-hdr2d-glow-size/128616)
- Godot 4.7 adds **HDR display output** on Windows, macOS, iOS, visionOS and Linux (Wayland) for "both 2D and 3D scenes". The 4.7 page also says the new nearest-neighbour 3D scaling "does not affect 2D rendering". — [Godot 4.7 release notes](https://godotengine.org/releases/4.7/)

**SDF**
- `Viewport.sdf_scale` defaults to 50% resolution and `sdf_oversize` to 120% of the viewport. The 2D SDF also drives GPUParticles2D collision. — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html)

### Inferences
- Lights, shadows, masks and normal maps need no renderer change for Veilbound. Compatibility covers them.
- The 16-lights-per-item cap matters most for big items like floor TileMapLayers. Keeping the TileMapLayer rendering quadrant small, or splitting floor layers, avoids hitting it. This follows from clayjohn's "per Tilemaps quadrant" remark.
- In Compatibility, glow is only realistic as "lower the HDR threshold" glow, so bright pixels and white-ish projectiles bloom. True overbright (modulate > 1) glow needs Forward+ or Mobile with HDR 2D.

### Gaps
- No official doc confirms that 2D glow with Canvas background works correctly in **4.7** Compatibility. The PR fix was not retested in the thread. A 10-minute in-editor test is recommended.
- The PR vs docs conflict on HDR 2D in Compatibility is unresolved. Trust the docs table (not supported) unless a test proves otherwise.
- Not verified: the exact descriptions of `rendering/2d/shadow_atlas/size` and of the 2D batching settings (`rendering/2d/batching/*`). The ProjectSettings page was too large to read the rendering section.
- Unclear whether 4.7 HDR display output works in Compatibility. It is probably irrelevant for school PCs without HDR monitors.

## 2. Performance of many 2D lights and shadows on integrated GPUs, and cheaper tricks

### Takeaway
Godot publishes no official "max lights" number for integrated GPUs. Cost scales with screen area covered, the shadow filter (PCF13 is the expensive one) and the 16-lights-per-item cap. The official doc itself points to additive-blend sprites (CanvasItemMaterial, Blend Mode Add) as the "much faster" option for most glows. On weak laptops, reserve real Light2D nodes, especially ones with shadows, for a handful of important sources.

### Cited Findings
- "Larger lights have a higher performance cost as they affect more pixels on screen." — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- "PCF13 should only be used for a few lights at once due to its high rendering cost." — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- "Additive sprites are much faster to render, since they don't need to go through a separate rendering pipeline." Setup: a Sprite2D with a CanvasItemMaterial set to Blend Mode Add, animated with AnimatedSprite2D or AnimationPlayer. Downsides: inaccurate blending, no shadows, and they ignore other sprites' normal and specular maps. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- Renderer cost profiles: Compatibility is "Low base cost, but high scaling cost". Mobile is "Medium base cost, and medium scaling cost", runs on older hardware, and is "slower than Compatibility". Forward+ is "Highest base cost, and low scaling cost" and the "slowest of all renderers" on old or low-end hardware. — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- In a dark-game case study (4.2/4.3, Forward+), lights past the per-sprite cap were dropped: "Once a sprite renders lights to this cap it ignores any additional lights". Shrinking light textures from 320x320 to under 192x192 cut how many lights overlapped each tile. A community BackBufferCopy plus gradient-sprite shader claimed "as many lights as you want with little performance impact" but had no normal maps or shadows and failed on a fully black CanvasModulate. No measurements were given. — [Godot forum: working around 2D light limitations](https://forum.godotengine.org/t/working-around-godots-2d-light-limitations-for-a-dark-game/81311)
- Same thread: PointLight2D in **Mix** blend mode only affected sprites already in the scene when the light was created (bug #96445, 4.3 era). No fix was reported in the thread. — [Godot forum: working around 2D light limitations](https://forum.godotengine.org/t/working-around-godots-2d-light-limitations-for-a-dark-game/81311)
- Many overlapping Light2Ds can flicker past the cap. In one case the flicker went away after reducing the tilemap quadrant size. — [GitHub issue #90905](https://github.com/godotengine/godot/issues/90905)
- Exported games: the docs recommend testing on low-end hardware and adding a graphics options menu, and say requirements "will heavily vary" with project scope. — [Godot docs: System requirements](https://docs.godotengine.org/en/stable/about/system_requirements.html)
- Godot developers have said Intel GPUs on Windows have poorly optimized OpenGL drivers. This comes from an old (pre-4.0) blog post, seen only as a search snippet and not read in full. — [Godot blog: Abandoning GLES3 for Vulkan and GLES2](https://godotengine.org/article/abandoning-gles3-vulkan-and-gles2)

### Inferences
- A practical budget for Veilbound on school iGPUs, which is an inference and must be verified by profiling:
  - One CanvasModulate for room mood.
  - About 1-4 shadow-casting PointLight2Ds per room, such as the player lantern and a couple of torches, with Shadow Filter = None (cheapest, and suits pixel art) or PCF5.
  - Up to roughly 8-12 small non-shadow lights.
  - Additive sprites for everything transient: bullets, muzzle flashes, pickups, explosions, ability VFX.
- Moving twin-stick bullets as real Light2Ds is the riskiest choice. Many lights would touch the same floor quadrant and hit the 16 cap or flicker. Additive sprites avoid both problems.
- "Baked" lighting for static rooms: paint light pools into the floor art, or into a separate additive overlay sprite per room. This is equivalent to the additive-sprite technique and costs almost nothing. Real lights then carry only the dynamic sources.
- Wall shadows: LightOccluder2D on the 64 px walls with Filter None gives crisp shadows. Since rooms are single-screen, DirectionalLight2D Max Distance can stay small.

### Gaps
- No official or benchmarked numbers exist for how many PointLight2Ds an Intel UHD-class iGPU sustains at 60 fps in Compatibility. It has to be measured on the target laptops with the Godot profiler or monitors.
- Not confirmed whether bug #96445 (Mix blend mode) is fixed in 4.7.

## 3. Should Veilbound switch from Compatibility to Forward+ or Mobile?

### Takeaway
**Recommendation: stay on Compatibility for the defense build.** For 2D the only real gains from switching are HDR 2D (overbright glow) and MSAA 2D, which pixel art doesn't need. Compatibility runs on older iGPUs, from Intel HD 2500 / Ivy Bridge upward, and has the lowest base cost. Forward+ and Mobile need Vulkan 1.0 or D3D12 12_0 (Intel HD 510 / Skylake or newer) and have higher base cost. If either is unavailable, the exported game falls back to Compatibility automatically and may look different, so any look that depends on HDR is lost on exactly the weakest machines. If HDR glow is ever wanted, test **Mobile** rather than Forward+.

### Cited Findings
- Minimum GPUs for exported projects: Forward+ and Mobile need "Integrated graphics with full Vulkan 1.0 support" or "Direct3D 12 (12_0 feature level) support (Windows)", for example Intel HD Graphics 510 (Skylake). Compatibility needs "Integrated graphics with full OpenGL 3.3 support or Direct3D 11 support (Windows)", for example Intel HD Graphics 2500 (Ivy Bridge). Minimum RAM is 2 GB and minimum OS for native exports is Windows 10. — [Godot docs: System requirements](https://docs.godotengine.org/en/stable/about/system_requirements.html)
- Since 4.4, Forward+ and Mobile fall back from Vulkan to Direct3D 12 "and vice versa". If neither works, they fall back to Compatibility "when the RenderingDevice backend is not supported". This is controlled by Project Settings > Rendering > Rendering Device > "Fallback to OpenGL 3". The output "may look different than the intended appearance". — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- Compatibility is recommended for older desktop devices, systems without Vulkan, and 2D games, and gives "the best performance possible on all devices" when advanced features aren't needed. — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- Godot 4.6 made Direct3D 12 the default Windows RenderingDevice driver for **new** projects only, citing unstable Vulkan drivers on Windows. Older projects keep `vulkan` unless `rendering/rendering_device/driver.windows` is set to `d3d12`. — [Godot 4.6 dev 5 snapshot](https://godotengine.org/article/dev-snapshot-godot-4-6-dev-5/); [godot-proposals #12234](https://github.com/godotengine/godot-proposals/issues/12234)
- A 4.6.1 forum report describes a buffer-creation error on an Intel UHD GPU under D3D12. The newer drivers can still break on iGPUs. — [Godot forum: Version 4.6 problem with Vulkan](https://forum.godotengine.org/t/version-4-6-problem-with-vulkan/133967)
- Godot 4.7: Vulkan Mobile "matches or even outperforms our Compatibility renderer in a number of benchmarks". That was said in an XR context, as the reason Mobile is now recommended for XR, not about 2D on iGPUs. — [Godot 4.7 release notes](https://godotengine.org/releases/4.7/)
- Compatibility on Windows can run through ANGLE, which translates OpenGL ES to Direct3D 11. The driver is chosen with the GL Compatibility "Driver.windows" setting (`opengl3` or `opengl3_angle`), and Godot falls back to ANGLE automatically on specific drivers. ANGLE is not a guaranteed fix: one report shows an Intel HD 4000 crashing under ANGLE. — [godot-docs PR #8619](https://github.com/godotengine/godot-docs/pull/8619/files); [Godot forum: How to activate ANGLE render?](https://forum.godotengine.org/t/how-to-activate-angle-render/107902); [Godot forum: crash after opening a new project](https://forum.godotengine.org/t/crash-after-opening-a-just-created-project/96479)
- Renderer feature differences relevant to 2D: Compatibility has no HDR 2D, no MSAA 2D and no CompositorEffects. Glow, tonemapping, adjustments and fullscreen-quad post-processing work in all three. — [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)

### Inferences
- Reasons to stay on Compatibility for the diploma demo:
  1. Widest hardware reach. Unknown school machines may have pre-Skylake iGPUs or flaky Vulkan/D3D12 drivers.
  2. Lowest base cost on iGPUs.
  3. One code path, so the demo looks the same everywhere instead of silently falling back.
  4. The upgrade the user actually wants (detailed pixel art, normal-mapped lights, shadows, CanvasModulate mood, additive VFX, threshold glow) is fully available in Compatibility.
- If a later build wants HDR glow, keep Compatibility as the default and test a Mobile build on the actual lab PCs first. Keep "Fallback to OpenGL 3" on, and design visuals so they still read without HDR glow.
- Exported .exe practicality (inference): Compatibility avoids the Vulkan-vs-D3D12 driver question entirely. If the lab PCs' OpenGL drivers are poor, switching `rendering/gl_compatibility/driver.windows` to `opengl3_angle` is the first thing to try.

### Gaps
- Not verified: the exact project-setting name and trigger list for automatic ANGLE fallback (reported as `rendering/gl_compatibility/fallback_to_angle`).
- No sourced data on how common Vulkan or D3D12 support is on school or lab laptops. It depends on the specific machines and should be checked on site, for example by running a Forward+ test .exe.

## 4. Pixel-art rendering setup and recommended project settings

### Takeaway
The official pixel-art recipe is:
- Base 640x360.
- Stretch mode `viewport`, aspect `keep`, scale mode `integer` (integer scaling exists since 4.2).
- Default canvas texture filter Nearest.

Godot 4.3 also made pixel snapping more stable. 2D physics interpolation (4.3+) fixes physics-vs-refresh-rate jitter. Choose between `viewport` and `canvas_items` deliberately:
- `viewport` gives a true low-res grid and pixelated lights, but HUD text is rendered at 640x360 and looks blocky or blurry.
- `canvas_items` with Nearest and integer scale keeps UI and text crisp and allows smooth sub-pixel motion and lighting, at the cost of "mixels".

The common way to get both is to put the game world in a low-res SubViewport and the UI on the native-resolution root.

### Cited Findings
**Base resolution and stretch (official)**
- Pixel-art recommendations:
  - "640×360 is a good baseline, as it scales to 1280×720, 1920×1080, 2560×1440, and 3840×2160."
  - "Most pixel art games use viewport sizes between 256×224 and 640×480."
  - Set stretch mode to `viewport`, stretch aspect to `keep` (or `expand` "to support multiple aspect ratios"), and stretch scale mode to `integer`, which "prevents uneven pixel scaling from occurring".
  - "Higher viewport sizes will require using higher resolution artwork."
  - If sprites need sub-pixel movement or rotation, use `canvas_items` instead.
  
  — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- In `canvas_items` mode "there is no longer a 1:1 correspondence between sprite pixels and screen pixels, which may result in scaling artifacts". `viewport` mode "provides low-resolution rendering that is then stretched to the final window size". — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- Scale mode `integer` (added in 4.2) rounds the scale down and fills the rest with black bars. It works with any stretch mode. `fractional` (the default) causes "uneven pixel scaling which results in incorrect appearance of pixel art". With integer scaling use **Exclusive Fullscreen**: plain Fullscreen's 1-pixel size reduction "can cause integer scaling to use a smaller scale factor than expected". — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- Font oversampling is on by default and re-renders fonts from their vector source when the viewport scale changes. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- `Viewport.canvas_item_default_texture_filter` defaults to LINEAR. `Viewport.oversampling` defaults to true, and `oversampling_override` > 0 forces a font oversampling factor. — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html)

**Snapping**
- `snap_2d_transforms_to_pixel` (default false): "CanvasItem nodes will internally snap to full pixels". It gives a crisper look at the cost of smoothness, "especially with Camera2D smoothing". `snap_2d_vertices_to_pixel` (default false) snaps only the final vertex positions. Both are also project settings under `rendering/2d/snap/`. — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html)
- 4.3 "Improved pixel art stability": snapping used to produce "gaps and misplaced pixels". "This is now fixed." — [Godot 4.3 release notes](https://godotengine.org/releases/4.3/)
- The fix is PR #87297, "Stabilize snapping 2D transforms to pixel", which "only rounds each CanvasItem position" instead of flooring in several places. A developer still expected jitter between a moving platform and a player because of "the rounding differential". — [Godot forum: Aiming for pixel perfection in Godot](https://forum.godotengine.org/t/aiming-for-pixel-perfection-in-godot/79368)
- Community reports on snapping conflict. Some users fixed camera-follow stutter by **disabling** Snap 2D Transforms to Pixel. Others (4.5) fixed sprite jitter by **enabling** it with whole-number zoom/scale. Some recommend turning both snap options off. — [Godot forum: Pixel art jittering](https://forum.godotengine.org/t/pixel-art-jittering/75305); [Godot forum: Camera2D sprite jitter](https://forum.godotengine.org/t/camera2d-sprite-jitter/126816); [Godot forum: isometric tilemap jitter](https://forum.godotengine.org/t/help-with-2d-isometric-pixel-art-tilemap-jitter-when-player-moves/109938)
- An asset-library plugin (PixelPerfectSmoother) says built-in Camera2D position smoothing rounds to whole pixels after interpolating, discarding the sub-pixel remainder each frame. This is the plugin author's claim and was not checked against engine source. — [Godot Asset Library: PixelPerfectSmoother](https://godotengine.org/asset-library/asset/4846)

**Physics interpolation**
- 4.3 introduced 2D physics interpolation: "Physics interpolation is used to decouple physics ticks and display frame rates". This matters on high-refresh displays. — [Godot 4.3 release notes](https://godotengine.org/releases/4.3/)
- To enable it: "Project Settings > Physics > Common > Physics Interpolation". Move objects and game logic into `_physics_process()`. Call `reset_physics_interpolation()` after first placing or teleporting a node to prevent "streaking". — [Godot docs: Physics interpolation quick start](https://docs.godotengine.org/en/stable/tutorials/physics/interpolation/physics_interpolation_quick_start_guide.html)
- In 2D only CPUParticles2D are interpolated; GPU particles "are not yet interpolated". 2D interpolation runs on the server side. — [Godot docs: 2D and 3D physics interpolation](https://docs.godotengine.org/en/stable/tutorials/physics/interpolation/2d_and_3d_physics_interpolation.html)
- With interpolation on, Godot warns "Camera2D overridden to physics process mode due to use of physics interpolation" (seen on 4.6.2). Users still report residual jitter in some setups. Common fixes are setting physics jitter fix to 0 and disabling Camera2D position smoothing in pixel-art games. — [Godot forum: Camera2D overridden to physics process mode](https://forum.godotengine.org/t/why-do-i-get-camera2d-overridden-to-physics-process-mode-warning-when-my-process-callback-on-camera2d-physics/137711); [Godot forum: Camera jitter with physics interpolation](https://forum.godotengine.org/t/camera-jitter-with-physics-interpolation/112186)

**Lighting vs pixel grid**
- "Nearest filtering does not pixelate lighting. Lighting is computed at viewport resolution." A `canvas_item` shader can snap `LIGHT_VERTEX` and `SHADOW_VERTEX` to a pixel grid with `floor()` and a `pixel_size` uniform. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)

**Crisp UI over a low-res game**
- Separate game and UI resolution (worked example):
  - Root project 1920x1080, `canvas_items` stretch, default filter Nearest.
  - A 240x135 SubViewport (filter Nearest) holds the gameplay scene, inside a full-screen SubViewportContainer with Stretch on and **Stretch Shrink = scale factor** (8; 4 for 480x270).
  - The UI is a Control outside the container, so it renders at full resolution.
  - Pitfalls: SubViewport "Physics > Object Picking" must be on for input to work. A full-screen UI container needs Mouse Filter = Ignore. A TextureRect showing the viewport texture did not pass clicks through.
  
  — [Wandering Door Games devlog: Separating Game and UI Resolution](https://wandering-door-games.itch.io/aster-pebble-and-the-case-of-bad-bureaucracy/devlog/1097550/separating-game-and-ui-resolution)
- A 4.4 settings guide (Sept 2024) recommends `canvas_items` + `integer` + Nearest at 640x360 or 320x180, claiming `viewport` mode "seems to do the same thing as canvas_items but make fonts blurry". This is community opinion. — [itch.io: Godot 4.4 Settings for Pixel Art](https://itch.io/blog/806788/godot-44-settings-for-pixel-art)
- Inside a SubViewport, font oversampling can't be applied automatically "as it's not managed by the editor". Pixel fonts should be used at native size or integer multiples. Disabling font antialiasing and subpixel positioning on the pixel-font import fixed blur in one thread. — [Godot forum: How do I make my viewports sharper?](https://forum.godotengine.org/t/how-do-i-make-my-viewports-sharper/148159); [Godot forum: Why pixel font blurry (Godot 4)](https://forum.godotengine.org/t/why-pixel-font-blurry-godot-4/735)

### Inferences
**Recommended settings for Veilbound.** These are synthesized from the cited sources, not copied from one place; key names follow Godot's `project.godot` format.

**Option A** ("HD pixel art, crisp UI, minimal risk"; recommended for the 2-month showcase). Keep `canvas_items` so UI/text and lighting stay smooth, but put the pixel grid on integer terms:
```ini
[display]
window/size/viewport_width=640
window/size/viewport_height=360
window/size/window_width_override=1280
window/size/window_height_override=720
window/stretch/mode="canvas_items"
window/stretch/aspect="keep"          ; or "expand" only if extra visible area is OK (see Q5)
window/stretch/scale_mode="integer"

[rendering]
renderer/rendering_method="gl_compatibility"
textures/canvas_textures/default_texture_filter=0   ; 0 = Nearest
2d/snap/snap_2d_transforms_to_pixel=false           ; start off; toggle while testing camera jitter
2d/snap/snap_2d_vertices_to_pixel=false

[physics]
common/physics_interpolation=true
```
- With base 640x360 and integer scale, the game is 2x on 1280x720 / 1366x768 laptops, 3x on 1920x1080 and 4x on 2560x1440.

**Option B** ("strict pixel grid"). Same, but `window/stretch/mode="viewport"`, or the SubViewport-for-world + native-res UI pattern above.
- Choose this if sprites must never sit at half-pixel positions and lights should look pixelated.
- Then build the HUD at the native root resolution, or use a pixel font at integer multiples.

**Notes for both options**
- Camera: with physics interpolation on, disable Camera2D position smoothing at first, or implement smoothing in `_physics_process`. Use integer zoom only.
- Fullscreen: offer exclusive fullscreen, not windowed fullscreen, when integer scaling is on.

### Gaps
- No official 4.7-specific guidance reconciles `snap_2d_transforms_to_pixel` with physics interpolation and Camera2D smoothing. Community results conflict, so this must be tuned empirically in the project.
- The PixelPerfectSmoother claim about Camera2D rounding was not verified in engine source.
- Not verified: whether `canvas_items` + integer mode at base 640x360 re-rasterizes fonts at the window scale (oversampling) in 4.7 exactly as the docs describe for 4.8. Likely, but untested.

## 5. Migrating a 1280x720 world-unit, canvas_items game to pixel art without rewriting gameplay numbers

### Takeaway
Veilbound has three realistic paths. Path 2 is the best fit: switch to a 640x360 internal resolution with Camera2D zoom 0.5, and author art at "1 texel = 2 world units" (sprites/tiles drawn at 16-32 px, shown at 2x scale). All gameplay numbers stay as they are (1280x720 rooms, 64 px walls, speeds), and the game integer-scales cleanly to 720p, 1080p, 1440p and 4K. Keeping base 1280x720 with 1:1 "HD" art also works, but it only integer-scales to 1440p and 4K, not 1080p (1.5x).

### Cited Findings
- 640x360 integer-scales to 1280x720, 1920x1080, 2560x1440 and 3840x2160. "Higher viewport sizes will require using higher resolution artwork" unless more of the world should be visible. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- `fractional` scaling (for example 1280x720 to 1920x1080 at 1.5x) causes "uneven pixel scaling which results in incorrect appearance of pixel art". `integer` mode rounds down and adds black bars. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- `canvas_items` loses the 1:1 sprite-to-screen-pixel mapping, which can cause scaling artifacts. Use `canvas_items` when sub-pixel movement or rotation is needed. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- `expand` aspect shows more of the world on non-16:9 screens instead of black bars. `keep` keeps the viewport size and adds bars. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- A SubViewport sized to the pixel resolution inside a SubViewportContainer with Stretch Shrink equal to the scale factor lets the world be low-res while the UI stays native. — [Wandering Door Games devlog](https://wandering-door-games.itch.io/aster-pebble-and-the-case-of-bad-bureaucracy/devlog/1097550/separating-game-and-ui-resolution)

### Inferences
All of the following is analysis, not sourced verbatim.

**Path 1: keep base 1280x720, `canvas_items`, Nearest filter, and author art 1:1 at "HD pixel" density** (for example 64 px wall tiles, characters around 48-64 px).
- Pros: zero code or config change. UI is unaffected. Most detail per sprite.
- Cons: 2-4x more art to draw per object, which is a lot for free packs, since most free packs are 16 or 32 px. Uneven pixels at 1080p unless `scale_mode=integer` is set. With integer mode at 1080p the scale floors to 1x, which gives a small centred image with `keep`, or a view that reveals outside the room with `expand`.

**Path 2 (recommended): base 640x360, keep all world coordinates, Camera2D zoom 0.5** (or a root "World" node scaled 0.5, or a SubViewport-world).
- Art is 16 or 32 px tiles drawn with node scale 2, so a 32 px wall tile covers the existing 64 px wall, and characters are 32-48 px art at 2x.
- Pros: no gameplay number changes. Works with 16/32 px free packs. Clean 2x/3x/4x on 720p/1080p/1440p/4K. Less art per sprite.
- Cons: art is coarser than Path 1. Each world unit is half a game pixel, so without snapping, movement can show sub-pixel "mixels" in `canvas_items` mode.
- A world root scaled by 0.5 is the most mechanical option, but it complicates any code that compares global positions with UI or screen positions. Camera zoom is usually the cleaner choice, provided screen-space code (aim reticle, mouse-to-world conversion) uses `get_global_mouse_position()` and not raw viewport coordinates.

**Path 3: rewrite gameplay numbers to 640x360 world units** (halve positions, speeds, sizes, collision shapes).
- Pros: the cleanest long-term pixel grid.
- Cons: touches every tuned number and room. High regression risk before a defense, so not recommended.

**Aspect ratio:** because rooms are exactly one screen, `aspect="keep"` (black bars on 16:10 or other ratios) is safer than `expand`, which would reveal the void beyond the room walls. If `expand` is kept, the area outside rooms needs filler art.

**Lighting interaction:** in `canvas_items` mode lights render at window resolution, giving smooth gradients over chunky pixels ("HD pixel art" look). In `viewport` mode or a SubViewport world, lights and shadows are pixelated, which looks more "retro". Either can be the stylistic choice. The light-vertex snapping shader can pixelate lights in `canvas_items` mode.

### Gaps
- No published Godot case study was found that migrates an existing `canvas_items` 1280x720 project to a pixel grid. The trade-offs above are reasoned from the docs, not from a documented migration.

## 6. Common pitfalls

### Takeaway
The pitfalls that matter for Veilbound:
- Texture filter left on Linear (globally, or per node or import tool).
- Atlas or tile bleeding when filtering or scaling.
- Fractional stretch scaling, and windowed fullscreen undercutting the integer scale.
- Snapping and camera-smoothing jitter.
- Fonts blurred by low-res viewports.
- The 16-lights-per-item cap.
- HDR 2D changing alpha blending.

MSAA does nothing for pixel-art sprites, and Compatibility doesn't support 2D MSAA anyway.

### Cited Findings
- **Atlas/tile bleeding:** TileSet atlas "Use Texture Padding" adds a 1 px transparent border around each tile to prevent bleeding when filtering is on. The docs recommend leaving it on, and warn that changing margins, separation or region size can push tiles off the atlas. — [Godot docs: Using TileSets](https://docs.godotengine.org/en/4.7/tutorials/2d/using_tilesets.html)
- Seams between tiles in a 4.6.3 thread came from antialiased edges in vector-exported art; true pixel art did not show them. — [Godot forum: Isometric tiles antialiasing seams](https://forum.godotengine.org/t/isometric-tiles-antialiasing-seams/139592)
- **Mipmaps:** the docs mention mipmaps only as a way to reduce aliasing when *downsampling* 2D textures, at extra memory cost. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- **Fractional scaling:** `fractional` causes uneven pixel sizes. With integer scaling, plain Fullscreen's 1 px reduction can force a smaller scale, so use Exclusive Fullscreen. — [Godot docs: Multiple resolutions](https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html)
- **Subpixel jitter:**
  - Snapping trades smoothness for crispness, "especially with Camera2D smoothing". — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html)
  - 4.3 fixed snapping gaps and misplaced pixels. — [Godot 4.3 release notes](https://godotengine.org/releases/4.3/)
  - Relative rounding between moving objects can still jitter. — [Godot forum: Aiming for pixel perfection](https://forum.godotengine.org/t/aiming-for-pixel-perfection-in-godot/79368)
- **Fonts:**
  - `viewport` stretch is reported to make fonts blurry. — [itch.io: Godot 4.4 Settings for Pixel Art](https://itch.io/blog/806788/godot-44-settings-for-pixel-art)
  - SubViewports don't get automatic font oversampling. — [Godot forum: How do I make my viewports sharper?](https://forum.godotengine.org/t/how-do-i-make-my-viewports-sharper/148159)
  - Pixel fonts need antialiasing and subpixel positioning disabled at import. — [Godot forum: Why pixel font blurry](https://forum.godotengine.org/t/why-pixel-font-blurry-godot-4/735)
- **Third-party importers:** the Aseprite Wizard plugin reportedly sets each imported sprite's texture filter to linear, overriding a Nearest project default. — [itch.io: Godot 4.4 Settings for Pixel Art](https://itch.io/blog/806788/godot-44-settings-for-pixel-art)
- **MSAA:** `msaa_2d` "has no effect on shader-induced aliasing or texture aliasing", and MSAA 2D is not supported in Compatibility. — [Godot docs: Viewport class](https://docs.godotengine.org/en/stable/classes/class_viewport.html); [Godot docs: Overview of renderers](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)
- **Lights look smooth on pixel art:** Nearest filtering doesn't pixelate lighting, which is computed at viewport resolution. Snap `LIGHT_VERTEX`/`SHADOW_VERTEX` in a shader for pixelated lights. — [Godot docs: 2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)
- **Light cap and flicker:** 16 lights per draw call or tilemap quadrant, not configurable. Lights beyond it flicker or are dropped. — [GitHub issue #90905](https://github.com/godotengine/godot/issues/90905)
- **HDR 2D side effects:** linear colour space changes alpha blending and makes fonts look bolder. Shader colour samplers need `source_color`. — [Godot docs: Environment and post-processing](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html)
- **Glow on a transparent background:** in Compatibility this only works with HDR. — [GitHub PR #87360](https://github.com/godotengine/godot/pull/87360)
- **SubViewport input:** enable Physics > Object Picking on the SubViewport, set Mouse Filter = Ignore on full-screen UI containers, and don't display the world through a TextureRect if clicks must reach it. — [Wandering Door Games devlog](https://wandering-door-games.itch.io/aster-pebble-and-the-case-of-bad-bureaucracy/devlog/1097550/separating-game-and-ui-resolution)
- **Physics interpolation:** GPUParticles2D are not interpolated (only CPUParticles2D are). Teleports (room transitions, respawns) need `reset_physics_interpolation()` or they streak. — [Godot docs: 2D and 3D physics interpolation](https://docs.godotengine.org/en/stable/tutorials/physics/interpolation/2d_and_3d_physics_interpolation.html); [Godot docs: Physics interpolation quick start](https://docs.godotengine.org/en/stable/tutorials/physics/interpolation/physics_interpolation_quick_start_guide.html)

### Inferences
- Mipmaps are unnecessary for pixel art that is only integer-upscaled. Leave them off in import settings to avoid blur and wasted memory, since the docs frame them only as a downsampling aid.
- Veilbound-specific risks:
  - Room-to-room transitions and respawns teleport the player or camera, so they need `reset_physics_interpolation()` once interpolation is enabled.
  - Existing procedurally drawn 32x32 placeholder art (`_Draw`-based code graphics) will look soft at non-integer scales until the stretch settings change.
  - Bullet-hell density makes per-bullet Light2Ds a cap and flicker hazard. Use additive sprites.
- For atlases of packed free assets with Nearest filtering, bleeding mostly shows up when sprites land at fractional positions or scales. Integer scaling plus snapping, or 1-2 px padding when packing atlases, prevents it.

### Gaps
- Not verified: the exact default import settings for 2D textures in 4.7 (mipmaps off, VRAM vs lossless compression for "2D Pixel" import presets). The import docs were not checked in this pass.
- No source was found on whether `Fix Alpha Border` on import matters for Nearest-filtered pixel art.
