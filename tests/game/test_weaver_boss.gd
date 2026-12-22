extends SceneTree

# The Shadow Weaver on the boss spine (boss update Phase 4), live, with a fixed seed.
# First half as the Bladesmith (blade), second half as the Wanderer (tears):
# - Veil Step: she fades hittable, is untouchable while gone, comes out on the ring and doesn't hurt a
#   hero standing there; a Veil Break in the fade or in the veil brings her back whole.
# - Silk Snare: webs cut by one slash, torn by three tears (not by tears fired from inside), at most 4.
# - Egg Clutch: 3 sacs; popping one feeds the Break meter once; the rest hatch after 4 s into flies that
#   drop nothing and count as no kill; no second clutch while the brood would be over 4.
# - A bomb whose blast only reaches a web's edge breaks it, a homing tear finds a sac, Astral Burst breaks all.
# - While she can't be hurt, a slash leaves no status and running statuses wait (and still end afterwards).
# - Loom Lattice: no web left, 4 threads, nothing hurts before the pluck, a thread hits once, a cell is safe.
# - Phase locks at 66% and 33%: the floor is cleared and the hanging Weaver touches nobody.
# - Widow's Crown: three needle volleys of three; one slash through a volley is worth 36 Break, not 100.
# - Death clears webs, sacs and brood, also in the middle of the veil.

const RING := 2
const LINE := 1
const FREEZE := 5
const POISON := 1
const SLOW := 3
const BLEED := 4
const PARRYABLE := 2

var gm
var boss
var center := Vector2.ZERO
var results := []
var now_at := "start"
var done := false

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
	if not done and Time.get_ticks_msec() > 150000:
		ok("timeout_in_" + now_at, false); finish()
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

func webs(): return live("boss_webs").filter(func(w): return not w.IsGone)
func sacs(): return live("boss_sacs").filter(func(s): return not s.IsDone)
func decals(kind): return live("boss_telegraphs").filter(func(d): return d.Kind == kind)
func bullets(): return live("enemy_projectiles").filter(func(p): return p.visible)
func needles(): return bullets().filter(func(p): return p.Kind == PARRYABLE)
func flies(): return live("enemies").filter(func(e): return e != boss)
func rig(): return boss.DebugRig().split(":")

func whole():
	return not boss.DebugVeiled() and boss.collision_layer != 0 and float(rig()[3]) < 0.01 and decals(RING).is_empty()

func clear_bullets():
	for p in bullets(): p.Despawn()

func place(offset):
	boss.global_position = center + Vector2(0, -60)
	boss.velocity = Vector2.ZERO
	pl().global_position = boss.global_position + offset

func idle(): return boss.DebugRunner() == ""

