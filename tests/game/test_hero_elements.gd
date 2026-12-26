extends SceneTree

# Hero elements: each hero's power fires on the right hit for the right damage, only the hero's own attacks count,
# relics don't switch a power off, nothing chains, and every hero has their own sounds and effects.
const WANDERER := 0
const BLADESMITH := 1
const PYRE := 2
const VOW := 3
const MUMMER := 4
const STORM := 5
const TITHE := 6
const SUNDERED := 7
const DAMAGE := 1
const PERCENT_MULT := 2
const BURN := 2
const SLOW := 3
const BLEED := 4
const FREEZE := 5
const HP := 5000.0
const ELEMENTS := ["Star", "Steel", "Flame", "Frost", "Foxfire", "Bolt", "Coin", "Spirit", "Shadow"]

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

# Attacks n times and returns the extra damage of each, over the plain hit
func extras(target, n: int, wait := 30) -> Array:
	var out := []
	for i in n: out.append(snappedf(await attack(target, wait) - dmg(), 0.01))
	return out

# How many hit effects appear on a foe during the next attack
func bursts_on(target, wait := 30) -> int:
	var seen := {}
	pl().DebugAttack(Vector2.RIGHT)
	for i in wait:
		await physics_frame
		for b in get_nodes_in_group("element_bursts"):
			if b.global_position.distance_to(target.global_position) < 5.0: seen[b.get_instance_id()] = true
	return seen.size()

# The pieces in the hit effect of the next attack, and whether it was gone within 0.3 s
func burst(target) -> Array:
	var before: float = target.Health
	pl().DebugAttack(Vector2.RIGHT)
	for i in 40:
		await physics_frame
		if target.Health < before: break
	await ticks(2)
	var pieces := 0
	for b in get_nodes_in_group("element_bursts"): pieces = maxi(pieces, b.PieceCount)
	await ticks(20)
	return [pieces, get_nodes_in_group("element_bursts").is_empty()]

func only_on(got: Array, every: int, amount: float) -> bool:
	for i in got.size():
		if not near(got[i], amount if (i + 1) % every == 0 else 0.0): return false
	return true

func run() -> void:
	await ticks(10)
	ok("content_valid", gm.DebugContentErrorCount() == 0)
	await wanderer()
	await blades()
	await mummer()
	await storm()
	await tithe()
	await sundered()
	await bosses()
	await status_relics()
	await no_chains()
	sounds()
	await own_sounds()
	await pause()
	await menu()
	finish()

func wanderer() -> void:
	await start(WANDERER)
	var f = foe(Vector2(70, 0))
	var g = await extras(f, 8)
	ok("star_every_4th", only_on(g, 4, dmg() * 0.25), str(g))
	await ticks(40)   # the last star flies on: let it end first
	var behind = foe(Vector2(120, 0))
	var third = foe(Vector2(170, 0))
	for i in 3: await attack(f, 40)
	ok("star_not_early", near(lost(behind), 0.0), lost(behind))
	ok("star_ready_glow", pl().DebugSnapshot()["power_ready"])
	await attack(f, 40)
	ok("star_pierces_one", near(lost(behind), dmg() * 1.25) and near(lost(third), 0.0), "%s %s" % [lost(behind), lost(third)])
	pl().DebugAttack(Vector2.RIGHT)
	var shot = get_nodes_in_group("player_projectiles")[0]
	ok("shot_hit_area_same", shot.get_node("CollisionShape2D").shape.radius == 6.0 and shot.scale == Vector2.ONE, shot.scale)
	var bullet = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	current_scene.add_child(bullet)
	ok("bullets_on_top", bullet.z_index == 10 and shot.z_index < 10, bullet.z_index)
	bullet.queue_free()
	await clear()

