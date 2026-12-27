extends SceneTree

# Hero signatures: every power has its own sign and sound in the frame it strikes, at most one full sign every half second,
# signs change nothing, end quickly, and "the next one counts" is shown on the hero or on the foe.
const WANDERER := 0
const BLADESMITH := 1
const PYRE := 2
const VOW := 3
const MUMMER := 4
const STORM := 5
const TITHE := 6
const SUNDERED := 7
const BLEED := 4
const HP := 5000.0
# [hero, name, distance of the foe, attack that sets it off, element, sound, full signs, small signs]
const POWERS := [
	[BLADESMITH, "rupture", 35, 3, "steel", "SteelPower", 1, 0],
	[WANDERER, "bright_star", 70, 4, "starlight", "StarPower", 1, 0],
	[PYRE, "fireball", 90, 1, "fire", "FlamePower", 1, 0],
	[VOW, "icebreak", 35, 4, "frost", "FrostPower", 1, 0],
	[MUMMER, "wisp", 35, 3, "foxfire", "FoxfirePower", 1, 1],
	[STORM, "grounding", 70, 1, "lightning", "BoltPower", 1, 0],
	[TITHE, "toll", 35, 5, "coin", "CoinPower", 3, 0],
	[SUNDERED, "reckoning", 35, 3, "shadow", "ShadowPower", 1, 0],
]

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

