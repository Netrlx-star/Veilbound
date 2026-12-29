extends SceneTree

# Paths: another way to play a hero. Closed until the first win with that hero, kept by Continue, never in a Daily Rite, a Trial or the showcase,
# never ranked, and an old save has none.
# Anvil: a tap leaves a Bleed and returns nothing, the held cut bursts it, returns shots and parries.
# PATH_PART: frame, anvil.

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

func ticks(n: int) -> void: for i in n: await physics_frame
func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func room() -> Node: return rooms().CurrentRoom
func snap(key: String) -> Variant: return hero.DebugSnapshot()[key]

func ready_run() -> void:
	for i in 400:
		await physics_frame
		if i > 70 and not paused and rooms() != null and get_first_node_in_group("player") != null: break
	hero = get_first_node_in_group("player")

## Starts a run; hero_class 0 Wanderer, 1 Bladesmith, 7 Sundered. on: with the hero's Path.
func start(hero_class: int, on: bool, mode := 0) -> void:
	paused = false
	gm.DebugSetPref("path_" + ["wanderer", "bladesmith", "", "", "", "", "", "sundered"][hero_class], 1 if on else 0)
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ready_run()

func run() -> void:
	await ticks(20)
	if OS.get_environment("PATH_PART") == "anvil": await anvil()
	else: await frame()
	finish()

func part(name: String) -> Node: return current_scene.find_child(name, true, false)

func to_menu() -> void:
	paused = false
	gm.ReturnToMenu()
	await ticks(90)

func texts(under: Node) -> String:
	var all: Array[String] = []
	for n: Node in under.find_children("*", "Label", true, false): all.append(n.text)
	for n: Node in under.find_children("*", "Button", true, false): all.append("[%s]%s" % [n.text, "-" if n.disabled else ""])
	return " | ".join(all)

func press(under: Node, label: String) -> void:
	for n: Node in under.find_children("*", "Button", true, false):
		if n.text == label and not n.disabled:
			n.pressed.emit()
			return
	ok("button_%s_is_there" % label, false, texts(under))

func frame() -> void:
	await start(1, true)
	ok("closed_before_the_first_win", gm.DebugRunPath() == "", gm.DebugRunPath())
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	await start(1, true)
	ok("open_after_a_win_with_that_hero", gm.DebugRunPath() == "anvil", gm.DebugRunPath())
	gm.OnRoomCleared()
	await ticks(5)
	ok("in_the_hud", part("RoomsLabel").text.begins_with("⚒ Rooms"), part("RoomsLabel").text)
	var font: Font = part("RoomsLabel").get_theme_font("font")
	var missing := ""
	for icon: String in ["⚒", "✶", "⏳", "🔨", "🩸", "🕯"]:
		if not font.fallbacks.any(func(f: Font) -> bool: return f.has_char(icon.unicode_at(0))): missing += icon
	ok("the_font_has_every_sign", missing == "" and not font.has_char("☽".unicode_at(0)), missing)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugSetPref("path_bladesmith", 0)
	gm.ContinueSavedRun()
	await ready_run()
	ok("continue_keeps_it", gm.DebugRunPath() == "anvil", gm.DebugRunPath())
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	var screen: Node = part("GameOverScreen")
	ok("not_ranked", screen.get_node("%DbStatusLabel").text.contains("Path, not ranked"), screen.get_node("%DbStatusLabel").text)
	ok("on_the_end_page", part("RunPanel").find_child("Path", true, false).text == "⚒ Anvil")
	var stored: Array = gm.DebugRunHistory()
	ok("in_the_chronicle", stored[-1].Path == "anvil" and stored[0].Path == "", stored[-1])
	await start(0, true)
	ok("another_hero_needs_a_win_of_their_own", gm.DebugRunPath() == "", gm.DebugRunPath())
	gm.DebugUnlockAll()
	await start(0, true)
	ok("everything_unlocked_opens_all", gm.DebugRunPath() == "hanging_stars", gm.DebugRunPath())
	await start(7, true)
	ok("the_sundered_has_one", gm.DebugRunPath() == "left_behind", gm.DebugRunPath())
	await start(1, false)
	ok("only_when_chosen", gm.DebugRunPath() == "", gm.DebugRunPath())

	# A save from before there were Paths
	gm.OnRoomCleared()
	await ticks(5)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()
	var old := false
	for f: String in DirAccess.get_files_at("user://"):
		if not f.ends_with(".json"): continue
		var text := FileAccess.get_file_as_string("user://" + f)
		var data: Variant = JSON.parse_string(text)
		if data is Dictionary and data.has("Path"):
			var line := RegEx.create_from_string("\"Path\"\\s*:\\s*\"\"\\s*,")
			FileAccess.open("user://" + f, FileAccess.WRITE).store_string(line.sub(text, ""))
			old = not FileAccess.get_file_as_string("user://" + f).contains("\"Path\"")
	gm.DebugSetPref("path_bladesmith", 1)
	gm.ContinueSavedRun()
	await ready_run()
	ok("an_old_save_has_none", old and gm.DebugRunPath() == "" and snap("hero") == "bladesmith", [old, gm.DebugRunPath()])

	gm.StartTrial("bloodtide")
	await ready_run()
	ok("not_in_a_trial", gm.DebugRunPath() == "")
	gm.SelectedClass = 1
	gm.DebugStartDaily("2026-12-26")
	await ready_run()
	ok("not_in_a_daily_rite", gm.DebugRunPath() == "")
	gm.DebugSetDemoMode(true)
	await start(1, true)
	ok("not_in_the_showcase", gm.DebugRunPath() == "")
	gm.DebugSetDemoMode(false)

	# The menu and the Reliquary
	gm.DebugUnlockAll()
	gm.SelectedClass = 1
	gm.DebugSetPref("path_bladesmith", 0)
	await to_menu()
	ok("the_altar_shows_the_hero", texts(current_scene).contains("THE BLADESMITH") and not texts(current_scene).contains("· ANVIL"))
	part("ReliquaryButton").pressed.emit()
	await ticks(5)
	var window: Node = null
	for n: Node in current_scene.get_children(): if n.get_script() != null and n.get_script().resource_path.ends_with("ReliquaryModal.cs"): window = n
	ok("the_row_is_there", texts(window).contains("PATH · Anvil") and texts(window).contains("[NORMAL]-"), texts(window))
	press(window, "ANVIL")
	await ticks(3)
	ok("chosen", texts(window).contains("[ANVIL]-"), texts(window))
	window.hide()
	await ticks(5)
	ok("the_altar_shows_the_path", texts(current_scene).contains("THE BLADESMITH · ANVIL") and texts(current_scene).contains("hold: 180"), texts(current_scene).left(600))

