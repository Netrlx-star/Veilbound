extends SceneTree

# The procedural animation toolkit (scripts/bosses/rig/) and the Weaver's planted feet:
# - Springs (second-order dynamics) settle on their target; damping < 1 overshoots, a negative
#   initial response first moves the wrong way (anticipation), and a huge time step stays stable.
# - Two-bone IK keeps both segment lengths, clamps out-of-reach targets, bends to the asked side.
# - A Verlet chain keeps its anchor fixed and its links from stretching while swung around.
# - Gait: feet stay planted under small moves, step when the body travels, the two leg groups are
#   never in the air at once, no group is starved, planted feet never slide, and feet are never
#   dragged far from where they belong, over speeds 20-200 px/s at 30, 60 and 144 fps, with
#   out-of-sync feet and a squash of the body.
# - Pixel snapping: angle steps and pre-rotated frame choice.
# - Live (fixed seed): the Shadow Weaver's feet step while it fights, never with both groups at once,
#   a planted foot never slides and none is left far behind; a teleport is detected on the frame the
#   body jumps and the feet are put straight down under it (not walked or snapped by the safety net).
# - The afterimage pool reuses at most its size and every copy fades.

var lab
var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}
var boss

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func nums(s):
	var out = []
	for p in s.split(","): out.append(float(p))
	return out

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func puppet():
	return boss.find_child("WeaverPuppet", true, false)

