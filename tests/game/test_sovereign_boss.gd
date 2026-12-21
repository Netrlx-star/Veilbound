extends SceneTree

# Veil Sovereign (final boss): telegraphed sweeps, a parry during the warning staggers it and
# cancels the sweep, it attacks, and its death plays slow motion then restores time.
# The run seed is fixed: it decides the order of the moves. 4242 deals sweeps first and third; with some
# seeds the second sweep comes too late for this test.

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

var gm
var warmup := 0
var started := false
var frame := 0
var player
var arena: Node2D
var boss
var max_proj := 0
var sweeps_seen := 0
var was_sweeping := false
var parry_done := false
var parry_ok := false
var parry_frame := -1
var sweep_gone_after_parry := false
var still_staggered_1s := false
var hits_taken := 0
var died := false
var start_pos := Vector2.ZERO
var max_move := 0.0
var max_speed := 0.0

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")

func _on_health(_c, _m):
	hits_taken += 1

func _physics_process(_delta):
	if not started:
		warmup += 1
		if warmup == 20:
			gm.DebugSetNextSeed("4242")
			gm.StartNewRun()
		started = warmup > 20 and not paused and gm.DebugRunSeed() == "4242" and not get_nodes_in_group("player").is_empty()
		if warmup > 600: ok("run_started", false); finish()
		return false
	frame += 1
	if frame >= 1500:
		ok("timeout", false); finish(); return false
	if frame == 1100:
		ok("time_scale_restored", is_equal_approx(Engine.time_scale, 1.0), str(Engine.time_scale))
		ok("boss_died_signal", died)
		ok("no_sweep_left_after_death", arena.find_child("SweepFx", true, false) == null)
		finish(); return false
	if frame == 20:
		for n in get_nodes_in_group("player"):
			player = n
		player.HealthChanged.connect(_on_health)
		arena = Node2D.new()
		current_scene.add_child(arena)
		boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
		boss.position = player.global_position + Vector2(260, 0)
		boss.EnemyDied.connect(func(): died = true)
		arena.add_child(boss)
		start_pos = boss.global_position
		var spr = boss.get_node("Sprite2D")
		ok("boss_has_name_and_sprite", boss.DisplayName != "" and spr.texture != null, boss.DisplayName)
	if boss == null or not is_instance_valid(boss):
		return false
	if frame > 20 and frame < 900:
		max_proj = max(max_proj, get_nodes_in_group("enemy_projectiles").size())
		max_move = max(max_move, boss.global_position.distance_to(start_pos))
		max_speed = max(max_speed, boss.velocity.length())
		var sweeping = boss.find_child("SweepFx", false, false) != null
		if sweeping and not was_sweeping:
			sweeps_seen += 1
			# Parry the second sweep we see, like a Bladesmith slashing during the warning
			if sweeps_seen == 2 and not parry_done:
				parry_done = true
				boss.OnMeleeHit(Vector2.RIGHT)
				parry_ok = boss.IsStaggered
				parry_frame = frame
		was_sweeping = sweeping
		if parry_frame > 0 and frame == parry_frame + 2: sweep_gone_after_parry = boss.find_child("SweepFx", false, false) == null
		if parry_frame > 0 and frame == parry_frame + 60: still_staggered_1s = boss.IsStaggered
		if frame % 30 == 0: player.Heal(10)
	if frame == 900:
		ok("sweeps_telegraphed", sweeps_seen >= 2, str(sweeps_seen))
		ok("parry_staggers", parry_ok)
		ok("parry_cancels_sweep", sweep_gone_after_parry)
		ok("boss_attacks", max_proj >= 1 or max_speed > 300.0, "proj=%d speed=%d" % [max_proj, max_speed])
		boss.TakeDamage(boss.MaxHealth * 0.55, false)
	if frame == 1000:
		boss.TakeDamage(99999.0, false)
		ok("slow_motion_on_death", Engine.time_scale < 1.0, str(Engine.time_scale))
	return false
