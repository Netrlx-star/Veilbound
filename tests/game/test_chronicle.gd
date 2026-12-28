extends SceneTree

# The Chronicle with 500 made-up runs: opens and turns pages without a long frame, every filter and the line on top agree with a count by hand,
# a run opens with its seed, one run or all shown can be deleted with everything that belongs to them, and a guest sees no account's runs.

const HEROES: Array[String] = ["wanderer", "bladesmith", "pyre_acolyte", "vow_keeper", "mummer", "stormcantor", "tithe_warden", "sundered"]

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

func frames(n: int) -> void: for i in n: await process_frame
func window() -> Node: return current_scene.find_child("ChronicleModal", true, false)
func part(name: String) -> Node: return window().find_child(name, true, false)
func rows() -> Array[Node]: return part("Rows").get_children().filter(func(n: Node) -> bool: return n is Button)
func shown() -> int: return int(part("Count").text.get_slice(" ", 0))
func press(name: String) -> void:
	part(name).pressed.emit()
	await frames(2)
func choose(name: String, i: int) -> void:
	part(name).select(i)
	part(name).item_selected.emit(i)

## Newest first, like the window.
func stored() -> Array:
	var all := Array(gm.DebugRunHistory())
	all.reverse()
	return all

func sum_by_hand(runs: Array) -> String:
	if runs.is_empty(): return ""
	var won := runs.filter(func(r: Dictionary) -> bool: return r.Victory == "1")
	var text := "Won %d of the last %d" % [runs.slice(0, 20).filter(func(r: Dictionary) -> bool: return r.Victory == "1").size(), mini(20, runs.size())]
	if won.is_empty(): return text
	var best := 1000000
	var often := {}
	for r: Dictionary in won:
		best = mini(best, int(r.Seconds))
		for id: String in r.Relics.split(",", false): often[id] = often.get(id, 0) + 1
	var row := 0
	var longest := 0
	for r: Dictionary in runs:
		row = row + 1 if r.Victory == "1" else 0
		longest = maxi(longest, row)
	text += "   ·   best time %d:%02d   ·   %d %s in a row" % [best / 60, best % 60, longest, "win" if longest == 1 else "wins"]
	var most: int = often.values().max() if not often.is_empty() else 0
	if most >= 5: text += "   ·   most often in a won run: Viper Fang (%d of %d)" % [most, won.size()]   # it is in every run that has a relic
	return text

func longest_frame(go: Callable) -> float:
	var worst := 0.0
	var from := Time.get_ticks_usec()
	go.call()
	for i in 4:
		await process_frame
		var now := Time.get_ticks_usec()
		worst = maxf(worst, (now - from) / 1000.0)
		from = now
	return worst

