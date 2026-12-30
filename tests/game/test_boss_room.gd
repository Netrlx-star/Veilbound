extends SceneTree

# The boss room from door to reward, through the real RoomManager on floors 1 to 3: the gates come down and
# are solid, the boss waits for its intro, its guard stiffens under fast hits and recovers, dying lifts the gates, and the trapdoor, the relic pedestal and
# (floor 3) the victory portal appear once.

var gm
var results := []
var defeated := 0

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n): for i in n: await physics_frame
func pl(): return get_first_node_in_group("player")
func rm():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null
func boss():
	for e in get_nodes_in_group("enemies"):
		if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func count(part) -> int:
	return rm().CurrentRoom.get_children().filter(func(n): return part in str(n.name) or (n.get_script() != null and part in n.get_script().resource_path)).size()

# Walks at each door gap for a second; the furthest the hero got past the walls' inner edge
func push_out() -> float:
	var room = rm().CurrentRoom
	var worst = -INF
	for way in [["move_left", Vector2(150, 360)], ["move_right", Vector2(1130, 360)], ["move_up", Vector2(640, 150)], ["move_down", Vector2(640, 570)]]:
		pl().global_position = room.global_position + way[1]
		await ticks(2)
		Input.action_press(way[0])
		Input.action_press("dash"); await ticks(2); Input.action_release("dash")
		await ticks(60)
		Input.action_release(way[0])
		if rm().CurrentRoom != room: return INF
		var at = pl().global_position - room.global_position
		worst = maxf(worst, maxf(maxf(64.0 - at.x, at.x - 1216.0), maxf(64.0 - at.y, at.y - 656.0)))
		await ticks(75)   # the dash comes back
	return worst

func run():
	await ticks(30)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(100)
	for floor in [1, 2, 3]:
		var tag = "floor %d:" % floor
		if floor > 1:
			gm.NextFloor()
			await ticks(100)
		pl().DebugInvincible = true
		defeated = 0
		rm().BossDefeated.connect(func(): defeated += 1)
		var at = rm().DebugFindRoom(2)
		ok(tag + " the map has a boss room", at.x >= 0)
		rm().EnterRoom(at, "center")
		await ticks(5)
		var b = boss()
		ok(tag + " its boss is there and the room is sealed", b != null and not rm().CurrentRoom.IsCleared)
		if b == null: continue
		pl().global_position = rm().CurrentRoom.global_position + Vector2(200, 200)
		var hp = b.CurrentHealth
		b.TakeDamage(5.0, false)
		ok(tag + " during the intro nothing hurts it and it does not attack", b.CurrentHealth == hp and b.DebugRunner() == "")
		b.DebugHoldAttacks = true
		b.DebugEndIntro()
		var out = await push_out()
		ok(tag + " nobody walks or dashes out of the fight", out < 1.0, "past the wall by %.0f px" % out)
		b.TakeDamage(5.0, false)
		ok(tag + " after the intro it can be hurt", b.CurrentHealth < hp)
		var last = 0.0
		var same = true
		for i in 14:
			var before = b.CurrentHealth
			var told = b.TakeDamage(5.0, false)
			last = before - b.CurrentHealth
			same = same and absf(told - last) < 0.01
		ok(tag + " the guard weakens hits that come too fast, to 40% at most", absf(last - 2.0) < 0.01, "%.2f of 5" % last)
		ok(tag + " a hit reports the damage it really did", same)
		await ticks(240)
		var rested = b.CurrentHealth
		b.TakeDamage(5.0, false)
		ok(tag + " and lets go after a pause", absf(rested - b.CurrentHealth - 5.0) < 0.01, "%.2f of 5" % (rested - b.CurrentHealth))
		ok(tag + " no reward while it lives", count("rapdoor") == 0 and count("ItemPedestal") == 0 and count("VictoryPortal") == 0)
		pl().global_position = rm().CurrentRoom.global_position + Vector2(200, 200)
		await ticks(3)   # the doors must see that the hero has left them
		b.DebugKill()
		await ticks(240)   # the staged kill takes 3 s
		ok(tag + " its death is announced once and opens the room", defeated == 1 and rm().CurrentRoom.IsCleared, str(defeated))
		ok(tag + " two ways down, one pedestal; on floor 3 one way down and a portal",
			count("rapdoor") == (1 if floor == 3 else 2) and count("ItemPedestal") == 1 and count("VictoryPortal") == (1 if floor == 3 else 0),
			"%d %d %d" % [count("rapdoor"), count("ItemPedestal"), count("VictoryPortal")])
		ok(tag + " time runs at full speed again and no boss tear is left", Engine.time_scale == 1.0 and get_nodes_in_group("enemy_projectiles").is_empty())
	finish()
