extends SceneTree

# The boss bar tells the truth about the guard: a steel edge that grows with what the guard holds back, a white one in openings.
# One hint, once. Winter's Hymn works alone and gives a rest. Banners stay as long as their text needs.

const SLOW := 3
const FREEZE := 5
var gm: Node
var sm: Node
var boss: Node2D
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
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func hero() -> Node2D: return get_first_node_in_group("player")
func edge() -> Node: return current_scene.find_child("BossBarOverlay", true, false)
func hint() -> Label: return current_scene.find_child("GuideHint", true, false)
func guard_hint() -> bool: return hint().visible and hint().text.contains("guard")
func room() -> Node2D:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c.CurrentRoom
	return null

func start(hero_class: int) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(120)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	hero().DebugInvincible = true
	hero().global_position = room().global_position + Vector2(640, 560)
	await ticks(3)

func fight() -> void:
	if is_instance_valid(boss): boss.queue_free()
	await ticks(5)
	boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	room().add_child(boss)
	boss.global_position = room().global_position + Vector2(640, 300)
	boss.DebugHoldAttacks = true
	await ticks(10)
	boss.DebugEndIntro()
	await ticks(60)

func run() -> void:
	await ticks(20)
	await start(1)
	await fight()
	ok("steel_and_thin_at_rest", edge().Edge == "guard" and edge().EdgeWidth == 1.0, "%s %s" % [edge().Edge, edge().EdgeWidth])
	ok("no_hint_yet", not guard_hint())
	for i in 6: boss.TakeDamage(boss.DebugGuardRate(), false)
	await ticks(3)
	ok("thick_when_it_holds_back", edge().Edge == "guard" and edge().EdgeWidth == 3.0, edge().EdgeWidth)
	ok("says_it_once", guard_hint(), hint().text)
	await ticks(320)
	ok("goes_away", not guard_hint() and edge().EdgeWidth == 1.0)
	boss.DebugAddBreak(100.0)
	await ticks(3)
	ok("white_in_an_opening", boss.IsBroken and edge().Edge == "open", edge().Edge)
	await fight()
	for i in 6: boss.TakeDamage(boss.DebugGuardRate(), false)
	await ticks(3)
	ok("never_a_second_time", edge().EdgeWidth == 3.0 and not guard_hint())
	boss.queue_free()
	await ticks(5)

	# Winter's Hymn alone
	hero().GrantRelic("winters_hymn")
	var foe: Node2D = load("res://scenes/enemies/TurretEnemy.tscn").instantiate()
	foe.IsSummon = true
	room().add_child(foe)
	foe.global_position = hero().global_position + Vector2(45, 0)
	foe.MaxHealth = 9000.0
	foe.DebugSetHealth(9000.0)
	await ticks(5)
	var frozen_at := 0
	for i in 3:
		hero().DebugAttack(Vector2.RIGHT)
		await ticks(20)
		if i == 0: ok("the_first_hit_chills", foe.StatusManager.HasEffect(SLOW))
		if frozen_at == 0 and foe.StatusManager.HasEffect(FREEZE): frozen_at = i + 1
	ok("the_third_freezes", frozen_at == 3, frozen_at)
	await ticks(100)
	for i in 5:
		hero().DebugAttack(Vector2.RIGHT)
		await ticks(20)
	ok("then_it_only_chills", not foe.StatusManager.HasEffect(FREEZE) and foe.StatusManager.HasEffect(SLOW))
	await ticks(150)
	for i in 3:
		hero().DebugAttack(Vector2.RIGHT)
		await ticks(20)
	ok("and_freezes_again", foe.StatusManager.HasEffect(FREEZE))
	await ticks(340)   # thawed and rested
	for i in 2:
		foe.StatusManager.HymnHit()
		await ticks(20)
	await ticks(90)
	foe.StatusManager.ApplyEffect(SLOW, 5.0, 0.5)   # another relic's slow doesn't keep the count alive
	ok("hits_far_apart_are_not_in_a_row", not foe.StatusManager.HymnHit())
	foe.queue_free()

	# Banners
	var hud: Node = current_scene.find_child("EscalationBanner", true, false).get_parent()
	var banner: CanvasItem = hud.find_child("EscalationBanner", true, false)
	for step: Array in [["Short.", "Yes.", 200, 230], ["The dungeon has changed since this run began.", "Rooms you had not cleared then are new.", 330, 440]]:
		hud.ShowEscalationBanner(step[0], step[1], Color.WHITE)
		await ticks(step[2] - 40)
		var there := banner.visible
		await ticks(step[3] - step[2] + 40)
		ok("banner_of_%d_letters" % (step[0].length() + step[1].length()), there and not banner.visible, "%s %s" % [there, banner.visible])
	finish()
