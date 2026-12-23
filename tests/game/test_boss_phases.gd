extends SceneTree

# A phase change: while the boss can't be hurt the floor is 20% darker (not its light), 0.3 s later it is as before; the
# damage on the figure stays, also in its afterimages' picture, and its hit area is the same.

const BOSSES := {"BossEnemy": 1, "ShadowWeaverBoss": 2, "VeilSovereignBoss": 3}

var gm
var results := []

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

func ticks(n: int) -> void: for i in n: await physics_frame
func pl(): return get_first_node_in_group("player")
func rm():
	for c in current_scene.get_children(): if c.has_method("DebugRoomItems"): return c
	return null
func shade(): return get_first_node_in_group("boss_floor_shade")
func dark() -> float: return shade().DebugDark() if shade() != null and not shade().is_queued_for_deletion() else 0.0

# What the figure looks like by its damage
func looks(b: Node2D) -> String:
	for n in b.find_children("*", "Node2D", true, false):
		var file: String = n.get_script().resource_path.get_file() if n.get_script() != null else ""
		if file == "GoliathPuppet.cs": return "plate gone %s, %d" % [n.Worn, hash(b.get_node("Sprite2D").texture.get_image().get_data())]
		if file == "WeaverPuppet.cs": return "%d, %d" % [n.Damage, hash(b.find_child("Abdomen", true, false).texture.get_image().get_data())]
		if file == "SovereignPuppet.cs": return "%d, %d" % [n.Damage, hash(b.find_child("WingRight", true, false).texture.get_image().get_data())]
	return ""

func run() -> void:
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(100)
	pl().DebugInvincible = true
	for file in BOSSES:
		for e in get_nodes_in_group("enemies"): e.queue_free()
		await ticks(3)
		var b: Node2D = load("res://scenes/bosses/%s.tscn" % file).instantiate()
		rm().CurrentRoom.add_child(b)
		b.global_position = rm().CurrentRoom.global_position + Vector2(640, 300)
		pl().global_position = b.global_position + Vector2(0, 220)
		b.DebugHoldAttacks = true
		await ticks(20)
		b.DebugEndIntro()
		await ticks(60)
		var aura: PointLight2D = b.get_node("BossAura")
		var bright: float = aura.energy
		var radius: float = b.get_node("CollisionShape2D").shape.radius
		var seen := [looks(b)]
		ok(file + " starts whole on a bright floor", dark() == 0.0, seen[0])
		for p in range(1, BOSSES[file] + 1):
			b.TakeDamage(999999.0, false)
			for i in 30: if not b.InTransition: await physics_frame
			var darkest := 0.0
			var steady := true
			while b.InTransition:
				darkest = maxf(darkest, dark())
				steady = steady and absf(aura.energy * (1.0 - dark()) - bright) < 0.03
				await physics_frame
			ok("%s phase %d darkens the floor by a fifth" % [file, p + 1], absf(darkest - 0.2) < 0.001 and steady, "%.3f, light steady %s" % [darkest, steady])
			ok("%s phase %d the shade lies under figures and warnings" % [file, p + 1], shade() == null or (shade().z_index < -1 and shade().z_index > -5))
			await ticks(19)
			ok("%s phase %d is bright again after 0.3 s" % [file, p + 1], dark() == 0.0 and absf(aura.energy - bright) < 0.001, "%.3f %.2f of %.2f" % [dark(), aura.energy, bright])
			await ticks(30)
			seen.append(looks(b))
		var different := true
		for i in range(1, seen.size()): different = different and seen[i] != seen[i - 1]
		ok(file + " looks more damaged in every phase", different, str(seen))
		ok(file + " keeps its hit area", b.get_node("CollisionShape2D").shape.radius == radius)
		# Killed in the middle of a phase change nothing stays dark
		b.queue_free()
		await ticks(30)
		ok(file + " leaves no shade behind", shade() == null)
	finish()
