extends SceneTree

# Boss rules that every boss must keep:
# - Intro gate: a boss neither acts nor takes damage during its 2.4 s intro splash.
# - Ordinary hits on a boss don't freeze the game (hit-stop); hits on normal enemies still do.
# - Bosses resist most knockback.
# - Warnings: every attack that fires is announced at least ~0.35 s ahead (measured from the attack
#   starting to its first tear), with a decal: Goliath ember retch (cone, 0.55 s) and crater leap (landing circle),
#   Weaver spiral (0.6 s) and Widow's Crown (0.7 s), Sovereign rings (0.6 s); the Sovereign's charge
#   line is as wide as its body and as long as the charge.
# - Determinism: a boss's decisions come from its own seeded streams: the same run seed gives the
#   same attack order, and no boss code calls Godot's global GD.Rand* functions.
# - The guard lets the same damage a second through on every difficulty.

const GOLIATH := "res://scenes/bosses/BossEnemy.tscn"
const WEAVER := "res://scenes/bosses/ShadowWeaverBoss.tscn"
const SOVEREIGN := "res://scenes/bosses/VeilSovereignBoss.tscn"
const CIRCLE := 0
const LINE := 1
const RING := 2
const CONE := 3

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

func spawn(path, offset := Vector2(0, -200)):
	var b = load(path).instantiate()
	rm().CurrentRoom.add_child(b)
	b.global_position = pl().global_position + offset
	return b

func tears():
	var n = 0
	for p in get_nodes_in_group("enemy_projectiles"):
		if is_instance_valid(p) and not p.is_queued_for_deletion(): n += 1
	return n

func decals(kind):
	var list = []
	for d in get_nodes_in_group("boss_telegraphs"):
		if is_instance_valid(d) and not d.is_queued_for_deletion() and d.Kind == kind: list.append(d)
	return list

func clear_field():
	for e in get_nodes_in_group("enemies"): e.queue_free()
	for p in get_nodes_in_group("enemy_projectiles"): p.queue_free()
	for d in get_nodes_in_group("boss_telegraphs"): d.queue_free()
	for w in get_nodes_in_group("boss_webs"): w.queue_free()

# Starts an attack and remembers when; first_tear_ms() then reports how long until a tear appeared
func force(id):
	memo["tears_before"] = tears()
	memo["forced_ms"] = Time.get_ticks_msec()
	memo["first_tear_ms"] = -1
	boss.DebugForceAttack(id)

