extends SceneTree

# The Veil Sovereign on the boss spine (boss update Phase 5), live, with a fixed seed:
# - The rig: blades stay in its hands, arms and ribbons keep their lengths, whatever the pose.
# - Blade Sweep: the cone fills on the attack's clock (Freeze slows it), hits once for 2; in the double
#   sweep the blades come back the other way and the second warning can be parried too.
# - Blade Charge passes through the hero, hurts once and doesn't push; Exposed 1.3 s at a wall, 0.7 s if it missed.
# - Triple Verdict: three warned lanes, three charges, one ring at the end, Exposed.
# - Judgement Lances: five circles laid where the hero is, each struck 0.9 s later; walking dodges them
#   all, standing still doesn't; a Veil Break clears the circles.
# - Verdict Wall: the lit lane is safe for both waves, anywhere else hurts, the feathers reach the far
#   wall, nothing else starts until they have passed the hero, and a Break calls off the second wave.
# - Phase locks at 70, 40 and 10%, the eclipse palette, and Last Rite: it kneels in the middle, nothing
#   moves it, it takes +50% damage and repeats its rings until it dies.
# Its free fight at the hardest attack tier: test_sovereign_fight.gd.

const RING := 2
const LINE := 1
const CIRCLE := 0
const FREEZE := 5
const FRAGILE := 1

var gm
var boss
var died := false
var center := Vector2.ZERO
var results := []
var now_at := "start"
var done := false
var fighting := false   # past the entrance: the rig is complete
var worst_arm := 0.0
var worst_ribbon := 0.0

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	if done: return
	done = true
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func _process(_d):
	if done: return false
	if Time.get_ticks_msec() > 150000:
		ok("timeout_in_" + now_at, false); finish()
	if fighting and is_instance_valid(boss) and not boss.Dead:
		var rig_node = boss.get_node_or_null("Sprite2D/SovereignPuppet")
		if rig_node != null and boss.get_node_or_null("Sprite2D/BladeRight") != null:
			worst_arm = maxf(worst_arm, rig_node.DebugArmError())
			worst_ribbon = maxf(worst_ribbon, rig_node.DebugRibbonStretch())
	return false

# ── Helpers ──

func secs(s): await create_timer(s).timeout

# Waits until the condition holds; false if it never did
func until(cond: Callable, max_s: float) -> bool:
	var end = Time.get_ticks_msec() + int(max_s * 1000.0)
	while Time.get_ticks_msec() < end:
		if cond.call(): return true
		await physics_frame
	return cond.call()

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func hp(): return pl().DebugSnapshot()["hp"]
func full_hp(): pl().DebugSetHealth(pl().DebugSnapshot()["max_hp"])

func live(group):
	var list = []
	for n in get_nodes_in_group(group):
		if is_instance_valid(n) and not n.is_queued_for_deletion(): list.append(n)
	return list

func decals(kind): return live("boss_telegraphs").filter(func(d): return d.Kind == kind and d.modulate.a > 0.99)
func bullets(): return live("enemy_projectiles").filter(func(p): return p.visible)
func lanes():
	var l = live("boss_lanes")
	return l[0] if l.size() > 0 else null
func rig(): return boss.DebugRig().split(":")
func puppet(): return boss.get_node("Sprite2D/SovereignPuppet")
func idle(): return boss.DebugRunner() == ""
func recovering(): return boss.DebugRunner().contains("Recovery")
func clear_bullets():
	for p in bullets(): p.Despawn()

# Boss at an offset from the room's middle, hero at an offset from the boss; both settled
func place(at, hero_offset):
	clear_bullets(); full_hp()
	boss.global_position = center + at
	boss.velocity = Vector2.ZERO
	pl().global_position = boss.global_position + hero_offset
	pl().velocity = Vector2.ZERO
	await physics_frame
	await physics_frame

func setup():
	gm.SelectedClass = 1   # the Bladesmith
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await secs(1.0)
	await until(func(): return pl() != null and rm() != null, 5.0)
	await secs(0.5)
	for e in live("enemies"): e.queue_free()
	center = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().global_position = center + Vector2(0, 150)
	boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	boss.SpawnFloor = 1
	rm().CurrentRoom.add_child(boss)
	boss.global_position = center + Vector2(0, -100)
	boss.DebugHoldAttacks = true
	died = false
	boss.EnemyDied.connect(func(): died = true)