func blades() -> void:
	await start(BLADESMITH)
	var f = foe(Vector2(35, 0))
	var g = await extras(f, 6)
	ok("rupture_every_3rd", only_on(g, 3, 12.0), str(g))
	var effects := [await bursts_on(f), await bursts_on(f), await bursts_on(f)]
	ok("rupture_in_own_colour", effects == [1, 1, 2], str(effects))
	var settings = root.get_node("SettingsManager")
	var full: Array = await burst(f)
	settings.SetLowGraphics(true)
	var low: Array = await burst(f)
	settings.SetLowGraphics(false)
	ok("low_graphics_halves_pieces", full[0] >= 6 and low[0] * 2 == full[0], "%s %s" % [full, low])
	ok("hit_effect_is_short", full[1] and low[1])
	await start(PYRE)
	f = foe(Vector2(70, 0))
	await attack(f)
	ok("fire_burns", f.StatusManager.HasEffect(BURN) and not f.StatusManager.HasEffect(SLOW))
	pl().DebugAttack(Vector2.RIGHT)
	var own = get_nodes_in_group("player_projectiles")[0].get("Trail")
	await clear()
	pl().GrantRelic("Frost Needle")
	f = foe(Vector2(70, 0))
	pl().DebugAttack(Vector2.RIGHT)
	var frosted = get_nodes_in_group("player_projectiles")[0].get("Trail")
	await ticks(30)
	ok("fire_with_status_relic", f.StatusManager.HasEffect(BURN) and f.StatusManager.HasEffect(SLOW))
	ok("relic_colours_fire_trail", own != null and own.r > own.b and frosted.b > frosted.r, "%s %s" % [own, frosted])

	await start(VOW)
	f = foe(Vector2(35, 0))
	var close = foe(Vector2(45, -40))   # the slash reaches it too
	var far = foe(Vector2(150, -90))
	g = await extras(f, 3)
	ok("ice_counts", only_on(g, 9, 0.0) and f.StatusManager.PowerCount == 3 and not f.StatusManager.HasEffect(BLEED), "%s count=%d" % [g, f.StatusManager.PowerCount])
	close.StatusManager.ClearPowerCount()
	pl().DebugAttack(Vector2.RIGHT)
	await ticks(20)
	ok("ice_breaks_4th", near(lost(f), 4 * dmg() + 13.0), lost(f))
	ok("ice_chills_near", close.StatusManager.HasEffect(SLOW) and not f.StatusManager.HasEffect(SLOW) and not far.StatusManager.HasEffect(SLOW))
	await ticks(70)
	ok("chill_ends", not close.StatusManager.HasEffect(SLOW))
	await attack(f)
	await ticks(250)
	ok("count_fades", f.StatusManager.PowerCount == 0, f.StatusManager.PowerCount)
	# A 4th hit that kills still breaks the ice for the foes around
	await clear()
	f = foe(Vector2(35, 0))
	f.DebugSetHealth(dmg() * 3.5)
	var behind = foe(Vector2(-20, 0))
	for i in 4:
		pl().DebugAttack(Vector2.RIGHT)
		await ticks(20)
	ok("ice_chills_after_kill", behind.StatusManager.HasEffect(SLOW) and near(lost(behind), 0.0), lost(behind))
	await clear()
	f = foe(Vector2(35, 0))
	close = foe(Vector2(45, -40))
	pl().GrantRelic("Winter's Hymn")
	var froze := false
	for i in 24:
		await attack(f, 12)
		froze = froze or close.StatusManager.HasEffect(FREEZE)
	ok("hymn_freezes_alone", froze and lost(close) >= 24 * dmg(), lost(close))
	# A familiar's copy of the attack never counts, nor do the echo and its shards
	await clear()
	f = foe(Vector2(35, 0))
	var target = foe(Vector2(150, 0))
	pl().GrantRelic("Gargoyle Pup")
	await ticks(30)
	for i in 2: await attack(f, 60)
	ok("familiar_not_counted", f.StatusManager.PowerCount == 2 and target.StatusManager.PowerCount == 0 and lost(f) + lost(target) > 2 * dmg() + 0.1, "%d %d %s %s" % [f.StatusManager.PowerCount, target.StatusManager.PowerCount, lost(f), lost(target)])
	pl().DebugGrantBehaviour("boomerang")
	pl().DebugGrantBehaviour("split")
	await clear()
	f = foe(Vector2(35, 0))
	var other = foe(Vector2(110, 0))
	for i in 3: await attack(f, 60)
	ok("echo_not_counted", f.StatusManager.PowerCount == 3 and other.StatusManager.PowerCount == 0 and lost(other) > 0.0, "%d %d" % [f.StatusManager.PowerCount, other.StatusManager.PowerCount])

