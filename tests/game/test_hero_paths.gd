extends SceneTree

# Paths: another way to play a hero. Closed until the first win with that hero, kept by Continue, never in a Daily Rite, a Trial or the showcase,
# never ranked, and an old save has none.
# Anvil: a tap leaves a Bleed and returns nothing, the held cut bursts it, returns shots and parries.
# Hanging Stars: a shot hangs on its way and comes home when the hero stops; 0.6x each way, six at most, the oldest goes out.
# Left Behind: the form that is left repeats three attacks for 30%, for 3 s, and sets off nothing; the dash needs 1.5 s.
# PATH_PART: frame, anvil, stars, behind.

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
	elif OS.get_environment("PATH_PART") == "stars": await stars()
	elif OS.get_environment("PATH_PART") == "behind": await behind()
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

	# The pause menu fits with every text size and font
	for h: int in [0, 1, 7]:
		await start(h, true)
		for size: int in 3:
			for font_choice: int in 2:
				root.get_node("SettingsManager").SetTextSize(size)
				root.get_node("SettingsManager").SetFontChoice(font_choice)
				await ticks(3)
				cancel()
				for i in 20: await process_frame
				var panel: Control = part("PausePanel")
				ok("pause_fits_%d_%d_%d" % [h, size, font_choice], panel.is_visible_in_tree() and panel.get_global_rect().size.y <= 717.0 and panel.get_global_rect().position.y >= 0.0, panel.get_global_rect())
				cancel()
				for i in 20: await process_frame
	root.get_node("SettingsManager").SetTextSize(1)
	root.get_node("SettingsManager").SetFontChoice(0)
	await start(1, false)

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

func cancel() -> void:
	var ev := InputEventAction.new()
	ev.action = "ui_cancel"
	ev.pressed = true
	Input.parse_input_event(ev)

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

	# A pause takes the mouse button away: nothing is struck
	await calm()
	f = foe(Vector2(35, 0))
	for steps: int in [60, 15]:
		hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, true)
		await ticks(steps)
		paused = true
		await ticks(5)
		paused = false
		await ticks(40)
		ok("a_pause_drops_the_blow_%d" % steps, lost(f) == 0.0 and snap("charge") == 0.0 and not hero.get_node("AnvilSign").visible, "%s %s" % [lost(f), snap("charge")])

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
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 200.0, true)
	await ticks(60)
	var shown: bool = hero.get_node("AnvilSign").visible
	hero.DebugInvincible = false
	hero.DebugSetHealthPool(1)
	await ticks(80)
	hero.TakeDamage(20)
	await ticks(5)
	ok("death_takes_the_sign_away", shown and not hero.get_node("AnvilSign").visible, shown)
	gm.EndRun(true)
	await ticks(10)
	var stored: Array = gm.DebugRunHistory()
	ok("the_end_page_names_both_blows", stored[-1].Attack.contains("Tap") and stored[-1].Attack.contains("Held cut 14.6"), stored[-1].Attack)

func shots() -> Array: return get_nodes_in_group("player_projectiles").filter(func(p: Node) -> bool: return not p.is_queued_for_deletion())

## One shot to the right with the button kept down for so many steps (the next would come after a minute).
func one(steps: int) -> void:
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, true)
	await ticks(mini(steps, 20))
	hero.DebugMouse(hero.global_position + Vector2.UP * 300.0, true)   # whatever comes later goes elsewhere
	await ticks(maxi(0, steps - 20))

func let_go(wait := 90) -> void:
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, false)
	await ticks(wait)

## A fresh run in the middle of the first room, with these relics.
func stage(relics: Array[String] = [], slow := true) -> void:
	await start(0, true)
	hero.DebugInvincible = true
	for id: String in relics: hero.GrantRelic(id)
	await calm()
	if slow: hero.DebugAddMod(2, 0, 60.0, "test")
	await ticks(2)

