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
	await hurt_wins()
	await dust()
	await facing()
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
	await frames(80)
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
