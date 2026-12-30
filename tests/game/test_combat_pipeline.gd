extends SceneTree

# Phase 1: stat stack, stacking statuses, item pools (rarity, no repeats, seeds), save/restore of
# pools, hit pipeline for blade + tears, Blade Echo, split, homing, active swap-drop.
const BLADESMITH := 1
const WANDERER := 0
const DAMAGE := 1
const PERCENT_ADD := 1
const POISON := 1
const SLOW := 3
const FREEZE := 5
var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}
var flies := []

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

func ev(n): return gm.DebugEventCount(n)

func spawn_fly(offset: Vector2, hp := 999.0):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	f.MaxHealth = hp
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	return f

# One that hovers in place: a wandering fly was sometimes missed by the shot that a check needs
func spawn_still(offset: Vector2) -> Node2D:
	var f: Node2D = spawn_fly(offset)
	f.set_physics_process(false)
	return f

func clear_enemies():
	for e in get_nodes_in_group("enemies"): e.queue_free()

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 90000:
		print("TEST TIMEOUT at stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 300: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			gm.DebugUnlockAll()   # these tests cover items and heroes, not unlocks (Phase 3 test does)
			# Pools: same seed → same items; no repeats until every item was seen; then filler
			var a = gm.DebugDrawSequence("777", 30, 3, 0.0)
			var b = gm.DebugDrawSequence("777", 30, 3, 0.0)
			var c = gm.DebugDrawSequence("778", 30, 3, 0.0)
			ok("pool_deterministic", a == b)
			ok("pool_seed_changes_order", a != c)
			var ids = {}
			for p in a.split(","): ids[p.split(":")[0]] = true
			ok("pool_no_repeats_30", ids.size() == 30, "unique=%d" % ids.size())
			# 100 draws empty the Treasure pool (~45 items); the tail must be plain stat filler
			var many = gm.DebugDrawSequence("777", 100, 3, 0.0).split(",")
			var filler = ["veil_tear", "quickening_shard", "astral_boots", "soul_vessel"]
			var filler_ok = true
			for i in range(95, 100):
				if not (many[i].split(":")[0] in filler): filler_ok = false
			ok("pool_filler_after_empty", filler_ok, str(many.slice(95)))
			# Rarity odds by floor and luck
			var r1 = gm.DebugRareShare(20000, 1, 0.0)
			var r3 = gm.DebugRareShare(20000, 3, 0.0)
			var rl = gm.DebugRareShare(20000, 1, 5.0)
			ok("rare_floor1_5pct", absf(r1 - 0.05) < 0.01, str(r1))
			ok("rare_floor3_25pct", absf(r3 - 0.25) < 0.015, str(r3))
			ok("rare_luck5_15pct", absf(rl - 0.15) < 0.015, str(rl))
			# Seeded Wanderer run
			gm.SelectedClass = WANDERER
			gm.DebugSetNextSeed("424242")
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			var p = pl()
			ok("seed_applied", gm.DebugRunSeed() == "424242", gm.DebugRunSeed())
			memo["items_seed_a"] = rm().DebugRoomItems()
			ok("floor_items_predrawn", memo["items_seed_a"] != "", memo["items_seed_a"])
			ok("predrawn_left_pool", gm.DebugPoolRemoved().split(",").size() >= 2, gm.DebugPoolRemoved())
			# Stat stack: +50% damage buff on 4.0, then removed
			p.DebugAddMod(DAMAGE, PERCENT_ADD, 0.5, "buff:test")
			var d1 = p.DebugSnapshot()["damage"]
			p.DebugRemoveMods("buff:test")
			var d2 = p.DebugSnapshot()["damage"]
			ok("stat_percent_buff", is_equal_approx(d1, 6.0) and is_equal_approx(d2, 4.0), "%s -> %s" % [d1, d2])
			# Prism Storm through the stack: 1 + 1 + 2 + 1 shots, 8% less than 0.36 s
			p.GrantRelic("twin_prism"); p.GrantRelic("trinity_core")
			var s = p.DebugSnapshot()
			ok("prism_storm_stack", s["multishot"] == 5 and absf(s["fire_rate"] - 0.3312) < 0.001, "shots=%d delay=%s" % [s["multishot"], s["fire_rate"]])
			# Status relics stack instead of replacing each other
			p.GrantRelic("viper_fang"); p.GrantRelic("frost_needle")
			ok("statuses_stack", p.DebugSnapshot()["statuses"] == ["Poison", "Slow"], str(p.DebugSnapshot()["statuses"]))
			gm.ReturnToMenu()
			next_stage()
		2:
			if ms < 1200: return false
			gm.ContinueSavedRun()
			next_stage()
		3:
			if ms < 1500 or pl() == null or rm() == null: return false
			var s = pl().DebugSnapshot()
			ok("restore_rebuilds_stats", s["multishot"] == 5 and absf(s["fire_rate"] - 0.3312) < 0.001 and s["statuses"] == ["Poison", "Slow"], str(s))
			ok("restore_room_items", rm().DebugRoomItems() == memo["items_seed_a"], rm().DebugRoomItems())
			ok("restore_seed", gm.DebugRunSeed() == "424242")
			gm.EndRun(false)
			# Same seed again → same floor items
			gm.SelectedClass = WANDERER
			gm.DebugSetNextSeed("424242")
			gm.StartNewRun()
			next_stage()
		4:
			if ms < 1500 or pl() == null or rm() == null: return false
			ok("same_seed_same_items", rm().DebugRoomItems() == memo["items_seed_a"], rm().DebugRoomItems())
			gm.EndRun(false)
			gm.SelectedClass = BLADESMITH
			gm.StartNewRun()
			next_stage()
		5:
			if ms < 1500 or pl() == null or rm() == null: return false
			var p = pl()
			clear_enemies()
			ok("blade_base_shape", p.DebugBladeShape().is_equal_approx(Vector2(120, 54)), str(p.DebugBladeShape()))
			p.GrantRelic("twin_prism"); p.GrantRelic("ghost_needle")
			ok("blade_shape_from_relics", p.DebugBladeShape().is_equal_approx(Vector2(150, 54 * 1.4)), str(p.DebugBladeShape()))
			# No projectile behaviour → no echo
			p.DebugAttack(Vector2.RIGHT)
			memo["echo_without"] = get_nodes_in_group("blade_echo").size()
			# Status relic + blade: the hit goes through the pipeline and poisons
			p.GrantRelic("viper_fang")
			p.DebugAddMod(DAMAGE, 2, -0.9, "test:weak")   # PercentMult: the fly (8 hp) must survive the slash
			next_stage()
		6:
			if ms < 200: return false
			if not memo.has("slashed"):
				# (spawned only now: the earlier test slash has faded and can't kill it)
				flies = [spawn_fly(Vector2(40, 0))]
				memo["hits_before"] = ev("EnemyHit")
				pl().DebugAttack(Vector2.RIGHT); memo["slashed"] = true; return false
			if ms < 500: return false
			var f = flies[0]
			ok("echo_needs_behaviour", memo["echo_without"] == 0)
			ok("blade_hit_via_pipeline", ev("EnemyHit") > memo["hits_before"], "%d -> %d" % [memo["hits_before"], ev("EnemyHit")])
			var alive = is_instance_valid(f) and not f.Dead
			ok("blade_applies_relic_status", alive and f.StatusManager.HasEffect(POISON),
				"alive=%s hp=%s statuses=%s" % [alive, f.Health if alive else -1, str(pl().DebugSnapshot()["statuses"])])
			clear_enemies()
			pl().DebugRemoveMods("test:weak")
			# Piercing relic → each slash also sends a Blade Echo
			pl().GrantRelic("death_scythe")
			pl().DebugAttack(Vector2.LEFT)
			ok("blade_echo_spawned", get_nodes_in_group("blade_echo").size() == 1, str(get_nodes_in_group("blade_echo").size()))
			flies = [spawn_still(Vector2(-160, 0)), spawn_still(Vector2(-200, 0))]
			memo["hp"] = [flies[0].Health, flies[1].Health]
			pl().DebugAttack(Vector2.LEFT)
			next_stage()
		7:
			if ms < 900: return false
			# The piercing echo (40% damage) travels through both flies, out of the blade's reach
			var hit_both = flies[0].Health < memo["hp"][0] and flies[1].Health < memo["hp"][1]
			ok("echo_pierces_far_targets", hit_both, "%s/%s -> %s/%s" % [memo["hp"][0], memo["hp"][1], flies[0].Health, flies[1].Health])
			gm.EndRun(false)
			gm.SelectedClass = WANDERER
			gm.StartNewRun()
			next_stage()
		8:
			if ms < 1500 or pl() == null or rm() == null: return false
			clear_enemies()
			# Split: the tear breaks into two shards on its first hit
			pl().DebugGrantBehaviour("split")
			flies = [spawn_still(Vector2(90, 0))]
			pl().DebugAttack(Vector2.RIGHT)
			memo["shards_max"] = 0
			next_stage()
		9:
			memo["shards_max"] = max(memo["shards_max"], get_nodes_in_group("split_shards").size())
			if ms < 700: return false
			ok("split_makes_two_shards", memo["shards_max"] == 2, str(memo["shards_max"]))
			clear_enemies()
			next_stage()
		10:
			if ms < 200: return false
			# Homing: a fly well above the shot line is hit only by a homing tear
			flies = [spawn_still(Vector2(170, -75))]
			memo["hp_h"] = flies[0].Health
			pl().DebugGrantBehaviour("homing")
			pl().DebugAttack(Vector2.RIGHT)
			next_stage()
		11:
			if ms < 1200: return false
			ok("homing_curves_into_target", flies[0].Health < memo["hp_h"], "%s -> %s" % [memo["hp_h"], flies[0].Health])
			clear_enemies()
			# Active swap: holding Astral Burst (1 charge), take Hourglass → Astral Burst drops here
			var p = pl()
			p.GrantActiveItem("astral_burst", 1)
			var ped = load("res://scenes/items/ItemPedestal.tscn").instantiate()
			ped.SetActive("hourglass_of_time")
			rm().CurrentRoom.add_child(ped)
			ped.global_position = p.global_position + Vector2(0, -150)
			memo["swap_ped"] = ped
			next_stage()
		12:
			if ms < 400: return false
			if not memo.has("walked_on"):
				pl().global_position = memo["swap_ped"].global_position; memo["walked_on"] = true   # walk onto it once it is armed
				t0 = Time.get_ticks_msec(); return false
			if ms < 600: return false
			var s = pl().DebugSnapshot()
			ok("swap_took_new_active", s["active"] == "hourglass_of_time" and s["active_charges"] == 3, str(s["active"]) + ":" + str(s["active_charges"]))
			var dropped = null
			for n in get_nodes_in_group("pickups"):
				if n.has_method("SetActive") and n.ItemId == "astral_burst": dropped = n
			ok("swap_dropped_old_active", dropped != null)
			ok("dropped_waits_for_exit", s["active"] == "hourglass_of_time")
			memo["dropped"] = dropped
			pl().global_position += Vector2(140, 0)   # step off
			next_stage()
		13:
			if ms < 400: return false
			if not memo.has("back"):
				pl().global_position = memo["dropped"].global_position; memo["back"] = true; return false
			if ms < 1000: return false
			var s = pl().DebugSnapshot()
			ok("dropped_keeps_charges", s["active"] == "astral_burst" and s["active_charges"] == 1, str(s["active"]) + ":" + str(s["active_charges"]))
			# Freeze and Slow on an enemy: its speed is cut, then comes back when the effect ends
			clear_enemies()
			memo["frozen"] = spawn_fly(Vector2(150, 0))
			memo["slowed"] = spawn_fly(Vector2(-150, 0))
			next_stage()
		14:
			if ms < 200: return false
			memo["speeds"] = [memo["frozen"].MoveSpeed, memo["slowed"].MoveSpeed]
			memo["frozen"].StatusManager.ApplyEffect(FREEZE, 0.4, 0.0)
			memo["slowed"].StatusManager.ApplyEffect(SLOW, 0.4, 0.0)
			next_stage()
		15:
			if ms < 200: return false
			ok("freeze_and_slow_cut_speed", memo["frozen"].MoveSpeed == 0.0 and absf(memo["slowed"].MoveSpeed - memo["speeds"][1] * 0.55) < 0.1,
				"%s, %s of %s" % [memo["frozen"].MoveSpeed, memo["slowed"].MoveSpeed, str(memo["speeds"])])
			next_stage()
		16:
			if ms < 600: return false
			ok("speed_back_after_freeze_and_slow", memo["speeds"][0] > 0.0 and absf(memo["frozen"].MoveSpeed - memo["speeds"][0]) < 0.1 and absf(memo["slowed"].MoveSpeed - memo["speeds"][1]) < 0.1,
				"%s, %s of %s" % [memo["frozen"].MoveSpeed, memo["slowed"].MoveSpeed, str(memo["speeds"])])
			gm.EndRun(false)
			finish()
	return false
