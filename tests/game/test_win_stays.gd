extends SceneTree

# The boss of floor 3 fell and the hero lives: the run is won, however it ends. Portal, death on floor 4, restart, Continue, a new run from the
# menu, the program killed right after the blow: each time one win, one mark, one line in the Chronicle, once the run is over. A hero who falls
# with the boss hasn't won, a station counts nothing, an old save counts by its bosses. The first win with a hero who has a Path says so.

const SAVE := "user://veilbound_run_guest.json"
const PORTAL := Vector2(750, 325)
const TRAPDOOR := Vector2(530, 325)

var gm: Node
var results: Array[String] = []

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

func ticks(n: int) -> void: for i in n: await physics_frame
func hero() -> Node:
	for n in get_nodes_in_group("player"): if not n.is_queued_for_deletion(): return n
	return null
func rooms() -> Node:
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss() -> Node:
	for e in get_nodes_in_group("enemies"):
		if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func over() -> Node: return current_scene.find_child("GameOverScreen", true, false)
func words(part: String) -> String:
	var n := over().find_child(part, true, false)
	return n.text if n != null else ""
func stored() -> Array: return gm.DebugRunHistory()

func ready_run() -> void:
	for i in 400:
		await physics_frame
		if i > 60 and not paused and rooms() != null and hero() != null: return

func start(hero_class: int, seed_code := "31337") -> void:
	paused = false
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(seed_code)
	gm.StartNewRun()
	await ready_run()

## Floor 3 with its boss waiting.
func to_the_boss() -> void:
	while gm.CurrentFloor < 3:
		gm.NextFloor()
		await ticks(40)
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	hero().global_position = Vector2(200, 200)
	await ticks(5)

func win_floor_3(hero_class: int) -> void:
	await start(hero_class)
	hero().DebugInvincible = true
	await to_the_boss()
	boss().DebugKill()
	await ticks(3)

func step_on(at: Vector2) -> void:
	await ticks(330)
	hero().global_position = Vector2(200, 200)
	await ticks(20)
	hero().global_position = at
	await ticks(70)

func fall() -> void:
	hero().DebugInvincible = false
	for i in 6:
		if gm.IsRunActive and hero().DebugSnapshot()["hp"] > 0:
			hero().DebugSetHealth(1)
			hero().TakeDamage(9)
			await ticks(80)
	await ticks(10)

## Wins, marks and lines: before and after the end of a run.
func tally(id: String) -> Array:
	return [gm.DebugCounter("wins"), gm.DebugCounter("wins_" + id), gm.DebugCounter("runs"), stored().size()]
func one_more(before: Array, id: String) -> bool:
	return tally(id) == before.map(func(n: int) -> int: return n + 1) and gm.DebugHasMark(id + ":Normal") and stored()[-1].Victory == "1"

func run() -> void:
	await ticks(20)
	await home()
	await fell()
	await restarted()
	await left_in_the_menu()
	await killed()
	await together()
	await old_save()
	await station()
	finish()

func home() -> void:
	var before := tally("wanderer")
	await win_floor_3(0)
	ok("won_at_the_blow", gm.DebugRunWon() and gm.IsRunActive)
	ok("counted_only_at_the_end", tally("wanderer") == before, tally("wanderer"))
	await ticks(330)
	var signs := []
	for n in rooms().CurrentRoom.find_children("*", "Label", true, false): signs.append(n.text)
	ok("the_signs_say_it", "\n".join(signs).contains("GO HOME") and "\n".join(signs).contains("your win stays"), signs)
	await step_on(PORTAL)
	ok("home_counts_once", not gm.IsRunActive and one_more(before, "wanderer") and stored()[-1].KilledBy == "", tally("wanderer"))
	ok("home_looks_like_a_win", words("TitleLabel").contains("CONQUERED"), words("TitleLabel"))
	ok("the_path_is_told", gm.DebugPathOpened() == "hanging_stars" and words("PathNews").contains("Hanging Stars") and words("PathNews").contains("Reliquary"), words("PathNews"))
	await ticks(60)
	var frame: Control = over().get_node("%PanelContainer")
	ok("and_fits", frame.size.y <= 716.0, frame.size)