# ── The attacks ──

func calm() -> void:
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 100.0, false)
	for g: String in ["enemies", "player_projectiles"]:
		for n: Node in get_nodes_in_group(g): n.queue_free()
	hero.global_position = room().global_position + Vector2(640, 360)
	await ticks(40)

## A foe that stands still.
func foe(offset: Vector2) -> Node2D:
	var f: Node2D = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	f.IsSummon = true
	room().add_child(f)
	f.global_position = hero.global_position + offset
	f.set_physics_process(false)
	f.DebugSetHealth(5000.0)
	return f

func lost(f: Node2D) -> float: return snappedf(5000.0 - f.Health, 0.01)
func near(a: float, b: float) -> bool: return absf(a - b) < 0.06
func bleeds(f: Node2D) -> int: return f.StatusManager.BleedStacks

## Holds the button this long to the right, lets go and waits for the blow to land.
func hold(steps: int, wait := 25) -> void:
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, true)
	await ticks(steps)
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, false)
	await ticks(wait)

func bullet() -> Node2D:
	var b: Node2D = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	b.Speed = 1.0
	b.Direction = Vector2.LEFT
	b.position = hero.global_position + Vector2(45, 0)
	current_scene.add_child(b)
	return b

func anvil() -> void:
	gm.DebugUnlockAll()
	await start(1, false)
	hero.DebugInvincible = true
	await calm()
	var dmg: float = snap("damage")
	var f := foe(Vector2(35, 0))
	await hold(2)
	ok("the_normal_slash_is_as_ever", near(lost(f), dmg) and bleeds(f) == 1, lost(f))
	await calm()
	var b := bullet()
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(8)
	ok("and_returns_shots", is_instance_valid(b) and b.IsDeflected)

	await start(1, true)
	hero.DebugInvincible = true
	await calm()
	f = foe(Vector2(35, 0))
	var side := foe(Vector2(4, 42))   # about 85 degrees off the aim
	await hold(4)
	ok("a_tap_is_a_light_slash", near(lost(f), dmg * 0.8) and bleeds(f) == 1, lost(f))
	ok("a_tap_is_120_degrees_wide", lost(side) == 0.0, lost(side))
	f.StatusManager.set_process(false)   # the Bleed itself ticks
	f.StatusManager.set_physics_process(false)
	f.DebugSetHealth(5000.0)
	await hold(33)
	ok("too_early_is_a_tap", near(lost(f), dmg * 0.8) and bleeds(f) == 2, "%s %s" % [lost(f), bleeds(f)])
	f.DebugSetHealth(5000.0)
	await hold(39)
	ok("the_cut_bursts_the_wound", near(lost(f), dmg * 2.25 + 12.0) and bleeds(f) == 0, "%s %s" % [lost(f), bleeds(f)])
	ok("the_cut_is_a_half_circle", near(lost(side), dmg * 2.25), lost(side))
	f.DebugSetHealth(5000.0)
	await hold(150)
	ok("kept_as_long_as_you_like_and_leaves_no_bleed", near(lost(f), dmg * 2.25) and bleeds(f) == 0, "%s %s" % [lost(f), bleeds(f)])
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, true)
	f.DebugSetHealth(5000.0)
	await ticks(60)
	ok("nothing_comes_while_you_hold", lost(f) == 0.0 and snap("charge") == 1.0 and hero.get_node("AnvilSign").visible)
	Input.action_press("dash")
	await ticks(2)
	Input.action_release("dash")
	await ticks(20)
	ok("a_dash_keeps_it", snap("charge") == 1.0)

	# Two quick taps: the second waits for the arm
	await calm()
	f = foe(Vector2(35, 0))
	await hold(3, 4)
	await hold(3, 40)
	ok("a_quick_second_tap_is_not_lost", bleeds(f) == 2, bleeds(f))

	# Walking
	await calm()
	Input.action_press("move_right")
	await ticks(10)
	var free: float = hero.velocity.length()
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, true)
	await ticks(5)
	var tapping: float = hero.velocity.length()
	await ticks(20)
	var held: float = hero.velocity.length()
	Input.action_release("move_right")
	ok("slower_only_while_holding", near(held, free * 0.75) and near(tapping, free), "%s %s %s" % [free, tapping, held])

	# Shots
	await calm()
	b = bullet()
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(8)
	ok("a_tap_returns_nothing", is_instance_valid(b) and not b.IsDeflected)
	hero.DebugCut(Vector2.RIGHT)
	await ticks(8)
	ok("the_cut_returns_shots", is_instance_valid(b) and b.IsDeflected)

	# Rally: of 12 points a tap is worth 4, the cut 8
	await calm()
	hero.DebugInvincible = false
	await ticks(80)
	hero.DebugSetHealthPool(12)
	hero.TakeDamage(2)
	f = foe(Vector2(35, 0))
	await ticks(1)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(8)
	var one: int = hero.DebugRallyPoints
	hero.DebugCut(Vector2.RIGHT)
	await ticks(8)
	ok("the_cut_is_worth_two_swings", one == 2 and snap("rally_won") == 1, "%s %s" % [one, snap("rally_won")])
	hero.DebugInvincible = true

	# A boss: only the cut parries
	await calm()
	var boss: Node2D = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	room().add_child(boss)
	boss.global_position = hero.global_position + Vector2(0, -60)
	boss.DebugHoldAttacks = true
	await ticks(10)
	boss.DebugEndIntro()
	await ticks(30)
	hero.global_position = boss.global_position + Vector2(0, 60)
	boss.DebugForceAttack("sweep")
	await ticks(12)
	var could: bool = boss.CanBeParriedNow
	var health: float = boss.Health
	hero.DebugAttack(Vector2.UP)
	await ticks(6)
	ok("a_tap_parries_nothing", could and not boss.WasParried and boss.Health < health, "%s %s" % [could, boss.WasParried])
	hero.DebugCut(Vector2.UP)
	await ticks(6)
	ok("the_cut_parries", boss.WasParried)
	await ticks(240)   # it reels first
	boss.global_position = hero.global_position + Vector2(0, -90)
	boss.DebugResetBreak()
	var broken: float = boss.DebugBreak()
	var jump := 0.0
	boss.DebugShoot("fragile", 1, 30.0)
	for i in 200:
		await physics_frame
		if i % 12 == 0: hero.DebugAttack(Vector2.UP)
		jump = maxf(jump, boss.DebugBreak() - broken)
		broken = boss.DebugBreak()
	ok("a_tap_bursts_fragile_orbs", jump > 9.0, jump)
	boss.queue_free()

	# Attack speed shortens the hold, down to 0.3 s
	await calm()
	var slow: float = hero.AnvilTime
	hero.DebugAddMod(2, 2, -0.8, "test")   # a fifth of the attack delay
	await ticks(1)
	ok("faster_but_never_under_0_3", near(slow, 0.6) and hero.AnvilTime >= 0.3 and hero.AnvilTime < slow, "%s %s" % [slow, hero.AnvilTime])
	gm.EndRun(true)
	await ticks(10)
	var stored: Array = gm.DebugRunHistory()
	ok("the_end_page_names_both_blows", stored[-1].Attack.contains("Tap") and stored[-1].Attack.contains("Held cut 14.6"), stored[-1].Attack)