func watch_tears():
	if memo.get("first_tear_ms", 0) == -1 and tears() > memo["tears_before"]:
		memo["first_tear_ms"] = Time.get_ticks_msec() - memo["forced_ms"]

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 150000:
		ok("timeout_at_stage_%d" % stage, false); finish(); return false
	var p = pl()
	if p != null: p.DebugSetHealth(p.DebugSnapshot()["max_hp"])   # keep the hero alive throughout
	watch_tears()
	match stage:
		0:
			if ms < 400: return false
			gm.DebugSetNextSeed("777")
			gm.SelectedClass = 0
			gm.SelectedDifficulty = 0
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			clear_field()
			boss = spawn(GOLIATH)
			next_stage()
		2:
			# Intro gate
			if ms < 300: return false
			var hp = boss.Health
			boss.TakeDamage(5.0, false)
			ok("intro_immune", boss.InIntro and is_equal_approx(boss.Health, hp), "hp %s -> %s" % [hp, boss.Health])
			next_stage()
		3:
			if ms < 1900: return false
			ok("no_attack_during_intro", boss.DebugAttackLog() == "", boss.DebugAttackLog())
			next_stage()
		4:
			if ms < 600: return false   # intro over (2.4 s after spawn)
			var hp = boss.Health
			boss.TakeDamage(5.0, false)
			ok("damage_after_intro", not boss.InIntro and boss.Health < hp, "hp %s -> %s" % [hp, boss.Health])
			ok("boss_hit_no_hitstop", Engine.time_scale > 0.99, str(Engine.time_scale))
			var fly = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
			fly.ChaseRange = 0.0
			rm().CurrentRoom.add_child(fly)
			fly.global_position = pl().global_position + Vector2(200, 100)
			memo["fly"] = fly
			boss.ApplyKnockback(Vector2.RIGHT, 500.0)
			ok("boss_resists_knockback", boss.DebugKnockbackVelocity.length() <= 100.0, "%d px/s from a 500 push" % boss.DebugKnockbackVelocity.length())
			next_stage()
		5:
			if ms < 200: return false
			memo["fly"].TakeDamage(1.0, false)
			ok("light_hit_does_not_freeze", Engine.time_scale > 0.99, str(Engine.time_scale))
			memo["fly"].DebugTakeHit(1.0, 2, true)
			ok("normal_enemy_hit_still_freezes", Engine.time_scale < 0.5, str(Engine.time_scale))
			next_stage()
		6:
			if ms < 300: return false
			for e in get_nodes_in_group("enemy_projectiles"): e.queue_free()
			force("ember_retch")
			ok("goliath_spit_cone_decal", decals(CONE).size() == 1)
			next_stage()
		7:
			if memo["first_tear_ms"] == -1 and ms < 2000: return false
			ok("goliath_spit_warning", memo["first_tear_ms"] >= 500, "%d ms" % memo["first_tear_ms"])
			next_stage()
		8:
			if ms < 1500: return false
			boss.DebugForceAttack("crater_leap")
			next_stage()
		9:
			if ms < 1000: return false   # windup 0.7 s, then in the air
			ok("goliath_landing_marked", decals(CIRCLE).size() == 1, "circles=%d" % decals(CIRCLE).size())
			next_stage()
		10:
			if ms < 2500: return false
			boss.queue_free()
			clear_field()
			boss = spawn(WEAVER, Vector2(0, -220))
			next_stage()
		11:
			if ms < 300: return false
			boss.DebugEndIntro()
			for e in get_nodes_in_group("enemy_projectiles"): e.queue_free()
			boss.DebugHoldAttacks = true
			force("spindle_spiral")
			ok("weaver_spiral_ring_decal", decals(RING).size() >= 1)
			next_stage()
		12:
			if memo["first_tear_ms"] == -1 and ms < 2000: return false
			ok("weaver_spiral_warning", memo["first_tear_ms"] >= 550, "%d ms" % memo["first_tear_ms"])
			next_stage()
		13:
			if ms < 3200: return false   # spiral and its recovery over
			for e in get_nodes_in_group("enemy_projectiles"): e.queue_free()
			next_stage()
		14:
			if ms < 300: return false
			force("widows_crown")
			next_stage()
		15:
			if memo["first_tear_ms"] == -1 and ms < 2000: return false
			ok("weaver_crown_ring_warning", memo["first_tear_ms"] >= 650, "%d ms" % memo["first_tear_ms"])
			next_stage()
		16:
			if ms < 1500: return false
			# Removed in the middle of the move: its rune goes with it
			memo["runes"] = get_nodes_in_group("boss_runes").size()
			boss.queue_free()
			clear_field()
			boss = spawn(SOVEREIGN, Vector2(0, -230))
			next_stage()
		17:
			if ms < 300: return false
			boss.DebugEndIntro()
			ok("weaver_removed_mid_move_leaves_nothing", memo["runes"] == 1 and get_nodes_in_group("boss_runes").is_empty(), "%d -> %d" % [memo["runes"], get_nodes_in_group("boss_runes").size()])
			ok("sovereign_three_subtitles", boss.GetIntroSubtitle(0) != boss.GetIntroSubtitle(1) and boss.GetIntroSubtitle(1) != boss.GetIntroSubtitle(2))
			boss.DebugForceAttack("charge")
			next_stage()
		18:
			if ms < 100: return false
			var lines = decals(LINE)
			ok("sovereign_charge_line_body_wide", lines.size() == 1 and lines[0].Width >= 48.0, "width=%s" % (lines[0].Width if lines.size() > 0 else -1))
			ok("sovereign_charge_line_matches_travel", lines.size() == 1 and absf(lines[0].Length - 517.0) < 2.0, "length=%s" % (lines[0].Length if lines.size() > 0 else -1))
			next_stage()
		19:
			if ms < 3000: return false   # charge, impact ring, rest
			for e in get_nodes_in_group("enemy_projectiles"): e.queue_free()
			next_stage()
		20:
			if ms < 300: return false
			force("rings")
			ok("sovereign_rings_halo_decal", decals(RING).size() >= 1)
			next_stage()
		21:
			if memo["first_tear_ms"] == -1 and ms < 2000: return false
			ok("sovereign_rings_warning", memo["first_tear_ms"] >= 550, "%d ms" % memo["first_tear_ms"])
			next_stage()
		22:
			# Determinism: two Goliaths in the same run (same seed, same floor) make the same choices
			if ms < 2500: return false
			boss.queue_free()
			clear_field()
			boss = spawn(GOLIATH, Vector2(0, -260))
			boss.DebugEndIntro()
			next_stage()
		23:
			if boss.DebugAttackLog().split(",").size() < 4 and ms < 30000: return false
			memo["log_a"] = boss.DebugAttackLog().split(",").slice(0, 4)
			boss.queue_free()
			clear_field()
			boss = spawn(GOLIATH, Vector2(150, -200))   # a different spot: positions must not change the order
			boss.DebugEndIntro()
			next_stage()
		24:
			if boss.DebugAttackLog().split(",").size() < 4 and ms < 30000: return false
			var log_b = boss.DebugAttackLog().split(",").slice(0, 4)
			ok("same_seed_same_attack_order", log_b == memo["log_a"], "%s vs %s" % [str(memo["log_a"]), str(log_b)])
			boss.queue_free()
			clear_field()
			# Code ban: boss code never touches Godot's global random generator
			var offenders = []
			scan_dir("res://scripts/bosses", offenders)
			ok("no_global_random_in_boss_code", offenders.is_empty(), str(offenders))
			for path in [GOLIATH, WEAVER, SOVEREIGN]: check_guard(path)
			finish()
	return false

# Hard and Nightmare give a boss more health, but its guard lets no more damage through
func check_guard(path):
	var health = []
	var rate = []
	for mode in 3:
		gm.SelectedDifficulty = mode
		var b = spawn(path)
		health.append(b.MaxHealth)
		rate.append(b.DebugGuardRate())
		b.queue_free()
	gm.SelectedDifficulty = 0
	ok("guard_ignores_difficulty " + path.get_file(), rate[0] > 0.0 and health[2] > health[1] and health[1] > health[0]
		and is_equal_approx(rate[0], rate[1]) and is_equal_approx(rate[0], rate[2]), "health %s, guard %s" % [str(health), str(rate)])

func scan_dir(path, offenders):
	var dir = DirAccess.open(path)
	if dir == null: offenders.append("cannot open " + path); return
	for f in dir.get_files():
		if not f.ends_with(".cs"): continue
		var text = FileAccess.get_file_as_string(path + "/" + f)
		var n = 0
		for line in text.split("\n"):
			n += 1
			var code = line.strip_edges()
			if code.begins_with("//"): continue
			if code.contains("GD.Rand"): offenders.append("%s:%d" % [f, n])
	for d in dir.get_directories(): scan_dir(path + "/" + d, offenders)