# ── The fight ──

func run():
	await secs(0.4)
	await setup()
	now_at = "entrance"
	await secs(0.2)
	ok("glides_down_with_wings_spread", rig()[0] == "Spread" and float(rig()[1]) > 60.0, boss.DebugRig())
	ok("rig_parts", boss.get_node_or_null("Sprite2D/BladeLeft") != null and boss.get_node_or_null("Sprite2D/Arms") != null and boss.get_node_or_null("Sprite2D/SovereignPuppet/WingRight") != null)
	await secs(1.3)
	boss.DebugEndIntro()
	fighting = true
	ok("base_hp_330", absf(boss.MaxHealth - 330.0) < 0.1, str(boss.MaxHealth))
	await sweeps()
	await charges()
	await rings()
	await lances()
	await verdict()
	await phases()
	ok("arms_and_blades_stay_together", worst_arm < 0.05, "%.3f px" % worst_arm)
	ok("ribbons_never_stretch", worst_ribbon < 0.02, "%.3f" % worst_ribbon)
	finish()

# The warning cone or strike flash on the boss (by type: a second one gets another node name)
func cone():
	for c in boss.get_children():
		if not c.is_queued_for_deletion() and not c.is_in_group("boss_telegraphs") and "HalfAngle" in c: return c
	return null

func sweeps():
	now_at = "sweeps"
	await place(Vector2(0, 0), Vector2(90, 0))
	var before = hp()
	boss.DebugForceAttack("sweep")
	await secs(0.3)
	ok("sweep_warns_first", cone() != null and hp() == before and rig()[0] == "WindUp", boss.DebugRig())
	var wound = puppet().DebugBladeAngle()
	await until(func(): return hp() < before, 1.0)
	ok("sweep_hits_for_two", before - hp() == 2, "%d -> %d" % [before, hp()])
	await secs(0.15)
	var struck = puppet().DebugBladeAngle()
	ok("blades_swing_across_the_cone", absf(angle_difference(wound, struck)) > 1.8, "%.2f -> %.2f" % [wound, struck])
	await until(idle, 3.0)

	# Freeze: the cone fills at the attack's half speed
	await place(Vector2(0, 0), Vector2(90, 0))
	boss.StatusManager.ApplyEffect(FREEZE, 1.2, 0.0)
	boss.DebugForceAttack("sweep")
	await secs(0.55)
	ok("frozen_cone_fills_slowly", cone() != null and cone().Progress > 0.2 and cone().Progress < 0.6, str(cone().Progress if cone() != null else -1.0))
	await until(idle, 4.0)
	await secs(1.0)

	# The double sweep: other way round, and the second warning is a parry too
	await place(Vector2(0, 0), Vector2(60, 0))
	pl().DebugInvincible = true
	boss.DebugResetBreak()
	boss.DebugForceAttack("sweep2")
	await secs(0.3)
	var side1 = puppet().Side
	await until(func(): return boss.DebugRunner().ends_with(":2"), 1.5)
	await secs(0.25)
	ok("second_sweep_comes_back", puppet().Side == -side1)
	pl().global_position = boss.global_position + Vector2(60, 0)
	var warned = cone() != null and cone().Progress < 1.0
	pl().DebugAttack(Vector2.LEFT)
	await secs(0.15)
	ok("second_sweep_can_be_parried", warned and boss.IsReeling and cone() == null and rig()[0] == "Reel", boss.DebugRig())
	await secs(1.1)
	ok("back_on_guard_after_the_reel", not boss.IsReeling and rig()[0] == "Guard", boss.DebugRig())
	pl().DebugInvincible = false

