extends SceneTree

# Music: the parts start together, have one length and no seam, no mixture is too loud, the mood follows the game, one part at a
# time goes over to the other piece, a death ends in silence and a new run brings the music back. Runs in real time.
const STRINGS := 0
const HARP := 1
const PULSE := 2
const DRUMS := 3
const STROKES := 4

var gm
var audio
var music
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
	audio = root.get_node("AudioManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func secs(s: float) -> void:
	var start := Time.get_ticks_msec()
	while Time.get_ticks_msec() - start < s * 1000.0: await process_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func start(hero: int, run_seed := "77") -> void:
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await secs(0.5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(5)
	pl().DebugInvincible = true

func bus(bus_name: String) -> float: return AudioServer.get_bus_volume_db(AudioServer.get_bus_index(bus_name))
func mood() -> String: return music.DebugMood()
func gains() -> Array: return Array(music.DebugGains())
func heard() -> Array:
	var on := []
	var g := gains()
	for p in 5: if g[p] > 0.02: on.append(p)
	return on

func kill(leave := 0) -> void:
	var all := get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion() and rm().CurrentRoom.is_ancestor_of(e))
	for i in range(all.size() - leave): all[i].TakeDamage(99999.0, false)

func run() -> void:
	await ticks(10)
	music = audio.get_node("MusicDirector")
	ok("silent_suites_calculate_nothing", not music.DebugReady())
	await drone()
	music.DebugMake()
	var t := Time.get_ticks_msec()
	while not music.DebugReady() and Time.get_ticks_msec() - t < 60000: await process_frame
	ok("loops_are_made", music.DebugReady(), "%d ms" % (Time.get_ticks_msec() - t))
	# Two halves, so the runner can do them side by side
	if OS.get_environment("MUSIC_PART") != "2":
		loops()
		await together()
		await deaths()
	if OS.get_environment("MUSIC_PART") != "1":
		await moods()
		mixing()
		await changing()
		await dice()
	finish()

func pcm(i: int) -> PackedInt32Array:
	var b: PackedByteArray = music.DebugLoop(i)
	var out := PackedInt32Array()
	out.resize(b.size() / 2)
	for k in out.size(): out[k] = b.decode_s16(k * 2)
	return out

func loops() -> void:
	var data := []
	for i in 14: data.append(pcm(i))
	var n: int = data[0].size()
	ok("parts_have_one_length", range(10).all(func(i): return data[i].size() == n) and absf(n / 2.0 / 22050.0 - 21.818) < 0.01, n)
	# The step over the seam is no bigger than the steps beside it
	var seams := []
	for i in 14:
		var d: PackedInt32Array = data[i]
		var m := d.size()
		var step := 2 if i < 10 else 1   # the places have one channel
		var usual := 0
		for k in range(m - 4000, m - step, step): usual = maxi(usual, absi(d[k + step] - d[k]))
		for k in range(0, 4000, step): usual = maxi(usual, absi(d[k + step] - d[k]))
		if absi(d[0] - d[m - step]) > usual: seams.append(i)
	ok("no_seam", seams.is_empty(), str(seams))
	# The loudest moment of the fullest mixture of every choice of pieces, at the gains of a boss fight and of a walk
	var worst := 0.0
	for choice in 32:
		for g in [[0.8, 0.0, 1.0, 1.0, 1.0], [1.0, 1.0, 0.0, 0.0, 0.0]]:
			if g[0] == 1.0 and choice > 3: continue
			for k in range(0, n, 5):
				var v := 0.0
				for p in 5: if g[p] > 0.0: v += g[p] * data[p + 5 * ((choice >> p) & 1)][k]
				worst = maxf(worst, absf(v))
	ok("no_mixture_clips", worst < 32767.0 * 0.95, "%.1f dB" % (20.0 * log(worst / 32767.0) / log(10.0)))
	over_the_music()

# Every warning against the loudest 50 ms of a boss fight's music, in the octave where it stands out most
func over_the_music() -> void:
	var over: Dictionary = music.DebugWarningsOverBossMusic()
	var weak := []
	for w in over: if over[w] < 6.0: weak.append("%s %.1f" % [w, over[w]])
	ok("every_warning_is_over_the_boss_music", over.size() > 15 and weak.is_empty(), "least %.1f dB of %d %s" % [over.values().min(), over.size(), weak])
	# And with a blow of the boss on top: no new one hides a warning more than the landing, which was there before
	var blows: Dictionary = music.DebugWarningsOverBlows(PackedStringArray(["BossImpact", "StoneSwing", "CinderBlast", "SilkSnap", "NeedleSting", "GreatBlade", "WallCrash", "WingBeat", "BurstFan", "BurstRing", "BurstSpiral"]))
	var hiding := []
	for b in blows: if blows[b] < 3.0: hiding.append(b)
	ok("every_warning_is_over_the_blows_too", blows.size() == 11 and hiding.is_empty(), str(blows))

# While Godot's sound thread mixes, it copies the volume of every sound. A replaced volume is deleted a frame later, even under that
# copy: the rare crash of December 2026. So a change waits for the end of the mixing, and music that stays as it is never waits.
# Without a window only the old drone plays, as in every bot program: there it happened
func drone() -> void:
	ok("buses_are_added_between_two_mixes", waits(audio.DebugBuses))
	await start(0)
	music.DebugHold(true)
	ok("a_steady_drone_never_waits", not waits(step, 3))
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	pl().TakeDamage(1)
	ok("a_sinking_drone_waits_for_the_sound_thread", waits(step) and mood() == "Falling", mood())
	music.DebugHold(false)
	gm.ReturnToMenu()
	await secs(1.2)
	var others := setters("res://scripts")
	ok("volumes_are_set_in_two_files_only", others.is_empty(), others) # a tween on a volume would bring the crash back

func mixing() -> void:
	music.DebugHold(true)
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	ok("a_change_waits_for_the_sound_thread", waits(step) and mood() == "Boss", mood())
	music.DebugStep(3.0)
	ok("steady_music_never_waits", not waits(step, 3))
	music.DebugHold(false)

func step() -> void: music.DebugStep(1.0 / 60.0)

# Does this wait while the sound thread mixes for 200 ms? With more tries: every time (a busy PC can be slow once)
func waits(what: Callable, tries := 1) -> bool:
	for i in tries:
		music.DebugMix(200)   # it is back as soon as the lock is held
		var t := Time.get_ticks_msec()
		what.call()
		var took := Time.get_ticks_msec() - t
		OS.delay_msec(maxi(0, 220 - took))   # or the next one would wait for this mixing
		if took < 150: return false
	return true

func setters(path: String) -> Array:
	var found := []
	for f in DirAccess.get_files_at(path):
		if not f.ends_with(".cs") or f in ["MusicDirector.cs", "AudioManager.cs"]: continue
		var code := FileAccess.get_file_as_string(path + "/" + f)
		if ["VolumeDb =", "VolumeDb +=", "VolumeDb -=", "VolumeLinear", "volume_db", "volume_linear", "AudioStreamPlayer2D", "AudioStreamPlayer3D"].any(func(s): return code.contains(s)): found.append(f)
	for d in DirAccess.get_directories_at(path): found.append_array(setters(path + "/" + d))
	return found

func in_step() -> bool:
	var at: PackedFloat32Array = music.DebugPositions()
	return Array(at).all(func(x): return x == at[0])

func together() -> void:
	await secs(0.3)
	ok("menu_music_plays", mood() == "Menu" and music.DebugPlaying() and heard() == [STRINGS, HARP], "%s %s" % [mood(), heard()])
	ok("parts_are_in_step", in_step() and music.DebugPositions()[0] > 0.0)

func moods() -> void:
	await start(0)
	await secs(0.8)
	ok("walk", mood() == "Walk" and heard() == [STRINGS, HARP], "%s %s" % [mood(), heard()])
	var places := Array(music.DebugPlaces())
	ok("one_place_is_heard", places.count(0.0) == 3, str(places))
	# A fight, at once
	rm().EnterRoom(rm().DebugFindRoom(1), "center")
	await secs(0.55)
	var foes: int = rm().CurrentRoom.EnemiesRemaining
	ok("fight", mood() == "Fight" and gains()[PULSE] == 1.0 and gains()[DRUMS] == 1.0, "%s %s" % [mood(), gains()])
	if foes >= 3:
		kill(1)
		await secs(0.2)
		ok("last_foe", mood() == "LastFoe" and gains()[DRUMS] < 1.0 and gains()[PULSE] == 1.0, "%s %s" % [mood(), gains()])
	else: ok("last_foe", mood() == "Fight", "only %d foes" % foes)
	kill()
	await secs(0.25)
	ok("drums_stop_with_the_last_kill", gains()[DRUMS] == 0.0 and gains()[PULSE] > 0.5, str(gains()))
	await secs(0.8)
	ok("calm_after_the_fight", mood() == "Walk" and gains()[HARP] > 0.5, mood())
	await secs(2.6)
	ok("only_strings_and_harp_are_left", heard() == [STRINGS, HARP], str(gains()))
	# The shop, and a quick step out again
	rm().EnterRoom(rm().DebugFindRoom(4), "center")
	await secs(1.0)
	ok("shop", mood() == "Shop", mood())
	# Out of a fight without a win (Omen of the Gate)
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await secs(0.6)
	ok("boss", mood() == "Boss" and heard().has(STROKES) and heard().has(DRUMS), "%s %s" % [mood(), gains()])
	ok("no_place_sound_under_a_boss", music.DebugPlaces()[0] < 0.6)
	rm().EnterRoom(rm().DebugFindRoom(3), "center")
	await secs(0.8)
	ok("leaving_a_fight_ends_its_music", mood() == "Walk", mood())
	# Pause dulls, and only the music
	paused = true
	await secs(0.5)
	var score := AudioServer.get_bus_index("Score")
	ok("pause_dulls", music.DebugDull() == 1.0 and AudioServer.is_bus_effect_enabled(score, 0) and absf(AudioServer.get_bus_effect(score, 0).cutoff_hz - 700.0) < 1.0)
	paused = false
	await secs(0.5)
	ok("dullness_ends", music.DebugDull() == 0.0 and not AudioServer.is_bus_effect_enabled(score, 0))
	audio.PlayFanfare(2)
	await secs(0.2)
	ok("fanfare_lowers_the_music", is_equal_approx(bus("Score"), -6.0) and bus("Bed") == 0.0, "%s %s" % [bus("Score"), bus("Bed")])
	await secs(1.8)
	ok("music_comes_back", bus("Score") == 0.0, bus("Score"))
	ok("still_in_step", in_step())

# Many rooms and long waits, with the clock moved by hand
func changing() -> void:
	music.DebugHold(true)
	music.DebugSeed(5)
	var events = rm()
	var walk: Vector2i = events.DebugFindRoom(3)
	events.EnterRoom(walk, "center")
	music.DebugStep(3.0)
	var both := []
	for p in 5: both.append({})
	# Time alone: one part after two rounds, never the same twice in a row
	var last := -1
	var wrong := []
	var changes := 0
	var rested := 0.0
	for i in 600:
		var before := Array(music.DebugPieces())
		var on := heard()
		music.DebugStep(1.0)
		var now := Array(music.DebugPieces())
		if not heard().has(HARP): rested += 1.0
		var diff := range(5).filter(func(p): return before[p] != now[p] and on.has(p) and heard().has(p))
		if diff.size() > 1: wrong.append("two at once")
		if diff.size() == 1:
			changes += 1
			if diff[0] == last: wrong.append("twice %d" % last)
			last = diff[0]
		for p in 5: if heard().has(p): both[p][now[p]] = true
	ok("time_changes_one_part", wrong.is_empty() and changes >= 7 and changes <= 14, "%d changes in 600 s %s" % [changes, wrong])
	ok("the_harp_rests", rested > 100.0 and rested < 170.0, rested)
	# 100 doors
	wrong = []
	changes = 0
	for i in 100:
		gm.CurrentFloor = 100 + i   # every room counts as new
		var cell: Vector2i = events.DebugFindRoom([3, 4, 1, 2][i % 4])
		var before := Array(music.DebugPieces())
		var on := heard()
		events.EnterRoom(cell, "center")
		await process_frame   # a hundred rooms freed in one frame would take the engine minutes
		music.DebugStep(0.05)
		var now := Array(music.DebugPieces())
		var diff := range(5).filter(func(p): return before[p] != now[p] and on.has(p) and gains()[p] > 0.02)
		if diff.size() > 1: wrong.append("two at once %s" % [diff])
		changes += diff.size()
		music.DebugStep(3.0)
		for p in 5: if heard().has(p): both[p][Array(music.DebugPieces())[p]] = true
	# The boss and a treasure room in turn: the strings, the only part of both, keep changing too
	var strings := 0
	for i in 40:
		gm.CurrentFloor = 300 + i
		var was: int = music.DebugPieces()[STRINGS]
		events.EnterRoom(events.DebugFindRoom([3, 2][i % 2]), "center")
		await process_frame
		for k in 20: music.DebugStep(1.0)
		if music.DebugPieces()[STRINGS] != was: strings += 1
	ok("strings_keep_changing", strings >= 5, strings)
	gm.CurrentFloor = 1
	ok("a_door_changes_at_most_one_part", wrong.is_empty() and changes >= 30, "%d %s" % [changes, wrong])
	ok("every_part_is_heard_in_both_pieces", both.all(func(b): return b.size() == 2), str(both))
	# Fades have no steps: at most what 0.15 s allow in a frame
	var most := 0.0
	events.EnterRoom(events.DebugFindRoom(3), "center")
	for i in 240:
		var before := gains()
		music.DebugStep(1.0 / 60.0)
		for p in 5: most = maxf(most, absf(gains()[p] - before[p]))
	ok("fades_have_no_steps", most > 0.0 and most <= 0.112, most)
	music.DebugHold(false)

func deaths() -> void:
	await start(0)
	await secs(0.5)
	var bells: int = audio.DebugPlayed("Defeat")
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	await secs(0.6)
	pl().TakeDamage(1)
	await secs(0.35)
	ok("it_sinks_dull", music.DebugDull() == 1.0, music.DebugDull())
	ok("music_sinks", mood() == "Falling" and audio.DebugPlayed("Defeat") == bells, mood())
	await secs(0.6)
	ok("bell_then_silence", mood() == "Silence" and not music.DebugPlaying() and audio.DebugPlayed("Defeat") == bells + 1, mood())
	await secs(1.5)
	ok("defeat_screen_begins_in_silence", mood() == "Silence", mood())
	await secs(3.0)
	ok("strings_return_alone", mood() == "After" and heard() == [STRINGS] and in_step(), "%s %s" % [mood(), heard()])
	paused = false
	gm.ReturnToMenu()
	await secs(1.2)
	ok("menu_after_a_death", mood() == "Menu" and heard() == [STRINGS, HARP], "%s %s" % [mood(), heard()])
	# A new run before the fall has ended
	await start(0)
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	pl().TakeDamage(1)
	await secs(0.2)
	bells = audio.DebugPlayed("Defeat")
	await start(1)
	await secs(0.8)
	ok("new_run_during_the_fall", mood() == "Walk" and heard().has(STRINGS) and audio.DebugPlayed("Defeat") == bells and in_step(), "%s %s %d" % [mood(), heard(), audio.DebugPlayed("Defeat") - bells])
	ok("and_from_bar_one", music.DebugPositions()[0] < 2.5, music.DebugPositions()[0])
	# The old hero dies while the restart fades out
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	gm.DebugSetNextSeed("77")
	gm.StartNewRun()
	pl().TakeDamage(1)
	pl().emit_signal("PlayerDied")
	await secs(1.8)
	ok("death_during_a_restart_leaves_the_new_run_alone", mood() == "Walk" and gm.IsRunActive, "%s %s" % [mood(), gm.IsRunActive])
	gm.EndRun(true)
	await secs(0.4)
	ok("victory", mood() == "Victory" and bus("Score") < -5.0, "%s %s" % [mood(), bus("Score")])
	paused = false
	gm.ReturnToMenu()
	await secs(1.0)
	ok("menu_after_a_victory", mood() == "Menu", mood())

func dice() -> void:
	await start(0)
	music.DebugHold(true)
	seed(99)
	var clean := randi()
	seed(99)
	music.DebugStep(1500.0)
	for i in 100: audio.DebugPlay("Heartbeat")
	ok("music_leaves_the_dice_alone", randi() == clean)
	music.DebugHold(false)
