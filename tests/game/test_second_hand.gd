extends SceneTree

# The Second Hand: every 4th attack happens again 0.9 s later from where the hero stood, at 60%, for tears, blade and fireball alike; with the
# Hourglass every 3rd. The copy is no attack: no Rally, no power, no on-hit relic, no shot returned, no guard broken. It is gone with the room.

var gm: Node
var hero: Node2D
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r: String in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func start(hero_class: int, relics: Array[String]) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	for r in relics: hero.GrantRelic(r)
	await ticks(5)

## Everything an attack or an echo sent out that still flies or cuts.
func sent() -> Array[Node]:
	return current_scene.get_children().filter(func(n: Node) -> bool: return not n.is_queued_for_deletion() and ("SweepDegrees" in n or n.is_in_group("player_projectiles")))

func clear() -> void:
	for n in sent(): n.free()

func echoes() -> int: return get_nodes_in_group("attack_echoes").filter(func(n: Node) -> bool: return not n.is_queued_for_deletion()).size()

func hit_it(charged: bool) -> void:
	if charged: hero.DebugFireball(Vector2.UP)
	else: hero.DebugAttack(Vector2.UP)

func total(list: Array[Node]) -> float:
	var sum := 0.0
	for n in list: sum += n.Damage
	return sum

func foe_at(at: Vector2) -> Node2D:
	var foe: Node2D = load("res://scenes/enemies/ChaserEnemy.tscn").instantiate()
	foe.IsSummon = true
	rooms().CurrentRoom.add_child(foe)
	foe.global_position = at
	foe.set_physics_process(false)
	foe.MaxHealth = 9999.0; foe.CurrentHealth = 9999.0
	return foe

func run() -> void:
	await ticks(20)
	for h in 8: await one_hero(h, false)
	await one_hero(2, true)
	await one_hero(5, false, ["trinity_core"])
	await no_attack()
	await no_blade_tricks()
	await with_hourglass()
	await with_room()
	finish()

func one_hero(h: int, charged: bool, more: Array[String] = []) -> void:
	var tag := "hero %d%s%s" % [h, " charged" if charged else "", " " + more[0] if more else ""]
	var relics: Array[String] = ["second_hand"]
	relics.append_array(more)
	await start(h, relics)
	var plain := 0.0
	var counts: Array[int] = []
	for i in 4:
		hero.global_position = Vector2(500, 500)
		clear()
		hit_it(charged)
		if i == 2: plain = total(sent())   # the Wanderer's 4th is his Bright Star
		counts.append(echoes())
	ok(tag + " the 4th only", counts == [0, 0, 0, 1], counts)
	var many := sent().size()
	clear()
	hero.global_position = Vector2(800, 300)
	await ticks(50)
	var early := sent().size()
	var copies: Array[Node] = []
	for i in 8:
		await ticks(1)
		if copies.is_empty(): copies = sent()
		if not copies.is_empty(): break
	ok(tag + " after 0.9 s", early == 0 and not copies.is_empty(), "%d early, %d copies" % [early, copies.size()])
	ok(tag + " as many at 60%", copies.size() == many and absf(total(copies) - plain * 0.6) < 0.02, "%d of %d, %.2f of %.2f" % [copies.size(), many, total(copies), plain])
	ok(tag + " from the old place", copies.all(func(n: Node2D) -> bool: return absf(n.global_position.x - 500.0) < 40.0 and n.global_position.y < 505.0 and n.global_position.y > 400.0), copies.map(func(n: Node2D) -> Vector2: return n.global_position))
	ok(tag + " is no attack", not copies.is_empty() and copies.all(func(n: Node) -> bool: return n.IsEcho if "IsEcho" in n else n.ProcCoefficient == 0.0))
	ok(tag + " leaves no echo", echoes() == 0)

## Lost health comes back with a hit of one's own, not with the copy's. Bloodlust and the bells stay quiet too.
func no_attack() -> void:
	await start(1, ["second_hand"])
	var foe := foe_at(Vector2(500, 450))
	hero.global_position = Vector2(500, 500)
	for i in 3: hero.DebugAttack(Vector2.DOWN); await ticks(14)
	hero.DebugAttack(Vector2.DOWN)
	await ticks(1)
	clear()
	# Turn the copy round by standing where the foe is above: a new foe in the way of the copy
	foe.global_position = Vector2(500, 545)
	hero.global_position = Vector2(900, 200)
	await ticks(2)
	hero.DebugInvincible = false
	hero.TakeDamage(1)
	var before: Dictionary = hero.DebugSnapshot()
	var health: float = foe.CurrentHealth
	await ticks(75)
	var after: Dictionary = hero.DebugSnapshot()
	ok("the copy hurts", foe.CurrentHealth < health, health - foe.CurrentHealth)
	ok("the copy wins nothing back", before["hp"] < before["max_hp"] and after["hp"] == before["hp"] and after["rally_won"] == before["rally_won"], [before["hp"], after["hp"]])
	foe.queue_free()

func no_blade_tricks() -> void:
	await start(1, ["second_hand"])
	hero.global_position = Vector2(500, 500)
	for i in 4: hero.DebugAttack(Vector2.DOWN)
	clear()
	hero.global_position = Vector2(900, 200)
	await ticks(45)
	var shot: Node2D = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	shot.Speed = 0.0
	current_scene.add_child(shot)
	shot.global_position = Vector2(500, 540)
	await ticks(16)
	ok("returns no shot", is_instance_valid(shot) and not shot.IsDeflected)
	if is_instance_valid(shot): shot.free()

func with_hourglass() -> void:
	await start(0, ["second_hand"])
	hero.GrantActiveItem("hourglass_of_time", -1)
	await ticks(3)
	ok("pair", hero.HasSynergy("stolen_minute"))
	var counts: Array[int] = []
	for i in 6:
		hero.DebugAttack(Vector2.UP)
		counts.append(echoes())
	ok("every 3rd", counts == [0, 0, 1, 1, 1, 2], counts)

func with_room() -> void:
	await start(0, ["second_hand"])
	for i in 4: hero.DebugAttack(Vector2.UP)
	ok("waits", echoes() == 1)
	rooms().EnterRoom(rooms().DebugFindRoom(3), "bottom")
	clear()
	await ticks(75)
	ok("gone with the room", echoes() == 0 and sent().is_empty(), sent().size())
