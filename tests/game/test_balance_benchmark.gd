extends SceneTree

# Balance benchmark: every hero, base kit, floor 1, faces the same fixed wave (3 Chasers,
# 2 Shooters, 2 Flies, 1 Charger at fixed spots) from the same seed. The hero attacks the
# nearest enemy with the real controls (4-way shooting; the Pyre Acolyte charges and
# releases). It walks toward the nearest enemy until it is in reach and lined up, and a ranged
# hero backs away from enemies that get too close. Measured: time to clear and damage taken
# (hearts, Wards and coin-health). Each hero plays 3 trials with the wave rotated. Results print
# as BENCH lines and go to the test report.
# BENCH_RELIC and BENCH_ACTIVE give the hero one item, to see what a change of a rule does to it; the active one is used
# whenever it is charged, and is full again every 8 s.
# The checks are sanity bounds, not exact numbers: every hero clears the wave, and no hero is
# more than 2.5x slower than the median.

var HEROES := [0, 1, 2, 3, 5, 6, 7]   # all but the Mummer, whose kit is random
var TRIALS := 3
const WAVE := [
	["res://scenes/enemies/ChaserEnemy.tscn", Vector2(-260, -150)],
	["res://scenes/enemies/ChaserEnemy.tscn", Vector2(260, -150)],
	["res://scenes/enemies/ChaserEnemy.tscn", Vector2(0, 200)],
	["res://scenes/enemies/ShooterEnemy.tscn", Vector2(-330, 120)],
	["res://scenes/enemies/ShooterEnemy.tscn", Vector2(330, 120)],
	["res://scenes/enemies/FlyEnemy.tscn", Vector2(-160, -230)],
	["res://scenes/enemies/FlyEnemy.tscn", Vector2(160, -230)],
	["res://scenes/enemies/ChargerEnemy.tscn", Vector2(-380, 0)],
]
const MAX_TRIAL_S := 45.0

var gm
var stage := 0
var t0 := 0
var hero_i := 0
var trial := 0
var results := []
var bench := {}          # hero id -> [clear times], [damage]
var wave_start := 0
var damage := 0.0
var game_s := 0.0        # the wave in game time: hit pauses count almost nothing
var last_hp := 0
var last_wards := 0
var last_coins := 0
var charge_t := 0.0
var held := ""
var next_use := 0.0

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func live_enemies():
	var list = []
	for e in get_nodes_in_group("enemies"):
		if is_instance_valid(e) and not e.is_queued_for_deletion() and "Dead" in e and not e.Dead: list.append(e)
	return list

func release_all():
	for a in ["shoot_up", "shoot_down", "shoot_left", "shoot_right"]: Input.action_release(a)
	held = ""

func stop_moving():
	for a in ["move_up", "move_down", "move_left", "move_right"]: Input.action_release(a)

# Walk like a simple player: close in until in reach, line up on the shooting axis, and with a
# ranged hero back away from enemies that get too close (kiting).
func walk_to(d: Vector2, reach: float):
	stop_moving()
	var v = Vector2.ZERO
	if reach > 100.0 and d.length() < 130.0: v = -d.normalized()   # ranged: back off from enemies that close in
	elif d.length() > reach: v = d.normalized()
	elif reach > 100.0:
		# Ranged: sidestep to line up (4-way shooting misses diagonal targets)
		if abs(d.x) > abs(d.y) and abs(d.y) > 18.0: v.y = sign(d.y)
		elif abs(d.y) >= abs(d.x) and abs(d.x) > 18.0: v.x = sign(d.x)
	if v.x > 0.3: Input.action_press("move_right")
	if v.x < -0.3: Input.action_press("move_left")
	if v.y > 0.3: Input.action_press("move_down")
	if v.y < -0.3: Input.action_press("move_up")

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	# Optional narrowing for quick runs: BENCH_HEROES="0,1" BENCH_TRIALS=1
	if OS.get_environment("BENCH_HEROES") != "":
		HEROES = []
		for s in OS.get_environment("BENCH_HEROES").split(","): HEROES.append(int(s))
	if OS.get_environment("BENCH_TRIALS") != "": TRIALS = int(OS.get_environment("BENCH_TRIALS"))
	root.get_node("SettingsManager").SetShootingMode(2)   # Hybrid: 4-way arrows work
	t0 = Time.get_ticks_msec()

func start_trial():
	gm.DebugUnlockAll()
	gm.SelectedClass = HEROES[hero_i]
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("1234")
	gm.StartNewRun()
	stage = 1; t0 = Time.get_ticks_msec()