func fell() -> void:
	var before := tally("bladesmith")
	var deaths: int = gm.DebugCounter("deaths")
	await win_floor_3(1)
	await step_on(TRAPDOOR)
	await ticks(40)
	ok("deeper", gm.CurrentFloor == 4 and gm.IsRunActive and gm.DebugRunWon(), gm.CurrentFloor)
	# Quit and come back: still won, still not counted
	gm.ReturnToMenu()
	await ticks(100)
	gm.ContinueSavedRun()
	await ready_run()
	ok("continue_keeps_it", gm.DebugRunWon() and tally("bladesmith") == before, tally("bladesmith"))
	await fall()
	var r: Dictionary = stored()[-1]
	ok("a_later_death_is_a_win", not gm.IsRunActive and one_more(before, "bladesmith") and r.Floor == "4" and r.GivenUp == "0", tally("bladesmith"))
	ok("and_a_death", gm.DebugCounter("deaths") == deaths + 1 and r.KilledBy != "", r.KilledBy)
	ok("the_chronicle_says_who", gm.DebugLastResult() == "Won, fell on floor 4, " + r.KilledBy, gm.DebugLastResult())
	ok("it_looks_like_a_death", words("TitleLabel").contains("SUCCUMBED") and words("SubtitleLabel").contains("Won, fell on floor 4") and not words("SubtitleLabel").contains("victorious"), words("SubtitleLabel"))
	ok("offers_hard", over().find_child("HarderButton", true, false).visible)
	ok("anvil", gm.DebugPathOpened() == "anvil", gm.DebugPathOpened())
	var score := int(words("ScoreBannerLabel").replace(",", "").to_int())
	# The same numbers as in tests/cloud/api_test.mjs: the server has to give the same score
	ok("the_score_the_server_gives", gm.DebugRunScore(5, 30, 150, 12, 1, true) == 20453 and gm.DebugRunScore(5, 30, 150, 12, 1, false) == 17753, gm.DebugRunScore(5, 30, 150, 12, 1, true))
	ok("the_score_has_the_win", score >= 4 * 500 + 2000, words("ScoreBannerLabel"))
	await ticks(60)
	var frame: Control = over().get_node("%PanelContainer")
	ok("fits_after_a_death_too", frame.size.y <= 716.0, frame.size)
	# The same hero again: the Path is no news
	await win_floor_3(1)
	gm.EndRun(true)
	await ticks(5)
	ok("no_news_the_second_time", gm.DebugPathOpened() == "" and over().find_child("PathCard", true, false) == null)

func restarted() -> void:
	var before := tally("sundered")
	await win_floor_3(7)
	await ticks(200)
	gm.RestartRun()
	await ticks(10)
	var r: Dictionary = stored()[-1]
	ok("restart_shows_the_end_first", over().visible and paused and not gm.IsRunActive and words("SubtitleLabel").contains("Won, left on floor 3"), words("SubtitleLabel"))
	ok("restart_counts_once", one_more(before, "sundered") and r.GivenUp == "1" and r.KilledBy == "", tally("sundered"))
	before = tally("sundered")
	paused = false
	gm.EndRun(true)   # the portal's last step, a moment too late
	await ticks(5)
	ok("never_counted_twice", tally("sundered") == before, tally("sundered"))
	gm.RestartRun()
	await ready_run()
	ok("and_again_starts_anew", gm.IsRunActive and gm.CurrentFloor == 1 and not gm.DebugRunWon() and tally("sundered") == before)
	gm.EndRun(false)
	await ticks(5)

func left_in_the_menu() -> void:
	var before := tally("vow_keeper")
	var ash: int = gm.DebugAsh()
	await win_floor_3(3)
	await step_on(TRAPDOOR)
	await ticks(40)
	gm.ReturnToMenu()
	await ticks(100)
	ok("waiting_is_not_counted", tally("vow_keeper") == before)
	await start(0, "5")
	ok("a_new_run_counts_it", one_more(before, "vow_keeper") and stored()[-1].GivenUp == "1" and stored()[-1].Floor == "4", tally("vow_keeper"))
	ok("with_its_ash", gm.DebugAsh() >= ash + 4 * 2 + 3 + 10, "%d %d" % [ash, gm.DebugAsh()])
	ok("the_new_one_is_not_won", not gm.DebugRunWon() and gm.CurrentFloor == 1)
	before = tally("vow_keeper")
	await start(0, "6")
	ok("only_once", gm.DebugCounter("wins") == before[0])
	gm.EndRun(false)
	await ticks(5)

