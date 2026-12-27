extends SceneTree

# The Charger's second rush: only from floor 3 on, only after a rush that never touched the hero, only at a hero in its lane, warned for the
# full 0.45 s, at most 0.98 s long, then a daze of 1.1 s. There is no third.

const START := Vector2(300, 360)
var gm: Node
var hero: Node2D
var results: Array[String] = []
var second_way := 0.0      # how far the second rush went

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

## Lets a Charger rush at the hero, who then stands at `place` seen from the Charger. Returns what it did as [state, second, ticks].
func rush(floor_no: int, place: Vector2, touch := false, from := START) -> Array:
	hero.global_position = from + Vector2(300, 0)
	var c: Node2D = load("res://scenes/enemies/ChargerEnemy.tscn").instantiate()
	c.SpawnSeed = 5
	c.IsSummon = true          # no champion
	c.SpawnFloor = floor_no
	current_scene.add_child(c)
	c.global_position = from
	c.DebugSetHealth(5000.0)
	var did := []
	second_way = 0.0
	var was := from
	for i in 700:
		await physics_frame
		var now := [c.DebugState, c.DebugSecond]
		if now[0] == "Charging" and now[1]: second_way += was.distance_to(c.global_position)
		was = c.global_position
		if did.is_empty() and now[0] == "Wander":
			c.global_position = from     # until it is ready to rush
			continue
		if did.is_empty() or did[-1][0] != now[0] or did[-1][1] != now[1]: did.append([now[0], now[1], 0])
		did[-1][2] += 1
		if now[0] == "Charging" and not (touch and did.size() < 3): hero.global_position = c.global_position + place
		if now[0] == "Wander": break
	c.queue_free()
	await ticks(2)
	return did

func names(did: Array) -> String:
	return " ".join(did.map(func(d: Array) -> String: return d[0] + ("2" if d[1] else "")))

func run() -> void:
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(125)
	hero = get_first_node_in_group("player")
	hero.DebugInvincible = true

	var twice := await rush(3, Vector2(-300, 0))
	ok("two_rushes", names(twice).begins_with("Telegraph Charging Telegraph2 Charging2 Dazed2 Wander"), names(twice))
	if twice.size() >= 5:
		ok("second_warning_in_full", absi(twice[2][2] - 27) <= 2, twice[2][2])
		ok("second_rush_is_short", twice[3][2] <= 60, twice[3][2])
		ok("longer_daze", absi(twice[4][2] - 66) <= 2, twice[4][2])
	ok("it_really_rushes", second_way > 200.0, second_way)
	# From the wall that ended the first rush, too
	var off_wall := await rush(3, Vector2(-500, 0), false, Vector2(850, 360))
	ok("two_rushes_off_a_wall", names(off_wall).begins_with("Telegraph Charging Telegraph2 Charging2 Dazed2 Wander"), names(off_wall))
	ok("the_wall_behind_doesnt_stop_it", off_wall[1][2] < 80 and second_way > 200.0, [off_wall[1][2], second_way])
	const ONCE := "Telegraph Charging Dazed Wander"
	ok("once_on_floor_2", names(await rush(2, Vector2(-300, 0))) == ONCE)
	ok("not_out_of_its_lane", names(await rush(3, Vector2(-200, 90))) == ONCE)
	ok("not_from_close_by", names(await rush(3, Vector2(-50, 0))) == ONCE)
	ok("not_after_a_touch", names(await rush(3, Vector2(-300, 0), true)) == ONCE)
	finish()
