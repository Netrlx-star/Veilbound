extends SceneTree

# The mouse as a weapon, with real mouse events: left attacks towards the pointer, right dashes, the one pressed
# last of mouse and arrows wins, and no click on a menu or from before a pause ever attacks.
var gm: Node
var sm: Node
var passed := 0
var total := 0
var shots: Array[Vector2] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	total += 1
	if cond: passed += 1
	print("TEST ", "PASS " if cond else "FAIL ", label, " ", detail)

func ticks(n: int) -> void:
	for i in n: await physics_frame

func hero() -> Node: return get_first_node_in_group("player")
func aim() -> Node: return hero().get_node("MouseAim")

func point(at: Vector2) -> void:
	var e := InputEventMouseMotion.new()
	e.position = root.get_final_transform() * at   # events count in window pixels, and a headless window is tiny
	e.global_position = e.position
	Input.parse_input_event(e)

func button(which: MouseButton, down: bool, at: Vector2) -> void:
	point(at)
	var e := InputEventMouseButton.new()
	e.button_index = which
	e.pressed = down
	e.button_mask = (1 << (which - 1)) if down else 0
	e.position = root.get_final_transform() * at
	e.global_position = e.position
	Input.parse_input_event(e)

func key(action: String, down: bool) -> void:
	var e := InputEventAction.new()
	e.action = action
	e.pressed = down
	Input.parse_input_event(e)

# The way the hero's new shots fly over the next moment (none = no attack)
func shot_ways(n := 40) -> Array[Vector2]:
	shots.clear()
	for p in get_nodes_in_group("test_seen"): p.remove_from_group("test_seen")
	for c in current_scene.get_children(): c.add_to_group("test_seen")
	for i in n:
		await physics_frame
		for c in current_scene.get_children():
			if not c.is_in_group("test_seen"):
				c.add_to_group("test_seen")
				if "Direction" in c and "MaxRange" in c: shots.append(c.Direction)
	return shots

func start(trial := "") -> void:
	paused = false
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	if trial == "": gm.StartNewRun()
	else: gm.DebugStartTrial(trial)
	await ticks(60)
	hero().global_position = Vector2(640, 400)
	hero().DebugInvincible = true
	await ticks(5)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated")
		quit(3)
		return
	gm = root.get_node("GameManager")
	sm = root.get_node("SettingsManager")
	run()

