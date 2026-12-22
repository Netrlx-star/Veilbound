extends SceneTree

# Hit weight: every source has the weight of the design's table, the weight decides the pause and the camera kick, burn and
# poison never disturb the game, a status keeps its colour through hits, numbers and looks never touch the shared random
# generator, and "low health" means low for every hero. Runs at a fixed 60 frames a second, so a pause is counted in frames.
const WANDERER := 0
const BLADESMITH := 1
const PYRE := 2
const VOW := 3
const MUMMER := 4
const STORM := 5
const TITHE := 6
const SUNDERED := 7
const TICK := 0
const LIGHT := 1
const MEDIUM := 2
const HEAVY := 3
const POISON := 1
const BURN := 2
const HP := 5000.0

var gm
var lab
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
	lab = load("res://scripts/systems/FeelLab.cs").new()
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func frames(n: int) -> void:
	for i in n: await process_frame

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
	await ticks(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(60)
	pl().DebugInvincible = true
	await clear()

func clear() -> void:
	for g in ["enemies", "player_projectiles", "hero_sparks", "enemy_projectiles"]:
		for e in get_nodes_in_group(g): e.queue_free()
	await frames(30)

func foe(offset: Vector2, hp := HP):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	f.set_physics_process(false)
	f.DebugSetHealth(hp)
	return f

# The weights that land on a foe during one attack, in order
func weights(f, wait := 40) -> Array:
	f.DebugClearHits()
	pl().DebugAttack(Vector2.RIGHT)
	await frames(wait)
	return Array(f.DebugHitWeights).duplicate()   # the enemy keeps using its own list

# How long the game stands still after this call, in milliseconds of real time (one frame is 16.7 ms)
func pause_ms(act: Callable, watch := 30) -> int:
	await frames(20)
	act.call()
	var n := 0
	for i in watch:
		if Engine.time_scale < 0.5: n += 1
		await process_frame
	return roundi(n * 1000.0 / 60.0)

func about(ms: int, want: int) -> bool: return absi(ms - want) <= 18

func run() -> void:
	await frames(10)
	await sources()
	await relics()
	await pauses()
	await ticking()
	await colours()
	await hurt()
	await numbers()
	low_health()
	await frames(20)
	ok("time_restored", Engine.time_scale == 1.0, Engine.time_scale)
	finish()

func sources() -> void:
	await start(WANDERER)
	var f = foe(Vector2(70, 0))
	var got := []
	for i in 4: got.append(await weights(f))
	ok("wanderer_star_is_medium", got == [[LIGHT], [LIGHT], [LIGHT], [MEDIUM]], str(got))
	await start(BLADESMITH)
	f = foe(Vector2(35, 0))
	got = []
	for i in 3: got.append(await weights(f))
	ok("bladesmith_rupture_is_heavy", got == [[MEDIUM], [MEDIUM], [MEDIUM, HEAVY]], str(got))
	await start(VOW)
	f = foe(Vector2(35, 0))
	got = []
	for i in 4: got.append(await weights(f))
	ok("vow_icebreak_is_heavy", got == [[MEDIUM], [MEDIUM], [MEDIUM], [MEDIUM, HEAVY]], str(got))
	await start(STORM)
	f = foe(Vector2(70, 0))
	got = await weights(f)
	ok("storm_grounding_is_light", got == [LIGHT, LIGHT], str(got))
	await start(TITHE)
	f = foe(Vector2(35, 0))
	got = []
	for i in 5: got.append(await weights(f, 70))
	ok("tithe_coins_are_light", got[4].count(LIGHT) == 3 and got[4].count(HEAVY) == 0 and got[0] == got[1] and got[0].size() == 1, str(got))
	await start(PYRE)
	f = foe(Vector2(70, 0))
	got = await weights(f, 70)
	ok("pyre_shot_is_light_burn_ticks", got[0] == LIGHT and got.count(TICK) >= 1 and got.count(TICK) == got.size() - 1, str(got))
	await clear()
	f = foe(Vector2(70, 0))
	pl().DebugFireball(Vector2.RIGHT)
	await frames(25)
	ok("fireball_is_heavy", Array(f.DebugHitWeights).has(HEAVY), str(f.DebugHitWeights))
	await start(SUNDERED)
	f = foe(Vector2(70, 0))
	got = await weights(f)
	ok("sundered_soul_is_light", got == [LIGHT], str(got))
	Input.action_press("dash"); await frames(2); Input.action_release("dash"); await frames(90)
	await clear()
	f = foe(Vector2(35, 0))
	got = await weights(f)
	ok("sundered_body_is_medium", got[0] == MEDIUM, str(got))
	# A swing that is still going when a dash changes the form keeps its weight
	await clear()
	var swung: Vector2 = pl().global_position
	pl().DebugAttack(Vector2.RIGHT)
	Input.action_press("dash"); await frames(2); Input.action_release("dash")
	f = foe(Vector2.ZERO)
	f.global_position = swung + Vector2(35, 0)
	await frames(12)
	ok("swing_before_dash_stays_medium", Array(f.DebugHitWeights) == [MEDIUM], str(f.DebugHitWeights))
	# Reckoning: soul tears mark, the body's swing collects
	await start(SUNDERED)
	f = foe(Vector2(35, 0))
	for i in 3: await weights(f)
	Input.action_press("dash"); await frames(2); Input.action_release("dash"); await frames(60)
	f.global_position = pl().global_position + Vector2(35, 0)
	got = await weights(f)
	ok("sundered_reckoning_is_heavy", got == [MEDIUM, HEAVY] and is_equal_approx(lab.PauseGranted(), 0.060), "%s %s" % [got, lab.PauseGranted()])
	await start(MUMMER)
	f = foe(Vector2(70, 0))
	got = []
	for i in 3: got.append(await weights(f, 70))
	ok("mummer_wisp_is_medium", got[0].count(MEDIUM) == got[1].count(MEDIUM) and got[2].count(MEDIUM) == got[0].count(MEDIUM) + 1 and not got[2].has(HEAVY), str(got))

func relics() -> void:
	# A damage relic makes the hero stronger, not the hits heavy; a relic that makes one hit strong does
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	pl().DebugAddMod(1, 0, 6.0, "test")
	var got: Array = await weights(f)
	ok("damage_relic_stays_medium", got == [MEDIUM], str(got))
	f.DebugClearHits()
	f.TakeDamage(500.0, false)
	ok("plain_damage_is_light", Array(f.DebugHitWeights) == [LIGHT], str(f.DebugHitWeights))
	# A returned bullet and a bomb are heavy
	f.DebugClearHits()
	var b = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	b.Direction = Vector2.RIGHT
	current_scene.add_child(b)
	b.global_position = f.global_position + Vector2(-60, 0)
	b.Deflect(Vector2.RIGHT, 1.4, Color.WHITE)
	await frames(40)
	ok("returned_bullet_is_heavy", Array(f.DebugHitWeights) == [HEAVY], str(f.DebugHitWeights))
	f.DebugClearHits()
	bomb(f.global_position + Vector2(40, 0))
	await frames(10)
	ok("bomb_is_heavy", Array(f.DebugHitWeights) == [HEAVY], str(f.DebugHitWeights))
	for row in [["astral_burst", HEAVY], ["bellshatter", LIGHT], ["ember_censer", LIGHT]]:
		await clear()
		f = foe(Vector2(60, 0))
		pl().GrantActiveItem(row[0], -1)
		pl().DebugUseActive()
		await frames(90)
		var felt := Array(f.DebugHitWeights).filter(func(w): return w != TICK)
		ok("weight_of_" + row[0], felt.size() >= 1 and felt.min() == row[1] and felt.max() == row[1], str(f.DebugHitWeights))
	# What companions, echoes and shards deal has no attack behind it: light, however strong
	f.DebugClearHits()
	pl().DebugHitAtProcDepth(f, 1)
	ok("procs_are_light", Array(f.DebugHitWeights) == [LIGHT], str(f.DebugHitWeights))
	# The blast of Caustic Flame
	await clear()
	pl().GrantRelic("viper_fang"); pl().GrantRelic("solar_core")
	var dying = foe(Vector2(60, 0), 1.0)
	f = foe(Vector2(90, 0))
	dying.StatusManager.ApplyEffect(BURN, 5.0, 0.0)
	dying.DebugTakeHit(9.0, LIGHT, false)
	await frames(5)
	ok("caustic_burst_is_light", Array(f.DebugHitWeights) == [LIGHT], str(f.DebugHitWeights))

func bomb(at: Vector2):
	var b = load("res://scenes/items/BombEntity.tscn").instantiate()
	b.FuseTime = 0.02
	current_scene.add_child(b)
	b.global_position = at
	return b

func pauses() -> void:
	await start(BLADESMITH)
	pl().DebugInvincible = true
	var f = foe(Vector2(300, 0))
	ok("light_hit_never_pauses", await pause_ms(func(): f.DebugTakeHit(3.0, LIGHT, true)) == 0)
	ok("light_hit_never_kicks", lab.KickUnits() == 0.0, lab.KickUnits())
	var ms = await pause_ms(func(): f.DebugTakeHit(3.0, MEDIUM, true))
	ok("medium_pauses_35", about(ms, 35), ms)
	ms = await pause_ms(func(): f.DebugTakeHit(3.0, HEAVY, true))
	ok("heavy_pauses_60", about(ms, 60), ms)
	f.DebugTakeHit(3.0, HEAVY, true)
	ok("heavy_kicks_3", is_equal_approx(lab.KickUnits(), 3.0), lab.KickUnits())
	f.DebugTakeHit(3.0, MEDIUM, true)
	ok("strongest_kick_wins", lab.KickUnits() > 2.0, lab.KickUnits())
	await frames(12)
	ok("kick_ends_in_100_ms", lab.KickUnits() == 0.0, lab.KickUnits())
	# Most hits land in the physics step, and start the pause in the middle of a frame: the kick still fades over 100 ms
	for w in [MEDIUM, HEAVY]:
		await frames(20)
		await physics_frame
		f.DebugTakeHit(3.0, w, true)
		var full: float = lab.KickUnits()
		await frames(4)   # at the start of the 4th frame 3 are over
		ok("kick_fades_not_snaps_%d" % w, lab.KickUnits() > full * 0.3 and lab.KickUnits() < full * 0.8, "%s of %s" % [lab.KickUnits(), full])

	# Five foes in one swing: one pause
	var crowd := []
	for i in 5: crowd.append(foe(Vector2(300, i * 30)))
	await frames(20)
	var before: int = lab.Pauses()
	ms = await pause_ms(func(): for c in crowd: c.DebugTakeHit(3.0, MEDIUM, true))
	ok("five_foes_one_pause", about(ms, 35) and lab.Pauses() == before + 1, "%d ms, %d" % [ms, lab.Pauses() - before])
	# The second foe dies: the same pause, 20 ms longer. A shot that kills doesn't pause
	crowd[1].DebugSetHealth(1.0)
	ms = await pause_ms(func(): crowd[0].DebugTakeHit(3.0, MEDIUM, true); crowd[1].DebugTakeHit(3.0, MEDIUM, true))
	ok("blade_kill_55", about(ms, 55), ms)
	crowd[2].DebugSetHealth(1.0)
	ok("shot_kill_no_pause", await pause_ms(func(): crowd[2].DebugTakeHit(3.0, LIGHT, false)) == 0)
	# Exact lengths, not only whole frames
	await frames(20)
	f.DebugTakeHit(3.0, MEDIUM, true)
	ok("grants_35", is_equal_approx(lab.PauseGranted(), 0.035), lab.PauseGranted())
	f.DebugTakeHit(3.0, MEDIUM, true)
	ok("same_weight_adds_nothing", is_equal_approx(lab.PauseGranted(), 0.035), lab.PauseGranted())
	await frames(6)   # 100 ms later: the first pause is over
	ok("first_pause_is_over", Engine.time_scale == 1.0)
	f.DebugTakeHit(3.0, HEAVY, true)
	ok("later_heavy_adds_25", is_equal_approx(lab.PauseGranted(), 0.060) and is_equal_approx(lab.PauseAdded(), 0.025) and Engine.time_scale < 0.5, "%s %s" % [lab.PauseGranted(), lab.PauseAdded()])
	# ... and a blade that kills during that second pause makes it 20 ms longer
	await frames(1)
	crowd[3].DebugSetHealth(1.0)
	crowd[3].DebugTakeHit(3.0, HEAVY, true)
	ok("third_hit_lengthens_the_pause", is_equal_approx(lab.PauseGranted(), 0.080) and lab.PauseAdded() > 0.021 and lab.PauseAdded() < 0.046, "%s %s" % [lab.PauseGranted(), lab.PauseAdded()])
	await frames(20)
	# The real 3rd swing of the Bladesmith: medium, then Rupture, one pause of a heavy hit
	await clear()
	f = foe(Vector2(35, 0))
	for i in 2: await weights(f)
	before = lab.Pauses()
	f.DebugClearHits()
	pl().DebugAttack(Vector2.RIGHT)
	var jump := Vector2.ZERO
	for i in 40:
		await process_frame
		if Array(f.DebugHitWeights).has(HEAVY) and jump == Vector2.ZERO: jump = f.DebugJump
	ok("rupture_jumps_along_the_blow", jump.x > 0.5, jump)
	ok("rupture_swing_pauses_60", is_equal_approx(lab.PauseGranted(), 0.060) and lab.Pauses() == before + 1, lab.PauseGranted())

func hits_heard(audio) -> int:
	return audio.DebugPlayed("HitLight") + audio.DebugPlayed("HitMedium") + audio.DebugPlayed("HitHeavy")

func ticking() -> void:
	await start(WANDERER)
	var f = foe(Vector2(300, 0))
	for i in 2: f.StatusManager.ApplyEffect(BURN if i == 0 else POISON, 3.0, 1.0)
	var audio = root.get_node("AudioManager")
	var heard := hits_heard(audio)
	var slowed := false
	var bright := false
	var hp: float = f.Health
	for i in 120:
		await process_frame
		slowed = slowed or Engine.time_scale < 1.0
		bright = bright or f.get_node("Sprite2D").modulate.b > 1.05
	ok("ticks_deal_damage", hp - f.Health >= 6.0, hp - f.Health)
	ok("ticks_never_slow_time", not slowed)
	ok("ticks_never_flash_or_sound_like_hits", not bright and hits_heard(audio) == heard)
	ok("ticks_never_play_hurt", f.CurrentArtAnimation.find("hurt") < 0, f.CurrentArtAnimation)

func colours() -> void:
	var f = foe(Vector2(300, 0))
	f.StatusManager.ApplyEffect(POISON, 20.0, 0.0)
	var tint: Color = f.get_node("Sprite2D").modulate
	for i in 10:
		f.DebugTakeHit(1.0, LIGHT, false)
		await frames(3)
	await frames(30)
	var after: Color = f.get_node("Sprite2D").modulate
	ok("status_colour_survives_ten_hits", tint != Color.WHITE and tint.is_equal_approx(after), "%s %s" % [tint, after])
	# ... and a status that ends in the middle of a flash leaves the plain colour
	f = foe(Vector2(250, 60))
	f.StatusManager.ApplyEffect(POISON, 0.1, 0.0)
	await frames(4)
	f.DebugTakeHit(1.0, LIGHT, false)
	await frames(40)
	after = f.get_node("Sprite2D").modulate
	ok("ended_status_leaves_no_colour", after.is_equal_approx(f.BaseSpriteTint), after)
	var reddest := 0.0
	var brightest := 0.0
	f.DebugTakeHit(1.0, LIGHT, false)
	for i in 20:
		await process_frame
		var c: Color = f.get_node("Sprite2D").modulate
		reddest = maxf(reddest, c.r - c.g)
		brightest = maxf(brightest, c.b)
	ok("flash_is_white_not_red", reddest < 0.05 and brightest > 1.5, "%s %s" % [reddest, brightest])

func hurt() -> void:
	await start(BLADESMITH)
	pl().DebugInvincible = false
	var ms = await pause_ms(func(): pl().TakeDamage(1))
	ok("hurt_pauses_80", about(ms, 80), ms)
	await frames(90)
	pl().TakeDamage(1)
	ok("hurt_kicks_4", is_equal_approx(lab.KickUnits(), 4.0), lab.KickUnits())
	pl().DebugInvincible = true
	await frames(20)

func numbers() -> void:
	# The same seed draws the same numbers whether the looks are on or off
	var sm = root.get_node("SettingsManager")
	var f = foe(Vector2(300, 0))
	f.set_process(false)
	seed(4711)
	var clean := randi()
	var draws := []
	for flashes in [2, 0]:
		sm.SetScreenFlashes(flashes)
		seed(4711)
		for i in 40: f.DebugTakeHit(1.0, LIGHT + i % 3, false)
		draws.append(randi())
	sm.SetScreenFlashes(2)
	ok("looks_never_touch_the_shared_dice", draws == [clean, clean], "%s %s" % [draws, clean])
	# Hidden numbers draw no less than shown ones: only a boss's can be hidden
	var boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = pl().global_position + Vector2(240, 0)
	boss.DebugHoldAttacks = true
	await frames(10)
	boss.DebugEndIntro()
	await frames(80)
	draws = []
	for show in [true, false]:
		sm.SetBossDamageNumbers(show)
		boss.DebugClearHits()
		seed(4711)
		for i in 40: boss.DebugTakeHit(0.1, LIGHT + i % 3, false)
		draws.append(randi())
		draws.append(boss.DebugHitWeights.size())
	sm.SetBossDamageNumbers(true)
	ok("hidden_numbers_never_touch_the_shared_dice", draws == [clean, 40, clean, 40], "%s %s" % [draws, clean])
	boss.queue_free()
	await frames(60)
	f.DebugTakeHit(9.0, LIGHT, false)
	f.DebugTakeHit(2.0, HEAVY, false)
	await frames(1)
	var kinds := []
	for n in get_nodes_in_group("damage_numbers"):
		if n.visible: kinds.append(n.DebugText)
	kinds.sort()
	ok("numbers_follow_weight_not_size", kinds == ["2.0", "9.0"] and lab.HeavyNumberIsPale(), str(kinds))
	for i in 60: f.DebugTakeHit(1.0, LIGHT, false)
	ok("at_most_24_numbers", get_nodes_in_group("damage_numbers").size() <= 24, get_nodes_in_group("damage_numbers").size())
	await frames(60)

func low_health() -> void:
	var wrong := []
	for c in [[6, 6, false], [3, 6, false], [2, 6, true], [1, 6, true], [0, 6, false], [2, 2, false], [1, 2, true], [1, 1, false], [4, 12, true], [5, 12, false]]:
		if lab.LowHealth(c[0], c[1]) != c[2]: wrong.append(c)
	ok("low_health_is_a_third_and_never_full", wrong.is_empty(), str(wrong))
