extends SceneTree

# No large part of the screen flashes more than three times in a second (the general and the red flash of WCAG 2.2).
# Needs a window (run_tests.ps1 -Window). FLASH_PART=heroes|goliath|weaver|sovereign|build|paths, FLASH_MODE=Full|Reduced (the setting Screen Flashes).
# The picture is counted in cells of 8x8 px. A cell flashes too fast with 7 changes of brightness, up and down, within 60 frames.
# Allowed is a quarter of any 341x256 px, which is 341 cells; the test wants to stay under 80% of that, and with an extreme build under all of it.

const W := 160
const H := 90
const ALLOWED := 341
const LIMIT := 272
const LIMIT_BUILD := 341   # 17 relics against eight foes that never die: only the standard itself
const RELICS = ["quickening_shard", "twin_prism", "trinity_core", "ghost_needle", "rubber_core", "viper_fang", "solar_core", "frost_needle",
	"splinterglass", "stormglass_vial", "winters_hymn", "witchfire_wick", "executioners_brand", "gargoyle_pup", "orbiting_skull", "spectral_blade", "ember_covenant",
	"second_hand", "folded_veil"]

# One row of cells; each task of the thread pool only touches its own row
class Row:
	var before := PackedByteArray()
	var ext := [PackedFloat32Array(), PackedFloat32Array()]   # last extreme: brightness, red
	var dir := [PackedInt32Array(), PackedInt32Array()]
	var changes := [PackedInt32Array(), PackedInt32Array()]
	var recent := [[], []]                                    # the cells that changed, for each of the last 60 frames
	func _init():
		for k in 2:
			ext[k].resize(W); ext[k].fill(-9.0); dir[k].resize(W); changes[k].resize(W)

var gm
var results := []
var rows: Array[Row] = []
var lin := PackedFloat32Array()
var picture := PackedByteArray()
var label := ""
var worst := {}       # label -> [cells flashing too fast, cells flashing too fast in red]
var counting := false
var frames := 0