func ticks(n: int) -> void:
	for i in n: await physics_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func start(hero: int, run_seed := 0) -> void:
	gm.EndRun(false)
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(str(run_seed if run_seed != 0 else 77))
	gm.StartNewRun()
	await ticks(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(60)
	pl().DebugInvincible = true
	await clear()

func clear() -> void:
	for g in ["enemies", "player_projectiles", "hero_sparks"]:
		for e in get_nodes_in_group(g): e.queue_free()
	await ticks(2)

func foe(offset: Vector2):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	f.set_physics_process(false)   # no knockback, no wandering
	f.DebugSetHealth(HP)   # a fly starts with 8
	f.set_meta("hp", f.Health)
	return f

func lost(f) -> float: return f.get_meta("hp") - f.Health

# One attack to the right, then long enough for the slash or tear to land; returns what the foe lost
func attack(target, wait := 30) -> float:
	var before: float = target.Health
	pl().DebugAttack(Vector2.RIGHT)
	await ticks(wait)
	return snappedf(before - target.Health, 0.01)

func near(a: float, b: float) -> bool: return absf(a - b) < 0.06
func dmg() -> float: return pl().DebugSnapshot()["damage"]
func dash() -> void:
	Input.action_press("dash")
	await ticks(2)
	Input.action_release("dash")
	await ticks(90)

func signs(): return get_nodes_in_group("power_signs")[0]
func count(element: String) -> Vector2i: return signs().DebugCounts().get(element, Vector2i.ZERO)
func heard(sound: String) -> int: return root.get_node("AudioManager").DebugPlayed(sound)
func fire(hero: int) -> void:
	if hero == PYRE: pl().DebugFireball(Vector2.RIGHT)
	else: pl().DebugAttack(Vector2.RIGHT)

func run() -> void:
	await ticks(10)
	ok("content_valid", gm.DebugContentErrorCount() == 0)
	for p in POWERS: await power(p)
	await same_game()
	await kills()
	await refused()
	await hero_dies()
	await crowd()
	await relics()
	await ends()
	await fast()
	await words()
	await marks()
	await loaded()
	await forms()
	sounds()
	finish()

# The attacks before it show nothing; the one that sets it off shows and sounds it in the frame the foe is hurt
func power(p: Array) -> void:
	await start(p[0])
	if p[0] == SUNDERED: await dash()   # the body spends the marks
	var f = foe(Vector2(p[2], 0))
	var element: String = p[4]
	var before := {}
	for q in POWERS: before[q[5]] = heard(q[5])
	var quiet := heard(p[5])
	for i in p[3] - 1: await attack(f, 45)
	var early := count(element) == Vector2i.ZERO and heard(p[5]) == quiet
	var sounded := heard(p[5])
	fire(p[0])
	var late := false
	var placed := true
	var shot_at := Vector2.ZERO
	var seen := Vector2i.ZERO
	var health: float = f.Health
	var longest := 0.0
	for i in 110:
		await physics_frame
		var now := count(element)
		if now.x > seen.x:
			# A full sign comes with a loss of health, never without one; the fireball's stands where it ends
			if f.Health >= health and p[0] != PYRE: late = true
			var there: Vector2 = shot_at if p[0] == PYRE else f.global_position
			for s in signs().DebugSigns():
				if s.element == element and not s.small and s.age == 0.0 and s.at.distance_to(there) > 30.0: placed = false
		seen = now
		health = f.Health
		for shot in get_nodes_in_group("player_projectiles"): shot_at = shot.global_position
		for s in signs().DebugSigns(): longest = maxf(longest, s.age)
	ok(p[1] + "_not_early", early)
	ok(p[1] + "_sign_and_sound", seen == Vector2i(p[6], p[7]) and heard(p[5]) - sounded == p[6], "%s sounds %d" % [seen, heard(p[5]) - sounded])
	ok(p[1] + "_when_it_hurts", not late and placed, "%s %s" % [late, placed])
	var others := []
	for q in POWERS:
		if q[4] != element and (count(q[4]) != Vector2i.ZERO or heard(q[5]) != before[q[5]]): others.append(q[1])
	ok(p[1] + "_nobody_elses", others.is_empty(), str(others))
	ok(p[1] + "_is_short", signs().DebugSigns().is_empty() and longest <= 0.3, longest)

# What a player's attacks do, tick by tick, and the state of the shared random numbers after them
func trace(p: Array, with_signs: bool) -> Array:
	await start(p[0])
	if p[0] == SUNDERED: await dash()
	if not with_signs: signs().free()
	seed(4711)
	var f = foe(Vector2(p[2], 0))
	var out := []
	for i in p[3] + 1:
		fire(p[0])
		for t in 40:
			await physics_frame
			out.append(snappedf(lost(f), 0.01))
	out.append(randi())
	return out

func same_game() -> void:
	var different := []
	for p in POWERS:
		var a: Array = await trace(p, true)
		var b: Array = await trace(p, false)
		if a != b or a[-2] <= 0.0: different.append(p[1])
	ok("same_game_without_signs", different.is_empty(), str(different))

# The hero dies while a sign is up: it ends like any other
func hero_dies() -> void:
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	for i in 3: await attack(f, 8 if i == 2 else 30)
	var was: int = signs().DebugSigns().size()
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	pl().TakeDamage(5)
	var left := 1
	for i in 120:
		await process_frame
		if get_nodes_in_group("power_signs").is_empty(): left = 0; break
		left = signs().DebugSigns().size()
		if left == 0: break
	ok("ends_when_hero_dies", was == 1 and left == 0, "%d %d" % [was, left])
	paused = false

# The 4th hit kills: the ice breaks all the same, and shows it
func kills() -> void:
	await start(VOW)
	var f = foe(Vector2(35, 0))
	f.DebugSetHealth(dmg() * 3.5)
	var quiet := heard("FrostPower")
	for i in 4:
		pl().DebugAttack(Vector2.RIGHT)
		await ticks(20)
	ok("icebreak_that_kills_shows", count("frost") == Vector2i(1, 0) and heard("FrostPower") - quiet == 1, count("frost"))

# A boss that can't be hurt yet is struck by nothing
func refused() -> void:
	await start(STORM)
	var boss = load("res://scenes/bosses/BossEnemy.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = pl().global_position + Vector2(70, 100)
	var f = foe(Vector2(70, 0))
	await ticks(2)
	await attack(f)
	ok("no_sign_on_the_unhurt", boss.IsInvulnerable and count("lightning") == Vector2i.ZERO, count("lightning"))
	boss.queue_free()
	await ticks(5)

# Four Ruptures in one swing: one full sign, the others small and silent; half a second later the next is full again
func crowd() -> void:
	await start(BLADESMITH)
	var foes := []
	for at in [Vector2(35, 0), Vector2(40, -18), Vector2(40, 18), Vector2(28, 10)]: foes.append(foe(at))
	for i in 2: await attack(foes[0])
	var before := heard("SteelPower")
	await attack(foes[0], 12)
	var all := foes.all(func(f): return near(lost(f), 3 * dmg() + 12.0))
	ok("four_ruptures_one_full", count("steel") == Vector2i(1, 3) and heard("SteelPower") - before == 1 and all, "%s %s" % [count("steel"), all])
	var small: Array = signs().DebugSigns().filter(func(s): return s.small)
	ok("small_ones_are_smaller", small.size() == 3 and small.all(func(s): return s.size < 0.7), str(small))
	await ticks(40)
	for i in 3: await attack(foes[0])
	ok("full_again_later", count("steel") == Vector2i(2, 6), count("steel"))

# What a relic does is not the hero's power
func relics() -> void:
	await start(WANDERER)
	pl().GrantRelic("Thorned Rosary")
	var quiet := heard("SteelPower")
	var f = foe(Vector2(70, 0))
	var burst := false
	for i in 60:
		await attack(f, 25)
		burst = burst or lost(f) > (i + 1) * dmg() * 1.25 + 11.0
		if burst: break
	var plain: Vector2i = count("steel")
	ok("relic_rupture_no_sign", burst and count("steel") == Vector2i.ZERO and heard("SteelPower") == quiet, "%s %s" % [burst, count("steel")])
	# ... but the Bladesmith's third stack is his Rupture, also when the relic adds it
	await start(BLADESMITH)
	pl().GrantRelic("Thorned Rosary")
	f = foe(Vector2(35, 0))
	for i in 12: await attack(f, 35)
	var ruptures := roundi((lost(f) - 12 * dmg()) / 12.0)
	var all: Vector2i = count("steel")
	ok("every_rupture_is_his", plain == Vector2i.ZERO and ruptures > 4 and all.x + all.y == ruptures, "%d %s" % [ruptures, all])
	await start(VOW)
	pl().GrantRelic("Stormglass Vial")
	f = foe(Vector2(35, 0))
	var second = foe(Vector2(35, -120))
	for i in 2: await attack(f)
	ok("relic_arc_no_sign", lost(second) > 0.0 and count("lightning") == Vector2i.ZERO, count("lightning"))

# A sign ends by itself when its foe dies, stops with the pause, and doesn't go along into another room
func ends() -> void:
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	f.DebugSetHealth(dmg() * 3 + 5.0)
	for i in 3: await attack(f, 10 if i == 2 else 30)
	ok("sign_when_foe_dies", count("steel") == Vector2i(1, 0) and signs().DebugSigns().size() == 1 and (not is_instance_valid(f) or f.Health <= 0.0), signs().DebugSigns().size())
	await ticks(20)
	ok("ends_without_foe", signs().DebugSigns().is_empty())
	await clear()
	f = foe(Vector2(35, 0))
	for i in 3: await attack(f, 8 if i == 2 else 30)
	paused = true
	var was = signs().DebugSigns()
	await create_timer(0.5, true).timeout
	var still = signs().DebugSigns()
	paused = false
	ok("pause_holds_sign", was.size() == 1 and still.size() == 1 and was[0].age == still[0].age, "%s %s" % [was, still])
	await ticks(30)
	for i in 3: await attack(f, 8 if i == 2 else 30)
	was = signs().DebugSigns().size()
	rm().EnterRoom(rm().CurrentRoomPos, "center")
	ok("gone_in_next_room", was == 1 and signs().DebugSigns().is_empty(), was)
	await ticks(10)

# Twice the limit's rate: every hit still counts, most signs are small
func fast() -> void:
	await start(STORM)
	var f = foe(Vector2(70, 0))
	for i in 8: await attack(f, 15)
	await ticks(20)
	var n := count("lightning")
	ok("limit_holds", n.x + n.y == 8 and n.x >= 3 and n.x <= 4, n)
	ok("limit_changes_no_damage", near(lost(f), 8 * dmg() * 1.25), lost(f))
	await ticks(30)
	var second = foe(Vector2(70, 90))
	await attack(f, 9)
	var at := []
	for i in 12:
		await physics_frame
		for s in signs().DebugSigns(): at.append(s.at.distance_to(second.global_position) < 2.0)
	ok("arc_has_the_sign", at.size() > 0 and not at.has(false), str(at))

# The power's name stands over the foe, not on the effect
func words() -> void:
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	for i in 3: await attack(f, 9 if i == 2 else 30)
	var names := get_nodes_in_group("damage_numbers").filter(func(n): return n.visible and n.DebugText.contains("RUPTURE"))
	ok("word_over_the_foe", names.size() == 1 and names[0].global_position.y < f.global_position.y - 30.0, names.size())
	await start(TITHE)
	f = foe(Vector2(35, 0))
	for i in 5: await attack(f, 1 if i == 4 else 30)
	var rows := {}
	for i in 60:
		await physics_frame
		names = get_nodes_in_group("damage_numbers").filter(func(n): return n.visible and n.DebugText.contains("TOLL"))
		if names.size() == 3:
			for a in names:
				for b in names:
					if a != b: rows[snappedf(absf(a.global_position.y - b.global_position.y), 1.0)] = true
			break
	ok("three_tolls_apart", names.size() == 3 and rows.keys().min() >= 18.0, str(rows.keys()))

func marked() -> Array: return signs().DebugMarked()

# The foe whose next hit counts carries the sign; the hero's tick is heard once for it
func marks() -> void:
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	await attack(f)
	var none := marked().is_empty()
	var ticked := heard("PowerReady")
	await attack(f)
	ok("rupture_foe_marked", none and marked() == [f.get_instance_id()] and heard("PowerReady") - ticked == 1, "%s %s" % [none, marked()])
	await ticks(60)
	ok("tick_only_once", heard("PowerReady") - ticked == 1, heard("PowerReady") - ticked)
	await attack(f)
	ok("rupture_mark_spent", marked().is_empty(), marked())
	await clear()
	# At most four, the nearest
	var foes := []
	for i in 6:
		var g = foe(Vector2(30 + 12 * i, 0))
		foes.append(g)
		for k in 2: g.StatusManager.ApplyEffect(BLEED, 3.0, 1.0)
	await ticks(3)
	var nearest := foes.slice(0, 4).map(func(g): return g.get_instance_id())
	ok("four_nearest_marked", marked().size() == 4 and nearest.all(func(id): return id in marked()), "%s %s" % [marked(), nearest])
	foes[0].queue_free()
	await ticks(3)
	ok("freed_foe_unmarked", marked().size() == 4 and not nearest[0] in marked())
	# Another foe among the nearest four is no news: they were all ready
	await ticks(70)
	ticked = heard("PowerReady")
	pl().global_position += Vector2(90, 0)
	await ticks(10)
	ok("no_tick_for_coming_nearer", marked().size() == 4 and heard("PowerReady") == ticked, heard("PowerReady") - ticked)
	# At most one tick a second
	await clear()
	await ticks(70)
	ticked = heard("PowerReady")
	for i in 6:
		var g = foe(Vector2(30 + 12 * i, 0))
		for k in 2: g.StatusManager.ApplyEffect(BLEED, 9.0, 1.0)
		await ticks(20)
	ok("one_tick_a_second", heard("PowerReady") - ticked == 2, heard("PowerReady") - ticked)

	await start(VOW)
	f = foe(Vector2(35, 0))
	for i in 3: await attack(f)
	var on := marked().size()
	await ticks(250)
	ok("ice_mark_fades_with_count", on == 1 and marked().is_empty() and f.StatusManager.PowerCount == 0, "%d %s" % [on, marked()])

	await start(SUNDERED)
	f = foe(Vector2(120, 0))
	for i in 3: await attack(f, 40)
	var soul: int = marked().size()
	Input.action_press("dash"); await ticks(2); Input.action_release("dash")
	await ticks(10)
	ok("marks_shown_to_the_body", f.StatusManager.PowerCount == 3 and soul == 0 and marked().size() == 1, "%d %d %d" % [f.StatusManager.PowerCount, soul, marked().size()])

	await ticks(90)
	Input.action_press("dash"); await ticks(2); Input.action_release("dash")
	await ticks(10)
	ok("marks_hidden_from_the_soul", f.StatusManager.PowerCount == 3 and marked().is_empty(), f.StatusManager.PowerCount)

	# The Pyre Acolyte's tick says that the fireball is charged
	await start(PYRE)
	ticked = heard("PowerReady")
	Input.action_press("shoot_facing")
	await ticks(40)
	var soon := heard("PowerReady") - ticked
	await ticks(20)
	var charged := heard("PowerReady") - ticked
	await ticks(70)
	Input.action_release("shoot_facing")
	ok("tick_when_charged", soon == 0 and charged == 1 and heard("PowerReady") - ticked == 1, "%d %d" % [soon, charged])

	# On the hero the pieces gather from outside, and are gone once the power went off
	for c in [[WANDERER, 3], [MUMMER, 2], [TITHE, 4]]:
		await start(c[0])
		f = foe(Vector2(35, 0))
		var glow = get_nodes_in_group("power_glow")[0]
		var hidden: bool = glow.DebugGathered == -1.0
		var began := 2.0
		var most := 0
		for i in c[1]:
			hidden = hidden and glow.DebugGathered == -1.0
			pl().DebugAttack(Vector2.RIGHT)
			for t in 30:
				await physics_frame
				if glow.DebugGathered >= 0.0:
					began = minf(began, glow.DebugGathered)
					if glow.DebugGathered < 1.0: most += 1
		var stands: bool = glow.DebugGathered == 1.0
		await attack(f)
		ok("pieces_gather_%d" % c[0], hidden and began < 0.2 and most in range(6, 14) and stands and glow.DebugGathered == -1.0, "%s %s %d %s" % [hidden, began, most, stands])

	for c in [[WANDERER, 70, 3], [TITHE, 35, 4], [STORM, 70, 3]]:
		await start(c[0])
		f = foe(Vector2(c[1], 0))
		ticked = heard("PowerReady")
		for i in c[2]: await attack(f)
		ok("hero_tick_%d" % c[0], heard("PowerReady") - ticked == (0 if c[0] == STORM else 1) and marked().is_empty(), heard("PowerReady") - ticked)

# A continued run whose next attack is the big one shows it and stays silent
func loaded() -> void:
	await start(WANDERER)
	for i in 3:
		pl().DebugAttack(Vector2.RIGHT)
		await ticks(20)
	rm().EnterRoom(rm().CurrentRoomPos, "center")   # saves
	await ticks(20)
	var ticked := heard("PowerReady")
	gm.ContinueSavedRun()
	await ticks(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(60)
	ok("loaded_ready_is_silent", pl().DebugSnapshot()["power_ready"] and heard("PowerReady") == ticked, "%s %d" % [pl().DebugSnapshot()["power_ready"], heard("PowerReady") - ticked])
	await clear()

# Both changes of form have their own sign and sound, and the sign stays with the hero
func forms() -> void:
	await start(SUNDERED)
	var bad := []
	for into in ["FormBody", "FormSoul"]:
		var before := heard(into)
		Input.action_press("dash"); await ticks(2); Input.action_release("dash")
		await ticks(5)
		var s = signs().DebugSigns()
		if heard(into) - before != 1: bad.append(into + " sound")
		if s.size() != 1 or s[0].kind != (1 if into == "FormBody" else 2): bad.append("%s sign %s" % [into, s])
		elif s[0].at.distance_to(pl().global_position) > 15.0: bad.append("%s left behind %s" % [into, s[0].at.distance_to(pl().global_position)])
		await ticks(20)
		if not signs().DebugSigns().is_empty(): bad.append(into + " stays")
		await ticks(70)
	ok("change_of_form", bad.is_empty(), str(bad))

# The powers' sounds: short, over an attack, under a kill, falling, without a clear high tone, unlike each other and unlike a warning
func sounds() -> void:
	var audio = root.get_node("AudioManager")
	var stats := {}
	var own := POWERS.map(func(p): return p[5])
	var guarded := []
	for n in audio.DebugSoundNames():
		if n.begins_with("Warn") or n in ["GoldCue", "AimLock", "Parry", "Coin", "Pickup", "RoomClear", "Bell", "ChargerWarn", "ShooterWarn", "GuardWarn"]: guarded.append(n)
	for n in own + guarded: stats[n] = audio.DebugSoundStats(n)
	var bad := []
	for n in own:
		var s = stats[n]
		print("SOUND %s length=%.3f loud=%.1f pitch=%.0f centre=%.0f tone=%.2f high=%.2f rise=%.2f" % [n, s.length, s.loudness, s.pitch, s.centre, s.tone, s.high_tone, s.rise])
		if s.length > 0.351: bad.append(n + " long")
		if absf(s.loudness + 19.0) > 1.0: bad.append(n + " loudness")
		if s.rise > 1.15: bad.append(n + " rises")
		if s.high_tone > 0.6: bad.append(n + " rings high")
		for take in range(1, audio.DebugTakes(n)):
			var t = audio.DebugTakeStats(n, take)
			if t.length > 0.351 or absf(t.loudness + 19.0) > 1.0 or t.rise > 1.15 or t.high_tone > 0.6: bad.append("%s take %d" % [n, take])
		for kill in ["KillHeavy", "KillWet", "KillBrittle"]:
			if s.loudness > audio.DebugSoundStats(kill).loudness - 2.0: bad.append(n + " over " + kill)
	ok("sound_limits", bad.is_empty(), str(bad))
	var over := own.map(func(n): return audio.DebugHeardOver(n, "HitHeavy"))
	ok("heard_with_a_heavy_hit", over.min() >= 60, str(over))
	var close := []
	for i in own.size():
		for other in own.slice(i + 1) + guarded:
			var a = stats[own[i]]
			var b = stats[other]
			var alike: bool = absf(a.tone - b.tone) < 0.2 and absf(log(a.rise / b.rise)) < 0.2 if other in guarded else true
			if alike and absf(log(a.pitch / b.pitch)) < 0.12 and absf(log(a.centre / b.centre)) < 0.12: close.append(own[i] + "=" + other)
	ok("sounds_differ", close.is_empty(), str(close))
	var tick = audio.DebugSoundStats("PowerReady")
	ok("tick_is_quiet", tick.loudness < -30.0 and tick.length <= 0.08, "%s %s" % [tick.loudness, tick.length])
	var forms_ok := true
	for n in ["FormBody", "FormSoul"]:
		var s = audio.DebugSoundStats(n)
		print("SOUND %s length=%.3f loud=%.1f rise=%.2f high=%.2f" % [n, s.length, s.loudness, s.rise, s.high_tone])
		forms_ok = forms_ok and s.length <= 0.25 and s.loudness < -21.0 and s.rise <= 1.15 and s.high_tone <= 0.6
	ok("form_sounds_quiet", forms_ok)