func setup(hero_index):
	gm.SelectedClass = hero_index
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await secs(1.0)
	await until(func(): return pl() != null and rm() != null, 5.0)
	await secs(0.5)
	for e in live("enemies"): e.queue_free()
	center = pl().global_position
	boss = load("res://scenes/bosses/ShadowWeaverBoss.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = center + Vector2(0, -160)
	boss.DebugHoldAttacks = true

func spawn_web(at):
	var w = load("res://scripts/bosses/WebZone.cs").new()
	rm().CurrentRoom.add_child(w)
	w.global_position = at
	return w

# ── The fight ──

func run():
	await secs(0.4)
	await setup(1)
	now_at = "entrance"
	await secs(0.2)
	ok("entrance_hangs_on_her_thread", rig()[0] == "Hang" and float(rig()[2]) > 100.0, boss.DebugRig())
	await secs(1.2)
	boss.DebugEndIntro()
	ok("weaver_rig_parts", boss.get_node_or_null("Sprite2D/WeaverPuppet") != null and boss.get_node_or_null("Sprite2D/Abdomen") != null)
	ok("weaver_hp_retuned", absf(boss.MaxHealth - 260.0) < 0.1, str(boss.MaxHealth))
	await veil_step()
	await webs_blade()
	await eggs()
	await lattice()
	await phases_and_crown()
	await death()
	await tears()
	finish()

func veil_step():
	now_at = "veil_step"
	full_hp(); place(Vector2(0, 170))
	await secs(0.3)
	boss.DebugForceAttack("veil_step")
	await secs(0.25)
	var ring = decals(RING)
	var h0 = boss.Health
	boss.TakeDamage(5.0, false)
	ok("veil_fade_is_hittable", boss.Health < h0 and not boss.DebugVeiled() and float(rig()[3]) > 0.2, "%.1f -> %.1f, %s" % [h0, boss.Health, boss.DebugRig()])
	var spot = ring[0].global_position if ring.size() == 1 else Vector2.ZERO
	ok("veil_ring_marks_a_far_spot", ring.size() == 1 and spot.distance_to(pl().global_position) >= 189.0, "%d rings, %.0f px" % [ring.size(), spot.distance_to(pl().global_position)])
	ok("veil_happens", await until(func(): return boss.DebugVeiled(), 1.0))
	var h1 = boss.Health
	boss.TakeDamage(5.0, false)
	ok("veiled_untouchable", boss.Health == h1 and boss.collision_layer == 0 and not boss.DebugTouchesHero())
	# The hero runs onto the ring: she comes out on top of them and must not hurt them
	var hp0 = hp()
	pl().global_position = spot + Vector2(6, 0)
	ok("comes_out_on_the_ring", await until(func(): return not boss.DebugVeiled(), 1.0) and boss.global_position.distance_to(spot) < 3.0, "%.1f px off" % boss.global_position.distance_to(spot))
	await secs(0.25)
	ok("no_contact_damage_on_arrival", hp() == hp0 and boss.collision_layer != 0 and not boss.DebugTouchesHero(), "%d -> %d" % [hp0, hp()])
	pl().global_position = spot + (center - spot).normalized() * 150.0
	clear_bullets()
	ok("fan_of_five", await until(func(): return bullets().size() >= 5, 1.0) and bullets().size() == 5, str(bullets().size()))
	ok("touches_again_after_step_off", boss.DebugTouchesHero())
	await until(idle, 2.0)
	await secs(0.1)
	ok("rig_at_rest_after_veil_step", whole() and rig()[0] == "Normal", boss.DebugRig())

	for veiled in [false, true]:
		clear_bullets(); full_hp(); place(Vector2(0, 170)); boss.DebugResetBreak()
		boss.DebugForceAttack("veil_step")
		if veiled: await until(func(): return boss.DebugVeiled(), 1.5)
		else: await secs(0.3)
		var was = boss.DebugVeiled()
		boss.DebugAddBreak(100.0)
		await secs(0.3)   # the ring on the floor takes a moment to fade
		var h2 = boss.Health
		boss.TakeDamage(5.0, false)
		ok("break_in_%s_brings_her_back" % ("veil" if veiled else "fade"), was == veiled and boss.IsBroken and whole() and boss.Health < h2, "%s broken %s layer %d" % [boss.DebugRig(), boss.IsBroken, boss.collision_layer])
		await until(func(): return not boss.IsBroken, 4.0)

	# Freeze slows the whole move down together: at 0.7 s she is still fading, not stuck invisible
	place(Vector2(0, 170))
	boss.StatusManager.ApplyEffect(FREEZE, 4.0, 0.0)
	boss.DebugForceAttack("veil_step")
	await secs(0.7)
	ok("frozen_veil_step_stays_in_time", not boss.DebugVeiled() and float(rig()[3]) < 0.85 and decals(RING).size() == 1, boss.DebugRig())
	await until(idle, 6.0)
	clear_bullets()

func webs_blade():
	now_at = "webs"
	place(Vector2(0, 170))
	boss.DebugForceAttack("silk_snare")
	await secs(0.7)
	ok("snare_two_webs_one_on_the_hero", webs().size() == 2 and webs().any(func(w): return w.global_position.distance_to(pl().global_position) < 2.0), str(webs().size()))
	await until(idle, 3.0)
	for i in 2:
		boss.DebugForceAttack("silk_snare2")
		await secs(0.6)
		await until(idle, 3.0)
	ok("never_more_than_four_webs", webs().size() == 4, str(webs().size()))
	for w in webs(): w.Dissolve()
	await secs(0.7)
	var web = spawn_web(pl().global_position + Vector2(95, 0))
	await secs(0.7)
	ok("web_active", web.IsActive)
	pl().DebugAttack(Vector2.RIGHT)
	await secs(0.15)
	ok("one_slash_cuts_a_web", not is_instance_valid(web) or web.IsGone)

func eggs():
	now_at = "eggs"
	full_hp(); place(Vector2(0, 170)); boss.DebugResetBreak()
	ok("clutch_allowed_with_no_brood", boss.DebugCanUse("egg_clutch"))
	boss.DebugForceAttack("egg_clutch")
	var swell = 1.0
	while sacs().is_empty() and boss.DebugRunner() != "":
		swell = maxf(swell, float(boss.DebugAbdomen().split(",")[0]))
		await physics_frame
	ok("abdomen_pulses_while_laying", swell > 1.05, "%.2f" % swell)
	var t0 = Time.get_ticks_msec()
	var near = 9999.0
	for s in sacs(): near = minf(near, s.global_position.distance_to(pl().global_position))
	ok("three_sacs_not_on_the_hero", sacs().size() == 3 and near >= 119.0, "%d sacs, nearest %.0f px" % [sacs().size(), near])
	await secs(0.4)
	pl().DebugInvincible = true
	var target = sacs()[0]
	pl().global_position = target.global_position + Vector2(-40, 0)
	await physics_frame
	var b0 = boss.DebugBreak()
	pl().DebugAttack(Vector2.RIGHT)
	await secs(0.15)
	var gain = boss.DebugBreak() - b0
	ok("slash_pops_a_sac_for_ten_break", sacs().size() == 2 and absf(gain - 10.0) < 0.5, "%d sacs, +%.1f" % [sacs().size(), gain])
	place(Vector2(0, 170))
	ok("no_second_clutch_over_the_cap", not boss.DebugCanUse("egg_clutch"))
	ok("sacs_hatch", await until(func(): return flies().size() == 2, 6.0), str(flies().size()))
	var hatch_ms = Time.get_ticks_msec() - t0
	ok("hatching_takes_four_seconds", hatch_ms >= 4000 and hatch_ms < 5000, "%d ms" % hatch_ms)
	var summons = flies().all(func(f): return f.IsSummon and f.Champion == 0)
	var drops0 = live("pickups").size()
	var kills0 = gm.DebugEventCount("EnemyKilled")
	for f in flies(): f.TakeDamage(999.0, false)
	await secs(0.3)
	ok("brood_counts_as_no_kill", gm.DebugEventCount("EnemyKilled") == kills0, "%d -> %d" % [kills0, gm.DebugEventCount("EnemyKilled")])
	# The control: the same fly without the flag does count
	var wild = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	rm().CurrentRoom.add_child(wild)
	wild.global_position = center + Vector2(300, 120)
	await physics_frame
	wild.TakeDamage(999.0, false)
	await secs(0.2)
	ok("ordinary_fly_does_count", gm.DebugEventCount("EnemyKilled") == kills0 + 1, str(gm.DebugEventCount("EnemyKilled")))
	for p in live("pickups"): p.queue_free()
	ok("brood_drops_nothing", summons and live("pickups").size() == drops0 and boss.DebugBrood() == 0, "summons %s, %d -> %d pickups, brood %d" % [summons, drops0, live("pickups").size(), boss.DebugBrood()])
	pl().DebugInvincible = false

func thread_dist(p):
	var d = 9999.0
	for t in live("boss_threads"): d = minf(d, t.DistanceTo(p))
	return d

func lattice():
	now_at = "lattice"
	for round_no in 2:
		var safe = round_no == 1
		clear_bullets(); full_hp(); place(Vector2(0, 200))
		await secs(1.1)   # an old hit's invulnerability must not hide this one
		var web = spawn_web(center + Vector2(200, 100))
		var hp0 = hp()
		boss.DebugForceAttack("loom_lattice")
		var t0 = Time.get_ticks_msec()
		await secs(0.3)
		if not safe:
			ok("glide_clears_webs_and_touches_nobody", web.IsGone and not boss.DebugTouchesHero() and boss.collision_layer != 0)
		await until(func(): return live("boss_threads").size() > 0, 2.0)
		if safe:
			# Step off the thread into the nearest cell
			var from = pl().global_position
			for r in range(0, 80, 4):
				var found = false
				for k in 16:
					var p = from + Vector2.from_angle(k * TAU / 16.0) * r
					if thread_dist(p) > 24.0: pl().global_position = p; found = true; break
				if found: break
		else:
			ok("four_threads_one_through_the_hero", live("boss_threads").size() == 4 and thread_dist(pl().global_position) < 1.0, "%d, %.1f px" % [live("boss_threads").size(), thread_dist(pl().global_position)])
			ok("she_hangs_at_the_far_wall", boss.global_position.y - rm().CurrentRoom.global_position.y < 130.0 and rig()[0] == "Hang", "y %.0f, %s" % [boss.global_position.y - rm().CurrentRoom.global_position.y, boss.DebugRig()])
		var hit_ms = -1
		while Time.get_ticks_msec() - t0 < 3600:
			if hit_ms < 0 and hp() < hp0: hit_ms = Time.get_ticks_msec() - t0
			await physics_frame
		if safe:
			ok("a_cell_between_threads_is_safe", hp() == hp0 and hit_ms < 0, "%d -> %d" % [hp0, hp()])
		else:
			ok("pluck_hits_once_after_the_warning", hp0 - hp() == 1 and hit_ms >= 2500, "%d -> %d at %d ms" % [hp0, hp(), hit_ms])
			ok("exposed_after_the_pluck", boss.IsExposed and live("boss_threads").is_empty(), str(live("boss_threads").size()))
		await until(idle, 3.0)
		await secs(0.2)

func phases_and_crown():
	now_at = "phases"
	for phase in [1, 2]:
		full_hp(); clear_bullets(); boss.DebugResetBreak(); place(Vector2(0, 170))
		boss.DebugForceAttack("egg_clutch")
		await until(func(): return sacs().size() == 3, 2.0)
		var web = spawn_web(center + Vector2(250, 0))
		await secs(0.1)
		if phase == 1:
			boss.StatusManager.ApplyEffect(POISON, 0.4, 3.0)
			boss.StatusManager.ApplyEffect(SLOW, 0.4, 0.0)
		boss.TakeDamage(boss.MaxHealth * 0.5, false)
		var want = boss.MaxHealth * (0.66 if phase == 1 else 0.33)
		ok("hp_held_at_phase_%d" % (phase + 1), absf(boss.Health - want) < 1.0, "%.1f of %.1f" % [boss.Health, want])
		await secs(0.6)
		ok("phase_%d_clears_the_floor" % (phase + 1), sacs().is_empty() and (not is_instance_valid(web) or web.IsGone))
		ok("phase_%d_hangs_and_touches_nobody" % (phase + 1), rig()[0] == "Hang" and float(rig()[2]) > 20.0 and not boss.DebugTouchesHero() and boss.IsInvulnerable, boss.DebugRig())
		if phase == 1:
			ok("statuses_wait_while_untouchable", boss.StatusManager.HasEffect(POISON) and boss.StatusManager.HasEffect(SLOW) and absf(boss.Health - want) < 1.0, "%.1f HP" % boss.Health)
			pl().global_position = boss.global_position + Vector2(0, 45)
			pl().DebugAttack(Vector2.UP)
			await secs(0.15)
			ok("refused_slash_leaves_no_status", boss.IsInvulnerable and not boss.StatusManager.HasEffect(BLEED) and boss.DebugKnockbackVelocity == Vector2.ZERO)
			pl().global_position = boss.global_position + Vector2(0, 170)
		await secs(1.0)
		if phase == 1:
			await secs(0.4)
			ok("statuses_end_and_speed_returns", not boss.StatusManager.HasEffect(SLOW) and not boss.StatusManager.HasEffect(POISON) and boss.MoveSpeed >= 69.0, "%.0f px/s" % boss.MoveSpeed)
		ok("phase_%d_starts_whole" % (phase + 1), boss.DebugPhase() == phase and whole() and boss.DebugTouchesHero() and float(rig()[2]) == 0.0, "%d %s" % [boss.DebugPhase(), boss.DebugRig()])

	now_at = "crown"
	clear_bullets(); pl().DebugInvincible = true; place(Vector2(0, 150)); boss.DebugResetBreak()
	boss.DebugForceAttack("widows_crown")
	var t0 = Time.get_ticks_msec()
	var volleys = 0; var gold_ms = []; var needle_ms = []; var seen = {}
	var gain = -1.0
	while Time.get_ticks_msec() - t0 < 5200:
		var now = Time.get_ticks_msec() - t0
		# (the last volley's lines take a moment to fade)
		if decals(LINE).size() == 3 and gold_ms.size() == volleys and (needle_ms.is_empty() or now - needle_ms[-1] > 400): gold_ms.append(now)
		var fresh = needles().filter(func(n): return not n.IsDeflected and n.global_position.distance_to(boss.global_position) < 20.0)
		if fresh.size() >= 3 and (needle_ms.is_empty() or now - needle_ms[-1] > 500):
			needle_ms.append(now); volleys += 1
		# One slash into the first volley
		if volleys == 1 and gain < 0.0:
			var close = needles().filter(func(n): return n.global_position.distance_to(pl().global_position) < 42.0)
			if close.size() == 3:
				var b0 = boss.DebugBreak()
				pl().DebugAttack(Vector2.UP)
				await secs(0.12)
				gain = boss.DebugBreak() - b0
		await physics_frame
	ok("crown_three_volleys", volleys == 3 and gold_ms.size() == 3, "%s after gold %s" % [needle_ms, gold_ms])
	var lead = 9999
	for i in mini(gold_ms.size(), needle_ms.size()): lead = mini(lead, needle_ms[i] - gold_ms[i])
	ok("crown_gold_lines_warn_first", lead >= 330 and lead < 500, "%d ms" % lead)
	ok("one_slash_through_a_volley_is_36_break", gain >= 30.0 and gain <= 40.0 and not boss.IsBroken, "%.1f" % gain)
	ok("crown_leaves_her_exposed", boss.IsExposed and live("boss_runes").is_empty() and decals(LINE).is_empty(), boss.DebugRunner())
	await until(idle, 3.0)
	pl().DebugInvincible = false

func death():
	now_at = "death"
	clear_bullets(); full_hp(); place(Vector2(0, 170))
	boss.DebugForceAttack("egg_clutch")
	await until(func(): return sacs().size() == 3, 2.0)
	var web = spawn_web(center + Vector2(250, 0))
	boss.DebugForceAttack("veil_step")
	await until(func(): return boss.DebugVeiled(), 2.0)
	boss.DebugKill()
	await secs(0.4)
	ok("death_in_the_veil_clears_everything", (not is_instance_valid(boss) or boss.Dead) and sacs().is_empty() and (not is_instance_valid(web) or web.IsGone) and decals(RING).is_empty(),
		"dead %s, %d sacs, %d rings" % [not is_instance_valid(boss) or boss.Dead, sacs().size(), decals(RING).size()])
	await secs(5.0)
	ok("nothing_hatches_after_her_death", flies().is_empty(), str(flies().size()))

func tears():
	now_at = "tears"
	await setup(0)
	await secs(1.0)
	boss.DebugEndIntro()
	pl().DebugInvincible = true
	boss.global_position = center + Vector2(0, -200)
	pl().global_position = center + Vector2(-150, 60)
	# Fired from inside: these tears leave the web alone
	var web = spawn_web(pl().global_position)
	await secs(0.7)
	for i in 3:
		pl().DebugAttack(Vector2.RIGHT)
		await secs(0.2)
	ok("tears_from_inside_dont_tear", is_instance_valid(web) and not web.IsGone and web.DebugTornBy() == 0, str(web.DebugTornBy()))
	pl().global_position += Vector2(-110, 0)
	for i in 2:
		pl().DebugAttack(Vector2.RIGHT)
		await secs(0.35)
	ok("two_tears_only_fray_it", is_instance_valid(web) and not web.IsGone and web.DebugTornBy() == 2, str(web.DebugTornBy()))
	pl().DebugAttack(Vector2.RIGHT)
	await secs(0.35)
	ok("third_tear_breaks_it", not is_instance_valid(web) or web.IsGone)
	boss.DebugForceAttack("egg_clutch")
	await until(func(): return sacs().size() == 3, 2.0)
	await secs(0.4)
	var target = sacs()[0]
	var side = -1.0 if target.global_position.x > center.x else 1.0
	pl().global_position = target.global_position + Vector2(60 * side, 0)
	pl().DebugAttack(Vector2(-side, 0))
	await secs(0.4)
	ok("a_tear_pops_a_sac", sacs().size() == 2, str(sacs().size()))

	# Homing: aimed 40° past a sac, only a tear that steers toward sacs can reach it
	target = sacs()[0]
	pl().global_position = target.global_position + Vector2(140 if target.global_position.x < center.x else -140, 0)
	var toward = (target.global_position - pl().global_position).normalized()
	boss.global_position = center + Vector2(450 if target.global_position.x < center.x else -450, -180)   # she must not be the nearer target
	await physics_frame   # until then the physics space still has her at the old place, beside the hero
	await physics_frame
	pl().DebugGrantBehaviour("homing")
	pl().DebugAttack(toward.rotated(deg_to_rad(40.0)))
	await secs(0.7)
	pl().DebugRemoveBehaviour("homing")
	ok("homing_tear_finds_a_sac", not is_instance_valid(target) or target.IsDone)

	# Explosions: a bomb 150 px from a web's centre reaches its edge (110 + 70)
	for s in sacs(): s.Wither()
	pl().global_position = center + Vector2(-300, 150)
	web = spawn_web(center + Vector2(150, 60))
	var far = spawn_web(center + Vector2(-300, 60))
	var bomb = load("res://scenes/items/BombEntity.tscn").instantiate()
	rm().CurrentRoom.add_child(bomb)
	bomb.global_position = center + Vector2(0, 60)
	await secs(1.6)
	ok("bomb_breaks_a_web_at_its_edge", (not is_instance_valid(web) or web.IsGone) and is_instance_valid(far) and not far.IsGone)
	pl().GrantActiveItem("astral_burst", 2)
	pl().DebugUseActive()
	await secs(0.1)
	ok("astral_burst_breaks_every_web", not is_instance_valid(far) or far.IsGone)