func ok(label_, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label_, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	if DisplayServer.get_name() == "headless":
		print("TEST ABORT needs a window"); quit(3); return
	gm = root.get_node("GameManager")
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	for i in 256:
		var c = i / 255.0
		lin.append(c / 12.92 if c <= 0.04045 else pow((c + 0.055) / 1.055, 2.4))
	RenderingServer.frame_post_draw.connect(on_drawn)
	run()

# ── The counter ──

func reset():
	rows.clear()
	for y in H: rows.append(Row.new())

func count_row(y: int):
	var row: Row = rows[y]
	var now := picture.slice(y * W * 3, (y + 1) * W * 3)
	var hits := [PackedInt32Array(), PackedInt32Array()]
	if now != row.before:
		row.before = now
		for x in W:
			var r := lin[now[x * 3]]; var g := lin[now[x * 3 + 1]]; var b := lin[now[x * 3 + 2]]
			for k in 2:
				var v: float; var least: float
				if k == 0: v = 0.2126 * r + 0.7152 * g + 0.0722 * b; least = 0.1
				else: v = maxf(0.0, r - g - b) * 320.0 if r >= 0.8 * (r + g + b + 1e-6) else 0.0; least = 20.0
				var e: float = row.ext[k][x]
				var way: int = row.dir[k][x]
				if e < -8.0 or (way >= 0 and v > e) or (way < 0 and v < e):
					if e >= -8.0 and way == 0 and v - e >= least and (k == 1 or e < 0.8): row.dir[k][x] = 1; row.changes[k][x] += 1; hits[k].append(x)
					row.ext[k][x] = v
				elif absf(v - e) >= least and (k == 1 or minf(v, e) < 0.8):
					row.dir[k][x] = 1 if v > e else -1
					row.ext[k][x] = v
					row.changes[k][x] += 1
					hits[k].append(x)
	for k in 2:
		row.recent[k].append(hits[k])
		if row.recent[k].size() > 60:
			for x in row.recent[k].pop_front(): row.changes[k][x] -= 1

# The most cells that flash too fast in any 43x32 cells (341x256 px)
func area(k: int) -> int:
	var sum := PackedInt32Array()
	sum.resize((W + 1) * (H + 1))
	var any := 0
	for y in H:
		var changes: PackedInt32Array = rows[y].changes[k]
		var line := 0
		for x in W:
			if changes[x] >= 7: line += 1
			sum[(y + 1) * (W + 1) + x + 1] = sum[y * (W + 1) + x + 1] + line
		any += line
	if any == 0: return 0
	var best := 0
	for y in H - 31:
		for x in W - 42:
			best = maxi(best, sum[(y + 32) * (W + 1) + x + 43] - sum[y * (W + 1) + x + 43] - sum[(y + 32) * (W + 1) + x] + sum[y * (W + 1) + x])
	return best

func count(data: PackedByteArray):
	picture = data
	WorkerThreadPool.wait_for_group_task_completion(WorkerThreadPool.add_group_task(count_row, H))

func on_drawn():
	if not counting: return
	var img := root.get_texture().get_image()
	img.convert(Image.FORMAT_RGB8)
	if img.get_width() != 1280 or img.get_height() != 720: img.resize(1280, 720)
	for i in 3: img.shrink_x2()
	count(img.get_data())
	frames += 1
	if frames % 3 != 0: return   # a cell stays "too fast" for many frames, so every third look finds it
	if not worst.has(label): worst[label] = [0, 0]
	for k in 2: worst[label][k] = maxi(worst[label][k], area(k))

# A square that flashes a number of times a second, for 1.5 seconds: what the counter finds
func made_up(size: int, times: int, colour: Color) -> Array:
	reset()
	var most := [0, 0]
	for f in 90:
		var img := Image.create_empty(W, H, false, Image.FORMAT_RGB8)
		if f * times * 2 / 60 % 2 == 1: img.fill_rect(Rect2i(20, 20, size, size), colour)
		count(img.get_data())
		for k in 2: most[k] = maxi(most[k], area(k))
	return most

# ── The game ──

func ticks(n): for i in n: await physics_frame
func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func start(hero):
	counting = false
	gm.DebugUnlockAll()
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	for i in 400:
		await physics_frame
		if i > 90 and not paused and rm() != null and pl() != null: break
	pl().DebugInvincible = true
	reset()
	counting = true

func wave(names, tough = false):
	for i in names.size():
		var e = load("res://scenes/enemies/%s.tscn" % names[i]).instantiate()
		rm().CurrentRoom.add_child(e)
		e.global_position = rm().CurrentRoom.global_position + Vector2(640, 360) + Vector2.from_angle(i * TAU / names.size()) * (90 if tough else 150)
		if tough: e.DebugSetHealth(100000.0)

# Attacks as often as the hero really can: DebugAttack alone knows no pause
func strike(seconds, near = 70.0):
	var wait := 0.0
	for i in int(seconds * 60):
		await physics_frame
		var p = pl()
		var foes = get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion())
		if p == null or foes.is_empty(): continue
		var origin = rm().CurrentRoom.global_position
		if i % 45 == 0: p.global_position = (foes[0].global_position + Vector2(0, near)).clamp(origin + Vector2(90, 90), origin + Vector2(1190, 630))
		wait -= 1.0 / 60
		if wait > 0: continue
		wait = p.DebugSnapshot().fire_rate
		p.DebugAttack((foes[0].global_position - p.global_position).normalized())

# A Path with the button held for so many seconds, then let go; the Sundered dashes as often as they can
func rhythm(seconds: float, held: float, free: float, dash: bool):
	var t := 0.0
	var most := 0
	for i in int(seconds * 60):
		await physics_frame
		var p = pl()
		var foes = get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion())
		if p == null or foes.is_empty(): continue
		if i % 45 == 0: p.global_position = rm().CurrentRoom.global_position + Vector2(640, 360) + Vector2.from_angle(i * 0.02) * 60
		t = fmod(t + 1.0 / 60, held + free)
		p.DebugMouse(foes[i / 20 % foes.size()].global_position, t < held)
		most = maxi(most, p.DebugHanging)
		if dash and i % 100 == 0: Input.action_press("dash")
		elif dash and i % 100 == 3: Input.action_release("dash")
	return most

func boss_fight(index, hero):
	await start(hero)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	await ticks(3)
	label = "hero %d: entrance" % hero
	var b = load("res://scenes/bosses/%s.tscn" % ["BossEnemy", "ShadowWeaverBoss", "VeilSovereignBoss"][index]).instantiate()
	rm().CurrentRoom.add_child(b)
	b.global_position = rm().CurrentRoom.global_position + Vector2(640, 340)
	rm().CurrentRoom.LockRoom()
	b.DebugSetHealth(1000000.0)
	await ticks(60)
	b.DebugEndIntro()
	for phase in [2, 3, 3][index]:
		if phase > 0:
			label = "hero %d: change to phase %d" % [hero, phase]; b.TakeDamage(999999.0, false); await ticks(130)
			if b.DebugPhase() != phase: ok("the boss reached phase %d" % phase, false, str(b.DebugPhase()))
		label = "hero %d: phase %d" % [hero, phase]
		await strike(7.0)
	label = "hero %d: kill" % hero
	b.DebugKill()
	await ticks(300)