func spawn_wave():
	for e in get_nodes_in_group("enemies"): e.queue_free()
	var p = pl()
	var angle = trial * TAU / TRIALS
	for w in WAVE:
		var e = load(w[0]).instantiate()
		rm().CurrentRoom.add_child(e)
		e.global_position = p.global_position + (w[1] as Vector2).rotated(angle) * 0.9
	for r in OS.get_environment("BENCH_RELIC").split(",", false): p.GrantRelic(r)
	next_use = 0.0
	var s = p.DebugSnapshot()
	last_hp = s["hp"]; last_wards = s["wards"]; last_coins = s["coins"]
	damage = 0.0
	game_s = 0.0
	wave_start = Time.get_ticks_msec()

func track_damage():
	var p = pl()
	var s = p.DebugSnapshot()
	if s["hp"] < last_hp: damage += last_hp - s["hp"]
	# A Ward absorbs one hit and a Tithe Warden hit costs 3 coins: each counts as one hit (half a heart)
	if s["wards"] < last_wards: damage += last_wards - s["wards"]
	if s["hero"] == "tithe_warden" and s["coins"] < last_coins: damage += (last_coins - s["coins"]) / 3.0
	# Keep the hero alive so every trial runs to the end: refill after counting
	if s["hp"] < s["max_hp"]: p.DebugSetHealth(s["max_hp"])
	if s["hero"] == "tithe_warden" and s["coins"] < 15: p.DebugSetCoins(15)
	s = p.DebugSnapshot()
	last_hp = s["hp"]; last_wards = s["wards"]; last_coins = s["coins"]

func aim(delta):
	var p = pl()
	var enemies = live_enemies()
	if enemies.is_empty(): release_all(); stop_moving(); return
	var nearest = enemies[0]
	for e in enemies:
		if e.global_position.distance_squared_to(p.global_position) < nearest.global_position.distance_squared_to(p.global_position): nearest = e
	var d = nearest.global_position - p.global_position
	var s0 = p.DebugSnapshot()
	walk_to(d, 60.0 if s0["attack"] == 1 else min(220.0, s0["range"] * 0.7))
	var want = ("shoot_right" if d.x > 0 else "shoot_left") if abs(d.x) > abs(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	var charging = p.DebugSnapshot()["attack"] == 2
	if charging:
		# Pyre Acolyte: hold to charge, release to fire the fireball, repeat
		charge_t += delta
		if charge_t > 0.85:
			release_all(); charge_t = 0.0; return
	if want != held:
		release_all()
		Input.action_press(want)
		held = want

func finish():
	release_all()
	var medians = []
	for h in HEROES:
		var times = bench[h][0].duplicate(); times.sort()
		medians.append(times[TRIALS / 2])
	var all_sorted = medians.duplicate(); all_sorted.sort()
	var overall = all_sorted[all_sorted.size() / 2]
	for i in HEROES.size():
		var h = HEROES[i]
		var dmg = bench[h][1].duplicate(); dmg.sort()
		print("BENCH %s clear_s=%.1f damage_hearts=%.1f trials=%s" % [bench[h][2], medians[i], dmg[TRIALS / 2] / 2.0, str(bench[h][0])])
		ok(bench[h][2] + "_clears_wave", medians[i] < MAX_TRIAL_S, "%.1fs" % medians[i])
		# The test runner gives every hero its own process and compares them itself
		if HEROES.size() > 1: ok(bench[h][2] + "_within_2.5x_of_median", medians[i] <= overall * 2.5, "%.1fs vs median %.1fs" % [medians[i], overall])
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _process(delta):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 900000:
		print("TEST TIMEOUT"); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			start_trial()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			spawn_wave()
			stage = 2; t0 = Time.get_ticks_msec()
		2:
			if ms < 200: return false   # let the wave enter the tree
			game_s += delta
			var active := OS.get_environment("BENCH_ACTIVE")
			if active != "" and pl() != null:
				Input.action_release("use_item")
				if game_s >= next_use:
					next_use = game_s + 8.0
					pl().GrantActiveItem(active, 9)
					Input.action_press("use_item")
			track_damage()
			aim(delta)
			var elapsed = (Time.get_ticks_msec() - wave_start) / 1000.0
			if live_enemies().is_empty() or elapsed > MAX_TRIAL_S:
				release_all(); stop_moving()
				var h = HEROES[hero_i]
				if not bench.has(h): bench[h] = [[], [], pl().DebugSnapshot()["hero"]]
				var left = []
				for e in live_enemies(): left.append("%s@%d" % [e.name, int(e.global_position.distance_to(pl().global_position))])
				print("TRIAL %s #%d %.1fs game=%.1fs damage=%.1f left=%s" % [bench[h][2], trial, elapsed, game_s, damage, str(left)])
				bench[h][0].append(snapped(elapsed, 0.1))
				bench[h][1].append(damage)
				gm.EndRun(false)
				trial += 1
				if trial >= TRIALS:
					trial = 0; hero_i += 1
				if hero_i >= HEROES.size(): finish(); return false
				stage = 0; t0 = Time.get_ticks_msec()
	return false