func run() -> void:
	await ticks(10)
	await start()
	ok("the cross is up in a run", aim().DebugCross)
	var at := Vector2(840, 300)
	button(MOUSE_BUTTON_LEFT, true, at)
	var ways := await shot_ways()
	var want: Vector2 = (at - hero().get_node("ProjectileSpawnPoint").global_position).normalized()
	ok("left attacks towards the pointer, at any angle", ways.size() >= 1 and absf(ways[0].angle_to(want)) < 0.03 and absf(ways[0].x) > 0.1 and absf(ways[0].y) > 0.1, "%s want %s" % [ways, want])
	key("shoot_left", true)
	ways = await shot_ways()
	ok("an arrow pressed later wins", ways.size() >= 1 and ways.all(func(w: Vector2) -> bool: return w == Vector2.LEFT), ways)
	button(MOUSE_BUTTON_LEFT, false, at)
	button(MOUSE_BUTTON_LEFT, true, at)
	ways = await shot_ways()
	ok("the mouse pressed again wins", ways.size() >= 1 and ways.all(func(w: Vector2) -> bool: return w.x > 0.1), ways)
	key("shoot_left", false)
	Input.action_press("shoot_facing")
	key("move_down", true)
	ways = await shot_ways(30)
	key("move_down", false)
	ok("F counts only when neither is held", ways.size() >= 1 and ways.all(func(w: Vector2) -> bool: return w.x > 0.1), ways)
	Input.action_release("shoot_facing")
	button(MOUSE_BUTTON_LEFT, false, at)
	await ticks(3)
	ok("letting go stops", (await shot_ways()).is_empty())

	# Right button: a dash, in walking direction, and like a key it isn't kept for later
	hero().global_position = Vector2(640, 400)
	await ticks(80)
	button(MOUSE_BUTTON_RIGHT, true, at)
	button(MOUSE_BUTTON_RIGHT, false, at)
	await ticks(4)
	ok("right dashes", hero().DashReadyRatio < 1.0)
	button(MOUSE_BUTTON_RIGHT, true, at)
	button(MOUSE_BUTTON_RIGHT, false, at)
	for i in 200:
		await physics_frame
		if hero().DashReadyRatio >= 1.0: break
	await ticks(10)
	ok("a click during the wait isn't kept", hero().DashReadyRatio >= 1.0)

	# A pause ends it, and a button still held from before doesn't attack after it
	button(MOUSE_BUTTON_LEFT, true, at)
	await ticks(5)
	paused = true
	await ticks(3)
	await process_frame
	ok("menus show the arrow", not aim().DebugCross)
	ok("a pause clears the button", not aim().Held)
	button(MOUSE_BUTTON_LEFT, true, at)   # a click on the menu, held while it closes
	for i in 3: await process_frame   # events arrive with the next frame
	paused = false
	ok("a click from the menu doesn't attack", (await shot_ways()).is_empty())
	button(MOUSE_BUTTON_LEFT, false, at)

	# Losing the window
	button(MOUSE_BUTTON_LEFT, true, at)
	await ticks(3)
	var held: bool = aim().Held
	aim().notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	ok("losing the window clears the button", held and not aim().Held)
	button(MOUSE_BUTTON_LEFT, false, at)

	# HUD: its panels don't swallow a click, its buttons keep it
	var over_panel := Vector2(140, 80)
	button(MOUSE_BUTTON_LEFT, true, over_panel)
	await ticks(2)
	ok("a click over a HUD panel still attacks", aim().Held)
	button(MOUSE_BUTTON_LEFT, false, over_panel)
	var stats: Button = null
	for b: Button in current_scene.find_children("*", "Button", true, false):
		if b.is_visible_in_tree() and b.text.contains("STATS"): stats = b
	ok("the STATS button is there", stats != null)
	if stats:
		var mid := stats.get_global_rect().get_center()
		point(mid)
		await process_frame
		await process_frame
		var under: Control = root.gui_get_hovered_control()
		button(MOUSE_BUTTON_LEFT, true, mid)
		await ticks(2)
		ok("a click on a HUD button doesn't attack", not aim().Held, "under the pointer: %s, mouse %s, button %s" % [under, root.get_mouse_position(), stats.get_global_rect()])
		button(MOUSE_BUTTON_LEFT, false, mid)

	# Other attack modes leave the mouse alone
	sm.SetShootingMode(1)
	button(MOUSE_BUTTON_LEFT, true, at)
	ok("arrow-key mode ignores the mouse", (await shot_ways()).is_empty() and not aim().DebugCross)
	button(MOUSE_BUTTON_LEFT, false, at)
	sm.SetShootingMode(2)

	# Whoever walks with the arrows must not attack with every step
	for k: Array in [["move_up", KEY_UP], ["move_down", KEY_DOWN], ["move_left", KEY_LEFT], ["move_right", KEY_RIGHT]]: sm.ApplyKeybind(k[0], k[1], false)
	key("shoot_left", true)
	ok("arrows that walk don't attack", (await shot_ways()).is_empty() and sm.AttackKeys() == "CLICK or F", sm.AttackKeys())
	key("shoot_left", false)
	for k: Array in [["move_up", KEY_W], ["move_down", KEY_S], ["move_left", KEY_A], ["move_right", KEY_D]]: sm.ApplyKeybind(k[0], k[1], false)
	ok("free again after a change", sm.AimKeysFree)

	# The Trial without a dash
	await start("oath_of_steel")
	button(MOUSE_BUTTON_RIGHT, true, at)
	button(MOUSE_BUTTON_RIGHT, false, at)
	await ticks(4)
	ok("no dash in the Oath of Steel", hero().DashReadyRatio >= 1.0)
	gm.EndRun(false)
	await ticks(5)
	await process_frame
	ok("the end screen shows the arrow", hero() == null or not aim().DebugCross)
	paused = false

	print("TEST SUMMARY %d/%d passed" % [passed, total])
	quit(0 if passed == total else 1)