func charges():
	now_at = "charge"
	# A long open lane: straight through the hero
	await place(Vector2(-350, 0), Vector2(230, 0))
	var before = hp()
	var stood = pl().global_position
	boss.DebugForceAttack("charge")
	await until(func(): return hp() < before, 2.0)
	ok("charge_hurts", before - hp() == 2, "%d -> %d" % [before, hp()])
	await until(recovering, 2.5)
	ok("charge_passes_through", boss.global_position.x > stood.x + 100.0 and pl().global_position.distance_to(stood) < 3.0 and before - hp() == 2,
		"boss %s hero moved %.1f" % [boss.global_position - stood, pl().global_position.distance_to(stood)])
	ok("charge_leaves_afterimages", boss.DebugAfterimages() >= 6, str(boss.DebugAfterimages()))
	ok("one_ring_after_the_charge", bullets().size() == 8, str(bullets().size()))
	ok("missed_wall_short_opening", boss.IsExposed)
	await secs(0.85)
	ok("missed_wall_opening_ends", not boss.IsExposed)
	await until(idle, 2.0)

	# Into a wall: a long opening
	await place(Vector2(380, 0), Vector2(100, 90))
	pl().DebugInvincible = true
	boss.DebugForceAttack("charge")
	await secs(0.3)
	pl().global_position = boss.global_position + Vector2(130, 0)
	await until(recovering, 2.5)
	await secs(0.95)
	ok("stuck_in_the_wall_longer", boss.IsExposed and boss.global_position.x > center.x + 500.0, str(boss.global_position - center))
	await until(idle, 2.0)

	# Into a wall at a shallow angle: it must not slide along it out of the painted lane
	await place(Vector2(-300, -196), Vector2(400, -80))
	var from = boss.global_position
	var lane = Vector2(400, -80).normalized()
	var off = 0.0
	boss.DebugForceAttack("charge")
	var end = Time.get_ticks_msec() + 4000
	while not recovering() and Time.get_ticks_msec() < end:
		off = maxf(off, absf((boss.global_position - from).cross(lane)))
		await physics_frame
	ok("charge_stays_in_its_lane", off < 12.0 and boss.global_position.distance_to(from) > 250.0, "%.1f px off after %.0f" % [off, boss.global_position.distance_to(from)])
	await until(idle, 3.0)

	now_at = "triple"
	await place(Vector2(-200, 0), Vector2(200, 60))
	boss.DebugForceAttack("triple_verdict")
	var lanes_seen = {}
	var rings_seen = 0
	var began = Time.get_ticks_msec()
	while not recovering() and Time.get_ticks_msec() - began < 7000:
		for l in decals(LINE): lanes_seen[l.get_instance_id()] = l.Length
		rings_seen = maxi(rings_seen, bullets().size())
		pl().global_position = center + Vector2(200, 60).rotated((Time.get_ticks_msec() - began) / 900.0)
		await physics_frame
	ok("triple_verdict_one_ring_at_the_end", rings_seen == 0 and bullets().size() == 8, "%d before, %d at the end" % [rings_seen, bullets().size()])
	ok("triple_verdict_three_lanes", lanes_seen.size() == 3, str(lanes_seen.values()))
	await secs(1.2)
	ok("triple_verdict_leaves_it_exposed", boss.IsExposed)
	await until(idle, 2.0)

func rings():
	now_at = "rings"
	await place(Vector2(0, 0), Vector2(0, 220))
	boss.DebugForceAttack("rings3")
	await until(func(): return bullets().size() > 0, 1.5)
	await physics_frame
	var fragile = bullets().filter(func(p): return p.Kind == FRAGILE).size()
	ok("rings_plus_four_fragile", bullets().size() == 17 and fragile == 4, "%d tears, %d fragile" % [bullets().size(), fragile])
	await until(recovering, 3.0)
	ok("rings_plus_three_rings", bullets().size() >= 45, str(bullets().size()))
	await until(idle, 3.0)
	pl().DebugInvincible = false

