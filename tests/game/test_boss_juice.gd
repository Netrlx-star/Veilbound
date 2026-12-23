extends SceneTree

# Impact effects and the comfort settings (boss update Phase 6), live against the Veil Sovereign:
# - Screen Shake, Screen Flashes and Boss Damage Numbers are saved, load back, have rows in the settings
#   window and are obeyed. The SFX volume survives a restart too (it used to load under another name).
# - With flashes off the gold flash before a parryable strike still shows, and hits don't draw over it.
# - Big moments freeze the game: parry 0.12 s, phase change 0.15 s; ordinary boss hits don't.
# - The full-screen pulse is faint, never red, at most two a second, and gone when flashes are off.
# - Every warning plays its family's sound; the aim lock ticks and turns the decal's edge white.

const OFF := 0
const REDUCED := 1
const FULL := 2

var gm
var sm
var audio
var boss
var center := Vector2.ZERO
var results := []
var done := false
var now_at := "start"

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	if done: return
	done = true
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
	sm = root.get_node("SettingsManager")
	audio = root.get_node("AudioManager")
	run()

func _process(_d):
	if not done and Time.get_ticks_msec() > 70000: ok("timeout_in_" + now_at, false); finish()
	return false

func secs(s): await create_timer(s, true, false, true).timeout   # real time

func until(cond: Callable, max_s: float) -> bool:
	var end = Time.get_ticks_msec() + int(max_s * 1000.0)
	while Time.get_ticks_msec() < end:
		if cond.call(): return true
		await physics_frame
	return cond.call()

func pl(): return get_first_node_in_group("player")
func rm():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null
func live(group): return get_nodes_in_group(group).filter(func(n): return is_instance_valid(n) and not n.is_queued_for_deletion())
func flash():
	var v = boss.get_node("Sprite2D").material.get_shader_parameter("flash")
	return v if v != null else 0.0
func numbers():
	var n = 0
	for c in current_scene.get_children():
		if c.get_script() != null and c.get_script().resource_path.ends_with("FloatingCombatText.cs") and c.visible and not c.is_queued_for_deletion(): n += 1
	return n

# How long the game stays frozen from now, in real ms
func freeze_ms():
	var from = Time.get_ticks_msec()
	while Engine.time_scale < 0.1 and Time.get_ticks_msec() - from < 1000: await process_frame
	return Time.get_ticks_msec() - from

func run():
	await secs(0.4)
	await settings()
	now_at = "setup"
	gm.SelectedClass = 1
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await secs(1.8)
	for e in live("enemies"): e.queue_free()
	center = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().DebugInvincible = true
	pl().global_position = center + Vector2(0, 200)
	boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = center
	boss.DebugHoldAttacks = true
	await secs(0.3)
	boss.DebugEndIntro()
	await secs(1.2)   # the entrance shake is over
	await shake()
	await flashes()
	await damage_numbers()
	await sounds()
	await moments()
	finish()

func settings():
	now_at = "settings"
	ok("defaults", sm.ScreenShake == 1.0 and sm.ScreenFlashes == FULL and sm.BossDamageNumbers and sm.HitEffects == 1)
	var menu = load("res://scenes/ui/SettingsMenu.tscn").instantiate()
	root.add_child(menu)
	await process_frame
	var slider = menu.find_child("ScreenShakeSlider", true, false)
	var flash_option = menu.find_child("ScreenFlashesOption", true, false)
	var number_option = menu.find_child("BossDamageNumbersOption", true, false)
	ok("rows_in_the_window", slider != null and flash_option != null and number_option != null)
	slider.value = 0.3
	flash_option.select(REDUCED); flash_option.item_selected.emit(REDUCED)
	number_option.select(0); number_option.item_selected.emit(0)
	ok("rows_set_them", absf(sm.ScreenShake - 0.3) < 0.01 and sm.ScreenFlashes == REDUCED and not sm.BossDamageNumbers)
	sm.SetBusVolume("SFX", 0.35)
	sm.SaveSettings()
	sm.SetScreenShake(1.0); sm.SetScreenFlashes(FULL); sm.SetBossDamageNumbers(true); sm.SetBusVolume("SFX", 0.8)
	sm.LoadSettings()   # as a restart does
	ok("saved_and_loaded", absf(sm.ScreenShake - 0.3) < 0.01 and sm.ScreenFlashes == REDUCED and not sm.BossDamageNumbers, "%s %s %s" % [sm.ScreenShake, sm.ScreenFlashes, sm.BossDamageNumbers])
	ok("sfx_volume_survives_a_restart", absf(sm.GetBusVolume("SFX") - 0.35) < 0.02, str(sm.GetBusVolume("SFX")))
	sm.SetScreenShake(1.0); sm.SetScreenFlashes(FULL); sm.SetBossDamageNumbers(true)
	# "Hit Effects", and one press for a calm picture
	var pieces = menu.find_child("HitEffectsOption", true, false)
	var calm = menu.find_child("CalmPictureButton", true, false)
	ok("comfort_rows_in_the_window", pieces != null and calm != null and calm.get_parent().get_index() < slider.get_parent().get_index())
	pieces.select(0); pieces.item_selected.emit(0)
	ok("hit_effects_row_sets_it", sm.HitEffects == 0)
	pieces.select(1); pieces.item_selected.emit(1)
	slider.value = 1.0
	calm.pressed.emit()
	ok("calm_picture_sets_three", absf(sm.ScreenShake - 0.3) < 0.01 and sm.ScreenFlashes == REDUCED and sm.HitEffects == 0 and sm.BossDamageNumbers)
	ok("and_the_rows_show_it", absf(slider.value - 0.3) < 0.01 and flash_option.selected == REDUCED and pieces.selected == 0)
	sm.SaveSettings()
	sm.SetHitEffects(1)
	sm.LoadSettings()
	ok("hit_effects_survive_a_restart", sm.HitEffects == 0)
	sm.SetScreenShake(1.0); sm.SetScreenFlashes(FULL); sm.SetHitEffects(1)
	menu.queue_free()
	ok("every_sound_is_its_own", audio.DebugSoundProblems() == "", audio.DebugSoundProblems())