func stars() -> void:
	gm.DebugUnlockAll()
	await start(0, false)
	hero.DebugInvincible = true
	await calm()
	var f := foe(Vector2(90, 0))
	var dmg: float = snap("damage")
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(60)
	ok("the_normal_tear_is_as_ever", near(lost(f), dmg) and shots().is_empty(), lost(f))

	await stage()
	f = foe(Vector2(90, 0))
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(25)
	ok("a_star_flies_on_through_a_foe", near(lost(f), dmg * 0.6) and shots().size() == 1, "%s %s" % [lost(f), shots().size()])
	await ticks(90)
	ok("one_tap_comes_home_by_itself", near(lost(f), dmg * 1.2) and shots().is_empty(), "%s %s" % [lost(f), shots().size()])

	await stage()
	f = foe(Vector2(90, 0))
	var far := foe(Vector2(140, 0))
	await one(60)
	var star: Node2D = shots()[0]
	var place: Vector2 = star.global_position
	ok("it_hangs_at_60_percent_of_the_range", star.Hangs and absf(place.x - hero.global_position.x - 180.0) < 14.0, place - hero.global_position)
	ok("only_the_first_foe_on_the_way_out", near(lost(f), dmg * 0.6) and lost(far) == 0.0, "%s %s" % [lost(f), lost(far)])
	var inside := foe(place - hero.global_position + Vector2(0, 4))
	var orb: Node2D = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	current_scene.add_child(orb)
	orb.Launch(place + Vector2(0, -40), Vector2.DOWN, 120.0, 1, 1, null, null)
	await ticks(50)
	ok("it_hurts_nobody_while_it_hangs", star.Hangs and lost(inside) == 0.0 and star.global_position == place, lost(inside))
	ok("and_stops_no_shots", is_instance_valid(orb) and orb.visible and orb.global_position.y > place.y + 20.0)
	var wall := StaticBody2D.new()
	var shape := CollisionShape2D.new()
	shape.shape = RectangleShape2D.new()
	shape.shape.size = Vector2(10, 200)
	wall.add_child(shape)
	room().add_child(wall)
	wall.global_position = hero.global_position + Vector2(60, 0)
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, false)
	await ticks(12)
	ok("not_before_a_quarter_second", star.Hangs)
	var closest := INF
	for i in 70:
		await physics_frame
		if is_instance_valid(star): closest = minf(closest, star.global_position.distance_to(hero.global_position))
	ok("home_through_a_wall", closest < 30.0 and shots().is_empty(), closest)
	ok("the_first_foe_on_the_way_back_was_inside", near(lost(inside), dmg * 0.6) and near(lost(f), dmg * 0.6) and lost(far) == 0.0, "%s %s %s" % [lost(inside), lost(f), lost(far)])

	await stage()
	await one(60)
	star = shots()[0]
	inside = foe(star.global_position - hero.global_position + Vector2(0, 4))
	await ticks(30)
	ok("nor_one_that_has_hurt_nobody_yet", star.Hangs and lost(inside) == 0.0, lost(inside))
	await let_go(60)
	ok("but_whoever_stands_in_it_is_hurt_when_it_leaves", near(lost(inside), dmg * 0.6), lost(inside))

	# What a boss leaves lying about: a star that hangs touches nothing, but tears it when it flies on
	await stage()
	var sounds: Node = root.get_node("AudioManager")
	var heard: int = sounds.DebugPlayed("StarsHome")
	await one(60)
	var sac: Node2D = load("res://scripts/bosses/EggSac.cs").new()
	room().add_child(sac)
	sac.global_position = shots()[0].global_position
	await ticks(20)
	ok("a_hanging_star_breaks_no_sac", is_instance_valid(sac) and not sac.IsDone and shots().size() == 1)
	await let_go(40)
	ok("but_a_star_flying_on_does", not is_instance_valid(sac) or sac.IsDone)
	ok("one_sound_for_all", sounds.DebugPlayed("StarsHome") == heard + 1, sounds.DebugPlayed("StarsHome") - heard)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(90)
	ok("a_single_tap_is_heard_too", shots().is_empty() and sounds.DebugPlayed("StarsHome") >= heard + 1, sounds.DebugPlayed("StarsHome") - heard)
	await stage()
	heard = sounds.DebugPlayed("StarsHome")
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, true)
	await ticks(3)
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, false)
	await ticks(100)
	ok("heard_after_a_tap_with_the_button", sounds.DebugPlayed("StarsHome") == heard + 1, sounds.DebugPlayed("StarsHome") - heard)

	# Held for too long
	await stage()
	f = foe(Vector2(90, 0))
	await one(60)
	ok("still_there", hero.DebugHanging == 1)
	await ticks(150)
	ok("after_2_5_s_it_goes_out", shots().all(func(p: Node2D) -> bool: return absf(p.global_position.x - hero.global_position.x) < 5.0) and near(lost(f), dmg * 0.6), "%s %s" % [shots().size(), lost(f)])
	await let_go()
	await stage(["returning_sickle"])
	f = foe(Vector2(90, 0))
	await one(260)
	ok("with_the_sickle_it_comes_home", near(lost(f), dmg * 1.2), "%s %s" % [shots().size(), lost(f)])
	await let_go()

	# Too many: quick shots
	await stage([], false)
	hero.DebugAddMod(2, 2, -0.5, "test")
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, true)
	var most := 0
	for i in 240:
		await physics_frame
		most = maxi(most, hero.DebugHanging)
	ok("six_at_most", most == 6, most)
	hero.DebugMouse(hero.global_position + Vector2.RIGHT * 300.0, false)
	await ticks(70)
	ok("all_come_home", shots().is_empty(), shots().size())

	# The Bright Star is the 4th shot
	await stage()
	f = foe(Vector2(70, 0))
	far = foe(Vector2(120, 0))
	var last := foe(Vector2(160, 0))
	for i in 3:
		hero.DebugAttack(Vector2.UP)
		await ticks(3)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(140)
	ok("the_bright_star_hurts_two_each_way", near(lost(f), dmg * 0.75) and near(lost(far), dmg * 1.5) and near(lost(last), dmg * 0.75), "%s %s %s" % [lost(f), lost(far), lost(last)])

	# Relics
	await stage(["death_scythe"])
	dmg = snap("damage")
	f = foe(Vector2(70, 0))
	far = foe(Vector2(120, 0))
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(140)
	ok("with_a_piercing_relic_everyone", near(lost(f), dmg * 1.2) and near(lost(far), dmg * 1.2), "%s %s of %s" % [lost(f), lost(far), dmg])
	await stage(["trinity_core"])
	await one(60)
	ok("a_volley_is_one_shot", shots().size() >= 3 and hero.DebugHanging == 1, "%s %s" % [shots().size(), hero.DebugHanging])
	await let_go()
	await stage(["gravebloom_seed"])
	var seen := {}
	hero.DebugAttack(Vector2.RIGHT)
	for i in 140:
		await physics_frame
		for s: Node in get_nodes_in_group("split_shards"): seen[s.get_instance_id()] = true
	ok("gravebloom_goes_off_once", seen.size() == 6, seen.size())
	await stage(["second_hand"])
	dmg = snap("damage")
	f = foe(Vector2(90, 0))
	for i in 4:
		hero.DebugAttack(Vector2.RIGHT)
		await ticks(4)
	await ticks(170)
	ok("an_echo_is_a_plain_tear", near(lost(f), dmg * (3.6 + 1.5 + 0.6)), "%s of %s" % [lost(f), dmg])

	# A wall, and another room
	await stage()
	hero.global_position = room().global_position + Vector2(1130, 200)
	await one(50)
	ok("at_a_wall_it_hangs_in_front", hero.DebugHanging == 1 and shots()[0].global_position.x < room().global_position.x + 1230.0, shots()[0].global_position - room().global_position)
	gm.OnRoomCleared()
	for d: Array in [["bottom", Vector2i.UP], ["top", Vector2i.DOWN], ["right", Vector2i.LEFT], ["left", Vector2i.RIGHT]]:
		if rooms().IsRoomAt(Vector2i(4, 4) + d[1]):
			rooms().EnterRoom(Vector2i(4, 4) + d[1], d[0])
			break
	await ticks(3)
	ok("nothing_follows_into_another_room", shots().is_empty() and hero.DebugHanging == 0)

