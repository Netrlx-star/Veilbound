extends SceneTree

# Projectile rules without a dedicated check elsewhere:
# - Proc guard: on-hit effects react to a hit and to its proc, but not to a proc of a proc
#   (CombatPipeline.MaxProcDepth = 2), so chains of effects can never loop forever.
# - Bounce: a shot with the bounce behaviour comes back off a wall instead of ending there.
# - Boomerang: a shot turns around at half its range and ends when it reaches the player.

const RANGE := 5
const FLAT := 0
var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func shots():
	var list = []
	for s in get_nodes_in_group("player_projectiles"):
		if is_instance_valid(s) and not s.is_queued_for_deletion(): list.append(s)
	return list

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 60000:
		ok("timeout_at_stage_%d" % stage, false); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			gm.DebugUnlockAll()
			gm.SelectedClass = 0
			gm.SelectedDifficulty = 0
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			for e in get_nodes_in_group("enemies"): e.queue_free()
			# Proc guard: PreHit (what on-hit effects listen to) fires for depth 0 and 1, not 2
			var fly = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
			fly.ChaseRange = 0.0
			fly.MaxHealth = 1000.0
			rm().CurrentRoom.add_child(fly)
			fly.global_position = pl().global_position + Vector2(0, -250)
			memo["fly"] = fly
			next_stage()
		2:
			if ms < 200: return false
			var fly = memo["fly"]
			var counts = []
			for depth in [0, 1, 2]:
				var before = gm.DebugEventCount("PreHit")
				pl().DebugHitAtProcDepth(fly, depth)
				counts.append(gm.DebugEventCount("PreHit") - before)
			ok("on_hit_effects_react_to_hit_and_proc", counts[0] == 1 and counts[1] == 1, str(counts))
			ok("proc_of_proc_triggers_nothing", counts[2] == 0, str(counts))
			fly.queue_free()
			# Bounce: long range so the shot reaches the right wall
			var p = pl()
			p.DebugGrantBehaviour("bounce")
			p.DebugAddMod(RANGE, FLAT, 1500.0, "test:range")
			p.global_position += Vector2(0, -160)   # off the line of the side doors, so the shot meets solid wall
			next_stage()
		3:
			if ms < 150: return false
			var p = pl()
			p.DebugAttack(Vector2.RIGHT)
			memo["went_left"] = false
			memo["max_x"] = p.global_position.x
			next_stage()
		4:
			for s in shots():
				memo["max_x"] = max(memo["max_x"], s.global_position.x)
				if s.Direction.x < -0.5: memo["went_left"] = true
			if ms < 2000: return false
			ok("bounce_comes_back_off_wall", memo["went_left"] and memo["max_x"] > pl().global_position.x + 400.0, "max_x=%d" % memo["max_x"])
			for s in shots(): s.queue_free()
			# Boomerang (without bounce): normal range, turns at half range, ends at the player
			var p = pl()
			p.DebugRemoveMods("test:range")
			p.DebugRemoveBehaviour("bounce")
			p.DebugGrantBehaviour("boomerang")
			p.DebugAttack(Vector2.DOWN)   # toward the open middle of the room
			memo["turned"] = false
			memo["far"] = 0.0
			next_stage()
		5:
			var p = pl()
			var live = shots()
			for s in live:
				memo["far"] = max(memo["far"], p.global_position.distance_to(s.global_position))
				if s.Direction.y < -0.5: memo["turned"] = true
			if ms < 300: return false
			if live.is_empty() or ms > 4000:
				ok("boomerang_turns_back", memo["turned"], "furthest=%d px" % memo["far"])
				ok("boomerang_turns_near_half_range", memo["far"] > 100.0 and memo["far"] < 260.0, "furthest=%d px (range %d)" % [memo["far"], p.DebugSnapshot()["range"]])
				ok("boomerang_ends_at_player", live.is_empty(), ("ended after %d ms" if live.is_empty() else "still flying after %d ms") % ms)
				finish()
	return false