func run():
	# First the counter itself: a result only counts if it finds a picture that breaks the rule and accepts two that don't
	var fast = made_up(30, 5, Color.WHITE)
	var calm = made_up(30, 2, Color.WHITE)
	var small = made_up(10, 5, Color.WHITE)
	var red = made_up(30, 5, Color.RED)
	ok("counter finds a large square flashing 5 times a second", fast[0] == 900, str(fast))
	ok("counter accepts 2 times a second", calm[0] == 0, str(calm))
	ok("counter measures a small square", small[0] == 100, str(small))
	ok("counter finds red", red[1] == 900, str(red))

	await ticks(60)
	var mode = OS.get_environment("FLASH_MODE")
	root.get_node("SettingsManager").SetScreenFlashes({"Off": 0, "Reduced": 1, "Full": 2}[mode])
	var part = OS.get_environment("FLASH_PART")
	var mixed = ["SlimeEnemy", "ChaserEnemy", "ShooterEnemy", "FlyEnemy", "TurretEnemy", "ChargerEnemy", "GuardEnemy"]
	if part == "heroes":
		for hero in [0, 4, 5]:
			await start(hero)
			label = "hero %d in a room" % hero
			wave(mixed); await ticks(20); await strike(6.0)
		label = "bomb among eight"
		for e in get_nodes_in_group("enemies"): e.queue_free()
		await ticks(5)
		wave(mixed + ["ChaserEnemy", "SlimeEnemy"])
		pl().global_position = rm().CurrentRoom.global_position + Vector2(640, 360)
		await ticks(5)
		Input.action_press("place_bomb"); await ticks(3); Input.action_release("place_bomb")
		await ticks(200)
		label = "hurt"; pl().DebugInvincible = false; pl().TakeDamage(1); await ticks(90)
		label = "low health"; pl().DebugSetHealth(1); await ticks(240)
	elif part == "build":
		# Everything at once: many relics, fast attacks, and eight foes that don't die
		for hero in [0, 2, 4, 5]:
			await start(hero)
			for id in RELICS: pl().GrantRelic(id)
			pl().DebugInvincible = true
			await ticks(20)
			label = "hero %d with a full build" % hero
			wave(mixed + ["ChaserEnemy", "SlimeEnemy"], true)
			await strike(8.0)
	elif part == "paths":
		for path in ["path_wanderer", "path_bladesmith", "path_sundered"]: gm.DebugSetPref(path, 1)
		for full in [false, true]:
			for hero in [0, 1, 7]:
				await start(hero)
				if full:
					for id in RELICS: pl().GrantRelic(id)
					pl().DebugInvincible = true
					await ticks(20)
				label = "path of hero %d%s" % [hero, " with a full build" if full else " in a room"]
				ok(label + " is on", pl().DebugSnapshot().path != "", pl().DebugSnapshot().path)
				wave(mixed + (["ChaserEnemy", "SlimeEnemy"] if full else []), full)
				var most = await rhythm(8.0, [2.4, 0.5, 9.0][[0, 1, 7].find(hero)], [0.5, 0.15, 0.0][[0, 1, 7].find(hero)], hero == 7)
				if hero == 0: ok(label + ": many stars hung", most >= (6 if full else 4), str(most))
	else:
		for hero in [0, 4]: await boss_fight(["goliath", "weaver", "sovereign"].find(part), hero)
	counting = false

	ok("enough was seen", frames > 900, "%d frames" % frames)
	for name in worst:
		for k in 2:
			var share = worst[name][k] * 100.0 / ALLOWED
			if k == 0 or share > 0: print("FLASH %s, %s: %s %d px, %.0f%% of what is allowed" % [mode, name, ["brightness", "red"][k], worst[name][k] * 64, share])
	var limit = LIMIT_BUILD if part == "build" else LIMIT
	var over = worst.keys().filter(func(n): return maxi(worst[n][0], worst[n][1]) > (LIMIT_BUILD if "full build" in n else limit))
	ok("fast flashes stay under %d%% of the allowed area" % roundi(limit * 100.0 / ALLOWED), over.is_empty(), "; ".join(over.map(func(n): return "%s %s" % [n, worst[n]])))
	finish()