func mummer() -> void:
	var seen := {}
	for s in range(1, 30):
		if seen.size() == 2: break
		await start(MUMMER, s)
		var style = pl().DebugSnapshot()["attack"]
		if seen.has(style): continue
		seen[style] = true
		var blade: bool = style == 1
		var name := "blade" if blade else "tears"
		# Its two random relics could add their own damage: count the wisps themselves
		var f = foe(Vector2(35, 0) if blade else Vector2(70, 0))
		var made := []
		var power := 0.0
		for i in 6:
			pl().DebugAttack(Vector2.RIGHT)
			var n := 0
			for t in 45:
				await physics_frame
				for spark in get_nodes_in_group("hero_sparks"):
					n = 1
					power = spark.Damage
			made.append(n)
		ok("wisp_every_3rd_" + name, made == [0, 0, 1, 0, 0, 1] and near(power, 10.0 if blade else dmg() * 0.3), "%s %s" % [made, power])
		pl().GrantRelic("Frost Needle")
		var with_relic := []
		for i in 3: with_relic.append(1 if await wisp() else 0)
		ok("wisp_with_status_relic_" + name, with_relic == [0, 0, 1] and f.StatusManager.HasEffect(SLOW), str(with_relic))
		# A wisp whose foe is gone fades
		for i in 3:
			pl().DebugAttack(Vector2.RIGHT)
			for t in 25:
				await physics_frame
				if get_nodes_in_group("hero_sparks").size() > 0: break
		f.queue_free()
		await ticks(20)
		ok("wisp_fades_" + name, get_nodes_in_group("hero_sparks").is_empty())
		# ... or turns to another foe
		f = foe(Vector2(35, 0) if blade else Vector2(70, 0))
		for i in 2: await wisp()
		var other = foe(Vector2(-150, 60))
		await wisp(false)
		f.queue_free()
		var before: float = other.Health
		await ticks(60)
		ok("wisp_turns_to_next_" + name, near(before - other.Health, 10.0 if blade else dmg() * 0.3), before - other.Health)
		await clear()
		if blade: continue
		# A long shot that lands far from the hero still sends one
		f = foe(Vector2(150, 0))
		for i in 2: await wisp()
		pl().DebugAttack(Vector2.RIGHT)
		await ticks(4)
		pl().global_position += Vector2(-330, 0)
		var far_wisp := false
		for i in 60:
			await physics_frame
			far_wisp = far_wisp or get_nodes_in_group("hero_sparks").size() > 0
		ok("wisp_reaches_far_foe", far_wisp and f.global_position.distance_to(pl().global_position) > 420.0, f.global_position.distance_to(pl().global_position))
		await clear()
	ok("mummer_both_weapons", seen.size() == 2, str(seen))

# One attack; true if a wisp flew. Waits for the shot to be over, or only until the wisp appears
func wisp(wait_all := true) -> bool:
	var flew := false
	pl().DebugAttack(Vector2.RIGHT)
	for t in 45:
		await physics_frame
		flew = flew or get_nodes_in_group("hero_sparks").size() > 0
		if flew and not wait_all: break
	return flew

func storm() -> void:
	await start(STORM)
	var f = foe(Vector2(70, 0))
	var g = await extras(f, 3)
	ok("spark_on_lone_foe", only_on(g, 1, dmg() * 0.25), str(g))
	var second = foe(Vector2(70, 90))
	g = await extras(f, 3)
	ok("arc_to_second_foe", only_on(g, 1, 0.0) and near(lost(second), 3 * dmg() * 0.5), "%s %s" % [g, lost(second)])
	ok("arc_in_own_colour", await bursts_on(second) == 1)
	second.DebugSetHealth(0.5)
	g = await extras(f, 1)
	ok("arc_that_kills_is_no_spark", not is_instance_valid(second) or second.Health <= 0.0, "the arc must kill")
	ok("arc_or_spark_not_both", only_on(g, 1, 0.0), str(g))

func tithe() -> void:
	await start(TITHE)
	var coins: int = pl().DebugSnapshot()["coins"]
	var f = foe(Vector2(35, 0))
	var shape: Vector2 = f.get_node("Sprite2D").scale
	var g = await extras(f, 10, 60)
	ok("toll_lone_foe", only_on(g, 5, 18.0), str(g))
	ok("foe_keeps_its_shape", f.get_node("Sprite2D").scale.is_equal_approx(shape), "%s %s" % [shape, f.get_node("Sprite2D").scale])
	ok("toll_costs_nothing", pl().DebugSnapshot()["coins"] == coins)
	var a = foe(Vector2(-90, 0))
	var b = foe(Vector2(0, 120))
	g = await extras(f, 5, 60)
	ok("toll_spreads", near(g[4], 6.0) and near(lost(a), 6.0) and near(lost(b), 6.0), "%s %s %s" % [g, lost(a), lost(b)])

