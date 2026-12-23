extends SceneTree

# Boss deaths (all 3 bosses): the body stays until the burst at 2.5 s while its light dims, the boss is freed, the death slow motion
# really lasts (at least 0.85 s of real time; it used to be cut to ~50 ms by the killing blow's
# hit-stop) and time returns to normal speed afterwards.

var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
# boss no longer counts as a live enemy. Times in real ms (boss deaths use slow motion).
const BOSSES := ["res://scenes/bosses/BossEnemy.tscn", "res://scenes/bosses/ShadowWeaverBoss.tscn", "res://scenes/bosses/VeilSovereignBoss.tscn"]
var t0 := 0
var stage := 0
var idx := 0
var boss
var mat
var aura
var mid_dissolve := -1.0
var mid_energy := -1.0
var kill_ms := 0
var last_slow_ms := 0

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	var scene = load("res://scenes/Game.tscn").instantiate()
	root.add_child(scene)
	current_scene = scene
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 60000: ok("timeout", false); finish(); return false
	if kill_ms > 0 and Engine.time_scale < 0.99: last_slow_ms = Time.get_ticks_msec()
	if stage == 0 and ms > 700:
		boss = load(BOSSES[idx]).instantiate()
		boss.position = Vector2(640, 260)
		current_scene.add_child(boss)
		stage = 1; t0 = Time.get_ticks_msec()
	elif stage == 1 and ms > 300:
		mat = boss.get_node("Sprite2D").material
		aura = boss.get_node_or_null("BossAura")
		ok(BOSSES[idx].get_file() + "_visuals", mat != null and aura != null and boss.get_node_or_null("BossShadow") != null)
		boss.DebugKill()   # past the intro and any phase lock
		kill_ms = Time.get_ticks_msec(); last_slow_ms = kill_ms
		stage = 2; t0 = Time.get_ticks_msec()
	elif stage == 2 and ms > 2200:
		if is_instance_valid(boss):
			mid_dissolve = mat.get_shader_parameter("dissolve") if mat.get_shader_parameter("dissolve") != null else 0.0
			mid_energy = aura.energy if is_instance_valid(aura) else -1.0
		stage = 3; t0 = Time.get_ticks_msec()
	elif stage == 3 and ms > 1300:
		ok(BOSSES[idx].get_file() + "_is_there_until_the_burst", mid_dissolve == 0.0 and mid_energy > 0.0 and mid_energy < 0.8, "dissolve %.2f, light %.2f" % [mid_dissolve, mid_energy])
		ok(BOSSES[idx].get_file() + "_freed", not is_instance_valid(boss))
		ok(BOSSES[idx].get_file() + "_slow_motion_lasts", last_slow_ms - kill_ms >= 850, "%d ms" % (last_slow_ms - kill_ms))
		ok(BOSSES[idx].get_file() + "_time_restored", is_equal_approx(Engine.time_scale, 1.0))
		kill_ms = 0
		idx += 1
		if idx >= BOSSES.size():
			finish()
		else:
			stage = 0; t0 = Time.get_ticks_msec()
	return false
