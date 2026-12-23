extends SceneTree

# The banner of a found item is small, fits its text, and any key, mouse button or gamepad input closes it. The press still
# reaches the hero: with W held the banner goes and the hero keeps walking.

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
func hud(): return current_scene.find_child("ItemBanner", true, false).owner
func banner() -> Control: return hud().find_child("ItemBanner", true, false)
func show_it(text := "A short text") -> void: hud().ShowItemBanner("Test Relic", text, Color.WHITE, null)

func key(code: Key, down: bool, echo := false) -> InputEvent:
	var e := InputEventKey.new()
	e.keycode = code
	e.physical_keycode = code
	e.pressed = down
	e.echo = echo
	return e
func mouse(down: bool) -> InputEvent:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.position = Vector2(600, 500)
	e.pressed = down
	return e
func pad(down: bool) -> InputEvent:
	var e := InputEventJoypadButton.new()
	e.button_index = JOY_BUTTON_X
	e.pressed = down
	return e
func stick(value: float) -> InputEvent:
	var e := InputEventJoypadMotion.new()
	e.axis = JOY_AXIS_LEFT_X
	e.axis_value = value
	return e

func run() -> void:
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(100)
	var hero: Node2D = get_first_node_in_group("player")
	hero.DebugInvincible = true

	show_it("A long text that needs more than a single line in a banner this small, as some of the relics have, and then even some more")
	await ticks(40)
	var tall := banner().size
	show_it()
	await ticks(40)
	var small := banner().size
	ok("it is small", small.x <= 340.0 and small.y <= 60.0, str(small))
	ok("a long text makes it taller, not wider", tall.x == small.x and tall.y > small.y and tall.y <= 90.0, "%s then %s" % [tall, small])
	ok("it is in the middle", absf(banner().get_global_rect().get_center().x - root.get_visible_rect().size.x / 2.0) < 2.0, str(banner().get_global_rect()))
	await ticks(300)
	ok("it stays until something is pressed", banner().visible)

	for way in [["a key without a use", key(KEY_J, true), key(KEY_J, false)], ["the mouse", mouse(true), mouse(false)],
			["a gamepad button", pad(true), pad(false)], ["a stick", stick(1.0), stick(0.0)]]:
		show_it()
		await ticks(60)
		Input.parse_input_event(way[1])
		await ticks(25)
		ok("%s closes it" % way[0], not banner().visible)
		Input.parse_input_event(way[2])
		await ticks(5)

	# W closes it and the hero walks with the same press, for as long as it is held
	show_it()
	await ticks(60)
	var from := hero.global_position
	Input.parse_input_event(key(KEY_W, true))
	await ticks(6)
	var soon := hero.global_position
	await ticks(24)
	var later := hero.global_position
	ok("W closes it", not banner().visible)
	ok("and the hero walks at once and goes on", soon.y < from.y - 1.0 and later.y < soon.y - 20.0, "%s %s %s" % [from, soon, later])

	# Still holding W while the next item is found: the held key alone doesn't close that one
	show_it()
	for i in 60:
		Input.parse_input_event(key(KEY_W, true, true))
		await physics_frame
	ok("a key held since before doesn't close the next one", banner().visible)
	Input.parse_input_event(key(KEY_W, false))
	await ticks(5)

	# A press just after it appears is not lost, and it can be seen for a moment
	show_it()
	await ticks(5)
	Input.parse_input_event(key(KEY_A, true))
	Input.parse_input_event(key(KEY_A, false))
	await ticks(10)
	ok("it can be seen for a moment", banner().visible)
	await ticks(45)
	ok("then the early press closes it", not banner().visible)
	finish()