func lances():
	now_at = "lances"
	await place(Vector2(0, -150), Vector2(0, 250))
	var before = hp()
	boss.DebugForceAttack("judgement_lances")
	ok("lances_raise_the_blades", rig()[0] == "Raise", boss.DebugRig())
	await until(func(): return decals(CIRCLE).size() == 1, 1.0)
	var shown = Engine.get_physics_frames()   # game time: 60 a second
	ok("lance_under_the_hero", decals(CIRCLE)[0].global_position.distance_to(pl().global_position) < 2.0 and decals(CIRCLE)[0].Radius == 40.0)
	await until(func(): return hp() < before, 2.0)
	var lead = Engine.get_physics_frames() - shown
	ok("lance_strikes_after_0_9s", lead >= 51 and lead <= 58, "%d ticks" % lead)
	await until(recovering, 3.0)
	ok("lances_leave_no_circle", decals(CIRCLE).is_empty(), str(decals(CIRCLE).size()))
	await until(idle, 2.0)

	# Walking at 170 px/s (the slowest hero does 190) is enough for all five
	await place(Vector2(0, -150), Vector2(-300, 250))
	await secs(1.0)
	before = hp()
	var circles = {}
	boss.DebugForceAttack("judgement_lances")
	while not recovering() and not idle():
		for d in decals(CIRCLE): circles[d.get_instance_id()] = true
		pl().global_position += Vector2(170.0 / 60.0, 0)
		await physics_frame
	ok("walking_dodges_every_lance", hp() == before and circles.size() == 5, "%d circles, %d -> %d" % [circles.size(), before, hp()])
	await until(idle, 2.0)

	await place(Vector2(0, -150), Vector2(0, 250))
	before = hp()
	boss.DebugResetBreak()
	boss.DebugForceAttack("judgement_lances")
	await until(func(): return decals(CIRCLE).size() >= 2, 2.0)
	boss.DebugAddBreak(100.0)
	await secs(0.3)
	ok("break_clears_the_circles", boss.IsBroken and decals(CIRCLE).is_empty() and rig()[0] == "Kneel", boss.DebugRig())
	await secs(1.2)
	ok("no_lance_after_a_break", hp() == before)
	await until(func(): return not boss.IsBroken, 3.0)
	boss.DebugResetBreak()

func verdict():
	now_at = "verdict"
	await place(Vector2(0, 0), Vector2(-250, 60))
	var before = hp()
	boss.DebugForceAttack("verdict_wall")
	await physics_frame
	var l = lanes()
	var lane = l.Lanes
	var from_left = l.FromLeft
	ok("lanes_show_at_once", l != null and lane.size() == 2 and from_left and bullets().is_empty(), str(lane))
	pl().global_position.y = lane[0]
	await until(func(): return l.Launched == 1, 2.5)
	ok("it_hangs_at_the_wall", boss.global_position.x < center.x - 480.0 and absf(boss.global_position.y - lane[0]) < 3.0, str(boss.global_position - center))
	var first_wave = bullets().size()
	await until(func(): return l.Launched == 2, 2.0)
	ok("two_waves", first_wave >= 10 and bullets().size() >= first_wave + 10, "%d then %d" % [first_wave, bullets().size()])
	ok("exposed_at_the_wall", await until(func(): return boss.IsExposed, 0.2))
	# The first wave passes the hero at this distance after ~1.5 s: then over to the second lane
	var hero_x = pl().global_position.x
	await until(func(): return bullets().filter(func(b): return b.global_position.x > hero_x + 25.0).size() >= 10, 3.0)
	while absf(pl().global_position.y - lane[1]) > 2.0:   # walking, at 180 px/s
		pl().global_position.y = move_toward(pl().global_position.y, lane[1], 3.0)
		await physics_frame
	ok("nothing_new_until_the_waves_have_passed", not boss.DebugCanUse("rings3") or l.HasPassed(pl().global_position))
	await until(func(): return l.HasPassed(pl().global_position), 4.0)
	ok("the_lane_is_safe", hp() == before, "%d -> %d" % [before, hp()])
	ok("then_it_may_attack_again", boss.DebugCanUse("rings3"))
	var far = -9999.0
	while bullets().size() > 0 and far < 9000.0:
		for b in bullets(): far = maxf(far, b.global_position.x - center.x)
		await physics_frame
	ok("feathers_reach_the_far_wall", far > 540.0, "%.0f" % far)
	await secs(0.4)
	ok("lanes_go_with_the_last_wave", lanes() == null)
	await until(idle, 2.0)

	# Outside the lane
	await place(Vector2(0, 0), Vector2(250, 60))
	boss.DebugForceAttack("verdict_wall")
	await physics_frame
	l = lanes()
	lane = l.Lanes
	ok("comes_from_the_nearer_wall", not l.FromLeft)
	pl().global_position.y = lane[0] + (120.0 if lane[0] < center.y else -120.0)
	before = hp()
	await until(func(): return hp() < before, 5.0)
	ok("outside_the_lane_hurts", hp() < before)
	await until(idle, 3.0)
	clear_bullets()
	await until(func(): return lanes() == null, 6.0)

	# Broken between the waves: the first one keeps its lane, the second never comes
	await place(Vector2(0, 0), Vector2(-250, 60))
	boss.DebugResetBreak()
	boss.DebugForceAttack("verdict_wall")
	await physics_frame
	l = lanes()
	await until(func(): return l.Launched == 1, 2.5)
	await secs(0.3)
	boss.DebugAddBreak(100.0)
	await secs(1.0)
	ok("break_calls_off_the_second_wave", boss.IsBroken and l.Launched == 1 and l.Lanes.size() == 1 and bullets().size() <= 15, "%d waves" % l.Launched)
	await until(func(): return not boss.IsBroken, 3.0)
	clear_bullets()
	boss.DebugResetBreak()
	await until(func(): return lanes() == null, 6.0)