func sundered() -> void:
	await start(SUNDERED)
	ok("soul_element", pl().DebugSnapshot()["element"] == "spirit")
	var f = foe(Vector2(120, 0))
	var g = await extras(f, 4)
	ok("soul_only_marks", only_on(g, 9, 0.0) and f.StatusManager.PowerCount == 3, "%s %d" % [g, f.StatusManager.PowerCount])
	# A returning tear hits twice and counts once
	pl().DebugGrantBehaviour("boomerang")
	var twice = foe(Vector2(70, 0))
	await attack(twice, 120)
	ok("returning_shot_counts_once", near(lost(twice), 2 * dmg()) and twice.StatusManager.PowerCount == 1, "%s %d" % [lost(twice), twice.StatusManager.PowerCount])
	pl().DebugRemoveBehaviour("boomerang")
	twice.queue_free()
	# A soul tear that lands after the change of form is still a soul tear
	f.StatusManager.ClearPowerCount()
	f.global_position = pl().global_position + Vector2(150, 0)
	pl().DebugAttack(Vector2.RIGHT)
	await ticks(1)
	Input.action_press("dash"); await ticks(2); Input.action_release("dash")
	var changed: bool = pl().DebugSnapshot()["form_body"]
	await ticks(80)
	ok("late_tear_only_marks", changed and f.StatusManager.PowerCount == 1, "%s %d" % [changed, f.StatusManager.PowerCount])
	ok("body_element", pl().DebugSnapshot()["element"] == "shadow")
	f.global_position = pl().global_position + Vector2(35, 0)
	g = await extras(f, 5)
	ok("body_spends_marks", near(g[0], 0.0) and near(g[1], 12.0) and near(g[2], 0.0) and near(g[3], 0.0) and near(g[4], 12.0), str(g))

