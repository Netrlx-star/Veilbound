extends SceneTree

# What is seen of hits, kills and impacts: each moment of the hit-weight design makes its pieces, there are never too many, all
# that is bright is gone within 0.3 s, nothing stays after a room change, a victim's hold ends at rest and never hides a
# warning, and Low graphics and the flash setting are obeyed. Runs at a fixed 60 frames a second.
const TICK := 0
const LIGHT := 1
const MEDIUM := 2
const HEAVY := 3
const STORM := 5
const LIFE := 18   # frames: everything bright is gone after them

var gm
var fx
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

func frames(n: int) -> void:
	for i in n: await process_frame

# Frames of game time: a hit pause doesn't count
func game_frames(n: int) -> void:
	while n > 0:
		if Engine.time_scale > 0.5: n -= 1
		await process_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func start(hero: int) -> void:
	gm.EndRun(false)
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("77")
	gm.StartNewRun()
	await frames(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await process_frame
	await frames(60)
	pl().DebugInvincible = true
	pl().global_position = rm().CurrentRoom.global_position + Vector2(400, 330)
	fx = get_first_node_in_group("hit_effects")
	await clear()

func clear() -> void:
	for g in ["enemies", "player_projectiles", "hero_sparks", "enemy_projectiles", "obstacles"]:
		for e in get_nodes_in_group(g): e.queue_free()
	await frames(30)
	fx.DebugClear()

# An enemy that stands still
func foe(offset: Vector2, kind := "Fly", hp := 5000.0, still := true):
	var f = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	f.set_physics_process(not still)
	f.DebugSetHealth(hp)
	return f

const PAUSE = 23   # a little longer than BaseEnemy.FlashPause

func run() -> void:
	await frames(10)
	await start(0)
	await hits()
	await crowds()
	await holds()
	await kills()
	await impacts()
	await bomb()
	await remains()
	await settings()
	await boss_cue()
	finish()

func hits() -> void:
	var f = foe(Vector2(100, 0))
	await frames(2)
	f.DebugTakeHit(1.0, TICK, false)
	ok("tick_two_pieces_no_shape", fx.DebugPieces() == 2 and fx.DebugOf("Dust") == 2, fx.DebugPieces())
	ok("tick_no_hold", not f.DebugHeld)
	for row in [[LIGHT, false, "Round", 6], [MEDIUM, true, "Streak", 6], [HEAVY, false, "Round", 10]]:
		fx.DebugClear()
		f.DebugTakeHit(1.0, row[0], row[1])
		ok("pieces_of_weight_%d" % row[0], fx.DebugOf(row[2]) == 1 and fx.DebugOf("Line") == row[3], "%d %d" % [fx.DebugOf(row[2]), fx.DebugOf("Line")])
		await game_frames(4)
		ok("shape_gone_%d" % row[0], fx.DebugOf(row[2]) == 0)
		await game_frames(LIFE)
		ok("bright_gone_%d" % row[0], fx.DebugBright() == 0, fx.DebugBright())
	# A shot lands in the physics step, before that frame is drawn: its shape is still seen for two frames
	fx.DebugClear()
	await physics_frame
	f.DebugTakeHit(1.0, LIGHT, false)
	await frames(3)   # the start of the 3rd frame: two were drawn
	ok("shape_seen_for_two_frames", fx.DebugOf("Round") == 1)
	await frames(1)
	ok("shape_not_seen_for_three", fx.DebugOf("Round") == 0)
	f.queue_free()
	# Lightning forks
	await start(STORM)
	foe(Vector2(100, 0))
	await frames(2)
	pl().DebugAttack(Vector2.RIGHT)
	var fork := 0
	for i in 40:
		await process_frame
		fork = maxi(fork, fx.DebugOf("Fork"))
	ok("lightning_forks", fork > 0)
	await start(0)

func crowds() -> void:
	var many := []
	for i in 10: many.append(foe(Vector2(80 + 20 * i, 0)))
	await frames(2)
	for f in many: f.DebugTakeHit(1.0, HEAVY, false)
	ok("six_full_bursts_then_two_pieces", fx.DebugOf("Line") == 6 * 10 + 4 * 2, fx.DebugOf("Line"))
	seed(5)
	var clean := randi()
	seed(5)
	var most := 0
	for i in 40:
		for f in many: f.DebugTakeHit(1.0, 1 + i % 3, i % 2 == 0)
		most = maxi(most, fx.DebugPieces())
	ok("never_more_than_200", most <= 200 and most > 60, most)
	for i in 60: many[0].DebugTakeHit(1.0, TICK, false)
	ok("full_at_200", fx.DebugPieces() == 200, fx.DebugPieces())
	ok("pictures_leave_the_dice_alone", randi() == clean)
	await game_frames(LIFE)
	ok("crowd_gone_in_time", fx.DebugPieces() == 0, fx.DebugPieces())
	await clear()

# Frames of game time that a hold lasts
func hold_frames(f) -> int:
	var n := 0
	for i in 60:
		if not f.DebugHeld: break
		if Engine.time_scale > 0.5: n += 1
		await process_frame
	return n

func holds() -> void:
	var f = foe(Vector2(100, 0), "Chaser")
	await frames(20)
	f.DebugTakeHit(1.0, LIGHT, false)
	ok("jumps_along_the_blow", f.DebugJump == Vector2(4, 0), f.DebugJump)
	var light := await hold_frames(f)
	ok("rest_after_hold", f.DebugJump == Vector2.ZERO)
	await frames(20)
	f.DebugTakeHit(1.0, HEAVY, false)
	var heavy := await hold_frames(f)
	ok("hold_lengths", light in [3, 4] and heavy in [5, 6, 7] and heavy > light, "%d %d" % [light, heavy])
	await frames(30)
	f.DebugTakeHit(1.0, LIGHT, false)
	await frames(2)
	f.DebugTakeHit(1.0, LIGHT, false)
	f.DebugTakeHit(1.0, HEAVY, false)
	f.DebugTakeHit(1.0, HEAVY, false)
	var both := 2 + await hold_frames(f)
	ok("holds_never_add_up", both <= heavy + 2, "%d of %d" % [both, heavy])
	f.queue_free()

	# The Charger announces its rush: the shudder goes on under fire, the picture neither stops nor jumps
	var c = foe(Vector2(-130, 0), "Charger", 5000.0, false)
	var before: int = root.get_node("AudioManager").DebugPlayed("ChargerWarn")
	for i in 240:
		c.global_position = pl().global_position + Vector2(-130, 0)
		await process_frame
		if root.get_node("AudioManager").DebugPlayed("ChargerWarn") > before: break
	c.DebugTakeHit(1.0, HEAVY, false)
	ok("no_hold_while_it_warns", not c.DebugHeld and c.DebugJump == Vector2.ZERO)
	ok("no_hurt_picture_while_it_warns", not c.CurrentArtAnimation.contains("hurt"), c.CurrentArtAnimation)
	var seen := {}
	for i in 20:
		await process_frame
		seen[signf(snappedf(c.get_node("Sprite2D").position.x, 0.5))] = true
	ok("shudder_goes_on", seen.has(1.0) and seen.has(-1.0), str(seen.keys()))
	await clear()

func kills() -> void:
	# A held foe that dies: its death plays to the end, it slides, and what it drops lies where it died
	var f = foe(Vector2(100, 60), "Chaser", 10.0)
	f.Champion = 2
	await frames(3)
	var art: bool = f.HasAnimatedArt
	f.DebugTakeHit(1.0, LIGHT, false)
	await frames(1)
	var spot: Vector2 = f.global_position
	fx.DebugClear()
	f.DebugTakeHit(99.0, LIGHT, false)
	ok("kill_pieces", fx.DebugOf("Dust") == 14, fx.DebugOf("Dust"))
	ok("death_ends_the_hold", not f.DebugHeld and f.DebugJump == Vector2.ZERO)
	await frames(2)
	ok("drops_lie_where_it_died", drop_near(spot))
	await game_frames(12)
	var slid: float = f.global_position.x - spot.x
	ok("body_slides", slid > 5.0 and slid <= 10.01 and absf(f.global_position.y - spot.y) < 0.1, slid)
	if art: ok("death_plays", f.CurrentArtAnimation.contains("death"), f.CurrentArtAnimation)
	var freed := false
	for i in 240:
		await process_frame
		if not is_instance_valid(f): freed = true; break
	ok("death_ends", freed)
	# Next to a wall it doesn't slide in
	var w = foe(Vector2.ZERO, "Chaser", 1.0)
	w.global_position = rm().CurrentRoom.global_position + Vector2(1100, 160)
	await frames(2)
	w.move_and_collide(Vector2(300, 0))
	var edge: float = w.global_position.x
	w.DebugTakeHit(9.0, LIGHT, false)
	await game_frames(12)
	ok("never_into_a_wall", w.global_position.x - edge < 1.0, w.global_position.x - edge)
	for row in [["Slime", "Dust"], ["Fly", "Line"], ["Turret", "Chip"]]:
		await clear()
		var s = foe(Vector2(100, 60), row[0], 1.0)
		await frames(2)
		s.DebugTakeHit(9.0, TICK, false)
		ok("falls_" + row[0], fx.DebugOf(row[1]) >= 14, fx.DebugOf(row[1]))
		if row[0] != "Turret":
			await game_frames(12)
			ok("bursts_" + row[0], not is_instance_valid(s))
	await clear()

func drop_near(spot: Vector2) -> bool:
	for n in get_nodes_in_group("pickups"):   # just made: it hops up to 20 units from there in 0.28 s
		if n.global_position.distance_to(spot) < 6.0: return true
	return false

func impacts() -> void:
	var room = rm().CurrentRoom
	var home: Vector2 = pl().global_position
	# At full range the shot fades with two pieces, on a wall four fly back
	pl().DebugAttack(Vector2.RIGHT)
	var most := 0
	for i in 200:
		await process_frame
		most = maxi(most, fx.DebugOf("Element"))
	ok("shot_fades_with_two", most == 2, most)
	pl().global_position = room.global_position + Vector2(1130, 160)
	await frames(3)
	pl().DebugAttack(Vector2.RIGHT)
	most = 0
	for i in 60:
		await process_frame
		most = maxi(most, fx.DebugOf("Element"))
	ok("wall_throws_four_back", most == 4, most)
	pl().global_position = home
	for row in [[1, 8], [0, 10]]:
		await clear()
		var o = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
		o.Type = row[0]
		o.DropRoll = 0.9
		room.add_child(o)
		o.global_position = home + Vector2(0, -150)
		await frames(2)
		o.Explode()
		ok("obstacle_%d" % row[0], fx.DebugOf("Chip") == row[1] and fx.DebugRemains() == 4, "%d %d" % [fx.DebugOf("Chip"), fx.DebugRemains()])
	await clear()
	pl().DebugInvincible = false
	pl().TakeDamage(1)
	pl().DebugInvincible = true
	ok("hurt_hero_eight_pieces", fx.DebugOf("Line") == 8, fx.DebugOf("Line"))
	await clear()
	# A bullet turned back by the Bladesmith
	await start(1)
	var b = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	b.Direction = Vector2.LEFT
	b.Speed = 60.0
	current_scene.add_child(b)
	b.global_position = pl().global_position + Vector2(45, 0)
	pl().DebugAttack(Vector2.RIGHT)
	var star := 0
	for i in 20:
		await process_frame
		star = maxi(star, fx.DebugOf("Star"))
	ok("returned_bullet_star", star == 1, star)
	await start(0)

func bomb() -> void:
	var b = load("res://scenes/items/BombEntity.tscn").instantiate()
	b.FuseTime = 0.1
	var at: Vector2 = pl().global_position + Vector2(300, 0)
	var inside = foe(Vector2(300, 0), "Chaser")
	var outside = foe(Vector2(300, 0), "Chaser")
	var reach: float = 110.0 + inside.HalfWidth
	inside.global_position = at + Vector2(reach - 3.0, 0)
	outside.global_position = at - Vector2(reach + 3.0, 0)
	await frames(3)
	current_scene.add_child(b)
	b.global_position = at
	for i in 30:
		await process_frame
		if fx.DebugOf("Ring") > 0: break
	ok("blast_disc_and_ring", fx.DebugOf("Disc") == 1 and fx.DebugOf("Ring") == 1 and fx.DebugOf("Smoke") == 12, "%d %d %d" % [fx.DebugOf("Disc"), fx.DebugOf("Ring"), fx.DebugOf("Smoke")])
	ok("ring_ends_where_the_blast_ends", inside.Health < 5000.0 and outside.Health == 5000.0, "%s %s" % [inside.Health, outside.Health])
	ok("one_scorch", fx.DebugRemains() == 1)
	ok("no_square", current_scene.get_children().filter(func(n): return n is ColorRect).is_empty())
	await game_frames(LIFE)
	ok("only_smoke_is_left", fx.DebugBright() == 0 and fx.DebugPieces() > 0, "%d %d" % [fx.DebugBright(), fx.DebugPieces()])
	await game_frames(40)
	ok("smoke_gone", fx.DebugPieces() == 0)
	# A blast that kills a full room is still seen itself, also on Low graphics
	for low in [false, true]:
		await clear()
		root.get_node("SettingsManager").SetLowGraphics(low)
		for i in 10: foe(Vector2(300, 0) + Vector2(70, 0).rotated(i * TAU / 10), "Chaser", 1.0)
		await frames(3)
		b = load("res://scenes/items/BombEntity.tscn").instantiate()
		b.FuseTime = 0.1
		current_scene.add_child(b)
		b.global_position = at
		var shown := 0
		for i in 30:
			await process_frame
			if fx.DebugOf("Dust") > 20:
				shown = fx.DebugOf("Disc") + fx.DebugOf("Ring")
				break
		ok("blast_on_a_crowd_is_seen_%s" % low, shown == 2, "%d, %d pieces" % [shown, fx.DebugPieces()])
	root.get_node("SettingsManager").SetLowGraphics(false)
	await clear()

func remains() -> void:
	for i in 10:
		var o = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
		o.Type = 0
		o.DropRoll = 0.9
		rm().CurrentRoom.add_child(o)
		o.global_position = pl().global_position + Vector2(20 * i, -150)
		o.Explode()
	ok("at_most_24_marks", fx.DebugRemains() == 24, fx.DebugRemains())
	await game_frames(60 * 11)
	ok("marks_stay_a_while", fx.DebugRemains() == 24)
	await game_frames(60 * 3)
	ok("marks_fade", fx.DebugRemains() == 0, fx.DebugRemains())
	var o2 = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
	rm().CurrentRoom.add_child(o2)
	o2.Explode()
	ok("marks_again", fx.DebugRemains() == 4)
	pl().global_position = rm().CurrentRoom.global_position + Vector2(640, 360)
	rm().EnterRoom(rm().CurrentRoomPos, "center")
	ok("room_change_clears_all", fx.DebugRemains() == 0 and fx.DebugPieces() == 0, "%d %d" % [fx.DebugRemains(), fx.DebugPieces()])
	await frames(30)
	await start(0)

func settings() -> void:
	var sm = root.get_node("SettingsManager")
	sm.SetLowGraphics(true)
	var f = foe(Vector2(100, 0))
	await frames(2)
	f.DebugTakeHit(1.0, HEAVY, false)
	ok("low_graphics_half", fx.DebugOf("Line") == 5, fx.DebugOf("Line"))
	for i in 100: f.DebugTakeHit(1.0, TICK, false)
	for i in 100: f.DebugTakeHit(1.0, TICK, false)
	ok("low_graphics_at_most_100", fx.DebugPieces() == 100, fx.DebugPieces())
	var o = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
	rm().CurrentRoom.add_child(o)
	o.Explode()
	ok("low_graphics_no_marks", fx.DebugRemains() == 0)
	sm.SetLowGraphics(false)
	# Settings, Hit Effects, Fewer: half the pieces, but the cap and the lights stay those of full graphics
	fx.DebugClear()
	sm.SetHitEffects(0)
	await frames(PAUSE)
	f.DebugTakeHit(1.0, HEAVY, false)
	ok("fewer_effects_half", fx.DebugOf("Line") == 5 and fx.DebugOf("Round") == 1, fx.DebugOf("Line"))
	for i in 100: f.DebugTakeHit(1.0, TICK, false)
	ok("fewer_effects_keep_the_cap", fx.DebugPieces() > 100, fx.DebugPieces())
	sm.SetHitEffects(1)
	# A very fast build: one full flash, then a shimmer without a mark until the pause is over
	fx.DebugClear()
	await frames(PAUSE)
	f.TakeDamage(1.0, false)
	var first = [f.FlashedFully, fx.DebugOf("Round"), fx.DebugOf("Line")]
	f.TakeDamage(1.0, false)
	var second = [f.FlashedFully, fx.DebugOf("Round"), fx.DebugOf("Line")]
	await frames(PAUSE)
	fx.DebugClear()
	f.TakeDamage(1.0, false)
	ok("fast_hits_flash_once", first == [true, 1, 6] and second == [false, 1, 8] and f.FlashedFully, "%s %s %s" % [first, second, f.FlashedFully])
	# Two shots land together: the second one's shimmer must not wipe out the first one's flash
	await frames(PAUSE)
	f.TakeDamage(1.0, false)
	f.TakeDamage(1.0, false)
	await frames(2)
	var body: Sprite2D = f.get_node("Sprite2D")
	ok("a_shimmer_leaves_a_running_flash_alone", body.modulate.r > 1.6, body.modulate)
	fx.DebugClear()
	await frames(PAUSE)
	sm.SetScreenFlashes(0)
	f.DebugTakeHit(1.0, HEAVY, false)
	ok("flashes_off_no_shape", fx.DebugOf("Round") == 0 and fx.DebugOf("Line") == 10)
	sm.SetScreenFlashes(2)
	await clear()

# While the gold parry flash shows, a hit draws nothing over the boss
func boss_cue() -> void:
	var boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = pl().global_position + Vector2(240, 0)
	boss.DebugHoldAttacks = true
	await frames(30)
	boss.DebugEndIntro()
	await frames(80)
	fx.DebugClear()
	boss.TakeDamage(1.0, true)
	ok("boss_hit_has_pieces", fx.DebugOf("Line") == 6 and fx.DebugOf("Round") == 1, "%d %d" % [fx.DebugOf("Line"), fx.DebugOf("Round")])
	ok("boss_never_held", not boss.DebugHeld and boss.DebugJump.x == 0.0)
	boss.DebugForceAttack("sweep")
	for i in 200:
		await process_frame
		if boss.ShowingCueFlash: break
	fx.DebugClear()
	var health: float = boss.Health
	boss.TakeDamage(1.0, true)
	ok("cue_stays_uncovered", boss.ShowingCueFlash and fx.DebugPieces() == 0 and boss.Health < health, fx.DebugPieces())