func shake_peak():
	var cam = root.get_camera_2d()
	cam.AddTrauma(1.0)
	var peak = 0.0
	for i in 20:
		await process_frame
		peak = maxf(peak, maxf(cam.offset.length(), absf(cam.rotation) * 100.0))
	await secs(0.7)
	return peak

func shake():
	now_at = "shake"
	var full = await shake_peak()
	sm.SetScreenShake(0.25)
	var quarter = await shake_peak()
	sm.SetScreenShake(0.0)
	var none = await shake_peak()
	sm.SetScreenShake(1.0)
	ok("shake_follows_the_slider", full > 6.0 and quarter > 0.0 and quarter < 5.1, "%.1f %.1f" % [full, quarter])
	ok("shake_can_be_off", none == 0.0, str(none))

func flashes():
	now_at = "flashes"
	var peaks = []
	for mode in [FULL, REDUCED, OFF]:
		sm.SetScreenFlashes(mode)
		boss.TakeDamage(1.0, true)
		peaks.append(flash())
		boss.TakeDamage(1.0, true)   # another one in the same step
		ok("second_hit_keeps_the_flash_%d" % mode, absf(flash() - peaks[-1]) < 0.01, flash())
		ok("ordinary_hits_never_freeze_%d" % mode, Engine.time_scale > 0.99)
		await secs(0.45)   # longer than the pause between two full flashes
	ok("hit_flash_follows_the_setting", peaks[0] > 0.7 and peaks[1] > 0.1 and peaks[1] < 0.4 and peaks[2] < 0.01, str(peaks))
	# Flashes off: the parry cue is information, so it stays, and a hit doesn't hide it
	boss.DebugForceAttack("sweep")
	var cue = await until(func(): return flash() > 0.6, 1.5)
	var color = boss.get_node("Sprite2D").material.get_shader_parameter("flash_color")
	ok("parry_cue_stays_with_flashes_off", cue and color.r > 0.9 and color.b < 0.5, str(color))
	sm.SetScreenFlashes(REDUCED)
	var before = flash()
	boss.TakeDamage(1.0, true)
	ok("hits_do_not_cover_the_cue", flash() == before, "%.2f -> %.2f" % [before, flash()])
	sm.SetScreenFlashes(FULL)
	await until(func(): return boss.DebugRunner() == "", 3.0)

func damage_numbers():
	now_at = "numbers"
	await until(func(): return numbers() == 0, 2.0)
	boss.TakeDamage(1.0, true)
	var on = numbers()
	await until(func(): return numbers() == 0, 2.0)
	sm.SetBossDamageNumbers(false)
	boss.TakeDamage(1.0, true)
	var hp = boss.CurrentHealth
	for i in 3: boss.StatusManager.ApplyEffect(4, 2.0, 1.0)   # bleed: the third stack ruptures
	var ruptured = hp - boss.CurrentHealth
	boss.StatusManager.ApplyEffect(1, 1.2, 1.0)   # poison ticks
	hp = boss.CurrentHealth
	var seen = numbers()
	for i in 70:
		await physics_frame
		seen = maxi(seen, numbers())
	var ticked = hp - boss.CurrentHealth
	var other = load("res://scenes/enemies/ShooterEnemy.tscn").instantiate()
	rm().CurrentRoom.add_child(other)
	other.global_position = center + Vector2(-300, -150)
	await physics_frame
	other.TakeDamage(0.5, true)
	ok("boss_numbers_optional", on == 1 and seen == 0 and ruptured > 0.0 and ticked > 0.0, "%d on, %d off, rupture %.1f, poison %.1f" % [on, seen, ruptured, ticked])
	ok("other_enemies_keep_theirs", numbers() == 1, str(numbers()))
	# An ordinary enemy's white hit flash (never red) follows the flash setting too
	var reds = []
	for mode in [FULL, OFF]:
		sm.SetScreenFlashes(mode)
		await secs(0.4)
		other.TakeDamage(0.01, false)
		var least = 1.0
		var most = 1.0
		var end = Time.get_ticks_msec() + 400
		while Time.get_ticks_msec() < end:
			await process_frame
			least = minf(least, other.get_node("Sprite2D").modulate.g)
			most = maxf(most, other.get_node("Sprite2D").modulate.g)
		reds.append([least, most])
	sm.SetScreenFlashes(FULL)
	ok("enemy_flash_follows_the_setting", reds[0][0] > 0.98 and reds[0][1] > 1.5 and reds[1][0] > 0.98 and reds[1][1] < 1.02, str(reds))
	other.queue_free()
	sm.SetBossDamageNumbers(true)
	await secs(0.2)

