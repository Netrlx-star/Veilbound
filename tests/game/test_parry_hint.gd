extends SceneTree

# The parry hint: a blade hero is told about the gold flash at the first strike that can be parried, once a fight and in at
# most three fights, and never again after the first parry. Ranged heroes never see it, and it is kept after a restart.

var gm
var sm
var boss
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
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func hint() -> Label: return current_scene.find_child("ParryHint", true, false)
func shown() -> bool: return hint() != null and hint().visible
func room() -> Node2D:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c.CurrentRoom
	return null

func start(hero: int) -> void:
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(110)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	get_first_node_in_group("player").DebugInvincible = true

func fight() -> void:
	if is_instance_valid(boss): boss.queue_free()
	await ticks(5)
	var center: Vector2 = room().global_position + Vector2(640, 360)
	get_first_node_in_group("player").global_position = center + Vector2(0, 200)
	boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	room().add_child(boss)
	boss.global_position = center
	boss.DebugHoldAttacks = true
	await ticks(10)
	boss.DebugEndIntro()
	await ticks(30)

func sweep() -> void:
	boss.DebugForceAttack("sweep")
	await ticks(12)

func idle() -> void:
	for i in 600:
		if boss.DebugRunner() == "": return
		await physics_frame

func saved() -> int:   # read anew from the disk, as a restart does
	var file := ConfigFile.new()
	file.load("user://settings.cfg")
	return file.get_value("Hints", "ParryHintsLeft", -1)

func dash_to(body: bool) -> void:
	var hero = get_first_node_in_group("player")
	for i in 5:
		if hero.InBodyForm == body: return
		Input.action_press("dash")
		await ticks(3)
		Input.action_release("dash")
		if hero.InBodyForm == body: return
		await ticks(90)

func run() -> void:
	await ticks(20)
	sm.SetParryHintsLeft(3)

	await start(0)
	await fight()
	await sweep()
	ok("a ranged hero never sees it", hint() != null and not shown() and sm.ParryHintsLeft == 3)

	await start(1)
	await fight()
	ok("nothing before a strike", not shown())
	boss.DebugForceAttack("charge")
	await ticks(12)
	ok("nothing at a strike that can't be parried", boss.DebugRunner() != "" and not shown(), boss.DebugRunner())
	await idle()
	await sweep()
	ok("a blade hero sees it at the first sweep", shown() and sm.ParryHintsLeft == 2)
	ok("it names the attack key", shown() and hint().text.contains(sm.GetActionKeyName("shoot_facing")), hint().text)
	var bar: Control = current_scene.find_child("BossBarContainer", true, false)
	var place := hint().get_global_rect()
	ok("in the middle, above the boss bar", absf(place.get_center().x - root.get_visible_rect().size.x / 2.0) < 2.0
		and not place.intersects(bar.get_global_rect()), "%s, bar %s" % [place, bar.get_global_rect()])
	var over: Node = current_scene.find_child("GameOverScreen", true, false)
	ok("under the game-over screen", over != null and over.get_parent() == hint().get_parent() and hint().get_index() == bar.get_index() + 1
		and hint().get_index() < over.get_index(), str(hint().get_index()))
	await ticks(260)
	ok("it goes after 4 seconds", not shown())
	await idle()
	await sweep()
	ok("only once a fight", not shown() and sm.ParryHintsLeft == 2)

	await fight()
	await sweep()
	ok("again in the next fight", shown() and sm.ParryHintsLeft == 1)
	await fight()
	ok("what was left of it doesn't come with the next boss", not shown())
	await sweep()
	ok("a third time", shown() and sm.ParryHintsLeft == 0)
	await fight()
	await sweep()
	ok("and not in a fourth fight", not shown())

	sm.SetParryHintsLeft(3)
	await fight()
	await sweep()
	boss.OnMeleeHit(Vector2.UP)
	await ticks(20)
	ok("a parry ends it for good", boss.IsReeling and not shown() and sm.ParryHintsLeft == 0)
	sm.LoadSettings()   # as a restart does
	ok("and that is kept", sm.ParryHintsLeft == 0 and saved() == 0, str(saved()))
	await fight()
	await sweep()
	ok("so it never comes back", not shown())

	await fight()
	sm.SetParryHintsLeft(3)   # only now: the parried boss before would take it to 0 again
	await sweep()
	boss.DebugAddBreak(80.0)
	boss.OnMeleeHit(Vector2.UP)
	await ticks(20)
	ok("a parry that breaks the boss counts too", boss.IsBroken and not shown() and saved() == 0, "broken %s, left %d" % [boss.IsBroken, saved()])

	await start(7)
	await dash_to(true)
	await fight()
	sm.SetParryHintsLeft(3)
	await sweep()
	var seen := shown()
	await dash_to(false)
	await ticks(3)
	ok("the Sundered sees it only while they hold the blade", seen and not get_first_node_in_group("player").InBodyForm and not shown(), "seen %s" % seen)
	finish()