func bosses() -> void:
	await start(VOW)
	var boss = load("res://scenes/bosses/BossEnemy.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = pl().global_position + Vector2(35, -45)
	var f = foe(Vector2(35, 0))
	await ticks(2)
	for i in 4: await attack(f, 14)
	ok("boss_not_chilled", near(lost(f), 4 * dmg() + 13.0) and f.global_position.distance_to(boss.global_position) < 60.0 and not boss.StatusManager.HasEffect(SLOW))
	boss.queue_free()
	await ticks(5)
	# A coin that arrives while the boss can't be hurt waits for it
	await start(TITHE)
	f = foe(Vector2(35, 0))
	for i in 4: await attack(f)
	boss = load("res://scenes/bosses/BossEnemy.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = pl().global_position + Vector2(-160, 0)
	await ticks(2)
	var full: float = boss.Health
	await attack(f, 70)
	var waited: bool = boss.IsInvulnerable and boss.Health == full and get_nodes_in_group("hero_sparks").size() == 1
	boss.DebugEndIntro()
	await ticks(60)
	ok("coin_waits_for_boss", waited and boss.Health < full and get_nodes_in_group("hero_sparks").is_empty(), "%s %s" % [waited, full - boss.Health])
	boss.queue_free()
	await ticks(5)

# A relic that adds a status never switches a power off: [hero, foe distance, every, damage, share of the hero's damage]
func status_relics() -> void:
	var bad := []
	for c in [[WANDERER, 70, 4, 0.0, 0.25], [BLADESMITH, 35, 3, 12.0, 0.0], [VOW, 35, 4, 13.0, 0.0], [STORM, 70, 1, 0.0, 0.25], [TITHE, 35, 5, 18.0, 0.0], [SUNDERED, 35, 3, 12.0, 0.0]]:
		await start(c[0])
		if c[0] == SUNDERED: await dash()   # the body spends the marks
		pl().GrantRelic("Frost Needle")
		var f = foe(Vector2(c[1], 0))
		var g = await extras(f, c[2] * 2, 60)
		if not only_on(g, c[2], c[3] + dmg() * c[4]) or not f.StatusManager.HasEffect(SLOW): bad.append("%d: %s" % [c[0], g])
	ok("powers_with_status_relic", bad.is_empty(), str(bad))

# An on-hit relic reacts to the hero's hits and never to a power's damage
func no_chains() -> void:
	await start(VOW)
	pl().GrantRelic("Stormglass Vial")
	var f = foe(Vector2(35, 0))
	var second = foe(Vector2(35, -120))
	for i in 4: await attack(f)
	ok("power_sets_off_no_relic", near(lost(f), 4 * dmg() + 13.0) and near(lost(second), 4 * dmg() * 0.5), "%s %s" % [lost(f), lost(second)])

# Length, loudness and pitch of every hero sound, against each other and against the sounds that mean something
func sounds() -> void:
	var audio = root.get_node("AudioManager")
	var stats := {}
	var hero := []
	for e in ELEMENTS:
		hero.append(e + "Attack"); hero.append(e + "Dash")
	var guarded := []
	for n in audio.DebugSoundNames():
		if n.begins_with("Warn") or n in ["GoldCue", "AimLock", "Parry", "Coin", "Pickup", "RoomClear"]: guarded.append(n)
	for n in hero + guarded + ["Shoot"]: stats[n] = audio.DebugSoundStats(n)
	var bad := []
	for n in hero:
		var s = stats[n]
		print("SOUND %s length=%.3f loud=%.1f pitch=%.0f centre=%.0f tone=%.2f high=%.2f rise=%.2f" % [n, s.length, s.loudness, s.pitch, s.centre, s.tone, s.high_tone, s.rise])
		if s.length > (0.121 if n.ends_with("Attack") else 0.161): bad.append(n + " long")
		if s.loudness > stats["Shoot"].loudness - 2.5 + 0.5: bad.append(n + " loud")
		if s.rise > 1.15: bad.append(n + " rises")
		if s.high_tone > 0.6: bad.append(n + " rings high")
	ok("sound_limits", bad.is_empty(), str(bad))
	var close := []
	for i in hero.size():
		for other in hero.slice(i + 1) + guarded:
			if other.trim_suffix("Dash").trim_suffix("Attack") == hero[i].trim_suffix("Dash").trim_suffix("Attack"): continue
			var a = stats[hero[i]]
			var b = stats[other]
			# A sound with a meaning may not be copied at any length or loudness, so those are compared by timbre
			var alike: bool = absf(a.tone - b.tone) < 0.2 and absf(log(a.rise / b.rise)) < 0.2 if other in guarded \
				else absf(a.length / b.length - 1.0) < 0.15 and absf(a.loudness - b.loudness) < 3.0
			if alike and absf(log(a.pitch / b.pitch)) < 0.12 and absf(log(a.centre / b.centre)) < 0.12:
				close.append(hero[i] + "=" + other)
	ok("sounds_differ", close.is_empty(), str(close))

# Every hero attacks and dashes with their own two sounds and nobody else's
func own_sounds() -> void:
	var audio = root.get_node("AudioManager")
	var wrong := []
	for hero in [WANDERER, BLADESMITH, PYRE, VOW, MUMMER, STORM, TITHE, SUNDERED]:
		await start(hero)
		for form in (2 if hero == SUNDERED else 1):   # its first dash turns the soul into the body
			var before := {}
			for e in ELEMENTS:
				for kind in ["Attack", "Dash"]: before[e + kind] = audio.DebugPlayed(e + kind)
			pl().DebugAttack(Vector2.RIGHT)
			await ticks(20)
			await dash()
			var heard := []
			for n in before:
				if audio.DebugPlayed(n) > before[n]: heard.append(n)
			var mine: String = ["Star", "Steel", "Flame", "Frost", "Foxfire", "Bolt", "Coin", "Spirit"][hero] if form == 0 else "Shadow"
			var into: String = mine   # the Sundered changes form as a dash begins: the dash belongs to the new form
			if hero == SUNDERED: into = "Shadow" if form == 0 else "Spirit"
			heard.sort()
			var expected := [mine + "Attack", into + "Dash"]
			expected.sort()
			if heard != expected: wrong.append("%d/%d: %s" % [hero, form, heard])
	ok("own_attack_and_dash_sounds", wrong.is_empty(), str(wrong))

# The pause menu shows the power, and Bleed next to a relic's status
func pause() -> void:
	await start(BLADESMITH)
	pl().GrantRelic("Frost Needle")
	var menu_node = current_scene.find_child("PauseMenu", true, false)
	menu_node.Open()
	var texts := []
	for l in menu_node.find_children("*", "Label", true, false): texts.append(l.text)
	menu_node.Close()
	ok("pause_shows_power", "Rupture" in texts and "Frost + Bleed" in texts, str(texts.filter(func(t): return t.contains("Frost") or t.contains("Bleed"))))

# The main menu names every hero's power on one line, and keeps a locked hero's secret
func power_line(hero: int) -> Label:
	gm.SelectedClass = hero
	change_scene_to_file("res://scenes/ui/MainMenu.tscn")
	await ticks(20)
	return current_scene.find_child("StatPowerLabel", true, false)

func menu() -> void:
	gm.EndRun(false)
	var label: Label = await power_line(MUMMER)
	ok("menu_hides_locked_power", label.text.contains("???") and not label.text.contains("Wisp"), label.text)
	gm.DebugUnlockAll()
	var names := ["Bright Star", "Rupture", "Burn", "Icebreak", "Wisp", "Grounding", "Toll", "Reckoning"]
	var bad := []
	for hero in names.size():
		label = await power_line(hero)
		if not label.text.contains(names[hero]) or label.get_line_count() != 1: bad.append(label.text)
	ok("menu_names_every_power", bad.is_empty(), str(bad))