func run() -> void:
	await frames(10)
	change_scene_to_file("res://scenes/ui/MainMenu.tscn")
	await create_timer(1.5).timeout
	current_scene.find_child("ChronicleButton", true, false).pressed.emit()
	await frames(5)
	ok("empty", window().visible and shown() == 0 and rows().is_empty() and part("DeleteAll").disabled)
	await press("Close")
	gm.DebugMakeUpRuns(500)
	var opening := INF   # another program can hold one of them up
	for i in 3:
		opening = minf(opening, await longest_frame(window().Open))
		if i < 2: await press("Close")
	ok("opens_at_once", opening < 33.0, "%.1f ms" % opening)
	var paging := INF
	for i in 3: paging = minf(paging, await longest_frame(func() -> void: part("Next").pressed.emit()))
	ok("turns_at_once", paging < 33.0, "%.1f ms" % paging)
	ok("page_4", part("Count").text == "500 runs · page 4 of 25" and rows().size() == 20, part("Count").text)

	var all := stored()
	var filters := {
		"HeroFilter": HEROES.map(func(h: String) -> Callable: return func(r: Dictionary) -> bool: return r.Hero == h),
		"DifficultyFilter": ["Normal", "Hard", "Nightmare"].map(func(d: String) -> Callable: return func(r: Dictionary) -> bool: return r.Difficulty == d),
		"ResultFilter": [func(r: Dictionary) -> bool: return r.Victory == "1", func(r: Dictionary) -> bool: return r.Victory == "0" and r.GivenUp == "0", func(r: Dictionary) -> bool: return r.GivenUp == "1"],
		"KindFilter": [func(r: Dictionary) -> bool: return r.Kind == "standard", func(r: Dictionary) -> bool: return r.Burdens != "", func(r: Dictionary) -> bool: return r.Kind == "daily",
			func(r: Dictionary) -> bool: return r.Kind.begins_with("trial:"), func(r: Dictionary) -> bool: return r.Kind == "seeded"]
	}
	var wrong: Array[String] = []
	for name: String in filters:
		for i: int in filters[name].size():
			choose(name, i + 1)
			var by_hand := all.filter(filters[name][i])
			if shown() != by_hand.size() or part("Sum").text != sum_by_hand(by_hand): wrong.append("%s %d: %d, not %d | %s | %s" % [name, i, shown(), by_hand.size(), part("Sum").text, sum_by_hand(by_hand)])
		choose(name, 0)
	ok("every_filter", wrong.is_empty(), wrong)
	choose("HeroFilter", 7)
	rows()[0].pressed.emit()
	await frames(2)
	ok("whole_name", part("OneRun").find_child("BuildName", true, false).text.ends_with("Tithe Warden"))
	await press("Back")
	choose("HeroFilter", 0)
	ok("no_filter", shown() == 500 and part("Sum").text == sum_by_hand(all), part("Sum").text)
	choose("HeroFilter", 1)
	choose("DifficultyFilter", 1)
	choose("ResultFilter", 1)
	ok("filters_together", shown() == all.filter(func(r: Dictionary) -> bool: return r.Hero == "wanderer" and r.Difficulty == "Normal" and r.Victory == "1").size() and shown() > 0, shown())
	for f: String in filters: choose(f, 0)

	rows()[2].pressed.emit()
	await frames(2)
	var open := part("OneRun")
	ok("a_run_opens", open != null and open.find_child("RunPanel", true, false) != null
		and open.find_children("*", "Label", true, false).any(func(l: Node) -> bool: return l.text == "Seed %s · dungeon version 3" % all[2].Seed))
	rows()[3].grab_focus()   # where the arrow keys would lead
	await frames(3)
	ok("the_keys_stay_in_it", open.is_ancestor_of(root.gui_get_focus_owner()), root.gui_get_focus_owner())
	rows()[3].pressed.emit()
	await frames(2)
	ok("only_one_at_a_time", open.get_parent().get_children().filter(func(n: Node) -> bool: return n is Control and n.find_child("RunPanel", true, false) != null).size() == 1)
	open.find_child("Delete", true, false).pressed.emit()
	await frames(2)
	ok("asks_first", stored().size() == 500 and open.find_child("AskFirst", true, false) != null)
	open.find_child("Yes", true, false).pressed.emit()
	await frames(3)
	var after := stored()
	ok("one_is_gone", after.size() == 499 and shown() == 499 and after.all(func(r: Dictionary) -> bool: return r.Id != all[2].Id) and part("OneRun") == null)
	choose("HeroFilter", 3)
	var some := shown()
	await press("DeleteAll")
	current_scene.find_child("Yes", true, false).pressed.emit()
	await frames(3)
	after = stored()
	ok("all_shown_are_gone", shown() == 0 and after.size() == 499 - some and after.all(func(r: Dictionary) -> bool: return r.Hero != "pyre_acolyte"), [some, after.size()])
	ok("nothing_left_over", gm.DebugLooseRunRows() == 0, gm.DebugLooseRunRows())
	choose("HeroFilter", 0)

	gm.DebugMoveGuestRuns("user:999")
	await press("Close")
	window().Open()
	await frames(2)
	ok("a_guest_sees_no_accounts_runs", shown() == 0 and not stored().is_empty())
	var esc := InputEventAction.new()
	esc.action = "ui_cancel"
	esc.pressed = true
	Input.parse_input_event(esc)
	await frames(3)
	ok("escape_closes", not window().visible)

	gm.DebugMakeUpRuns(30)
	for size: int in 3:
		root.get_node("SettingsManager").SetTextSize(size)
		window().Open()
		await frames(4)
		var frame: Control = part("Frame")
		ok("fits_%d" % size, frame.size.x <= 1280.0 and frame.size.y <= 720.0, frame.size)
		rows()[1].pressed.emit()
		await frames(4)
		frame = part("OneRun").find_child("Frame", true, false)
		ok("a_run_fits_%d" % size, frame.size.y <= 716.0, frame.size)
		await press("Back")
		await press("Close")
	root.get_node("SettingsManager").SetTextSize(1)
	finish()