func sounds():
	now_at = "sounds"
	for pair in [["sweep", "WarnBlade"], ["rings", "WarnRing"], ["judgement_lances", "WarnSky"], ["charge", "WarnCharge"]]:
		var played = audio.DebugPlayed(pair[1])
		boss.DebugForceAttack(pair[0])
		ok("warning_sound_" + pair[0], audio.DebugPlayed(pair[1]) == played + 1)
	var ticks = audio.DebugPlayed("AimLock")
	var line = live("boss_telegraphs").filter(func(d): return d.Kind == 1)[0]
	ok("aim_not_locked_yet", not line.Locked)
	await until(func(): return line.Locked, 1.0)
	var aim = line.Direction
	pl().global_position = center + Vector2(-200, -100)
	await physics_frame
	await physics_frame
	ok("lock_shows_and_ticks", line.Locked and line.Direction == aim and audio.DebugPlayed("AimLock") == ticks + 1)
	await until(func(): return boss.DebugRunner() == "", 4.0)

func moments():
	now_at = "parry"
	boss.global_position = center
	pl().global_position = center + Vector2(0, 200)
	var dings = audio.DebugPlayed("GoldCue")
	boss.DebugForceAttack("sweep")
	await until(func(): return audio.DebugPlayed("GoldCue") == dings + 1, 1.5)
	boss.OnMeleeHit(Vector2.RIGHT)
	var parry = await freeze_ms()
	ok("parry_freezes", boss.IsReeling and parry >= 90 and parry < 260, "%d ms" % parry)
	await secs(1.3)

	now_at = "phase"
	boss.TakeDamage(99999.0, false)
	await until(func(): return boss.InTransition, 0.5)
	var pulse = live("screen_flash")
	var tone = pulse[0].get_node("Rect").color if pulse.size() == 1 else Color.RED
	ok("phase_pulse_faint_and_pale", tone.a <= 0.181 and tone.r <= tone.g and tone.g <= tone.b, str(tone))
	ok("phase_wave_and_sound", live("boss_waves").size() == 1 and audio.DebugPlayed("PhaseShift") == 1)
	var phase = await freeze_ms()
	ok("phase_change_freezes", phase >= 110 and phase < 300, "%d ms" % phase)
	ok("untouchable_shows_a_ring", boss.get_node("BossStateRing").visible)
	await until(func(): return not boss.InTransition, 3.0)
	await physics_frame
	await physics_frame
	ok("ring_gone_afterwards", not boss.get_node("BossStateRing").visible)
	ok("pulse_is_gone", live("screen_flash").is_empty())

	now_at = "off"
	sm.SetScreenFlashes(OFF)
	boss.TakeDamage(99999.0, false)
	await until(func(): return boss.InTransition, 0.5)
	ok("no_pulse_with_flashes_off", live("screen_flash").is_empty() and live("boss_waves").size() == 1)
	sm.SetScreenFlashes(FULL)
	await until(func(): return not boss.InTransition, 3.0)

	now_at = "break_and_kill"
	boss.DebugResetBreak()
	boss.DebugAddBreak(100.0)
	ok("break_pulse_and_sound", live("screen_flash").size() == 1 and audio.DebugPlayed("VeilBreak") == 1)
	await secs(0.15)
	boss.DebugKill()
	ok("at_most_two_pulses_a_second", live("screen_flash").size() == 1, str(live("screen_flash").size()))
	var kill = await freeze_ms()
	ok("kill_freezes_then_slows", kill >= 150 and kill < 400 and Engine.time_scale > 0.3 and Engine.time_scale < 0.4 and audio.DebugPlayed("BossDeath") == 0, "%d ms, then %.2f" % [kill, Engine.time_scale])
	await secs(4.0)   # it bursts 2.5 s after the blow, the waves last until 3.4 s
	ok("time_restored", is_equal_approx(Engine.time_scale, 1.0) and audio.DebugPlayed("BossDeath") == 1 and live("boss_waves").is_empty() and live("screen_flash").is_empty())