func dash(way := "move_right", wait := 25) -> void:
	Input.action_press(way)
	Input.action_press("dash")
	await ticks(2)
	Input.action_release("dash")
	await ticks(wait)
	Input.action_release(way)
	await ticks(1)

func forms() -> Array: return get_nodes_in_group("left_behind").filter(func(n: Node) -> bool: return not n.is_queued_for_deletion())

func behind() -> void:
	gm.DebugUnlockAll()
	await start(7, false)
	await calm()
	await dash()
	ok("the_normal_sundered_is_as_ever", forms().is_empty() and near(snap("dash_seconds"), 1.2) and hero.InBodyForm)

	await start(7, true)
	hero.DebugInvincible = true
	hero.GrantRelic("frost_needle")
	await calm()
	ok("the_price", near(snap("dash_seconds"), 1.5), snap("dash_seconds"))
	var soul: float = snap("damage")
	var from: Vector2 = hero.global_position
	await dash()
	ok("the_old_form_stays", forms().size() == 1 and forms()[0].global_position.distance_to(from) < 8.0 and hero.global_position.x - from.x > 100.0, forms().size())
	ok("it_looks_like_the_hero", forms()[0].get_child_count() == 1 and forms()[0].get_child(0).texture != null and absf(forms()[0].get_child(0).position.x) < 20.0)
	hero.global_position = from + Vector2(400, 0)
	var f := foe(Vector2(-460, 0))           # near the form, far from the hero
	var other := foe(Vector2(100, 0))        # nearer to the hero
	hero.DebugAttack(Vector2.UP)
	await ticks(20)
	ok("the_soul_throws_a_tear", near(lost(f), soul * 0.3) and lost(other) == 0.0, "%s of %s" % [lost(f), soul])
	ok("no_mark_and_no_relic", f.StatusManager.PowerCount == 0 and not f.StatusManager.HasEffect(3), f.StatusManager.PowerCount)
	hero.DebugAttack(Vector2.UP)
	await ticks(12)
	hero.DebugAttack(Vector2.UP)
	await ticks(12)
	hero.DebugAttack(Vector2.UP)
	await ticks(40)
	ok("three_times", near(lost(f), soul * 0.9) and forms().is_empty(), "%s of %s" % [lost(f), soul])

	# The body stays: a slash, no parry, no shot sent back
	await calm()
	await ticks(90)
	from = hero.global_position
	var body: float = snap("damage")
	ok("in_the_body", hero.InBodyForm)
	await dash("move_left")
	hero.global_position = from + Vector2(-400, 0)
	f = foe(Vector2(435, 0))
	var b: Node2D = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	b.Speed = 1.0
	b.Direction = Vector2.LEFT
	b.position = from + Vector2(40, 6)
	current_scene.add_child(b)
	hero.DebugAttack(Vector2.UP)
	await ticks(15)
	ok("the_body_slashes", near(lost(f), body * 0.3) and body > soul, "%s of %s" % [lost(f), body])
	ok("and_returns_nothing", is_instance_valid(b) and not b.IsDeflected)
	await ticks(100)
	await dash()
	ok("only_one_at_a_time", forms().size() == 1 and forms()[0].global_position.distance_to(hero.global_position) < 250.0, forms().size())
	await ticks(130)
	ok("it_stays_for_3_s", forms().size() == 1)
	await ticks(35)
	ok("and_then_goes", forms().is_empty())

	# Nobody there: nothing is used up. Rally gets nothing
	await calm()
	await dash("move_left")
	hero.DebugAttack(Vector2.UP)
	await ticks(3)
	ok("without_a_foe_it_waits", forms().size() == 1 and forms()[0].Left == 3)
	await ticks(100)
	hero.DebugInvincible = false
	hero.DebugSetHealthPool(12)
	hero.TakeDamage(2)
	from = hero.global_position
	await dash("move_left")
	hero.global_position = from + Vector2(-300, 0)
	f = foe(Vector2(330, 0))
	hero.DebugAttack(Vector2.UP)
	await ticks(20)
	ok("rally_gets_nothing", lost(f) > 0.0 and hero.DebugRallyPoints == 0 and snap("rally_won") == 0, "%s %s" % [lost(f), hero.DebugRallyPoints])
	hero.DebugInvincible = true
	gm.OnRoomCleared()
	for d: Array in [["bottom", Vector2i.UP], ["top", Vector2i.DOWN], ["right", Vector2i.LEFT], ["left", Vector2i.RIGHT]]:
		if rooms().IsRoomAt(Vector2i(4, 4) + d[1]):
			rooms().EnterRoom(Vector2i(4, 4) + d[1], d[0])
			break
	await ticks(3)
	ok("it_stays_in_its_room", forms().is_empty())