func pure_checks():
	# Springs
	var crit = nums(lab.Spring(3.0, 1.0, 0.0, 3.0))
	ok("spring_settles", absf(crit[0] - 1.0) < 0.01, str(crit))
	ok("spring_critical_no_overshoot", crit[1] <= 1.01, str(crit))
	var bouncy = nums(lab.Spring(3.0, 0.3, 0.0, 3.0))
	ok("spring_underdamped_overshoots", bouncy[1] > 1.1 and absf(bouncy[0] - 1.0) < 0.05, str(bouncy))
	var antic = nums(lab.Spring(3.0, 0.5, -1.0, 3.0))
	ok("spring_negative_r_anticipates", antic[2] < -0.02 and absf(antic[0] - 1.0) < 0.05, str(antic))
	var big = lab.SpringBigStep(3.0, 0.5, 1.0)
	ok("spring_stable_on_slow_frames", is_finite(big) and absf(big - 1.0) < 0.5, str(big))
	# IK
	var a = nums(lab.Ik(Vector2(20, 10), 18.0, 22.0, 1.0))
	ok("ik_keeps_lengths", absf(a[0] - 18.0) < 0.01 and absf(a[1] - 22.0) < 0.01, str(a))
	ok("ik_reaches_target_in_range", a[2] < 0.01, str(a))
	var far = nums(lab.Ik(Vector2(200, 0), 18.0, 22.0, 1.0))
	ok("ik_clamps_out_of_reach", absf(far[0] - 18.0) < 0.01 and absf(far[1] - 22.0) < 0.01 and absf(far[2] - 160.0) < 0.1, str(far))
	var neg = nums(lab.Ik(Vector2(20, 10), 18.0, 22.0, -1.0))
	ok("ik_bend_side", a[3] != neg[3], "%s vs %s" % [a[3], neg[3]])
	# Chain
	var ch = nums(lab.Chain())
	ok("chain_does_not_stretch", ch[0] < 0.001, "max stretch %.2f%%" % (ch[0] * 100.0))
	ok("chain_stays_mostly_taut", ch[2] < 0.25, "max slack %.1f%%" % (ch[2] * 100.0))
	ok("chain_anchor_fixed", ch[1] < 0.001, str(ch[1]))
	# Gait: "steps,overlap,maxPull,slides,safetyPlants,teleports,minGroupSteps"
	var still = nums(lab.Gait(0.0, 2.0, 9.0, 60.0, 0.0, 0.0))
	ok("gait_no_steps_when_still", still[0] == 0, str(still))
	var small = nums(lab.Gait(4.0, 1.0, 9.0, 60.0, 0.0, 0.0))   # 4 px in total: under the threshold
	ok("gait_feet_planted_under_small_moves", small[0] == 0 and small[3] == 0, str(small))
	var walk = nums(lab.Gait(70.0, 3.0, 9.0, 60.0, 0.0, 0.0))
	ok("gait_steps_while_walking", walk[0] >= 16 and walk[6] >= 8, str(walk))
	ok("gait_groups_never_overlap", walk[1] == 0, str(walk))
	ok("gait_planted_feet_never_slide", walk[3] == 0, str(walk))
	ok("gait_feet_never_dragged_far", walk[2] <= 9.0 * 2.5 + 70.0 / 60.0 + 1.0 and walk[4] == 0, str(walk))
	var sweep = nums(lab.GaitSweep(9.0))
	# Model: one threshold + one quick step of travel + up to 0.7 threshold of squash shift = 3 thresholds
	ok("gait_sweep_keeps_up", sweep[0] <= 3.0, "worst %.2f thresholds behind at %d px/s, %d fps" % [sweep[0], sweep[6], sweep[7]])
	ok("gait_sweep_no_overlap_or_slide", sweep[1] == 0 and sweep[2] == 0, str(sweep))
	ok("gait_sweep_no_safety_net_or_false_teleport", sweep[3] == 0 and sweep[4] == 0, str(sweep))
	ok("gait_sweep_no_group_starved", sweep[5] == 0, str(sweep))
	# Pixel snapping
	ok("angle_quantized_to_16_steps", absf(lab.QuantizeAngle(0.21, 16) - TAU / 16.0) < 0.0001, str(lab.QuantizeAngle(0.21, 16)))
	ok("frame_for_angle", lab.FrameForAngle(PI, 16) == 8 and lab.FrameForAngle(-TAU / 16.0, 16) == 15, "%d %d" % [lab.FrameForAngle(PI, 16), lab.FrameForAngle(-TAU / 16.0, 16)])

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	lab = load("res://scripts/bosses/rig/RigLab.cs").new()
	pure_checks()
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 90000:
		ok("timeout_at_stage_%d" % stage, false); finish(); return false
	var p = pl()
	if p != null: p.DebugSetHealth(p.DebugSnapshot()["max_hp"])
	match stage:
		0:
			if ms < 400: return false
			gm.SelectedClass = 0
			gm.SelectedDifficulty = 0
			gm.DebugSetNextSeed("4242")
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			for e in get_nodes_in_group("enemies"): e.queue_free()
			boss = load("res://scenes/bosses/ShadowWeaverBoss.tscn").instantiate()
			rm().CurrentRoom.add_child(boss)
			boss.global_position = pl().global_position + Vector2(0, -200)
			next_stage()
		2:
			if ms < 3000: return false   # entrance (descending on its thread) and intro
			boss.DebugEndIntro()
			memo["steps0"] = puppet().DebugSteps()
			puppet().DebugResetPull()
			next_stage()
		3:
			if ms < 4000: return false   # it walks, attacks, maybe teleports
			var pp = puppet()
			ok("weaver_feet_step_while_fighting", pp.DebugSteps() > memo["steps0"] + 8, "%d -> %d" % [memo["steps0"], pp.DebugSteps()])
			ok("weaver_gait_groups_never_overlap", pp.DebugOverlapFrames() == 0, str(pp.DebugOverlapFrames()))
			ok("weaver_planted_feet_never_slide", pp.DebugSlideFrames() == 0, str(pp.DebugSlideFrames()))
			ok("weaver_feet_never_left_far_behind", pp.DebugMaxPull() <= 9.0 * 3.0 and pp.DebugSafetyPlants() == 0,
				"max pull %.1f px, safety plants %d" % [pp.DebugMaxPull(), pp.DebugSafetyPlants()])
			memo["tries"] = 0
			next_stage()
		4:
			if ms < 300: return false
			# Force a teleport and watch for the jump (the target can be the same spot: try again)
			memo["pos"] = boss.global_position
			memo["tele"] = puppet().DebugTeleports()
			memo["safety"] = puppet().DebugSafetyPlants()
			memo["tries"] += 1
			boss.DebugForceAttack("veil_step")
			next_stage()
		5:
			var pp = puppet()
			if pp.DebugTeleports() > memo["tele"]:
				ok("weaver_teleport_detected_on_jump", boss.global_position.distance_to(memo["pos"]) > 9.0 * 2.5,
					"jumped %.0f px" % boss.global_position.distance_to(memo["pos"]))
				ok("weaver_feet_planted_under_it_after_teleport", pp.DebugPullNow() <= 1.0 and pp.DebugSafetyPlants() == memo["safety"],
					"pull %.2f px, safety plants %d -> %d" % [pp.DebugPullNow(), memo["safety"], pp.DebugSafetyPlants()])
				stage = 7; t0 = Time.get_ticks_msec()
				return false
			if ms > 1500:
				if memo["tries"] < 3:
					stage = 4; t0 = Time.get_ticks_msec()   # no jump this time
				else:
					ok("weaver_teleport_detected_on_jump", false, "no teleport seen in 3 tries")
					stage = 7; t0 = Time.get_ticks_msec()
		7:
			if ms < 300: return false
			# Afterimages
			var pool = load("res://scripts/bosses/rig/AfterimagePool.cs").new()
			current_scene.add_child(pool)
			var src = boss.get_node("Sprite2D")
			for i in 12: pool.Spawn(src)
			ok("afterimages_reuse_pool", pool.CreatedCount == 8 and pool.ActiveCount == 8, "%d created, %d active" % [pool.CreatedCount, pool.ActiveCount])
			memo["pool"] = pool
			next_stage()
		8:
			if ms < 500: return false
			ok("afterimages_fade_out", memo["pool"].ActiveCount == 0, str(memo["pool"].ActiveCount))
			finish()
	return false