## The save of the blow, put back as if the program had been killed there, and the one of the door before it.
func killed() -> void:
	var before := tally("mummer")
	await start(4)
	hero().DebugInvincible = true
	await to_the_boss()
	gm.DebugFinishSaving()
	var at_the_door := FileAccess.get_file_as_string(SAVE)
	boss().DebugKill()
	gm.DebugFinishSaving()
	var at_the_blow := FileAccess.get_file_as_string(SAVE)
	ok("saved_at_the_blow", at_the_blow != at_the_door and at_the_blow.contains("\"RunWon\": true") and at_the_door.contains("\"RunWon\": false"))
	for step: Array in [[at_the_blow, true], [at_the_door, false]]:
		gm.ReturnToMenu()
		await ticks(100)
		gm.DebugFinishSaving()
		var f := FileAccess.open(SAVE, FileAccess.WRITE)
		f.store_string(step[0])
		f.close()
		gm.ContinueSavedRun()
		await ready_run()
		if boss() == null and not step[1]: rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
		await ticks(5)
		ok("killed_%s_the_blow" % ("after" if step[1] else "in"), gm.DebugRunWon() == step[1] and (boss() == null) == step[1] and tally("mummer") == before, "%s %s %s %s" % [gm.DebugRunWon(), boss(), tally("mummer"), before])
	hero().DebugInvincible = true
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	await ticks(5)
	boss().DebugKill()
	await ticks(3)
	gm.EndRun(false)
	await ticks(5)
	ok("beaten_twice_counts_once", one_more(before, "mummer"), tally("mummer"))

func together() -> void:
	var before := tally("pyre_acolyte")
	await start(2)
	await to_the_boss()
	hero().DebugInvincible = false
	for i in 100:
		hero().DebugSetHealth(1)
		hero().TakeDamage(9)
		if hero().DebugSnapshot()["hp"] <= 0: break
		await ticks(1)
	ok("fallen", hero().DebugSnapshot()["hp"] == 0, hero().DebugSnapshot()["hp"])
	boss().DebugKill()
	await ticks(2)
	gm.DebugSaveNow()
	var saved := FileAccess.get_file_as_string(SAVE).replace("\"BossesBeaten\": 1", "\"BossesBeaten\": 3")   # this run skipped two bosses
	var f := FileAccess.open(SAVE, FileAccess.WRITE)
	f.store_string(saved)
	f.close()
	ok("nor_in_the_save", saved.contains("\"RunWon\": false") and saved.contains("\"BossesBeaten\": 3") and not gm.DebugSavedRunIsWon(), saved.length())
	for i in 400:
		if not gm.IsRunActive: break
		await ticks(1)
	await ticks(5)
	ok("falling_together_is_no_win", not gm.IsRunActive and gm.DebugCounter("wins") == before[0] and stored()[-1].Victory == "0", tally("pyre_acolyte"))

func old_save() -> void:
	await start(0, "8")
	hero().DebugInvincible = true
	while gm.CurrentFloor < 4:
		gm.NextFloor()
		await ticks(40)
	gm.ReturnToMenu()
	await ticks(100)
	gm.DebugFinishSaving()
	var text := FileAccess.get_file_as_string(SAVE)
	var older := RegEx.create_from_string(",\\s*\"RunWon\": false").sub(text, "")
	older = RegEx.create_from_string("\"BossesBeaten\": -?\\d+").sub(older, "\"BossesBeaten\": -1")
	ok("an_old_save_made", older != text and not older.contains("RunWon") and JSON.parse_string(older) != null)
	var f := FileAccess.open(SAVE, FileAccess.WRITE)
	f.store_string(older)
	f.close()
	gm.ContinueSavedRun()
	await ready_run()
	ok("an_old_save_below_floor_3_is_won", gm.DebugRunWon() and gm.CurrentFloor == 4, "%s %d %s" % [gm.DebugRunWon(), gm.CurrentFloor, older.substr(older.find("BossesBeaten") - 5, 60)])
	gm.EndRun(false)
	await ticks(5)

func station() -> void:
	gm.ReturnToMenu()
	await ticks(100)
	gm.DebugSetDemoMode(true)
	paused = false
	gm.get_node("Showcase").Start(3)
	await ready_run()
	if boss() == null: rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)
	ok("a_station_with_the_last_boss", boss() != null and gm.CurrentFloor == 3, gm.CurrentFloor)
	if boss() == null: return
	var wins: int = gm.DebugCounter("wins")
	hero().DebugInvincible = true
	boss().DebugEndIntro()
	await ticks(5)
	boss().DebugKill()
	await ticks(10)
	ok("a_station_wins_nothing", not gm.DebugRunWon() and gm.DebugCounter("wins") == wins)