func phases():
	pl().DebugInvincible = true
	var locks = [0.7, 0.4, 0.1]
	for i in 3:
		now_at = "phase_%d" % (i + 2)
		await place(Vector2(200, -80), Vector2(0, 200))
		if i == 2:   # caught in the middle of Verdict Wall
			boss.DebugForceAttack("verdict_wall")
			await secs(0.8)
		boss.TakeDamage(99999.0, false)
		ok("phase_lock_at_%d" % int(locks[i] * 100), absf(boss.Health - boss.MaxHealth * locks[i]) < 0.1, str(boss.Health / boss.MaxHealth))
		await secs(0.75)
		ok("phase_%d_untouchable" % (i + 2), boss.InTransition and boss.IsInvulnerable and not boss.DebugTouchesHero() and lanes() == null, boss.DebugRig())
		if i < 2: ok("phase_%d_rises" % (i + 2), rig()[0] == "Spread" and float(rig()[1]) > 15.0 and rig()[3] == ("1" if i == 1 else "0"), boss.DebugRig())
		await until(func(): return not boss.InTransition, 2.0)
		ok("phase_%d_begins" % (i + 2), boss.DebugPhase() == i + 1 and float(rig()[1]) == 0.0, "%d %s" % [boss.DebugPhase(), boss.DebugRig()])

	now_at = "last_rite"
	ok("kneels_in_the_middle", boss.global_position.distance_to(center) < 1.0 and rig()[0] == "Kneel" and boss.IsExposed, "%s %s" % [boss.global_position - center, boss.DebugRig()])
	var health = boss.Health
	boss.TakeDamage(2.0, false)
	ok("last_rite_takes_half_again", absf(health - boss.Health - 3.0) < 0.01, str(health - boss.Health))
	pl().global_position = center + Vector2(0, 180)
	boss.DebugHoldAttacks = false
	boss.ApplyKnockback(Vector2.RIGHT, 900.0)
	var first = await until(func(): return bullets().size() > 0, 3.0)
	ok("last_rite_rings_of_twelve", first and bullets().size() == 12, str(bullets().size()))
	await secs(1.0)
	ok("nothing_moves_it", boss.global_position.distance_to(center) < 1.0, str(boss.global_position - center))
	await until(func(): return boss.DebugAttackLog().split(",", false).slice(-2) == PackedStringArray(["last_rite", "last_rite"]), 9.0)
	ok("last_rite_repeats", boss.DebugAttackLog().ends_with("last_rite,last_rite"), boss.DebugAttackLog())
	boss.TakeDamage(99999.0, false)
	await physics_frame
	ok("then_it_dies", died and bullets().is_empty() and Engine.time_scale < 1.0, "%s %d" % [died, bullets().size()])
	await secs(2.0)
	ok("time_restored", is_equal_approx(Engine.time_scale, 1.0), str(Engine.time_scale))
