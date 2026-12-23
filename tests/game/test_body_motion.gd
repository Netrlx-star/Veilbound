extends SceneTree

# How the figures move: an attack's picture starts on the strike and is over before the next one, blade heroes swing two ways
# with the same reach, shots push the figure back, dash and charge have a pose, feet kick up dust. All of it is picture only: the
# body that collides never moves with it. Runs at a fixed 60 frames a second, once with the private art and once without
# (VEILBOUND_ART_MANIFEST names a file that doesn't exist).
const STRIKE := {  # column of the sheet that shows the strike; the second one is the second swing
	0: [2], 1: [4, 5], 2: [2], 3: [2, 2], 5: [2], 6: [2, 3], 7: [3]
}
const FIRE_DELAY := 2

var gm
var fx
var art := false
var results := []
var trace := []

func ok(label: String, cond: bool, detail = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func frames(n: int) -> void:
	for i in n: await process_frame

func ticks(n: int) -> void:
	for i in n: await physics_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func start(hero: int) -> void:
	for a in ["dash", "shoot_facing", "move_right"]: Input.action_release(a)
	gm.EndRun(false)
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("77")
	gm.StartNewRun()
	await frames(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await process_frame
	await frames(60)
	pl().DebugInvincible = true
	pl().global_position = rm().CurrentRoom.global_position + Vector2(400, 330)
	fx = get_first_node_in_group("hit_effects")
	await clear()

func clear() -> void:
	for g in ["enemies", "player_projectiles", "hero_sparks", "enemy_projectiles", "obstacles"]:
		for e in get_nodes_in_group(g): e.queue_free()
	await frames(40)
	fx.DebugClear()

func pic() -> Dictionary: return pl().DebugPicture()

func slash():
	for n in current_scene.find_children("*", "Area2D", true, false):
		if n.get("SweepDegrees") != null and not n.is_queued_for_deletion(): return n
	return null

func run() -> void:
	await frames(10)
	await start(0)
	art = pic()["column"] >= 0
	print("TEST INFO private art: ", art)
	for hero in STRIKE: await swings(hero)
	await body_form()
	await recoil()
	await charge()
	await dash()
	await dash_with_attack_held()
	await hurt_wins()
	await mummer()
	await dust()
	await dust_only_of_steps()
	await recoil_while_walking()
	await charge_faces_the_shot()
	await facing()
	await arriving()
	await fly_and_chaser()
	await charger()
	await shooter()
	await shooter_warns()
	await turret()
	await slime()
	await enemy_ends()
	await glow_ends_with_death()
	await pushed_into_a_wall()
	await room_entry()
	finish()

# Frames until the picture of an attack is over
func length() -> int:
	var n := 0
	trace = []
	while pic()["one_shot"] and n < 120:
		trace.append(pic()["column"])
		await process_frame
		n += 1
	return n

func strike(name: String, column: int) -> void:
	pl().DebugAttack(Vector2.RIGHT)
	if art: ok("strike_at_once_" + name, pic()["column"] == column, pic())
	var n: int = await length()
	var most: float = pl().DebugSnapshot()["fire_rate"] * 0.85 * 60.0
	ok("over_in_time_" + name, n <= ceili(most) + 1, "%d of %.1f" % [n, most])
	if art: ok("end_pose_is_seen_" + name, n >= mini(7, floori(most) - 1), "%d %s" % [n, trace])

func swings(hero: int) -> void:
	await start(hero)
	var blade: bool = pl().DebugSnapshot()["attack"] == 1
	for rate in ["", "_fast"]:
		if rate != "": pl().DebugAddMod(FIRE_DELAY, 2, -0.5, "test:fast")
		await frames(60)
		await strike("%d%s" % [hero, rate], STRIKE[hero][0])
		if blade and STRIKE[hero].size() > 1: await strike("%d%s_second" % [hero, rate], STRIKE[hero][1])
	pl().DebugRemoveMods("test:fast")
	if blade: await two_ways(hero)
	await clear()

func two_ways(hero: int) -> void:
	await frames(60)
	var shapes := []
	var ways := []
	for i in 3:
		pl().DebugAttack(Vector2.RIGHT)
		var s = slash()
		ways.append(s.Backhand)
		shapes.append(s.find_children("*", "CollisionPolygon2D", true, false)[0].polygon)
		await frames(20)
	ok("swings_alternate_%d" % hero, ways == [false, true, false], ways)
	ok("same_reach_%d" % hero, shapes[0] == shapes[1] and shapes[0].size() > 2)
	pl().DebugAttack(Vector2.RIGHT)
	await frames(40)
	pl().DebugAttack(Vector2.RIGHT)
	ok("order_starts_again_%d" % hero, slash().Backhand == false)
	await frames(20)

func press_dash() -> void:
	Input.action_press("dash")
	await ticks(2)
	Input.action_release("dash")

func body_form() -> void:
	await start(7)
	await press_dash()
	ok("body_form", pl().DebugSnapshot()["form_body"])
	if art: ok("dash_pose_of_new_form", pic()["anim"] == "dash" and pic()["column"] == 7, pic())
	await frames(60)
	await strike("body", 2)
	await strike("body_second", 2)
	ok("rest_after_swap", pic()["offset"] == Vector2.ZERO)

func recoil() -> void:
	await start(0)
	var p = pl()
	var home: Vector2 = p.global_position
	var rest: Vector2 = pic()["scale"]
	# A new attack starts its picture again, also when the last one still shows
	p.DebugAttack(Vector2.RIGHT)
	await frames(8)
	var late: int = pic()["column"]
	p.DebugAttack(Vector2.RIGHT)
	if art: ok("picture_starts_again", late > 2 and pic()["column"] == 2, "%d %s" % [late, pic()])
	await frames(60)
	for way in [Vector2.RIGHT, Vector2.UP]:
		p.DebugAttack(way)
		ok("recoil_three_units", pic()["offset"].is_equal_approx(-way * 3.0), pic()["offset"])
		ok("recoil_squash", pic()["scale"] != rest)
		ok("body_stays", p.global_position == home)
		await frames(7)
		ok("recoil_back_in_100_ms", pic()["offset"].length() < 0.05, pic()["offset"])
		await frames(40)
		ok("shape_back", (pic()["scale"] - rest).length() < 0.01, pic()["scale"])
	await start(2)
	pl().DebugFireball(Vector2.RIGHT)
	ok("fireball_pushes_harder", pic()["offset"].is_equal_approx(Vector2(-4, 0)), pic()["offset"])
	if art: ok("fireball_strike", pic()["anim"] == "fireball" and pic()["column"] == 5, pic())

func charge() -> void:
	await start(2)
	Input.action_press("shoot_facing")
	await ticks(6)
	ok("a_tap_shows_no_hand", pic()["anim"] != "charge")
	await ticks(8)
	if art: ok("hand_goes_up", pic()["anim"] == "charge", pic())
	await ticks(50)
	Input.action_release("shoot_facing")
	await ticks(2)
	if art: ok("released", pic()["anim"] == "fireball", pic())
	await frames(60)
	ok("charge_over", pic()["anim"] != "charge")

func dash() -> void:
	for hero in STRIKE:
		await start(hero)
		if hero == 7: continue   # its new form is tested above
		pl().DebugAttack(Vector2.RIGHT)
		await press_dash()
		if art: ok("dash_breaks_the_swing_%d" % hero, pic()["anim"].begins_with("dash"), pic())
		var n := 0
		while pl().DebugSnapshot()["dashing"] and n < 60:
			await physics_frame
			n += 1
		await ticks(2)
		ok("dash_pose_ends_%d" % hero, not pic()["anim"].begins_with("dash"), pic())

func hurt_wins() -> void:
	await start(0)
	var p = pl()
	p.DebugAttack(Vector2.RIGHT)
	p.DebugInvincible = false
	p.DebugSetHealthPool(50)
	p.TakeDamage(1)
	if art: ok("hurt_breaks_the_swing", pic()["anim"] == "hurt", pic())
	await press_dash()
	if art: ok("dash_does_not_hide_hurt", pic()["anim"] == "hurt", pic())
	await frames(20)
	p.DebugAttack(Vector2.RIGHT)
	if art: ok("attack_does_not_hide_hurt", pic()["anim"] == "hurt", pic())
	await frames(60)
	ok("all_over", not pic()["one_shot"] and not pic()["anim"].begins_with("dash"), pic())
	# Death ends every move of the picture
	await start(0)
	p = pl()
	p.DebugInvincible = false
	p.DebugAttack(Vector2.RIGHT)
	p.DebugSetHealthPool(1)
	p.TakeDamage(1)
	ok("death_at_rest", pic()["offset"] == Vector2.ZERO, pic())
	if art: ok("death_wins", pic()["anim"] == "death", pic())
	await frames(20)

func dust() -> void:
	await start(0)
	var sm = root.get_node("SettingsManager")
	for low in [false, true]:
		sm.SetLowGraphics(low)
		fx.DebugClear()
		var most := 0
		Input.action_press("move_right")
		for i in 60:
			await physics_frame
			most = maxi(most, fx.DebugDust())
		Input.action_release("move_right")
		ok("steps_low_%s" % low, most == (0 if low else 2), most)
		await frames(40)
		fx.DebugClear()
		await press_dash()
		ok("dash_dust_low_%s" % low, fx.DebugDust() == (3 if low else 6), fx.DebugDust())
		await frames(40)
		ok("dust_settles_low_%s" % low, fx.DebugDust() == 0)
	sm.SetLowGraphics(false)
	fx.DebugClear()
	pl().DebugAttack(Vector2.UP)
	await frames(2)
	ok("standing_kicks_up_nothing", fx.DebugDust() == 0)

# ── Enemies ──

func foe(offset: Vector2, kind: String, still := false):
	var f = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	f.SpawnSeed = 12345
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	f.set_physics_process(not still)
	f.DebugSetHealth(5000.0)
	return f

# Rows of the packs: 0 looks down, 1 up, 2 left, 3 right. Every enemy looks at the hero
func facing() -> void:
	if not art: return
	await start(0)
	for kind in ["Slime", "Fly", "Chaser", "Charger", "Shooter", "Turret"]:
		var rows := []
		for from in [Vector2(0, -200), Vector2(0, 200), Vector2(200, 0), Vector2(-200, 0)]:
			var f = foe(from, kind)
			await ticks(3)
			rows.append(f.get_node("Sprite2D/ActorVisual").DebugRow)
			f.queue_free()
		ok("looks_at_the_hero_" + kind, rows == [0, 1, 2, 3], rows)

func rest_of(f) -> Vector2: return Vector2(2, 2) if f.HasAnimatedArt else Vector2.ONE

func arriving() -> void:
	await clear()
	for kind in ["Fly", "Turret"]:
		seed(5)
		var clean := randi()
		seed(5)
		var f = foe(Vector2(200, 0), kind, false)
		var radius: float = f.HalfWidth
		if art: ok("arrives_high_and_narrow_" + kind, f.DebugPicture()["scale"].is_equal_approx(rest_of(f) * Vector2(0.8, 1.2)), f.DebugPicture())
		ok("fully_visible_" + kind, f.modulate.a == 1.0 and f.visible)
		await ticks(2)
		ok("arrival_dust_" + kind, fx.DebugDust() == 6, fx.DebugDust())
		await ticks(13)
		ok("arrived_" + kind, f.DebugPicture()["scale"].is_equal_approx(rest_of(f)), f.DebugPicture())
		ok("body_same_" + kind, f.HalfWidth == radius)
		if kind == "Turret": ok("no_draw_from_the_run", randi() == clean)
		f.queue_free()
		await frames(40)

func fly_and_chaser() -> void:
	var a = foe(Vector2(300, 0), "Fly")
	var b = foe(Vector2(300, 100), "Fly")
	var high := 0.0
	var same := true
	for i in 120:
		await physics_frame
		high = maxf(high, a.DebugPicture()["offset"].length())
		if absf(a.DebugPicture()["offset"].y - b.DebugPicture()["offset"].y) > 0.2: same = false
	ok("fly_hovers_at_most_two", high > 1.5 and high <= 2.001, high)
	ok("each_its_own_rhythm", not same)
	var status = a.get_children().filter(func(n): return n.has_method("ApplyChill"))[0]
	status.ApplyEffect(5, 2.0, 0.0)
	await ticks(2)
	var there: Vector2 = a.DebugPicture()["offset"]
	await ticks(20)
	ok("frozen_does_not_bob", a.DebugPicture()["offset"] == there and there != Vector2.INF, status.HasEffect(5))
	await clear()
	for side in [1, -1]:
		var c = foe(Vector2(300 * side, 0), "Chaser")
		await ticks(50)
		if art: ok("leans_into_its_walk_%d" % side, absf(c.DebugPicture()["tilt"] + 3.0 * side) < 0.2, c.DebugPicture()["tilt"])
		c.global_position = pl().global_position + Vector2(40 * side, 0)
		for i in 60:
			await physics_frame
			if c.DebugPicture()["anim"].begins_with("attack"): break
		if art: ok("contact_swing_on_the_strike_%d" % side, c.DebugPicture()["column"] == 5, c.DebugPicture())
		await clear()

func charger() -> void:
	var c = foe(Vector2(420, 0), "Charger")
	var tilt := 0.0
	var steps := 0
	var trail := 0
	for i in 400:
		await physics_frame
		if c.velocity.length() > 300.0:
			tilt = minf(tilt, c.DebugPicture()["tilt"])
			trail = maxi(trail, fx.DebugDust())
		elif trail == 0 and i > 40: steps = maxi(steps, fx.DebugDust())
	if art: ok("charge_leans_five", tilt < -4.5 and tilt >= -5.001, tilt)
	ok("dust_of_steps", steps >= 2 and steps <= 4, steps)   # two steps may overlap
	ok("dust_trail", trail > 6, trail)
	await clear()

func shooter() -> void:
	var s = foe(Vector2(280, 0), "Shooter")
	for i in 200:
		await physics_frame
		if not get_nodes_in_group("enemy_projectiles").is_empty(): break
	var bullet = get_nodes_in_group("enemy_projectiles")[0]
	ok("shot_leaves_the_body", bullet.global_position.distance_to(s.global_position) < 8.0, bullet.global_position - s.global_position)
	var off: Vector2 = s.DebugPicture()["offset"]
	ok("shooter_recoils", off.x > 2.5 and off.x <= 4.0, off)
	if art: ok("shooter_strike", s.DebugPicture()["column"] == 5, s.DebugPicture())
	await ticks(10)
	ok("shooter_back", s.DebugPicture()["offset"].length() < 0.05, s.DebugPicture())
	await clear()

func turret() -> void:
	var t = foe(Vector2(250, 0), "Turret")
	var before := {}
	for i in 200:
		before = t.DebugPicture()
		await physics_frame
		if not get_nodes_in_group("enemy_projectiles").is_empty(): break
	ok("glow_is_on_what_is_seen", before["glow"].r > 1.6, before["glow"])
	ok("old_sprite_stays_hidden", not before["old_sprite"])
	if art:
		ok("shrinks_while_it_glows", absf(before["scale"].x - 1.88) < 0.02, before["scale"])
		ok("springs_when_it_fires", t.DebugPicture()["scale"].x > 2.05, t.DebugPicture()["scale"])
	await ticks(16)
	ok("turret_at_rest", t.DebugPicture()["scale"].is_equal_approx(rest_of(t)) and t.DebugPicture()["glow"].is_equal_approx(Color.WHITE) and t.DebugPicture()["tilt"] == 0.0, t.DebugPicture())
	await clear()

func slime() -> void:
	var s = foe(Vector2(300, 0), "Slime")
	await ticks(45)
	fx.DebugClear()
	var most := 0
	for i in 60:
		await physics_frame
		most = maxi(most, fx.DebugDust())
		if i % 6 == 0: s.DebugTakeHit(1.0, 1, false)
	ok("landing_dust", most == 4, most)
	await ticks(200)
	if art: ok("right_size_after_ten_hits", s.DebugPicture()["scale"].is_equal_approx(Vector2(2, 2)), s.DebugPicture())
	ok("no_jump_left", s.DebugPicture()["offset"] == Vector2.ZERO, s.DebugPicture())
	await clear()

# A foe that dies while it hovers, leans or arrives is at rest at once
func enemy_ends() -> void:
	for kind in ["Fly", "Chaser", "Turret"]:
		for wait in [1, 30]:
			var f = foe(Vector2(300, 0), kind)
			await ticks(wait)
			f.DebugSetHealth(1.0)
			f.DebugTakeHit(5.0, 3, false)
			var p = f.DebugPicture()
			ok("dies_at_rest_%s_%d" % [kind, wait], p["offset"] == Vector2.ZERO and p["tilt"] == 0.0 and (not art or p["scale"].is_equal_approx(Vector2(2, 2))), p)
			await frames(5)
	await clear()

# The warning comes 0.3 s before the shot; the shot comes when it always did (0.7 of the interval after arriving)
func shooter_warns() -> void:
	var audio = root.get_node("AudioManager")
	OS.delay_msec(40)   # the test runs far faster than play: the last Shooter's sound is under 25 ms old and would swallow this one
	seed(5)
	var clean := randi()
	seed(5)
	var s = foe(Vector2(280, 0), "Shooter")
	var heard: int = audio.DebugPlayed("ShooterWarn")
	var warned := -1
	var shot := -1
	for i in 200:
		await physics_frame
		if warned < 0 and audio.DebugPlayed("ShooterWarn") > heard:
			warned = i
			ok("warning_draws_nothing", randi() == clean)
			if art: ok("arm_goes_up", s.DebugPicture()["anim"].begins_with("windup"), s.DebugPicture())
		if warned >= 0 and i == warned + 8:
			s.DebugTakeHit(1.0, 2, false)
			if art: ok("a_hit_does_not_hide_the_warning", s.DebugPicture()["anim"].begins_with("windup"), s.DebugPicture())
			else: ok("warning_glows_without_art", s.DebugPicture()["glow"].r > 1.2, s.DebugPicture())
		if art and warned >= 0 and i == warned + 16: ok("arm_stays_up", s.DebugPicture()["anim"].begins_with("windup"), s.DebugPicture())
		if not get_nodes_in_group("enemy_projectiles").is_empty():
			shot = i
			break
	# The hit pauses the game for two or three of these steps
	ok("warned_0_3_s_before", shot - warned >= 17 and shot - warned <= 21, "%d %d" % [warned, shot])
	ok("shot_time_unchanged", absi(shot - roundi(s.FireInterval * 0.7 * 60.0)) <= 2, "%d %.2f" % [shot, s.FireInterval])
	ok("one_warning_a_shot", audio.DebugPlayed("ShooterWarn") == heard + 1)
	s.DebugTakeHit(1.0, 2, false)
	if art: ok("hurt_shows_again_after_it", s.DebugPicture()["anim"].begins_with("hurt"), s.DebugPicture())
	await ticks(20)
	ok("glow_gone", s.DebugPicture()["glow"].is_equal_approx(Color.WHITE), s.DebugPicture())
	await clear()

# Physics steps until a touch hurts: the hero sticks to an enemy
func until_hurt(f) -> int:
	var p = pl()
	p.DebugInvincible = false
	p.DebugSetHealthPool(50)
	var n := 0
	while p.DebugSnapshot()["hp"] == 50 and n < 120:
		if is_instance_valid(f): p.global_position = f.global_position + Vector2(f.HalfWidth + 9.0, 0)
		await physics_frame
		n += 1
	p.DebugInvincible = true
	return n

func room_entry() -> void:
	await start(0)
	# An enemy that isn't part of a room entry (a boss's brood) hurts at once
	var f = foe(Vector2(100, 0), "Chaser")
	var n: int = await until_hurt(f)
	ok("others_hurt_at_once", n < 10, n)
	await clear()
	await frames(80)
	rm().EnterRoom(rm().DebugFindRoom(1), "left")
	var foes := get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion())
	ok("room_has_enemies", foes.size() > 0, foes.size())
	for e in foes.slice(1): e.queue_free()
	f = foes[0]
	f.DebugSetHealth(5000.0)
	n = await until_hurt(f)
	ok("harmless_for_half_a_second", n >= 30 and n < 45, n)
	await clear()
	# Nobody shoots in that time, however deep the floor
	for kind in ["Shooter", "Turret"]:
		for i in 6:
			var s = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
			s.SpawnSeed = 100 + i
			s.SpawnFloor = 40
			rm().CurrentRoom.add_child(s)
			s.global_position = pl().global_position + Vector2(300, 60 * i - 150)
		await ticks(31)
		ok("no_early_shot_" + kind, get_nodes_in_group("enemy_projectiles").is_empty())
		await clear()

# ── Found by the review ──

func dash_with_attack_held() -> void:
	for hero in [0, 1]:
		await start(hero)
		pl().DebugAddMod(FIRE_DELAY, 2, -0.5, "test:fast")
		await frames(60)
		Input.action_press("shoot_facing")
		await ticks(20)
		Input.action_press("dash")
		var other := []
		var dashed := 0
		for i in 30:
			await physics_frame
			await process_frame
			if not pl().DebugSnapshot()["dashing"]: continue
			dashed += 1
			if not pic()["anim"].begins_with("dash"): other.append(pic()["anim"])
		Input.action_release("dash")
		if art: ok("dash_pose_with_attack_held_%d" % hero, dashed > 5 and other.is_empty(), "%d %s" % [dashed, other])
		while pl().DebugSnapshot()["dashing"]: await physics_frame
		var seen := false
		for i in 30:
			await process_frame
			if pic()["one_shot"] and pic()["anim"] != "hurt": seen = true
		if art: ok("attacks_seen_again_%d" % hero, seen, pic())
		Input.action_release("shoot_facing")

# Hero 4 rolls blade or shots for each run; every weapon's picture starts on its strike
func mummer() -> void:
	var seen := {}
	for s in range(77, 97):
		gm.EndRun(false)
		gm.SelectedClass = 4
		gm.DebugSetNextSeed(str(s))
		gm.StartNewRun()
		await frames(5)
		while pl() == null or rm() == null or rm().CurrentRoom == null: await process_frame
		await frames(60)
		var blade: bool = pl().DebugSnapshot()["attack"] == 1
		if seen.has(blade): continue
		seen[blade] = true
		pl().DebugInvincible = true
		fx = get_first_node_in_group("hit_effects")
		await clear()
		var name := "mummer_blade" if blade else "mummer_shot"
		await strike(name, 7 if blade else 3)
		if blade: await strike(name + "_second", 3)
		await press_dash()
		if art: ok("dash_pose_" + name, pic()["anim"].begins_with("dash"), pic())
		await frames(40)
		if seen.size() == 2: break
	ok("mummer_both_weapons", seen.size() == 2, seen)

func dust_only_of_steps() -> void:
	await start(0)
	var p = pl()
	p.global_position = rm().CurrentRoom.global_position + Vector2(1100, 160)
	Input.action_press("move_right")
	await ticks(80)
	var there: Vector2 = p.global_position
	fx.DebugClear()
	var most := 0
	for i in 90:
		await physics_frame
		most = maxi(most, fx.DebugDust())
	Input.action_release("move_right")
	ok("no_dust_against_a_wall", p.global_position.distance_to(there) < 1.0 and most == 0, "%s %d" % [p.global_position - there, most])
	fx.DebugClear()
	Input.action_press("dash")
	for i in 5:
		await physics_frame
		if fx.DebugDust() > 0: break
	Input.action_release("dash")
	var low: float = fx.DebugDustAt().y - p.global_position.y
	ok("dust_at_the_feet", absf(low - (28.0 if art else 15.0)) <= 7.0, low)

# Without the art the walk squashes the drawn sprite by 4% at most, the shot by 8% more
func recoil_while_walking() -> void:
	if art: return
	await start(0)
	Input.action_press("move_right")
	await ticks(5)
	var least := 1.0
	for i in 12:
		pl().DebugAttack(Vector2.RIGHT)
		await ticks(2)
		least = minf(least, pic()["scale"].x)
		await ticks(5)
	Input.action_release("move_right")
	ok("recoil_is_seen_while_walking", least < 0.95, least)
	await ticks(60)
	ok("walk_shape_back", pic()["scale"].is_equal_approx(Vector2.ONE) or (pic()["scale"] - Vector2.ONE).length() < 0.01, pic()["scale"])

func charge_faces_the_shot() -> void:
	if not art: return
	await start(2)
	var sm = root.get_node("SettingsManager")
	sm.SetShootingMode(1)
	Input.action_press("move_right")
	await ticks(10)
	Input.action_release("move_right")
	await ticks(5)
	var v = pl().find_child("ActorVisual", true, false)
	var right: bool = v.flip_h
	Input.action_press("shoot_left")
	await ticks(30)
	ok("charge_faces_the_shot", pic()["anim"] == "charge" and v.flip_h != right, "%s %s" % [pic(), v.flip_h])
	Input.action_press("move_right")
	await ticks(10)
	ok("also_when_backing_away", pic()["anim"] == "charge" and v.flip_h != right, "%s %s" % [pic(), v.flip_h])
	Input.action_release("move_right")
	Input.action_release("shoot_left")
	await ticks(3)
	sm.SetShootingMode(0)

func glow_ends_with_death() -> void:
	await start(0)
	for kind in (["Turret"] if art else ["Turret", "Shooter"]):
		var t = foe(Vector2(250, 0), kind)
		var lit := false
		for i in 200:
			await physics_frame
			lit = t.DebugPicture()["glow"].r > 1.3
			if lit: break
		t.DebugSetHealth(1.0)
		t.DebugTakeHit(5.0, 2, false)
		var worst := 0.0
		for i in 12:
			await process_frame
			if is_instance_valid(t): worst = maxf(worst, t.DebugPicture()["glow"].r)
		ok("no_glow_on_the_dead_" + kind, lit and worst <= 1.001, "%s %.2f" % [lit, worst])
		await clear()

# A dazed Charger is pushed into the wall it ran into: it takes no step of its own
func pushed_into_a_wall() -> void:
	await start(0)
	var c = foe(Vector2.ZERO, "Charger")
	c.global_position = rm().CurrentRoom.global_position + Vector2(900, 160)
	var fast := false
	for i in 400:
		if not fast: pl().global_position = c.global_position + Vector2(130, 0)
		else: pl().global_position = rm().CurrentRoom.global_position + Vector2(400, 560)
		await physics_frame
		if c.velocity.length() > 300.0: fast = true
		elif fast: break
	await ticks(2)
	fx.DebugClear()
	var most := 0
	var ran := false
	var push := 0.0
	for i in 40:
		if i % 10 == 0: c.ApplyKnockback(Vector2.RIGHT, 260.0)
		await physics_frame
		push = maxf(push, c.DebugKnockbackVelocity.x)
		most = maxi(most, fx.DebugDust())
		if c.DebugPicture()["anim"].begins_with("run"): ran = true
	ok("no_step_when_pushed_into_a_wall", fast and push > 100.0 and most == 0 and not ran, "%s %.0f %d %s" % [fast, push, most, ran])
	await clear()
